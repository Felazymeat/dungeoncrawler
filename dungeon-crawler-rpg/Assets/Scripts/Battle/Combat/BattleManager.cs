using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

namespace LostMemories.Combat
{
    public class BattleManager : MonoBehaviour
    {
        [Header("Combat Setup")]
        [SerializeField] private int startingFloor = 1;
        [SerializeField] private bool startBattleOnStart = true;
        [SerializeField] private bool useFixedRandomSeed;
        [SerializeField] private int randomSeed;

        [Header("UI References")]
        [SerializeField] private TMP_Text battleLogText;
        [SerializeField] private TMP_Text playerHpText;
        [SerializeField] private TMP_Text playerSpText;
        [SerializeField] private TMP_Text playerGaugeText;
        [SerializeField] private TMP_Text[] enemyHpTexts;

        [Header("Enemy UI")]
        [SerializeField] private EnemyCardUI enemyCardPrefab;
        [SerializeField] private Transform enemyContainer;

        [Header("Visual Controllers")]
        [SerializeField] private Animator playerAnimator;
        [SerializeField] private Animator[] enemyAnimators; 

        [Header("Turn Timing")]
        [SerializeField] private float playerActionDelay = 0.25f;
        [SerializeField] private float enemyActionDelay = 0.5f;
        [SerializeField] private float battleEndDelay = 0.75f;

        private LostMemoriesCombatSystem combatSystem;
        private Coroutine battleRoutine;
        private readonly StringBuilder battleLogBuilder = new StringBuilder();

        private bool acceptingPlayerInput;
        private bool waitingForPlayerAction;
        private bool hasPendingPlayerAction;
        private bool battleEnded;
        private CombatAction pendingPlayerAction;
        private readonly List<EnemyCardUI> enemyCards = new();

        // 🆕 TARGETING SYSTEM
        private bool isTargeting;

        public LostMemoriesCombatSystem CombatSystem => combatSystem;
        public bool IsAcceptingPlayerInput => acceptingPlayerInput;

        private void Start()
        {
            combatSystem = useFixedRandomSeed
                ? new LostMemoriesCombatSystem(randomSeed)
                : new LostMemoriesCombatSystem();

            if (startBattleOnStart)
            {
                StartFloorBattle(startingFloor);
            }
        }

        // =========================
        // BATTLE START
        // =========================
        public void StartFloorBattle(int floor)
        {
            if (combatSystem == null)
            {
                combatSystem = useFixedRandomSeed
                    ? new LostMemoriesCombatSystem(randomSeed)
                    : new LostMemoriesCombatSystem();
            }

            if (battleRoutine != null)
                StopCoroutine(battleRoutine);

            combatSystem.StartFloor(floor);

            SpawnEnemyCards();

            battleEnded = false;
            acceptingPlayerInput = false;
            waitingForPlayerAction = false;
            hasPendingPlayerAction = false;
            isTargeting = false;

            ClearBattleLog();
            AppendLog($"Memasuki Floor {floor}");

            RefreshBattlePresentation();
            battleRoutine = StartCoroutine(BattleLoop());
        }

        // =========================
        // 🆕 ACTION STARTERS (called by BattleButton)
        // =========================

        public void BeginAttack()
        {
            if (!acceptingPlayerInput) return;

            isTargeting = true;
            pendingPlayerAction = CombatAction.Attack(-1);

            AppendLog("Pilih target musuh.");
        }

        public void BeginSkill(int skillSlot)
        {
            if (!acceptingPlayerInput) return;

            if (!IsValidSkillSlot(skillSlot))
            {
                AppendLog("Skill tidak valid.");
                return;
            }

            if (IsTargetlessSkill(skillSlot))
            {
                UseSkill(skillSlot, -1);
                return;
            }

            isTargeting = true;
            pendingPlayerAction = CombatAction.Skill(skillSlot, -1);

            AppendLog("Pilih target skill.");
        }

