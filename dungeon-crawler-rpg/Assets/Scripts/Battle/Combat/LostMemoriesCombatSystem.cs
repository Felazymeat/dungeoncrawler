using System;
using System.Collections.Generic;
using System.Linq;

namespace LostMemories.Combat
{
    // Stateful combat orchestrator. BattleManager should call this layer and render the returned results.
    public sealed class LostMemoriesCombatSystem
    {
        private readonly Random random;
        private int passiveCount;

        public PlayerState Player { get; private set; }
        public List<Companion> Companions { get; private set; }
        public List<ItemStack> Shop { get; private set; }
        public List<EnemyState> Enemies { get; private set; } = new List<EnemyState>();
        public int CurrentFloor { get; private set; }

        public LostMemoriesCombatSystem(int? seed = null)
        {
            random = seed.HasValue ? new Random(seed.Value) : new Random();
            Player = LostMemoriesData.CreatePlayer();
            Companions = LostMemoriesData.CreateCompanions();
            Shop = LostMemoriesData.CreateShop();
        }

        public void ResetGame()
        {
            Player = LostMemoriesData.CreatePlayer();
            Companions = LostMemoriesData.CreateCompanions();
            Shop = LostMemoriesData.CreateShop();
            Enemies.Clear();
            CurrentFloor = 0;
            passiveCount = 0;
        }

        public void StartNextFloor()
        {
            StartFloor(Player.ClearedFloor + 1);
        }

        public void StartFloor(int floor)
        {
            CurrentFloor = floor;
            Enemies = LostMemoriesData.GenerateLevel(floor);
            Player.ResetBattleState();
            passiveCount = 0;
        }

        public List<TurnEntry> BuildTurnOrder()
        {
            var order = new List<TurnEntry> { new TurnEntry(true, -1, Player.EffectiveSpeed) };
            for (int i = 0; i < Enemies.Count; i++)
            {
                if (Enemies[i].Hp > 0)
                {
                    order.Add(new TurnEntry(false, i, Enemies[i].Speed));
                }
            }

            return order.OrderByDescending(entry => entry.Speed).ToList();
        }

        public List<int> ValidTargetsForBasicAttack()
        {
            return ValidTargetsForType(Player.ActiveStance, Player.ActiveStance == DamageType.Physical);
        }

        public List<int> ValidTargetsForSkill(int skillSlot)
        {
            Companion companion = GetCompanionInSlot(skillSlot);
            bool frontLocked = companion.Name == "Kael" || companion.Name == "Thorne" || companion.Name == "Colt";
            if (companion.Name == "Mira" || companion.Name == "Eira")
            {
                return new List<int>();
            }

            if (Player.TauntedEnemyIndex >= 0 && IsEnemyAlive(Player.TauntedEnemyIndex))
            {
                return new List<int> { Player.TauntedEnemyIndex };
            }

            return ValidTargetsForType(companion.Type, frontLocked);
        }

        public CombatResult ProcessPlayerAction(CombatAction action)
        {
            var result = new CombatResult();
            int attack = CombatMath.FloorToInt(Player.Attack * Player.AttackBuffMultiplier);

            if (action.Type != CombatActionType.Item && action.Type != CombatActionType.SwitchStance && Player.SuppressedTurns > 0)
            {
                attack = CombatMath.FloorToInt(attack * 0.6f);
                Player.SuppressedTurns--;
                result.AddLog("Damage tertahan oleh Memory Suppression!");
            }

            switch (action.Type)
            {
                case CombatActionType.Attack:
                    ResolveBasicAttack(action.TargetIndex, attack, result);
                    result.TurnUsed = true;
                    break;
                case CombatActionType.Skill:
                    ResolveSkill(action.SkillSlot, action.TargetIndex, attack, result);
                    result.TurnUsed = true;
                    break;
                case CombatActionType.Kimewaza:
                    ResolveKimewaza(result);
                    result.TurnUsed = true;
                    break;
                case CombatActionType.Item:
                    ResolveItem(action.ItemIndex, result);
                    result.TurnUsed = false;
                    break;
                case CombatActionType.SwitchStance:
                    Player.ActiveStance = action.Stance;
                    result.AddLog($"Kamu memegang {GetCompanionInSlot((int)action.Stance).Weapon}");
                    result.TurnUsed = false;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(action.Type));
            }

            if (!result.TurnUsed)
            {
                passiveCount++;
            }
            else
            {
                passiveCount = 0;
            }

            if (passiveCount >= 2)
            {
                result.AddLog("Pikiranmu memburuk karena kamu diam!");
                foreach (EnemyState enemy in Enemies.Where(e => e.Hp > 0))
                {
                    enemy.AttackBuff = Math.Min(enemy.AttackBuff * 1.5f, 2.5f);
                    enemy.AttackBuffTurns = 2;
                }

                passiveCount = 0;
            }

