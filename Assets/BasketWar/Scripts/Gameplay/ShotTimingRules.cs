using System;
using BasketWar.Core;

namespace BasketWar.Gameplay
{
    public static class ShotTimingRules
    {
        public const float SweetSpot = 0.5f;
        public const float PerfectHalfWidth = 0.04f;
        public const float SlightHalfWidth = 0.14f;

        public static ShotTimingGrade Classify(float normalizedMeterValue, float windowScale = 1f)
        {
            if (normalizedMeterValue < 0f || normalizedMeterValue > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(normalizedMeterValue));
            }

            if (windowScale <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(windowScale));
            }

            float delta = normalizedMeterValue - SweetSpot;
            float absoluteDelta = Math.Abs(delta);
            float perfectWidth = PerfectHalfWidth * windowScale;
            float slightWidth = SlightHalfWidth * windowScale;

            if (absoluteDelta <= perfectWidth)
            {
                return ShotTimingGrade.Perfect;
            }

            if (absoluteDelta <= slightWidth)
            {
                return delta < 0f ? ShotTimingGrade.SlightlyEarly : ShotTimingGrade.SlightlyLate;
            }

            return delta < 0f ? ShotTimingGrade.Early : ShotTimingGrade.Late;
        }

        public static float GetMeterValue(float heldSeconds, float cycleSeconds)
        {
            if (heldSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(heldSeconds));
            }

            if (cycleSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(cycleSeconds));
            }

            float phase = (heldSeconds % cycleSeconds) / cycleSeconds;
            return phase <= 0.5f ? phase * 2f : (1f - phase) * 2f;
        }
    }
}
