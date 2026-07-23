using BasketWar.Core;
using UnityEngine;

namespace BasketWar.Runtime.Basketball
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class ShotZoneVolume : MonoBehaviour
    {
        [SerializeField] private ShotZone zone;
        [SerializeField] private Collider zoneCollider;

        public ShotZone Zone
        {
            get { return zone; }
        }

        private void Awake()
        {
            if (zoneCollider == null)
            {
                zoneCollider = GetComponent<Collider>();
            }
        }

        private void OnValidate()
        {
            if (zoneCollider == null)
            {
                zoneCollider = GetComponent<Collider>();
            }

            if (zoneCollider != null)
            {
                zoneCollider.isTrigger = true;
            }
        }

        public void Configure(ShotZone shotZone, Collider volumeCollider = null)
        {
            zone = shotZone;
            zoneCollider = volumeCollider != null ? volumeCollider : GetComponent<Collider>();
            if (zoneCollider != null)
            {
                zoneCollider.isTrigger = true;
            }
        }

        public bool Contains(Vector3 worldPosition)
        {
            if (zoneCollider == null || !zoneCollider.enabled)
            {
                return false;
            }

            Vector3 closest = zoneCollider.ClosestPoint(worldPosition);
            return (closest - worldPosition).sqrMagnitude <= 0.0001f;
        }
    }
}
