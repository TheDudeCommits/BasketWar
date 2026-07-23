using BasketWar.Runtime.Basketball;
using NUnit.Framework;
using UnityEngine;

namespace BasketWar.Tests.RuntimeMechanics
{
    public sealed class BasketballTrajectoryTests
    {
        [Test]
        public void Arc_ReachesConfiguredHeightAtMidpoint()
        {
            Vector3 start = Vector3.zero;
            Vector3 end = new Vector3(10f, 0f, 0f);

            Vector3 midpoint = BasketballProjectile.EvaluatePosition(start, end, 3f, 0.5f);

            Assert.That(midpoint.x, Is.EqualTo(5f).Within(0.0001f));
            Assert.That(midpoint.y, Is.EqualTo(3f).Within(0.0001f));
        }

        [Test]
        public void Arc_ClampsTimeToFlightEndpoints()
        {
            Vector3 start = new Vector3(1f, 2f, 3f);
            Vector3 end = new Vector3(5f, 6f, 7f);

            Assert.That(BasketballProjectile.EvaluatePosition(start, end, 2f, -1f), Is.EqualTo(start));
            Assert.That(BasketballProjectile.EvaluatePosition(start, end, 2f, 2f), Is.EqualTo(end));
        }
    }
}
