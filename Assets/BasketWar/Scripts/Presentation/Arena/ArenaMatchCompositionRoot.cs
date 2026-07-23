using System;
using System.Collections;
using System.Collections.Generic;
using BasketWar.Bootstrap;
using BasketWar.Core;
using BasketWar.Gameplay;
using BasketWar.Runtime.AI;
using BasketWar.Runtime.Basketball;
using BasketWar.Runtime.Cards;
using BasketWar.Runtime.Combat;
using BasketWar.Runtime.Player;
using UnityEngine;

namespace BasketWar.Presentation.Arena
{
    /// <summary>
    /// Offline prototype composition root. It upgrades the generated court primitives into
    /// a complete local-vs-AI match without making the disposable scene own gameplay state.
    /// </summary>
    [DefaultExecutionOrder(-80)]
    [DisallowMultipleComponent]
    public sealed class ArenaMatchCompositionRoot : MonoBehaviour,
        IWildcardBasketballService,
        IWildcardArenaService,
        IShooterRecruitService
    {
        [Header("Generated scene contract")]
        [SerializeField] private ArenaSceneReferences sceneReferences;
        [SerializeField] private BasketWarInputReader localInput;
        [SerializeField] private ShotMeterController localShotMeter;
        [SerializeField] private BasketballShotController localShotController;
        [SerializeField] private HeroModeController localMode;
        [SerializeField] private IsometricPlayerMotor localMotor;

        [Header("Prototype match")]
        [SerializeField] private bool autoStartOfflineMatch = true;
        [SerializeField, Range(1, 2)] private int heroesPerTeam = 1;
        [SerializeField] private uint localDeckSeed = 0xB45CE7u;
        [SerializeField] private uint rivalDeckSeed = 0xA11CEu;

        private readonly Dictionary<HeroHealthAdapter, BasketballShotController> _shotsByHero =
            new Dictionary<HeroHealthAdapter, BasketballShotController>();
        private readonly Dictionary<HeroHealthAdapter, IsometricPlayerMotor> _motorsByHero =
            new Dictionary<HeroHealthAdapter, IsometricPlayerMotor>();
        private readonly Dictionary<HeroHealthAdapter, CashEffectState> _cashEffects =
            new Dictionary<HeroHealthAdapter, CashEffectState>();
        private readonly Dictionary<TeamId, HoopDefenderRoster> _defenderRosters =
            new Dictionary<TeamId, HoopDefenderRoster>();
        private readonly Dictionary<string, int> _recruitTiers =
            new Dictionary<string, int>(StringComparer.Ordinal);

        private CombatantRegistry _registry;
        private FighterSpawner _fighterSpawner;
        private WildcardEffectController _wildcardController;
        private float _tickAccumulator;
        private bool _composed;
        private bool _finishedFeedbackSent;

        public event Action Ready;
        public event Action<string, bool> FeedbackRaised;
        public event Action<BasketScoreData> BasketRegistered;

        public MatchState Match { get; private set; }

        public HeroHealthAdapter LocalHealth { get; private set; }

        public HeroHealthAdapter RivalHealth { get; private set; }

        public CardShopCoordinator LocalCardShop { get; private set; }

        public CardShopCoordinator RivalCardShop { get; private set; }

        public EnemyMatchAIController RivalAI { get; private set; }

        public BasketWarInputReader LocalInput
        {
            get { return localInput; }
        }

        public ShotMeterController LocalShotMeter
        {
            get { return localShotMeter; }
        }

        public BasketballShotController LocalShotController
        {
            get { return localShotController; }
        }

        public HeroModeController LocalMode
        {
            get { return localMode; }
        }

        public bool IsReady
        {
            get { return _composed; }
        }

        private void Start()
        {
            if (autoStartOfflineMatch)
            {
                ComposeOfflineMatch();
            }
        }

        private void Update()
        {
            if (!_composed || Match == null || Match.Phase != MatchPhase.Playing)
            {
                ReportFinishedMatchIfNeeded();
                return;
            }

            _tickAccumulator += Time.deltaTime * MatchRules.TicksPerSecond;
            int elapsedTicks = Mathf.FloorToInt(_tickAccumulator);
            if (elapsedTicks > 0)
            {
                _tickAccumulator -= elapsedTicks;
                Match.AdvanceTicks(elapsedTicks);
                ReportFinishedMatchIfNeeded();
            }

            ExpireCashEffects(Time.time);
        }

        private void OnDestroy()
        {
            if (localShotController != null)
            {
                localShotController.BasketScored -= OnBasketScored;
                localShotController.ShotCompleted -= OnLocalShotCompleted;
            }

            BasketballShotController rivalShots =
                RivalHealth != null && _shotsByHero.TryGetValue(RivalHealth, out BasketballShotController found)
                    ? found
                    : null;
            if (rivalShots != null)
            {
                rivalShots.BasketScored -= OnBasketScored;
                rivalShots.ShotCompleted -= OnRivalShotCompleted;
            }

            if (_fighterSpawner != null)
            {
                _fighterSpawner.FighterSpawned -= OnFighterSpawned;
            }
        }

        /// <summary>
        /// Stable hook used by BasketWarSceneGenerator. Runtime discovery remains as a
        /// compatibility fallback for already-generated Arena scenes.
        /// </summary>
        public void Configure(
            ArenaSceneReferences references,
            BasketWarInputReader input,
            ShotMeterController shotMeter,
            BasketballShotController shotController,
            HeroModeController mode,
            IsometricPlayerMotor motor)
        {
            sceneReferences = references;
            localInput = input;
            localShotMeter = shotMeter;
            localShotController = shotController;
            localMode = mode;
            localMotor = motor;
        }

        public bool ComposeOfflineMatch()
        {
            if (_composed)
            {
                return true;
            }

            ResolveGeneratedSceneReferences();
            if (sceneReferences == null || localInput == null || localShotController == null)
            {
                Debug.LogError(
                    "BasketWar arena composition could not resolve the generated scene contract.",
                    this);
                return false;
            }

            Match = new MatchState(Mathf.Clamp(heroesPerTeam, 1, 2));
            Match.StartPlaying();

            _registry = GetOrAdd<CombatantRegistry>(gameObject);
            _fighterSpawner = GetOrAdd<FighterSpawner>(gameObject);
            _wildcardController = GetOrAdd<WildcardEffectController>(gameObject);
            ResolveFighterAnchors(
                out Transform redSpawn,
                out Transform blueSpawn,
                out Transform redGoal,
                out Transform blueGoal);
            _fighterSpawner.Configure(_registry, redSpawn, blueSpawn, redGoal, blueGoal);
            _fighterSpawner.FighterSpawned += OnFighterSpawned;

            ComposeLocalCaptain();
            ComposeRivalCaptain();
            EnsureDefenderAssignment(TeamId.Blue, 0, LocalHealth.transform, localShotController);

            localShotController.BasketScored += OnBasketScored;
            localShotController.ShotCompleted += OnLocalShotCompleted;
            BasketballShotController rivalShots = _shotsByHero[RivalHealth];
            rivalShots.BasketScored += OnBasketScored;
            rivalShots.ShotCompleted += OnRivalShotCompleted;

            CreateHudPresenter();
            _composed = true;
            Ready?.Invoke();
            FeedbackRaised?.Invoke("TIP-OFF  //  FIRST TO THE KNOCKOUT", true);
            return true;
        }

        public CardPlayResult TryPlayLocalCard(int handIndex)
        {
            if (!_composed || LocalCardShop == null || LocalHealth == null)
            {
                return CardPlayResult.Rejected(
                    null,
                    RuntimeCardPlayFailure.NotInitialized);
            }

            Vector3 origin = LocalHealth.transform.position;
            Vector3 target = RivalHealth != null
                ? RivalHealth.transform.position
                : origin + Vector3.right * 6f;
            CardPlayContext context = new CardPlayContext
            {
                Lane = ResolveLane(origin),
                TargetEnemyHero = RivalHealth,
                SelectionPoint = origin,
                TargetPoint = target,
                Basketball = this,
                Arena = this,
                Hand = LocalCardShop,
                Recruit = this
            };
            return LocalCardShop.TryPlayCard(handIndex, context);
        }

        public bool GrantGuaranteedMakes(
            HeroHealthAdapter hero,
            float duration,
            float moveSpeedBonus)
        {
            if (hero == null ||
                duration <= 0f ||
                !_shotsByHero.TryGetValue(hero, out BasketballShotController shot))
            {
                return false;
            }

            StartCoroutine(GuaranteedMakesRoutine(hero, shot, duration, moveSpeedBonus));
            FeedbackRaised?.Invoke("GOLD RIM RHYTHM  //  SHOTS LOCKED IN", true);
            return true;
        }

        public bool ArmDoubleCash(HeroHealthAdapter hero, float duration, int expiryRefund)
        {
            if (hero == null || duration <= 0f)
            {
                return false;
            }

            _cashEffects[hero] = new CashEffectState
            {
                DoubleCashUntil = Time.time + duration,
                DoubleCashRefund = Mathf.Max(0, expiryRefund)
            };
            return true;
        }

        public bool ApplyTimingHex(TeamId affectedTeam, float perfectWindowReduction, float duration)
        {
            if (duration <= 0f || perfectWindowReduction < 0f)
            {
                return false;
            }

            FeedbackRaised?.Invoke(
                affectedTeam == TeamId.Red
                    ? "CROOKED RIM  //  YOUR RELEASE WINDOW SHRINKS"
                    : "CROOKED RIM HEXED THE RIVAL",
                affectedTeam != TeamId.Red);
            return true;
        }

        public bool ArmGlassFloorWager(
            HeroHealthAdapter hero,
            int wagerCash,
            float duration,
            int blockedShotRefund)
        {
            if (hero == null || duration <= 0f || wagerCash < 0)
            {
                return false;
            }

            if (!_cashEffects.TryGetValue(hero, out CashEffectState state))
            {
                state = new CashEffectState();
            }

            state.WagerUntil = Time.time + duration;
            state.WagerCash = wagerCash;
            state.BlockedRefund = Mathf.Max(0, blockedShotRefund);
            _cashEffects[hero] = state;
            return true;
        }

        public bool AddReserveDefender(
            TeamId defendingTeam,
            int health,
            float duration,
            int bonusDashes)
        {
            HeroHealthAdapter shooter = defendingTeam == TeamId.Red ? RivalHealth : LocalHealth;
            if (shooter == null || duration <= 0f)
            {
                return false;
            }

            int stableId = 1000 + Mathf.RoundToInt(Time.time * 10f);
            if (!EnsureDefenderAssignment(defendingTeam, stableId, shooter.transform, null))
            {
                return false;
            }

            StartCoroutine(RemoveDefenderAfter(defendingTeam, stableId, duration));
            FeedbackRaised?.Invoke("IRONWALL CALLED TO THE RIM", true);
            return true;
        }

        public bool SummonLeagueLegend(
            TeamId team,
            int ownerHeroSlot,
            float duration,
            int maximumAttempts,
            float timingQuality,
            bool hasEvasiveCrossover)
        {
            if (duration <= 0f || maximumAttempts <= 0 || Match == null)
            {
                return false;
            }

            StartCoroutine(LeagueLegendRoutine(
                team,
                ownerHeroSlot,
                duration,
                maximumAttempts,
                Mathf.Clamp01(timingQuality)));
            FeedbackRaised?.Invoke("THE LEAGUE LEGEND ENTERS THE COURT", true);
            return true;
        }

        public bool SpawnBackboardBastion(
            TeamId team,
            Vector3 position,
            int health,
            float duration,
            float reflectFraction)
        {
            if (duration <= 0f)
            {
                return false;
            }

            GameObject bastion = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bastion.name = team + " Backboard Bastion";
            bastion.transform.SetParent(transform, true);
            bastion.transform.position = position + Vector3.up * 1.1f;
            bastion.transform.localScale = new Vector3(1.8f, 2.2f, 0.35f);
            TintRenderer(
                bastion.GetComponent<Renderer>(),
                team == TeamId.Red
                    ? new Color(0.9f, 0.12f, 0.18f)
                    : new Color(0.08f, 0.55f, 1f));
            Destroy(bastion, duration);
            return true;
        }

        public bool CanApplyRecruit(
            string contentId,
            TeamId team,
            int ownerHeroSlot,
            out bool upgradesExisting)
        {
            string key = BuildRecruitKey(contentId, team, ownerHeroSlot);
            upgradesExisting = _recruitTiers.ContainsKey(key);
            return !upgradesExisting || _recruitTiers[key] < 3;
        }

        public bool ApplyRecruit(
            string contentId,
            TeamId team,
            int ownerHeroSlot,
            int tier)
        {
            string key = BuildRecruitKey(contentId, team, ownerHeroSlot);
            _recruitTiers[key] = Mathf.Clamp(tier, 1, 3);
            StartCoroutine(RecruitScoringRoutine(team, ownerHeroSlot, key, tier));

            HeroHealthAdapter recruitingShooter = team == TeamId.Red ? LocalHealth : RivalHealth;
            if (recruitingShooter != null)
            {
                int defenderId = 2000 + _recruitTiers.Count;
                EnsureDefenderAssignment(
                    MatchRules.OpponentOf(team),
                    defenderId,
                    recruitingShooter.transform,
                    null);
            }

            FeedbackRaised?.Invoke(
                CardPresentationText.GetDisplayName(contentId).ToUpperInvariant() +
                " JOINS THE SCORING UNIT",
                true);
            return true;
        }

        private void ResolveGeneratedSceneReferences()
        {
            if (sceneReferences == null)
            {
                sceneReferences = FindFirstObjectByType<ArenaSceneReferences>();
            }

            if (localInput == null)
            {
                localInput = FindFirstObjectByType<BasketWarInputReader>();
            }

            GameObject localHero = localInput != null ? localInput.gameObject : null;
            if (localHero == null)
            {
                return;
            }

            localShotMeter = localShotMeter != null
                ? localShotMeter
                : localHero.GetComponent<ShotMeterController>();
            localShotController = localShotController != null
                ? localShotController
                : localHero.GetComponent<BasketballShotController>();
            localMode = localMode != null ? localMode : localHero.GetComponent<HeroModeController>();
            localMotor = localMotor != null ? localMotor : localHero.GetComponent<IsometricPlayerMotor>();
        }

        private void ComposeLocalCaptain()
        {
            GameObject captain = localInput.gameObject;
            LocalHealth = GetOrAdd<HeroHealthAdapter>(captain);
            HeroCombatController combat = GetOrAdd<HeroCombatController>(captain);
            combat.Configure(localInput, localMode, LocalHealth, _registry, captain.transform);

            LocalCardShop = GetOrAdd<CardShopCoordinator>(captain);
            LocalCardShop.ConfigureRuntimeReferences(
                _fighterSpawner,
                _wildcardController,
                _registry,
                LocalHealth);
            LocalCardShop.Initialize(Match, TeamId.Red, 0, localDeckSeed);
            _shotsByHero[LocalHealth] = localShotController;
            if (localMotor != null)
            {
                Transform spawn = FindSpawn(TeamId.Red, 0);
                localMotor.ConfigureArenaBounds(
                    sceneReferences != null && sceneReferences.CourtCenter != null
                        ? sceneReferences.CourtCenter.position
                        : Vector3.zero,
                    new Vector2(13.1f, 6.6f),
                    spawn != null ? spawn.position : captain.transform.position);
                _motorsByHero[LocalHealth] = localMotor;
            }
        }

        private void ComposeRivalCaptain()
        {
            Transform spawn = FindSpawn(TeamId.Blue, 0);
            GameObject rival = ResolveOrCreateRival(spawn);
            EnsureHeroPhysics(rival);

            HeroModeController mode = GetOrAdd<HeroModeController>(rival);
            mode.Configure(null);
            Rigidbody body = rival.GetComponent<Rigidbody>();
            IsometricPlayerMotor motor = GetOrAdd<IsometricPlayerMotor>(rival);
            motor.Configure(null, body, sceneReferences != null ? sceneReferences.GameplayCamera.transform : null);
            motor.ConfigureArenaBounds(
                sceneReferences != null && sceneReferences.CourtCenter != null
                    ? sceneReferences.CourtCenter.position
                    : Vector3.zero,
                new Vector2(13.1f, 6.6f),
                spawn != null ? spawn.position : rival.transform.position);
            motor.UseExternalMoveIntent();

            HoopTrigger attackedHoop = FindHoopTrigger(TeamId.Red);
            ShotZoneResolver zone = GetOrAdd<ShotZoneResolver>(rival);
            zone.Configure(attackedHoop != null ? attackedHoop.transform : rival.transform);
            Transform release = EnsureChild(rival.transform, "BallReleasePoint", new Vector3(-0.42f, 1.28f, 0.18f));
            BasketballShotController shots = GetOrAdd<BasketballShotController>(rival);
            shots.Configure(
                TeamId.Blue,
                0,
                null,
                mode,
                motor,
                zone,
                attackedHoop,
                release);

            RivalHealth = GetOrAdd<HeroHealthAdapter>(rival);
            HeroCombatController combat = GetOrAdd<HeroCombatController>(rival);
            combat.Configure(null, mode, RivalHealth, _registry, rival.transform);

            RivalCardShop = GetOrAdd<CardShopCoordinator>(rival);
            RivalCardShop.ConfigureRuntimeReferences(
                _fighterSpawner,
                _wildcardController,
                _registry,
                RivalHealth);
            RivalCardShop.Initialize(Match, TeamId.Blue, 0, rivalDeckSeed);

            DefaultEnemyHeroActions actions = GetOrAdd<DefaultEnemyHeroActions>(rival);
            actions.Configure(shots, mode, combat);
            RivalAI = GetOrAdd<EnemyMatchAIController>(rival);
            RivalAI.Configure(
                RivalCardShop,
                RivalHealth,
                actions,
                this,
                this,
                RivalCardShop,
                this);
            RivalAI.SetPreferredEnemyHero(LocalHealth);

            _shotsByHero[RivalHealth] = shots;
            _motorsByHero[RivalHealth] = motor;
            EnsureDefenderAssignment(TeamId.Red, 0, RivalHealth.transform, shots);
        }

        private void CreateHudPresenter()
        {
            ArenaHudPresenter presenter = GetOrAdd<ArenaHudPresenter>(gameObject);
            CardArtLibrary art = Resources.Load<CardArtLibrary>("Generated/BasketWarCardArtLibrary");
            presenter.Initialize(this, art);
        }

        private void OnBasketScored(BasketScoreData score)
        {
            if (Match == null ||
                !Match.RegisterMadeBasket(score.Team, score.ShooterSlot, score.Zone))
            {
                return;
            }

            HeroHealthAdapter scorer = score.Team == TeamId.Red ? LocalHealth : RivalHealth;
            if (scorer != null &&
                _cashEffects.TryGetValue(scorer, out CashEffectState cashEffect))
            {
                if (Time.time <= cashEffect.DoubleCashUntil)
                {
                    scorer.State.AddCash(score.CashValue);
                    cashEffect.DoubleCashUsed = true;
                    cashEffect.DoubleCashUntil = 0f;
                    cashEffect.DoubleCashRefund = 0;
                }

                if (Time.time <= cashEffect.WagerUntil && cashEffect.WagerCash > 0)
                {
                    scorer.State.AddCash(cashEffect.WagerCash + score.CashValue);
                    cashEffect.WagerCash = 0;
                    cashEffect.WagerUntil = 0f;
                    cashEffect.BlockedRefund = 0;
                }

                _cashEffects[scorer] = cashEffect;
            }

            BasketRegistered?.Invoke(score);
            FeedbackRaised?.Invoke(
                (score.Team == TeamId.Red ? "BUCKET" : "RIVAL SCORES") +
                "  +" + score.ScoreValue +
                (score.Team == TeamId.Red ? " CASH" : string.Empty),
                score.Team == TeamId.Red);
        }

        private void OnLocalShotCompleted(ShotCompletionData completion)
        {
            ResolveMissedWager(LocalHealth, completion);
        }

        private void OnRivalShotCompleted(ShotCompletionData completion)
        {
            ResolveMissedWager(RivalHealth, completion);
        }

        private void ResolveMissedWager(
            HeroHealthAdapter hero,
            ShotCompletionData completion)
        {
            if (hero == null ||
                completion.BasketConfirmed ||
                !_cashEffects.TryGetValue(hero, out CashEffectState state) ||
                Time.time > state.WagerUntil ||
                state.WagerCash <= 0)
            {
                return;
            }

            if (completion.ResolvedOutcome.Blocked && state.BlockedRefund > 0)
            {
                hero.State.AddCash(state.BlockedRefund);
            }

            state.WagerCash = 0;
            state.WagerUntil = 0f;
            state.BlockedRefund = 0;
            _cashEffects[hero] = state;
        }

        private IEnumerator GuaranteedMakesRoutine(
            HeroHealthAdapter hero,
            BasketballShotController shot,
            float duration,
            float moveSpeedBonus)
        {
            float originalSpeed = 0f;
            bool adjustedSpeed = _motorsByHero.TryGetValue(hero, out IsometricPlayerMotor motor);
            if (adjustedSpeed)
            {
                originalSpeed = motor.MoveSpeed;
                motor.MoveSpeed = originalSpeed * (1f + Mathf.Max(0f, moveSpeedBonus));
            }

            shot.SetGuaranteedMakeEffect(true);
            yield return new WaitForSeconds(duration);
            if (shot != null)
            {
                shot.SetGuaranteedMakeEffect(false);
            }

            if (adjustedSpeed && motor != null)
            {
                motor.MoveSpeed = originalSpeed;
            }
        }

        private IEnumerator RemoveDefenderAfter(TeamId team, int id, float duration)
        {
            yield return new WaitForSeconds(duration);
            if (_defenderRosters.TryGetValue(team, out HoopDefenderRoster roster) && roster != null)
            {
                roster.RequestRemoveAssignment(id);
            }
        }

        private IEnumerator LeagueLegendRoutine(
            TeamId team,
            int ownerHeroSlot,
            float duration,
            int maximumAttempts,
            float timingQuality)
        {
            Transform spawn = FindSpawn(team, ownerHeroSlot);
            GameObject legend = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            legend.name = team + " League Legend";
            legend.transform.SetParent(transform, true);
            legend.transform.position = (spawn != null ? spawn.position : transform.position) + Vector3.up;
            legend.transform.localScale = new Vector3(0.8f, 1.15f, 0.8f);
            TintRenderer(
                legend.GetComponent<Renderer>(),
                new Color(1f, 0.73f, 0.25f, 1f));

            float interval = duration / maximumAttempts;
            for (int attempt = 0; attempt < maximumAttempts; attempt++)
            {
                yield return new WaitForSeconds(interval);
                if (Match == null || Match.Phase != MatchPhase.Playing)
                {
                    break;
                }

                float makeThreshold = Mathf.Lerp(0.5f, 0.92f, timingQuality);
                float deterministicRoll = Mathf.Repeat((attempt + 1) * 0.6180339f, 1f);
                if (deterministicRoll <= makeThreshold &&
                    Match.RegisterMadeBasket(team, ownerHeroSlot, ShotZone.ThreePoint))
                {
                    FeedbackRaised?.Invoke("LEAGUE LEGEND  //  THREE POINT STRIKE", team == TeamId.Red);
                }
            }

            Destroy(legend);
        }

        private IEnumerator RecruitScoringRoutine(
            TeamId team,
            int ownerHeroSlot,
            string key,
            int startingTier)
        {
            int sequence = 0;
            while (_composed && Match != null && Match.Phase == MatchPhase.Playing)
            {
                int currentTier = _recruitTiers.TryGetValue(key, out int tier)
                    ? tier
                    : startingTier;
                yield return new WaitForSeconds(Mathf.Lerp(9f, 5.5f, (currentTier - 1) / 2f));
                if (!_recruitTiers.ContainsKey(key) || Match.Phase != MatchPhase.Playing)
                {
                    yield break;
                }

                sequence++;
                if (sequence % 3 != 0)
                {
                    Match.RegisterMadeBasket(
                        team,
                        ownerHeroSlot,
                        currentTier >= 3 ? ShotZone.ThreePoint : ShotZone.MidRange);
                }
            }
        }

        private bool EnsureDefenderAssignment(
            TeamId defendedTeam,
            int shooterId,
            Transform shooter,
            BasketballShotController shot)
        {
            HoopDefenderRoster roster = GetOrCreateDefenderRoster(defendedTeam);
            if (roster == null ||
                !roster.EnsureAssignment(shooterId, shooter, out HoopDefenderController defender))
            {
                return false;
            }

            AddDefenderVisualIfMissing(defender, defendedTeam);
            shot?.SetPairedDefender(defender);
            return true;
        }

        private HoopDefenderRoster GetOrCreateDefenderRoster(TeamId defendedTeam)
        {
            if (_defenderRosters.TryGetValue(defendedTeam, out HoopDefenderRoster existing) &&
                existing != null)
            {
                return existing;
            }

            HoopAnchor anchor = FindHoopAnchor(defendedTeam);
            if (anchor == null)
            {
                return null;
            }

            HoopDefenderRoster roster =
                anchor.GetComponent<HoopDefenderRoster>() ??
                anchor.gameObject.AddComponent<HoopDefenderRoster>();
            Transform container = EnsureChild(
                anchor.transform,
                defendedTeam + " Runtime Defenders",
                Vector3.zero);
            roster.Configure(anchor.transform, null, container);
            _defenderRosters[defendedTeam] = roster;
            return roster;
        }

        private void ResolveFighterAnchors(
            out Transform redSpawn,
            out Transform blueSpawn,
            out Transform redGoal,
            out Transform blueGoal)
        {
            redSpawn = FindSpawn(TeamId.Red, 0) ?? transform;
            blueSpawn = FindSpawn(TeamId.Blue, 0) ?? transform;
            HoopAnchor redHoop = FindHoopAnchor(TeamId.Red);
            HoopAnchor blueHoop = FindHoopAnchor(TeamId.Blue);
            redGoal = redHoop != null ? redHoop.transform : redSpawn;
            blueGoal = blueHoop != null ? blueHoop.transform : blueSpawn;
        }

        private Transform FindSpawn(TeamId team, int slot)
        {
            if (sceneReferences == null)
            {
                return null;
            }

            IReadOnlyList<TeamSpawnMarker> spawns = sceneReferences.HeroSpawns;
            for (int index = 0; index < spawns.Count; index++)
            {
                TeamSpawnMarker marker = spawns[index];
                if (marker != null && marker.Team == team && marker.SlotIndex == slot)
                {
                    return marker.transform;
                }
            }

            return null;
        }

        private HoopAnchor FindHoopAnchor(TeamId defendedTeam)
        {
            if (sceneReferences == null)
            {
                return null;
            }

            IReadOnlyList<HoopAnchor> hoops = sceneReferences.Hoops;
            for (int index = 0; index < hoops.Count; index++)
            {
                HoopAnchor hoop = hoops[index];
                if (hoop != null && hoop.DefendedBy == defendedTeam)
                {
                    return hoop;
                }
            }

            return null;
        }

        private HoopTrigger FindHoopTrigger(TeamId defendedTeam)
        {
            HoopAnchor anchor = FindHoopAnchor(defendedTeam);
            return anchor != null ? anchor.GetComponentInChildren<HoopTrigger>(true) : null;
        }

        private GameObject ResolveOrCreateRival(Transform spawn)
        {
            HeroHealthAdapter[] heroes = FindObjectsByType<HeroHealthAdapter>(FindObjectsSortMode.None);
            for (int index = 0; index < heroes.Length; index++)
            {
                if (heroes[index] != null && heroes[index].Team == TeamId.Blue)
                {
                    return heroes[index].gameObject;
                }
            }

            GameObject standIn = GameObject.Find("BlueCaptain_StandIn");
            GameObject rival = standIn != null ? standIn : new GameObject("RivalCaptain_Blue");
            if (spawn != null)
            {
                rival.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            }

            if (rival.GetComponentInChildren<Renderer>(true) == null)
            {
                GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                visual.name = "Rival Visual";
                visual.transform.SetParent(rival.transform, false);
                visual.transform.localPosition = Vector3.up;
                Collider visualCollider = visual.GetComponent<Collider>();
                if (visualCollider != null)
                {
                    Destroy(visualCollider);
                }

                TintRenderer(visual.GetComponent<Renderer>(), new Color(0.08f, 0.55f, 1f));
            }

            return rival;
        }

        private static void EnsureHeroPhysics(GameObject hero)
        {
            CapsuleCollider collider = hero.GetComponent<CapsuleCollider>();
            if (collider == null)
            {
                collider = hero.AddComponent<CapsuleCollider>();
                collider.center = new Vector3(0f, 0.95f, 0f);
                collider.radius = 0.36f;
                collider.height = 1.9f;
            }

            Rigidbody body = hero.GetComponent<Rigidbody>();
            if (body == null)
            {
                body = hero.AddComponent<Rigidbody>();
                body.mass = 75f;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                body.constraints = RigidbodyConstraints.FreezeRotation;
            }
        }

        private void OnFighterSpawned(TroopCombatant fighter)
        {
            if (fighter == null || fighter.GetComponentInChildren<Renderer>(true) != null)
            {
                return;
            }

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = "Generated Fighter Visual";
            visual.transform.SetParent(fighter.transform, false);
            visual.transform.localPosition = Vector3.up * 0.72f;
            visual.transform.localScale = new Vector3(0.56f, 0.72f, 0.56f);
            Collider collider = visual.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }

            TintRenderer(
                visual.GetComponent<Renderer>(),
                fighter.Team == TeamId.Red
                    ? new Color(0.92f, 0.12f, 0.16f)
                    : new Color(0.06f, 0.52f, 1f));
        }

