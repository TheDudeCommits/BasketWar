using BasketWar.Core;
using BasketWar.Runtime.Basketball;
using NUnit.Framework;

namespace BasketWar.Tests.RuntimeMechanics
{
    public sealed class ShotChargeStateTests
    {
        [Test]
        public void QuarterCycle_ProducesPerfectRelease()
        {
            ShotChargeState state = new ShotChargeState(1f);

            Assert.That(state.Begin(), Is.True);
            state.Advance(0.25f);

            ShotReleaseData release;
            Assert.That(state.TryRelease(out release), Is.True);
            Assert.That(release.MeterValue, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(release.TimingGrade, Is.EqualTo(ShotTimingGrade.Perfect));
            Assert.That(state.IsCharging, Is.False);
        }

        [Test]
        public void ReleaseWithoutCharge_IsRejected()
        {
            ShotChargeState state = new ShotChargeState(1f);

            ShotReleaseData release;
            Assert.That(state.TryRelease(out release), Is.False);
        }

        [Test]
        public void Cancel_ClearsAccumulatedCharge()
        {
            ShotChargeState state = new ShotChargeState(1f);
            state.Begin();
            state.Advance(0.2f);

            Assert.That(state.Cancel(), Is.True);
            Assert.That(state.HeldSeconds, Is.Zero);
            Assert.That(state.MeterValue, Is.Zero);
        }
    }
}
