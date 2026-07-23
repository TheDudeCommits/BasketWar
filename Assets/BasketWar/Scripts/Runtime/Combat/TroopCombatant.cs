using System;
using System.Collections;
using System.Collections.Generic;
using BasketWar.Core;
using UnityEngine;

namespace BasketWar.Runtime.Combat
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CombatStatusController))]
    public sealed class TroopCombatant : MonoBehaviour, IDamageable
    {
        [Header("Optional presentation")]
        [SerializeField] private Transform projectileOrigin;
        [SerializeField] private CombatProjectile projectilePrefab;
        [SerializeField] private Renderer[] renderersToHide;
        [SerializeField] private Collider[] collidersToDisable;

        [Header("Decision cadence")]
        [SerializeField, Min(0.1f)] private float targetScanInterval = 0.25f;
        [SerializeField, Min(1f)] private float acquisitionRange = 14f;
        [SerializeField, Min(0.1f)] private float stoppingPadding = 0.15f;

        private FighterArchetypeDefinition _definition;
        private FighterRuntimeStats _stats;
        private CombatantRegistry _registry;
        private IDamageable _target;
        private Vector3 _objectivePoint;
        private Vector3 _returnPoint;
        private int _currentHealth;
        private int _barrier;
        private int _tier;
        private int _slotCost;
        private float _nextAttackAt;
        private float _nextScanAt;
        private float _nextSupportPulseAt;
        private float _nextSpecialAt;
        private bool _initialized;
        private bool _authoritative;
        private bool _temporarilyRemoved;
        private bool _removalReported;
        private bool _revenantReviveUsed;

        public event Action<TroopCombatant, int> Damaged;
        public event Action<TroopCombatant, int> Healed;
        public event Action<TroopCombatant> Upgraded;
        public event Action<TroopCombatant> TemporarilyRemoved;
        public event Action<TroopCombatant> Returned;
        public event Action<TroopCombatant> Removed;

        public TeamId Team { get; private set; }

        public int OwnerHeroSlot { get; private set; }

        public string FighterContentId
        {
            get { return _definition != null ? _definition.ContentId : string.Empty; }
        }

        public int SquadId { get; private set; }

        public LaneId Lane { get; private set; }

        public FighterTrait Traits
        {
            get { return _definition != null ? _definition.Traits : FighterTrait.None; }
        }

        public int Tier
        {
            get { return _tier; }
        }

        public int SlotCost
        {
            get { return _slotCost; }
        }

        public Transform TargetTransform
        {
            get { return transform; }
        }

        public int CurrentHealth
        {
            get { return _currentHealth; }
        }

        public int MaxHealth
        {
            get { return _stats.MaxHealth; }
        }

        public int CurrentBarrier
        {
            get { return _barrier; }
        }

        public bool IsAlive
        {
            get { return _initialized && !_temporarilyRemoved && _currentHealth > 0; }
        }

        public CombatStatusController Statuses { get; private set; }

        private void Awake()
        {
            Statuses = GetComponent<CombatStatusController>();
        }

        private void OnDestroy()
        {
            _registry?.Unregister(this);
            ReportRemoved(true);
        }

        public void Initialize(
            FighterArchetypeDefinition definition,
            TeamId team,
            int ownerHeroSlot,
            int squadId,
            LaneId lane,
            int tier,
            int slotCost,
            Vector3 objectivePoint,
            Vector3 returnPoint,
            CombatantRegistry registry,
            bool authoritative)
        {
            _definition = definition ?? throw new ArgumentNullException(nameof(definition));
            Team = team;
            OwnerHeroSlot = ownerHeroSlot;
            SquadId = squadId;
            Lane = lane;
            _tier = Mathf.Clamp(tier, 1, 3);
            _slotCost = Mathf.Max(1, slotCost);
            _stats = definition.ResolveStats(_tier);
            _currentHealth = _stats.MaxHealth;
            _barrier = 0;
            _objectivePoint = objectivePoint;
            _returnPoint = returnPoint;
            _registry = registry;
            _authoritative = authoritative;
            _initialized = true;
            _temporarilyRemoved = false;
            _removalReported = false;
            Statuses = GetComponent<CombatStatusController>();
            Statuses.ResetAll();
            _nextScanAt = Time.time + Mathf.Abs((squadId + ownerHeroSlot) % 7) * 0.025f;
            _registry?.Register(this);
        }

        public void SetAuthority(bool authoritative)
        {
            _authoritative = authoritative;
        }

        public bool UpgradeToNextTier()
        {
            if (!IsAlive || _tier >= 3)
            {
                return false;
            }

            FighterRuntimeStats previous = _stats;
            _tier++;
            _stats = _definition.ResolveStats(_tier);
            _currentHealth = Mathf.Min(
                _stats.MaxHealth,
                _currentHealth + Mathf.Max(0, _stats.MaxHealth - previous.MaxHealth));
            Upgraded?.Invoke(this);
            return true;
        }

        public int ApplyDamage(DamageInfo damage)
        {
            if (!IsAlive || damage.Amount <= 0 || damage.SourceTeam == Team)
            {
                return 0;
            }

            float mitigation = damage.Type == DamageType.Pure ? 0f : _stats.Armor;
            int resolved = Mathf.Max(1, Mathf.RoundToInt(damage.Amount * (1f - mitigation)));
            int barrierAbsorbed = Mathf.Min(_barrier, resolved);
            _barrier -= barrierAbsorbed;
            resolved -= barrierAbsorbed;
            if (resolved <= 0)
            {
                Damaged?.Invoke(this, barrierAbsorbed);
                return barrierAbsorbed;
            }

            int applied = Mathf.Min(_currentHealth, resolved);
            if (applied >= _currentHealth && TryInterceptDefeat())
            {
                return barrierAbsorbed + applied;
            }

            _currentHealth -= applied;
            Damaged?.Invoke(this, applied);
            if (_currentHealth <= 0)
            {
                Defeat();
            }

            return barrierAbsorbed + applied;
        }

        public int Heal(int amount)
        {
            if (!IsAlive || amount <= 0)
            {
                return 0;
            }

            int previous = _currentHealth;
            _currentHealth = Mathf.Min(_stats.MaxHealth, _currentHealth + amount);
            int applied = _currentHealth - previous;
            if (applied > 0)
            {
                Healed?.Invoke(this, applied);
            }

            return applied;
        }

        public int GrantBarrier(int amount)
        {
            if (!IsAlive || amount <= 0)
            {
                return 0;
            }

            int previous = _barrier;
            _barrier = Mathf.Max(_barrier, amount);
            return _barrier - previous;
        }

        public int RemoveBarrier(int amount)
        {
            if (amount <= 0)
            {
                return 0;
            }

            int removed = Mathf.Min(_barrier, amount);
            _barrier -= removed;
            return removed;
        }

        private void Update()
        {
            if (!_authoritative || !IsAlive)
            {
                return;
            }

            float now = Time.time;
            Statuses.Tick(now);
            if (Statuses.IsStunned)
            {
                return;
            }

            RunSupportBehavior(now);
            if (now >= _nextScanAt || !IsTargetValid(_target))
            {
                _nextScanAt = now + targetScanInterval;
                _target = SelectTarget();
            }

            if (!IsTargetValid(_target))
            {
                MoveTowards(_objectivePoint);
                return;
            }

            Vector3 delta = _target.TargetTransform.position - transform.position;
            delta.y = 0f;
            float attackRange = _stats.AttackRange * Statuses.RangeMultiplier;
            if (delta.sqrMagnitude <= attackRange * attackRange)
            {
                TryAttack(now);
            }
            else
            {
                MoveTowards(_target.TargetTransform.position);
            }
        }

        private IDamageable SelectTarget()
        {
            if ((_definition.Traits & FighterTrait.Healer) != 0)
            {
                TroopCombatant injured = _registry?.FindMostInjuredAlly(
                    this,
                    _stats.AttackRange * Statuses.RangeMultiplier);
                if (injured != null)
                {
                    return injured;
                }
            }

            return _registry?.FindClosestHostile(
                this,
                acquisitionRange * Statuses.RangeMultiplier);
        }

        private void TryAttack(float now)
        {
            if (now < _nextAttackAt || !IsTargetValid(_target))
            {
                return;
            }

            float attackSpeed = Mathf.Max(0.1f, Statuses.AttackSpeedMultiplier);
            _nextAttackAt = now + _stats.AttackInterval / attackSpeed;

            if ((_definition.Traits & FighterTrait.Healer) != 0 && _target.Team == Team)
            {
                _target.Heal(Mathf.Max(1, Mathf.RoundToInt(_stats.AttackDamage)));
                return;
            }

            int damageAmount = Mathf.Max(1, Mathf.RoundToInt(_stats.AttackDamage));
            DamageType damageType =
                (_definition.Traits & (FighterTrait.Healer | FighterTrait.TerrainControl)) != 0
                    ? DamageType.Spell
                    : DamageType.Physical;
            DamageInfo damage = new DamageInfo(damageAmount, Team, damageType, gameObject, true);

            if ((_definition.Traits & FighterTrait.Ranged) != 0 && projectilePrefab != null)
            {
                Vector3 origin = projectileOrigin != null ? projectileOrigin.position : transform.position;
                CombatProjectile projectile = Instantiate(
                    projectilePrefab,
                    origin,
                    Quaternion.identity);
                projectile.Initialize(
                    _target,
                    _registry,
                    damage,
                    _stats.ProjectileSpeed,
                    _stats.SplashRadius);
            }
            else
            {
                _target.ApplyDamage(damage);
                if (_stats.SplashRadius > 0f)
                {
                    ApplyImmediateSplash(_target.TargetTransform.position, _target, damage);
                }
            }

            ApplyOnHitSpecial(now);
        }

        private void ApplyImmediateSplash(Vector3 center, IDamageable primaryTarget, DamageInfo damage)
        {
            if (_registry == null)
            {
                return;
            }

            float radiusSquared = _stats.SplashRadius * _stats.SplashRadius;
            IReadOnlyList<TroopCombatant> troops = _registry.Troops;
            for (int index = troops.Count - 1; index >= 0; index--)
            {
                TroopCombatant troop = troops[index];
                if (troop == null ||
                    !troop.IsAlive ||
                    troop.Team == Team ||
                    ReferenceEquals(troop, primaryTarget))
                {
                    continue;
                }

                if ((troop.transform.position - center).sqrMagnitude <= radiusSquared)
                {
                    troop.ApplyDamage(new DamageInfo(
                        Mathf.Max(1, Mathf.RoundToInt(damage.Amount * 0.6f)),
                        Team,
                        damage.Type,
                        gameObject,
                        true));
                }
            }
        }

        private void ApplyOnHitSpecial(float now)
        {
            TroopCombatant targetTroop = _target as TroopCombatant;
            if (targetTroop == null || !targetTroop.IsAlive)
            {
                return;
            }

            if (_definition.ContentId == FighterCatalogDefaults.ChainNetter && now >= _nextSpecialAt)
            {
                _nextSpecialAt = now + (_tier >= 2 ? 6.5f : 6f);
                targetTroop.Statuses.ApplyStun(_tier >= 2 ? 1.5f : 1.2f, now);
            }
            else if (_definition.ContentId == FighterCatalogDefaults.BackboardColossus && _tier >= 3)
            {
                targetTroop.Statuses.ApplySlow(0.2f, 2.5f, now);
            }
            else if (_definition.ContentId == FighterCatalogDefaults.Paintshaper)
            {
                targetTroop.Statuses.ApplySlow(0.18f, 2f, now);
            }
        }

        private void RunSupportBehavior(float now)
        {
            if (_registry == null || now < _nextSupportPulseAt)
            {
                return;
            }

            if (_definition.ContentId == FighterCatalogDefaults.VictoryDrummer)
            {
                _nextSupportPulseAt = now + 1f;
                ApplyAuraHaste(5f + (_tier - 1) * 0.5f, 0.1f, 0.15f, 1.2f, now);
            }
            else if (_definition.ContentId == FighterCatalogDefaults.LanternMonk)
            {
                _nextSupportPulseAt = now + (_tier >= 3 ? 7f : 8f);
                int cleaned = 0;
                IReadOnlyList<TroopCombatant> troops = _registry.Troops;
                int maximum = _tier >= 2 ? 5 : 3;
                for (int index = 0; index < troops.Count && cleaned < maximum; index++)
                {
                    TroopCombatant ally = troops[index];
                    if (ally == null || !ally.IsAlive || ally.Team != Team)
                    {
                        continue;
                    }

                    if ((ally.transform.position - transform.position).sqrMagnitude <= 36f)
                    {
                        ally.Statuses.CleanseNegative(_tier >= 3 ? 1.5f : 0f, now);
                        cleaned++;
                    }
                }
            }
        }

        private void ApplyAuraHaste(
            float radius,
            float moveFraction,
            float attackFraction,
            float duration,
            float now)
        {
            float radiusSquared = radius * radius;
            IReadOnlyList<TroopCombatant> troops = _registry.Troops;
            for (int index = 0; index < troops.Count; index++)
            {
                TroopCombatant ally = troops[index];
                if (ally == null || !ally.IsAlive || ally.Team != Team)
                {
                    continue;
                }

                if ((ally.transform.position - transform.position).sqrMagnitude <= radiusSquared)
                {
                    ally.Statuses.ApplyHaste(moveFraction, attackFraction, duration, now);
                }
            }
        }

        private void MoveTowards(Vector3 destination)
        {
            Vector3 delta = destination - transform.position;
            delta.y = 0f;
            if (delta.sqrMagnitude <= stoppingPadding * stoppingPadding)
            {
                return;
            }

            Vector3 movement =
                delta.normalized *
                (_stats.MoveSpeed * Statuses.MoveSpeedMultiplier * Time.deltaTime);
            if (movement.sqrMagnitude > delta.sqrMagnitude)
            {
                movement = delta;
            }

            transform.position += movement;
            if (movement.sqrMagnitude > 0.0001f)
            {
                transform.forward = movement.normalized;
            }
        }

        private bool TryInterceptDefeat()
        {
            if (_registry != null &&
                _registry.TryConsumeSubstitution(
                    Team,
                    out float returnHealthFraction,
                    out float speedBoostFraction))
            {
                StartCoroutine(ReturnAfterDelay(
                    3f,
                    returnHealthFraction,
                    speedBoostFraction,
                    true));
                return true;
            }

            if ((_definition.Traits & FighterTrait.Revives) != 0 && !_revenantReviveUsed)
            {
                _revenantReviveUsed = true;
                float returnFraction = _tier >= 2 ? 0.55f : 0.45f;
                StartCoroutine(ReturnAfterDelay(_tier >= 3 ? 2f : 2.5f, returnFraction, 0f, false));
                return true;
            }

            return false;
        }

        private IEnumerator ReturnAfterDelay(
            float delay,
            float returnHealthFraction,
            float speedBoostFraction,
            bool returnToBaseline)
        {
            _temporarilyRemoved = true;
            _target = null;
            _registry?.Unregister(this);
            SetPresentationEnabled(false);
            TemporarilyRemoved?.Invoke(this);

            yield return new WaitForSeconds(delay);

            if (returnToBaseline)
            {
                transform.position = _returnPoint;
            }

            _currentHealth = Mathf.Max(1, Mathf.RoundToInt(_stats.MaxHealth * returnHealthFraction));
            _temporarilyRemoved = false;
            SetPresentationEnabled(true);
            _registry?.Register(this);
            if (speedBoostFraction > 0f)
            {
                Statuses.ApplyHaste(speedBoostFraction, 0f, 3f);
            }

            Returned?.Invoke(this);
        }

        private void Defeat()
        {
            _target = null;
            _registry?.Unregister(this);
            ReportRemoved();
            Destroy(gameObject, 0.05f);
        }

        private void ReportRemoved(bool force = false)
        {
            if (!_initialized || _removalReported || (_temporarilyRemoved && !force))
            {
                return;
            }

            _removalReported = true;
            Removed?.Invoke(this);
        }

        private void SetPresentationEnabled(bool enabled)
        {
            if (renderersToHide != null)
            {
                for (int index = 0; index < renderersToHide.Length; index++)
                {
                    if (renderersToHide[index] != null)
                    {
                        renderersToHide[index].enabled = enabled;
                    }
                }
            }

            if (collidersToDisable != null)
            {
                for (int index = 0; index < collidersToDisable.Length; index++)
                {
                    if (collidersToDisable[index] != null)
                    {
                        collidersToDisable[index].enabled = enabled;
                    }
                }
            }
        }

        private static bool IsTargetValid(IDamageable target)
        {
            if (target == null || !target.IsAlive)
            {
                return false;
            }

            UnityEngine.Object unityObject = target as UnityEngine.Object;
            return unityObject == null || unityObject;
        }
    }
}
