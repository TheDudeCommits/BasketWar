using BasketWar.Core;
using BasketWar.Runtime.Combat;
using UnityEngine;

namespace BasketWar.Runtime.Cards
{
    public sealed class WildcardActivationContext
    {
        public WildcardActivationContext(
            TeamId casterTeam,
            HeroHealthAdapter caster,
            CombatantRegistry registry)
        {
            CasterTeam = casterTeam;
            Caster = caster;
            Registry = registry;
            SelectionPoint = caster != null ? caster.transform.position : Vector3.zero;
            TargetPoint = SelectionPoint;
            Lane = LaneId.Center;
            Now = Time.time;
        }

        public TeamId CasterTeam { get; }

        public TeamId OpponentTeam
        {
            get { return MatchRules.OpponentOf(CasterTeam); }
        }

        public HeroHealthAdapter Caster { get; }

        public HeroHealthAdapter TargetEnemyHero { get; set; }

        public CombatantRegistry Registry { get; }

        public IWildcardBasketballService Basketball { get; set; }

        public IWildcardArenaService Arena { get; set; }

        public IWildcardHandService Hand { get; set; }

        public Vector3 SelectionPoint { get; set; }

        public Vector3 TargetPoint { get; set; }

        public LaneId Lane { get; set; }

        public float Now { get; set; }
    }
}
