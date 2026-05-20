using System.Collections.Generic;

namespace LostMemories.Combat
{
    // Result objects returned after each resolved action so presentation code can update logs, UI, and animations.
    public readonly struct TurnEntry
    {
        public readonly bool IsPlayer;
        public readonly int EnemyIndex;
        public readonly int Speed;

        public TurnEntry(bool isPlayer, int enemyIndex, int speed)
        {
            IsPlayer = isPlayer;
            EnemyIndex = enemyIndex;
            Speed = speed;
        }
    }

    public sealed class DamageResult
    {
        public int Damage;
        public HitQuality HitQuality = HitQuality.Full;
        public int Roll;
        public int EffectiveAccuracy;
        public bool IsWeak;
        public bool IsResisted;
        public bool Killed;
        public DamageType Type;

        public string HitLabel => HitQuality == HitQuality.Glancing ? "Glancing blow" : "Full hit";
    }

    public sealed class CombatResult
    {
        public bool TurnUsed;
        public bool BattleWon;
        public bool BattleLost;
        public List<DamageResult> DamageResults = new List<DamageResult>();
        public List<string> Logs = new List<string>();

        public void AddLog(string message)
        {
            Logs.Add(message);
        }
    }
}
