using System;
using System.Collections.Generic;
using BasketWar.Core;

namespace BasketWar.Gameplay
{
    public sealed class HeroDeckState
    {
        private readonly List<string> _drawPile;
        private readonly List<string> _hand;
        private readonly List<string> _discardPile;
        private readonly DeterministicRandom _random;

        public HeroDeckState(IReadOnlyList<string> cardIds, uint seed)
        {
            if (cardIds == null)
            {
                throw new ArgumentNullException(nameof(cardIds));
            }

            if (cardIds.Count != MatchRules.RequiredDeckSize)
            {
                throw new ArgumentException(
                    "A BasketWar deck must contain exactly " + MatchRules.RequiredDeckSize + " cards.",
                    nameof(cardIds));
            }

            _drawPile = new List<string>(cardIds.Count);
            for (int index = 0; index < cardIds.Count; index++)
            {
                if (string.IsNullOrWhiteSpace(cardIds[index]))
                {
                    throw new ArgumentException("Deck entries require stable content ids.", nameof(cardIds));
                }

                _drawPile.Add(cardIds[index]);
            }

            _hand = new List<string>(MatchRules.StartingHandSize);
            _discardPile = new List<string>(MatchRules.RequiredDeckSize);
            _random = new DeterministicRandom(seed);
            _random.Shuffle(_drawPile);
            DrawToHandSize();
        }

        public IReadOnlyList<string> Hand
        {
            get { return _hand; }
        }

        public int DrawPileCount
        {
            get { return _drawPile.Count; }
        }

        public int DiscardPileCount
        {
            get { return _discardPile.Count; }
        }

        public bool TryPlay(
            int handIndex,
            IReadOnlyDictionary<string, CardDefinitionData> catalog,
            HeroState hero,
            TeamState team,
            MatchPhase matchPhase,
            out string playedCardId,
            out CardPlayFailure failure)
        {
            playedCardId = null;
            failure = GetPlayFailure(handIndex, catalog, hero, team, matchPhase);
            if (failure != CardPlayFailure.None)
            {
                return false;
            }

            string contentId = _hand[handIndex];
            CardDefinitionData definition = catalog[contentId];
            hero.TrySpendCash(definition.Cost);

            if (definition.Kind == CardKind.Fighter)
            {
                team.TryAddFighters(Math.Max(1, definition.BodyCount));
            }
            else if (definition.Kind == CardKind.ShooterRecruit)
            {
                team.TryRecruitShooter();
            }

            _hand.RemoveAt(handIndex);
            _discardPile.Add(contentId);
            DrawToHandSize();
            playedCardId = contentId;
            return true;
        }

        public CardPlayFailure GetPlayFailure(
            int handIndex,
            IReadOnlyDictionary<string, CardDefinitionData> catalog,
            HeroState hero,
            TeamState team,
            MatchPhase matchPhase)
        {
            if (matchPhase != MatchPhase.Playing)
            {
                return CardPlayFailure.MatchNotPlaying;
            }

            if (hero == null)
            {
                throw new ArgumentNullException(nameof(hero));
            }

            if (team == null)
            {
                throw new ArgumentNullException(nameof(team));
            }

            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            if (hero.IsKnockedOut)
            {
                return CardPlayFailure.HeroKnockedOut;
            }

            if (handIndex < 0 || handIndex >= _hand.Count)
            {
                return CardPlayFailure.InvalidHandIndex;
            }

            string contentId = _hand[handIndex];
            CardDefinitionData definition;
            if (!catalog.TryGetValue(contentId, out definition))
            {
                return CardPlayFailure.DefinitionMissing;
            }

            if (hero.Cash < definition.Cost)
            {
                return CardPlayFailure.NotEnoughCash;
            }

            if (definition.Kind == CardKind.Fighter &&
                !team.CanAddFighters(Math.Max(1, definition.BodyCount)))
            {
                return CardPlayFailure.FighterCapReached;
            }

            if (definition.Kind == CardKind.ShooterRecruit &&
                team.ShooterRecruitCount >= MatchRules.MaximumShooterRecruitsPerTeam)
            {
                return CardPlayFailure.ShooterRecruitCapReached;
            }

            return CardPlayFailure.None;
        }

        public void RedrawHand()
        {
            if (_hand.Count > 0)
            {
                _discardPile.AddRange(_hand);
                _hand.Clear();
            }

            DrawToHandSize();
        }

        private void DrawToHandSize()
        {
            while (_hand.Count < MatchRules.StartingHandSize)
            {
                if (_drawPile.Count == 0)
                {
                    if (_discardPile.Count == 0)
                    {
                        break;
                    }

                    _drawPile.AddRange(_discardPile);
                    _discardPile.Clear();
                    _random.Shuffle(_drawPile);
                }

                int lastIndex = _drawPile.Count - 1;
                _hand.Add(_drawPile[lastIndex]);
                _drawPile.RemoveAt(lastIndex);
            }
        }
    }
}
