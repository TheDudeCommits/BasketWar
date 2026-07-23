using BasketWar.Runtime.Basketball;
using UnityEngine;

namespace BasketWar.Bootstrap
{
    /// <summary>
    /// Runtime-only composition for the generated offline arena slice. Production match
    /// composition can replace this component without changing gameplay rules.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArenaPrototypeComposition : MonoBehaviour
    {
        [SerializeField] private HoopDefenderRoster defenderRoster;
        [SerializeField] private Transform shooter;
        [SerializeField] private BasketballShotController shotController;
        [SerializeField, Min(0)] private int stableShooterId;

        private void Awake()
        {
            if (defenderRoster == null || shooter == null || shotController == null)
            {
                Debug.LogError("The generated arena composition is missing required references.", this);
                return;
            }

            if (!defenderRoster.EnsureAssignment(
                    stableShooterId,
                    shooter,
                    out HoopDefenderController defender))
            {
                Debug.LogError("The generated arena could not assign its baseline hoop defender.", this);
                return;
            }

            shotController.SetPairedDefender(defender);
        }

        public void Configure(
            HoopDefenderRoster roster,
            Transform shooterTransform,
            BasketballShotController controller,
            int shooterId = 0)
        {
            defenderRoster = roster;
            shooter = shooterTransform;
            shotController = controller;
            stableShooterId = Mathf.Max(0, shooterId);
        }
    }
}
