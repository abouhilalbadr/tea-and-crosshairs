using System;
using SniperGame.Combat;
using UnityEngine;

namespace SniperGame.Weapons
{
    /// <summary>
    /// One flying bullet. Simulated in FixedUpdate with BallisticsMath (gravity, drag, wind),
    /// checking its path with raycasts, and drawn smoothly in between physics steps
    /// (important for the slow-motion bullet-cam). Reused from a ProjectilePool.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        /// <summary>Raised once per bullet when it hits something or flies out of range.</summary>
        public static event Action<ShotReport> Landed;

        [Tooltip("Optional tracer trail, cleared each time the bullet is reused.")]
        [SerializeField] TrailRenderer trail;

        BulletState state;
        Vector3 previousPosition;
        Vector3 origin;
        BallisticsProfile profile;
        int layerMask;
        Action<Projectile> onFinished;

        public bool InFlight { get; private set; }
        /// <summary>The wake of air behind the bullet (the bullet-cam hides it during the ride); may be null.</summary>
        public TrailRenderer Trail => trail;
        public Vector3 Velocity => state.Velocity;

        public void Launch(Vector3 from, Vector3 velocity, BallisticsProfile ballistics, int layers, Action<Projectile> finished)
        {
            origin = from;
            profile = ballistics;
            layerMask = layers;
            onFinished = finished;
            state = new BulletState { Position = from, Velocity = velocity };
            previousPosition = from;
            transform.SetPositionAndRotation(from, Quaternion.LookRotation(velocity));
            InFlight = true;
            gameObject.SetActive(true);
            if (trail != null) trail.Clear();
        }

        void FixedUpdate()
        {
            if (!InFlight) return;
            previousPosition = state.Position;

            if (BallisticsMath.Advance(ref state, profile, Time.fixedDeltaTime, layerMask, out RaycastHit hit))
            {
                if (hit.collider.TryGetComponent(out GlassPane pane) && !pane.IsBroken)
                {
                    // Through the window: it shatters, and the bullet flies on a little slower and off course
                    state.Velocity = pane.Shatter(hit.point, state.Velocity);
                    state.Position = hit.point + state.Velocity.normalized * 0.02f;
                    return;
                }
                Finish(hit);
            }
            else if (state.Time >= profile.maxFlightSeconds)
                Finish(null);
        }

        void Update()
        {
            if (!InFlight) return;
            // Physics runs in fixed steps; blend between the last two so the bullet moves smoothly
            float t = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
            transform.SetPositionAndRotation(Vector3.Lerp(previousPosition, state.Position, t),
                Quaternion.LookRotation(state.Velocity));
        }

        /// <summary>
        /// Takes the bullet out of the air without it landing anywhere: no report, so nobody is hit, startled or
        /// counted (a comic moment does this when something harmless gets in the way).
        /// </summary>
        public void Vanish()
        {
            if (!InFlight) return;
            InFlight = false;
            gameObject.SetActive(false);
            onFinished?.Invoke(this);
        }

        void Finish(RaycastHit? hit)
        {
            InFlight = false;
            Vector3 direction = state.Velocity.normalized;
            var report = new ShotReport
            {
                Origin = origin,
                Point = state.Position,
                Direction = direction,
                Distance = Vector3.Distance(origin, state.Position),
                FlightTime = state.Time
            };

            if (hit.HasValue)
            {
                var h = hit.Value;
                report.HitSomething = true;
                report.Normal = h.normal;
                report.Collider = h.collider;
                if (h.collider.TryGetComponent(out Hitbox hitbox))
                {
                    hitbox = ThroughLimb(hitbox, h.point, direction);
                    report.Hitbox = hitbox;
                    report.Outcome = hitbox.ApplyHit(new DamageInfo
                    {
                        Amount = profile.DamageFor(hitbox.Region),
                        Point = h.point,
                        Direction = direction,
                        Distance = report.Distance
                    });
                }
            }

            transform.position = state.Position;
            Landed?.Invoke(report);
            gameObject.SetActive(false);
            onFinished?.Invoke(this);
        }

        /// <summary>
        /// A rifle bullet passes straight through an arm or leg. If the same person's body or head is
        /// right behind the limb (someone standing side-on, arm over the chest), that hit counts instead.
        /// </summary>
        internal static Hitbox ThroughLimb(Hitbox hit, Vector3 point, Vector3 direction) // the bullet-cam prediction uses it too
        {
            if (hit.Region != HitboxRegion.Limb || hit.Health == null) return hit;

            const float passThrough = 0.8f; // metres: further than any body is thick
            Hitbox best = hit;
            foreach (var behind in Physics.RaycastAll(point, direction, passThrough, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!behind.collider.TryGetComponent(out Hitbox other) || other.Health != hit.Health) continue;
                if (other.Region == HitboxRegion.Head) return other;
                if (other.Region == HitboxRegion.Torso) best = other;
            }
            return best;
        }

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Landed = null;
    }
}
