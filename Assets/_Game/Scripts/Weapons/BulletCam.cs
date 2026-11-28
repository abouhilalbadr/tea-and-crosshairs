using System.Collections;
using System.Collections.Generic;
using SniperGame.Audio;
using SniperGame.Combat;
using SniperGame.Core;
using SniperGame.Input;
using SniperGame.Player;
using UnityEngine;

namespace SniperGame.Weapons
{
    /// <summary>
    /// On a kill shot over 150 m, rides along with the bullet in slow motion, then watches the target fall
    /// and returns to the scope. Press Fire to skip. Switch it off with "Bullet Cam" on the ControlSettings asset.
    /// Whether the shot will kill is predicted a frame after it's fired, by flying a copy instantly against
    /// where everyone near the line of fire will be (so leading a walker counts).
    ///
    /// The ride: the camera sits just behind and beside the bullet and slowly circles it, with a whoosh of air.
    /// Slow motion eases in, is picked so every ride lasts about the same (short shots slow down more than very
    /// long ones), and slows further in the last metres before the hit. Then time eases back to normal while
    /// the camera watches the person collapse from a few metres away.
    /// </summary>
    public class BulletCam : MonoBehaviour
    {
        [SerializeField] RifleController rifle;
        [SerializeField] AimController aim;
        [SerializeField] Camera mainCamera;
        [SerializeField] Camera bulletCamera;
        [Tooltip("The HUD canvas, hidden while the bullet-cam plays.")]
        [SerializeField] Canvas hud;
        [SerializeField] ControlSettings settings;

        [SerializeField] float minDistance = 150f;

        [Header("Moving targets")]
        [Tooltip("People this far (m) from the line of fire are followed while the prediction flies (the drop at 800 m and a car's travel both fit).")]
        [SerializeField] float nearLine = 25f;
        [Tooltip("Slower than this (m/s) counts as standing still.")]
        [SerializeField] float stillSpeed = 0.05f;

        [Header("Ride")]
        [Tooltip("Real seconds the ride with the bullet should last, whatever the distance.")]
        [SerializeField] float rideSeconds = 1.6f;
        [Tooltip("The slowest and fastest slow motion allowed (time scale) while riding.")]
        [SerializeField] Vector2 slowMotionRange = new Vector2(0.1f, 0.5f);
        [Tooltip("Real seconds for the slow motion to settle in after the shot.")]
        [SerializeField] float easeInSeconds = 0.15f;
        [Tooltip("In the last metres before the hit, slow down further, to this fraction of the ride's speed.")]
        [SerializeField] float arrivalDistance = 8f;
        [SerializeField, Range(0.1f, 1f)] float arrivalSlowdown = 0.5f;
        [Tooltip("Camera position relative to the bullet: right, up, back (metres).")]
        [SerializeField] Vector3 cameraOffset = new Vector3(0.07f, 0.035f, -0.32f);
        [Tooltip("How fast the camera circles the bullet (degrees per real second).")]
        [SerializeField] float orbitSpeed = 22f;

        [Header("Watching the fall")]
        [Tooltip("Real seconds to watch after the hit (the collapse takes about one).")]
        [SerializeField] float watchSeconds = 1.5f;
        [Tooltip("Real seconds for time to ease back to normal speed after the hit.")]
        [SerializeField] float easeOutSeconds = 0.3f;

        public bool IsPlaying { get; private set; }

        /// <summary>
        /// Asked about every shot that is about to hit a person (which part, and where), before the bullet-cam
        /// decides anything: return true to take the shot over, and the bullet-cam stays out of it. The comic
        /// moments use this.
        /// </summary>
        public System.Func<ShotLaunch, Hitbox, Vector3, bool> Interrupt;

        /// <summary>
        /// Told about every shot that is not going to hit a person: whether it lands at all, and where (the comic
        /// moments use this for a near miss). Only asked while <see cref="Interrupt"/> is set.
        /// </summary>
        public System.Action<ShotLaunch, bool, Vector3> Missing;

