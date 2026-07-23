using BasketWar.Core;
using BasketWar.Gameplay;
using NUnit.Framework;

namespace BasketWar.Tests.EditMode
{
    public sealed class TeamAndMatchStateTests
    {
        [Test]
        public void DefenderParityTracksActiveHeroesAndRecruits()
        {
            TeamState team = new TeamState(TeamId.Red, 2);

            Assert.That(team.RequiredDefenderCount, Is.EqualTo(2));
            Assert.That(team.TryRecruitShooter(), Is.True);
            Assert.That(team.TryRecruitShooter(), Is.True);
            Assert.That(team.TryRecruitShooter(), Is.True);
            Assert.That(team.TryRecruitShooter(), Is.False);
            Assert.That(team.RequiredDefenderCount, Is.EqualTo(5));

            team.GetHero(0).ApplyDamage(100);
            Assert.That(team.RequiredDefenderCount, Is.EqualTo(4));
        }

        [Test]
        public void FighterCapIsHardTwentyFourInTwoVersusTwo()
        {
            TeamState team = new TeamState(TeamId.Blue, 2);

            Assert.That(team.TryAddFighters(24), Is.True);
            Assert.That(team.TryAddFighters(1), Is.False);
            Assert.That(team.ActiveFighterCount, Is.EqualTo(24));
        }

        [Test]
        public void OneVersusOneEndsOnFirstHeroKnockout()
        {
            MatchState match = new MatchState(1);
            match.StartPlaying();

            Assert.That(match.TryDamageHero(TeamId.Blue, 0, 100), Is.True);
            Assert.That(match.Phase, Is.EqualTo(MatchPhase.Finished));
            Assert.That(match.Result.Winner, Is.EqualTo(TeamId.Red));
            Assert.That(match.Result.Reason, Is.EqualTo(MatchEndReason.Knockout));
        }

        [Test]
        public void TwoVersusTwoContinuesUntilBothHeroesAreKnockedOut()
        {
            MatchState match = new MatchState(2);
            match.StartPlaying();

            match.TryDamageHero(TeamId.Blue, 0, 100);
            Assert.That(match.Phase, Is.EqualTo(MatchPhase.Playing));

            match.TryDamageHero(TeamId.Blue, 1, 100);
            Assert.That(match.Phase, Is.EqualTo(MatchPhase.Finished));
            Assert.That(match.Result.Winner, Is.EqualTo(TeamId.Red));
        }

        [Test]
        public void ClockUsesAggregateHealthThenBasketballScore()
        {
            MatchState match = new MatchState(2);
            match.StartPlaying();
            match.TryDamageHero(TeamId.Red, 0, 10);
            match.RegisterMadeBasket(TeamId.Red, 1, ShotZone.ThreePoint);
            match.RegisterMadeBasket(TeamId.Blue, 1, ShotZone.MidRange);

            match.AdvanceTicks(MatchRules.MatchDurationTicks);

            Assert.That(match.Result.Winner, Is.EqualTo(TeamId.Blue));
            Assert.That(match.Result.Reason, Is.EqualTo(MatchEndReason.ClockHealth));
        }

        [Test]
        public void BasketAddsIdenticalScoreAndPersonalCash()
        {
            MatchState match = new MatchState(2);
            match.StartPlaying();

            Assert.That(match.RegisterMadeBasket(TeamId.Red, 1, ShotZone.ThreePoint), Is.True);
            Assert.That(match.RedTeam.Score, Is.EqualTo(3));
            Assert.That(match.RedTeam.GetHero(1).Cash, Is.EqualTo(3));
            Assert.That(match.RedTeam.GetHero(0).Cash, Is.Zero);
        }
    }
}
