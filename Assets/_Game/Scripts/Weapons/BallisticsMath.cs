using System.Collections.Generic;
using UnityEngine;

namespace SniperGame.Weapons
{
    /// <summary>Where a bullet is and how fast it's going, plus how long and far it has flown.</summary>
    public struct BulletState
    {
        public Vector3 Position;
        public Vector3 Velocity;
        public float Time;
        public float PathLength;
    }

    /// <summary>
    /// Someone (or something) walking or driving while a predicted shot flies: their colliders as they are at
    /// <see cref="SampleTime"/> seconds into the flight, and how fast they're going.
    /// </summary>
    public struct MovingBody
    {
        public Collider[] Parts;
        public Vector3 Velocity;
        public float SampleTime;
    }

    /// <summary>
    /// The bullet physics, shared by real bullets, rifle zeroing, the bullet-cam prediction and tests.
    /// Forces: gravity, and air drag against the bullet's speed relative to the air (which is what
    /// lets wind push it sideways).
    /// </summary>
    public static class BallisticsMath
    {
        /// <summary>Each physics step is split into this many pieces, each checked with a raycast.</summary>
        public const int SubSteps = 4;

        /// <summary>One small step of flight (no collision checks).</summary>
        public static void Step(ref BulletState s, Vector3 wind, float dragPerMetre, float gravity, float dt)
        {
            Vector3 relative = s.Velocity - wind;
            Vector3 acceleration = -dragPerMetre * relative.magnitude * relative + Vector3.down * gravity;
            s.Velocity += acceleration * dt;
            Vector3 move = s.Velocity * dt;
            s.Position += move;
            s.PathLength += move.magnitude;
            s.Time += dt;
        }

        /// <summary>
        /// Flies the bullet for <paramref name="dt"/> seconds in small pieces, raycasting each piece
        /// so it can't skip through thin walls. Stops at the first hit and returns true.
        /// </summary>
        public static bool Advance(ref BulletState s, BallisticsProfile profile, float dt, int layerMask, out RaycastHit hit)
        {
            float piece = dt / SubSteps;
            for (int i = 0; i < SubSteps; i++)
            {
                BulletState before = s;
                Step(ref s, WindManager.Sample(s.Position), profile.dragPerMetre, profile.gravity, piece);

                Vector3 segment = s.Position - before.Position;
                float length = segment.magnitude;
                if (length > 0f && Physics.Raycast(before.Position, segment / length, out hit, length, layerMask, QueryTriggerInteraction.Ignore))
                {
                    // Put the bullet exactly where it hit, with time and path scaled to match
                    float fraction = hit.distance / length;
                    s.Position = hit.point;
                    s.Time = before.Time + piece * fraction;
                    s.PathLength = before.PathLength + hit.distance;
                    return true;
                }
            }
            hit = default;
            return false;
        }

        /// <summary>Flies a whole shot instantly (for predictions). Ignores people moving during the flight (see <see cref="TraceMoving"/>).</summary>
        public static bool Trace(BulletState s, BallisticsProfile profile, float dt, int layerMask, out RaycastHit hit)
        {
            while (s.Time < profile.maxFlightSeconds)
            {
                if (Advance(ref s, profile, dt, layerMask, out hit))
                    return true;
            }
            hit = default;
            return false;
        }

        static readonly RaycastHit[] hitBuffer = new RaycastHit[32];