            TickPlayer(action.Type);
            SetBattleEndFlags(result);
            return result;
        }

        public CombatResult ProcessEnemyTurn(int enemyIndex)
        {
            var result = new CombatResult();
            if (!IsEnemyAlive(enemyIndex))
            {
                return result;
            }

            EnemyState enemy = Enemies[enemyIndex];
            TickEnemy(enemy, enemyIndex);

            if (enemy.Name == "The Forgotten King")
            {
                ProcessForgottenKing(enemy, result);
                SetBattleEndFlags(result);
                return result;
            }

            if (enemy.Name == "The Architect of Silence")
            {
                ProcessArchitect(enemy, result);
                SetBattleEndFlags(result);
                return result;
            }

            if (enemy.Charging)
            {
                enemy.Charging = false;
                int baseDamage = CombatMath.FloorToInt(enemy.Attack * (enemy.ChargeMultiplier / 10f) * enemy.AttackBuff);
                result.AddLog($"{enemy.Name} melepaskan serangan charge!");
                HitPlayer(baseDamage, enemy.DamageType, result);
                SetBattleEndFlags(result);
                return result;
            }

            if (enemy.LockedOn)
            {
                enemy.LockedOn = false;
                int damage = Math.Max(1, CombatMath.FloorToInt(enemy.Attack * enemy.AttackBuff));
                Player.Hp = Math.Max(0, Player.Hp - damage);
                result.DamageResults.Add(new DamageResult { Damage = damage, Type = DamageType.Range, HitQuality = HitQuality.Full });
                result.AddLog($"LOCKED SHOT dari {enemy.Name}: Kamu terkena {damage} Range true damage!");
                SetBattleEndFlags(result);
                return result;
            }

            if (enemy.DamageType == DamageType.Physical)
            {
                int roll = RollPercent();
                if (roll <= 25)
                {
                    enemy.Charging = true;
                    enemy.ChargeMultiplier = 20;
                    result.AddLog($"{enemy.Name} ancang-ancang! [POWER STRIKE]");
                }
                else if (roll <= 42 && Player.TauntedEnemyIndex < 0)
                {
                    enemy.Taunting = true;
                    enemy.TauntTurns = 2;
                    Player.TauntedEnemyIndex = enemyIndex;
                    result.AddLog($"{enemy.Name} menarik perhatianmu! [TAUNT]");
                }
                else
                {
                    HitPlayer(CombatMath.FloorToInt(enemy.Attack * enemy.AttackBuff), DamageType.Physical, result);
                }
            }
            else if (enemy.DamageType == DamageType.Magic)
            {
                int physicalAlly = Enemies.FindIndex(e => e != enemy && e.Hp > 0 && e.DamageType == DamageType.Physical && e.AttackBuffTurns == 0);
                int roll = RollPercent();
                if (physicalAlly >= 0 && roll <= 30)
                {
                    Enemies[physicalAlly].AttackBuff = 1.5f;
                    Enemies[physicalAlly].AttackBuffTurns = 2;
                    result.AddLog($"{enemy.Name} membuff {Enemies[physicalAlly].Name}! [ATK x1.5]");
                }
                else if (roll <= 55)
                {
                    enemy.Charging = true;
                    enemy.ChargeMultiplier = 15;
                    result.AddLog($"{enemy.Name} channeling Arcane Burst!");
                }
                else if (roll <= 75)
                {
                    Player.DefenseDebuffMultiplier = 0.8f;
                    Player.DefenseDebuffTurns = 3;
                    result.AddLog($"{enemy.Name} casts Fracture! [DEF -20% 3t]");
                }
                else
                {
                    HitPlayer(CombatMath.FloorToInt(enemy.Attack * 0.75f * enemy.AttackBuff), DamageType.Magic, result);
                }
            }
            else
            {
                int roll = RollPercent();
                if (Player.EffectiveEvasion >= 25 && roll <= 40)
                {
                    enemy.LockedOn = true;
                    result.AddLog($"{enemy.Name} mengunci target! [LOCK ON]");
                }
                else if (roll <= 30)
                {
                    result.AddLog($"{enemy.Name} rapid fires! [x2]");
                    HitPlayer(CombatMath.FloorToInt(enemy.Attack * 0.6f * enemy.AttackBuff), DamageType.Range, result);
                    if (Player.Hp > 0)
                    {
                        HitPlayer(CombatMath.FloorToInt(enemy.Attack * 0.6f * enemy.AttackBuff), DamageType.Range, result);
                    }
                }
                else
                {
                    HitPlayer(CombatMath.FloorToInt(enemy.Attack * enemy.AttackBuff), DamageType.Range, result);
                }
            }

            SetBattleEndFlags(result);
            return result;
        }

