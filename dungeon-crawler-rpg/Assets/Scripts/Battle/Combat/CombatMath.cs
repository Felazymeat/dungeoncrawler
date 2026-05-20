using System;

namespace LostMemories.Combat
{
    // Pure combat formulas ported from the prototype, including defense, positioning, and accuracy rolls.
    public static class CombatMath
    {
        public const float GlancingMultiplier = 0.6f;

        public static float DefensePercent(float defense)
        {
            return defense / (defense + 100f);
        }

        public static float PositionMultiplier(EnemyPosition position, DamageType type)
        {
            if (position == EnemyPosition.Front && type == DamageType.Physical)
            {
                return 2f;
            }

            if (position == EnemyPosition.Mid && type == DamageType.Magic)
            {
                return 2f;
            }

            if (position == EnemyPosition.Back && type == DamageType.Range)
            {
                return 2f;
            }

            if (position == EnemyPosition.Front && type != DamageType.Physical)
            {
                return 0.5f;
            }

            if (position == EnemyPosition.Mid && type != DamageType.Magic)
            {
                return 0.5f;
            }

            if (position == EnemyPosition.Back && type != DamageType.Range)
            {
                return 0.5f;
            }

            return 1f;
        }

        public static int DamageToEnemy(float attack, DamageType type, EnemyState enemy)
        {
            float defensePercent = DefensePercent(enemy.Defense * enemy.DefenseDebuffMultiplier);
            float baseDamage;

            if (type == DamageType.Physical)
            {
                baseDamage = attack * 0.95f * (1f - defensePercent);
            }
            else if (type == DamageType.Magic)
            {
                baseDamage = attack * 0.8f * (1f - defensePercent * 0.5f);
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

        public static int FloorToInt(float value)
        {
            return (int)Math.Floor(value);
        }
    }
}
