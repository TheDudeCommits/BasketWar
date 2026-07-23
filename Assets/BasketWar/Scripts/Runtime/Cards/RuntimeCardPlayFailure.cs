namespace BasketWar.Runtime.Cards
{
    public enum RuntimeCardPlayFailure
    {
        None = 0,
        NotInitialized = 1,
        RuntimeDefinitionMissing = 2,
        DomainRejected = 3,
        FighterSpawnerMissing = 4,
        FighterDefinitionMissing = 5,
        WildcardControllerMissing = 6,
        WildcardRejected = 7,
        RecruitServiceMissing = 8,
        RecruitRejected = 9,
        MaximumTierReached = 10,
        EffectApplicationFailed = 11
    }
}
