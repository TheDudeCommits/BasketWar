namespace BasketWar.Core
{
    public enum TeamId
    {
        Red = 0,
        Blue = 1
    }

    public enum HeroMode
    {
        Basketball = 0,
        Fighting = 1
    }

    public enum MatchPhase
    {
        Setup = 0,
        Countdown = 1,
        Playing = 2,
        Finished = 3
    }

    public enum MatchEndReason
    {
        None = 0,
        Knockout = 1,
        ClockHealth = 2,
        ClockScore = 3,
        ClockDraw = 4,
        HostDisconnected = 5
    }

    public enum ShotZone
    {
        LayupOrDunk = 0,
        MidRange = 1,
        ThreePoint = 2
    }

    public enum ShotTimingGrade
    {
        Early = 0,
        SlightlyEarly = 1,
        Perfect = 2,
        SlightlyLate = 3,
        Late = 4
    }

    public enum CardKind
    {
        Fighter = 0,
        Wildcard = 1,
        ShooterRecruit = 2,
        HeroDevelopment = 3
    }

    public enum CardPlayFailure
    {
        None = 0,
        MatchNotPlaying = 1,
        HeroKnockedOut = 2,
        InvalidHandIndex = 3,
        DefinitionMissing = 4,
        NotEnoughCash = 5,
        FighterCapReached = 6,
        ShooterRecruitCapReached = 7
    }
}
