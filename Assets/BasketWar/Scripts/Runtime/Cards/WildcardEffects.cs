using BasketWar.Runtime.Combat;
using UnityEngine;

namespace BasketWar.Runtime.Cards
{
    internal interface IWildcardEffect
    {
        bool CanApply(
            WildcardActivationContext context,
            out WildcardActivationFailure failure);

        bool Apply(
            WildcardCardDefinition definition,
            int tier,
            WildcardActivationContext context,
            WildcardEffectController controller);
    }

    internal abstract class WildcardEffectBase : IWildcardEffect
    {
        public virtual bool CanApply(
            WildcardActivationContext context,
            out WildcardActivationFailure failure)
        {
            failure = WildcardActivationFailure.None;
            return true;
        }

        public abstract bool Apply(
            WildcardCardDefinition definition,
            int tier,
            WildcardActivationContext context,
            WildcardEffectController controller);

        protected static bool RequireRegistry(
            WildcardActivationContext context,
            out WildcardActivationFailure failure)
        {
            failure = context.Registry != null
                ? WildcardActivationFailure.None
                : WildcardActivationFailure.ServiceMissing;
            return context.Registry != null;
        }

        protected static bool RequireBasketball(
            WildcardActivationContext context,
            out WildcardActivationFailure failure)
        {
            failure = context.Basketball != null
                ? WildcardActivationFailure.None
                : WildcardActivationFailure.ServiceMissing;
            return context.Basketball != null;
        }

        protected static bool RequireArena(
            WildcardActivationContext context,
            out WildcardActivationFailure failure)
        {
            failure = context.Arena != null
                ? WildcardActivationFailure.None
                : WildcardActivationFailure.ServiceMissing;
            return context.Arena != null;
        }
    }

    internal sealed class IronwallCallUpEffect : WildcardEffectBase
    {
        public override bool CanApply(
            WildcardActivationContext context,
            out WildcardActivationFailure failure)
        {
            return RequireArena(context, out failure);
        }

        public override bool Apply(
            WildcardCardDefinition definition,
            int tier,
            WildcardActivationContext context,
            WildcardEffectController controller)
        {
            return context.Arena.AddReserveDefender(
                context.CasterTeam,
                Mathf.RoundToInt(definition.GetMagnitude(tier)),
                definition.GetDuration(tier),
                Mathf.RoundToInt(definition.GetSecondaryMagnitude(tier)));
        }
    }

    internal sealed class GoldRimRhythmEffect : WildcardEffectBase
    {
        public override bool CanApply(
            WildcardActivationContext context,
            out WildcardActivationFailure failure)
        {
            return RequireBasketball(context, out failure);
        }

        public override bool Apply(
            WildcardCardDefinition definition,
            int tier,
            WildcardActivationContext context,
            WildcardEffectController controller)
        {
            return context.Basketball.GrantGuaranteedMakes(
                context.Caster,
                definition.GetDuration(tier),
                definition.GetSecondaryMagnitude(tier));
        }
    }

    internal sealed class HalftimeHymnEffect : WildcardEffectBase
    {
        public override bool CanApply(
            WildcardActivationContext context,
            out WildcardActivationFailure failure)
        {
            return RequireRegistry(context, out failure);
        }

        public override bool Apply(
            WildcardCardDefinition definition,
            int tier,
            WildcardActivationContext context,
            WildcardEffectController controller)
        {
            context.Registry.HealLivingFighters(
                context.CasterTeam,
                definition.GetMagnitude(tier));
            return true;
        }
    }

    internal sealed class LeagueLegendEffect : WildcardEffectBase
    {
        public override bool CanApply(
            WildcardActivationContext context,
            out WildcardActivationFailure failure)
        {
            return RequireArena(context, out failure);
        }

        public override bool Apply(
            WildcardCardDefinition definition,
            int tier,
            WildcardActivationContext context,
            WildcardEffectController controller)
        {
            return context.Arena.SummonLeagueLegend(
                context.CasterTeam,
                context.Caster.HeroSlot,
                definition.GetDuration(tier),
                Mathf.RoundToInt(definition.GetMagnitude(tier)),
                definition.GetSecondaryMagnitude(tier),
                tier >= 3);
        }
    }

    internal sealed class ThunderclapTimeoutEffect : WildcardEffectBase
    {
        public override bool CanApply(
            WildcardActivationContext context,
            out WildcardActivationFailure failure)
        {
            return RequireRegistry(context, out failure);
        }

