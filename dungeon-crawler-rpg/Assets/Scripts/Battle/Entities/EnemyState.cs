using System;

namespace LostMemories.Combat
{
    // Serializable runtime state for enemies and bosses during combat.
    [Serializable]
    public sealed class EnemyState
    {
        public string Name;
        public EnemyPosition Position;
        public DamageType DamageType;
        public int Hp;
        public int MaxHp;
        public int Attack;
        public int Defense;
        public int Speed;
        public int Accuracy;
        public int Evasion;
        public int MaxMagicPoints;

        public bool Charging;
        public bool LockedOn;
        public bool Taunting;
        public bool IsBoss;
        public int ChargeMultiplier = 20;
        public int TauntTurns;
        public int Phase = 1;
        public float AttackBuff = 1f;
        public int AttackBuffTurns;
        public float DefenseDebuffMultiplier = 1f;
        public int DefenseDebuffTurns;

        public EnemyState(
            string name,
            EnemyPosition position,
            DamageType damageType,
            int hp,
            int attack,
            int defense,
            int speed,
            int accuracy,
            int evasion,
            int maxMagicPoints = 0)
        {
            Name = name;
            Position = position;
            DamageType = damageType;
            Hp = hp;
            MaxHp = hp;
            Attack = attack;
            Defense = defense;
            Speed = speed;
            Accuracy = accuracy;
            Evasion = evasion;
            MaxMagicPoints = maxMagicPoints;
        }
    }
}
