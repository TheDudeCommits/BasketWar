using System;
using System.Collections.Generic;
using UnityEngine;

namespace BasketWar.Runtime.Basketball
{
    /// <summary>
    /// Maintains the locked one-to-one shooter/defender invariant for one attacked hoop.
    /// Stable shooter ids make repeated recruitment and reconnect requests idempotent.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HoopDefenderRoster : MonoBehaviour
    {
        [SerializeField] private Transform hoopTarget;
        [SerializeField] private HoopDefenderController defenderPrefab;
        [SerializeField] private Transform defenderContainer;

        private readonly Dictionary<int, HoopDefenderController> _assignments =
            new Dictionary<int, HoopDefenderController>();
        private readonly HashSet<int> _pendingRemovals = new HashSet<int>();
        private readonly List<int> _removalBuffer = new List<int>();
        private Func<int, HoopDefenderController> _spawnFactory;

        public event Action<int, HoopDefenderController> DefenderAssigned;
        public event Action<int> DefenderRemoved;

        public int DefenderCount
        {
            get { return _assignments.Count; }
        }

        private void Update()
        {
            if (_pendingRemovals.Count == 0)
            {
                return;
            }

            _removalBuffer.Clear();
            foreach (int shooterId in _pendingRemovals)
            {
                HoopDefenderController defender;
                if (!_assignments.TryGetValue(shooterId, out defender) ||
                    defender == null ||
                    !defender.IsContestActive)
                {
                    _removalBuffer.Add(shooterId);
                }
            }

            for (int index = 0; index < _removalBuffer.Count; index++)
            {
                RemoveImmediately(_removalBuffer[index]);
            }
        }

        private void OnDestroy()
        {
            foreach (KeyValuePair<int, HoopDefenderController> pair in _assignments)
            {
                if (pair.Value != null)
                {
                    Destroy(pair.Value.gameObject);
                }
            }

            _assignments.Clear();
            _pendingRemovals.Clear();
            _removalBuffer.Clear();
        }

        public void Configure(
            Transform defendedHoop,
            HoopDefenderController prefab = null,
            Transform container = null)
        {
            hoopTarget = defendedHoop;
            defenderPrefab = prefab;
            defenderContainer = container;
        }

        public void SetSpawnFactory(Func<int, HoopDefenderController> spawnFactory)
        {
            _spawnFactory = spawnFactory;
        }

        public bool EnsureAssignment(
            int shooterId,
            Transform activeShooter,
            out HoopDefenderController defender)
        {
            if (shooterId < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(shooterId));
            }

            if (activeShooter == null || hoopTarget == null)
            {
                defender = null;
                return false;
            }

            if (_assignments.TryGetValue(shooterId, out defender) && defender != null)
            {
                _pendingRemovals.Remove(shooterId);
                defender.Configure(hoopTarget, activeShooter);
                return true;
            }

            defender = SpawnDefender(shooterId);
            if (defender == null)
            {
                return false;
            }

            defender.name = "HoopDefender_" + shooterId;
            defender.Configure(hoopTarget, activeShooter);
            _assignments[shooterId] = defender;
            _pendingRemovals.Remove(shooterId);
            DefenderAssigned?.Invoke(shooterId, defender);
            return true;
        }

        public bool TryGetDefender(int shooterId, out HoopDefenderController defender)
        {
            return _assignments.TryGetValue(shooterId, out defender) && defender != null;
        }

        public bool RequestRemoveAssignment(int shooterId)
        {
            HoopDefenderController defender;
            if (!_assignments.TryGetValue(shooterId, out defender))
            {
                return false;
            }

            if (defender != null && defender.IsContestActive)
            {
                _pendingRemovals.Add(shooterId);
                return true;
            }

            return RemoveImmediately(shooterId);
        }

        public void ClearAssignments()
        {
            _removalBuffer.Clear();
            foreach (KeyValuePair<int, HoopDefenderController> pair in _assignments)
            {
                _removalBuffer.Add(pair.Key);
            }

            for (int index = 0; index < _removalBuffer.Count; index++)
            {
                RemoveImmediately(_removalBuffer[index]);
            }
        }

        private HoopDefenderController SpawnDefender(int shooterId)
        {
            HoopDefenderController defender = null;
            if (_spawnFactory != null)
            {
                defender = _spawnFactory(shooterId);
            }
            else if (defenderPrefab != null)
            {
                defender = Instantiate(
                    defenderPrefab,
                    hoopTarget.position,
                    Quaternion.identity,
                    defenderContainer != null ? defenderContainer : transform);
            }
            else
            {
                GameObject defenderObject = new GameObject("HoopDefender_" + shooterId);
                defenderObject.transform.SetParent(
                    defenderContainer != null ? defenderContainer : transform,
                    false);
                defenderObject.transform.position = hoopTarget.position;
                defender = defenderObject.AddComponent<HoopDefenderController>();
            }

            return defender;
        }

        private bool RemoveImmediately(int shooterId)
        {
            HoopDefenderController defender;
            if (!_assignments.TryGetValue(shooterId, out defender))
            {
                _pendingRemovals.Remove(shooterId);
                return false;
            }

            _assignments.Remove(shooterId);
            _pendingRemovals.Remove(shooterId);
            if (defender != null)
            {
                Destroy(defender.gameObject);
            }

            DefenderRemoved?.Invoke(shooterId);
            return true;
        }
    }
}
