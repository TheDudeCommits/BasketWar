using System.Collections.Generic;
using System.Linq;
using BasketWar.Core;
using BasketWar.Gameplay;
using BasketWar.Runtime.Cards;
using BasketWar.Runtime.Combat;
using NUnit.Framework;
using UnityEngine;

namespace BasketWar.Tests.RuntimeEditMode
{
    public sealed class CombatAndCardRuntimeTests
    {
        [Test]
        public void DefaultCatalog_CoversFullLaunchRoster()
        {
            RuntimeCardCatalog catalog = RuntimeCardCatalog.CreateDefault();

            Assert.That(
                catalog.Definitions.Count(card => card.Kind == CardKind.Fighter),
                Is.EqualTo(18));
            Assert.That(
                catalog.Definitions.Count(card => card.Kind == CardKind.Wildcard),
                Is.EqualTo(18));
            Assert.That(
                catalog.Definitions.Count(card => card.Kind == CardKind.ShooterRecruit),
                Is.EqualTo(3));
            Assert.That(
                catalog.Definitions.Count(card => card.Kind == CardKind.HeroDevelopment),
                Is.EqualTo(2));
        }

        [Test]
        public void RecommendedStarterDeck_IsLegalAndFullyIndexed()
        {
            RuntimeCardCatalog catalog = RuntimeCardCatalog.CreateDefault();

            Assert.That(CardIds.RecommendedStarterDeck.Count, Is.EqualTo(MatchRules.RequiredDeckSize));
            for (int index = 0; index < CardIds.RecommendedStarterDeck.Count; index++)
            {
                Assert.That(
                    catalog.TryGet(CardIds.RecommendedStarterDeck[index], out _),
                    Is.True,
                    CardIds.RecommendedStarterDeck[index]);
            }
        }

        [Test]
        public void FighterTiers_IncreaseHealthAndDamage()
        {
            Assert.That(
                FighterCatalogDefaults.TryGet(
                    FighterCatalogDefaults.HardwoodVanguard,
                    out FighterArchetypeDefinition fighter),
                Is.True);

            FighterRuntimeStats tierOne = fighter.ResolveStats(1);
            FighterRuntimeStats tierThree = fighter.ResolveStats(3);

            Assert.That(tierOne.MaxHealth, Is.EqualTo(170));
            Assert.That(tierThree.MaxHealth, Is.GreaterThan(tierOne.MaxHealth));
            Assert.That(tierThree.AttackDamage, Is.GreaterThan(tierOne.AttackDamage));
        }

        [Test]
        public void HeroHealthAdapter_StartsAtOneHundredAndUpgradesToCap()
        {
            GameObject gameObject = new GameObject("HeroHealthTest");
            try
            {
                HeroHealthAdapter adapter = gameObject.AddComponent<HeroHealthAdapter>();
                adapter.Initialize(new HeroState(TeamId.Red, 0));

                Assert.That(adapter.MaxHealth, Is.EqualTo(100));
                for (int index = 0; index < 10; index++)
                {
                    adapter.UpgradeMaxHealth(10);
                }

                Assert.That(adapter.MaxHealth, Is.EqualTo(MatchRules.MaximumHeroHealth));
                Assert.That(adapter.CurrentHealth, Is.EqualTo(MatchRules.MaximumHeroHealth));
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void Troops_ClearEnemyArmyAndReachAssaultStrengthBeforeTargetingHero()
        {
            List<GameObject> objects = new List<GameObject>();
            try
            {
                GameObject registryObject = new GameObject("Registry");
                objects.Add(registryObject);
                CombatantRegistry registry = registryObject.AddComponent<CombatantRegistry>();

                GameObject heroObject = new GameObject("RedHero");
                objects.Add(heroObject);
                heroObject.transform.position = Vector3.right * 2f;
                HeroHealthAdapter hero = heroObject.AddComponent<HeroHealthAdapter>();
                hero.Initialize(new HeroState(TeamId.Red, 0));
                registry.RegisterHero(hero);

                Assert.That(
                    FighterCatalogDefaults.TryGet(
                        FighterCatalogDefaults.HardwoodVanguard,
                        out FighterArchetypeDefinition definition),
                    Is.True);

                TroopCombatant seeker = null;
                for (int index = 0; index < registry.MinimumHeroAssaultSlots - 1; index++)
                {
                    seeker = CreateTroop(
                        objects,
                        registry,
                        definition,
                        TeamId.Blue,
                        index + 1,
                        Vector3.zero);
                }

                Assert.That(registry.FindClosestHostile(seeker, 20f), Is.Null);

                CreateTroop(
                    objects,
                    registry,
                    definition,
                    TeamId.Blue,
                    registry.MinimumHeroAssaultSlots,
                    Vector3.zero);
                Assert.That(registry.FindClosestHostile(seeker, 20f), Is.SameAs(hero));

                TroopCombatant distantRedTroop = CreateTroop(
                    objects,
                    registry,
                    definition,
                    TeamId.Red,
                    100,
                    Vector3.right * 50f);
                Assert.That(
                    registry.FindClosestHostile(seeker, 20f),
                    Is.Null,
                    "A living opposing troop must protect its hero even while outside acquisition range.");

                distantRedTroop.transform.position = Vector3.right * 3f;
                Assert.That(
                    registry.FindClosestHostile(seeker, 20f),
                    Is.SameAs(distantRedTroop));
            }
            finally
            {
                for (int index = objects.Count - 1; index >= 0; index--)
                {
                    Object.DestroyImmediate(objects[index]);
                }
            }
        }

        [Test]
        public void CombatStatuses_CombineSlowAndHasteWithoutStackingPastCap()
        {
            GameObject gameObject = new GameObject("StatusTest");
            try
            {
                CombatStatusController statuses = gameObject.AddComponent<CombatStatusController>();
                statuses.ApplySlow(0.25f, 5f, 100f);
                statuses.ApplyHaste(0.1f, 0.5f, 5f, 100f);

                Assert.That(statuses.MoveSpeedMultiplier, Is.EqualTo(0.825f).Within(0.0001f));
                Assert.That(statuses.AttackSpeedMultiplier, Is.EqualTo(1.4f).Within(0.0001f));

                statuses.Tick(106f);
                Assert.That(statuses.MoveSpeedMultiplier, Is.EqualTo(1f));
                Assert.That(statuses.AttackSpeedMultiplier, Is.EqualTo(1f));
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        private static TroopCombatant CreateTroop(
            ICollection<GameObject> objects,
            CombatantRegistry registry,
            FighterArchetypeDefinition definition,
            TeamId team,
            int squadId,
            Vector3 position)
        {
            GameObject troopObject = new GameObject(team + "Troop" + squadId);
            objects.Add(troopObject);
            troopObject.transform.position = position;
            TroopCombatant troop = troopObject.AddComponent<TroopCombatant>();
            troop.Initialize(
                definition,
                team,
                0,
                squadId,
                LaneId.Center,
                1,
                1,
                Vector3.zero,
                position,
                registry,
                false);
            return troop;
        }
    }
}
