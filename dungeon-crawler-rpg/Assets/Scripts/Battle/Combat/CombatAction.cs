namespace LostMemories.Combat
{
    // Shared combat enums and immutable player-command payloads used by UI controllers.
    public enum DamageType
    {
        Physical = 0,
        Magic = 1,
        Range = 2
    }

    public enum EnemyPosition
    {
        Front = 0,
        Mid = 1,
        Back = 2
    }

    public enum CombatActionType
    {
        Attack,
        Skill,
        Kimewaza,
        Item,
        SwitchStance
    }

    public enum ItemKind
    {
        Heal,
        AttackBuff,
        SpeedBuff,
        EvasionBuff
    }

    public enum HitQuality
    {
        Full,
        Glancing,
        Blocked,
        Dodged
    }

    public readonly struct CombatAction
    {
        public readonly CombatActionType Type;
        public readonly int TargetIndex;
        public readonly int SkillSlot;
        public readonly int ItemIndex;
        public readonly DamageType Stance;

        private CombatAction(CombatActionType type, int targetIndex, int skillSlot, int itemIndex, DamageType stance)
        {
            Type = type;
            TargetIndex = targetIndex;
            SkillSlot = skillSlot;
            ItemIndex = itemIndex;
            Stance = stance;
        }

        public static CombatAction Attack(int targetIndex)
        {
            return new CombatAction(CombatActionType.Attack, targetIndex, -1, -1, DamageType.Physical);
        }

        public static CombatAction Skill(int skillSlot, int targetIndex = -1)
        {
            return new CombatAction(CombatActionType.Skill, targetIndex, skillSlot, -1, DamageType.Physical);
        }

        public static CombatAction Kimewaza()
        {
            return new CombatAction(CombatActionType.Kimewaza, -1, -1, -1, DamageType.Physical);
        }

        public static CombatAction Item(int itemIndex)
        {
            return new CombatAction(CombatActionType.Item, -1, -1, itemIndex, DamageType.Physical);
        }

        public static CombatAction Switch(DamageType stance)
        {
            return new CombatAction(CombatActionType.SwitchStance, -1, -1, -1, stance);
        }
    }
}
