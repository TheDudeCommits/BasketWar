using System;
using UnityEngine;

namespace BasketWar.Runtime.Combat
{
    [Serializable]
    public sealed class FighterArchetypeDefinition
    {
        [SerializeField] private string contentId;
        [SerializeField] private string displayName;
        [SerializeField] private int cost;
        [SerializeField] private int cardBodyCount = 1;
        [SerializeField] private int spawnQuantity = 1;
        [SerializeField] private int slotCostPerSpawn = 1;
        [SerializeField] private int baseHealth = 100;
        [SerializeField] private float attackDamage = 15f;
        [SerializeField] private float attackInterval = 1f;
        [SerializeField] private float attackRange = 1.5f;
        [SerializeField] private float moveSpeed = 3.5f;
        [SerializeField] private float splashRadius;
        [SerializeField] private float projectileSpeed = 13f;
        [SerializeField, Range(0f, 0.8f)] private float armor;
        [SerializeField, Range(0f, 0.8f)] private float controlResistance;
        [SerializeField] private FighterTrait traits;
        [SerializeField] private float tierTwoHealthMultiplier = 1.2f;
        [SerializeField] private float tierTwoDamageMultiplier = 1.16f;
        [SerializeField] private float tierThreeHealthMultiplier = 1.15f;
        [SerializeField] private float tierThreeDamageMultiplier = 1.15f;

        public string ContentId
        {
            get { return contentId; }
        }

        public string DisplayName
        {
            get { return displayName; }
        }

        public int Cost
        {
            get { return cost; }
        }

        public int CardBodyCount
        {
            get { return cardBodyCount; }
        }

        public int SpawnQuantity
        {
            get { return spawnQuantity; }
        }

        public int SlotCostPerSpawn
        {
            get { return slotCostPerSpawn; }
        }

        public FighterTrait Traits
        {
            get { return traits; }
        }

        public FighterArchetypeDefinition(
            string contentId,
            string displayName,
            int cost,
            int cardBodyCount,
            int spawnQuantity,
            int slotCostPerSpawn,
            int baseHealth,
            float attackDamage,
            float attackInterval,
            float attackRange,
            float moveSpeed,
            FighterTrait traits,
            float splashRadius = 0f,
            float projectileSpeed = 13f,
            float armor = 0f,
            float controlResistance = 0f,
            float tierTwoHealthMultiplier = 1.2f,
            float tierTwoDamageMultiplier = 1.16f,
            float tierThreeHealthMultiplier = 1.15f,
            float tierThreeDamageMultiplier = 1.15f)
        {
            if (string.IsNullOrWhiteSpace(contentId))
            {
                throw new ArgumentException("A stable fighter content id is required.", nameof(contentId));
            }

            this.contentId = contentId;
            this.displayName = displayName;
            this.cost = Mathf.Max(0, cost);
            this.cardBodyCount = Mathf.Max(1, cardBodyCount);
            this.spawnQuantity = Mathf.Max(1, spawnQuantity);
            this.slotCostPerSpawn = Mathf.Max(1, slotCostPerSpawn);
            this.baseHealth = Mathf.Max(1, baseHealth);
            this.attackDamage = Mathf.Max(0f, attackDamage);
            this.attackInterval = Mathf.Max(0.1f, attackInterval);
            this.attackRange = Mathf.Max(0.1f, attackRange);
            this.moveSpeed = Mathf.Max(0f, moveSpeed);
            this.traits = traits;
            this.splashRadius = Mathf.Max(0f, splashRadius);
            this.projectileSpeed = Mathf.Max(0f, projectileSpeed);
            this.armor = Mathf.Clamp01(armor);
            this.controlResistance = Mathf.Clamp01(controlResistance);
            this.tierTwoHealthMultiplier = Mathf.Max(1f, tierTwoHealthMultiplier);
            this.tierTwoDamageMultiplier = Mathf.Max(1f, tierTwoDamageMultiplier);
            this.tierThreeHealthMultiplier = Mathf.Max(1f, tierThreeHealthMultiplier);
            this.tierThreeDamageMultiplier = Mathf.Max(1f, tierThreeDamageMultiplier);
        }

        public FighterRuntimeStats ResolveStats(int tier)
        {
            tier = Mathf.Clamp(tier, 1, 3);
            float healthMultiplier = tier >= 2 ? tierTwoHealthMultiplier : 1f;
            float damageMultiplier = tier >= 2 ? tierTwoDamageMultiplier : 1f;
            if (tier >= 3)
            {
                healthMultiplier *= tierThreeHealthMultiplier;
                damageMultiplier *= tierThreeDamageMultiplier;
            }

            float resolvedSplash = splashRadius;
            float resolvedInterval = attackInterval;
            if (tier >= 3 && (traits & FighterTrait.Siege) != 0)
            {
                resolvedInterval *= 0.84f;
            }

            if (tier >= 2 && (traits & FighterTrait.Splash) != 0)
            {
                resolvedSplash *= 1.18f;
            }

            return new FighterRuntimeStats(
                Mathf.RoundToInt(baseHealth * healthMultiplier),
                attackDamage * damageMultiplier,
                resolvedInterval,
                attackRange,
                moveSpeed,
                resolvedSplash,
                projectileSpeed,
                armor,
                controlResistance);
        }
    }
}
