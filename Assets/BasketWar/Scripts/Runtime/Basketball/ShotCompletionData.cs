using BasketWar.Core;
using BasketWar.Gameplay;

namespace BasketWar.Runtime.Basketball
{
    public struct ShotCompletionData
    {
        public ShotCompletionData(
            int shotId,
            ShotZone zone,
            ShotOutcome resolvedOutcome,
            bool basketConfirmed)
        {
            ShotId = shotId;
            Zone = zone;
            ResolvedOutcome = resolvedOutcome;
            BasketConfirmed = basketConfirmed;
        }

        public int ShotId { get; }

        public ShotZone Zone { get; }

        public ShotOutcome ResolvedOutcome { get; }

        public bool BasketConfirmed { get; }
    }
}