        public CombatResult ApplyVictory()
        {
            var result = new CombatResult { BattleWon = true };
            int xpGain = 0;
            int goldGain = 0;

            foreach (EnemyState enemy in Enemies)
            {
                xpGain += 20 + enemy.MaxHp / 5 + CurrentFloor * 5;
                goldGain += 15 + enemy.Attack + CurrentFloor * 8;
            }

            if (CurrentFloor == 5 || CurrentFloor == 10)
            {
                xpGain += 200;
                goldGain += 300;
            }

            if (CurrentFloor == 12)
            {
                xpGain += 500;
                goldGain += 500;
            }

            Player.Experience += xpGain;
            Player.Gold += goldGain;
            result.AddLog($"XP +{xpGain} | Gold +{goldGain}");

            while (Player.Experience >= Player.NextExperience && Player.Level < 30)
            {
                Player.Experience -= Player.NextExperience;
                Player.Level++;
                Player.NextExperience = CombatMath.FloorToInt(Player.NextExperience * 1.6f);
                Player.GrowthPoints += 3;
                if (Player.Level % 5 == 0)
                {
                    Player.GrowthPoints += 5;
                }

                Player.MaxHp += 15;
                Player.Attack += 2;
                Player.Defense += 1;
                Player.Speed += 1;
                result.AddLog($"Level up -> Lv.{Player.Level} HP+15 ATK+2 DEF+1 SPD+1 +3GP");

                if (Player.Level == 20)
                {
                    Player.MaxGauge = 1500;
                    result.AddLog("Batas Kenangan Diperluas!");
                }
            }

            Player.Hp = Player.MaxHp;
            RestockShop(CurrentFloor == 5 || CurrentFloor == 10);
            UnlockCompanionsForFloor(CurrentFloor, result);
            Player.ClearedFloor = CurrentFloor;
            return result;
        }

        public void SpendGrowthPoint(int statIndex)
        {
            if (Player.GrowthPoints <= 0)
            {
                return;
            }

            switch (statIndex)
            {
                case 0:
                    Player.MaxHp += 25;
                    Player.Hp += 25;
                    break;
                case 1:
                    Player.Attack += 3;
                    break;
                case 2:
                    Player.Defense += 2;
                    break;
                case 3:
                    Player.Speed += 1;
                    break;
                case 4:
                    Player.Accuracy = Math.Min(99, Player.Accuracy + 2);
                    break;
                case 5:
                    Player.Evasion += 3;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(statIndex));
            }

