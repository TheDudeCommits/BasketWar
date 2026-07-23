using System;
using System.Collections.Generic;
using BasketWar.Core;
using BasketWar.Gameplay;
using BasketWar.Runtime.Combat;
using UnityEngine;

namespace BasketWar.Runtime.Cards
{
    [DisallowMultipleComponent]
    public sealed class CardShopCoordinator : MonoBehaviour, IWildcardHandService
    {
        [SerializeField] private FighterSpawner fighterSpawner;
        [SerializeField] private WildcardEffectController wildcardController;
        [SerializeField] private CombatantRegistry combatantRegistry;
        [SerializeField] private HeroHealthAdapter heroAdapter;

        private readonly Dictionary<string, int> _personalCardTiers =
            new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly HashSet<string> _discountEligibleContentIds =
            new HashSet<string>(StringComparer.Ordinal);
        private RuntimeCardCatalog _catalog;
        private HeroDeckState _deck;
        private MatchState _match;
        private HeroState _hero;
        private TeamState _team;

        public event Action<IReadOnlyList<string>> HandChanged;
        public event Action<CardPlayResult> CardPlayed;
        public event Action<CardPlayResult> CardRejected;

        public IReadOnlyList<string> Hand
        {
            get { return _deck != null ? _deck.Hand : Array.Empty<string>(); }
        }

        public HeroState Hero
        {
            get { return _hero; }
        }

        public TeamState Team
        {
            get { return _team; }
        }

        public RuntimeCardCatalog Catalog
        {
            get { return _catalog; }
        }

        public bool IsInitialized
        {
            get { return _deck != null && _match != null && _hero != null && _team != null; }
        }

        public MatchPhase MatchPhase
        {
            get { return _match != null ? _match.Phase : MatchPhase.Setup; }
        }

        public void ConfigureRuntimeReferences(
            FighterSpawner spawner,
            WildcardEffectController effectController,
            CombatantRegistry registry,
            HeroHealthAdapter healthAdapter)
        {
            fighterSpawner = spawner;
            wildcardController = effectController;
            combatantRegistry = registry;
            heroAdapter = healthAdapter;
        }

        public void Initialize(
            MatchState match,
            TeamId team,
            int heroSlot,
            uint deckSeed,
            IReadOnlyList<string> deckContentIds = null,
            RuntimeCardCatalog catalog = null)
        {
            _match = match ?? throw new ArgumentNullException(nameof(match));
            _team = match.GetTeam(team);
            _hero = _team.GetHero(heroSlot);
            _catalog = catalog ?? RuntimeCardCatalog.CreateDefault();
            IReadOnlyList<string> cards = deckContentIds ?? CardIds.RecommendedStarterDeck;
            _deck = new HeroDeckState(cards, deckSeed);
            _personalCardTiers.Clear();
            _discountEligibleContentIds.Clear();

            if (heroAdapter != null)
            {
                heroAdapter.Initialize(match, team, heroSlot);
                combatantRegistry?.RegisterHero(heroAdapter);
            }

            HandChanged?.Invoke(_deck.Hand);
        }

        public CardPlayResult CanPlayCard(int handIndex, CardPlayContext playContext)
        {
            return Preflight(handIndex, playContext ?? new CardPlayContext());
        }

        public bool RedrawHand(int discountedCards, bool discountAnyCard)
        {
            if (!IsInitialized)
            {
                return false;
            }

            _deck.RedrawHand();
            _discountEligibleContentIds.Clear();
            if (discountedCards > 0)
            {
                for (int index = 0; index < _deck.Hand.Count; index++)
                {
                    string contentId = _deck.Hand[index];
                    if (_catalog.TryGet(contentId, out RuntimeCardDefinition definition) &&
                        (discountAnyCard || definition.Kind == CardKind.Fighter))
                    {
                        _discountEligibleContentIds.Add(contentId);
                    }
                }
            }

            HandChanged?.Invoke(_deck.Hand);
            return true;
        }

