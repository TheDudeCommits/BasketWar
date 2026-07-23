using BasketWar.Core;
using BasketWar.Runtime.Combat;
using UnityEngine;

namespace BasketWar.Runtime.Cards
{
    public interface IWildcardBasketballService
    {
        bool GrantGuaranteedMakes(HeroHealthAdapter hero, float duration, float moveSpeedBonus);

        bool ArmDoubleCash(HeroHealthAdapter hero, float duration, int expiryRefund);

        bool ApplyTimingHex(TeamId affectedTeam, float perfectWindowReduction, float duration);

        bool ArmGlassFloorWager(
            HeroHealthAdapter hero,
            int wagerCash,
            float duration,
            int blockedShotRefund);
    }

    public interface IWildcardArenaService
    {
        bool AddReserveDefender(TeamId defendingTeam, int health, float duration, int bonusDashes);

        bool SummonLeagueLegend(
            TeamId team,
            int ownerHeroSlot,
            float duration,
            int maximumAttempts,
            float timingQuality,
            bool hasEvasiveCrossover);

        bool SpawnBackboardBastion(
            TeamId team,
            Vector3 position,
            int health,
            float duration,
            float reflectFraction);
    }

    public interface IWildcardHandService
    {
        bool RedrawHand(int discountedCards, bool discountAnyCard);
    }

    public interface IShooterRecruitService
    {
        bool CanApplyRecruit(
            string contentId,
            TeamId team,
            int ownerHeroSlot,
            out bool upgradesExisting);

        bool ApplyRecruit(
            string contentId,
            TeamId team,
            int ownerHeroSlot,
            int tier);
    }
}
