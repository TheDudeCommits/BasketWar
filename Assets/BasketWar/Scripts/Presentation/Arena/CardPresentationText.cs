using System;
using System.Text;
using BasketWar.Core;
using BasketWar.Runtime.Cards;
using BasketWar.Runtime.Combat;

namespace BasketWar.Presentation.Arena
{
    internal static class CardPresentationText
    {
        public static string GetDisplayName(string contentId)
        {
            if (string.Equals(contentId, CardIds.LeagueLegend, StringComparison.Ordinal))
            {
                return "The League Legend";
            }

            string slug = GetSlug(contentId);
            if (slug.Length == 0)
            {
                return "Unknown Card";
            }

            var builder = new StringBuilder(slug.Length + 4);
            bool capitalize = true;
            for (int index = 0; index < slug.Length; index++)
            {
                char character = slug[index];
                if (character == '-' || character == '_')
                {
                    builder.Append(' ');
                    capitalize = true;
                    continue;
                }

                builder.Append(capitalize ? char.ToUpperInvariant(character) : character);
                capitalize = false;
            }

            return builder.ToString();
        }

        public static string GetKindLabel(CardKind kind)
        {
            switch (kind)
            {
                case CardKind.Fighter:
                    return "FIGHTER";
                case CardKind.Wildcard:
                    return "WILDCARD";
                case CardKind.ShooterRecruit:
                    return "SCORER";
                case CardKind.HeroDevelopment:
                    return "CAPTAIN";
                default:
                    return "CARD";
            }
        }

        public static string GetDescription(RuntimeCardDefinition definition)
        {
            if (definition == null)
            {
                return string.Empty;
            }

            switch (definition.Kind)
            {
                case CardKind.Fighter:
                    if (FighterCatalogDefaults.TryGet(
                            definition.ContentId,
                            out FighterArchetypeDefinition fighter))
                    {
                        return fighter.SpawnQuantity > 1
                            ? "Deploy " + fighter.SpawnQuantity + " units. Replay to evolve the squad."
                            : "Deploy to a soft lane. Replay to evolve the fighter.";
                    }

                    return "Deploy a fighter to the selected lane.";
                case CardKind.Wildcard:
                    return GetWildcardDescription(definition.ContentId);
                case CardKind.ShooterRecruit:
                    return "Adds an AI scorer and a matching hoop defender.";
                case CardKind.HeroDevelopment:
                    return "+10 maximum health. Upgrade cap: 160 HP.";
                default:
                    return string.Empty;
            }
        }

        public static string GetFailureMessage(CardPlayResult result)
        {
            if (result.Succeeded)
            {
                return "CARD DEPLOYED";
            }

            if (result.Failure == RuntimeCardPlayFailure.DomainRejected)
            {
                switch (result.DomainFailure)
                {
                    case CardPlayFailure.NotEnoughCash:
                        return "NOT ENOUGH CASH";
                    case CardPlayFailure.FighterCapReached:
                        return "ARMY CAP REACHED";
                    case CardPlayFailure.ShooterRecruitCapReached:
                        return "SCORER CAP REACHED";
                    case CardPlayFailure.HeroKnockedOut:
                        return "CAPTAIN KNOCKED OUT";
                    case CardPlayFailure.MatchNotPlaying:
                        return "MATCH NOT ACTIVE";
                }
            }

            switch (result.Failure)
            {
                case RuntimeCardPlayFailure.MaximumTierReached:
                    return "MAXIMUM TIER";
                case RuntimeCardPlayFailure.WildcardRejected:
                    return "WILDCARD CANNOT FIRE";
                case RuntimeCardPlayFailure.RecruitRejected:
                    return "RECRUIT UNAVAILABLE";
                default:
                    return "CARD PLAY REJECTED";
            }
        }

        private static string GetWildcardDescription(string contentId)
        {
            if (contentId == CardIds.GoldRimRhythm)
            {
                return "Shots cannot miss for a short scoring burst.";
            }

            if (contentId == CardIds.HalftimeHymn)
            {
                return "Heal every living allied fighter.";
            }

            if (contentId == CardIds.ThunderclapTimeout)
            {
                return "Stun the entire enemy army.";
            }

            if (contentId == CardIds.IronwallCallUp)
            {
                return "Call an extra defender to the enemy hoop.";
            }

            if (contentId == CardIds.LeadLacedSneakers)
            {
                return "Slow the opposing captain for five seconds.";
            }

            if (contentId == CardIds.LeagueLegend)
            {
                return "Summon the League Legend for a scoring run.";
            }

            return "Play a match-changing arena effect.";
        }

        private static string GetSlug(string contentId)
        {
            if (string.IsNullOrWhiteSpace(contentId))
            {
                return string.Empty;
            }

            int separator = contentId.IndexOf('.');
            return separator >= 0 && separator < contentId.Length - 1
                ? contentId.Substring(separator + 1)
                : contentId;
        }
    }
}
