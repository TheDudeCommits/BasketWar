using System.Collections.Generic;
using UnityEngine;

namespace BasketWar.Bootstrap
{
    /// <summary>
    /// Serialized scene contract for presentation, gameplay, AI, and network composition.
    /// It contains references only and never owns authoritative match state.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArenaSceneReferences : MonoBehaviour
    {
        [SerializeField] private Camera gameplayCamera;
        [SerializeField] private Transform courtCenter;
        [SerializeField] private TeamSpawnMarker[] heroSpawns;
        [SerializeField] private HoopAnchor[] hoops;
        [SerializeField] private Transform[] softLaneCenters;

        public Camera GameplayCamera => gameplayCamera;

        public Transform CourtCenter => courtCenter;

        public IReadOnlyList<TeamSpawnMarker> HeroSpawns => heroSpawns;

        public IReadOnlyList<HoopAnchor> Hoops => hoops;

        public IReadOnlyList<Transform> SoftLaneCenters => softLaneCenters;

        public void Configure(
            Camera cameraReference,
            Transform center,
            TeamSpawnMarker[] spawns,
            HoopAnchor[] hoopReferences,
            Transform[] laneCenters)
        {
            gameplayCamera = cameraReference;
            courtCenter = center;
            heroSpawns = spawns;
            hoops = hoopReferences;
            softLaneCenters = laneCenters;
        }
    }
}
