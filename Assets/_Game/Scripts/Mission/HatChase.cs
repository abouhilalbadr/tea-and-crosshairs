using System.Collections;
using SniperGame.Audio;
using SniperGame.NPC;
using SniperGame.Weapons;
using UnityEngine;
using UnityEngine.AI;

namespace SniperGame.Mission
{
    /// <summary>
    /// The hat chase comic moment, the forgiving one: a shot that was going to miss the target narrowly doesn't
    /// startle the street. It takes his hat off instead. The view rides with the bullet to where it passes his
    /// head; then, from the side, the hat sails off and tumbles along the ground, he stares after it, runs to
    /// fetch it, puts it back on and returns to what he was doing.
    ///
    /// Only for a target who wears a cap or a hard hat, with a few clear metres of ground beside him.
    /// </summary>
    public static class HatChase
    {
        /// <summary>The bullet must pass (or land) within this many metres of his hat.</summary>
        const float NearMiss = 0.9f;
        const float ShortestRide = 25f;
        const float HatFlies = 4.5f;   // metres from him to where it comes down
        const float FetchSpeed = 3.4f; // a run

        public struct Plan
        {
            public NpcBrain Person;
            /// <summary>Where the bullet is nearest his hat, and its direction.</summary>
            public Vector3 Pass, Along;
            /// <summary>Where the hat comes down, and the way it tumbles on from there.</summary>
            public Vector3 Lands, Tumble;
            public Vector3 WatchFrom, WatchAt;
        }

