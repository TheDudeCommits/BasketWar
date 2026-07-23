using BasketWar.Core;
using BasketWar.Gameplay;
using NUnit.Framework;

namespace BasketWar.Tests.EditMode
{
    public sealed class ShotTimingTests
    {
        [TestCase(0.1f, ShotTimingGrade.Early)]
        [TestCase(0.4f, ShotTimingGrade.SlightlyEarly)]
        [TestCase(0.5f, ShotTimingGrade.Perfect)]
        [TestCase(0.6f, ShotTimingGrade.SlightlyLate)]
        [TestCase(0.9f, ShotTimingGrade.Late)]
        public void ClassifiesAllFiveTimingBands(float meter, ShotTimingGrade expected)
        {
            Assert.That(ShotTimingRules.Classify(meter), Is.EqualTo(expected));
        }

        [Test]
        public void PerfectReleaseIsGuaranteedUnlessBlocked()
        {
            ShotAttempt open = new ShotAttempt(
                ShotZone.ThreePoint,
                ShotTimingGrade.Perfect,
                1f,
                1f,
                false,
                false);
            ShotAttempt blocked = new ShotAttempt(
                ShotZone.ThreePoint,
                ShotTimingGrade.Perfect,
                0f,
                0f,
                true,
                false);

            Assert.That(ShotResolver.Resolve(open, 0.999f).Made, Is.True);
            Assert.That(ShotResolver.Resolve(blocked, 0f).Made, Is.False);
            Assert.That(ShotResolver.Resolve(blocked, 0f).Blocked, Is.True);
        }

        [Test]
        public void MadeShotPaysSameScoreAndCashValue()
        {
            ShotAttempt attempt = new ShotAttempt(
                ShotZone.MidRange,
                ShotTimingGrade.Perfect,
                0f,
                0f,
                false,
                false);

            ShotOutcome outcome = ShotResolver.Resolve(attempt, 0.5f);

            Assert.That(outcome.ScoreValue, Is.EqualTo(2));
            Assert.That(outcome.CashValue, Is.EqualTo(2));
        }

        [Test]
        public void NoMissWildcardStillAllowsBlock()
        {
            ShotAttempt attempt = new ShotAttempt(
                ShotZone.MidRange,
                ShotTimingGrade.Early,
                1f,
                1f,
                true,
                true);

            Assert.That(ShotResolver.Resolve(attempt, 0f).Made, Is.False);
        }
    }
}
