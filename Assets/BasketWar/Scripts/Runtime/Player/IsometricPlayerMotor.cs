using System;
using UnityEngine;

namespace BasketWar.Runtime.Player
{
    /// <summary>
    /// Converts a two-dimensional move intent into camera-relative motion on the XZ plane.
    /// It can read local input or accept intent from an AI/network authority.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class IsometricPlayerMotor : MonoBehaviour
    {
        [SerializeField] private BasketWarInputReader inputReader;
        [SerializeField] private Rigidbody body;
        [SerializeField] private Transform movementReference;
        [SerializeField] private Transform visualRoot;
        [SerializeField, Min(0f)] private float moveSpeed = 6f;
        [SerializeField, Min(0f)] private float turnSpeedDegrees = 720f;
        [SerializeField] private bool rotateVisualToMovement = true;
        [SerializeField] private bool canMove = true;
        [SerializeField] private bool constrainToArena;
        [SerializeField] private Vector3 arenaCenter;
        [SerializeField] private Vector2 arenaHalfExtents = new Vector2(13.1f, 6.6f);
        [SerializeField] private Vector3 recoveryPosition;
        [SerializeField] private float recoveryHeightThreshold = -2f;

        private Vector2 _externalMoveIntent;
        private Vector2 _currentMoveIntent;
        private Vector3 _facing = Vector3.forward;

        public event Action<Vector3> FacingChanged;
        public event Action<bool> MovementStateChanged;

        public Vector2 MoveIntent
        {
            get { return _currentMoveIntent; }
        }

        public Vector3 Facing
        {
            get { return _facing; }
        }

        public bool IsMoving
        {
            get { return _currentMoveIntent.sqrMagnitude > 0.0001f && canMove; }
        }

        public float NormalizedSpeed
        {
            get { return canMove ? Mathf.Clamp01(_currentMoveIntent.magnitude) : 0f; }
        }

        public float MoveSpeed
        {
            get { return moveSpeed; }
            set { moveSpeed = Mathf.Max(0f, value); }
        }

        public bool CanMove
        {
            get { return canMove; }
            set
            {
                if (canMove == value)
                {
                    return;
                }

                bool wasMoving = IsMoving;
                canMove = value;
                if (wasMoving != IsMoving)
                {
                    MovementStateChanged?.Invoke(IsMoving);
                }
            }
        }

        private void Awake()
        {
            if (body == null)
            {
                body = GetComponent<Rigidbody>();
            }

            if (visualRoot == null)
            {
                visualRoot = transform;
            }
        }

        private void FixedUpdate()
        {
            RecoverOrClampBody();

            bool wasMoving = IsMoving;
            _currentMoveIntent = inputReader != null ? inputReader.Move : _externalMoveIntent;
            _currentMoveIntent = Vector2.ClampMagnitude(_currentMoveIntent, 1f);

            if (wasMoving != IsMoving)
            {
                MovementStateChanged?.Invoke(IsMoving);
            }

            if (!canMove || body == null)
            {
                return;
            }

            Vector3 worldDirection = GetWorldDirection(_currentMoveIntent);
            if (worldDirection.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            Vector3 nextPosition =
                body.position + worldDirection * (moveSpeed * Time.fixedDeltaTime);
            body.MovePosition(ClampToArena(nextPosition));
            UpdateFacing(worldDirection);
        }

        private void OnDisable()
        {
            _currentMoveIntent = Vector2.zero;
            _externalMoveIntent = Vector2.zero;
        }

        public void Configure(
            BasketWarInputReader input,
            Rigidbody rigidbody,
            Transform cameraOrMovementReference = null,
            Transform characterVisualRoot = null)
        {
            inputReader = input;
            body = rigidbody != null ? rigidbody : GetComponent<Rigidbody>();
            movementReference = cameraOrMovementReference;
            visualRoot = characterVisualRoot != null ? characterVisualRoot : transform;
        }

        public void SetExternalMoveIntent(Vector2 moveIntent)
        {
            _externalMoveIntent = Vector2.ClampMagnitude(moveIntent, 1f);
        }

        public void UseExternalMoveIntent()
        {
            inputReader = null;
        }

        public void SetMovementReference(Transform reference)
        {
            movementReference = reference;
        }

        public void ConfigureArenaBounds(
            Vector3 center,
            Vector2 halfExtents,
            Vector3 respawnPosition,
            float minimumHeight = -2f)
        {
            arenaCenter = center;
            arenaHalfExtents = new Vector2(
                Mathf.Max(0.5f, halfExtents.x),
                Mathf.Max(0.5f, halfExtents.y));
            recoveryPosition = respawnPosition;
            recoveryHeightThreshold = minimumHeight;
            constrainToArena = true;
            RecoverOrClampBody();
        }

        public void ClearArenaBounds()
        {
            constrainToArena = false;
        }

        public Vector3 GetWorldDirection(Vector2 moveIntent)
        {
            Vector3 forward = movementReference != null ? movementReference.forward : Vector3.forward;
            Vector3 right = movementReference != null ? movementReference.right : Vector3.right;
            forward.y = 0f;
            right.y = 0f;

            if (forward.sqrMagnitude <= 0.0001f)
            {
                forward = Vector3.forward;
            }

            if (right.sqrMagnitude <= 0.0001f)
            {
                right = Vector3.right;
            }

            forward.Normalize();
            right.Normalize();
            Vector3 direction = forward * moveIntent.y + right * moveIntent.x;
            return Vector3.ClampMagnitude(direction, 1f);
        }

        private void UpdateFacing(Vector3 worldDirection)
        {
            Vector3 normalized = worldDirection.normalized;
            if (Vector3.Dot(_facing, normalized) < 0.999f)
            {
                _facing = normalized;
                FacingChanged?.Invoke(_facing);
            }

            if (!rotateVisualToMovement || visualRoot == null)
            {
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(_facing, Vector3.up);
            visualRoot.rotation = Quaternion.RotateTowards(
                visualRoot.rotation,
                targetRotation,
                turnSpeedDegrees * Time.fixedDeltaTime);
        }

        private void RecoverOrClampBody()
        {
            if (!constrainToArena || body == null)
            {
                return;
            }

            if (body.position.y < recoveryHeightThreshold)
            {
                body.position = recoveryPosition;
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                return;
            }

            Vector3 clamped = ClampToArena(body.position);
            if ((clamped - body.position).sqrMagnitude <= 0.000001f)
            {
                return;
            }

            body.position = clamped;
            Vector3 velocity = body.linearVelocity;
            if ((clamped.x - arenaCenter.x) * velocity.x > 0f &&
                Mathf.Approximately(
                    Mathf.Abs(clamped.x - arenaCenter.x),
                    arenaHalfExtents.x))
            {
                velocity.x = 0f;
            }

            if ((clamped.z - arenaCenter.z) * velocity.z > 0f &&
                Mathf.Approximately(
                    Mathf.Abs(clamped.z - arenaCenter.z),
                    arenaHalfExtents.y))
            {
                velocity.z = 0f;
            }

            body.linearVelocity = velocity;
        }

        private Vector3 ClampToArena(Vector3 position)
        {
            if (!constrainToArena)
            {
                return position;
            }

            position.x = Mathf.Clamp(
                position.x,
                arenaCenter.x - arenaHalfExtents.x,
                arenaCenter.x + arenaHalfExtents.x);
            position.z = Mathf.Clamp(
                position.z,
                arenaCenter.z - arenaHalfExtents.y,
                arenaCenter.z + arenaHalfExtents.y);
            return position;
        }
    }
}
