using System;
using System.Collections.Generic;

namespace BasketWar.Runtime.Combat
{
    public static class FighterCatalogDefaults
    {
        public const string HardwoodVanguard = "fighter.hardwood-vanguard";
        public const string PennantLongbow = "fighter.pennant-longbow";
        public const string NeonSigilCaster = "fighter.neon-sigil-caster";
        public const string RosewaterPhysic = "fighter.rosewater-physic";
        public const string BackboardColossus = "fighter.backboard-colossus";
        public const string RimguardSentinel = "fighter.rimguard-sentinel";
        public const string FastbreakLancer = "fighter.fastbreak-lancer";
        public const string BaselineShade = "fighter.baseline-shade";
        public const string GlassboardAlchemist = "fighter.glassboard-alchemist";
        public const string ShotclockArtificer = "fighter.shotclock-artificer";
        public const string ChainNetter = "fighter.chain-netter";
        public const string VictoryDrummer = "fighter.victory-drummer";
        public const string LanternMonk = "fighter.lantern-monk";
        public const string CinderHoundPack = "fighter.cinder-hound-pack";
        public const string BackcourtFalconer = "fighter.backcourt-falconer";
        public const string Paintshaper = "fighter.paintshaper";
        public const string OvertimeRevenant = "fighter.overtime-revenant";
        public const string RuneReferee = "fighter.rune-referee";

        private static readonly IReadOnlyList<FighterArchetypeDefinition> Definitions = CreateDefinitions();
        private static readonly IReadOnlyDictionary<string, FighterArchetypeDefinition> Index = CreateIndex();

        public static IReadOnlyList<FighterArchetypeDefinition> All
        {
            get { return Definitions; }
        }

        public static bool TryGet(string contentId, out FighterArchetypeDefinition definition)
        {
            return Index.TryGetValue(contentId, out definition);
        }

        private static IReadOnlyList<FighterArchetypeDefinition> CreateDefinitions()
        {
            return new[]
            {
                new FighterArchetypeDefinition(
                    HardwoodVanguard, "Hardwood Vanguard", 3, 1, 1, 1,
                    170, 20f, 0.8f, 1.5f, 4f, FighterTrait.None, armor: 0.1f),
                new FighterArchetypeDefinition(
                    PennantLongbow, "Pennant Longbow", 3, 1, 1, 1,
                    90, 19.2f, 0.8f, 8.5f, 3.8f, FighterTrait.Ranged, projectileSpeed: 15f),
                new FighterArchetypeDefinition(
                    NeonSigilCaster, "Neon Sigil Caster", 5, 1, 1, 1,
                    105, 46f, 1.8f, 7f, 3.4f,
                    FighterTrait.Ranged | FighterTrait.Splash, splashRadius: 2.1f, projectileSpeed: 11f),
                new FighterArchetypeDefinition(
                    RosewaterPhysic, "Rosewater Physic", 5, 1, 1, 1,
                    120, 22f, 1f, 6f, 3.5f,
                    FighterTrait.Ranged | FighterTrait.Healer | FighterTrait.SupportAura),
                new FighterArchetypeDefinition(
                    BackboardColossus, "Backboard Colossus", 9, 3, 1, 3,
                    650, 42f, 1.4f, 2.2f, 2.5f,
                    FighterTrait.Giant | FighterTrait.Splash | FighterTrait.Siege,
                    splashRadius: 2.2f, armor: 0.08f, controlResistance: 0.25f),
                new FighterArchetypeDefinition(
                    RimguardSentinel, "Rimguard Sentinel", 4, 1, 1, 1,
                    320, 14f, 1f, 1.7f, 3f, FighterTrait.Shielded | FighterTrait.SupportAura,
                    armor: 0.2f),
                new FighterArchetypeDefinition(
                    FastbreakLancer, "Fastbreak Lancer", 4, 1, 1, 1,
                    145, 18.4f, 0.8f, 1.8f, 5.2f, FighterTrait.Diver),
                new FighterArchetypeDefinition(
                    BaselineShade, "Baseline Shade", 5, 1, 1, 1,
                    110, 33.6f, 0.8f, 1.5f, 4.8f, FighterTrait.Assassin | FighterTrait.Diver),
                new FighterArchetypeDefinition(
                    GlassboardAlchemist, "Glassboard Alchemist", 5, 1, 1, 1,
                    130, 18f, 1f, 6.5f, 3.5f,
                    FighterTrait.Ranged | FighterTrait.Debuffer | FighterTrait.Splash,
                    splashRadius: 2.3f, projectileSpeed: 11f),
                new FighterArchetypeDefinition(
                    ShotclockArtificer, "Shotclock Artificer", 6, 1, 1, 1,
                    150, 70f, 3f, 10f, 3f,
                    FighterTrait.Ranged | FighterTrait.Siege, projectileSpeed: 17f),
                new FighterArchetypeDefinition(
                    ChainNetter, "Chain Netter", 4, 1, 1, 1,
                    180, 14f, 1f, 6f, 3.7f,
                    FighterTrait.Ranged | FighterTrait.Controller, projectileSpeed: 10f),
                new FighterArchetypeDefinition(
                    VictoryDrummer, "Victory Drummer", 4, 1, 1, 1,
                    160, 8f, 1f, 1.5f, 3.6f, FighterTrait.SupportAura),
                new FighterArchetypeDefinition(
                    LanternMonk, "Lantern Monk", 4, 1, 1, 1,
                    190, 16f, 0.8f, 1.6f, 3.8f, FighterTrait.Cleanser | FighterTrait.SupportAura),
                new FighterArchetypeDefinition(
                    CinderHoundPack, "Cinder Hound Pack", 3, 3, 3, 1,
                    55, 8f, 0.8f, 1.2f, 5.6f, FighterTrait.Swarm | FighterTrait.Diver),
                new FighterArchetypeDefinition(
                    BackcourtFalconer, "Backcourt Falconer", 5, 1, 1, 1,
                    135, 14.4f, 0.8f, 7f, 3.8f, FighterTrait.Ranged | FighterTrait.Scout),
                new FighterArchetypeDefinition(
                    Paintshaper, "Paintshaper", 6, 1, 1, 1,
                    220, 17.6f, 0.8f, 5.5f, 3.3f,
                    FighterTrait.Ranged | FighterTrait.TerrainControl | FighterTrait.Controller,
                    splashRadius: 3f, projectileSpeed: 10f),
                new FighterArchetypeDefinition(
                    OvertimeRevenant, "Overtime Revenant", 6, 2, 1, 2,
                    230, 24f, 0.8f, 1.7f, 3.7f, FighterTrait.Revives),
                new FighterArchetypeDefinition(
                    RuneReferee, "Rune Referee", 5, 1, 1, 1,
                    150, 13.6f, 0.8f, 6f, 3.5f,
                    FighterTrait.Ranged | FighterTrait.Controller, projectileSpeed: 12f)
            };
        }

        private static IReadOnlyDictionary<string, FighterArchetypeDefinition> CreateIndex()
        {
            Dictionary<string, FighterArchetypeDefinition> index =
                new Dictionary<string, FighterArchetypeDefinition>(StringComparer.Ordinal);
            for (int definitionIndex = 0; definitionIndex < Definitions.Count; definitionIndex++)
            {
                FighterArchetypeDefinition definition = Definitions[definitionIndex];
                index.Add(definition.ContentId, definition);
            }

            return index;
        }
    }
}
