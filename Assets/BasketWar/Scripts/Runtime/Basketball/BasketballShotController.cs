using System;
using BasketWar.Core;
using BasketWar.Gameplay;
using BasketWar.Runtime.Player;
using UnityEngine;

namespace BasketWar.Runtime.Basketball
{
    /// <summary>
    /// Orchestrates one shooter's personal ball. Competitive results are resolved once at
    /// release, while HoopTrigger provides the physical basket confirmation used for scoring.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BasketballShotController : MonoBehaviour
    {
        [Header("Identity")]
        [SerializeField] private TeamId team;
        [SerializeField, Range(0, 1)] private int shooterSlot;

        [Header("Composition")]
        [SerializeField] private ShotMeterController shotMeter;
        [SerializeField] private HeroModeController modeController;
        [SerializeField] private IsometricPlayerMotor playerMotor;
        [SerializeField] private ShotZoneResolver zoneResolver;
        [SerializeField] private HoopTrigger attackedHoop;
        [SerializeField] private HoopDefenderController pairedDefender;
        [SerializeField] private Transform releasePoint;
        [SerializeField] private BasketballProjectile projectilePrefab;

        [Header("Flight")]
        [SerializeField, Min(0.1f)] private float flightDuration = 0.78f;
        [SerializeField, Min(0f)] private float arcHeight = 3.2f;
        [SerializeField, Min(0f)] private float missedShotOffset = 1.4f;
        [SerializeField, Min(0f)] private float ballRecoverySeconds = 0.55f;
        [SerializeField] private int randomSeed = 1337;

        private DeterministicRandom _random;
        private Func<float> _randomRollProvider;
        private BasketballProjectile _activeProjectile;
        private bool _ballAvailable = true;
        private bool _guaranteedMakeEffect;
        private float _ballReturnTime;
        private int _nextShotId = 1;

        public event Action<bool> BallAvailabilityChanged;
        public event Action<ShotRejectionReason> ShotRejected;
        public event Action<ShotLaunchData> ShotLaunched;
        public event Action<BasketScoreData> BasketScored;
        public event Action<ShotCompletionData> ShotCompleted;

        public bool BallAvailable
        {
            get { return _ballAvailable; }
        }

        public bool IsShotInFlight
        {
            get { return _activeProjectile != null && _activeProjectile.IsInFlight; }
        }

        public BasketballProjectile ActiveProjectile
        {
            get { return _activeProjectile; }
        }

        private void Awake()
        {
            if (releasePoint == null)
            {
                releasePoint = transform;
            }

            ResetRandom(randomSeed);
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
            CancelActiveShot();
            SetBallAvailableInternal(true);
        }

        private void Update()
        {
            if (!_ballAvailable &&
                _activeProjectile == null &&
                Time.time >= _ballReturnTime)
            {
                SetBallAvailableInternal(true);
            }
        }

        public void Configure(
            TeamId shootingTeam,
            int heroSlot,
            ShotMeterController meter,
            HeroModeController mode,
            IsometricPlayerMotor motor,
            ShotZoneResolver shotZoneResolver,
            HoopTrigger hoop,
            Transform ballReleasePoint = null,
            BasketballProjectile ballPrefab = null,
            HoopDefenderController defender = null)
        {
            if (heroSlot < 0 || heroSlot > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(heroSlot));
            }

            if (isActiveAndEnabled)
            {
                Unsubscribe();
            }

            team = shootingTeam;
            shooterSlot = heroSlot;
            shotMeter = meter;
            modeController = mode;
            playerMotor = motor;
            zoneResolver = shotZoneResolver;
            attackedHoop = hoop;
            releasePoint = ballReleasePoint != null ? ballReleasePoint : transform;
            projectilePrefab = ballPrefab;
            pairedDefender = defender;

            if (isActiveAndEnabled)
            {
                Subscribe();
            }
        }

        public void SetPairedDefender(HoopDefenderController defender)
        {
            pairedDefender = defender;
        }

