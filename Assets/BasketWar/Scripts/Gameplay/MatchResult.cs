using BasketWar.Core;

namespace BasketWar.Gameplay
{
    public sealed class MatchResult
    {
        private MatchResult(bool hasWinner, TeamId winner, MatchEndReason reason)
        {
            HasWinner = hasWinner;
            Winner = winner;
            Reason = reason;
        }

        public bool HasWinner { get; }

        public TeamId Winner { get; }

        public MatchEndReason Reason { get; }

        public bool IsDraw
        {
            get { return !HasWinner && Reason == MatchEndReason.ClockDraw; }
        }

        public static MatchResult WonBy(TeamId winner, MatchEndReason reason)
        {
            return new MatchResult(true, winner, reason);
        }

        public static MatchResult Draw()
        {
            return new MatchResult(false, TeamId.Red, MatchEndReason.ClockDraw);
        }
    }
}
