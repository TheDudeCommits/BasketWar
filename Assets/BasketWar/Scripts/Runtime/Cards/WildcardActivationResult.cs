namespace BasketWar.Runtime.Cards
{
    public readonly struct WildcardActivationResult
    {
        public WildcardActivationResult(
            bool accepted,
            bool applied,
            bool blockedByChallenge,
            int tier,
            WildcardActivationFailure failure)
        {
            Accepted = accepted;
            Applied = applied;
            BlockedByChallenge = blockedByChallenge;
            Tier = tier;
            Failure = failure;
        }

        public bool Accepted { get; }

        public bool Applied { get; }

        public bool BlockedByChallenge { get; }

        public int Tier { get; }

        public WildcardActivationFailure Failure { get; }
    }
}
