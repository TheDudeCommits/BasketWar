using System;
using System.Collections.Generic;
using BasketWar.Core;
using UnityEngine;

namespace BasketWar.Runtime.Combat
{
    [DisallowMultipleComponent]
    public sealed class CombatantRegistry : MonoBehaviour
    {
        [SerializeField, Range(1, MatchRules.MaximumFightersPerTeam)]
        private int minimumHeroAssaultSlots = 4;

        private readonly List<TroopCombatant> _troops = new List<TroopCombatant>(48);
        private readonly List<HeroHealthAdapter> _heroes = new List<HeroHealthAdapter>(4);
        private readonly SubstitutionWard[] _substitutionWards =
        {
            new SubstitutionWard(),
            new SubstitutionWard()
        };

        public IReadOnlyList<TroopCombatant> Troops
        {
            get { return _troops; }
        }

        public IReadOnlyList<HeroHealthAdapter> Heroes
        {
            get { return _heroes; }
        }

        public int MinimumHeroAssaultSlots
        {
            get { return minimumHeroAssaultSlots; }
        }

        public event Action<TroopCombatant> TroopRegistered;
        public event Action<TroopCombatant> TroopUnregistered;

        public void Register(TroopCombatant troop)
        {
            if (troop == null || _troops.Contains(troop))
            {
                return;
            }

            _troops.Add(troop);
            TroopRegistered?.Invoke(troop);
        }

        public void Unregister(TroopCombatant troop)
        {
            if (troop == null || !_troops.Remove(troop))
            {
                return;
            }

            TroopUnregistered?.Invoke(troop);
        }

        public void RegisterHero(HeroHealthAdapter hero)
        {
            if (hero != null && !_heroes.Contains(hero))
            {
                _heroes.Add(hero);
            }
        }

        public void UnregisterHero(HeroHealthAdapter hero)
        {
            if (hero != null)
            {
                _heroes.Remove(hero);
            }
        }

        public IDamageable FindClosestHostile(
            TroopCombatant seeker,
            float acquisitionRange,
            bool preferSameLane = true)
        {
            if (seeker == null)
            {
                return null;
            }

            float maximumDistanceSquared = acquisitionRange * acquisitionRange;
            TroopCombatant bestTroop = null;
            float bestTroopScore = float.MaxValue;
            bool hostileTroopExists = false;

            for (int index = 0; index < _troops.Count; index++)
            {
                TroopCombatant candidate = _troops[index];
                if (candidate == null || !candidate.IsAlive || candidate.Team == seeker.Team)
                {
                    continue;
                }

                hostileTroopExists = true;
                float distanceSquared =
                    (candidate.TargetTransform.position - seeker.TargetTransform.position).sqrMagnitude;
                if (distanceSquared > maximumDistanceSquared)
                {
                    continue;
                }

                float laneBias = preferSameLane && candidate.Lane != seeker.Lane ? 12f : 0f;
                float score = distanceSquared + laneBias;
                if (score < bestTroopScore)
                {
                    bestTroopScore = score;
                    bestTroop = candidate;
                }
            }

            if (bestTroop != null)
            {
                return bestTroop;
            }

            if (hostileTroopExists || !HasHeroAssaultForce(seeker.Team))
            {
                return null;
            }

            HeroHealthAdapter bestHero = null;
            float bestHeroDistance = float.MaxValue;
            for (int index = 0; index < _heroes.Count; index++)
            {
                HeroHealthAdapter candidate = _heroes[index];
                if (candidate == null || !candidate.IsAlive || candidate.Team == seeker.Team)
                {
                    continue;
                }

                float distanceSquared =
                    (candidate.TargetTransform.position - seeker.TargetTransform.position).sqrMagnitude;
                if (distanceSquared <= maximumDistanceSquared && distanceSquared < bestHeroDistance)
                {
                    bestHeroDistance = distanceSquared;
                    bestHero = candidate;
                }
            }

            return bestHero;
        }

        public int GetLivingFighterSlots(TeamId team)
        {
            int slots = 0;
            for (int index = 0; index < _troops.Count; index++)
            {
                TroopCombatant troop = _troops[index];
                if (troop == null || !troop.IsAlive || troop.Team != team)
                {
                    continue;
                }

                slots += troop.SlotCost;
            }

            return slots;
        }

