using BasketWar.Core;

namespace BasketWar.Runtime.Basketball
{
    public struct BasketScoreData
    {
        public BasketScoreData(
            int shotId,
            TeamId team,
            int shooterSlot,
            ShotZone zone,
            int scoreAndCashValue)
        {
            ShotId = shotId;
            Team = team;
            ShooterSlot = shooterSlot;
            Zone = zone;
            ScoreValue = scoreAndCashValue;
            CashValue = scoreAndCashValue;
        }

        public int ShotId { get; }

        public TeamId Team { get; }

        public int ShooterSlot { get; }

        public ShotZone Zone { get; }

        public int ScoreValue { get; }

        public int CashValue { get; }
    }
}
