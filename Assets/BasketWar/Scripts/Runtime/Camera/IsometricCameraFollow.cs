using BasketWar.Runtime.Player;
using UnityEngine;

namespace BasketWar.Runtime.Camera
{
    /// <summary>
    /// Local-only, damped isometric camera with bounded tactical zoom.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class IsometricCameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform followTarget;
        [SerializeField] private BasketWarInputReader inputReader;
        [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.2f, 0f);
        [SerializeField, Range(20f, 75f)] private float pitchDegrees = 52f;
        [SerializeField] private float yawDegrees = 45f;
        [SerializeField, Min(0.1f)] private float distance = 12f;
        [SerializeField, Min(0.1f)] private float minimumDistance = 8f;
        [SerializeField, Min(0.1f)] private float maximumDistance = 17f;
        [SerializeField, Min(0f)] private float positionSmoothTime = 0.16f;
        [SerializeField, Min(0f)] private float rotationSharpness = 14f;
        [SerializeField, Min(0f)] private float lookAheadDistance = 0.75f;
        [SerializeField, Min(0.01f)] private float zoomStep = 0.8f;

        private Vector3 _positionVelocity;
        private Vector3 _lastTargetPosition;
        private Vector3 _targetVelocity;
        private bool _hasTargetSample;

        public Transform FollowTarget
        {
            get { return followTarget; }
        }

        public float Distance
        {
            get { return distance; }
        }

        private void OnEnable()
        {
            Subscribe(inputReader);
            SnapToTarget();
        }

        private void OnDisable()
        {
            Unsubscribe(inputReader);
            _hasTargetSample = false;
            _positionVelocity = Vector3.zero;
        }

        private void LateUpdate()
        {
            if (followTarget == null)
            {
                return;
            }

            UpdateTargetVelocity();
            Vector3 lookAhead = _targetVelocity.sqrMagnitude > 0.0001f
                ? _targetVelocity.normalized * lookAheadDistance
                : Vector3.zero;
            Vector3 focusPoint = followTarget.position + targetOffset + lookAhead;
            Quaternion orbitRotation = Quaternion.Euler(pitchDegrees, yawDegrees, 0f);
            Vector3 desiredPosition = focusPoint + orbitRotation * (Vector3.back * distance);

            transform.position = positionSmoothTime <= 0f
                ? desiredPosition
                : Vector3.SmoothDamp(
                    transform.position,
                    desiredPosition,
                    ref _positionVelocity,
                    positionSmoothTime);

            Vector3 lookDirection = focusPoint - transform.position;
            if (lookDirection.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            Quaternion desiredRotation = Quaternion.LookRotation(lookDirection, Vector3.up);
            if (rotationSharpness <= 0f)
            {
                transform.rotation = desiredRotation;
                return;
            }

            float interpolation = 1f - Mathf.Exp(-rotationSharpness * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, interpolation);
        }

        private void OnValidate()
        {
            minimumDistance = Mathf.Max(0.1f, minimumDistance);
            maximumDistance = Mathf.Max(minimumDistance, maximumDistance);
            distance = Mathf.Clamp(distance, minimumDistance, maximumDistance);
        }

        public void Configure(
            Transform target,
            BasketWarInputReader input = null,
            bool snapImmediately = true)
        {
            if (isActiveAndEnabled)
            {
                Unsubscribe(inputReader);
            }

            followTarget = target;
            inputReader = input;
            _hasTargetSample = false;

            if (isActiveAndEnabled)
            {
                Subscribe(inputReader);
                if (snapImmediately)
                {
                    SnapToTarget();
                }
            }
        }

        public void SetDistance(float desiredDistance)
        {
            distance = Mathf.Clamp(desiredDistance, minimumDistance, maximumDistance);
        }

        public void SetZoomNormalized(float normalizedZoom)
        {
            distance = Mathf.Lerp(minimumDistance, maximumDistance, Mathf.Clamp01(normalizedZoom));
        }

        public void SetAngles(float pitch, float yaw)
        {
            pitchDegrees = Mathf.Clamp(pitch, 20f, 75f);
            yawDegrees = yaw;
        }

        public void SetAttackDirection(Vector3 attackDirection)
        {
            attackDirection.y = 0f;
            if (attackDirection.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            attackDirection.Normalize();
            yawDegrees = Mathf.Atan2(attackDirection.x, attackDirection.z) * Mathf.Rad2Deg;
        }

        public void SnapToTarget()
        {
            if (followTarget == null)
            {
                return;
            }

            Vector3 focusPoint = followTarget.position + targetOffset;
            Quaternion orbitRotation = Quaternion.Euler(pitchDegrees, yawDegrees, 0f);
            transform.position = focusPoint + orbitRotation * (Vector3.back * distance);
            transform.rotation = Quaternion.LookRotation(focusPoint - transform.position, Vector3.up);
            _positionVelocity = Vector3.zero;
            _lastTargetPosition = followTarget.position;
            _targetVelocity = Vector3.zero;
            _hasTargetSample = true;
        }

        private void UpdateTargetVelocity()
        {
            Vector3 currentPosition = followTarget.position;
            if (!_hasTargetSample || Time.deltaTime <= 0f)
            {
                _lastTargetPosition = currentPosition;
                _targetVelocity = Vector3.zero;
                _hasTargetSample = true;
                return;
            }

            _targetVelocity = (currentPosition - _lastTargetPosition) / Time.deltaTime;
            _targetVelocity.y = 0f;
            _lastTargetPosition = currentPosition;
        }

        private void Subscribe(BasketWarInputReader input)
        {
            if (input != null)
            {
                input.ZoomChanged += OnZoomChanged;
            }
        }

        private void Unsubscribe(BasketWarInputReader input)
        {
            if (input != null)
            {
                input.ZoomChanged -= OnZoomChanged;
            }
        }

        private void OnZoomChanged(float zoomInput)
        {
            if (Mathf.Abs(zoomInput) <= 0.01f)
            {
                return;
            }

            SetDistance(distance - Mathf.Sign(zoomInput) * zoomStep);
        }
    }
}