        public bool HasHeroAssaultForce(TeamId team)
        {
            return GetLivingFighterSlots(team) >= minimumHeroAssaultSlots;
        }

        public IDamageable FindClosestHostile(Vector3 origin, TeamId team, float range)
        {
            float maximumDistanceSquared = range * range;
            IDamageable result = null;
            float bestDistanceSquared = float.MaxValue;
            for (int index = 0; index < _troops.Count; index++)
            {
                TroopCombatant candidate = _troops[index];
                if (candidate == null || !candidate.IsAlive || candidate.Team == team)
                {
                    continue;
                }

                float distanceSquared = (candidate.TargetTransform.position - origin).sqrMagnitude;
                if (distanceSquared <= maximumDistanceSquared &&
                    distanceSquared < bestDistanceSquared)
                {
                    result = candidate;
                    bestDistanceSquared = distanceSquared;
                }
            }

            for (int index = 0; index < _heroes.Count; index++)
            {
                HeroHealthAdapter candidate = _heroes[index];
                if (candidate == null || !candidate.IsAlive || candidate.Team == team)
                {
                    continue;
                }

                float distanceSquared = (candidate.TargetTransform.position - origin).sqrMagnitude;
                if (distanceSquared <= maximumDistanceSquared &&
                    distanceSquared < bestDistanceSquared)
                {
                    result = candidate;
                    bestDistanceSquared = distanceSquared;
                }
            }

            return result;
        }

        public TroopCombatant FindMostInjuredAlly(TroopCombatant seeker, float range)
        {
            if (seeker == null)
            {
                return null;
            }

            float maximumDistanceSquared = range * range;
            TroopCombatant result = null;
            float lowestHealthRatio = 1f;
            for (int index = 0; index < _troops.Count; index++)
            {
                TroopCombatant candidate = _troops[index];
                if (candidate == null || !candidate.IsAlive || candidate.Team != seeker.Team)
                {
                    continue;
                }

                float distanceSquared =
                    (candidate.TargetTransform.position - seeker.TargetTransform.position).sqrMagnitude;
                if (distanceSquared > maximumDistanceSquared)
                {
                    continue;
                }

                float ratio = candidate.MaxHealth > 0
                    ? (float)candidate.CurrentHealth / candidate.MaxHealth
                    : 1f;
                if (ratio < lowestHealthRatio)
                {
                    lowestHealthRatio = ratio;
                    result = candidate;
                }
            }

            return result;
        }

        public int HealLivingFighters(TeamId team, float maxHealthFraction)
        {
            if (maxHealthFraction <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(maxHealthFraction));
            }

            int healed = 0;
            for (int index = 0; index < _troops.Count; index++)
            {
                TroopCombatant troop = _troops[index];
                if (troop == null || !troop.IsAlive || troop.Team != team)
                {
                    continue;
                }

                troop.Heal(Mathf.CeilToInt(troop.MaxHealth * maxHealthFraction));
                healed++;
            }

            return healed;
        }

        public int ApplyStunToTeam(TeamId team, float duration)
        {
            int affected = 0;
            float now = Time.time;
            for (int index = 0; index < _troops.Count; index++)
            {
                TroopCombatant troop = _troops[index];
                if (troop != null &&
                    troop.IsAlive &&
                    troop.Team == team &&
                    troop.Statuses.ApplyStun(duration, now))
                {
                    affected++;
                }
            }

            return affected;
        }

        public int ApplyHasteToTeam(
            TeamId team,
            float moveSpeedFraction,
            float attackSpeedFraction,
            float duration)
        {
            int affected = 0;
            float now = Time.time;
            for (int index = 0; index < _troops.Count; index++)
            {
                TroopCombatant troop = _troops[index];
                if (troop == null || !troop.IsAlive || troop.Team != team)
                {
                    continue;
                }

                troop.Statuses.ApplyHaste(moveSpeedFraction, attackSpeedFraction, duration, now);
                affected++;
            }

            return affected;
        }

