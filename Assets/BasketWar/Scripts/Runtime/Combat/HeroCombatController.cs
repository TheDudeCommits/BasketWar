using System;
using BasketWar.Core;
using BasketWar.Runtime.Player;
using UnityEngine;

namespace BasketWar.Runtime.Combat
{
    [DisallowMultipleComponent]
    public sealed class HeroCombatController : MonoBehaviour
    {
        [SerializeField] private BasketWarInputReader inputReader;
        [SerializeField] private HeroModeController modeController;
        [SerializeField] private HeroHealthAdapter health;
        [SerializeField] private CombatantRegistry registry;
        [SerializeField] private Transform attackOrigin;
        [SerializeField] private CombatProjectile rangedProjectilePrefab;
        [SerializeField, Min(1)] private int meleeDamage = 18;
        [SerializeField, Min(0.1f)] private float meleeRange = 2.2f;
        [SerializeField, Min(0.1f)] private float meleeCooldown = 0.65f;
        [SerializeField, Min(1)] private int rangedDamage = 24;
        [SerializeField, Min(0.1f)] private float rangedRange = 8f;
        [SerializeField, Min(0.1f)] private float rangedCooldown = 1.8f;
        [SerializeField, Min(0.1f)] private float rangedProjectileSpeed = 15f;
        [SerializeField] private bool authoritative = true;

        private float _nextMeleeAt;
        private float _nextRangedAt;

        public event Action<IDamageable, int, bool> AttackResolved;
        public event Action<bool> AttackRejected;

        private void OnEnable()
        {
            if (inputReader != null)
            {
                inputReader.PrimaryPressed += OnPrimaryPressed;
                inputReader.SignaturePressed += OnSignaturePressed;
            }
        }

        private void OnDisable()
        {
            if (inputReader != null)
            {
                inputReader.PrimaryPressed -= OnPrimaryPressed;
                inputReader.SignaturePressed -= OnSignaturePressed;
            }
        }

        public void Configure(
            BasketWarInputReader input,
            HeroModeController mode,
            HeroHealthAdapter heroHealth,
            CombatantRegistry combatRegistry,
            Transform origin = null)
        {
            if (isActiveAndEnabled && inputReader != null)
            {
                inputReader.PrimaryPressed -= OnPrimaryPressed;
                inputReader.SignaturePressed -= OnSignaturePressed;
            }

            inputReader = input;
            modeController = mode;
            health = heroHealth;
            registry = combatRegistry;
            attackOrigin = origin != null ? origin : transform;

            if (isActiveAndEnabled && inputReader != null)
            {
                inputReader.PrimaryPressed += OnPrimaryPressed;
                inputReader.SignaturePressed += OnSignaturePressed;
            }
        }

        public void SetAuthority(bool isAuthoritative)
        {
            authoritative = isAuthoritative;
        }

        public bool TryMeleeAttack()
        {
            if (!CanAttack(_nextMeleeAt))
            {
                AttackRejected?.Invoke(false);
                return false;
            }

            Vector3 origin = attackOrigin != null ? attackOrigin.position : transform.position;
            IDamageable target = registry.FindClosestHostile(origin, health.Team, meleeRange);
            if (target == null)
            {
                AttackRejected?.Invoke(false);
                return false;
            }

            _nextMeleeAt = Time.time + meleeCooldown;
            int applied = target.ApplyDamage(new DamageInfo(
                meleeDamage,
                health.Team,
                DamageType.Physical,
                gameObject,
                false));
            AttackResolved?.Invoke(target, applied, false);
            return applied > 0;
        }

        public bool TryRangedAttack()
        {
            if (!CanAttack(_nextRangedAt))
            {
                AttackRejected?.Invoke(true);
                return false;
            }

            Vector3 origin = attackOrigin != null ? attackOrigin.position : transform.position;
            IDamageable target = registry.FindClosestHostile(origin, health.Team, rangedRange);
            if (target == null)
            {
                AttackRejected?.Invoke(true);
                return false;
            }

            _nextRangedAt = Time.time + rangedCooldown;
            DamageInfo damage = new DamageInfo(
                rangedDamage,
                health.Team,
                DamageType.Spell,
                gameObject,
                false);
            if (rangedProjectilePrefab != null)
            {
                CombatProjectile projectile = Instantiate(
                    rangedProjectilePrefab,
                    origin,
                    Quaternion.identity);
                projectile.Initialize(
                    target,
                    registry,
                    damage,
                    rangedProjectileSpeed,
                    0f);
                AttackResolved?.Invoke(target, 0, true);
                return true;
            }

            int applied = target.ApplyDamage(damage);
            AttackResolved?.Invoke(target, applied, true);
            return applied > 0;
        }

        private bool CanAttack(float nextAttackAt)
        {
            return authoritative &&
                   health != null &&
                   health.IsAlive &&
                   registry != null &&
                   modeController != null &&
                   modeController.CurrentMode == HeroMode.Fighting &&
                   Time.time >= nextAttackAt;
        }

        private void OnPrimaryPressed()
        {
            if (modeController != null && modeController.CurrentMode == HeroMode.Fighting)
            {
                TryMeleeAttack();
            }
        }

        private void OnSignaturePressed()
        {
            if (modeController != null && modeController.CurrentMode == HeroMode.Fighting)
            {
                TryRangedAttack();
            }
        }
    }
}