        // =========================
        // 🆕 TARGET SELECTION (enemy click)
        // =========================
        public void SelectEnemy(int enemyIndex)
        {
            if (!isTargeting || !acceptingPlayerInput)
                return;

            if (enemyIndex < 0 || enemyIndex >= combatSystem.Enemies.Count)
                return;

            if (combatSystem.Enemies[enemyIndex].Hp <= 0)
                return;

            CombatAction action = pendingPlayerAction;

            if (action.Type == CombatActionType.Attack)
            {
                if (!IsValidAttackTarget(enemyIndex))
                {
                    AppendLog("Target serangan tidak valid.");
                    return;
                }

                isTargeting = false;
                AttackEnemy(enemyIndex);
                return;
            }
            else if (action.Type == CombatActionType.Skill)
            {
                if (!IsValidSkillTarget(action.SkillSlot, enemyIndex))
                {
                    AppendLog("Target skill tidak valid.");
                    return;
                }

                isTargeting = false;
                UseSkill(action.SkillSlot, enemyIndex);
            }
        }

        // =========================
        // EXISTING ACTIONS
        // =========================
        public void AttackEnemy(int enemyIndex)
        {
            if (!CanSubmitPlayerAction())
                return;

            if (!IsValidAttackTarget(enemyIndex))
            {
                AppendLog("Target serangan tidak valid.");
                return;
            }

            SubmitPlayerAction(CombatAction.Attack(enemyIndex));
        }

        public void UseSkill(int skillSlot, int targetIndex)
        {
            if (!CanSubmitPlayerAction())
                return;

            if (!IsValidSkillSlot(skillSlot))
            {
                AppendLog("Skill tidak valid.");
                return;
            }

            if (!IsTargetlessSkill(skillSlot) && !IsValidSkillTarget(skillSlot, targetIndex))
            {
                AppendLog("Target skill tidak valid.");
                return;
            }

            SubmitPlayerAction(CombatAction.Skill(skillSlot, targetIndex));
        }

        public void UseItem(int itemIndex)
        {
            if (!CanSubmitPlayerAction())
                return;

            if (itemIndex < 0 || itemIndex >= combatSystem.Player.Bag.Count)
            {
                AppendLog("Item tidak tersedia di tas.");
                return;
            }

            SubmitPlayerAction(CombatAction.Item(itemIndex));
        }

        public void SwitchStance(int stanceIndex)
        {
            if (!CanSubmitPlayerAction())
                return;

            if (stanceIndex < 0 || stanceIndex > 2)
            {
                AppendLog("Stance tidak valid.");
                return;
            }

            if (combatSystem.Player.Loadout[stanceIndex] < 0)
            {
                AppendLog("Stance kosong.");
                return;
            }

            isTargeting = false;
            SubmitPlayerAction(CombatAction.Switch((DamageType)stanceIndex));
        }

        public void UseKimewaza()
        {
            if (!CanSubmitPlayerAction())
                return;

            SubmitPlayerAction(CombatAction.Kimewaza());
        }

        // =========================
        // CORE LOOP (unchanged)
        // =========================
        private IEnumerator BattleLoop()
        {
            while (!battleEnded)
            {
                foreach (TurnEntry turn in combatSystem.BuildTurnOrder())
                {
                    if (battleEnded) break;

                    if (turn.IsPlayer)
                        yield return PlayerTurnRoutine();
                    else
                        yield return EnemyTurnRoutine(turn.EnemyIndex);

                    RefreshBattlePresentation();
                }

                yield return null;
            }

            battleRoutine = null;
        }

        // =========================
        // PLAYER TURN
        // =========================
        private IEnumerator PlayerTurnRoutine()
        {
            acceptingPlayerInput = true;
            waitingForPlayerAction = true;
            hasPendingPlayerAction = false;
            isTargeting = false;

            AppendLog("Tentukan langkahmu.");
            OnPlayerTurnStarted();

            yield return new WaitUntil(() => hasPendingPlayerAction || battleEnded);

            acceptingPlayerInput = false;
            waitingForPlayerAction = false;

            if (battleEnded) yield break;

            CombatResult result = combatSystem.ProcessPlayerAction(pendingPlayerAction);

            AppendResultLogs(result);
            RefreshHUD();

            yield return OnPlayerActionResolved(result);
            yield return new WaitForSeconds(playerActionDelay);

            if (result.BattleWon || result.BattleLost)
                yield return EndBattleRoutine(result);
        }