        /// <summary>
        /// Flies a whole shot instantly like <see cref="Trace"/>, but allows for the people in
        /// <paramref name="movers"/> walking on during the flight: each piece is checked against where each of
        /// them will be by then (so a shot led in front of a walker meets him), while their colliders where they
        /// stand now don't count. Everything else is checked where it is. The hit point is where it will happen;
        /// <paramref name="travel"/> is how far the one hit will have walked by then (zero for anything still), so
        /// hit.point - travel is the same spot on them where they stand now.
        /// </summary>
        public static bool TraceMoving(BulletState s, BallisticsProfile profile, float dt, int layerMask, IReadOnlyList<MovingBody> movers, out RaycastHit hit, out Vector3 travel)
        {
            travel = Vector3.zero;
            var moving = new HashSet<Collider>();
            foreach (var body in movers)
                foreach (var part in body.Parts)
                    if (part != null) moving.Add(part);

            float piece = dt / SubSteps;
            while (s.Time < profile.maxFlightSeconds)
            {
                BulletState before = s;
                Step(ref s, WindManager.Sample(s.Position), profile.dragPerMetre, profile.gravity, piece);
                Vector3 segment = s.Position - before.Position;
                float length = segment.magnitude;
                if (length <= 0f) continue;
                Vector3 direction = segment / length;

                // The still world (and people standing still)
                bool found = false;
                hit = default;
                float nearest = length;
                int count = Physics.RaycastNonAlloc(before.Position, direction, hitBuffer, length, layerMask, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    if (moving.Contains(hitBuffer[i].collider) || hitBuffer[i].distance >= nearest) continue;
                    hit = hitBuffer[i];
                    nearest = hit.distance;
                    travel = Vector3.zero;
                    found = true;
                }

                // The walkers, each where they'll be when the bullet gets there: move the ray back by
                // their own travel instead of moving them
                foreach (var body in movers)
                {
                    Vector3 walked = body.Velocity * (before.Time - body.SampleTime);
                    var ray = new Ray(before.Position - walked, direction);
                    foreach (var part in body.Parts)
                    {
                        if (part == null || !part.enabled || (layerMask & (1 << part.gameObject.layer)) == 0) continue;
                        if (!part.Raycast(ray, out var partHit, nearest)) continue;
                        partHit.point += walked;
                        hit = partHit;
                        nearest = partHit.distance;
                        travel = walked;
                        found = true;
                    }
                }
                if (found) return true;
            }
            hit = default;
            return false;
        }

        /// <summary>
        /// Height of the bullet (m, + = above the line of sight) and flight time when it has travelled
        /// <paramref name="distance"/> metres forward, fired at <paramref name="elevationDegrees"/> above
        /// the line of sight, in still air. No collisions.
        /// </summary>
        public static (float height, float time) Flight(BallisticsProfile profile, float elevationDegrees, float distance, Vector3 wind = default)
        {
            const float dt = 0.0005f;
            float e = elevationDegrees * Mathf.Deg2Rad;
            var s = new BulletState { Velocity = new Vector3(0f, Mathf.Sin(e), Mathf.Cos(e)) * profile.muzzleSpeed };

            while (s.Position.z < distance && s.Time < profile.maxFlightSeconds)
            {
                BulletState before = s;
                Step(ref s, wind, profile.dragPerMetre, profile.gravity, dt);
                if (s.Position.z >= distance)
                {
                    float f = (distance - before.Position.z) / (s.Position.z - before.Position.z);
                    return (Mathf.Lerp(before.Position.y, s.Position.y, f), Mathf.Lerp(before.Time, s.Time, f));
                }
            }
            return (s.Position.y, s.Time);
        }

        /// <summary>Sideways drift (m) at a distance for a crosswind (m/s, blowing to the right).</summary>
        public static float WindDrift(BallisticsProfile profile, float elevationDegrees, float distance, float crosswind)
        {
            const float dt = 0.0005f;
            float e = elevationDegrees * Mathf.Deg2Rad;
            var s = new BulletState { Velocity = new Vector3(0f, Mathf.Sin(e), Mathf.Cos(e)) * profile.muzzleSpeed };
            var wind = new Vector3(crosswind, 0f, 0f);
            while (s.Position.z < distance && s.Time < profile.maxFlightSeconds)
                Step(ref s, wind, profile.dragPerMetre, profile.gravity, dt);
            return s.Position.x;
        }

        /// <summary>
        /// The small upward angle (degrees) the barrel needs so the bullet comes back down onto
        /// the line of sight exactly at the zero distance.
        /// </summary>
        public static float ZeroElevation(BallisticsProfile profile)
        {
            float elevation = 0f;
            for (int i = 0; i < 6; i++)
            {
                float height = Flight(profile, elevation, profile.zeroDistance).height;
                elevation -= Mathf.Atan2(height, profile.zeroDistance) * Mathf.Rad2Deg; // aim up by the miss
            }
            return elevation;
        }
    }
}
