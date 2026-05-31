using System;

namespace LostMemories.Combat
{
    public static class CombatMath
    {
        public const float GlancingMultiplier = 0.6f;

        public static float DefensePercent(float defense)
        {
            return defense / (defense + 100f);
        }

        public static float PositionMultiplier(EnemyPosition position, DamageType type)
        {
            // WEAK
            if (position == EnemyPosition.Front && type == DamageType.Physical) return 2f;
            if (position == EnemyPosition.Mid && type == DamageType.Magic) return 2f;
            if (position == EnemyPosition.Back && type == DamageType.Range) return 2f;

            // RESIST (Diperbaiki ke 0.6f sesuai balancing HTML terakhir)
            if (position == EnemyPosition.Front && type != DamageType.Physical) return 0.6f;
            if (position == EnemyPosition.Mid && type != DamageType.Magic) return 0.6f;
            if (position == EnemyPosition.Back && type != DamageType.Range) return 0.6f;

            return 1f;
        }

        public static int DamageToEnemy(float attack, DamageType type, EnemyState enemy)
        {
            float defensePercent = DefensePercent(enemy.Defense * enemy.DefenseDebuffMultiplier);
            float baseDamage;

            // BASE MULTIPLIER (Diperbaiki sesuai HTML terakhir)
            if (type == DamageType.Physical)
            {
                baseDamage = attack * 1.05f * (1f - defensePercent); // Dari 0.95 ke 1.05
            }
            else if (type == DamageType.Magic)
            {
                baseDamage = attack * 0.85f * (1f - defensePercent * 0.5f); // Dari 0.8 ke 0.85
            }
            else
            {
                baseDamage = attack * 0.75f;
            }

            return Math.Max(1, FloorToInt(baseDamage * PositionMultiplier(enemy.Position, type)));
        }

        public static int DamageToPlayer(float baseDamage, DamageType type, PlayerState player)
        {
            float reduction = 0f;
            if (type == DamageType.Physical)
            {
                reduction = DefensePercent(player.Defense) * player.DefenseDebuffMultiplier;
            }
            else if (type == DamageType.Magic)
            {
                reduction = DefensePercent(player.Defense) * player.DefenseDebuffMultiplier * 0.5f;
            }

            return Math.Max(1, FloorToInt(baseDamage * (1f - reduction)));
        }

        public static DamageResult ApplyAccuracy(int rawDamage, int attackerAccuracy, int defenderEvasion, bool bypassEvasion, Random random)
        {
            int effectiveAccuracy = Math.Max(1, Math.Min(99, attackerAccuracy - (bypassEvasion ? 0 : defenderEvasion)));
            int roll = random.Next(1, 101);
            bool fullHit = roll <= effectiveAccuracy;
            int finalDamage = fullHit ? rawDamage : Math.Max(1, FloorToInt(rawDamage * GlancingMultiplier));

            return new DamageResult
            {
                Damage = finalDamage,
                HitQuality = fullHit ? HitQuality.Full : HitQuality.Glancing,
                Roll = roll,
                EffectiveAccuracy = effectiveAccuracy
            };
        }

        public static int FloorToInt(float value) { return (int)Math.Floor(value); }
    }
}