        // =========================
        // ENEMY TURN (UNCHANGED)
        // =========================
        private IEnumerator EnemyTurnRoutine(int enemyIndex)
        {
            acceptingPlayerInput = false;

            if (enemyIndex < 0 || enemyIndex >= combatSystem.Enemies.Count ||
                combatSystem.Enemies[enemyIndex].Hp <= 0)
                yield break;

            AppendLog($"> {combatSystem.Enemies[enemyIndex].Name}");
            yield return OnEnemyTurnStarted(enemyIndex);

            CombatResult result = combatSystem.ProcessEnemyTurn(enemyIndex);

            AppendResultLogs(result);
            RefreshHUD();

            yield return OnEnemyActionResolved(enemyIndex, result);
            yield return new WaitForSeconds(enemyActionDelay);

            if (result.BattleWon || result.BattleLost)
                yield return EndBattleRoutine(result);
        }

        // =========================
        // INPUT SUBMISSION (SAFE)
        // =========================
        private void SubmitPlayerAction(CombatAction action)
        {
            if (!acceptingPlayerInput || !waitingForPlayerAction)
                return;

            pendingPlayerAction = action;
            hasPendingPlayerAction = true;
            acceptingPlayerInput = false;
        }

        // =========================
        // LOG SYSTEM (UNCHANGED)
        // =========================
        private void AppendLog(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;

            battleLogBuilder.AppendLine(message);
            if (battleLogText != null)
                battleLogText.text = battleLogBuilder.ToString();
        }

        private void ClearBattleLog()
        {
            battleLogBuilder.Clear();
            if (battleLogText != null)
                battleLogText.text = string.Empty;
        }

        public void RefreshHUD()
        {
            if (combatSystem == null) return;

            PlayerState player = combatSystem.Player;

            if (playerHpText != null)
                playerHpText.text = $"HP: {player.Hp} / {player.MaxHp}";

            if (playerSpText != null)
                playerSpText.text = $"SP: {player.SkillPoints} / {player.MaxSkillPoints}";

            if (playerGaugeText != null)
                playerGaugeText.text = $"Gauge: {player.Gauge} / {player.MaxGauge}";

            if (enemyHpTexts != null)
            {
                for (int i = 0; i < enemyHpTexts.Length; i++)
                {
                    TMP_Text enemyText = enemyHpTexts[i];
                    if (enemyText == null)
                        continue;

                    if (i >= combatSystem.Enemies.Count)
                    {
                        enemyText.text = $"Enemy{i} HP: -";
                        continue;
                    }

                    EnemyState enemy = combatSystem.Enemies[i];
                    enemyText.text = $"{enemy.Name} HP: {enemy.Hp} / {enemy.MaxHp}";
                }
            }
        }

        private bool CanSubmitPlayerAction()
        {
            return combatSystem != null && acceptingPlayerInput && waitingForPlayerAction;
        }

        private bool IsValidAttackTarget(int enemyIndex)
        {
            if (enemyIndex < 0 || enemyIndex >= combatSystem.Enemies.Count)
                return false;

            foreach (int validTarget in combatSystem.ValidTargetsForBasicAttack())
            {
                if (validTarget == enemyIndex)
                    return true;
            }

            return false;
        }

        private bool IsValidSkillTarget(int skillSlot, int enemyIndex)
        {
            if (enemyIndex < 0 || enemyIndex >= combatSystem.Enemies.Count)
                return false;

            foreach (int validTarget in combatSystem.ValidTargetsForSkill(skillSlot))
            {
                if (validTarget == enemyIndex)
                    return true;
            }

            return false;
        }

