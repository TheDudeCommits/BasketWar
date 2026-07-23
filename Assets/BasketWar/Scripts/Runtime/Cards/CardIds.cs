using System.Collections.Generic;
using BasketWar.Runtime.Combat;

namespace BasketWar.Runtime.Cards
{
    public static class CardIds
    {
        public const string IronwallCallUp = "wildcard.ironwall-call-up";
        public const string GoldRimRhythm = "wildcard.gold-rim-rhythm";
        public const string HalftimeHymn = "wildcard.halftime-hymn";
        public const string LeagueLegend = "wildcard.league-legend";
        public const string ThunderclapTimeout = "wildcard.thunderclap-timeout";
        public const string LeadLacedSneakers = "wildcard.lead-laced-sneakers";
        public const string DoublePursePennant = "wildcard.double-purse-pennant";
        public const string BrassTempo = "wildcard.brass-tempo";
        public const string CrookedRimHex = "wildcard.crooked-rim-hex";
        public const string BenchBell = "wildcard.bench-bell";
        public const string ChalklineGate = "wildcard.chalkline-gate";
        public const string BackboardBastion = "wildcard.backboard-bastion";
        public const string CleanSweep = "wildcard.clean-sweep";
        public const string LastSecondSubstitution = "wildcard.last-second-substitution";
        public const string MascotStampede = "wildcard.mascot-stampede";
        public const string CoachesChallenge = "wildcard.coaches-challenge";
        public const string GlassFloorWager = "wildcard.glass-floor-wager";
        public const string NeonBlackout = "wildcard.neon-blackout";

        public const string StreetSpark = "recruit.street-spark";
        public const string ElbowVirtuoso = "recruit.elbow-virtuoso";
        public const string ArcOracle = "recruit.arc-oracle";

        public const string CaptainsConditioning = "development.captains-conditioning";
        public const string IronheartContract = "development.ironheart-contract";

        private static readonly IReadOnlyList<string> StarterDeck = new[]
        {
            FighterCatalogDefaults.HardwoodVanguard,
            FighterCatalogDefaults.HardwoodVanguard,
            FighterCatalogDefaults.PennantLongbow,
            FighterCatalogDefaults.PennantLongbow,
            FighterCatalogDefaults.NeonSigilCaster,
            FighterCatalogDefaults.RosewaterPhysic,
            FighterCatalogDefaults.RimguardSentinel,
            FighterCatalogDefaults.FastbreakLancer,
            FighterCatalogDefaults.ChainNetter,
            FighterCatalogDefaults.CinderHoundPack,
            FighterCatalogDefaults.VictoryDrummer,
            FighterCatalogDefaults.LanternMonk,
            FighterCatalogDefaults.Paintshaper,
            FighterCatalogDefaults.OvertimeRevenant,
            GoldRimRhythm,
            HalftimeHymn,
            ThunderclapTimeout,
            BrassTempo,
            StreetSpark,
            CaptainsConditioning
        };

        public static IReadOnlyList<string> RecommendedStarterDeck
        {
            get { return StarterDeck; }
        }
    }
}
