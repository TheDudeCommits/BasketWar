using BasketWar.Core;
using UnityEngine;

namespace BasketWar.Runtime.Combat
{
    public readonly struct DamageInfo
    {
        public DamageInfo(
            int amount,
            TeamId sourceTeam,
            DamageType type,
            GameObject source = null,
            bool isFighterDamage = false)
        {
            Amount = Mathf.Max(0, amount);
            SourceTeam = sourceTeam;
            Type = type;
            Source = source;
            IsFighterDamage = isFighterDamage;
        }

        public int Amount { get; }

        public TeamId SourceTeam { get; }

        public DamageType Type { get; }

        public GameObject Source { get; }

        public bool IsFighterDamage { get; }
    }
}
