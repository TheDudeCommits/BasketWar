using System;

namespace BasketWar.Runtime.Combat
{
    [Flags]
    public enum FighterTrait
    {
        None = 0,
        Ranged = 1 << 0,
        Healer = 1 << 1,
        Splash = 1 << 2,
        Shielded = 1 << 3,
        Diver = 1 << 4,
        Assassin = 1 << 5,
        Debuffer = 1 << 6,
        Siege = 1 << 7,
        Controller = 1 << 8,
        SupportAura = 1 << 9,
        Cleanser = 1 << 10,
        Swarm = 1 << 11,
        Scout = 1 << 12,
        TerrainControl = 1 << 13,
        Revives = 1 << 14,
        Giant = 1 << 15
    }
}
