using System;
using BasketWar.Core;

namespace BasketWar.Gameplay
{
    public sealed class ShotAttempt
    {
        public ShotAttempt(
            ShotZone zone,
            ShotTimingGrade timing,
            float defenderPressure,
            float movementPenalty,
            bool blocked,
            bool guaranteedMakeEffect)
        {
            if (defenderPressure < 0f || defenderPressure > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(defenderPressure));
            }

            if (movementPenalty < 0f || movementPenalty > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(movementPenalty));
            }

            Zone = zone;
            Timing = timing;
            DefenderPressure = defenderPressure;
            MovementPenalty = movementPenalty;
            Blocked = blocked;
            GuaranteedMakeEffect = guaranteedMakeEffect;
        }

        public ShotZone Zone { get; }

        public ShotTimingGrade Timing { get; }

        public float DefenderPressure { get; }

        public float MovementPenalty { get; }

        public bool Blocked { get; }

        public bool GuaranteedMakeEffect { get; }
    }

    public sealed class ShotOutcome
    {
        public ShotOutcome(bool made, bool blocked, float makeProbability, int scoreValue)
        {
            Made = made;
            Blocked = blocked;
            MakeProbability = makeProbability;
            ScoreValue = scoreValue;
        }

        public bool Made { get; }

        public bool Blocked { get; }

        public float MakeProbability { get; }

        public int ScoreValue { get; }

        public int CashValue
        {
            get { return ScoreValue; }
        }
    }

    public static class ShotResolver
    {
        public static ShotOutcome Resolve(ShotAttempt attempt, float randomRoll)
        {
            if (attempt == null)
            {
                throw new ArgumentNullException(nameof(attempt));
            }

            if (randomRoll < 0f || randomRoll >= 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(randomRoll));
            }

            int value = MatchRules.GetBasketValue(attempt.Zone);
            if (attempt.Blocked)
            {
                return new ShotOutcome(false, true, 0f, 0);
            }

            float probability = CalculateMakeProbability(attempt);
            bool made = randomRoll < probability;
            return new ShotOutcome(made, false, probability, made ? value : 0);
        }

        public static float CalculateMakeProbability(ShotAttempt attempt)
        {
            if (attempt == null)
            {
                throw new ArgumentNullException(nameof(attempt));
            }

            if (attempt.Blocked)
            {
                return 0f;
            }

            if (attempt.GuaranteedMakeEffect || attempt.Timing == ShotTimingGrade.Perfect)
            {
                return 1f;
            }

            float zoneBase;
            switch (attempt.Zone)
            {
                case ShotZone.LayupOrDunk:
                    zoneBase = 0.9f;
                    break;
                case ShotZone.MidRange:
                    zoneBase = 0.72f;
                    break;
                case ShotZone.ThreePoint:
                    zoneBase = 0.6f;
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }

            float timingMultiplier =
                attempt.Timing == ShotTimingGrade.SlightlyEarly ||
                attempt.Timing == ShotTimingGrade.SlightlyLate
                    ? 0.86f
                    : 0.48f;

            float probability =
                zoneBase * timingMultiplier -
                attempt.DefenderPressure * 0.32f -
                attempt.MovementPenalty * 0.18f;

            return Clamp(probability, 0.02f, 0.98f);
        }

        private static float Clamp(float value, float minimum, float maximum)
        {
            return Math.Max(minimum, Math.Min(maximum, value));
        }
    }
}
