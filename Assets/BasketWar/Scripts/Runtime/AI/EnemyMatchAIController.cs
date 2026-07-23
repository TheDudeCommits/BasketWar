using System;
using BasketWar.Core;
using BasketWar.Gameplay;
using BasketWar.Runtime.Cards;
using BasketWar.Runtime.Combat;
using UnityEngine;

namespace BasketWar.Runtime.AI
{
    [DisallowMultipleComponent]
    public sealed class EnemyMatchAIController : MonoBehaviour
    {
        [Header("Owned systems")]
        [SerializeField] private CardShopCoordinator cardShop;
        [SerializeField] private HeroHealthAdapter hero;
        [SerializeField] private MonoBehaviour heroActionsSource;

        [Header("Optional card services")]
        [SerializeField] private MonoBehaviour basketballServiceSource;
        [SerializeField] private MonoBehaviour arenaServiceSource;
        [SerializeField] private MonoBehaviour handServiceSource;
        [SerializeField] private MonoBehaviour recruitServiceSource;
        [SerializeField] private HeroHealthAdapter preferredEnemyHero;

        [Header("Decision tuning")]
        [SerializeField, Min(0.1f)] private float decisionInterval = 0.75f;
        [SerializeField, Min(0.5f)] private float shotInterval = 4.5f;
        [SerializeField, Min(0.25f)] private float purchaseInterval = 1.5f;
        [SerializeField, Min(0.25f)] private float fightInterval = 1.1f;
        [SerializeField, Min(0f)] private float openingDecisionDelay = 1.5f;
        [SerializeField, Range(0f, 1f)] private float timingSkill = 0.68f;
        [SerializeField, Range(0f, 1f)] private float aggression = 0.42f;
        [SerializeField] private uint randomSeed = 0xBA5CE7u;
        [SerializeField] private bool authoritative = true;

        private IEnemyHeroActions _heroActions;
        private IWildcardBasketballService _basketball;
        private IWildcardArenaService _arena;
        private IWildcardHandService _hand;
        private IShooterRecruitService _recruit;
        private DeterministicRandom _random;
        private float _nextDecisionAt;
        private float _nextShotAt;
        private float _nextPurchaseAt;
        private float _nextFightAt;
        private EnemyAIIntent _intent;

        public event Action<EnemyAIIntent> IntentChanged;
        public event Action<EnemyAIIntent, bool> ActionResolved;

        public EnemyAIIntent Intent
        {
            get { return _intent; }
        }

        public bool IsAuthoritative
        {
            get { return authoritative; }
        }

        private void Awake()
        {
            ResolveInspectorServices();
            _random = new DeterministicRandom(randomSeed);
        }

        private void OnValidate()
        {
            decisionInterval = Mathf.Max(0.1f, decisionInterval);
            shotInterval = Mathf.Max(0.5f, shotInterval);
            purchaseInterval = Mathf.Max(0.25f, purchaseInterval);
            fightInterval = Mathf.Max(0.25f, fightInterval);
            openingDecisionDelay = Mathf.Max(0f, openingDecisionDelay);
        }

        private void Update()
        {
            if (!authoritative ||
                cardShop == null ||
                hero == null ||
                _heroActions == null ||
                !hero.IsAlive ||
                cardShop.MatchPhase != MatchPhase.Playing ||
                Time.time < _nextDecisionAt)
            {
                return;
            }

            _nextDecisionAt = Time.time + decisionInterval;
            Think(Time.time);
        }

        public void Configure(
            CardShopCoordinator shop,
            HeroHealthAdapter controlledHero,
            IEnemyHeroActions actions,
            IWildcardBasketballService basketball = null,
            IWildcardArenaService arena = null,
            IWildcardHandService hand = null,
            IShooterRecruitService recruit = null)
        {
            cardShop = shop;
            hero = controlledHero;
            _heroActions = actions;
            _basketball = basketball;
            _arena = arena;
            _hand = hand;
            _recruit = recruit;
            _random = new DeterministicRandom(randomSeed);
            float openingAt = Time.time + openingDecisionDelay;
            _nextDecisionAt = openingAt;
            _nextShotAt = openingAt;
            _nextPurchaseAt = openingAt;
            _nextFightAt = openingAt;
        }

        public void SetPreferredEnemyHero(HeroHealthAdapter target)
        {
            preferredEnemyHero = target;
        }

        public void SetAuthority(bool isAuthoritative)
        {
            authoritative = isAuthoritative;
            if (!authoritative)
            {
                SetIntent(EnemyAIIntent.Idle);
            }
        }

