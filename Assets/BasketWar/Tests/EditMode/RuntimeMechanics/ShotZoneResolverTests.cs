using System;
using BasketWar.Core;
using BasketWar.Runtime.Basketball;
using NUnit.Framework;

namespace BasketWar.Tests.RuntimeMechanics
{
    public sealed class ShotZoneResolverTests
    {
        [TestCase(0f, ShotZone.LayupOrDunk)]
        [TestCase(2.5f, ShotZone.LayupOrDunk)]
        [TestCase(2.5001f, ShotZone.MidRange)]
        [TestCase(7.25f, ShotZone.MidRange)]
        [TestCase(7.2501f, ShotZone.ThreePoint)]
        public void DistanceClassification_PreservesOneTwoThreeZones(float distance, ShotZone expected)
        {
            ShotZone actual = ShotZoneResolver.ClassifyDistance(distance, 2.5f, 7.25f);

            Assert.That(actual, Is.EqualTo(expected));
        }

        [Test]
        public void InvalidThresholds_AreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => ShotZoneResolver.ClassifyDistance(4f, 5f, 5f));
        }
    }
}
