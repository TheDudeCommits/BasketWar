using System;
using BasketWar.Core;
using UnityEngine;

namespace BasketWar.Runtime.Basketball
{
    /// <summary>
    /// Snapshots shot value from the release position. Optional court volumes can model
    /// non-circular lines; distance thresholds provide a safe procedural fallback.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShotZoneResolver : MonoBehaviour
    {
        [SerializeField] private Transform hoopTarget;
        [SerializeField] private ShotZoneVolume finishVolume;
        [SerializeField] private ShotZoneVolume insideThreePointBoundary;
        [SerializeField, Min(0.1f)] private float fallbackLayupMaximumDistance = 2.5f;
        [SerializeField, Min(0.2f)] private float fallbackMidRangeMaximumDistance = 7.25f;

        public Transform HoopTarget
        {
            get { return hoopTarget; }
        }

        public void Configure(
            Transform hoop,
            ShotZoneVolume closeFinishVolume = null,
            ShotZoneVolume threePointInteriorVolume = null,
            float layupMaximumDistance = 2.5f,
            float midRangeMaximumDistance = 7.25f)
        {
            if (layupMaximumDistance <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(layupMaximumDistance));
            }

            if (midRangeMaximumDistance <= layupMaximumDistance)
            {
                throw new ArgumentOutOfRangeException(nameof(midRangeMaximumDistance));
            }

            hoopTarget = hoop;
            finishVolume = closeFinishVolume;
            insideThreePointBoundary = threePointInteriorVolume;
            fallbackLayupMaximumDistance = layupMaximumDistance;
            fallbackMidRangeMaximumDistance = midRangeMaximumDistance;
        }

        public ShotZone Classify(Vector3 releasePosition)
        {
            if (finishVolume != null && finishVolume.Contains(releasePosition))
            {
                return ShotZone.LayupOrDunk;
            }

            if (insideThreePointBoundary != null)
            {
                return insideThreePointBoundary.Contains(releasePosition)
                    ? ShotZone.MidRange
                    : ShotZone.ThreePoint;
            }

            if (hoopTarget == null)
            {
                throw new InvalidOperationException("A hoop target or configured court volumes are required.");
            }

            Vector3 offset = releasePosition - hoopTarget.position;
            offset.y = 0f;
            return ClassifyDistance(
                offset.magnitude,
                fallbackLayupMaximumDistance,
                fallbackMidRangeMaximumDistance);
        }

        public static ShotZone ClassifyDistance(
            float distance,
            float layupMaximumDistance,
            float midRangeMaximumDistance)
        {
            if (distance < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(distance));
            }

            if (layupMaximumDistance <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(layupMaximumDistance));
            }

            if (midRangeMaximumDistance <= layupMaximumDistance)
            {
                throw new ArgumentOutOfRangeException(nameof(midRangeMaximumDistance));
            }

            if (distance <= layupMaximumDistance)
            {
                return ShotZone.LayupOrDunk;
            }

            return distance <= midRangeMaximumDistance
                ? ShotZone.MidRange
                : ShotZone.ThreePoint;
        }
    }
}
