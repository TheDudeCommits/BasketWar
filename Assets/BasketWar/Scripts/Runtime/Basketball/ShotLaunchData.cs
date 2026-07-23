using BasketWar.Core;
using BasketWar.Gameplay;

namespace BasketWar.Runtime.Basketball
{
    public struct ShotLaunchData
    {
        public ShotLaunchData(
            int shotId,
            TeamId team,
            int shooterSlot,
            ShotZone zone,
            ShotReleaseData release,
            ShotOutcome outcome,
            BasketballProjectile projectile)
        {
            ShotId = shotId;
            Team = team;
            ShooterSlot = shooterSlot;
            Zone = zone;
            Release = release;
            Outcome = outcome;
            Projectile = projectile;
        }

        public int ShotId { get; }

        public TeamId Team { get; }

        public int ShooterSlot { get; }

        public ShotZone Zone { get; }

        public ShotReleaseData Release { get; }

        public ShotOutcome Outcome { get; }

        public BasketballProjectile Projectile { get; }
    }
}