        public CardPlayResult TryPlayCard(int handIndex, CardPlayContext playContext)
        {
            CardPlayContext context = playContext ?? new CardPlayContext();
            CardPlayResult preflight = Preflight(handIndex, context);
            if (!preflight.Succeeded)
            {
                CardRejected?.Invoke(preflight);
                return preflight;
            }

            string contentId = _deck.Hand[handIndex];
            RuntimeCardDefinition definition = _catalogDefinition(contentId);
            bool discountApplied = IsDiscountEligible(definition);
            int temporaryDiscountCash = discountApplied ? _hero.AddCash(1) : 0;
            bool fighterUpgrade = false;
            bool recruitUpgrade = false;
            int fighterSquadId = 0;
            if (definition.Kind == CardKind.Fighter)
            {
                fighterUpgrade = fighterSpawner.CanUpgrade(
                    _team.Team,
                    _hero.SlotIndex,
                    contentId,
                    out fighterSquadId);
            }
            else if (definition.Kind == CardKind.ShooterRecruit)
            {
                context.Recruit.CanApplyRecruit(
                    contentId,
                    _team.Team,
                    _hero.SlotIndex,
                    out recruitUpgrade);
            }

            int fighterCountBefore = _team.ActiveFighterCount;
            int recruitCountBefore = _team.ShooterRecruitCount;
            if (fighterUpgrade)
            {
                _team.RemoveFighters(definition.BodyCount);
            }

            if (recruitUpgrade)
            {
                _team.TryRemoveShooterRecruit();
            }

            bool played = _deck.TryPlay(
                handIndex,
                _catalog.DomainDefinitions,
                _hero,
                _team,
                _match.Phase,
                out string playedCardId,
                out CardPlayFailure domainFailure);

            if (fighterUpgrade)
            {
                RestoreFighterCount(fighterCountBefore);
            }

            if (recruitUpgrade)
            {
                RestoreRecruitCount(recruitCountBefore);
            }

            if (!played)
            {
                if (temporaryDiscountCash > 0)
                {
                    _hero.TrySpendCash(temporaryDiscountCash);
                }

                CardPlayResult rejected = CardPlayResult.Rejected(
                    contentId,
                    RuntimeCardPlayFailure.DomainRejected,
                    domainFailure);
                CardRejected?.Invoke(rejected);
                return rejected;
            }

            if (discountApplied)
            {
                if (temporaryDiscountCash == 0)
                {
                    _hero.AddCash(1);
                }

                _discountEligibleContentIds.Clear();
            }

            CardPlayResult result = ApplyCommittedCard(
                definition,
                context,
                fighterUpgrade,
                recruitUpgrade,
                fighterSquadId);
            HandChanged?.Invoke(_deck.Hand);
            if (result.Succeeded)
            {
                CardPlayed?.Invoke(result);
            }
            else
            {
                CardRejected?.Invoke(result);
            }

            return result;
        }

