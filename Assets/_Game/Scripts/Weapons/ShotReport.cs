using SniperGame.Combat;
using UnityEngine;

namespace SniperGame.Weapons
{
    /// <summary>What happened to one bullet. Sent by Projectile.Landed when it hits something or expires.</summary>
    public struct ShotReport
    {
        /// <summary>False when the bullet flew off into the sky.</summary>
        public bool HitSomething;
        public Vector3 Origin;
        public Vector3 Point;
        public Vector3 Normal;
        public Vector3 Direction;
        /// <summary>Straight-line distance from the muzzle to the impact, in metres.</summary>
        public float Distance;
        public float FlightTime;
        public Collider Collider;

        /// <summary>The body part hit, or null for walls, ground and misses.</summary>
        public Hitbox Hitbox;
        public DamageOutcome Outcome;

        public bool HitPerson => Hitbox != null;
    }

    /// <summary>A shot leaving the rifle (sent by RifleController.Fired).</summary>
    public struct ShotLaunch
    {
        public Projectile Projectile;
        public Vector3 Origin;
        public Vector3 Velocity;
    }
}
