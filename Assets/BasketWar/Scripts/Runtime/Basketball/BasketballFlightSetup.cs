using BasketWar.Core;
using BasketWar.Gameplay;
using UnityEngine;

namespace BasketWar.Runtime.Basketball
{
    public struct BasketballFlightSetup
    {
        public BasketballFlightSetup(
            int shotId,
            Vector3 start,
            Vector3 end,
            float arcHeight,
            float duration,
            ShotZone zone,
            ShotTimingGrade timing,
            ShotOutcome outcome,
            HoopTrigger expectedHoop)
        {
            ShotId = shotId;
            Start = start;
            End = end;
            ArcHeight = arcHeight;
            Duration = duration;
            Zone = zone;
            Timing = timing;
            Outcome = outcome;
            ExpectedHoop = expectedHoop;
        }

        public int ShotId { get; }

        public Vector3 Start { get; }

        public Vector3 End { get; }

        public float ArcHeight { get; }

        public float Duration { get; }

        public ShotZone Zone { get; }

        public ShotTimingGrade Timing { get; }

        public ShotOutcome Outcome { get; }

        public HoopTrigger ExpectedHoop { get; }
    }
}
