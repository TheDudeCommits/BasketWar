using System;
using BasketWar.Core;

namespace BasketWar.Gameplay
{
    public sealed class CardDefinitionData
    {
        public CardDefinitionData(string contentId, CardKind kind, int cost, int bodyCount = 0)
        {
            if (string.IsNullOrWhiteSpace(contentId))
            {
                throw new ArgumentException("A stable content id is required.", nameof(contentId));
            }

            if (cost < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(cost));
            }

            if (bodyCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(bodyCount));
            }

            ContentId = contentId;
            Kind = kind;
            Cost = cost;
            BodyCount = bodyCount;
        }

        public string ContentId { get; }

        public CardKind Kind { get; }

        public int Cost { get; }

        public int BodyCount { get; }
    }
}
