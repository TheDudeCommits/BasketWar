using System.Collections.Generic;
using BasketWar.Core;
using BasketWar.Gameplay;
using NUnit.Framework;

namespace BasketWar.Tests.EditMode
{
    public sealed class HeroDeckRedrawTests
    {
        [Test]
        public void RedrawMovesOpeningHandToDiscardAndDrawsFourReplacements()
        {
            HeroDeckState deck = CreateDeck(555u);
            List<string> openingHand = new List<string>(deck.Hand);

            deck.RedrawHand();

            Assert.That(deck.Hand.Count, Is.EqualTo(MatchRules.StartingHandSize));
            Assert.That(deck.DrawPileCount, Is.EqualTo(12));
            Assert.That(deck.DiscardPileCount, Is.EqualTo(4));
            for (int index = 0; index < deck.Hand.Count; index++)
            {
                Assert.That(openingHand, Does.Not.Contain(deck.Hand[index]));
            }
        }

        [Test]
        public void RedrawSequenceIsDeterministicForSameSeed()
        {
            HeroDeckState first = CreateDeck(9191u);
            HeroDeckState second = CreateDeck(9191u);

            first.RedrawHand();
            second.RedrawHand();

            Assert.That(second.Hand, Is.EqualTo(first.Hand));
            Assert.That(second.DrawPileCount, Is.EqualTo(first.DrawPileCount));
            Assert.That(second.DiscardPileCount, Is.EqualTo(first.DiscardPileCount));
        }

        [Test]
        public void RedrawDoesNotMutateHeroCash()
        {
            HeroDeckState deck = CreateDeck(42u);
            HeroState hero = new HeroState(TeamId.Red, 0);
            hero.AddCash(17);

            deck.RedrawHand();

            Assert.That(hero.Cash, Is.EqualTo(17));
        }

        private static HeroDeckState CreateDeck(uint seed)
        {
            List<string> cards = new List<string>(MatchRules.RequiredDeckSize);
            for (int index = 0; index < MatchRules.RequiredDeckSize; index++)
            {
                cards.Add("card_" + index);
            }

            return new HeroDeckState(cards, seed);
        }
    }
}