        public void SetGuaranteedMakeEffect(bool active)
        {
            _guaranteedMakeEffect = active;
        }

        public void SetRandomRollProvider(Func<float> randomRollProvider)
        {
            _randomRollProvider = randomRollProvider;
        }

        public void ResetRandom(int seed)
        {
            randomSeed = seed;
            _random = new DeterministicRandom(unchecked((uint)seed));
        }

        public bool CanBeginShot()
        {
            return GetRejectionReason() == ShotRejectionReason.None;
        }

        public bool TryLaunchShot(ShotReleaseData release)
        {
            ShotRejectionReason rejection = GetRejectionReason();
            if (rejection != ShotRejectionReason.None)
            {
                ShotRejected?.Invoke(rejection);
                pairedDefender?.EndObservingShot(transform);
                return false;
            }

            Vector3 releasePosition = releasePoint != null ? releasePoint.position : transform.position;
            ShotZone zone = zoneResolver.Classify(releasePosition);
            Vector3 hoopPosition = attackedHoop.transform.position;
            DefenderContest contest = pairedDefender != null
                ? pairedDefender.EvaluateContest(transform, releasePosition, hoopPosition)
                : DefenderContest.Uncontested;
            float movementPenalty = playerMotor != null ? playerMotor.NormalizedSpeed : 0f;
            ShotAttempt attempt = new ShotAttempt(
                zone,
                release.TimingGrade,
                contest.Pressure,
                movementPenalty,
                contest.Blocked,
                _guaranteedMakeEffect);
            ShotOutcome outcome = ShotResolver.Resolve(attempt, NextRandomRoll());

            int shotId = _nextShotId++;
            BasketballProjectile projectile = CreateProjectile(shotId);
            if (projectile == null)
            {
                ShotRejected?.Invoke(ShotRejectionReason.ProjectileCreationFailed);
                pairedDefender?.EndObservingShot(transform);
                return false;
            }

            Vector3 flightEnd = CalculateFlightEnd(outcome, hoopPosition);
            BasketballFlightSetup setup = new BasketballFlightSetup(
                shotId,
                releasePosition,
                flightEnd,
                arcHeight,
                flightDuration,
                zone,
                release.TimingGrade,
                outcome,
                attackedHoop);

            _activeProjectile = projectile;
            projectile.BasketConfirmed += OnProjectileBasketConfirmed;
            projectile.FlightCompleted += OnProjectileFlightCompleted;
            SetBallAvailableInternal(false);
            projectile.Launch(setup);
            ShotLaunched?.Invoke(new ShotLaunchData(
                shotId,
                team,
                shooterSlot,
                zone,
                release,
                outcome,
                projectile));
            return true;
        }

        public void ForceBallRecovery()
        {
            CancelActiveShot();
            SetBallAvailableInternal(true);
        }

        private ShotRejectionReason GetRejectionReason()
        {
            if (modeController != null && modeController.CurrentMode != HeroMode.Basketball)
            {
                return ShotRejectionReason.WrongHeroMode;
            }

            if (!_ballAvailable || _activeProjectile != null)
            {
                return ShotRejectionReason.BallUnavailable;
            }

            if (attackedHoop == null)
            {
                return ShotRejectionReason.MissingHoop;
            }

            return zoneResolver == null
                ? ShotRejectionReason.MissingZoneResolver
                : ShotRejectionReason.None;
        }

        private void Subscribe()
        {
            if (shotMeter != null)
            {
                shotMeter.SetChargePermission(CanBeginShot);
                shotMeter.ChargeStarted += OnChargeStarted;
                shotMeter.ShotReleased += OnShotReleased;
                shotMeter.ChargeCancelled += OnChargeCancelled;
            }

            if (modeController != null)
            {
                modeController.ModeChanged += OnModeChanged;
            }
        }

