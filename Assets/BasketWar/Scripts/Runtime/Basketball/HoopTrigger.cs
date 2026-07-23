using System;
using UnityEngine;

namespace BasketWar.Runtime.Basketball
{
    /// <summary>
    /// Confirms an already-authoritatively-resolved make only when the matching ball
    /// travels downward through this hoop. It never changes shot value or probability.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class HoopTrigger : MonoBehaviour
    {
        [SerializeField] private string hoopId = "Hoop";
        [SerializeField] private Collider triggerCollider;
        [SerializeField, Min(0f)] private float minimumDownwardVelocity = 0.05f;

        public event Action<BasketballProjectile> BasketDetected;

        public string HoopId
        {
            get { return hoopId; }
        }

        private void Awake()
        {
            PrepareCollider();
        }

        private void OnValidate()
        {
            PrepareCollider();
        }

        private void OnTriggerEnter(Collider other)
        {
            BasketballProjectile projectile = other.GetComponentInParent<BasketballProjectile>();
            TryRegisterBasket(projectile);
        }

        public void Configure(string id, Collider hoopCollider = null)
        {
            if (!string.IsNullOrWhiteSpace(id))
            {
                hoopId = id;
            }

            triggerCollider = hoopCollider != null ? hoopCollider : GetComponent<Collider>();
            PrepareCollider();
        }

        public bool TryRegisterBasket(BasketballProjectile projectile)
        {
            if (projectile == null ||
                !projectile.IsInFlight ||
                !projectile.IsExpectedToScore ||
                projectile.Velocity.y > -minimumDownwardVelocity)
            {
                return false;
            }

            if (!projectile.TryConfirmBasket(this))
            {
                return false;
            }

            BasketDetected?.Invoke(projectile);
            return true;
        }

        private void PrepareCollider()
        {
            if (triggerCollider == null)
            {
                triggerCollider = GetComponent<Collider>();
            }

            if (triggerCollider != null)
            {
                triggerCollider.isTrigger = true;
            }
        }
    }
}
