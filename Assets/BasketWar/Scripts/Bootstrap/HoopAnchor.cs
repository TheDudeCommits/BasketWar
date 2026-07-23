using BasketWar.Core;
using UnityEngine;

namespace BasketWar.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class HoopAnchor : MonoBehaviour
    {
        [SerializeField] private TeamId defendedBy;
        [SerializeField] private Transform rimCenter;
        [SerializeField] private Transform scoringCenter;

        public TeamId DefendedBy => defendedBy;

        public Transform RimCenter => rimCenter;

        public Transform ScoringCenter => scoringCenter;

        public void Configure(TeamId team, Transform rim, Transform scoring)
        {
            defendedBy = team;
            rimCenter = rim;
            scoringCenter = scoring;
        }

        private void OnDrawGizmosSelected()
        {
            Transform target = scoringCenter != null ? scoringCenter : rimCenter;
            if (target == null)
            {
                return;
            }

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(target.position, 0.28f);
        }
    }
}
