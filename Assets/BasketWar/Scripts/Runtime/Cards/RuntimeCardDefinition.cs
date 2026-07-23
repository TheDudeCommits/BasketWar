using BasketWar.Core;
using BasketWar.Gameplay;

namespace BasketWar.Runtime.Cards
{
    public sealed class RuntimeCardDefinition
    {
        public RuntimeCardDefinition(
            string contentId,
            CardKind kind,
            int cost,
            int bodyCount = 0,
            WildcardCardDefinition wildcard = null)
        {
            ContentId = contentId;
            Kind = kind;
            Cost = cost;
            BodyCount = bodyCount;
            Wildcard = wildcard;
        }

        public string ContentId { get; }

        public CardKind Kind { get; }

        public int Cost { get; }

        public int BodyCount { get; }

        public WildcardCardDefinition Wildcard { get; }

        public CardDefinitionData ToDomainDefinition()
        {
            return new CardDefinitionData(ContentId, Kind, Cost, BodyCount);
        }
    }
}
