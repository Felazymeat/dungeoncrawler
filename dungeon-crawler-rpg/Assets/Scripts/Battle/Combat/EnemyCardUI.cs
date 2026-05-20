using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LostMemories.Combat
{
    public class EnemyCardUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text infoText;
        [SerializeField] private Button button;

        private BattleManager battleManager;
        private int enemyIndex;

        public void Setup(BattleManager manager, int index)
        {
            battleManager = manager;
            enemyIndex = index;
        }

        private void Update()
        {
            if (battleManager == null) return;

            var enemies = battleManager.CombatSystem.Enemies;

            if (enemyIndex < 0 || enemyIndex >= enemies.Count)
                return;

            EnemyState enemy = enemies[enemyIndex];

            infoText.text =
                $"{enemy.Name}\nHP: {enemy.Hp} / {enemy.MaxHp}";

            button.interactable = enemy.Hp > 0;
        }

        public void OnClicked()
        {
            battleManager.SelectEnemy(enemyIndex);
        }
    }
}