using System;
using UnityEngine;

namespace BasketWar.Runtime.Basketball
{
    /// <summary>
    /// A bounded hoop-specialist AI. It guards the rim, closes out a paired shooter while
    /// charging, and exposes deterministic contest pressure plus cooldown-governed blocks.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HoopDefenderController : MonoBehaviour
    {
        [SerializeField] private Transform hoopTarget;
        [SerializeField] private Transform shooterTarget;
        [SerializeField, Min(0f)] private float moveSpeed = 5.25f;
        [SerializeField, Min(0.1f)] private float guardDistanceFromHoop = 2.1f;
        [SerializeField, Min(0.1f)] private float closeoutDistanceFromShooter = 1.45f;
        [SerializeField, Min(0.1f)] private float pressureRadius = 5f;
        [SerializeField, Min(0.1f)] private float blockReach = 2.2f;
        [SerializeField, Min(0.05f)] private float blockLaneWidth = 0.9f;
        [SerializeField, Min(0f)] private float reactionSeconds = 0.24f;
        [SerializeField, Min(0f)] private float blockCooldownSeconds = 1.1f;
        [SerializeField] private bool simulationEnabled = true;

        private Transform _observedShooter;
        private float _observedSince;
        private float _nextBlockTime;

        public event Action<HoopDefenderController> ContestTelegraphed;
        public event Action<HoopDefenderController> BlockAttempted;

        public Transform HoopTarget
        {
            get { return hoopTarget; }
        }

        public Transform ShooterTarget
        {
            get { return shooterTarget; }
        }

        public bool IsContestActive
        {
            get { return _observedShooter != null; }
        }

        public bool SimulationEnabled
        {
            get { return simulationEnabled; }
            set { simulationEnabled = value; }
        }

        private void Update()
        {
            if (!simulationEnabled || hoopTarget == null || shooterTarget == null)
            {
                return;
            }

            Vector3 desiredPosition = GetDesiredPosition();
            transform.position = Vector3.MoveTowards(
                transform.position,
                desiredPosition,
                moveSpeed * Time.deltaTime);

            Vector3 lookDirection = shooterTarget.position - transform.position;
            lookDirection.y = 0f;
            if (lookDirection.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation,
                    Quaternion.LookRotation(lookDirection, Vector3.up),
                    720f * Time.deltaTime);
            }
        }

        private void OnDisable()
        {
            _observedShooter = null;
        }

        public void Configure(Transform defendedHoop, Transform pairedShooter)
        {
            hoopTarget = defendedHoop;
            shooterTarget = pairedShooter;
            _observedShooter = null;
        }

        public bool BeginObservingShot(Transform shooter)
        {
            if (shooter == null || (shooterTarget != null && !ReferenceEquals(shooterTarget, shooter)))
            {
                return false;
            }

            if (shooterTarget == null)
            {
                shooterTarget = shooter;
            }

            _observedShooter = shooter;
            _observedSince = Time.time;
            ContestTelegraphed?.Invoke(this);
            return true;
        }

        public void EndObservingShot(Transform shooter)
        {
            if (shooter == null || ReferenceEquals(_observedShooter, shooter))
            {
                _observedShooter = null;
            }
        }

        public DefenderContest EvaluateContest(Transform shooter, Vector3 releasePosition, Vector3 hoopPosition)
        {
            if (!simulationEnabled || shooter == null)
            {
                return DefenderContest.Uncontested;
            }

            Vector3 defenderOffset = transform.position - releasePosition;
            defenderOffset.y = 0f;
            float releaseDistance = defenderOffset.magnitude;
            float pressure = CalculatePressure(releaseDistance, pressureRadius);

            bool observedLongEnough =
                ReferenceEquals(_observedShooter, shooter) &&
                Time.time - _observedSince >= reactionSeconds;
            bool blockReady = Time.time >= _nextBlockTime;
            float distanceToLane = DistanceToSegmentXZ(transform.position, releasePosition, hoopPosition);
            bool blocked =
                observedLongEnough &&
                blockReady &&
                releaseDistance <= blockReach &&
                distanceToLane <= blockLaneWidth;

            if (blocked)
            {
                _nextBlockTime = Time.time + blockCooldownSeconds;
                BlockAttempted?.Invoke(this);
            }

            return new DefenderContest(pressure, blocked);
        }

        public static float CalculatePressure(float distance, float maximumPressureDistance)
        {
            if (maximumPressureDistance <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumPressureDistance));
            }

            return 1f - Mathf.Clamp01(Mathf.Max(0f, distance) / maximumPressureDistance);
        }

        public static float DistanceToSegmentXZ(Vector3 point, Vector3 start, Vector3 end)
        {
            Vector2 point2 = new Vector2(point.x, point.z);
            Vector2 start2 = new Vector2(start.x, start.z);
            Vector2 end2 = new Vector2(end.x, end.z);
            Vector2 segment = end2 - start2;
            float lengthSquared = segment.sqrMagnitude;
            if (lengthSquared <= 0.0001f)
            {
                return Vector2.Distance(point2, start2);
            }

            float position = Mathf.Clamp01(Vector2.Dot(point2 - start2, segment) / lengthSquared);
            return Vector2.Distance(point2, start2 + segment * position);
        }

        private Vector3 GetDesiredPosition()
        {
            Vector3 hoopPosition = hoopTarget.position;
            Vector3 shooterPosition = shooterTarget.position;
            Vector3 hoopToShooter = shooterPosition - hoopPosition;
            hoopToShooter.y = 0f;

            float separation = hoopToShooter.magnitude;
            if (separation <= 0.0001f)
            {
                return transform.position;
            }

            float distanceFromHoop = guardDistanceFromHoop;
            if (_observedShooter != null)
            {
                distanceFromHoop = Mathf.Max(
                    guardDistanceFromHoop,
                    separation - closeoutDistanceFromShooter);
            }

            distanceFromHoop = Mathf.Min(distanceFromHoop, Mathf.Max(0f, separation - 0.5f));
            Vector3 desired = hoopPosition + hoopToShooter.normalized * distanceFromHoop;
            desired.y = transform.position.y;
            return desired;
        }
    }
}
