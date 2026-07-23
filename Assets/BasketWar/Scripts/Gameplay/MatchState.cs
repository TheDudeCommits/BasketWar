using System;
using BasketWar.Core;

namespace BasketWar.Gameplay
{
    public sealed class MatchState
    {
        public MatchState(int heroesPerTeam)
        {
            if (heroesPerTeam < 1 || heroesPerTeam > 2)
            {
                throw new ArgumentOutOfRangeException(nameof(heroesPerTeam));
            }

            RedTeam = new TeamState(TeamId.Red, heroesPerTeam);
            BlueTeam = new TeamState(TeamId.Blue, heroesPerTeam);
            RemainingTicks = MatchRules.MatchDurationTicks;
            Phase = MatchPhase.Setup;
        }

        public TeamState RedTeam { get; }

        public TeamState BlueTeam { get; }

        public MatchPhase Phase { get; private set; }

        public int RemainingTicks { get; private set; }

        public MatchResult Result { get; private set; }

        public void BeginCountdown()
        {
            if (Phase != MatchPhase.Setup)
            {
                throw new InvalidOperationException("Countdown can only begin from setup.");
            }

            Phase = MatchPhase.Countdown;
        }

        public void StartPlaying()
        {
            if (Phase != MatchPhase.Setup && Phase != MatchPhase.Countdown)
            {
                throw new InvalidOperationException("Match can only start from setup or countdown.");
            }

            Phase = MatchPhase.Playing;
        }

        public void AdvanceTicks(int tickCount)
        {
            if (tickCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(tickCount));
            }

            if (Phase != MatchPhase.Playing || tickCount == 0)
            {
                return;
            }

            RemainingTicks = Math.Max(0, RemainingTicks - tickCount);
            if (RemainingTicks == 0)
            {
                ResolveClockResult();
            }
        }

        public bool TryDamageHero(TeamId defendingTeam, int heroSlot, int amount)
        {
            if (Phase != MatchPhase.Playing || amount < 0)
            {
                return false;
            }

            TeamState team = GetTeam(defendingTeam);
            HeroState hero = team.GetHero(heroSlot);
            if (hero.IsKnockedOut)
            {
                return false;
            }

            hero.ApplyDamage(amount);
            if (team.AllHeroesKnockedOut)
            {
                Finish(MatchResult.WonBy(MatchRules.OpponentOf(defendingTeam), MatchEndReason.Knockout));
            }

            return true;
        }

        public bool RegisterMadeBasket(TeamId scoringTeam, int heroSlot, ShotZone zone)
        {
            if (Phase != MatchPhase.Playing)
            {
                return false;
            }

            TeamState team = GetTeam(scoringTeam);
            HeroState hero = team.GetHero(heroSlot);
            if (hero.IsKnockedOut)
            {
                return false;
            }

            int value = MatchRules.GetBasketValue(zone);
            team.AddScore(value);
            hero.AddCash(value);
            return true;
        }

        public TeamState GetTeam(TeamId team)
        {
            return team == TeamId.Red ? RedTeam : BlueTeam;
        }

        private void ResolveClockResult()
        {
            if (RedTeam.AggregateRemainingHealth != BlueTeam.AggregateRemainingHealth)
            {
                TeamId healthWinner = RedTeam.AggregateRemainingHealth > BlueTeam.AggregateRemainingHealth
                    ? TeamId.Red
                    : TeamId.Blue;
                Finish(MatchResult.WonBy(healthWinner, MatchEndReason.ClockHealth));
                return;
            }

            if (RedTeam.Score != BlueTeam.Score)
            {
                TeamId scoreWinner = RedTeam.Score > BlueTeam.Score ? TeamId.Red : TeamId.Blue;
                Finish(MatchResult.WonBy(scoreWinner, MatchEndReason.ClockScore));
                return;
            }

            Finish(MatchResult.Draw());
        }

        private void Finish(MatchResult result)
        {
            Result = result;
            Phase = MatchPhase.Finished;
        }
    }
}
