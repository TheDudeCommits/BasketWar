using System;
using BasketWar.Core;
using BasketWar.Gameplay;
using UnityEngine;

namespace BasketWar.Runtime.Combat
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CombatStatusController))]
    public sealed class HeroHealthAdapter : MonoBehaviour, IDamageable
    {
        [SerializeField] private TeamId team = TeamId.Red;
        [SerializeField, Range(0, 1)] private int heroSlot;
        [SerializeField, Range(0f, 0.5f)] private float startingFighterDamageResistance;

        private HeroState _state;
        private MatchState _match;
        private float _fighterDamageResistance;
        private float _leadLacedImmuneUntil;

        public event Action<HeroHealthAdapter, int> Damaged;
        public event Action<HeroHealthAdapter, int> Healed;
        public event Action<HeroHealthAdapter> HealthChanged;
        public event Action<HeroHealthAdapter> Defeated;

        public TeamId Team
        {
            get { return _state != null ? _state.Team : team; }
        }

        public int HeroSlot
        {
            get { return _state != null ? _state.SlotIndex : heroSlot; }
        }

        public Transform TargetTransform
        {
            get { return transform; }
        }

        public int CurrentHealth
        {
            get { return State.CurrentHealth; }
        }

        public int MaxHealth
        {
            get { return State.MaxHealth; }
        }

        public bool IsAlive
        {
            get { return !State.IsKnockedOut; }
        }

        public float FighterDamageResistance
        {
            get { return _fighterDamageResistance; }
        }

        public HeroState State
        {
            get
            {
                if (_state == null)
                {
                    _state = new HeroState(team, heroSlot);
                    _fighterDamageResistance = startingFighterDamageResistance;
                }

                return _state;
            }
        }

        public CombatStatusController Statuses { get; private set; }

        private void Awake()
        {
            Statuses = GetComponent<CombatStatusController>();
            _ = State;
        }

        public void Initialize(HeroState state)
        {
            _match = null;
            InitializeState(state);
        }

        public void Initialize(MatchState match, TeamId heroTeam, int slotIndex)
        {
            _match = match ?? throw new ArgumentNullException(nameof(match));
            InitializeState(match.GetTeam(heroTeam).GetHero(slotIndex));
        }

        public int ApplyDamage(DamageInfo damage)
        {
            if (!IsAlive || damage.Amount <= 0 || damage.SourceTeam == Team)
            {
                return 0;
            }

            int amount = damage.Amount;
            if (damage.IsFighterDamage && _fighterDamageResistance > 0f)
            {
                amount = Mathf.Max(1, Mathf.RoundToInt(amount * (1f - _fighterDamageResistance)));
            }

            int previousHealth = State.CurrentHealth;
            if (_match != null)
            {
                if (!_match.TryDamageHero(Team, HeroSlot, amount))
                {
                    return 0;
                }
            }
            else
            {
                State.ApplyDamage(amount);
            }

            int applied = previousHealth - State.CurrentHealth;
            if (applied <= 0)
            {
                return 0;
            }

            Damaged?.Invoke(this, applied);
            HealthChanged?.Invoke(this);
            if (!IsAlive)
            {
                Defeated?.Invoke(this);
            }

            return applied;
        }

        public int Heal(int amount)
        {
            int applied = State.Heal(Mathf.Max(0, amount));
            if (applied > 0)
            {
                Healed?.Invoke(this, applied);
                HealthChanged?.Invoke(this);
            }

            return applied;
        }

        public int UpgradeMaxHealth(int amount)
        {
            int applied = State.UpgradeMaxHealth(amount);
            if (applied > 0)
            {
                HealthChanged?.Invoke(this);
            }

            return applied;
        }

        public void UpgradeFighterDamageResistance(float additionalResistance)
        {
            if (additionalResistance < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(additionalResistance));
            }

            _fighterDamageResistance = Mathf.Clamp(_fighterDamageResistance + additionalResistance, 0f, 0.5f);
        }

        public bool CanReceiveLeadLacedSlow(float now)
        {
            return IsAlive && now >= _leadLacedImmuneUntil;
        }

        public bool TryApplyLeadLacedSlow(float slowFraction, float duration, float now)
        {
            if (!CanReceiveLeadLacedSlow(now))
            {
                return false;
            }

            Statuses.ApplySlow(slowFraction, duration, now);
            _leadLacedImmuneUntil = now + 8f;
            return true;
        }

        private void InitializeState(HeroState state)
        {
            _state = state ?? throw new ArgumentNullException(nameof(state));
            team = state.Team;
            heroSlot = state.SlotIndex;
            _fighterDamageResistance = startingFighterDamageResistance;
            _leadLacedImmuneUntil = 0f;
            Statuses = GetComponent<CombatStatusController>();
            HealthChanged?.Invoke(this);
        }
    }
}
