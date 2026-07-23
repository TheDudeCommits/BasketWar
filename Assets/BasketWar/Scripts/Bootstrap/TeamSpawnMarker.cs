using BasketWar.Core;
using UnityEngine;

namespace BasketWar.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class TeamSpawnMarker : MonoBehaviour
    {
        [SerializeField] private TeamId team;
        [SerializeField, Min(0)] private int slotIndex;

        public TeamId Team => team;

        public int SlotIndex => slotIndex;

        public void Configure(TeamId teamId, int index)
        {
            team = teamId;
            slotIndex = Mathf.Max(0, index);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = team == TeamId.Red
                ? new Color(1f, 0.12f, 0.08f, 0.9f)
                : new Color(0.04f, 0.55f, 1f, 0.9f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.35f, 0.55f);
            Gizmos.DrawLine(transform.position, transform.position + transform.forward * 1.25f);
        }
    }
}
