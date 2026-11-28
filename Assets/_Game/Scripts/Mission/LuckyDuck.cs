using System.Collections;
using SniperGame.Audio;
using SniperGame.Combat;
using SniperGame.NPC;
using SniperGame.Weapons;
using UnityEngine;

namespace SniperGame.Mission
{
    /// <summary>
    /// The lucky duck comic moment: at the last instant the target spots a coin on the pavement and bends down
    /// for it, and the shot that was going to hit him goes over his back. The view rides with the bullet while
    /// he stops, looks down and bends; then, from the side, the bullet whistles over him, he straightens up,
    /// admires his coin and walks on, none the wiser.
    ///
    /// As with the pigeon the real bullet is gone from the first frame and a copy is flown by hand, so nothing
    /// can be hit. His bending is tied to how far the bullet still has to go, so he is always down in time.
    /// </summary>
    public static class LuckyDuck
    {
        const string CoinPath = "Comic/Coin";

        /// <summary>The shot must be at least this high on him (m above his feet), or it wouldn't clear a bent back.</summary>
        const float LowestShot = 0.8f;
        const float ShortestRide = 30f;
        /// <summary>He starts to bend with this much of the ride's time gone, and is right down by this much.</summary>
        const float BendFrom = 0.3f, BendBy = 0.72f;
        const float CoinAhead = 0.42f; // metres in front of his toes

        public struct Plan
        {
            public NpcBrain Person;
            /// <summary>Where the shot would have hit him, and the bullet's direction.</summary>
            public Vector3 Impact, Along;
            public Vector3 Coin, WatchFrom;
            /// <summary>What the bullet meets beyond him, if anything (for a puff of dust).</summary>
            public bool Lands;
            public Vector3 LandsAt, LandsNormal;
        }

