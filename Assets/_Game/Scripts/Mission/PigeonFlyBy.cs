using System.Collections;
using SniperGame.Audio;
using SniperGame.Combat;
using SniperGame.Core;
using SniperGame.Weapons;
using SniperGame.World;
using UnityEngine;

namespace SniperGame.Mission
{
    /// <summary>
    /// The pigeon comic moment: a shot that was going to hit the target meets a pigeon a few metres short of him.
    /// The view rides with the bullet as on a bullet-cam, time slowing more and more as a pigeon flaps into the
    /// line of fire; the bullet takes one tail feather and is gone, and the pigeon flies on, ruffled, while the
    /// target strolls on behind it.
    ///
    /// The real bullet is taken out of the air at the start and a copy of it is flown instead, so nothing can
    /// land anywhere by accident. The pigeon's place is tied to the bullet's, so the two always meet: as the
    /// bullet has r metres to go, the pigeon has r × (its speed / the bullet's) to go, which is also exactly
    /// what a real bird would cover in that time.
    /// </summary>
    public static class PigeonFlyBy
    {
        const string PigeonPath = "Comic/FlyingPigeon";

        /// <summary>How far in front of the target (m) the pigeon may cross; the first that is open air is used.</summary>
        static readonly float[] ShortOfTarget = { 14f, 20f, 28f, 40f, 60f };
        /// <summary>The bullet must still have this far to fly (m) to the meeting point, or there's no time to see it coming.</summary>
        const float ShortestRide = 25f;
        const float PigeonSpeed = 15f;
        /// <summary>The bullet passes this far behind the middle of the bird and this far below (m): through the tail.</summary>
        const float TailBehind = 0.19f, TailBelow = 0.02f;
        const float BodyRadius = 0.4f;

        const float WatchSeconds = 2.6f;

        public struct Plan
        {
            /// <summary>Where the bullet and the tail meet.</summary>
            public Vector3 Meeting;
            /// <summary>The bullet's direction, and the pigeon's.</summary>
            public Vector3 Along, Flight;
            /// <summary>Where the camera stands afterwards to watch the pigeon go.</summary>
            public Vector3 WatchFrom;
        }

