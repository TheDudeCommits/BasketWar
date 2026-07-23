using System;
using BasketWar.Gameplay;

namespace BasketWar.Runtime.Basketball
{
    /// <summary>
    /// Engine-independent state for the repeating shot meter.
    /// </summary>
    public sealed class ShotChargeState
    {
        private float _cycleSeconds;
        private float _timingWindowScale;

        public ShotChargeState(float cycleSeconds, float timingWindowScale = 1f)
        {
            Configure(cycleSeconds, timingWindowScale);
        }

        public bool IsCharging { get; private set; }

        public float HeldSeconds { get; private set; }

        public float MeterValue
        {
            get
            {
                return IsCharging
                    ? ShotTimingRules.GetMeterValue(HeldSeconds, _cycleSeconds)
                    : 0f;
            }
        }

        public void Configure(float cycleSeconds, float timingWindowScale = 1f)
        {
            if (cycleSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(cycleSeconds));
            }

            if (timingWindowScale <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(timingWindowScale));
            }

            _cycleSeconds = cycleSeconds;
            _timingWindowScale = timingWindowScale;
        }

        public bool Begin()
        {
            if (IsCharging)
            {
                return false;
            }

            HeldSeconds = 0f;
            IsCharging = true;
            return true;
        }

        public void Advance(float deltaSeconds)
        {
            if (deltaSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
            }

            if (IsCharging)
            {
                HeldSeconds += deltaSeconds;
            }
        }

        public bool TryRelease(out ShotReleaseData release)
        {
            if (!IsCharging)
            {
                release = default;
                return false;
            }

            float meterValue = ShotTimingRules.GetMeterValue(HeldSeconds, _cycleSeconds);
            release = new ShotReleaseData(
                HeldSeconds,
                meterValue,
                ShotTimingRules.Classify(meterValue, _timingWindowScale));
            IsCharging = false;
            HeldSeconds = 0f;
            return true;
        }

        public bool Cancel()
        {
            if (!IsCharging)
            {
                return false;
            }

            IsCharging = false;
            HeldSeconds = 0f;
            return true;
        }
    }
}
