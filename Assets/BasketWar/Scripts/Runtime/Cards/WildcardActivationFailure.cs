namespace BasketWar.Runtime.Cards
{
    public enum WildcardActivationFailure
    {
        None = 0,
        DefinitionMissing = 1,
        SharedLockout = 2,
        InvalidContext = 3,
        TargetMissing = 4,
        ServiceMissing = 5,
        EffectRejected = 6
    }
}