        public int CleanseTeam(TeamId team, float immunityDuration, float moveBoost, float moveBoostDuration)
        {
            int affected = 0;
            float now = Time.time;
            for (int index = 0; index < _troops.Count; index++)
            {
                TroopCombatant troop = _troops[index];
                if (troop == null || !troop.IsAlive || troop.Team != team)
                {
                    continue;
                }

                troop.Statuses.CleanseNegative(immunityDuration, now);
                if (moveBoost > 0f && moveBoostDuration > 0f)
                {
                    troop.Statuses.ApplyHaste(moveBoost, 0f, moveBoostDuration, now);
                }

                affected++;
            }

            return affected;
        }

        public int ApplyRangePenaltyToTeam(TeamId team, float reduction, float duration)
        {
            int affected = 0;
            float now = Time.time;
            for (int index = 0; index < _troops.Count; index++)
            {
                TroopCombatant troop = _troops[index];
                if (troop == null || !troop.IsAlive || troop.Team != team)
                {
                    continue;
                }

                troop.Statuses.ApplyRangePenalty(reduction, duration, now);
                affected++;
            }

            return affected;
        }

        public int RelocateClosestAllies(
            TeamId team,
            Vector3 selectionCenter,
            float selectionRadius,
            Vector3 destination,
            int maximumCount,
            int barrierAmount = 0)
        {
            if (maximumCount <= 0)
            {
                return 0;
            }

            float radiusSquared = selectionRadius * selectionRadius;
            int moved = 0;
            for (int index = 0; index < _troops.Count && moved < maximumCount; index++)
            {
                TroopCombatant troop = _troops[index];
                if (troop == null || !troop.IsAlive || troop.Team != team)
                {
                    continue;
                }

                if ((troop.transform.position - selectionCenter).sqrMagnitude > radiusSquared)
                {
                    continue;
                }

                Vector3 offset = new Vector3((moved % 3 - 1) * 0.8f, 0f, (moved / 3) * 0.8f);
                troop.transform.position = destination + offset;
                if (barrierAmount > 0)
                {
                    troop.GrantBarrier(barrierAmount);
                }

                moved++;
            }

            return moved;
        }

        public int DamageLane(
            TeamId defendingTeam,
            LaneId lane,
            int damage,
            Vector3 sidewaysDirection,
            float knockback)
        {
            int affected = 0;
            for (int index = _troops.Count - 1; index >= 0; index--)
            {
                TroopCombatant troop = _troops[index];
                if (troop == null || !troop.IsAlive || troop.Team != defendingTeam || troop.Lane != lane)
                {
                    continue;
                }

                troop.ApplyDamage(new DamageInfo(
                    damage,
                    MatchRules.OpponentOf(defendingTeam),
                    DamageType.Spell));
                if ((troop.Traits & FighterTrait.Giant) == 0 && troop.IsAlive)
                {
                    troop.transform.position += sidewaysDirection.normalized * knockback;
                }

                affected++;
            }

            return affected;
        }

        public void ArmSubstitution(
            TeamId team,
            float duration,
            float returnHealthFraction,
            float speedBoostFraction)
        {
            SubstitutionWard ward = _substitutionWards[(int)team];
            ward.ExpiresAt = Time.time + duration;
            ward.ReturnHealthFraction = Mathf.Clamp01(returnHealthFraction);
            ward.SpeedBoostFraction = Mathf.Max(0f, speedBoostFraction);
            ward.Available = true;
        }

        internal bool TryConsumeSubstitution(
            TeamId team,
            out float returnHealthFraction,
            out float speedBoostFraction)
        {
            SubstitutionWard ward = _substitutionWards[(int)team];
            if (!ward.Available || Time.time > ward.ExpiresAt)
            {
                ward.Available = false;
                returnHealthFraction = 0f;
                speedBoostFraction = 0f;
                return false;
            }

            ward.Available = false;
            returnHealthFraction = ward.ReturnHealthFraction;
            speedBoostFraction = ward.SpeedBoostFraction;
            return true;
        }

        private sealed class SubstitutionWard
        {
            public bool Available;
            public float ExpiresAt;
            public float ReturnHealthFraction;
            public float SpeedBoostFraction;
        }
    }
}