        private CardPlayResult Preflight(int handIndex, CardPlayContext context)
        {
            if (!IsInitialized)
            {
                return CardPlayResult.Rejected(null, RuntimeCardPlayFailure.NotInitialized);
            }

            if (handIndex < 0 || handIndex >= _deck.Hand.Count)
            {
                return CardPlayResult.Rejected(
                    null,
                    RuntimeCardPlayFailure.DomainRejected,
                    CardPlayFailure.InvalidHandIndex);
            }

            string contentId = _deck.Hand[handIndex];
            if (!_catalog.TryGet(contentId, out RuntimeCardDefinition definition))
            {
                return CardPlayResult.Rejected(
                    contentId,
                    RuntimeCardPlayFailure.RuntimeDefinitionMissing);
            }

            if (context.Hand == null)
            {
                context.Hand = this;
            }

            bool fighterUpgrade = false;
            bool recruitUpgrade = false;
            if (definition.Kind == CardKind.Fighter)
            {
                if (fighterSpawner == null)
                {
                    return CardPlayResult.Rejected(
                        contentId,
                        RuntimeCardPlayFailure.FighterSpawnerMissing);
                }

                if (!fighterSpawner.TryGetDefinition(contentId, out _))
                {
                    return CardPlayResult.Rejected(
                        contentId,
                        RuntimeCardPlayFailure.FighterDefinitionMissing);
                }

                fighterUpgrade = fighterSpawner.CanUpgrade(
                    _team.Team,
                    _hero.SlotIndex,
                    contentId,
                    out _);
            }
            else if (definition.Kind == CardKind.Wildcard)
            {
                if (wildcardController == null || heroAdapter == null)
                {
                    return CardPlayResult.Rejected(
                        contentId,
                        RuntimeCardPlayFailure.WildcardControllerMissing);
                }

                WildcardActivationContext wildcardContext =
                    context.BuildWildcardContext(heroAdapter, combatantRegistry);
                if (!wildcardController.CanActivate(
                    definition.Wildcard,
                    wildcardContext,
                    out _))
                {
                    return CardPlayResult.Rejected(
                        contentId,
                        RuntimeCardPlayFailure.WildcardRejected);
                }

                if (definition.ContentId == CardIds.GlassFloorWager)
                {
                    int requiredCash = definition.Cost + 2 - (IsDiscountEligible(definition) ? 1 : 0);
                    if (_hero.Cash < requiredCash)
                    {
                        return CardPlayResult.Rejected(
                            contentId,
                            RuntimeCardPlayFailure.DomainRejected,
                            CardPlayFailure.NotEnoughCash);
                    }
                }
            }
            else if (definition.Kind == CardKind.ShooterRecruit)
            {
                if (context.Recruit == null)
                {
                    return CardPlayResult.Rejected(
                        contentId,
                        RuntimeCardPlayFailure.RecruitServiceMissing);
                }

                if (!context.Recruit.CanApplyRecruit(
                    contentId,
                    _team.Team,
                    _hero.SlotIndex,
                    out recruitUpgrade))
                {
                    return CardPlayResult.Rejected(
                        contentId,
                        RuntimeCardPlayFailure.RecruitRejected);
                }

                int nextTier = GetPersonalTier(contentId) + 1;
                if (recruitUpgrade && nextTier > 3)
                {
                    return CardPlayResult.Rejected(
                        contentId,
                        RuntimeCardPlayFailure.MaximumTierReached);
                }
            }
            else if (definition.Kind == CardKind.HeroDevelopment &&
                     GetPersonalTier(contentId) >= 3)
            {
                return CardPlayResult.Rejected(
                    contentId,
                    RuntimeCardPlayFailure.MaximumTierReached);
            }
            else if (definition.Kind == CardKind.HeroDevelopment && heroAdapter == null)
            {
                return CardPlayResult.Rejected(
                    contentId,
                    RuntimeCardPlayFailure.EffectApplicationFailed);
            }

            CardPlayFailure domainFailure = _deck.GetPlayFailure(
                handIndex,
                _catalog.DomainDefinitions,
                _hero,
                _team,
                _match.Phase);
            bool capFailureAllowed =
                (domainFailure == CardPlayFailure.FighterCapReached && fighterUpgrade) ||
                (domainFailure == CardPlayFailure.ShooterRecruitCapReached && recruitUpgrade);
            bool discountCashFailureAllowed =
                domainFailure == CardPlayFailure.NotEnoughCash &&
                IsDiscountEligible(definition) &&
                _hero.Cash + 1 >= definition.Cost;
            if (domainFailure != CardPlayFailure.None &&
                !capFailureAllowed &&
                !discountCashFailureAllowed)
            {
                return CardPlayResult.Rejected(
                    contentId,
                    RuntimeCardPlayFailure.DomainRejected,
                    domainFailure);
            }

            if (discountCashFailureAllowed)
            {
                if (definition.Kind == CardKind.Fighter &&
                    !fighterUpgrade &&
                    !_team.CanAddFighters(Math.Max(1, definition.BodyCount)))
                {
                    return CardPlayResult.Rejected(
                        contentId,
                        RuntimeCardPlayFailure.DomainRejected,
                        CardPlayFailure.FighterCapReached);
                }

                if (definition.Kind == CardKind.ShooterRecruit &&
                    !recruitUpgrade &&
                    _team.ShooterRecruitCount >= MatchRules.MaximumShooterRecruitsPerTeam)
                {
                    return CardPlayResult.Rejected(
                        contentId,
                        RuntimeCardPlayFailure.DomainRejected,
                        CardPlayFailure.ShooterRecruitCapReached);
                }
            }

            return new CardPlayResult(
                true,
                contentId,
                RuntimeCardPlayFailure.None,
                CardPlayFailure.None,
                0,
                fighterUpgrade || recruitUpgrade,
                default);
        }

