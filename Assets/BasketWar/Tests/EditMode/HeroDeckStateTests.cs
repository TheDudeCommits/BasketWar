using System.Collections.Generic;
using BasketWar.Core;
using BasketWar.Gameplay;
using NUnit.Framework;

namespace BasketWar.Tests.EditMode
{
    public sealed class HeroDeckStateTests
    {
        [Test]
        public void DeckStartsWithFourCardsAndRejectsUnaffordablePlay()
        {
            HeroDeckState deck = CreateDeck();
            HeroState hero = new HeroState(TeamId.Red, 0);
            TeamState team = new TeamState(TeamId.Red, 1);
            Dictionary<string, CardDefinitionData> catalog = CreateCatalog();

            Assert.That(deck.Hand.Count, Is.EqualTo(4));
            string played;
            CardPlayFailure failure;
            Assert.That(
                deck.TryPlay(0, catalog, hero, team, MatchPhase.Playing, out played, out failure),
                Is.False);
            Assert.That(failure, Is.EqualTo(CardPlayFailure.NotEnoughCash));
        }

        [Test]
        public void SuccessfulPlaySpendsCashDiscardsAndRefillsHand()
        {
            HeroDeckState deck = CreateDeck();
            HeroState hero = new HeroState(TeamId.Red, 0);
            hero.AddCash(20);
            TeamState team = new TeamState(TeamId.Red, 1);
            Dictionary<string, CardDefinitionData> catalog = CreateCatalog();

            string played;
            CardPlayFailure failure;
            Assert.That(
                deck.TryPlay(0, catalog, hero, team, MatchPhase.Playing, out played, out failure),
                Is.True);

            Assert.That(failure, Is.EqualTo(CardPlayFailure.None));
            Assert.That(played, Is.Not.Null.And.Not.Empty);
            Assert.That(deck.Hand.Count, Is.EqualTo(4));
            Assert.That(deck.DiscardPileCount, Is.EqualTo(1));
            Assert.That(hero.Cash, Is.EqualTo(18));
            Assert.That(team.ActiveFighterCount, Is.EqualTo(1));
        }

        [Test]
        public void SameSeedProducesSameOpeningHand()
        {
            HeroDeckState first = CreateDeck();
            HeroDeckState second = CreateDeck();

            Assert.That(second.Hand, Is.EqualTo(first.Hand));
        }

        private static HeroDeckState CreateDeck()
        {
            List<string> cards = new List<string>();
            for (int index = 0; index < MatchRules.RequiredDeckSize; index++)
            {
                cards.Add("fighter_" + index);
            }

            return new HeroDeckState(cards, 12345u);
        }

        private static Dictionary<string, CardDefinitionData> CreateCatalog()
        {
            Dictionary<string, CardDefinitionData> catalog = new Dictionary<string, CardDefinitionData>();
            for (int index = 0; index < MatchRules.RequiredDeckSize; index++)
            {
                string id = "fighter_" + index;
                catalog[id] = new CardDefinitionData(id, CardKind.Fighter, 2, 1);
            }

            return catalog;
        }
    }
}