        public override bool Apply(
            WildcardCardDefinition definition,
            int tier,
            WildcardActivationContext context,
            WildcardEffectController controller)
        {
            if (tier >= 3)
            {
                var troops = context.Registry.Troops;
                for (int index = 0; index < troops.Count; index++)
                {
                    TroopCombatant troop = troops[index];
                    if (troop != null && troop.IsAlive && troop.Team == context.OpponentTeam)
                    {
                        troop.RemoveBarrier(
                            Mathf.RoundToInt(definition.GetSecondaryMagnitude(tier)));
                    }
                }
            }

            context.Registry.ApplyStunToTeam(
                context.OpponentTeam,
                definition.GetDuration(tier));
            return true;
        }
    }

    internal sealed class LeadLacedSneakersEffect : WildcardEffectBase
    {
        public override bool CanApply(
            WildcardActivationContext context,
            out WildcardActivationFailure failure)
        {
            if (context.TargetEnemyHero == null ||
                !context.TargetEnemyHero.IsAlive ||
                context.TargetEnemyHero.Team != context.OpponentTeam ||
                !context.TargetEnemyHero.CanReceiveLeadLacedSlow(context.Now))
            {
                failure = WildcardActivationFailure.TargetMissing;
                return false;
            }

            failure = WildcardActivationFailure.None;
            return true;
        }

        public override bool Apply(
            WildcardCardDefinition definition,
            int tier,
            WildcardActivationContext context,
            WildcardEffectController controller)
        {
            return context.TargetEnemyHero.TryApplyLeadLacedSlow(
                definition.GetMagnitude(tier),
                definition.GetDuration(tier),
                context.Now);
        }
    }

    internal sealed class DoublePursePennantEffect : WildcardEffectBase
    {
        public override bool CanApply(
            WildcardActivationContext context,
            out WildcardActivationFailure failure)
        {
            return RequireBasketball(context, out failure);
        }

        public override bool Apply(
            WildcardCardDefinition definition,
            int tier,
            WildcardActivationContext context,
            WildcardEffectController controller)
        {
            return context.Basketball.ArmDoubleCash(
                context.Caster,
                definition.GetDuration(tier),
                tier >= 3 ? Mathf.RoundToInt(definition.GetSecondaryMagnitude(tier)) : 0);
        }
    }

    internal sealed class BrassTempoEffect : WildcardEffectBase
    {
        public override bool CanApply(
            WildcardActivationContext context,
            out WildcardActivationFailure failure)
        {
            return RequireRegistry(context, out failure);
        }

        public override bool Apply(
            WildcardCardDefinition definition,
            int tier,
            WildcardActivationContext context,
            WildcardEffectController controller)
        {
            context.Registry.ApplyHasteToTeam(
                context.CasterTeam,
                definition.GetSecondaryMagnitude(tier),
                definition.GetMagnitude(tier),
                definition.GetDuration(tier));
            return true;
        }
    }

    internal sealed class CrookedRimHexEffect : WildcardEffectBase
    {
        public override bool CanApply(
            WildcardActivationContext context,
            out WildcardActivationFailure failure)
        {
            return RequireBasketball(context, out failure);
        }

        public override bool Apply(
            WildcardCardDefinition definition,
            int tier,
            WildcardActivationContext context,
            WildcardEffectController controller)
        {
            return context.Basketball.ApplyTimingHex(
                context.OpponentTeam,
                definition.GetMagnitude(tier),
                definition.GetDuration(tier));
        }
    }

    internal sealed class BenchBellEffect : WildcardEffectBase
    {
        public override bool CanApply(
            WildcardActivationContext context,
            out WildcardActivationFailure failure)
        {
            failure = context.Hand != null
                ? WildcardActivationFailure.None
                : WildcardActivationFailure.ServiceMissing;
            return context.Hand != null;
        }

        public override bool Apply(
            WildcardCardDefinition definition,
            int tier,
            WildcardActivationContext context,
            WildcardEffectController controller)
        {
            return context.Hand.RedrawHand(tier >= 2 ? 1 : 0, tier >= 3);
        }
    }

    internal sealed class ChalklineGateEffect : WildcardEffectBase
    {
        public override bool CanApply(
            WildcardActivationContext context,
            out WildcardActivationFailure failure)
        {
            return RequireRegistry(context, out failure);
        }

        public override bool Apply(
            WildcardCardDefinition definition,
            int tier,
            WildcardActivationContext context,
            WildcardEffectController controller)
        {
            context.Registry.RelocateClosestAllies(
                context.CasterTeam,
                context.SelectionPoint,
                3f,
                context.TargetPoint,
                Mathf.RoundToInt(definition.GetMagnitude(tier)),
                tier >= 3 ? Mathf.RoundToInt(definition.GetSecondaryMagnitude(tier)) : 0);
            return true;
        }
    }

