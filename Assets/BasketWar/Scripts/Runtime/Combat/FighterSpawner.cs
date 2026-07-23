using System;
using System.Collections.Generic;
using BasketWar.Core;
using BasketWar.Gameplay;
using UnityEngine;

namespace BasketWar.Runtime.Combat
{
    [DisallowMultipleComponent]
    public sealed class FighterSpawner : MonoBehaviour
    {
        [SerializeField] private FighterCatalog authoredCatalog;
        [SerializeField] private TroopCombatant fallbackTroopPrefab;
        [SerializeField] private CombatantRegistry registry;
        [SerializeField] private Transform redBaseline;
        [SerializeField] private Transform blueBaseline;
        [SerializeField] private Transform redObjective;
        [SerializeField] private Transform blueObjective;
        [SerializeField, Min(0.1f)] private float formationSpacing = 0.9f;
        [SerializeField] private bool authoritative = true;

        private readonly Dictionary<int, SquadRecord> _squads = new Dictionary<int, SquadRecord>();
        private int _nextSquadId = 1;

        public event Action<TroopCombatant> FighterSpawned;
        public event Action<TroopCombatant> FighterRemoved;
        public event Action<int, int> SquadUpgraded;

        public CombatantRegistry Registry
        {
            get { return registry; }
        }

        public void Configure(
            CombatantRegistry combatantRegistry,
            Transform redSpawn,
            Transform blueSpawn,
            Transform redGoal,
            Transform blueGoal)
        {
            registry = combatantRegistry;
            redBaseline = redSpawn;
            blueBaseline = blueSpawn;
            redObjective = redGoal;
            blueObjective = blueGoal;
        }

        public void SetAuthority(bool isAuthoritative)
        {
            authoritative = isAuthoritative;
            foreach (KeyValuePair<int, SquadRecord> pair in _squads)
            {
                SquadRecord squad = pair.Value;
                for (int index = 0; index < squad.Members.Count; index++)
                {
                    if (squad.Members[index] != null)
                    {
                        squad.Members[index].SetAuthority(isAuthoritative);
                    }
                }
            }
        }

        public bool CanUpgrade(
            TeamId team,
            int ownerHeroSlot,
            string fighterContentId,
            out int squadId)
        {
            foreach (KeyValuePair<int, SquadRecord> pair in _squads)
            {
                SquadRecord squad = pair.Value;
                if (squad.Team != team ||
                    squad.OwnerHeroSlot != ownerHeroSlot ||
                    !string.Equals(squad.FighterContentId, fighterContentId, StringComparison.Ordinal) ||
                    squad.Tier >= 3 ||
                    squad.LivingMemberCount == 0)
                {
                    continue;
                }

                squadId = pair.Key;
                return true;
            }

            squadId = 0;
            return false;
        }

        public bool TryDeploy(
            TeamState teamState,
            int ownerHeroSlot,
            string fighterContentId,
            LaneId lane,
            bool capacityAlreadyReserved,
            out int squadId)
        {
            if (teamState == null)
            {
                throw new ArgumentNullException(nameof(teamState));
            }

            FighterArchetypeDefinition definition;
            if (!TryResolveDefinition(fighterContentId, out definition))
            {
                squadId = 0;
                return false;
            }

            if (CanUpgrade(teamState.Team, ownerHeroSlot, fighterContentId, out int upgradeSquadId))
            {
                SquadRecord squad = _squads[upgradeSquadId];
                squad.Tier++;
                for (int index = 0; index < squad.Members.Count; index++)
                {
                    TroopCombatant member = squad.Members[index];
                    if (member != null && member.IsAlive)
                    {
                        member.UpgradeToNextTier();
                    }
                }

                squadId = upgradeSquadId;
                SquadUpgraded?.Invoke(squadId, squad.Tier);
                return true;
            }

            if (!capacityAlreadyReserved && !teamState.TryAddFighters(definition.CardBodyCount))
            {
                squadId = 0;
                return false;
            }

            squadId = _nextSquadId++;
            SquadRecord record = new SquadRecord(
                squadId,
                teamState,
                ownerHeroSlot,
                fighterContentId,
                definition.CardBodyCount);
            _squads.Add(squadId, record);

            Vector3 baseline = GetBaselinePosition(teamState.Team);
            Vector3 objective = GetObjectivePosition(teamState.Team);
            for (int index = 0; index < definition.SpawnQuantity; index++)
            {
                Vector3 offset = GetFormationOffset(index, definition.SpawnQuantity, lane, teamState.Team);
                TroopCombatant troop = CreateTroop(
                    definition,
                    teamState.Team,
                    ownerHeroSlot,
                    squadId,
                    lane,
                    definition.SlotCostPerSpawn,
                    baseline + offset,
                    objective,
                    baseline);
                record.Members.Add(troop);
                troop.Removed += HandleTroopRemoved;
                FighterSpawned?.Invoke(troop);
            }

            return true;
        }

