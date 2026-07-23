using UnityEngine;

namespace BasketWar.Runtime.Combat
{
    public readonly struct FighterRuntimeStats
    {
        public FighterRuntimeStats(
            int maxHealth,
            float attackDamage,
            float attackInterval,
            float attackRange,
            float moveSpeed,
            float splashRadius,
            float projectileSpeed,
            float armor,
            float controlResistance)
        {
            MaxHealth = Mathf.Max(1, maxHealth);
            AttackDamage = Mathf.Max(0f, attackDamage);
            AttackInterval = Mathf.Max(0.1f, attackInterval);
            AttackRange = Mathf.Max(0.1f, attackRange);
            MoveSpeed = Mathf.Max(0f, moveSpeed);
            SplashRadius = Mathf.Max(0f, splashRadius);
            ProjectileSpeed = Mathf.Max(0f, projectileSpeed);
            Armor = Mathf.Clamp01(armor);
            ControlResistance = Mathf.Clamp01(controlResistance);
        }

        public int MaxHealth { get; }

        public float AttackDamage { get; }

        public float AttackInterval { get; }

        public float AttackRange { get; }

        public float MoveSpeed { get; }

        public float SplashRadius { get; }

        public float ProjectileSpeed { get; }

        public float Armor { get; }

        public float ControlResistance { get; }
    }
}