            Player.GrowthPoints--;
        }

        private void ResolveBasicAttack(int targetIndex, int attack, CombatResult result)
        {
            ValidateTarget(targetIndex);
            if (Player.TauntedEnemyIndex >= 0)
            {
                Enemies[Player.TauntedEnemyIndex].Taunting = false;
                Player.TauntedEnemyIndex = -1;
            }

            EnemyState enemy = Enemies[targetIndex];
            DamageType type = Player.ActiveStance;
            int rawDamage = CombatMath.DamageToEnemy(attack, type, enemy);
            DamageResult hit = DamageEnemy(enemy, rawDamage, type, Player.Accuracy, enemy.Evasion, false);
            result.DamageResults.Add(hit);
            result.AddLog($"Serang {enemy.Name}: {hit.Damage} {TypeName(type)} {hit.HitLabel} (roll {hit.Roll}/{hit.EffectiveAccuracy}){WeakResistSuffix(hit)}");

            if (type == DamageType.Magic)
            {
                DoSplash(targetIndex, hit.Damage, result);
            }

            Player.SkillPoints = Math.Min(Player.MaxSkillPoints, Player.SkillPoints + 1);
            Player.Gauge = Math.Min(Player.MaxGauge, Player.Gauge + 30 + hit.Damage / 10);
        }

        private void ResolveSkill(int skillSlot, int targetIndex, int attack, CombatResult result)
        {
            Companion companion = GetCompanionInSlot(skillSlot);
            if (Player.SkillPoints < companion.SkillPointCost)
            {
                result.AddLog("SP tidak cukup!");
                return;
            }

            if (Player.TauntedEnemyIndex >= 0 && targetIndex >= 0)
            {
                Enemies[Player.TauntedEnemyIndex].Taunting = false;
                Player.TauntedEnemyIndex = -1;
            }

            result.AddLog($"SKILL: {companion.Skill}");
            Player.SkillPoints -= companion.SkillPointCost;

            switch (companion.Name)
            {
                case "Kael":
                    ResolveSingleSkill(targetIndex, DamageType.Physical, CombatMath.FloorToInt(CombatMath.DamageToEnemy(attack, DamageType.Physical, Enemies[targetIndex]) * 1.5f), false, "Rend", result, 50, 8);
                    break;

                case "Lyra":
                    ValidateTarget(targetIndex);
                    EnemyState enemyLyra = Enemies[targetIndex];
                    DamageResult hitLyra = DamageEnemy(enemyLyra, CombatMath.DamageToEnemy(attack, DamageType.Magic, enemyLyra), DamageType.Magic, Player.Accuracy, enemyLyra.Evasion, false);
                    result.DamageResults.Add(hitLyra);
                    result.AddLog($"Arcane Surge! {hitLyra.Damage} MAG -> {enemyLyra.Name} {hitLyra.HitLabel}{WeakResistSuffix(hitLyra)}");
                    DoSplash(targetIndex, hitLyra.Damage, result);
                    Player.Gauge = Math.Min(Player.MaxGauge, Player.Gauge + 50 + hitLyra.Damage / 8);
                    break;

                case "Vance":
                    ValidateTarget(targetIndex);
                    EnemyState enemyVance = Enemies[targetIndex];
                    int rawDamageVance = Math.Max(1, CombatMath.FloorToInt(attack * 0.6f * CombatMath.PositionMultiplier(enemyVance.Position, DamageType.Range)));
                    DamageResult hitVance = DamageEnemy(enemyVance, rawDamageVance, DamageType.Range, Player.Accuracy, enemyVance.Evasion, true);
                    result.DamageResults.Add(hitVance);
                    result.AddLog($"Snipe! {hitVance.Damage} RNG (bypass EVA) -> {enemyVance.Name} {hitVance.HitLabel}{WeakResistSuffix(hitVance)}");
                    Player.Gauge = Math.Min(Player.MaxGauge, Player.Gauge + 40 + hitVance.Damage / 8);
                    break;

                case "Mira":
                    Player.ShieldCharges = 2;
                    Player.ShieldTurns = 3;
                    result.AddLog("Mystic Barrier! Blokir 2 PHY/MAG. [3 turn]");
                    break;

                case "Thorne":
                    // Thorne: 2.5x multiplier jika HP musuh di bawah 50%
                    float thorneMult = (float)Enemies[targetIndex].Hp / Enemies[targetIndex].MaxHp <= 0.5f ? 2.5f : 2.0f;
                    int thorneBaseDmg = CombatMath.FloorToInt(CombatMath.DamageToEnemy(attack, DamageType.Physical, Enemies[targetIndex]) * thorneMult);
                    ResolveSingleSkill(targetIndex, DamageType.Physical, thorneBaseDmg, false, "OVERWHELM", result, 80, 6);
                    break;

                case "Eira":
                    result.AddLog("Volley! Panah menghujani semua musuh!");
                    foreach (EnemyState enemy in Enemies.Where(e => e.Hp > 0))
                    {
                        int eiraRawDmg = Math.Max(1, CombatMath.FloorToInt(CombatMath.DamageToEnemy(attack, DamageType.Range, enemy) * 0.7f));
                        DamageResult hitEira = DamageEnemy(enemy, eiraRawDmg, DamageType.Range, Player.Accuracy, enemy.Evasion, true); // bypass evasion
                        result.DamageResults.Add(hitEira);
                        result.AddLog($"-> {enemy.Name}: {hitEira.Damage} RNG {hitEira.HitLabel}{WeakResistSuffix(hitEira)}");
                    }
                    Player.Gauge = Math.Min(Player.MaxGauge, Player.Gauge + 60);
                    break;

                case "Colt":
                    ValidateTarget(targetIndex);
                    EnemyState enemyColt = Enemies[targetIndex];
                    int coltRawDmg = CombatMath.FloorToInt(CombatMath.DamageToEnemy(attack, DamageType.Physical, enemyColt) * 1.8f);
                    DamageResult hitColt = DamageEnemy(enemyColt, coltRawDmg, DamageType.Physical, Player.Accuracy, enemyColt.Evasion, false);
                    
                    enemyColt.DefenseDebuffMultiplier = 0.7f;
                    enemyColt.DefenseDebuffTurns = 2;
                    result.DamageResults.Add(hitColt);
                    result.AddLog($"IRON BREAK! {hitColt.Damage} PHY -> {enemyColt.Name} {hitColt.HitLabel}{WeakResistSuffix(hitColt)}");
                    result.AddLog($"{enemyColt.Name} DEF turun 30% (2 turn)!");
                    Player.Gauge = Math.Min(Player.MaxGauge, Player.Gauge + 70 + hitColt.Damage / 6);
                    break;

                case "Seraph":
                    ValidateTarget(targetIndex);
                    EnemyState enemySeraph = Enemies[targetIndex];
                    int seraphRawDmg = CombatMath.FloorToInt(CombatMath.DamageToEnemy(attack, DamageType.Magic, enemySeraph) * 0.65f);
                    DamageResult hitSeraph = DamageEnemy(enemySeraph, seraphRawDmg, DamageType.Magic, Player.Accuracy, enemySeraph.Evasion, false);
                    
                    int heal = CombatMath.FloorToInt(hitSeraph.Damage * 0.35f);
                    Player.Hp = Math.Min(Player.MaxHp, Player.Hp + heal);
                    
                    result.DamageResults.Add(hitSeraph);
                    result.AddLog($"Soul Drain! {hitSeraph.Damage} MAG -> {enemySeraph.Name} {hitSeraph.HitLabel}{WeakResistSuffix(hitSeraph)}");
                    result.AddLog($"Memulihkan {heal} HP!");
                    Player.Gauge = Math.Min(Player.MaxGauge, Player.Gauge + 40 + hitSeraph.Damage / 8);
                    break;
            }
        }

        private void ResolveSingleSkill(int targetIndex, DamageType type, int rawDamage, bool bypassEvasion, string skillName, CombatResult result, int gaugeBase, int gaugeDivisor)
        {
            ValidateTarget(targetIndex);
            EnemyState enemy = Enemies[targetIndex];
            DamageResult hit = DamageEnemy(enemy, rawDamage, type, Player.Accuracy, enemy.Evasion, bypassEvasion);
            result.DamageResults.Add(hit);
            result.AddLog($"{skillName}! {hit.Damage} {TypeName(type)} -> {enemy.Name} {hit.HitLabel}{WeakResistSuffix(hit)}");
            Player.Gauge = Math.Min(Player.MaxGauge, Player.Gauge + gaugeBase + hit.Damage / gaugeDivisor);
        }

        private void ResolveKimewaza(CombatResult result)
        {
            float gaugeRatio = Player.MaxGauge <= 0 ? 0f : (float)Player.Gauge / Player.MaxGauge;

            int specialAttack = CombatMath.FloorToInt(gaugeRatio * (Player.Attack + Player.AttackBuffFlat) * 3f * Player.AttackBuffMultiplier);
            DamageType type = Player.ActiveStance;

            result.AddLog("KENANGAN PENUH !!!");
            foreach (EnemyState enemy in Enemies.Where(e => e.Hp > 0))
            {
                DamageResult hit = DamageEnemy(enemy, CombatMath.DamageToEnemy(specialAttack, type, enemy), type, Player.Accuracy, enemy.Evasion, false);
                result.DamageResults.Add(hit);
                result.AddLog($"-> {enemy.Name}: {hit.Damage} dmg {hit.HitLabel}{WeakResistSuffix(hit)}");
            }
            Player.Gauge = 0;
        }

        private void ResolveItem(int itemIndex, CombatResult result)
        {
            if (itemIndex < 0 || itemIndex >= Player.Bag.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(itemIndex));
            }

            ItemStack item = Player.Bag[itemIndex];
            switch (item.Kind)
            {
                case ItemKind.Heal:
                {
                    int heal = Math.Min(item.Value, Player.MaxHp - Player.Hp);
                    Player.Hp += heal;
                    result.AddLog($"{item.Name} - HP +{heal}");
                    break;
                }
                case ItemKind.AttackBuff:
                    Player.AttackBuffMultiplier = 1f + item.Value / 100f;
                    Player.AttackBuffTurns = 3;
                    result.AddLog($"{item.Name} - ATK +{item.Value} [3t]");
                    break;
                case ItemKind.SpeedBuff:
                    Player.SpeedBuff += item.Value;
                    Player.SpeedBuffTurns = 3;
                    result.AddLog($"{item.Name} - SPD +{item.Value} [3t]");
                    break;
                case ItemKind.EvasionBuff:
                    Player.EvasionBuff += item.Value;
                    Player.EvasionBuffTurns = 3;
                    result.AddLog($"{item.Name} - EVA +{item.Value}% [3t]");
                    break;
            }

            item.Quantity--;
            if (item.Quantity <= 0)
            {
                Player.Bag.RemoveAt(itemIndex);
            }
        }

        private DamageResult DamageEnemy(EnemyState enemy, int rawDamage, DamageType type, int attackerAccuracy, int defenderEvasion, bool bypassEvasion)
        {
            DamageResult hit = CombatMath.ApplyAccuracy(rawDamage, attackerAccuracy, defenderEvasion, bypassEvasion, random);
            hit.Type = type;
            float positionMultiplier = CombatMath.PositionMultiplier(enemy.Position, type);
            hit.IsWeak = positionMultiplier > 1f;
            hit.IsResisted = positionMultiplier < 1f;

            enemy.Hp = Math.Max(0, enemy.Hp - hit.Damage);
            hit.Killed = enemy.Hp == 0;
            return hit;
        }

        private void HitPlayer(int baseDamage, DamageType type, CombatResult result, float multiplier = 1f, bool bypassAll = false)
        {
            int scaledBase = CombatMath.FloorToInt(baseDamage * multiplier);

            if (!bypassAll)
            {
                if (type == DamageType.Range)
                {
                    DamageResult rangedHit = CombatMath.ApplyAccuracy(scaledBase, 100, Player.EffectiveEvasion, false, random);
                    if (rangedHit.HitQuality == HitQuality.Glancing)
                    {
                        result.AddLog($"Kamu menghindari sebagian serangan Range! Glancing blow: {rangedHit.Damage} base");
                    }

                    scaledBase = rangedHit.Damage;
                }

                if (Player.ShieldCharges > 0 && type != DamageType.Range)
                {
                    Player.ShieldCharges--;
                    result.DamageResults.Add(new DamageResult { Damage = 0, HitQuality = HitQuality.Blocked, Type = type });
                    result.AddLog($"[SHIELD] menahan serangan! (Sisa: {Player.ShieldCharges})");
                    if (Player.ShieldCharges <= 0)
                    {
                        Player.ShieldTurns = 0;
                        result.AddLog("[SHIELD] hancur!");
                    }

                    return;
                }
            }

            int damage = CombatMath.DamageToPlayer(scaledBase, type, Player);
            Player.Hp = Math.Max(0, Player.Hp - damage);
            result.DamageResults.Add(new DamageResult { Damage = damage, HitQuality = HitQuality.Full, Type = type });
            result.AddLog($"Kamu terkena {damage} {TypeName(type)} dmg!");
        }

        private void DoSplash(int mainTargetIndex, int mainDamage, CombatResult result)
        {
            int splashDamage = Math.Max(1, CombatMath.FloorToInt(mainDamage * 0.4f));
            EnemyPosition mainPosition = Enemies[mainTargetIndex].Position;

            for (int i = 0; i < Enemies.Count; i++)
            {
                if (i == mainTargetIndex || Enemies[i].Hp <= 0)
                {
                    continue;
                }

                EnemyPosition otherPosition = Enemies[i].Position;
                bool adjacent = (mainPosition == EnemyPosition.Front && otherPosition == EnemyPosition.Mid)
                    || (mainPosition == EnemyPosition.Mid && (otherPosition == EnemyPosition.Front || otherPosition == EnemyPosition.Back))
                    || (mainPosition == EnemyPosition.Back && otherPosition == EnemyPosition.Mid);

                if (!adjacent)
                {
                    continue;
                }

                Enemies[i].Hp = Math.Max(0, Enemies[i].Hp - splashDamage);
                result.DamageResults.Add(new DamageResult
                {
                    Damage = splashDamage,
                    HitQuality = HitQuality.Full,
                    Type = DamageType.Magic,
                    Killed = Enemies[i].Hp == 0
                });
                result.AddLog($"Splash -> {Enemies[i].Name}: {splashDamage} Magic");
            }
        }

        private void ProcessForgottenKing(EnemyState enemy, CombatResult result)
        {
            UpdateBossPhase(enemy, result, "FORGOTTEN KING", EnemyPosition.Back, EnemyPosition.Front);
            int roll = RollPercent();

            if (enemy.Phase == 1)
            {
                if (roll <= 30)
                {
                    enemy.Charging = true;
                    enemy.ChargeMultiplier = 25;
                    result.AddLog($"{enemy.Name} ancang-ancang mematikan! [CHG]");
                }
                else
                {
                    HitPlayer(CombatMath.FloorToInt(enemy.Attack * enemy.AttackBuff), DamageType.Physical, result);
                }
            }
            else if (enemy.Phase == 2)
            {
                if (roll <= 25)
                {
                    enemy.Charging = true;
                    enemy.ChargeMultiplier = 20;
                    enemy.DamageType = DamageType.Magic;
                    result.AddLog($"{enemy.Name} casting Memory Void! [CHG]");
                }
                else if (roll <= 45)
                {
                    Player.DefenseDebuffMultiplier = 0.75f;
                    Player.DefenseDebuffTurns = 3;
                    result.AddLog($"{enemy.Name} casts Sever Memory! [DEF -25% 3t]");
                }
                else
                {
                    enemy.DamageType = roll <= 70 ? DamageType.Physical : DamageType.Magic;
                    HitPlayer(CombatMath.FloorToInt(enemy.Attack * enemy.AttackBuff), enemy.DamageType, result);
                }
            }
            else if (roll <= 35)
            {
                result.AddLog("MEMORY SHATTER! (True Damage)");
                int hits = random.Next(2, 4);
                for (int i = 0; i < hits && Player.Hp > 0; i++)
                {
                    int damage = Math.Max(1, CombatMath.FloorToInt(enemy.Attack * 0.8f * enemy.AttackBuff));
                    Player.Hp = Math.Max(0, Player.Hp - damage);
                    result.DamageResults.Add(new DamageResult { Damage = damage, HitQuality = HitQuality.Full, Type = DamageType.Range });
                    result.AddLog($"-> Hit {i + 1}: {damage} true!");
                }
            }
            else
            {
                enemy.DamageType = roll <= 60 ? DamageType.Physical : roll <= 80 ? DamageType.Magic : DamageType.Range;
                HitPlayer(CombatMath.FloorToInt(enemy.Attack * 1.2f * enemy.AttackBuff), enemy.DamageType, result);
            }
        }

        private void ProcessArchitect(EnemyState enemy, CombatResult result)
        {
            UpdateBossPhase(enemy, result, "ARCHITECT OF SILENCE", EnemyPosition.Front, EnemyPosition.Mid);
            int roll = RollPercent();

            if (enemy.Phase == 1)
            {
                if (roll <= 40)
                {
                    Player.SkillPoints = Math.Max(0, Player.SkillPoints - 1);
                    result.AddLog($"{enemy.Name} casting Silence Wave! SP Kamu -1");
                    HitPlayer(CombatMath.FloorToInt(enemy.Attack * 0.7f * enemy.AttackBuff), DamageType.Magic, result);
                }
                else
                {
                    HitPlayer(CombatMath.FloorToInt(enemy.Attack * enemy.AttackBuff), DamageType.Magic, result);
                }
            }
            else if (enemy.Phase == 2)
            {
                if (roll <= 35)
                {
                    Player.SuppressedTurns = 1;
                    result.AddLog($"{enemy.Name} casts Memory Suppression! Damage seranganmu berikutnya -40%");
                }
                else
                {
                    enemy.DamageType = roll <= 70 ? DamageType.Physical : DamageType.Magic;
                    HitPlayer(CombatMath.FloorToInt(enemy.Attack * 1.1f * enemy.AttackBuff), enemy.DamageType, result);
                }
            }
            else if (roll <= 30)
            {
                Player.Gauge = Math.Max(0, Player.Gauge - 200);
                result.AddLog("ABSOLUTE ERASURE! Gauge Kimewaza -200");
                HitPlayer(CombatMath.FloorToInt(enemy.Attack * 1.3f * enemy.AttackBuff), DamageType.Magic, result, 1f, true);
            }
            else
            {
                enemy.DamageType = roll <= 50 ? DamageType.Physical : DamageType.Magic;
                HitPlayer(CombatMath.FloorToInt(enemy.Attack * 1.2f * enemy.AttackBuff), enemy.DamageType, result);
            }
        }

        private void UpdateBossPhase(EnemyState enemy, CombatResult result, string bossLabel, EnemyPosition phaseTwoPosition, EnemyPosition phaseThreePosition)
        {
            int oldPhase = enemy.Phase;
            float hpRatio = (float)enemy.Hp / enemy.MaxHp;

            if (hpRatio > 0.6f)
            {
                enemy.Phase = 1;
            }
            else if (hpRatio > 0.3f)
            {
                enemy.Phase = 2;
            }
            else
            {
                enemy.Phase = 3;
                enemy.Speed = Math.Min(enemy.Speed + 1, 18);
            }

            if (enemy.Phase == oldPhase)
            {
                return;
            }

            result.AddLog($"{bossLabel} Phase {enemy.Phase}!");
            if (enemy.Phase == 2)
            {
                enemy.Position = phaseTwoPosition;
            }
            else if (enemy.Phase == 3)
            {
                enemy.Position = phaseThreePosition;
            }
        }

        private void TickPlayer(CombatActionType actionType)
        {
            if (Player.DefenseDebuffTurns > 0 && --Player.DefenseDebuffTurns == 0)
            {
                Player.DefenseDebuffMultiplier = 1f;
            }

            if (actionType == CombatActionType.Attack || actionType == CombatActionType.Skill || actionType == CombatActionType.Kimewaza)
            {
                if (Player.AttackBuffTurns > 0 && --Player.AttackBuffTurns == 0)
                {
                    Player.AttackBuffMultiplier = 1f;
                }

                if (Player.SpeedBuffTurns > 0 && --Player.SpeedBuffTurns == 0)
                {
                    Player.SpeedBuff = 0;
                }

                if (Player.EvasionBuffTurns > 0 && --Player.EvasionBuffTurns == 0)
                {
                    Player.EvasionBuff = 0;
                }
            }

            if (Player.ShieldCharges > 0 && Player.ShieldTurns > 0 && --Player.ShieldTurns == 0)
            {
                Player.ShieldCharges = 0;
            }
        }

        private void TickEnemy(EnemyState enemy, int enemyIndex)
        {
            if (enemy.DefenseDebuffTurns > 0 && --enemy.DefenseDebuffTurns == 0)
            {
                enemy.DefenseDebuffMultiplier = 1f;
            }

            if (enemy.AttackBuffTurns > 0 && --enemy.AttackBuffTurns == 0)
            {
                enemy.AttackBuff = 1f;
            }

            if (enemy.TauntTurns > 0 && --enemy.TauntTurns == 0)
            {
                enemy.Taunting = false;
                if (Player.TauntedEnemyIndex == enemyIndex)
                {
                    Player.TauntedEnemyIndex = -1;
                }
            }
        }

        private void RestockShop(bool fullRestock)
        {
            foreach (ItemStack item in Shop)
            {
                if (fullRestock)
                {
                    item.Quantity = item.MaxQuantity;
                }
                else if (item.Quantity < item.MaxQuantity)
                {
                    item.Quantity++;
                }
            }
        }

        private void UnlockCompanionsForFloor(int floor, CombatResult result)
        {
            UnlockAt(floor, 2, 3, "KAMU INGAT Mira...", result);
            UnlockAt(floor, 3, 4, "KAMU INGAT Thorne...", result);
            UnlockAt(floor, 6, 5, "KAMU INGAT Eira...", result);
            UnlockAt(floor, 7, 6, "KAMU INGAT Colt...", result);
            UnlockAt(floor, 9, 7, "KAMU INGAT Seraph...", result);
        }

        private void UnlockAt(int currentFloor, int requiredFloor, int companionIndex, string message, CombatResult result)
        {
            if (currentFloor >= requiredFloor && !Companions[companionIndex].Unlocked)
            {
                Companions[companionIndex].Unlocked = true;
                result.AddLog(message);
            }
        }

        private List<int> ValidTargetsForType(DamageType type, bool frontLocked)
        {
            if (Player.TauntedEnemyIndex >= 0 && IsEnemyAlive(Player.TauntedEnemyIndex))
            {
                return new List<int> { Player.TauntedEnemyIndex };
            }

            if (!frontLocked)
            {
                return Enemies.Select((enemy, index) => new { enemy, index })
                    .Where(pair => pair.enemy.Hp > 0)
                    .Select(pair => pair.index)
                    .ToList();
            }

            EnemyPosition closestPosition = EnemyPosition.Back;
            foreach (EnemyState enemy in Enemies)
            {
                if (enemy.Hp > 0 && enemy.Position < closestPosition)
                {
                    closestPosition = enemy.Position;
                }
            }

            return Enemies.Select((enemy, index) => new { enemy, index })
                .Where(pair => pair.enemy.Hp > 0 && pair.enemy.Position == closestPosition)
                .Select(pair => pair.index)
                .ToList();
        }

        private Companion GetCompanionInSlot(int slot)
        {
            if (slot < 0 || slot >= Player.Loadout.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(slot));
            }

            int companionIndex = Player.Loadout[slot];
            if (companionIndex < 0 || companionIndex >= Companions.Count)
            {
                throw new InvalidOperationException("No companion is equipped in this stance slot.");
            }

            return Companions[companionIndex];
        }

        private void ValidateTarget(int targetIndex)
        {
            if (!IsEnemyAlive(targetIndex))
            {
                throw new ArgumentOutOfRangeException(nameof(targetIndex), "Target enemy is missing or defeated.");
            }
        }

        private bool IsEnemyAlive(int enemyIndex)
        {
            return enemyIndex >= 0 && enemyIndex < Enemies.Count && Enemies[enemyIndex].Hp > 0;
        }

        private int RollPercent()
        {
            return random.Next(1, 101);
        }

        private void SetBattleEndFlags(CombatResult result)
        {
            result.BattleLost = Player.Hp <= 0;
            result.BattleWon = Enemies.Count > 0 && Enemies.All(enemy => enemy.Hp <= 0);
        }

        private static string WeakResistSuffix(DamageResult hit)
        {
            if (hit.IsWeak)
            {
                return " [WEAK!]";
            }

            if (hit.IsResisted)
            {
                return " [RESIST]";
            }

            return string.Empty;
        }

        private static string TypeName(DamageType type)
        {
            switch (type)
            {
                case DamageType.Physical:
                    return "PHY";
                case DamageType.Magic:
                    return "MAG";
                case DamageType.Range:
                    return "RNG";
                default:
                    return type.ToString();
            }
        }
    }
}
