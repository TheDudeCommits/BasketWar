using System;
using BasketWar.Runtime.Combat;
using UnityEngine;

namespace BasketWar.Runtime.Cards
{
    public sealed class CardPlayContext
    {
        public LaneId Lane { get; set; } = LaneId.Center;

        public HeroHealthAdapter TargetEnemyHero { get; set; }

        public Vector3 SelectionPoint { get; set; }

        public Vector3 TargetPoint { get; set; }

        public IWildcardBasketballService Basketball { get; set; }

        public IWildcardArenaService Arena { get; set; }

        public IWildcardHandService Hand { get; set; }

        public IShooterRecruitService Recruit { get; set; }

        internal WildcardActivationContext BuildWildcardContext(
            HeroHealthAdapter caster,
            CombatantRegistry registry)
        {
            if (caster == null)
            {
                throw new ArgumentNullException(nameof(caster));
            }

            WildcardActivationContext context =
                new WildcardActivationContext(caster.Team, caster, registry)
                {
                    TargetEnemyHero = TargetEnemyHero,
                    Basketball = Basketball,
                    Arena = Arena,
                    Hand = Hand,
                    Lane = Lane,
                    SelectionPoint = SelectionPoint == default
                        ? caster.transform.position
                        : SelectionPoint,
                    TargetPoint = TargetPoint == default
                        ? caster.transform.position
                        : TargetPoint,
                    Now = Time.time
                };
            return context;
        }
    }
}