        /// <summary>
        /// Looks for a spot short of the impact where a pigeon can cross in open air (nothing in its way coming or
        /// going, and room for the camera afterwards). False when there is none: under a roof, behind a window.
        /// </summary>
        public static bool TryPlan(Vector3 bullet, Vector3 impact, out Plan plan)
        {
            plan = default;
            Vector3 along = impact - bullet;
            float length = along.magnitude;
            along /= Mathf.Max(length, 0.001f);
            Vector3 flat = Vector3.ProjectOnPlane(along, Vector3.up).normalized;
            if (flat.sqrMagnitude < 0.5f) return false; // a shot straight down: no "across"
            Vector3 side = Vector3.Cross(Vector3.up, flat);
            float first = Random.value < 0.5f ? 1f : -1f;

            foreach (float distance in ShortOfTarget)
            {
                if (length - distance < ShortestRide) break;
                Vector3 meeting = impact - along * distance;
                if (Physics.Linecast(bullet, meeting, GlassPane.SeeThroughMask, QueryTriggerInteraction.Ignore)) continue;

                foreach (float way in new[] { first, -first })
                {
                    Vector3 flight = (side * way + Vector3.up * 0.1f).normalized;
                    Vector3 middle = MiddleAtMeeting(meeting, flight);
                    Vector3 from = middle - flight * 8f;
                    Vector3 watch = meeting - flat * 2.3f - side * (way * 0.6f) + Vector3.up * 0.1f;
                    if (Physics.CheckSphere(from, BodyRadius, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (Physics.SphereCast(from, BodyRadius, flight, out _, 30f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (Physics.CheckSphere(watch, 0.3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (Physics.Linecast(watch, meeting, ~0, QueryTriggerInteraction.Ignore)) continue;

                    plan = new Plan { Meeting = meeting, Along = along, Flight = flight, WatchFrom = watch };
                    return true;
                }
            }
            return false;
        }

        static Vector3 MiddleAtMeeting(Vector3 meeting, Vector3 flight) => meeting + flight * TailBehind + Vector3.up * TailBelow;

        /// <summary>
        /// Plays the moment. The real bullet is gone by the first frame; when this ends the view is back at the
        /// rifle and time runs normally again. Fire skips to the end.
        /// </summary>
        public static IEnumerator Play(BulletCam view, ShotLaunch shot, Plan plan)
        {
            var prefab = Resources.Load<GameObject>(PigeonPath);
            Vector3 start = shot.Projectile.transform.position;
            float speed = ComicFilm.SpeedOf(shot);
            var bullet = ComicFilm.StandIn(shot, plan.Along);

            if (prefab == null) // nothing to show: the round still comes back, just without the film
            {
                Object.Destroy(bullet);
                yield break;
            }

            Vector3 middle = MiddleAtMeeting(plan.Meeting, plan.Flight);
            var pigeon = Object.Instantiate(prefab, middle, Quaternion.LookRotation(plan.Flight)).GetComponent<FlyingPigeon>();
            var camera = view.Camera.transform;
            view.TakeView();
            var library = SoundPlayer.Library;
            if (library != null) SoundPlayer.Play(library.bulletWhoosh, SoundCategory.Effects, volume: 0.7f, pitchJitter: 0.05f);

            // 1. Ride with the bullet. It has `left` metres to go, slowing all the way; the pigeon keeps pace
            float length = Vector3.Distance(start, plan.Meeting);
            float left = length;
            bool skipped = false;
            for (float t = 0f; t < ComicFilm.RideSeconds && left > 0.3f && !skipped; t += Time.unscaledDeltaTime)
            {
                left = ComicFilm.Ride(length, t, speed);
                ComicFilm.Place(bullet.transform, camera, plan.Meeting, plan.Along, left);
                pigeon.transform.position = middle - plan.Flight * (left * PigeonSpeed / speed);
                yield return null;
                skipped = ComicFilm.FirePressed;
            }

            // 2. The feather. The bullet is spent; the pigeon gets a fright and flies on
            Object.Destroy(bullet);
            pigeon.transform.position = middle;
            pigeon.Fluster();
            FeatherPuff.Burst(plan.Meeting, plan.Along * 1.5f + plan.Flight * 2f);
            if (library != null)
            {
                SoundPlayer.Play(library.pigeonFlutter, SoundCategory.Effects, volume: 0.9f);
                SoundPlayer.Play(library.pigeonCoo, SoundCategory.Effects, volume: 0.8f, delay: 0.45f, pitchJitter: 0.06f);
            }

            // 3. Watch it go from a few steps back, the target carrying on behind, while time eases back to normal
            var flyOn = pigeon.gameObject.AddComponent<FlyOn>();
            flyOn.Velocity = plan.Flight * PigeonSpeed;
            if (!skipped)
            {
                float from = Time.timeScale;
                Vector3 lookAt = plan.Meeting;
                for (float t = 0f; t < WatchSeconds && !ComicFilm.FirePressed; t += Time.unscaledDeltaTime)
                {
                    Time.timeScale = Mathf.Lerp(from, 1f, Mathf.SmoothStep(0f, 1f, t / 0.5f));
                    // Half follow the bird: it stays in the picture while it flaps on the spot, then leaves by itself
                    lookAt = Vector3.Lerp(lookAt, Vector3.Lerp(plan.Meeting, pigeon.transform.position, 0.5f), 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
                    camera.SetPositionAndRotation(plan.WatchFrom, Quaternion.LookRotation(lookAt - plan.WatchFrom));
                    yield return null;
                }
            }

            view.GiveViewBack();
        }

        /// <summary>
        /// The pigeon after its fright: it all but stops and flaps on the spot for a moment, rising a little, then
        /// gathers itself and flies off over the roofs, and is gone.
        /// </summary>
        class FlyOn : MonoBehaviour
        {
            const float FrightSeconds = 0.9f;

            public Vector3 Velocity;
            float age;

            void Update()
            {
                age += Time.deltaTime;
                float away = Mathf.SmoothStep(0f, 1f, (age - FrightSeconds) / 1.2f);
                float braking = Mathf.Exp(-5f * age); // what's left of the speed it arrived with
                Vector3 velocity = Velocity * Mathf.Max(braking, away * 0.7f) + Vector3.up * Mathf.Lerp(0.6f, 3f, away);
                transform.position += velocity * Time.deltaTime;
                Vector3 facing = Vector3.Lerp(Velocity, velocity, away);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(facing), 1f - Mathf.Exp(-6f * Time.deltaTime));
                if (age > 9f) Destroy(gameObject);
            }
        }
    }
}
