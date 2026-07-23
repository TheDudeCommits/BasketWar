using System;

namespace BasketWar.Core
{
    public static class MatchRules
    {
        public const int TicksPerSecond = 30;
        public const int MatchDurationSeconds = 10 * 60;
        public const int MatchDurationTicks = MatchDurationSeconds * TicksPerSecond;
        public const int StartingHeroHealth = 100;
        public const int MaximumHeroHealth = 160;
        public const int MaximumFightersPerTeam = 24;
        public const int MaximumShooterRecruitsPerTeam = 3;
        public const int RequiredDeckSize = 20;
        public const int StartingHandSize = 4;
        public const int MaximumCash = 999;

        public static int GetBasketValue(ShotZone zone)
        {
            switch (zone)
            {
                case ShotZone.LayupOrDunk:
                    return 1;
                case ShotZone.MidRange:
                    return 2;
                case ShotZone.ThreePoint:
                    return 3;
                default:
                    throw new ArgumentOutOfRangeException(nameof(zone), zone, "Unknown shot zone.");
            }
        }

        public static int GetRequiredDefenderCount(int activeHeroSlots, int shooterRecruits)
        {
            if (activeHeroSlots < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(activeHeroSlots));
            }

            if (shooterRecruits < 0 || shooterRecruits > MaximumShooterRecruitsPerTeam)
            {
                throw new ArgumentOutOfRangeException(nameof(shooterRecruits));
            }

            return activeHeroSlots + shooterRecruits;
        }

        public static TeamId OpponentOf(TeamId team)
        {
            return team == TeamId.Red ? TeamId.Blue : TeamId.Red;
        }
    }
}