    internal sealed class BackboardBastionEffect : WildcardEffectBase
    {
        public override bool CanApply(
            WildcardActivationContext context,
            out WildcardActivationFailure failure)
        {
            return RequireArena(context, out failure);
        }

        public override bool Apply(
            WildcardCardDefinition definition,
            int tier,
            WildcardActivationContext context,
            WildcardEffectController controller)
        {
            return context.Arena.SpawnBackboardBastion(
                context.CasterTeam,
                context.TargetPoint,
                Mathf.RoundToInt(definition.GetMagnitude(tier)),
                definition.GetDuration(tier),
                definition.GetSecondaryMagnitude(tier));
        }
    }

    internal sealed class CleanSweepEffect : WildcardEffectBase
    {
        public override bool CanApply(
            WildcardActivationContext context,
            out WildcardActivationFailure failure)
        {
            return RequireRegistry(context, out failure);
        }

        public override bool Apply(
            WildcardCardDefinition definition,
            int tier,
            WildcardActivationContext context,
            WildcardEffectController controller)
        {
            context.Registry.CleanseTeam(
                context.CasterTeam,
                definition.GetDuration(tier),
                tier >= 3 ? definition.GetSecondaryMagnitude(tier) : 0f,
                tier >= 3 ? 3f : 0f);
            return true;
        }
    }

    internal sealed class LastSecondSubstitutionEffect : WildcardEffectBase
    {
        public override bool CanApply(
            WildcardActivationContext context,
            out WildcardActivationFailure failure)
        {
            return RequireRegistry(context, out failure);
        }

        public override bool Apply(
            WildcardCardDefinition definition,
            int tier,
            WildcardActivationContext context,
            WildcardEffectController controller)
        {
            context.Registry.ArmSubstitution(
                context.CasterTeam,
                definition.GetDuration(tier),
                definition.GetMagnitude(tier),
                tier >= 3 ? definition.GetSecondaryMagnitude(tier) : 0f);
            return true;
        }
    }

    internal sealed class MascotStampedeEffect : WildcardEffectBase
    {
        public override bool CanApply(
            WildcardActivationContext context,
            out WildcardActivationFailure failure)
        {
            return RequireRegistry(context, out failure);
        }

        public override bool Apply(
            WildcardCardDefinition definition,
            int tier,
            WildcardActivationContext context,
            WildcardEffectController controller)
        {
            Vector3 sideways = context.Lane == LaneId.Right ? Vector3.left : Vector3.right;
            context.Registry.DamageLane(
                context.OpponentTeam,
                context.Lane,
                Mathf.RoundToInt(definition.GetMagnitude(tier)),
                sideways,
                2f);
            return true;
        }
    }

    internal sealed class CoachesChallengeEffect : WildcardEffectBase
    {
        public override bool Apply(
            WildcardCardDefinition definition,
            int tier,
            WildcardActivationContext context,
            WildcardEffectController controller)
        {
            controller.ArmChallenge(
                context.CasterTeam,
                context.Caster,
                definition.GetDuration(tier),
                tier >= 3 ? Mathf.RoundToInt(definition.GetMagnitude(tier)) : 0,
                context.Now);
            return true;
        }
    }

    internal sealed class GlassFloorWagerEffect : WildcardEffectBase
    {
        public override bool CanApply(
            WildcardActivationContext context,
            out WildcardActivationFailure failure)
        {
            if (!RequireBasketball(context, out failure))
            {
                return false;
            }

            return true;
        }

        public override bool Apply(
            WildcardCardDefinition definition,
            int tier,
            WildcardActivationContext context,
            WildcardEffectController controller)
        {
            int wager = Mathf.RoundToInt(definition.GetMagnitude(tier));
            if (!context.Caster.State.TrySpendCash(wager))
            {
                return false;
            }

            bool armed = context.Basketball.ArmGlassFloorWager(
                context.Caster,
                wager,
                definition.GetDuration(tier),
                tier >= 3 ? Mathf.RoundToInt(definition.GetSecondaryMagnitude(tier)) : 0);
            if (!armed)
            {
                context.Caster.State.AddCash(wager);
            }

            return armed;
        }
    }

    internal sealed class NeonBlackoutEffect : WildcardEffectBase
    {
        public override bool CanApply(
            WildcardActivationContext context,
            out WildcardActivationFailure failure)
        {
            return RequireRegistry(context, out failure);
        }

        public override bool Apply(
            WildcardCardDefinition definition,
            int tier,
            WildcardActivationContext context,
            WildcardEffectController controller)
        {
            context.Registry.ApplyRangePenaltyToTeam(
                context.OpponentTeam,
                definition.GetMagnitude(tier),
                definition.GetDuration(tier));
            return true;
        }
    }
}
