using BasketWar.Core;

namespace BasketWar.Runtime.Cards
{
    public readonly struct CardPlayResult
    {
        public CardPlayResult(
            bool succeeded,
            string contentId,
            RuntimeCardPlayFailure failure,
            CardPlayFailure domainFailure,
            int resultingTier,
            bool upgradedExisting,
            WildcardActivationResult wildcardResult)
        {
            Succeeded = succeeded;
            ContentId = contentId;
            Failure = failure;
            DomainFailure = domainFailure;
            ResultingTier = resultingTier;
            UpgradedExisting = upgradedExisting;
            WildcardResult = wildcardResult;
        }

        public bool Succeeded { get; }

        public string ContentId { get; }

        public RuntimeCardPlayFailure Failure { get; }

        public CardPlayFailure DomainFailure { get; }

        public int ResultingTier { get; }

        public bool UpgradedExisting { get; }

        public WildcardActivationResult WildcardResult { get; }

        public static CardPlayResult Rejected(
            string contentId,
            RuntimeCardPlayFailure failure,
            CardPlayFailure domainFailure = CardPlayFailure.None)
        {
            return new CardPlayResult(
                false,
                contentId,
                failure,
                domainFailure,
                0,
                false,
                default);
        }
    }
}