        /// <summary>The camera that films the ride (whoever borrows the view with TakeView moves it).</summary>
        public Camera Camera => bulletCamera;

        bool RideWanted => settings == null || settings.bulletCam;

        void Awake() => settings = SettingsStore.Resolve(settings); // the player's saved copy

        void OnEnable() => rifle.Fired += OnFired;
        void OnDisable()
        {
            rifle.Fired -= OnFired;
            if (IsPlaying) Restore();
        }

        void OnFired(ShotLaunch shot)
        {
            if (IsPlaying || (!RideWanted && Interrupt == null)) return;
            StartCoroutine(PredictThenPlay(shot));
        }

        /// <summary>
        /// Notes where everyone near the line of fire stands, looks again one frame later to see how fast each
        /// is going (walking, on a rail or in a car, all the same), then flies the shot against where they'll be.
        /// A shot led in front of a walker plays the ride too, not just one at someone standing still.
        /// </summary>
        IEnumerator PredictThenPlay(ShotLaunch shot)
        {
            var nearby = PeopleNear(shot);
            float firedAt = Time.time;
            yield return null;
            if (IsPlaying || !shot.Projectile.InFlight) yield break;

            float elapsed = Time.time - firedAt;
            var movers = new List<MovingBody>();
            foreach (var (health, from) in nearby)
            {
                if (health == null || health.IsDead || elapsed <= 0f) continue;
                Vector3 velocity = (health.transform.position - from) / elapsed;
                if (velocity.sqrMagnitude < stillSpeed * stillSpeed) continue; // standing still: checked where they are
                movers.Add(new MovingBody { Parts = health.GetComponentsInChildren<Collider>(), Velocity = velocity, SampleTime = elapsed });
            }

            if (!PredictHit(shot, movers, out Vector3 impact, out Hitbox hitbox, out bool lands))
            {
                if (Interrupt != null) Missing?.Invoke(shot, lands, impact);
                yield break;
            }
            if (Interrupt != null && Interrupt(shot, hitbox, impact)) yield break;

            bool kill = hitbox.Health.WouldKill(rifle.Ballistics.DamageFor(hitbox.Region));
            if (RideWanted && kill && Vector3.Distance(shot.Origin, impact) >= minDistance)
                yield return PlayRoutine(shot, impact, hitbox.Health.transform);
        }

        /// <summary>Everyone standing within <see cref="nearLine"/> of the shot's line, and where they are now.</summary>
        List<(Health health, Vector3 position)> PeopleNear(ShotLaunch shot)
        {
            var near = new List<(Health, Vector3)>();
            Vector3 direction = shot.Velocity.normalized;
            foreach (var health in FindObjectsByType<Health>(FindObjectsSortMode.None))
            {
                if (health.IsDead) continue;
                Vector3 toThem = health.transform.position - shot.Origin;
                float along = Vector3.Dot(toThem, direction);
                if (along > 0f && (toThem - direction * along).magnitude <= nearLine)
                    near.Add((health, health.transform.position));
            }
            return near;
        }

        /// <summary>Flies the shot at once against where everyone will be: true when it will hit a person (which part, and where).</summary>
        bool PredictHit(ShotLaunch shot, IReadOnlyList<MovingBody> movers, out Vector3 impact, out Hitbox hitbox, out bool lands)
        {
            impact = default;
            hitbox = null;
            var start = new BulletState { Position = shot.Origin, Velocity = shot.Velocity };
            lands = BallisticsMath.TraceMoving(start, rifle.Ballistics, Time.fixedDeltaTime, rifle.HitLayers, movers, out RaycastHit hit, out Vector3 travel);
            if (!lands) return false;

            impact = hit.point;
            if (!hit.collider.TryGetComponent(out hitbox) || hitbox.Health == null) return false;
            // Same rule as the real bullet: through an arm into the chest counts as the chest (checked where they stand now)
            hitbox = Projectile.ThroughLimb(hitbox, hit.point - travel, (hit.point - shot.Origin).normalized);
            return true;
        }

