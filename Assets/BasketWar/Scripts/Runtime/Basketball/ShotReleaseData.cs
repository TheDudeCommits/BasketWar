using BasketWar.Core;

namespace BasketWar.Runtime.Basketball
{
    public struct ShotReleaseData
    {
        public ShotReleaseData(float heldSeconds, float meterValue, ShotTimingGrade timingGrade)
        {
            HeldSeconds = heldSeconds;
            MeterValue = meterValue;
            TimingGrade = timingGrade;
        }

        public float HeldSeconds { get; }

        public float MeterValue { get; }

        public ShotTimingGrade TimingGrade { get; }
    }
}
