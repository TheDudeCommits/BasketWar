using System;
using UnityEngine;

namespace BasketWar.Runtime.Combat
{
    [DisallowMultipleComponent]
    public sealed class CombatStatusController : MonoBehaviour
    {
        private float _slowUntil;
        private float _slowMultiplier = 1f;
        private float _moveHasteUntil;
        private float _moveHasteMultiplier = 1f;
        private float _attackHasteUntil;
        private float _attackHasteMultiplier = 1f;
        private float _rangePenaltyUntil;
        private float _rangeMultiplier = 1f;
        private float _stunnedUntil;
        private float _controlImmuneUntil;
        private float _hardControlResistanceUntil;
        private bool _wasStunned;

        public event Action Changed;

        public float MoveSpeedMultiplier { get; private set; } = 1f;

        public float AttackSpeedMultiplier { get; private set; } = 1f;

        public float RangeMultiplier { get; private set; } = 1f;

        public bool IsStunned { get; private set; }

        public bool IsControlImmune
        {
            get { return Time.time < _controlImmuneUntil; }
        }

        private void Update()
        {
            Tick(Time.time);
        }

        public void Tick(float now)
        {
            bool stunned = now < _stunnedUntil;
            if (_wasStunned && !stunned)
            {
                _hardControlResistanceUntil = Mathf.Max(_hardControlResistanceUntil, now + 4f);
            }

            _wasStunned = stunned;
            float move =
                (now < _slowUntil ? _slowMultiplier : 1f) *
                (now < _moveHasteUntil ? _moveHasteMultiplier : 1f);
            float attack = now < _attackHasteUntil ? _attackHasteMultiplier : 1f;
            float range = now < _rangePenaltyUntil ? _rangeMultiplier : 1f;

            bool changed =
                IsStunned != stunned ||
                !Mathf.Approximately(MoveSpeedMultiplier, move) ||
                !Mathf.Approximately(AttackSpeedMultiplier, attack) ||
                !Mathf.Approximately(RangeMultiplier, range);

            IsStunned = stunned;
            MoveSpeedMultiplier = move;
            AttackSpeedMultiplier = attack;
            RangeMultiplier = range;

            if (changed)
            {
                Changed?.Invoke();
            }
        }

        public void ApplySlow(float slowFraction, float duration)
        {
            ApplySlow(slowFraction, duration, Time.time);
        }

        public void ApplySlow(float slowFraction, float duration, float now)
        {
            ValidateFraction(slowFraction, nameof(slowFraction));
            ValidateDuration(duration);

            float multiplier = 1f - slowFraction;
            if (now >= _slowUntil || multiplier < _slowMultiplier)
            {
                _slowMultiplier = multiplier;
            }

            _slowUntil = Mathf.Max(_slowUntil, now + duration);
            Tick(now);
        }

        public void ApplyHaste(float moveSpeedFraction, float attackSpeedFraction, float duration)
        {
            ApplyHaste(moveSpeedFraction, attackSpeedFraction, duration, Time.time);
        }

        public void ApplyHaste(
            float moveSpeedFraction,
            float attackSpeedFraction,
            float duration,
            float now)
        {
            if (moveSpeedFraction < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(moveSpeedFraction));
            }

            if (attackSpeedFraction < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(attackSpeedFraction));
            }

            ValidateDuration(duration);
            _moveHasteMultiplier = now >= _moveHasteUntil
                ? 1f + moveSpeedFraction
                : Mathf.Max(_moveHasteMultiplier, 1f + moveSpeedFraction);
            _attackHasteMultiplier = now >= _attackHasteUntil
                ? Mathf.Min(1.4f, 1f + attackSpeedFraction)
                : Mathf.Min(
                    1.4f,
                    Mathf.Max(_attackHasteMultiplier, 1f + attackSpeedFraction));
            _moveHasteUntil = Mathf.Max(_moveHasteUntil, now + duration);
            _attackHasteUntil = Mathf.Max(_attackHasteUntil, now + duration);
            Tick(now);
        }

        public bool ApplyStun(float duration)
        {
            return ApplyStun(duration, Time.time);
        }

        public bool ApplyStun(float duration, float now)
        {
            ValidateDuration(duration);
            if (now < _controlImmuneUntil)
            {
                return false;
            }

            float effectiveDuration = now < _hardControlResistanceUntil ? duration * 0.5f : duration;
            _stunnedUntil = Mathf.Max(_stunnedUntil, now + effectiveDuration);
            Tick(now);
            return true;
        }

        public void ApplyRangePenalty(float reductionFraction, float duration)
        {
            ApplyRangePenalty(reductionFraction, duration, Time.time);
        }

        public void ApplyRangePenalty(float reductionFraction, float duration, float now)
        {
            ValidateFraction(reductionFraction, nameof(reductionFraction));
            ValidateDuration(duration);

            float multiplier = 1f - reductionFraction;
            if (now >= _rangePenaltyUntil || multiplier < _rangeMultiplier)
            {
                _rangeMultiplier = multiplier;
            }

            _rangePenaltyUntil = Mathf.Max(_rangePenaltyUntil, now + duration);
            Tick(now);
        }

        public void GrantControlImmunity(float duration)
        {
            GrantControlImmunity(duration, Time.time);
        }

        public void GrantControlImmunity(float duration, float now)
        {
            ValidateDuration(duration);
            _controlImmuneUntil = Mathf.Max(_controlImmuneUntil, now + duration);
            _stunnedUntil = Mathf.Min(_stunnedUntil, now);
            Tick(now);
        }

        public void CleanseNegative(float controlImmunityDuration = 0f)
        {
            CleanseNegative(controlImmunityDuration, Time.time);
        }

        public void CleanseNegative(float controlImmunityDuration, float now)
        {
            if (controlImmunityDuration < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(controlImmunityDuration));
            }

            _slowUntil = now;
            _rangePenaltyUntil = now;
            _stunnedUntil = now;
            if (controlImmunityDuration > 0f)
            {
                _controlImmuneUntil = Mathf.Max(_controlImmuneUntil, now + controlImmunityDuration);
            }

            Tick(now);
        }

        public void ResetAll()
        {
            _slowUntil = 0f;
            _moveHasteUntil = 0f;
            _attackHasteUntil = 0f;
            _rangePenaltyUntil = 0f;
            _stunnedUntil = 0f;
            _controlImmuneUntil = 0f;
            _hardControlResistanceUntil = 0f;
            _slowMultiplier = 1f;
            _moveHasteMultiplier = 1f;
            _attackHasteMultiplier = 1f;
            _rangeMultiplier = 1f;
            _wasStunned = false;
            Tick(float.MaxValue);
        }

        private static void ValidateDuration(float duration)
        {
            if (duration <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(duration));
            }
        }

        private static void ValidateFraction(float fraction, string parameterName)
        {
            if (fraction < 0f || fraction >= 1f)
            {
                throw new ArgumentOutOfRangeException(parameterName);
            }
        }
    }
}