        private void Think(float now)
        {
            if (now >= _nextPurchaseAt && TryPurchaseCard())
            {
                _nextPurchaseAt = now + purchaseInterval;
                return;
            }

            float healthRatio = hero.MaxHealth > 0
                ? (float)hero.CurrentHealth / hero.MaxHealth
                : 0f;
            if (healthRatio < 0.28f && _random.NextFloat01() < 0.65f)
            {
                SetIntent(EnemyAIIntent.Retreat);
                bool retreated = _heroActions.TryRetreat();
                ActionResolved?.Invoke(_intent, retreated);
                return;
            }

            bool wantsFight =
                now >= _nextFightAt &&
                cardShop.Team.ActiveFighterCount >= 3 &&
                _random.NextFloat01() < aggression;
            if (wantsFight)
            {
                _nextFightAt = now + fightInterval;
                SetIntent(EnemyAIIntent.Fight);
                bool fought =
                    _heroActions.TryEnterFightingMode() &&
                    _heroActions.TryAttackNearestEnemy();
                ActionResolved?.Invoke(_intent, fought);
                return;
            }

            if (now >= _nextShotAt)
            {
                _nextShotAt = now + shotInterval;
                SetIntent(EnemyAIIntent.Score);
                ShotZone zone = ChooseShotZone();
                float release = ChooseRelease();
                bool shot = _heroActions.TryTakeShot(zone, release);
                ActionResolved?.Invoke(_intent, shot);
                return;
            }

            SetIntent(EnemyAIIntent.Idle);
        }

        private bool TryPurchaseCard()
        {
            if (cardShop.Hand.Count == 0)
            {
                return false;
            }

            CardPlayContext context = BuildCardContext();
            int bestIndex = -1;
            int bestUtility = int.MinValue;
            for (int index = 0; index < cardShop.Hand.Count; index++)
            {
                CardPlayResult preflight = cardShop.CanPlayCard(index, context);
                if (!preflight.Succeeded)
                {
                    continue;
                }

                string contentId = cardShop.Hand[index];
                if (!cardShop.Catalog.TryGet(contentId, out RuntimeCardDefinition definition))
                {
                    continue;
                }

                int utility = ScoreCard(definition);
                if (utility > bestUtility)
                {
                    bestUtility = utility;
                    bestIndex = index;
                }
            }

            if (bestIndex < 0)
            {
                return false;
            }

            string selectedId = cardShop.Hand[bestIndex];
            cardShop.Catalog.TryGet(selectedId, out RuntimeCardDefinition selected);
            SetIntent(selected.Kind == CardKind.Fighter
                ? EnemyAIIntent.Deploy
                : EnemyAIIntent.Buy);
            CardPlayResult result = cardShop.TryPlayCard(bestIndex, context);
            ActionResolved?.Invoke(_intent, result.Succeeded);
            return result.Succeeded;
        }

        private int ScoreCard(RuntimeCardDefinition definition)
        {
            int utility = definition.Cost;
            if (definition.Kind == CardKind.Fighter)
            {
                utility += cardShop.Team.ActiveFighterCount < 8 ? 12 : 5;
            }
            else if (definition.Kind == CardKind.HeroDevelopment)
            {
                utility += hero.CurrentHealth > hero.MaxHealth * 0.6f ? 4 : 1;
            }
            else if (definition.Kind == CardKind.ShooterRecruit)
            {
                utility += 8;
            }
            else
            {
                utility += cardShop.Team.ActiveFighterCount >= 5 ? 9 : 3;
            }

            return utility + _random.NextInt(4);
        }

        private CardPlayContext BuildCardContext()
        {
            int laneRoll = _random.NextInt(3);
            LaneId lane = (LaneId)laneRoll;
            Vector3 origin = hero.transform.position;
            Vector3 forward = hero.Team == TeamId.Red ? Vector3.forward : Vector3.back;
            return new CardPlayContext
            {
                Lane = lane,
                TargetEnemyHero = preferredEnemyHero,
                SelectionPoint = origin,
                TargetPoint = origin + forward * 5f,
                Basketball = _basketball,
                Arena = _arena,
                Hand = _hand,
                Recruit = _recruit
            };
        }

        private ShotZone ChooseShotZone()
        {
            float roll = _random.NextFloat01();
            if (roll < 0.24f)
            {
                return ShotZone.LayupOrDunk;
            }

            if (roll < 0.7f)
            {
                return ShotZone.MidRange;
            }

            return ShotZone.ThreePoint;
        }

        private float ChooseRelease()
        {
            float maximumError = Mathf.Lerp(0.28f, 0.025f, timingSkill);
            float signedError = (_random.NextFloat01() * 2f - 1f) * maximumError;
            return Mathf.Clamp01(ShotTimingRules.SweetSpot + signedError);
        }

        private void SetIntent(EnemyAIIntent intent)
        {
            if (_intent == intent)
            {
                return;
            }

            _intent = intent;
            IntentChanged?.Invoke(intent);
        }

        private void ResolveInspectorServices()
        {
            _heroActions = heroActionsSource as IEnemyHeroActions;
            _basketball = basketballServiceSource as IWildcardBasketballService;
            _arena = arenaServiceSource as IWildcardArenaService;
            _hand = handServiceSource as IWildcardHandService;
            _recruit = recruitServiceSource as IShooterRecruitService;
        }
    }
}
