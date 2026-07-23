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
    }
}
