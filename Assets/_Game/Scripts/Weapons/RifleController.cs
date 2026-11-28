using System;
using SniperGame.Core;
using SniperGame.Player;
using UnityEngine;

namespace SniperGame.Weapons
{
    /// <summary>
    /// The bolt-action rifle: 5 rounds in the magazine plus 10 spare, a 1.2 s bolt cycle after
    /// each shot and a 3 s reload. It only fires while the scope is up (so clicking to grab
    /// the mouse never fires by accident) and never while the binoculars are up.
    /// Pressing Fire with an empty magazine starts a reload.
    /// </summary>
    public class RifleController : MonoBehaviour
    {
        [SerializeField] Camera viewCamera;
        [SerializeField] AimController aim;
        [SerializeField] ScopeController scope;
        [SerializeField] BinocularsController binoculars;
        [SerializeField] WeaponSway sway;
        [SerializeField] ProjectilePool pool;
        [SerializeField] BallisticsProfile ballistics;
        [Tooltip("What bullets can hit. Leave on Everything unless a layer should be see-through for bullets.")]
        [SerializeField] LayerMask hitLayers = ~0;

        [Header("Ammo")]
        [SerializeField] int magazineSize = 5;
        [SerializeField] int startingSpare = 10;
        [SerializeField] float boltSeconds = 1.2f;
        [SerializeField] float reloadSeconds = 3f;
        [Tooltip("Practice mode: spare rounds never run out (the test range uses this).")]
        [SerializeField] bool endlessSpare;

        float boltTimer;
        float reloadTimer;

        public int InMagazine { get; private set; }
        public int Spare { get; private set; }
        public int MagazineSize => magazineSize;
        public bool EndlessSpare => endlessSpare;
        public bool IsCyclingBolt => boltTimer > 0f;
        public bool IsReloading => reloadTimer > 0f;

        /// <summary>How far through the reload we are: 0 at the start, 1 when it's done (0 when not reloading).</summary>
        public float Reload01 => IsReloading ? 1f - reloadTimer / reloadSeconds : 0f;

        /// <summary>How many rounds will be in the magazine once the reload finishes.</summary>
        public int RoundsAfterReload
        {
            get
            {
                int needed = magazineSize - InMagazine;
                return InMagazine + (endlessSpare ? needed : Mathf.Min(needed, Spare));
            }
        }
        public BallisticsProfile Ballistics => ballistics;
        public int HitLayers => hitLayers;

        /// <summary>Raised the moment a bullet leaves the barrel.</summary>
        public event Action<ShotLaunch> Fired;

        /// <summary>Raised for every shot by any rifle, with the muzzle position (NPCs "hear" it at the speed of sound).</summary>
        public static event Action<Vector3> AnyShotFired;

        /// <summary>Raised whenever the round counts or the bolt/reload state change.</summary>
        public event Action AmmoChanged;

        /// <summary>Raised when a reload begins (for the reload sound).</summary>
        public event Action ReloadStarted;

        void Awake()
        {
            if (viewCamera == null) viewCamera = Camera.main;
            InMagazine = magazineSize;
            Spare = startingSpare;
        }

        void Update()
        {
            TickTimers(Time.deltaTime);

            var input = GameServices.PlayerInput;
            if (input == null || aim.Locked) return;

            bool rifleUp = scope.IsScoped && (binoculars == null || !binoculars.IsActive);

            if (input.ReloadPressed)
                StartReload();
            else if (input.FirePressed && rifleUp)
            {
                if (InMagazine == 0) StartReload();
                else if (!IsCyclingBolt && !IsReloading) Fire();
            }
        }

        void TickTimers(float dt)
        {
            if (boltTimer > 0f)
            {
                boltTimer -= dt;
                if (boltTimer <= 0f) AmmoChanged?.Invoke();
            }

            if (reloadTimer > 0f)
            {
                reloadTimer -= dt;
                if (reloadTimer <= 0f) FinishReload();
            }
        }

        void Fire()
        {
            // The barrel points very slightly up so the bullet falls back onto the crosshair at the zero distance.
            // Worked out on every shot (it's cheap), so Inspector tweaks to the profile apply straight away.
            float zeroElevation = BallisticsMath.ZeroElevation(ballistics);

            Transform eye = viewCamera.transform;
            Vector3 direction = Quaternion.AngleAxis(-zeroElevation, eye.right) * eye.forward;
            Vector3 velocity = direction * ballistics.muzzleSpeed;

            var bullet = pool.Get();
            bullet.Launch(eye.position, velocity, ballistics, hitLayers, pool.Return);

            InMagazine--;
            boltTimer = boltSeconds;
            GameServices.Haptics.PlayFireKick();
            if (sway != null) sway.Kick();

            Fired?.Invoke(new ShotLaunch { Projectile = bullet, Origin = eye.position, Velocity = velocity });
            AnyShotFired?.Invoke(eye.position);
            AmmoChanged?.Invoke();
        }

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => AnyShotFired = null;

        /// <summary>A full magazine and the starting spares again (Mara restocks you between training phases).</summary>
        public void Restock()
        {
            InMagazine = magazineSize;
            Spare = startingSpare;
            reloadTimer = 0f;
            AmmoChanged?.Invoke();
        }

        /// <summary>One round back, as if the last shot had never been fired (a comic moment that spoiled it gives it back).</summary>
        public void GiveBackRound()
        {
            if (InMagazine < magazineSize) InMagazine++;
            else Spare++;
            AmmoChanged?.Invoke();
        }

        void StartReload()
        {
            bool haveSpare = endlessSpare || Spare > 0;
            if (IsReloading || InMagazine == magazineSize || !haveSpare) return;
            reloadTimer = reloadSeconds;
            boltTimer = 0f;
            ReloadStarted?.Invoke();
            AmmoChanged?.Invoke();
        }

        void FinishReload()
        {
            int taken = RoundsAfterReload - InMagazine;
            if (!endlessSpare) Spare -= taken;
            InMagazine += taken;
            AmmoChanged?.Invoke();
        }
    }
}
