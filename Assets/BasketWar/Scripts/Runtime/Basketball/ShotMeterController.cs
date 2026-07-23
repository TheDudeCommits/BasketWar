using System;
using BasketWar.Runtime.Player;
using UnityEngine;

namespace BasketWar.Runtime.Basketball
{
    /// <summary>
    /// Adapts hold/release input into timing meter events. It intentionally renders no UI.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShotMeterController : MonoBehaviour
    {
        [SerializeField] private BasketWarInputReader inputReader;
        [SerializeField, Min(0.1f)] private float cycleSeconds = 1.2f;
        [SerializeField, Min(0.1f)] private float timingWindowScale = 1f;

        private ShotChargeState _state;
        private Func<bool> _chargePermission;

        public event Action ChargeStarted;
        public event Action ChargeRejected;
        public event Action<float> MeterValueChanged;
        public event Action<ShotReleaseData> ShotReleased;
        public event Action ChargeCancelled;

        public bool IsCharging
        {
            get { return _state != null && _state.IsCharging; }
        }

        public float CurrentMeterValue
        {
            get { return _state != null ? _state.MeterValue : 0f; }
        }

        private void Awake()
        {
            _state = new ShotChargeState(cycleSeconds, timingWindowScale);
        }

        private void OnEnable()
        {
            Subscribe(inputReader);
        }

        private void OnDisable()
        {
            Unsubscribe(inputReader);
            CancelCharge();
        }

        private void Update()
        {
            if (_state == null || !_state.IsCharging)
            {
                return;
            }

            _state.Advance(Time.deltaTime);
            MeterValueChanged?.Invoke(_state.MeterValue);
        }

        public void Configure(BasketWarInputReader input, float meterCycleSeconds = 1.2f, float windowScale = 1f)
        {
            if (isActiveAndEnabled)
            {
                Unsubscribe(inputReader);
            }

            inputReader = input;
            cycleSeconds = Mathf.Max(0.1f, meterCycleSeconds);
            timingWindowScale = Mathf.Max(0.1f, windowScale);
            if (_state == null)
            {
                _state = new ShotChargeState(cycleSeconds, timingWindowScale);
            }
            else
            {
                _state.Configure(cycleSeconds, timingWindowScale);
            }

            if (isActiveAndEnabled)
            {
                Subscribe(inputReader);
            }
        }

        public void SetChargePermission(Func<bool> chargePermission)
        {
            _chargePermission = chargePermission;
        }

        public bool TryBeginCharge()
        {
            EnsureState();
            if (_chargePermission != null && !_chargePermission())
            {
                ChargeRejected?.Invoke();
                return false;
            }

            if (!_state.Begin())
            {
                return false;
            }

            ChargeStarted?.Invoke();
            MeterValueChanged?.Invoke(0f);
            return true;
        }

        public bool TryReleaseCharge()
        {
            EnsureState();
            ShotReleaseData release;
            if (!_state.TryRelease(out release))
            {
                return false;
            }

            MeterValueChanged?.Invoke(0f);
            ShotReleased?.Invoke(release);
            return true;
        }

        public bool CancelCharge()
        {
            if (_state == null || !_state.Cancel())
            {
                return false;
            }

            MeterValueChanged?.Invoke(0f);
            ChargeCancelled?.Invoke();
            return true;
        }

        private void EnsureState()
        {
            if (_state == null)
            {
                _state = new ShotChargeState(cycleSeconds, timingWindowScale);
            }
        }

        private void Subscribe(BasketWarInputReader input)
        {
            if (input == null)
            {
                return;
            }

            input.PrimaryPressed += OnPrimaryPressed;
            input.PrimaryReleased += OnPrimaryReleased;
        }

        private void Unsubscribe(BasketWarInputReader input)
        {
            if (input == null)
            {
                return;
            }

            input.PrimaryPressed -= OnPrimaryPressed;
            input.PrimaryReleased -= OnPrimaryReleased;
        }

        private void OnPrimaryPressed()
        {
            TryBeginCharge();
        }

        private void OnPrimaryReleased()
        {
            TryReleaseCharge();
        }
    }
}
