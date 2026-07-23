using BasketWar.Core;
using UnityEngine;

namespace BasketWar.Runtime.Combat
{
    public interface IDamageable
    {
        TeamId Team { get; }

        Transform TargetTransform { get; }

        int CurrentHealth { get; }

        int MaxHealth { get; }

        bool IsAlive { get; }

        int ApplyDamage(DamageInfo damage);

        int Heal(int amount);
    }
}
