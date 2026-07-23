using System;
using System.Collections.Generic;
using BasketWar.Core;
using BasketWar.Runtime.Combat;
using UnityEngine;

namespace BasketWar.Runtime.Cards
{
    [DisallowMultipleComponent]
    public sealed class WildcardEffectController : MonoBehaviour
    {
        public const float TeamActivationLockoutSeconds = 2.5f;

        private readonly Dictionary<WildcardId, IWildcardEffect> _effects =
            new Dictionary<WildcardId, IWildcardEffect>();
        private readonly Dictionary<int, int> _familiarity =
            new Dictionary<int, int>();
        private readonly ChallengeWard[] _challengeWards =
        {
            new ChallengeWard(),
            new ChallengeWard()
        };
        private readonly float[] _nextTeamActivationAt = new float[2];

        public event Action<WildcardCardDefinition, TeamId, int> Activated;
        public event Action<WildcardCardDefinition, TeamId> BlockedByChallenge;

        private void Awake()
        {
            RegisterBuiltInEffects();
        }

        public bool CanActivate(
            WildcardCardDefinition definition,
            WildcardActivationContext context,
            out WildcardActivationFailure failure)
        {
            EnsureEffects();
            if (definition == null || !_effects.TryGetValue(definition.EffectId, out IWildcardEffect effect))
            {
                failure = WildcardActivationFailure.DefinitionMissing;
                return false;
            }

            if (context == null ||
                context.Caster == null ||
                context.Caster.Team != context.CasterTeam ||
                !context.Caster.IsAlive)
            {
                failure = WildcardActivationFailure.InvalidContext;
                return false;
            }

            if (context.Now < _nextTeamActivationAt[(int)context.CasterTeam])
            {
                failure = WildcardActivationFailure.SharedLockout;
                return false;
            }

            return effect.CanApply(context, out failure);
        }

        public WildcardActivationResult TryActivate(
            WildcardCardDefinition definition,
            WildcardActivationContext context)
        {
            if (!CanActivate(definition, context, out WildcardActivationFailure failure))
            {
                return new WildcardActivationResult(false, false, false, 0, failure);
            }

            int tier = GetNextTier(context.CasterTeam, definition.EffectId);
            _nextTeamActivationAt[(int)context.CasterTeam] =
                context.Now + TeamActivationLockoutSeconds;
            RecordFamiliarity(context.CasterTeam, definition.EffectId);

            if (definition.IsHostile && TryConsumeChallenge(context.OpponentTeam, context.Now))
            {
                BlockedByChallenge?.Invoke(definition, context.CasterTeam);
                return new WildcardActivationResult(true, false, true, tier, WildcardActivationFailure.None);
            }

            IWildcardEffect effect = _effects[definition.EffectId];
            bool applied = effect.Apply(definition, tier, context, this);
            if (!applied)
            {
                return new WildcardActivationResult(
                    true,
                    false,
                    false,
                    tier,
                    WildcardActivationFailure.EffectRejected);
            }

            Activated?.Invoke(definition, context.CasterTeam, tier);
            return new WildcardActivationResult(true, true, false, tier, WildcardActivationFailure.None);
        }

        public int GetCurrentTier(TeamId team, WildcardId effectId)
        {
            int key = MakeFamiliarityKey(team, effectId);
            return _familiarity.TryGetValue(key, out int activations)
                ? Mathf.Clamp(activations, 1, 3)
                : 0;
        }

        internal void ArmChallenge(
            TeamId team,
            HeroHealthAdapter purchaser,
            float duration,
            int cashRefund,
            float now)
        {
            ChallengeWard ward = _challengeWards[(int)team];
            ward.Available = true;
            ward.ExpiresAt = now + duration;
            ward.CashRefund = Mathf.Max(0, cashRefund);
            ward.Purchaser = purchaser;
        }

        private bool TryConsumeChallenge(TeamId protectedTeam, float now)
        {
            ChallengeWard ward = _challengeWards[(int)protectedTeam];
            if (!ward.Available || now > ward.ExpiresAt)
            {
                ward.Available = false;
                return false;
            }

            ward.Available = false;
            if (ward.CashRefund > 0 && ward.Purchaser != null && ward.Purchaser.IsAlive)
            {
                ward.Purchaser.State.AddCash(ward.CashRefund);
            }

            return true;
        }

        private int GetNextTier(TeamId team, WildcardId effectId)
        {
            int key = MakeFamiliarityKey(team, effectId);
            int activations = _familiarity.TryGetValue(key, out int count) ? count : 0;
            return Mathf.Clamp(activations + 1, 1, 3);
        }

        private void RecordFamiliarity(TeamId team, WildcardId effectId)
        {
            int key = MakeFamiliarityKey(team, effectId);
            int activations = _familiarity.TryGetValue(key, out int count) ? count : 0;
            _familiarity[key] = activations + 1;
        }

        private static int MakeFamiliarityKey(TeamId team, WildcardId effectId)
        {
            return ((int)team << 16) | (int)effectId;
        }

        private void EnsureEffects()
        {
            if (_effects.Count == 0)
            {
                RegisterBuiltInEffects();
            }
        }

        private void RegisterBuiltInEffects()
        {
            if (_effects.Count > 0)
            {
                return;
            }

            _effects.Add(WildcardId.IronwallCallUp, new IronwallCallUpEffect());
            _effects.Add(WildcardId.GoldRimRhythm, new GoldRimRhythmEffect());
            _effects.Add(WildcardId.HalftimeHymn, new HalftimeHymnEffect());
            _effects.Add(WildcardId.LeagueLegend, new LeagueLegendEffect());
            _effects.Add(WildcardId.ThunderclapTimeout, new ThunderclapTimeoutEffect());
            _effects.Add(WildcardId.LeadLacedSneakers, new LeadLacedSneakersEffect());
            _effects.Add(WildcardId.DoublePursePennant, new DoublePursePennantEffect());
            _effects.Add(WildcardId.BrassTempo, new BrassTempoEffect());
            _effects.Add(WildcardId.CrookedRimHex, new CrookedRimHexEffect());
            _effects.Add(WildcardId.BenchBell, new BenchBellEffect());
            _effects.Add(WildcardId.ChalklineGate, new ChalklineGateEffect());
            _effects.Add(WildcardId.BackboardBastion, new BackboardBastionEffect());
            _effects.Add(WildcardId.CleanSweep, new CleanSweepEffect());
            _effects.Add(WildcardId.LastSecondSubstitution, new LastSecondSubstitutionEffect());
            _effects.Add(WildcardId.MascotStampede, new MascotStampedeEffect());
            _effects.Add(WildcardId.CoachesChallenge, new CoachesChallengeEffect());
            _effects.Add(WildcardId.GlassFloorWager, new GlassFloorWagerEffect());
            _effects.Add(WildcardId.NeonBlackout, new NeonBlackoutEffect());
        }

        private sealed class ChallengeWard
        {
            public bool Available;
            public float ExpiresAt;
            public int CashRefund;
            public HeroHealthAdapter Purchaser;
        }
    }
}