        /// <summary>
        /// True when this miss is near enough to his hat to take it, and the hat has somewhere to go.
        /// <paramref name="end"/> is where the bullet lands, or a point far along its way if it lands nowhere.
        /// </summary>
        public static bool TryPlan(Vector3 bullet, Vector3 end, NpcBrain person, out Plan plan)
        {
            plan = default;
            if (person.State != NpcState.Patrol && person.State != NpcState.Idle) return false;
            var body = person.GetComponent<CharacterModel>();
            var hat = body != null ? body.Hat : null;
            if (hat == null) return false;

            Vector3 along = end - bullet;
            float length = along.magnitude;
            if (length < ShortestRide) return false;
            along /= length;
            Vector3 centre = body.HatCentre;
            float reach = Mathf.Clamp(Vector3.Dot(centre - bullet, along), 0f, length);
            Vector3 pass = bullet + along * reach;
            if (reach < ShortestRide || Vector3.Distance(pass, centre) > NearMiss) return false;

            Vector3 flat = Vector3.ProjectOnPlane(along, Vector3.up).normalized;
            if (flat.sqrMagnitude < 0.5f) return false;
            Vector3 feet = person.transform.position;
            float first = Random.value < 0.5f ? 1f : -1f;
            foreach (float turn in new[] { 30f, -30f, 0f, 60f, -60f, 90f, -90f, 135f, -135f, 180f })
            {
                // The hat goes the way the bullet was going, a little to one side if it can, onto ground he can walk to
                Vector3 way = Quaternion.AngleAxis(turn * first, Vector3.up) * flat;
                if (!NavMesh.SamplePosition(feet + way * HatFlies, out var ground, 1.2f, NavMesh.AllAreas)) continue;
                if (Mathf.Abs(ground.position.y - feet.y) > 0.5f || NavMesh.Raycast(feet, ground.position, out _, NavMesh.AllAreas)) continue;

                Vector3 middle = (feet + ground.position) * 0.5f + Vector3.up;
                Vector3 across = Vector3.Cross(Vector3.up, (ground.position - feet).normalized);
                foreach (float side in new[] { first, -first })
                {
                    Vector3 watch = middle + across * (side * 6.5f) + Vector3.up * 0.5f;
                    if (Physics.CheckSphere(watch, 0.3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (Physics.Linecast(watch, middle + (watch - middle).normalized * 2.5f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (side == first && ComicFilm.SomeoneNear(watch, 2.5f, person)) continue;

                    plan = new Plan { Person = person, Pass = pass, Along = along, Lands = ground.position, Tumble = way, WatchFrom = watch, WatchAt = middle };
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Plays the moment; when it ends the view is back at the rifle and time runs normally. He walks back to
        /// where he was by himself afterwards. Fire skips to the end.
        /// </summary>
        public static IEnumerator Play(BulletCam view, ShotLaunch shot, Plan plan)
        {
            var person = plan.Person;
            var body = person.GetComponent<CharacterModel>();
            var hat = body.Hat;
            float speed = ComicFilm.SpeedOf(shot);
            Vector3 start = shot.Projectile.transform.position;
            Vector3 home = person.transform.position;
            var bullet = ComicFilm.StandIn(shot, plan.Along);
            var camera = view.Camera.transform;
            view.TakeView();
            var library = SoundPlayer.Library;
            if (library != null) SoundPlayer.Play(library.bulletWhoosh, SoundCategory.Effects, volume: 0.7f, pitchJitter: 0.05f);

            // 1. Ride with the bullet to where it passes his head
            float length = Vector3.Distance(start, plan.Pass);
            float left = ComicFilm.SkipRide ? 0.8f : length;
            bool skipped = false;
            for (float t = 0f; t < ComicFilm.RideSeconds && left > 0.8f && !skipped; t += Time.unscaledDeltaTime)
            {
                left = ComicFilm.Ride(length, t, speed);
                ComicFilm.Place(bullet.transform, camera, plan.Pass, plan.Along, left);
                yield return null;
                skipped = ComicFilm.FirePressed;
            }

            if (!skipped && hat != null)
            {
                // 2. From the side: off comes the hat. It sails away turning over and over, lands, and tumbles a little further
                Quaternion look = Quaternion.LookRotation(plan.WatchAt - plan.WatchFrom);
                // The hat's own origin is down by his feet: it rides on a carrier at its middle, so it turns about itself
                var carrier = new GameObject("Loose Hat").transform;
                carrier.SetPositionAndRotation(body.HatCentre, hat.rotation);
                Vector3 from = carrier.position;
                Quaternion upright = carrier.rotation;
                Vector3 down = plan.Lands + Vector3.up * 0.08f, rests = down + plan.Tumble * 0.7f;
                body.LetGoOfHat(true);
                hat.SetParent(carrier, true);
                person.StopToLookAt(rests, 60f); // until CarryOn at the very end
                if (library != null) SoundPlayer.Play(library.pigeonFlutter, SoundCategory.Effects, volume: 0.35f, pitchJitter: 0.1f); // a flap of cloth
                float slow = Time.timeScale;
                bool fetching = false;
                const float flight = 1.3f, tumble = 0.7f;
                for (float t = 0f; t < flight + tumble && !skipped; t += Time.unscaledDeltaTime)
                {
                    Time.timeScale = Mathf.Lerp(slow, 1f, Mathf.SmoothStep(0f, 1f, t / 0.45f));
                    if (bullet != null)
                    {
                        bullet.transform.position += plan.Along * (30f * Time.unscaledDeltaTime);
                        if (t > 0.3f) { Object.Destroy(bullet); bullet = null; }
                    }
                    if (t < flight)
                    {
                        float p = t / flight;
                        carrier.position = Vector3.Lerp(from, down, p) + Vector3.up * (Mathf.Sin(p * Mathf.PI) * 0.9f);
                        carrier.rotation = Quaternion.AngleAxis(p * 720f, Vector3.Cross(Vector3.up, plan.Tumble)) * upright;
                    }
                    else
                    {
                        float q = (t - flight) / tumble;
                        carrier.position = Vector3.Lerp(down, rests, Mathf.Sin(q * Mathf.PI * 0.5f))
                                           + Vector3.up * (Mathf.Abs(Mathf.Sin(q * Mathf.PI * 2f)) * 0.18f * (1f - q));
                        carrier.rotation = Quaternion.AngleAxis(q * 360f, Vector3.Cross(Vector3.up, plan.Tumble)) * upright;
                    }
                    // He stares after it for a moment, then he's off
                    if (!fetching && t > 0.8f) fetching = person.HurryTo(rests - plan.Tumble * 0.55f, FetchSpeed);
                    camera.SetPositionAndRotation(plan.WatchFrom, look);
                    yield return null;
                    skipped = ComicFilm.FirePressed;
                }
                carrier.SetPositionAndRotation(rests, upright);
                Time.timeScale = 1f;

                // 3. He gets to it, bends for it, and puts it back where it belongs
                if (!fetching) person.HurryTo(rests - plan.Tumble * 0.55f, FetchSpeed);
                for (float t = 0f; t < 5f && !person.ErrandDone && !skipped; t += Time.unscaledDeltaTime)
                {
                    camera.SetPositionAndRotation(plan.WatchFrom, look);
                    yield return null;
                    skipped = ComicFilm.FirePressed;
                }
                for (float t = 0f; t < 0.5f && !skipped; t += Time.unscaledDeltaTime)
                {
                    body.Stoop = t / 0.5f;
                    camera.SetPositionAndRotation(plan.WatchFrom, look);
                    yield return null;
                    skipped = ComicFilm.FirePressed;
                }
                PutBack(person, body, hat);
                for (float t = 0f; t < 0.6f && !skipped; t += Time.unscaledDeltaTime)
                {
                    body.Stoop = 1f - t / 0.6f;
                    camera.SetPositionAndRotation(plan.WatchFrom, look);
                    yield return null;
                    skipped = ComicFilm.FirePressed;
                }
                body.Stoop = 0f;
                if (!skipped) yield return ComicFilm.Hold(0.7f, camera, plan.WatchFrom, look);
            }

            if (bullet != null) Object.Destroy(bullet);
            if (hat != null) PutBack(person, body, hat);
            body.Stoop = 0f;
            view.GiveViewBack();
            person.StartCoroutine(WalkBack(person, home));
        }

        static void PutBack(NpcBrain person, CharacterModel body, Transform hat)
        {
            var carrier = hat.parent;
            if (carrier != person.transform)
            {
                hat.SetParent(person.transform, true);
                if (carrier != null) Object.Destroy(carrier.gameObject);
            }
            body.LetGoOfHat(false);
        }

        /// <summary>Back to where he stood (so a wait he was in the middle of goes on in its place), then on with his day.</summary>
        static IEnumerator WalkBack(NpcBrain person, Vector3 home)
        {
            if (person.HurryTo(home, person.WalkSpeed))
                for (float t = 0f; t < 12f && !person.ErrandDone; t += Time.deltaTime)
                    yield return null;
            person.CarryOn();
        }
    }
}
