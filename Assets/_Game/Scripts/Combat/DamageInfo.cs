using UnityEngine;

namespace SniperGame.Combat
{
    /// <summary>Everything about one hit: how much damage, where, and from which direction.</summary>
    public struct DamageInfo
    {
        public float Amount;
        public HitboxRegion Region;
        public Vector3 Point;
        /// <summary>Direction the bullet was travelling (used to tip the body over the right way).</summary>
        public Vector3 Direction;
        /// <summary>Straight-line distance from the shooter, in metres.</summary>
        public float Distance;
    }

    /// <summary>What a hit did to the person.</summary>
    public enum DamageOutcome
    {
        NoHealth,     // hit something with a hitbox but no Health (a prop)
        Wounded,      // still standing
        Killed,       // this hit brought health to zero
        AlreadyDown   // was already down before this hit
    }
}
