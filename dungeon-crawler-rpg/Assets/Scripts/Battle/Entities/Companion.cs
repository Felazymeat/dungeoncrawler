using System;

namespace LostMemories.Combat
{
    // Serializable companion/loadout data for stances and skills.
    [Serializable]
    public sealed class Companion
    {
        public string Name;
        public string Bio;
        public string Weapon;
        public string Skill;
        public string SkillDescription;
        public DamageType Type;
        public int SkillPointCost;
        public bool Unlocked;

        public Companion(
            string name,
            string bio,
            string weapon,
            string skill,
            string skillDescription,
            DamageType type,
            int skillPointCost,
            bool unlocked)
        {
            Name = name;
            Bio = bio;
            Weapon = weapon;
            Skill = skill;
            SkillDescription = skillDescription;
            Type = type;
            SkillPointCost = skillPointCost;
            Unlocked = unlocked;
        }
    }
}