        private static void AddDefenderVisualIfMissing(
            HoopDefenderController defender,
            TeamId team)
        {
            if (defender == null || defender.GetComponentInChildren<Renderer>(true) != null)
            {
                return;
            }

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = "Defender Visual";
            visual.transform.SetParent(defender.transform, false);
            visual.transform.localPosition = Vector3.up * 0.85f;
            visual.transform.localScale = new Vector3(0.65f, 0.85f, 0.65f);
            Collider collider = visual.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }

            TintRenderer(
                visual.GetComponent<Renderer>(),
                team == TeamId.Red
                    ? new Color(0.85f, 0.1f, 0.14f)
                    : new Color(0.06f, 0.46f, 0.95f));
        }

        private void ReportFinishedMatchIfNeeded()
        {
            if (_finishedFeedbackSent ||
                Match == null ||
                Match.Phase != MatchPhase.Finished ||
                Match.Result == null)
            {
                return;
            }

            _finishedFeedbackSent = true;
            string message = Match.Result.HasWinner
                ? Match.Result.Winner + " TEAM WINS  //  " + Match.Result.Reason
                : "OVERTIME DRAW";
            FeedbackRaised?.Invoke(message.ToUpperInvariant(), Match.Result.HasWinner && Match.Result.Winner == TeamId.Red);
        }

        private void ExpireCashEffects(float now)
        {
            if (_cashEffects.Count == 0)
            {
                return;
            }

            var expired = new List<HeroHealthAdapter>();
            foreach (KeyValuePair<HeroHealthAdapter, CashEffectState> pair in _cashEffects)
            {
                CashEffectState state = pair.Value;
                if (state.DoubleCashUntil > 0f && now > state.DoubleCashUntil)
                {
                    if (!state.DoubleCashUsed &&
                        state.DoubleCashRefund > 0 &&
                        pair.Key != null)
                    {
                        pair.Key.State.AddCash(state.DoubleCashRefund);
                    }

                    state.DoubleCashRefund = 0;
                    state.DoubleCashUntil = 0f;
                }

                if (state.WagerUntil > 0f && now > state.WagerUntil)
                {
                    state.WagerCash = 0;
                    state.WagerUntil = 0f;
                }

                if (state.DoubleCashUntil <= 0f && state.WagerUntil <= 0f)
                {
                    expired.Add(pair.Key);
                }
            }

            for (int index = 0; index < expired.Count; index++)
            {
                _cashEffects.Remove(expired[index]);
            }
        }

        private LaneId ResolveLane(Vector3 position)
        {
            if (sceneReferences == null || sceneReferences.SoftLaneCenters.Count < 3)
            {
                return LaneId.Center;
            }

            float bestDistance = float.MaxValue;
            int bestIndex = 1;
            for (int index = 0; index < 3; index++)
            {
                Transform lane = sceneReferences.SoftLaneCenters[index];
                if (lane == null)
                {
                    continue;
                }

                float distance = Mathf.Abs(lane.position.z - position.z);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestIndex = index;
                }
            }

            return (LaneId)bestIndex;
        }

        private static Transform EnsureChild(
            Transform parent,
            string name,
            Vector3 localPosition)
        {
            Transform existing = parent.Find(name);
            if (existing != null)
            {
                return existing;
            }

            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = localPosition;
            return child;
        }

        private static T GetOrAdd<T>(GameObject owner) where T : Component
        {
            T component = owner.GetComponent<T>();
            return component != null ? component : owner.AddComponent<T>();
        }

        private static void TintRenderer(Renderer renderer, Color color)
        {
            if (renderer == null)
            {
                return;
            }

            Material material = renderer.material;
            material.color = color;
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }
        }

        private static string BuildRecruitKey(string contentId, TeamId team, int ownerHeroSlot)
        {
            return contentId + ":" + (int)team + ":" + ownerHeroSlot;
        }

        [Serializable]
        private sealed class CashEffectState
        {
            public float DoubleCashUntil;
            public int DoubleCashRefund;
            public bool DoubleCashUsed;
            public float WagerUntil;
            public int WagerCash;
            public int BlockedRefund;
        }
    }
}