        /// <summary>
        /// Hands the screen to the bullet camera: no aiming or firing, no HUD. The ride does this itself; anyone
        /// else who borrows the view (a comic moment's little film) gives it back with <see cref="GiveViewBack"/>.
        /// </summary>
        public void TakeView()
        {
            IsPlaying = true;
            aim.Locked = true; // no aiming or firing; also lowers the scope
            hud.enabled = false;
            bulletCamera.enabled = true;
            mainCamera.enabled = false;
        }

        /// <summary>Back to the rifle at normal speed, after <see cref="TakeView"/>.</summary>
        public void GiveViewBack() => Restore();

        IEnumerator PlayRoutine(ShotLaunch shot, Vector3 impact, Transform victim)
        {
            TakeView();

            var bullet = shot.Projectile;
            float distance = Vector3.Distance(shot.Origin, impact);
            // Slow enough that the flight (at roughly the muzzle speed) fills the ride
            float flightSeconds = distance / Mathf.Max(1f, shot.Velocity.magnitude * 0.9f);
            float ride = Mathf.Clamp(flightSeconds / rideSeconds, slowMotionRange.x, slowMotionRange.y);
            float start = Mathf.Max(ride, slowMotionRange.y * 0.8f); // eases down from here
            // From just behind the bullet its wake would run straight past the lens like a white plank: hide it
            // for the ride (the whoosh gives the speed) and put it back after
            if (bullet.Trail != null) bullet.Trail.enabled = false;
            var library = SoundPlayer.Library;
            if (library != null) SoundPlayer.Play(library.bulletWhoosh, SoundCategory.Effects, volume: 0.7f, pitchJitter: 0.05f);

            Vector3 lastDirection = bullet.Velocity.normalized;
            float realTime = 0f;
            bool skipped = false;

            // 1. Ride along beside the bullet until it lands
            while (bullet.InFlight && !skipped)
            {
                realTime += Time.unscaledDeltaTime;
                float settle = Mathf.SmoothStep(0f, 1f, realTime / easeInSeconds);
                float left = Vector3.Distance(bullet.transform.position, impact);
                float arrive = Mathf.Lerp(arrivalSlowdown, 1f, Mathf.Clamp01(left / arrivalDistance));
                Time.timeScale = Mathf.Lerp(start, ride, settle) * arrive;

                lastDirection = bullet.Velocity.normalized;
                Quaternion look = Quaternion.LookRotation(lastDirection);
                Quaternion orbit = Quaternion.AngleAxis(realTime * orbitSpeed, Vector3.forward);
                bulletCamera.transform.SetPositionAndRotation(bullet.transform.position + look * (orbit * cameraOffset), look);
                yield return null;
                skipped = FirePressed();
            }
            if (bullet.Trail != null) bullet.Trail.enabled = true;

            // 2. Watch the fall from a few metres off, on the shooter's side, while time eases back to normal
            if (!skipped)
            {
                Vector3 flat = Vector3.ProjectOnPlane(lastDirection, Vector3.up).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, flat);
                Vector3 feet = victim != null ? victim.position : impact - Vector3.up;
                Vector3 eye = feet - flat * 4.2f + side * 1.8f + Vector3.up * 1.5f;
                Vector3 target = feet + Vector3.up * 0.6f;
                bulletCamera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));

                float from = Time.timeScale;
                for (float t = 0f; t < watchSeconds && !FirePressed(); t += Time.unscaledDeltaTime)
                {
                    Time.timeScale = Mathf.Lerp(from, 1f, Mathf.SmoothStep(0f, 1f, t / easeOutSeconds));
                    yield return null;
                }
            }

            Restore();
        }

        static bool FirePressed() => GameServices.PlayerInput != null && GameServices.PlayerInput.FirePressed;

        void Restore()
        {
            Time.timeScale = 1f;
            mainCamera.enabled = true;
            bulletCamera.enabled = false;
            hud.enabled = true;
            aim.Locked = false;
            IsPlaying = false;
        }
    }
}