        private bool IsValidSkillSlot(int skillSlot)
        {
            if (skillSlot < 0 || skillSlot >= combatSystem.Player.Loadout.Length)
                return false;

            int companionIndex = combatSystem.Player.Loadout[skillSlot];
            return companionIndex >= 0 && companionIndex < combatSystem.Companions.Count;
        }

        private bool IsTargetlessSkill(int skillSlot)
        {
            if (!IsValidSkillSlot(skillSlot))
                return false;

            Companion companion = combatSystem.Companions[combatSystem.Player.Loadout[skillSlot]];
            return companion.Name == "Mira" || companion.Name == "Eira";
        }

        private void SpawnEnemyCards()
        {
            // Delete old cards
            foreach (EnemyCardUI card in enemyCards)
            {
                Destroy(card.gameObject);
            }

            enemyCards.Clear();

            // Spawn new cards
            for (int i = 0; i < combatSystem.Enemies.Count; i++)
            {
                EnemyCardUI card = Instantiate(enemyCardPrefab, enemyContainer);

                card.Setup(this, i);

                enemyCards.Add(card);
            }
        }
        private void RefreshBattlePresentation()
        {
            RefreshHUD();
            OnBattleStateChanged();
        }

        // =========================
        // HOOKS (UNCHANGED)
        // =========================
        protected virtual void OnPlayerTurnStarted() { }
        protected virtual IEnumerator OnEnemyTurnStarted(int enemyIndex) { yield return null; }
        protected virtual IEnumerator OnPlayerActionResolved(CombatResult result) 
        { 
            if (result.DamageResults.Count > 0 && !result.DamageResults[0].IsResisted)
            {
                if (playerAnimator != null)
                {
                    playerAnimator.SetTrigger("TrgAttack");
                }
                
                yield return new WaitForSeconds(0.2f); 

                yield return new WaitForSeconds(0.4f); 
            }
            else
            {
                yield return null; 
            }
        }

        protected virtual IEnumerator OnEnemyActionResolved(int enemyIndex, CombatResult result) 
        { 
            if (result.DamageResults.Count > 0)
            {
                // Memicu animasi musuh (Nanti setelah EnemyCards siap)
                if (enemyAnimators != null && enemyIndex >= 0 && enemyIndex < enemyAnimators.Length)
                {
                    if (enemyAnimators[enemyIndex] != null)
                    {
                        enemyAnimators[enemyIndex].SetTrigger("TrgAttack");
                    }
                }

                yield return new WaitForSeconds(0.2f);

                if (playerAnimator != null)
                {
                    playerAnimator.SetTrigger("TrgHit");
                }
                
                yield return new WaitForSeconds(0.4f);
            }
            else
            {
                yield return null; 
            }
        }
        protected virtual void OnBattleStateChanged() { }
        protected virtual void OnBattleWon(CombatResult victoryResult) { }
        protected virtual void OnBattleLost(CombatResult defeatResult) { }

        // =========================
        // END BATTLE (UNCHANGED)
        // =========================
        private IEnumerator EndBattleRoutine(CombatResult triggerResult)
        {
            if (battleEnded) yield break;

            battleEnded = true;
            acceptingPlayerInput = false;
            waitingForPlayerAction = false;

            yield return new WaitForSeconds(battleEndDelay);

            if (triggerResult.BattleWon)
            {
                CombatResult victoryResult = combatSystem.ApplyVictory();
                AppendLog("INGATAN TERPULIHKAN");
                AppendResultLogs(victoryResult);
                RefreshHUD();
                OnBattleWon(victoryResult);
            }
            else if (triggerResult.BattleLost)
            {
                AppendLog("KAMU MENYERAH UNTUK MENGINGAT...");
                OnBattleLost(triggerResult);
            }

            RefreshBattlePresentation();
        }

        private void AppendResultLogs(CombatResult result)
        {
            foreach (string log in result.Logs)
                AppendLog(log);
        }
    }
}
