using System.Collections.Generic;
using BasketWar.Core;
using UnityEngine;

namespace BasketWar.Runtime.Combat
{
    [DisallowMultipleComponent]
    public sealed class CombatProjectile : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float lifetime = 4f;

        private IDamageable _target;
        private CombatantRegistry _registry;
        private DamageInfo _damage;
        private float _speed;
        private float _splashRadius;
        private float _expiresAt;

        public void Initialize(
            IDamageable target,
            CombatantRegistry registry,
            DamageInfo damage,
            float speed,
            float splashRadius)
        {
            _target = target;
            _registry = registry;
            _damage = damage;
            _speed = Mathf.Max(0.1f, speed);
            _splashRadius = Mathf.Max(0f, splashRadius);
            _expiresAt = Time.time + lifetime;
        }

        private void Update()
        {
            if (!IsTargetValid(_target) || Time.time >= _expiresAt)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 destination = _target.TargetTransform.position;
            transform.position = Vector3.MoveTowards(
                transform.position,
                destination,
                _speed * Time.deltaTime);

            if ((destination - transform.position).sqrMagnitude > 0.08f)
            {
                return;
            }

            IDamageable primaryTarget = _target;
            primaryTarget.ApplyDamage(_damage);
            if (_splashRadius > 0f && _registry != null)
            {
                ApplySplash(primaryTarget, destination);
            }

            Destroy(gameObject);
        }

        private void ApplySplash(IDamageable primaryTarget, Vector3 center)
        {
            float radiusSquared = _splashRadius * _splashRadius;
            IReadOnlyList<TroopCombatant> troops = _registry.Troops;
            for (int index = troops.Count - 1; index >= 0; index--)
            {
                TroopCombatant troop = troops[index];
                if (troop == null ||
                    !troop.IsAlive ||
                    troop.Team == _damage.SourceTeam ||
                    ReferenceEquals(troop, primaryTarget))
                {
                    continue;
                }

                if ((troop.TargetTransform.position - center).sqrMagnitude <= radiusSquared)
                {
                    troop.ApplyDamage(new DamageInfo(
                        Mathf.Max(1, Mathf.RoundToInt(_damage.Amount * 0.6f)),
                        _damage.SourceTeam,
                        _damage.Type,
                        _damage.Source,
                        _damage.IsFighterDamage));
                }
            }
        }

        private static bool IsTargetValid(IDamageable target)
        {
            if (target == null || !target.IsAlive)
            {
                return false;
            }

            Object unityObject = target as Object;
            return unityObject == null || unityObject;
        }
    }
}
