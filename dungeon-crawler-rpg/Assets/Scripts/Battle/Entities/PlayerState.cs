using System;
using System.Collections.Generic;

namespace LostMemories.Combat
{
    // Serializable runtime state for the player, including persistent progression and temporary battle buffs.
    [Serializable]
    public sealed class PlayerState
    {
        public int Level = 1;
        public int Experience;
        public int NextExperience = 100;
        public int GrowthPoints;
        public int Gold = 200;
        public int ClearedFloor;

        public int MaxHp = 200;
        public int Hp = 200;
        public int Attack = 30;
        public int Defense = 5;
        public int Speed = 10;
        public int Accuracy = 85;
        public int Evasion = 10;

        public DamageType ActiveStance = DamageType.Physical;
        public int SkillPoints;
        public int MaxSkillPoints = 3;
        public int Gauge;
        public int MaxGauge = 1000;

        public int ShieldCharges;
        public int ShieldTurns;
        public int TauntedEnemyIndex = -1;
        public float DefenseDebuffMultiplier = 1f;
        public int DefenseDebuffTurns;
        public float AttackBuffMultiplier = 1f;
        public int AttackBuffTurns;
        public int SpeedBuff;
        public int SpeedBuffTurns;
        public int EvasionBuff;
        public int EvasionBuffTurns;
        public int SuppressedTurns;

        public int AttackBuffFlat { get; set; }
        
        public bool BurstPending { get; set; }

        public int[] Loadout = { 0, 1, 2 };
        public List<ItemStack> Bag = new List<ItemStack>();

        public int EffectiveSpeed => Speed + SpeedBuff;
        public int EffectiveEvasion => Evasion + EvasionBuff;

        public void ResetBattleState()
        {
            SkillPoints = 0;
            ShieldCharges = 0;
            ShieldTurns = 0;
            TauntedEnemyIndex = -1;
            DefenseDebuffMultiplier = 1f;
            DefenseDebuffTurns = 0;
            AttackBuffMultiplier = 1f;
            AttackBuffTurns = 0;
            SpeedBuff = 0;
            SpeedBuffTurns = 0;
            EvasionBuff = 0;
            EvasionBuffTurns = 0;
            SuppressedTurns = 0;
        }
    }
}