        /// <summary>
        /// True when he can duck this shot: he is walking or standing about, the shot is high enough to go over a
        /// bent back, nobody stands behind him in the line of fire, and there is room beside him for the camera.
        /// </summary>
        public static bool TryPlan(Vector3 bullet, Vector3 impact, NpcBrain person, out Plan plan)
        {
            plan = default;
            if (person.State != NpcState.Patrol && person.State != NpcState.Idle) return false;
            if (person.GetComponent<CharacterModel>() == null) return false;
            Vector3 feet = person.transform.position;
            if (impact.y - feet.y < LowestShot) return false;

            Vector3 along = impact - bullet;
            float length = along.magnitude;
            if (length < ShortestRide) return false;
            along /= length;
            Vector3 flat = Vector3.ProjectOnPlane(along, Vector3.up).normalized;
            if (flat.sqrMagnitude < 0.5f) return false;
            Vector3 side = Vector3.Cross(Vector3.up, flat);

            // Beyond him the bullet must meet a wall or the ground, or nothing: never another person
            bool lands = false;
            RaycastHit nearest = default;
            foreach (var hit in Physics.RaycastAll(impact - along * 0.5f, along, 150f, GlassPane.SeeThroughMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(person.transform) || (lands && hit.distance >= nearest.distance)) continue;
                lands = true;
                nearest = hit;
            }
            if (lands && nearest.collider.GetComponentInParent<Health>() != null) return false;
            Vector3 landsAt = nearest.point, landsNormal = nearest.normal;

            float first = Random.value < 0.5f ? 1f : -1f;
            foreach (float way in new[] { first, -first })
            {
                Vector3 watch = feet + side * (way * 3.1f) - flat * 0.9f + Vector3.up * 0.95f;
                Vector3 lookAt = feet + Vector3.up * 0.8f;
                if (Physics.CheckSphere(watch, 0.3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (Physics.Linecast(watch, lookAt + (watch - lookAt).normalized * 0.6f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (way == first && ComicFilm.SomeoneNear(watch, 2.5f, person)) continue; // the other side may be emptier

                plan = new Plan
                {
                    Person = person, Impact = impact, Along = along,
                    Coin = feet + person.transform.forward * CoinAhead + Vector3.up * 0.012f,
                    WatchFrom = watch, Lands = lands, LandsAt = landsAt, LandsNormal = landsNormal
                };
                return true;
            }
            return false;
        }

        /// <summary>
        /// Plays the moment; when it ends the view is back at the rifle, time runs normally and he is on his way
        /// again. Fire skips to the end.
        /// </summary>
        public static IEnumerator Play(BulletCam view, ShotLaunch shot, Plan plan)
        {
            var person = plan.Person;
            var body = person.GetComponent<CharacterModel>();
            float speed = ComicFilm.SpeedOf(shot);
            Vector3 start = shot.Projectile.transform.position;
            var bullet = ComicFilm.StandIn(shot, plan.Along);
            var camera = view.Camera.transform;

            var coinPrefab = Resources.Load<GameObject>(CoinPath);
            var coin = coinPrefab != null ? Object.Instantiate(coinPrefab, plan.Coin, Quaternion.identity) : null;
            person.StopToLookAt(plan.Coin, 60f); // until CarryOn below

            view.TakeView();
            var library = SoundPlayer.Library;
            if (library != null) SoundPlayer.Play(library.bulletWhoosh, SoundCategory.Effects, volume: 0.7f, pitchJitter: 0.05f);

            // 1. Ride with the bullet towards him: he has stopped, looks down, and bends for the coin
            float length = Vector3.Distance(start, plan.Impact);
            float left = ComicFilm.SkipRide ? 1.2f : length;
            bool skipped = false;
            for (float t = 0f; t < ComicFilm.RideSeconds && left > 1.2f && !skipped; t += Time.unscaledDeltaTime)
            {
                left = ComicFilm.Ride(length, t, speed);
                ComicFilm.Place(bullet.transform, camera, plan.Impact, plan.Along, left);
                body.Stoop = Mathf.InverseLerp(BendFrom, BendBy, t / ComicFilm.RideSeconds);
                yield return null;
                skipped = ComicFilm.FirePressed;
            }

            if (!skipped)
            {
                // 2. From the side: the bullet goes over his back and on its way, as time picks up again
                body.Stoop = 1f;
                foreach (var trail in bullet.GetComponentsInChildren<TrailRenderer>()) { trail.Clear(); trail.enabled = true; }
                float slow = Time.timeScale;
                Vector3 lookAt = person.transform.position + Vector3.up * 0.8f;
                Quaternion look = Quaternion.LookRotation(lookAt - plan.WatchFrom);
                bool puffed = false;
                const float passSeconds = 0.9f;
                for (float t = 0f; t < passSeconds && !skipped; t += Time.unscaledDeltaTime)
                {
                    float p = t / passSeconds;
                    bullet.transform.position = plan.Impact + plan.Along * (-left + 9f * p * p);
                    Time.timeScale = Mathf.Lerp(slow, 1f, Mathf.SmoothStep(0f, 1f, p));
                    camera.SetPositionAndRotation(plan.WatchFrom, look);
                    if (!puffed && p > 0.6f) { puffed = true; Puff(plan); }
                    yield return null;
                    skipped = ComicFilm.FirePressed;
                }
                Object.Destroy(bullet);
                bullet = null;
                Time.timeScale = 1f;

                // 3. Up he comes with his find, has a good look at it, and goes on his way
                yield return ComicFilm.Hold(0.35f, camera, plan.WatchFrom, look);
                if (coin != null && body.RightHand != null)
                {
                    coin.transform.position = body.RightHand.position; // in his fist from here on
                    coin.transform.SetParent(body.RightHand, true);
                }
                body.AdmiringFind = true;
                for (float t = 0f; t < 0.8f && !ComicFilm.FirePressed; t += Time.unscaledDeltaTime)
                {
                    body.Stoop = 1f - t / 0.8f;
                    camera.SetPositionAndRotation(plan.WatchFrom, look);
                    yield return null;
                }
                body.Stoop = 0f;
                yield return ComicFilm.Hold(1.5f, camera, plan.WatchFrom, look);
            }

            if (bullet != null) Object.Destroy(bullet);
            if (coin != null) Object.Destroy(coin);
            body.Stoop = 0f;
            body.AdmiringFind = false;
            person.CarryOn();
            view.GiveViewBack();
        }

        static void Puff(Plan plan)
        {
            var effects = Object.FindFirstObjectByType<ImpactEffects>();
            if (plan.Lands && effects != null) effects.Puff(plan.LandsAt, plan.LandsNormal, plan.Along);
        }
    }
}
