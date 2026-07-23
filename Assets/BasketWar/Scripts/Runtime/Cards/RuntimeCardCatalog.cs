using System;
using System.Collections.Generic;
using BasketWar.Core;
using BasketWar.Gameplay;
using BasketWar.Runtime.Combat;

namespace BasketWar.Runtime.Cards
{
    public sealed class RuntimeCardCatalog
    {
        private readonly Dictionary<string, RuntimeCardDefinition> _definitions;
        private readonly Dictionary<string, CardDefinitionData> _domainDefinitions;

        public RuntimeCardCatalog(IEnumerable<RuntimeCardDefinition> definitions)
        {
            if (definitions == null)
            {
                throw new ArgumentNullException(nameof(definitions));
            }

            _definitions = new Dictionary<string, RuntimeCardDefinition>(StringComparer.Ordinal);
            _domainDefinitions = new Dictionary<string, CardDefinitionData>(StringComparer.Ordinal);
            foreach (RuntimeCardDefinition definition in definitions)
            {
                if (definition == null)
                {
                    continue;
                }

                _definitions.Add(definition.ContentId, definition);
                _domainDefinitions.Add(definition.ContentId, definition.ToDomainDefinition());
            }
        }

        public IReadOnlyDictionary<string, CardDefinitionData> DomainDefinitions
        {
            get { return _domainDefinitions; }
        }

        public IEnumerable<RuntimeCardDefinition> Definitions
        {
            get { return _definitions.Values; }
        }

        public bool TryGet(string contentId, out RuntimeCardDefinition definition)
        {
            return _definitions.TryGetValue(contentId, out definition);
        }

        public static RuntimeCardCatalog CreateDefault()
        {
            List<RuntimeCardDefinition> cards = new List<RuntimeCardDefinition>(41);
            IReadOnlyList<FighterArchetypeDefinition> fighters = FighterCatalogDefaults.All;
            for (int index = 0; index < fighters.Count; index++)
            {
                FighterArchetypeDefinition fighter = fighters[index];
                cards.Add(new RuntimeCardDefinition(
                    fighter.ContentId,
                    CardKind.Fighter,
                    fighter.Cost,
                    fighter.CardBodyCount));
            }

            AddWildcard(cards, new WildcardCardDefinition(
                CardIds.IronwallCallUp, WildcardId.IronwallCallUp, 5, false,
                20f, 24f, 28f, 160f, 190f, 220f, 0f, 0f, 1f));
            AddWildcard(cards, new WildcardCardDefinition(
                CardIds.GoldRimRhythm, WildcardId.GoldRimRhythm, 7, false,
                10f, 12f, 14f, 1f, 1f, 1f, 0f, 0f, 0.1f));
            AddWildcard(cards, new WildcardCardDefinition(
                CardIds.HalftimeHymn, WildcardId.HalftimeHymn, 8, false,
                2f, 2f, 2f, 0.3f, 0.36f, 0.42f, 0f, 0f, 1f));
            AddWildcard(cards, new WildcardCardDefinition(
                CardIds.LeagueLegend, WildcardId.LeagueLegend, 9, false,
                20f, 20f, 20f, 3f, 4f, 4f, 0.78f, 0.84f, 0.9f));
            AddWildcard(cards, new WildcardCardDefinition(
                CardIds.ThunderclapTimeout, WildcardId.ThunderclapTimeout, 8, true,
                1.25f, 1.5f, 1.75f, 0f, 0f, 20f));
            AddWildcard(cards, new WildcardCardDefinition(
                CardIds.LeadLacedSneakers, WildcardId.LeadLacedSneakers, 4, true,
                5f, 5f, 5f, 0.25f, 0.3f, 0.3f, 0f, 0f, 0.2f));
            AddWildcard(cards, new WildcardCardDefinition(
                CardIds.DoublePursePennant, WildcardId.DoublePursePennant, 3, false,
                12f, 15f, 15f, 1f, 1f, 1f, 0f, 0f, 1f));
            AddWildcard(cards, new WildcardCardDefinition(
                CardIds.BrassTempo, WildcardId.BrassTempo, 6, false,
                7f, 8f, 8f, 0.18f, 0.22f, 0.25f, 0.12f, 0.12f, 0.15f));
            AddWildcard(cards, new WildcardCardDefinition(
                CardIds.CrookedRimHex, WildcardId.CrookedRimHex, 5, true,
                8f, 9f, 10f, 0.35f, 0.4f, 0.45f));
            AddWildcard(cards, new WildcardCardDefinition(
                CardIds.BenchBell, WildcardId.BenchBell, 2, false,
                0f, 0f, 0f, 0f, 1f, 1f, 0f, 0f, 1f));
            AddWildcard(cards, new WildcardCardDefinition(
                CardIds.ChalklineGate, WildcardId.ChalklineGate, 6, false,
                1.2f, 1.2f, 1.2f, 5f, 7f, 8f, 0f, 0f, 30f));
            AddWildcard(cards, new WildcardCardDefinition(
                CardIds.BackboardBastion, WildcardId.BackboardBastion, 5, false,
                8f, 9f, 10f, 280f, 350f, 420f, 0f, 0f, 0.15f));
            AddWildcard(cards, new WildcardCardDefinition(
                CardIds.CleanSweep, WildcardId.CleanSweep, 6, false,
                1f, 1.5f, 2f, 0f, 0f, 0.15f, 0f, 0f, 3f));
            AddWildcard(cards, new WildcardCardDefinition(
                CardIds.LastSecondSubstitution, WildcardId.LastSecondSubstitution, 6, false,
                8f, 8f, 8f, 0.45f, 0.55f, 0.65f, 0f, 0f, 0.2f));
            AddWildcard(cards, new WildcardCardDefinition(
                CardIds.MascotStampede, WildcardId.MascotStampede, 6, true,
                1.3f, 1.3f, 1.3f, 45f, 55f, 65f, 0f, 0f, 0.15f));
            AddWildcard(cards, new WildcardCardDefinition(
                CardIds.CoachesChallenge, WildcardId.CoachesChallenge, 7, false,
                6f, 8f, 9f, 0f, 0f, 2f));
            AddWildcard(cards, new WildcardCardDefinition(
                CardIds.GlassFloorWager, WildcardId.GlassFloorWager, 2, false,
                10f, 12f, 12f, 2f, 2f, 2f, 0f, 0f, 1f));
            AddWildcard(cards, new WildcardCardDefinition(
                CardIds.NeonBlackout, WildcardId.NeonBlackout, 6, true,
                6f, 7f, 8f, 0.25f, 0.3f, 0.35f, 0f, 0f, 1f));

            cards.Add(new RuntimeCardDefinition(CardIds.StreetSpark, CardKind.ShooterRecruit, 5));
            cards.Add(new RuntimeCardDefinition(CardIds.ElbowVirtuoso, CardKind.ShooterRecruit, 7));
            cards.Add(new RuntimeCardDefinition(CardIds.ArcOracle, CardKind.ShooterRecruit, 9));
            cards.Add(new RuntimeCardDefinition(CardIds.CaptainsConditioning, CardKind.HeroDevelopment, 5));
            cards.Add(new RuntimeCardDefinition(CardIds.IronheartContract, CardKind.HeroDevelopment, 8));

            return new RuntimeCardCatalog(cards);
        }

        private static void AddWildcard(
            ICollection<RuntimeCardDefinition> cards,
            WildcardCardDefinition wildcard)
        {
            cards.Add(new RuntimeCardDefinition(
                wildcard.ContentId,
                CardKind.Wildcard,
                wildcard.Cost,
                0,
                wildcard));
        }
    }
}
