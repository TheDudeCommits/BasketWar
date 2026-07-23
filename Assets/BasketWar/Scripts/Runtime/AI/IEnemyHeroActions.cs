using BasketWar.Core;

namespace BasketWar.Runtime.AI
{
    public interface IEnemyHeroActions
    {
        bool TryTakeShot(ShotZone zone, float normalizedRelease);

        bool TryEnterFightingMode();

        bool TryAttackNearestEnemy();

        bool TryRetreat();
    }
}
