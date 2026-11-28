using SniperGame.Core;
using SniperGame.Weapons;
using UnityEngine;

namespace SniperGame.Mission
{
    /// <summary>
    /// What the comic moments' little films share. Each starts like a bullet-cam ride: the real bullet is taken
    /// out of the air (so nothing can land anywhere by accident) and a copy of it is flown by hand towards the
    /// place where the funny thing happens, the camera just behind it, time slowing more and more on the way.
    /// </summary>
    public static class ComicFilm
    {
        /// <summary>Real seconds from the shot to the bullet reaching the place it is flown to.</summary>
        public const float RideSeconds = 2.5f;
        /// <summary>How sharply the ride slows towards the end (3 = the last third of the time covers the last 4% of the way).</summary>
        const float Slowing = 3f;
        static readonly Vector3 CameraOffset = new Vector3(0.07f, 0.035f, -0.32f); // as the bullet-cam: right, up, back

        /// <summary>
        /// The films start where the ride would end, with no ride (the trailer's quick cuts of the lucky duck and
        /// the hat chase use this; never set in a game).
        /// </summary>
        public static bool SkipRide;

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => SkipRide = false;

        public static bool FirePressed => GameServices.PlayerInput != null && GameServices.PlayerInput.FirePressed;

        /// <summary>The bullet's speed, for working out how slow time has to run to match the ride.</summary>
        public static float SpeedOf(ShotLaunch shot) => Mathf.Max(100f, shot.Velocity.magnitude);

        /// <summary>A copy of the bullet to fly by hand, pointing <paramref name="along"/>; the real one lands nowhere.</summary>
        public static GameObject StandIn(ShotLaunch shot, Vector3 along)
        {
            var copy = Object.Instantiate(shot.Projectile.gameObject, shot.Projectile.transform.position, Quaternion.LookRotation(along));
            Object.Destroy(copy.GetComponent<Projectile>());
            foreach (var trail in copy.GetComponentsInChildren<TrailRenderer>()) trail.enabled = false; // as on the bullet-cam
            shot.Projectile.Vanish();
            return copy;
        }

        /// <summary>
        /// The ride, <paramref name="t"/> real seconds in: returns how far the bullet still has to go of
        /// <paramref name="length"/> metres, and slows time to match (so the town moves in step with what the
        /// camera shows).
        /// </summary>
        public static float Ride(float length, float t, float bulletSpeed)
        {
            float remaining = Mathf.Clamp01(1f - t / RideSeconds);
            float shown = Slowing * length / RideSeconds * Mathf.Pow(remaining, Slowing - 1f); // the speed on screen
            Time.timeScale = Mathf.Clamp(shown / bulletSpeed, 0.01f, 0.6f);
            return length * Mathf.Pow(remaining, Slowing);
        }

        /// <summary>True when somebody other than <paramref name="except"/> stands within <paramref name="range"/> of a camera spot (they'd fill the picture).</summary>
        public static bool SomeoneNear(Vector3 spot, float range, NPC.NpcBrain except)
        {
            foreach (var npc in NPC.NpcBrain.All)
                if (npc != except && npc.IsActiveInTown && Vector3.Distance(npc.BodyCentre, spot) < range) return true;
            return false;
        }

        /// <summary>Holds the camera where it is for a while (Fire cuts it short).</summary>
        public static System.Collections.IEnumerator Hold(float seconds, Transform camera, Vector3 from, Quaternion look)
        {
            for (float t = 0f; t < seconds && !FirePressed; t += Time.unscaledDeltaTime)
            {
                camera.SetPositionAndRotation(from, look);
                yield return null;
            }
        }

        /// <summary>Puts the bullet <paramref name="left"/> metres short of <paramref name="end"/>, and the camera just behind it.</summary>
        public static void Place(Transform bullet, Transform camera, Vector3 end, Vector3 along, float left)
        {
            Vector3 at = end - along * left;
            Quaternion look = Quaternion.LookRotation(along);
            bullet.SetPositionAndRotation(at, look);
            camera.SetPositionAndRotation(at + look * CameraOffset, look);
        }
    }
}
