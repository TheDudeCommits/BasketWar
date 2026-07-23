using BasketWar.Core;
using BasketWar.Gameplay;
using UnityEngine;

namespace BasketWar.Runtime.Cards
{
    public sealed class WildcardCardDefinition
    {
        private readonly float[] _durations;
        private readonly float[] _magnitudes;
        private readonly float[] _secondaryMagnitudes;

        public WildcardCardDefinition(
            string contentId,
            WildcardId effectId,
            int cost,
            bool hostile,
            float durationTierOne,
            float durationTierTwo,
            float durationTierThree,
            float magnitudeTierOne,
            float magnitudeTierTwo,
            float magnitudeTierThree,
            float secondaryTierOne = 0f,
            float secondaryTierTwo = 0f,
            float secondaryTierThree = 0f)
        {
            ContentId = contentId;
            EffectId = effectId;
            Cost = cost;
            IsHostile = hostile;
            _durations = new[] { durationTierOne, durationTierTwo, durationTierThree };
            _magnitudes = new[] { magnitudeTierOne, magnitudeTierTwo, magnitudeTierThree };
            _secondaryMagnitudes = new[] { secondaryTierOne, secondaryTierTwo, secondaryTierThree };
        }

        public string ContentId { get; }

        public WildcardId EffectId { get; }

        public int Cost { get; }

        public bool IsHostile { get; }

        public float GetDuration(int tier)
        {
            return _durations[Mathf.Clamp(tier, 1, 3) - 1];
        }

        public float GetMagnitude(int tier)
        {
            return _magnitudes[Mathf.Clamp(tier, 1, 3) - 1];
        }

        public float GetSecondaryMagnitude(int tier)
        {
            return _secondaryMagnitudes[Mathf.Clamp(tier, 1, 3) - 1];
        }

        public CardDefinitionData ToDomainDefinition()
        {
            return new CardDefinitionData(ContentId, CardKind.Wildcard, Cost);
        }
    }
}
