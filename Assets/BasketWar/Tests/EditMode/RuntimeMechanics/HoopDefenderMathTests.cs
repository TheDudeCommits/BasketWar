using BasketWar.Runtime.Basketball;
using NUnit.Framework;
using UnityEngine;

namespace BasketWar.Tests.RuntimeMechanics
{
    public sealed class HoopDefenderMathTests
    {
        [TestCase(0f, 1f)]
        [TestCase(2.5f, 0.5f)]
        [TestCase(5f, 0f)]
        [TestCase(10f, 0f)]
        public void Pressure_FallsOffWithDistance(float distance, float expected)
        {
            Assert.That(
                HoopDefenderController.CalculatePressure(distance, 5f),
                Is.EqualTo(expected).Within(0.0001f));
        }

        [Test]
        public void SegmentDistance_UsesCourtPlane()
        {
            float distance = HoopDefenderController.DistanceToSegmentXZ(
                new Vector3(5f, 100f, 2f),
                Vector3.zero,
                new Vector3(10f, -100f, 0f));

            Assert.That(distance, Is.EqualTo(2f).Within(0.0001f));
        }
    }
}
