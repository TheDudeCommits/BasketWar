using System;
using BasketWar.Core;
using BasketWar.Gameplay;
using UnityEngine;

namespace BasketWar.Runtime.Basketball
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(SphereCollider))]
    public sealed class BasketballProjectile : MonoBehaviour
    {
        [SerializeField] private Rigidbody body;
        [SerializeField] private SphereCollider ballCollider;

        private BasketballFlightSetup _setup;
        private float _elapsed;
        private Vector3 _previousPosition;
        private Vector3 _velocity;
        private bool _inFlight;
        private bool _basketConfirmed;
        private bool _reachedEnd;

        public event Action<BasketballProjectile> BasketConfirmed;
        public event Action<BasketballProjectile> FlightCompleted;

        public int ShotId
        {
            get { return _setup.ShotId; }
        }

        public ShotZone ReleaseZone
        {
            get { return _setup.Zone; }
        }

        public ShotTimingGrade Timing
        {
            get { return _setup.Timing; }
        }

        public ShotOutcome Outcome
        {
            get { return _setup.Outcome; }
        }

        public HoopTrigger ExpectedHoop
        {
            get { return _setup.ExpectedHoop; }
        }

        public bool IsInFlight
        {
            get { return _inFlight; }
        }

        public bool IsExpectedToScore
        {
            get { return _setup.Outcome != null && _setup.Outcome.Made; }
        }

        public bool BasketWasConfirmed
        {
            get { return _basketConfirmed; }
        }

        public Vector3 Velocity
        {
            get { return _velocity; }
        }

        public bool IsDescending
        {
            get { return _velocity.y < -0.01f; }
        }

        private void Awake()
        {
            PrepareComponents();
        }

        private void FixedUpdate()
        {
            if (!_inFlight)
            {
                return;
            }

            // Keep the flight alive for one physics step after MovePosition reaches the
            // endpoint so the final trigger crossing can be delivered before completion.
            if (_reachedEnd)
            {
                CompleteFlight();
                return;
            }

            _elapsed = Mathf.Min(_setup.Duration, _elapsed + Time.fixedDeltaTime);
            float normalizedTime = Mathf.Clamp01(_elapsed / _setup.Duration);
            Vector3 position = EvaluatePosition(_setup.Start, _setup.End, _setup.ArcHeight, normalizedTime);
            _velocity = (position - _previousPosition) / Mathf.Max(Time.fixedDeltaTime, 0.0001f);
            _previousPosition = position;

            if (body != null)
            {
                body.MovePosition(position);
            }
            else
            {
                transform.position = position;
            }

            if (normalizedTime >= 1f)
            {
                _reachedEnd = true;
            }
        }

        private void OnDisable()
        {
            if (_inFlight)
            {
                CompleteFlight();
            }
        }

        private void OnValidate()
        {
            if (body == null)
            {
                body = GetComponent<Rigidbody>();
            }

            if (ballCollider == null)
            {
                ballCollider = GetComponent<SphereCollider>();
            }
        }

        public void Launch(BasketballFlightSetup setup)
        {
            if (_inFlight)
            {
                throw new InvalidOperationException("A basketball cannot be launched while already in flight.");
            }

            if (setup.Outcome == null)
            {
                throw new ArgumentException("A resolved shot outcome is required.", nameof(setup));
            }

            if (setup.Duration <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(setup), "Flight duration must be positive.");
            }

            if (setup.ArcHeight < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(setup), "Arc height cannot be negative.");
            }

            PrepareComponents();
            _setup = setup;
            _elapsed = 0f;
            _previousPosition = setup.Start;
            _velocity = Vector3.zero;
            _basketConfirmed = false;
            _reachedEnd = false;
            _inFlight = true;

            transform.position = setup.Start;
            if (body != null)
            {
                body.position = setup.Start;
            }
        }

        public bool TryConfirmBasket(HoopTrigger hoop)
        {
            if (!_inFlight ||
                _basketConfirmed ||
                !IsExpectedToScore ||
                !ReferenceEquals(_setup.ExpectedHoop, hoop))
            {
                return false;
            }

            _basketConfirmed = true;
            BasketConfirmed?.Invoke(this);
            return true;
        }

        public void CancelFlight()
        {
            if (_inFlight)
            {
                CompleteFlight();
            }
        }

        public static Vector3 EvaluatePosition(Vector3 start, Vector3 end, float arcHeight, float normalizedTime)
        {
            float time = Mathf.Clamp01(normalizedTime);
            Vector3 position = Vector3.LerpUnclamped(start, end, time);
            position.y += 4f * arcHeight * time * (1f - time);
            return position;
        }

        private void PrepareComponents()
        {
            if (body == null)
            {
                body = GetComponent<Rigidbody>();
            }

            if (ballCollider == null)
            {
                ballCollider = GetComponent<SphereCollider>();
            }

            if (body != null)
            {
                body.isKinematic = true;
                body.useGravity = false;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            }

            if (ballCollider != null)
            {
                ballCollider.isTrigger = false;
            }
        }

        private void CompleteFlight()
        {
            if (!_inFlight)
            {
                return;
            }

            _inFlight = false;
            FlightCompleted?.Invoke(this);
        }
    }
}