        private void Unsubscribe()
        {
            if (shotMeter != null)
            {
                shotMeter.SetChargePermission(null);
                shotMeter.ChargeStarted -= OnChargeStarted;
                shotMeter.ShotReleased -= OnShotReleased;
                shotMeter.ChargeCancelled -= OnChargeCancelled;
            }

            if (modeController != null)
            {
                modeController.ModeChanged -= OnModeChanged;
            }
        }

        private void OnChargeStarted()
        {
            pairedDefender?.BeginObservingShot(transform);
        }

        private void OnShotReleased(ShotReleaseData release)
        {
            TryLaunchShot(release);
        }

        private void OnChargeCancelled()
        {
            pairedDefender?.EndObservingShot(transform);
        }

        private void OnModeChanged(HeroMode mode)
        {
            if (mode != HeroMode.Basketball)
            {
                shotMeter?.CancelCharge();
            }
        }

        private void OnProjectileBasketConfirmed(BasketballProjectile projectile)
        {
            if (!ReferenceEquals(projectile, _activeProjectile))
            {
                return;
            }

            int value = MatchRules.GetBasketValue(projectile.ReleaseZone);
            BasketScored?.Invoke(new BasketScoreData(
                projectile.ShotId,
                team,
                shooterSlot,
                projectile.ReleaseZone,
                value));
        }

        private void OnProjectileFlightCompleted(BasketballProjectile projectile)
        {
            if (!ReferenceEquals(projectile, _activeProjectile))
            {
                return;
            }

            projectile.BasketConfirmed -= OnProjectileBasketConfirmed;
            projectile.FlightCompleted -= OnProjectileFlightCompleted;
            ShotCompleted?.Invoke(new ShotCompletionData(
                projectile.ShotId,
                projectile.ReleaseZone,
                projectile.Outcome,
                projectile.BasketWasConfirmed));

            pairedDefender?.EndObservingShot(transform);
            _activeProjectile = null;
            _ballReturnTime = Time.time + ballRecoverySeconds;
            Destroy(projectile.gameObject);
        }

        private BasketballProjectile CreateProjectile(int shotId)
        {
            if (projectilePrefab != null)
            {
                return Instantiate(projectilePrefab);
            }

            GameObject ballObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ballObject.name = "Basketball_" + shotId;
            ballObject.transform.localScale = Vector3.one * 0.34f;
            return ballObject.AddComponent<BasketballProjectile>();
        }

        private Vector3 CalculateFlightEnd(ShotOutcome outcome, Vector3 hoopPosition)
        {
            Vector3 end = hoopPosition + Vector3.down * 0.8f;
            if (outcome.Blocked && pairedDefender != null)
            {
                return pairedDefender.transform.position + Vector3.up * 0.9f;
            }

            if (!outcome.Made)
            {
                float angle = NextRandomRoll() * Mathf.PI * 2f;
                float radius = Mathf.Lerp(missedShotOffset * 0.55f, missedShotOffset, NextRandomRoll());
                end += new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            }

            return end;
        }

        private float NextRandomRoll()
        {
            float roll = _randomRollProvider != null
                ? _randomRollProvider()
                : _random.NextFloat01();
            return Mathf.Clamp(roll, 0f, 0.999999f);
        }

        private void CancelActiveShot()
        {
            if (_activeProjectile == null)
            {
                pairedDefender?.EndObservingShot(transform);
                return;
            }

            BasketballProjectile projectile = _activeProjectile;
            _activeProjectile = null;
            projectile.BasketConfirmed -= OnProjectileBasketConfirmed;
            projectile.FlightCompleted -= OnProjectileFlightCompleted;
            projectile.CancelFlight();
            Destroy(projectile.gameObject);
            pairedDefender?.EndObservingShot(transform);
        }

        private void SetBallAvailableInternal(bool available)
        {
            if (_ballAvailable == available)
            {
                return;
            }

            _ballAvailable = available;
            if (!available)
            {
                shotMeter?.CancelCharge();
            }

            BallAvailabilityChanged?.Invoke(_ballAvailable);
        }
    }
}
