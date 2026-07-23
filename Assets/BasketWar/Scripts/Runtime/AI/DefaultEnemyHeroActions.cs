using BasketWar.Core;
using BasketWar.Gameplay;
using BasketWar.Runtime.Basketball;
using BasketWar.Runtime.Combat;
using BasketWar.Runtime.Player;
using UnityEngine;

namespace BasketWar.Runtime.AI
{
    [DisallowMultipleComponent]
    public sealed class DefaultEnemyHeroActions : MonoBehaviour, IEnemyHeroActions
    {
        [SerializeField] private BasketballShotController shotController;
        [SerializeField] private HeroModeController modeController;
        [SerializeField] private HeroCombatController combatController;

        public void Configure(
            BasketballShotController shooting,
            HeroModeController mode,
            HeroCombatController combat)
        {
            shotController = shooting;
            modeController = mode;
            combatController = combat;
        }

        public bool TryTakeShot(ShotZone zone, float normalizedRelease)
        {
            if (shotController == null || modeController == null)
            {
                return false;
            }

            if (!modeController.TrySetMode(HeroMode.Basketball))
            {
                return false;
            }

            ShotTimingGrade timing = ShotTimingRules.Classify(Mathf.Clamp01(normalizedRelease));
            return shotController.TryLaunchShot(new ShotReleaseData(0.6f, normalizedRelease, timing));
        }

        public bool TryEnterFightingMode()
        {
            return modeController != null && modeController.TrySetMode(HeroMode.Fighting);
        }

        public bool TryAttackNearestEnemy()
        {
            return combatController != null && combatController.TryMeleeAttack();
        }

        public bool TryRetreat()
        {
            // Movement remains owned by the navigation/motor adapter. Returning false
            // lets the planner immediately reconsider instead of fabricating movement.
            return false;
        }
    }
}