        private CardPlayResult ApplyCommittedCard(
            RuntimeCardDefinition definition,
            CardPlayContext context,
            bool fighterUpgrade,
            bool recruitUpgrade,
            int existingSquadId)
        {
            if (definition.Kind == CardKind.Fighter)
            {
                if (!fighterSpawner.TryDeploy(
                    _team,
                    _hero.SlotIndex,
                    definition.ContentId,
                    context.Lane,
                    true,
                    out int squadId))
                {
                    return CardPlayResult.Rejected(
                        definition.ContentId,
                        RuntimeCardPlayFailure.EffectApplicationFailed);
                }

                int resolvedSquadId = squadId != 0 ? squadId : existingSquadId;
                return Success(
                    definition.ContentId,
                    fighterSpawner.GetSquadTier(resolvedSquadId),
                    fighterUpgrade);
            }

            if (definition.Kind == CardKind.Wildcard)
            {
                WildcardActivationResult wildcard = wildcardController.TryActivate(
                    definition.Wildcard,
                    context.BuildWildcardContext(heroAdapter, combatantRegistry));
                return new CardPlayResult(
                    wildcard.Accepted,
                    definition.ContentId,
                    wildcard.Accepted
                        ? RuntimeCardPlayFailure.None
                        : RuntimeCardPlayFailure.EffectApplicationFailed,
                    CardPlayFailure.None,
                    wildcard.Tier,
                    wildcard.Tier > 1,
                    wildcard);
            }

            if (definition.Kind == CardKind.ShooterRecruit)
            {
                int tier = Mathf.Clamp(GetPersonalTier(definition.ContentId) + 1, 1, 3);
                if (!context.Recruit.ApplyRecruit(
                    definition.ContentId,
                    _team.Team,
                    _hero.SlotIndex,
                    tier))
                {
                    return CardPlayResult.Rejected(
                        definition.ContentId,
                        RuntimeCardPlayFailure.EffectApplicationFailed);
                }

                _personalCardTiers[definition.ContentId] = tier;
                return Success(definition.ContentId, tier, recruitUpgrade);
            }

            int developmentTier = Mathf.Clamp(GetPersonalTier(definition.ContentId) + 1, 1, 3);
            if (heroAdapter == null)
            {
                return CardPlayResult.Rejected(
                    definition.ContentId,
                    RuntimeCardPlayFailure.EffectApplicationFailed);
            }

            heroAdapter.UpgradeMaxHealth(10);
            if (definition.ContentId == CardIds.IronheartContract)
            {
                heroAdapter.UpgradeFighterDamageResistance(0.03f);
            }

            _personalCardTiers[definition.ContentId] = developmentTier;
            return Success(definition.ContentId, developmentTier, developmentTier > 1);
        }

        private RuntimeCardDefinition _catalogDefinition(string contentId)
        {
            _catalog.TryGet(contentId, out RuntimeCardDefinition definition);
            return definition;
        }

        private int GetPersonalTier(string contentId)
        {
            return _personalCardTiers.TryGetValue(contentId, out int tier) ? tier : 0;
        }

        private bool IsDiscountEligible(RuntimeCardDefinition definition)
        {
            return definition != null &&
                   _discountEligibleContentIds.Contains(definition.ContentId);
        }

        private void RestoreFighterCount(int targetCount)
        {
            if (_team.ActiveFighterCount > targetCount)
            {
                _team.RemoveFighters(_team.ActiveFighterCount - targetCount);
                return;
            }

            if (_team.ActiveFighterCount < targetCount)
            {
                _team.TryAddFighters(targetCount - _team.ActiveFighterCount);
            }
        }

        private void RestoreRecruitCount(int targetCount)
        {
            while (_team.ShooterRecruitCount > targetCount)
            {
                _team.TryRemoveShooterRecruit();
            }

            while (_team.ShooterRecruitCount < targetCount)
            {
                _team.TryRecruitShooter();
            }
        }

        private static CardPlayResult Success(string contentId, int tier, bool upgraded)
        {
            return new CardPlayResult(
                true,
                contentId,
                RuntimeCardPlayFailure.None,
                CardPlayFailure.None,
                tier,
                upgraded,
                default);
        }
    }
}