        public bool TryGetDefinition(
            string fighterContentId,
            out FighterArchetypeDefinition definition)
        {
            return TryResolveDefinition(fighterContentId, out definition);
        }

        public int GetSquadTier(int squadId)
        {
            return _squads.TryGetValue(squadId, out SquadRecord squad) ? squad.Tier : 0;
        }

        private TroopCombatant CreateTroop(
            FighterArchetypeDefinition definition,
            TeamId team,
            int ownerHeroSlot,
            int squadId,
            LaneId lane,
            int slotCost,
            Vector3 position,
            Vector3 objective,
            Vector3 returnPoint)
        {
            TroopCombatant troop;
            if (fallbackTroopPrefab != null)
            {
                troop = Instantiate(fallbackTroopPrefab, position, Quaternion.identity, transform);
            }
            else
            {
                GameObject fighterObject = new GameObject(definition.DisplayName);
                fighterObject.transform.SetParent(transform, false);
                fighterObject.transform.position = position;
                troop = fighterObject.AddComponent<TroopCombatant>();
            }

            troop.Initialize(
                definition,
                team,
                ownerHeroSlot,
                squadId,
                lane,
                1,
                slotCost,
                objective,
                returnPoint,
                registry,
                authoritative);
            return troop;
        }

        private void HandleTroopRemoved(TroopCombatant troop)
        {
            troop.Removed -= HandleTroopRemoved;
            if (!_squads.TryGetValue(troop.SquadId, out SquadRecord squad))
            {
                return;
            }

            squad.TeamState.RemoveFighters(troop.SlotCost);
            FighterRemoved?.Invoke(troop);

            if (squad.LivingMemberCount == 0)
            {
                _squads.Remove(troop.SquadId);
            }
        }

        private bool TryResolveDefinition(
            string fighterContentId,
            out FighterArchetypeDefinition definition)
        {
            if (authoredCatalog != null && authoredCatalog.TryGet(fighterContentId, out definition))
            {
                return true;
            }

            return FighterCatalogDefaults.TryGet(fighterContentId, out definition);
        }

        private Vector3 GetBaselinePosition(TeamId team)
        {
            Transform anchor = team == TeamId.Red ? redBaseline : blueBaseline;
            return anchor != null ? anchor.position : transform.position;
        }

        private Vector3 GetObjectivePosition(TeamId team)
        {
            Transform anchor = team == TeamId.Red ? blueObjective : redObjective;
            if (anchor != null)
            {
                return anchor.position;
            }

            Vector3 baseline = GetBaselinePosition(team);
            return baseline + (team == TeamId.Red ? Vector3.forward : Vector3.back) * 24f;
        }

        private Vector3 GetFormationOffset(int index, int quantity, LaneId lane, TeamId team)
        {
            float laneOffset = lane == LaneId.Left ? -4f : lane == LaneId.Right ? 4f : 0f;
            float centeredIndex = index - (quantity - 1) * 0.5f;
            float longitudinal = Mathf.Abs(centeredIndex) * 0.35f;
            float direction = team == TeamId.Red ? 1f : -1f;
            return new Vector3(
                laneOffset + centeredIndex * formationSpacing,
                0f,
                longitudinal * direction);
        }

        private sealed class SquadRecord
        {
            public SquadRecord(
                int id,
                TeamState teamState,
                int ownerHeroSlot,
                string fighterContentId,
                int reservedSlots)
            {
                Id = id;
                TeamState = teamState;
                Team = teamState.Team;
                OwnerHeroSlot = ownerHeroSlot;
                FighterContentId = fighterContentId;
                ReservedSlots = reservedSlots;
                Tier = 1;
                Members = new List<TroopCombatant>(reservedSlots);
            }

            public int Id { get; }
            public TeamState TeamState { get; }
            public TeamId Team { get; }
            public int OwnerHeroSlot { get; }
            public string FighterContentId { get; }
            public int ReservedSlots { get; }
            public int Tier { get; set; }
            public List<TroopCombatant> Members { get; }

            public int LivingMemberCount
            {
                get
                {
                    int count = 0;
                    for (int index = 0; index < Members.Count; index++)
                    {
                        if (Members[index] != null && Members[index].IsAlive)
                        {
                            count++;
                        }
                    }

                    return count;
                }
            }
        }
    }
}
