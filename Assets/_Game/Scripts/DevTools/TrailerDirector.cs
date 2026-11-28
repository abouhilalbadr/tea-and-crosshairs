using System;
using System.Collections;
using System.Linq;
using SniperGame.Core;
using SniperGame.Input;
using SniperGame.Mission;
using SniperGame.NPC;
using SniperGame.Player;
using SniperGame.UI;
using SniperGame.Weapons;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SniperGame.DevTools
{
    /// <summary>
    /// VIDEO ONLY (7h): plays the approved trailer script (Branding/Video/trailer-script.md, v2) inside the real game
    /// while the editor's Recorder films it: the teacup on the ledge, street-level cuts among the people of each place
    /// on the beat of the music, the crosshair over faces in three places, the calm, the shot and a slower bullet cam,
    /// the street running for cover, the journal page, the teacup again and the logo. Or, with <see cref="gameplay"/>,
    /// one whole contract uncut. Timing counts frames (60 a second), so it matches the video exactly however slowly
    /// the editor renders. Added by Editor/VideoRecording; does nothing on its own and never in a game.
    /// </summary>
    public class TrailerDirector : MonoBehaviour
    {
        const int Fps = 60;

        [HideInInspector] public TMP_FontAsset titleFont;
        [HideInInspector] public Texture2D logo;
        [HideInInspector] public AudioClip music;
        [Tooltip("The voice-over lines in order (Branding/Video/voiceover-script.md); the trailer plays without them if empty.")]
        [HideInInspector] public AudioClip[] voice;

        AudioSource voiceSource;
        float musicLevel; // what the script wants the music at; it dips under the voice (see LateUpdate)
        float duck = 1f;
        const float Ducked = 0.2f; // the music's share while a line is spoken
        const float PlaceDucked = 0.35f; // and the place's own sounds' (chatter, gulls, rain)
        readonly System.Collections.Generic.Dictionary<AudioSource, float> placeVolumes = new System.Collections.Generic.Dictionary<AudioSource, float>();

        /// <summary>Speaks line <paramref name="index"/> after <paramref name="delay"/> seconds.</summary>
        IEnumerator Say(int index, float delay)
        {
            yield return Seconds(delay);
            if (voice != null && index < voice.Length && voice[index] != null) voiceSource.PlayOneShot(voice[index]);
        }

        void LateUpdate()
        {
            if (musicSource == null) return;
            // Per frame, not per second: the recording runs at a fixed 60 frames however slowly it renders
            float target = voiceSource != null && voiceSource.isPlaying ? Ducked : 1f;
            duck = Mathf.MoveTowards(duck, target, 1f / (0.3f * Fps));
            musicSource.volume = musicLevel * duck;

            // The place's own sounds dip with it (how far along the dip we are, 0..1), back to their own level after
            float depth = (1f - duck) / (1f - Ducked);
            if (depth <= 0f && placeVolumes.Count == 0) return;
            foreach (var source in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            {
                if (source == musicSource || source == voiceSource) continue;
                if (!placeVolumes.TryGetValue(source, out float own)) placeVolumes[source] = own = source.volume;
                source.volume = own * Mathf.Lerp(1f, PlaceDucked, depth);
            }
            if (depth <= 0f) placeVolumes.Clear(); // all back to normal: forget them (a new place has its own)
        }

        /// <summary>Raised when the last frame of the script has played.</summary>
        public event Action Finished;

        static readonly Color Cream = new Color32(0xFF, 0xF6, 0xE8, 0xFF);
        static readonly Color Cocoa = new Color32(0x4A, 0x33, 0x26, 0xFF);

        Camera droneCamera;
        AudioSource musicSource;
        Canvas overlay;
        CanvasGroup captionGroup, logoGroup;
        TMP_Text caption, captionShadow;
        RawImage hold;
        RenderTexture holdPicture;
        bool shownAShot;
        Hands hands;

        /// <summary>The player's hands, played by the script: scope up or down, zoom, hold breath, one shot.</summary>
        class Hands : IPlayerInput
        {
            public bool Scoping, HoldBreath, Fire;
            public Vector2 ReadLookDegrees(in AimContext context, float deltaTime) => Vector2.zero;
            public bool IsScoping => Scoping;
            public bool FirePressed { get { bool f = Fire; Fire = false; return f; } }
            public bool HoldBreathHeld => HoldBreath;
            public int ZoomStep => 0;
            public bool ReloadPressed => false;
            public bool BinocularsPressed => false;
            public int ChangePositionStep => 0;
            public bool PausePressed => false;
            public ControlDevice ActiveDevice => ControlDevice.KeyboardMouse;
            public void SetGameplayEnabled(bool enabled) { }
        }

        /// <summary>One beat of the music (First Light Particles, about 94 a minute): the cuts land on these.</summary>
        const float Beat = 0.64f;

        /// <summary>The teacup on the rooftop ledge in Level 1 (the RooftopLedge model's Cup), and the street beyond.</summary>
        static readonly Vector3 Teacup = new Vector3(0.90f, 19.04f, -2.24f);
        static readonly Vector3 DownTheStreet = new Vector3(0f, 9f, 140f);

        Volume focusVolume;
        DepthOfField focus;
        Vector3 shotAt; // where Brandt stood for the shot

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            hands = new Hands();
            BuildOverlay();
            BuildFocus();
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.clip = music;
            musicLevel = Loud;
            musicSource.ignoreListenerPause = true;
            voiceSource = gameObject.AddComponent<AudioSource>();
            voiceSource.ignoreListenerPause = true;
            if (gameplay)
            {
                yield return Gameplay();
                Finished?.Invoke();
                yield break;
            }
            // Each place opens with its dossier card; the trailer only decides two frames later whether it wants it,
            // so hide the menus as the place loads, before its first frame is drawn (they flashed up for 30 ms)
            SceneManager.sceneLoaded += HideMenusOnLoad;

            yield return ColdOpen();
            yield return TownIsAlive();
            yield return OneOfThem();
            yield return TheCalmAndTheShot();
            yield return After();
            yield return TheEnd();
            Finished?.Invoke();
        }

        const float Loud = 0.6f;

        // ---------- The trailer (v2, approved 30 Oct 2026; Branding/Video/trailer-script.md) ----------

        IEnumerator ColdOpen() // 0:00–0:04: the teacup on the ledge, rising to the golden street
        {
            yield return Load("L01_RooftopTraining", gameUi: false);
            musicSource.Play();
            StartCoroutine(Say(0, 0.5f)); // "Pour a cup. Take your time."
            Vector3 low = Teacup + new Vector3(-0.06f, 0.05f, -0.42f), high = new Vector3(0.5f, 20.6f, -3.4f);
            focusVolume.weight = 1f;
            yield return Drone(6 * Beat, t =>
            {
                float rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.25f) / 0.75f));
                Vector3 p = Vector3.Lerp(low, high, rise);
                Vector3 look = Vector3.Lerp(Teacup, DownTheStreet, rise);
                focus.focusDistance.value = Mathf.Lerp(0.42f, 60f, rise * rise);
                return (p, Quaternion.LookRotation(look - p));
            }, 38f);
            focusVolume.weight = 0f;
        }

        IEnumerator TownIsAlive() // 0:04–0:18: eleven street-level cuts, two beats each
        {
            StartCoroutine(Caption("A quiet town.", 0.6f, 3.2f));
            StartCoroutine(Say(1, 0.7f));
            (string scene, int crowd)[] shots =
            {
                ("L02_MarketSquare", 0), ("L02_MarketSquare", 1), ("L03_HarborDocks", 0), ("L03_HarborDocks", 1),
                ("L06_RainDistrict", 0), ("L06_RainDistrict", 1), ("L07_EmbassyGala", 0), ("L07_EmbassyGala", 1),
                ("L05_MountainPass", 0), ("L08_TheDam", 0), ("L04_GrandHotel", 0)
            };
            string loaded = null;
            foreach (var (scene, crowd) in shots)
            {
                if (scene != loaded) { yield return Load(scene, gameUi: false); loaded = scene; }
                yield return StreetShot(2 * Beat, crowd, null);
            }
        }

        IEnumerator OneOfThem() // 0:18–0:29: the dossier, then the crosshair over faces in three places
        {
            yield return Load("L03_HarborDocks", gameUi: true, keepDossier: true);
            StartCoroutine(Caption("One name.", 0.1f, 1.6f, 0.9f)); // above the dossier card, not on it
            StartCoroutine(Say(2, 0.2f));
            yield return Seconds(2 * Beat);

            // The Gala: across the look-alike to the real Dealer
            yield return ScopeSlide("L07_EmbassyGala", 6 * Beat, 2, () =>
            {
                var twin = FindFirstObjectByType<Decoy>();
                var dealer = NpcBrain.All.FirstOrDefault(n => n.IsTarget && n.name.Contains("Dealer")) ?? NpcBrain.All.First(n => n.IsTarget);
                var twinBrain = twin != null ? twin.GetComponentInParent<NpcBrain>() : null;
                Vector3 twinAt = twinBrain != null ? BodyCentre(twinBrain) : twin != null ? twin.transform.position + Vector3.up * 1.3f : BodyCentre(dealer) + Vector3.right * 8f;
                return (twinAt, BodyCentre(dealer));
            });
            // The Rain District at night: from a passer-by to the target
            yield return ScopeSlide("L06_RainDistrict", 4 * Beat, 2, () =>
            {
                var target = NpcBrain.All.First(n => n.IsTarget);
                var passer = NpcBrain.All.Where(n => !n.IsTarget).OrderBy(n => (n.transform.position - target.transform.position).sqrMagnitude).FirstOrDefault();
                return (passer != null ? BodyCentre(passer) : BodyCentre(target) + Vector3.right * 6f, BodyCentre(target));
            });
            // The Dam, 800 m and a crosswind
            yield return ScopeSlide("L08_TheDam", 5 * Beat, 2, () =>
            {
                var target = NpcBrain.All.First(n => n.IsTarget);
                return (BodyCentre(target) + Vector3.right * 6f + Vector3.up * 2f, BodyCentre(target));
            });
            hands.Scoping = false;
        }

        IEnumerator TheCalmAndTheShot() // 0:29–0:43: the music goes, a breath, one shot
        {
            yield return Load("L03_HarborDocks", gameUi: true, scopeZoom: 2); // the cut lands with the scope already up
            var brandt = NpcBrain.All.First(n => n.IsTarget);
            Freeze(brandt, StillSpot(brandt)); // switching his brain off also takes him off NpcBrain.All: remember where he is
            shotAt = StillSpot(brandt);
            var aim = FindFirstObjectByType<AimController>();
            var sway = FindFirstObjectByType<WeaponSway>();
            SlowerBulletCam(FindFirstObjectByType<BulletCam>());
            hands.Scoping = true;
            SetZoom(FindFirstObjectByType<ScopeController>(), 2);
            Physics.SyncTransforms(); // he was just moved: his hit boxes catch up before anything is aimed at them
            Vector3 eye = sceneCamera.transform.position;
            Vector3 chest = BodyCentre(brandt);
            Vector3 from = chest + Vector3.up * 1.5f - Vector3.Cross(Vector3.up, (chest - eye).normalized) * 3f;
            StartCoroutine(Say(3, 2.4f)); // "Breathe in…" as the music falls away and the breath is held
            for (int f = 0, n = Frames(10 * Beat - ScopeSettle); f < n; f++)
            {
                float t = f / (float)n;
                chest = BodyCentre(brandt); // where he is now, every frame
                musicLevel = Mathf.Lerp(Loud, 0f, Mathf.Clamp01(t * 2.5f));
                hands.HoldBreath = t > 0.35f;
                SetSwayAmplitude(sway, Mathf.Lerp(0.6f, 0f, Mathf.Clamp01((t - 0.35f) * 3f)));
                LookAt(aim, eye, Vector3.Lerp(from, chest, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 1.6f))));
                yield return null;
            }
            musicSource.Pause();
            Physics.SyncTransforms();
            chest = BodyCentre(brandt);
            LookAt(aim, eye, HoldFor(FindFirstObjectByType<RifleController>().Ballistics, eye, chest));
            hands.Fire = true;
            StartCoroutine(Caption("One calm shot.", 5.2f, 2.2f));
            StartCoroutine(Say(4, 5.3f));
            yield return Seconds(8f);
            hands.Scoping = hands.HoldBreath = false;
        }

        IEnumerator After() // 0:43–0:49: people run for the doorways; the journal page
        {
            musicSource.time = 52f; // the track builds again here
            musicLevel = 0f;
            musicSource.UnPause();
            SetGameUi(false);
            UseDrone(true);
            StartCoroutine(FadeMusic(0f, Loud, 1.2f));
            yield return StreetShot(5 * Beat, 0, shotAt);
            SetGameUi(true);
            UseDrone(false);
            yield return Seconds(4 * Beat);
        }

        IEnumerator TheEnd() // 0:49–0:57: back to the teacup, then the logo
        {
            yield return Load("L01_RooftopTraining", gameUi: false);
            StartCoroutine(Say(5, 5 * Beat + 0.5f)); // "Tea and Crosshairs." as the logo appears
            Vector3 low = Teacup + new Vector3(0.05f, 0.06f, -0.4f), high = new Vector3(0.4f, 20.4f, -3.6f);
            focusVolume.weight = 1f;
            yield return Drone(5 * Beat, t =>
            {
                float settle = Mathf.SmoothStep(0f, 1f, t);
                Vector3 p = Vector3.Lerp(high, low, settle);
                Vector3 look = Vector3.Lerp(DownTheStreet, Teacup, settle);
                focus.focusDistance.value = Mathf.Lerp(60f, 0.4f, settle * settle);
                return (p, Quaternion.LookRotation(look - p));
            }, 38f);
            for (int f = 0, n = Frames(1.2f); f < n; f++) { logoGroup.alpha = f / (float)n; yield return null; }
            logoGroup.alpha = 1f;
            focusVolume.weight = 0f;
            yield return FadeMusic(Loud, 0f, 7 * Beat);
            musicSource.Stop();
        }

        // ---------- Trailer shots ----------

        /// <summary>
        /// A street-level cut: finds a group of people (the biggest one, or the next biggest well away from it, or
        /// the one round <paramref name="near"/>), stands the camera 8 m off at head height where nothing is in the
        /// way, and dollies past them while they go about their day. Places with nobody about get a low drone pass.
        /// </summary>
        IEnumerator StreetShot(float seconds, int which, Vector3? near)
        {
            var people = NpcBrain.All.Where(n => n != null && n.isActiveAndEnabled && n.IsActiveInTown).Select(n => n.transform.position).ToList();
            if (near.HasValue) people = people.Where(p => (p - near.Value).sqrMagnitude < 45f * 45f).ToList();
            if (people.Count == 0)
            {
                var (position, look, fov) = HeroPose(SceneManager.GetActiveScene().name);
                Vector3 low = Vector3.Lerp(position, look, 0.35f);
                low.y = Mathf.Max(look.y + 12f, low.y * 0.6f);
                yield return Drone(seconds, t => { Vector3 p = Vector3.Lerp(low, Vector3.Lerp(low, look, 0.2f), t); return (p, Quaternion.LookRotation(look - p)); }, fov);
                yield break;
            }

            var ranked = people.OrderByDescending(p => people.Count(q => (q - p).sqrMagnitude < 100f)).ToList();
            Vector3 centre = ranked[0];
            if (which == 1)
            {
                var far = ranked.Where(p => (p - ranked[0]).sqrMagnitude > 30f * 30f).ToList();
                centre = far.Count > 0 ? far[0] : ranked[Mathf.Min(4, ranked.Count - 1)];
            }
            var group = people.Where(q => (q - centre).sqrMagnitude < 100f).ToList();
            centre = group.Aggregate(Vector3.zero, (a, b) => a + b) / group.Count;
            Vector3 lookAt = centre + Vector3.up * 1.2f;

            // The first clear spot round them (turning from a different start for each cut)
            Vector3 camera = lookAt + new Vector3(8f, 0.8f, 0f), away = Vector3.right;
            for (int k = 0; k < 16; k++)
            {
                Vector3 dir = Quaternion.Euler(0f, which * 140f + 35f + k * 22.5f, 0f) * Vector3.forward;
                Vector3 spot = lookAt + dir * 8f + Vector3.up * 0.8f;
                if (Blocked(lookAt, spot) || Physics.CheckSphere(spot, 0.5f, ~0, QueryTriggerInteraction.Ignore)) continue;
                camera = spot;
                away = dir;
                break;
            }
            Vector3 side = Vector3.Cross(Vector3.up, away);
            Vector3 start = camera - side * 1.8f, end = camera + side * 1.8f - away * 1.2f;
            yield return Drone(seconds, t =>
            {
                Vector3 p = Vector3.Lerp(start, end, t);
                return (p, Quaternion.LookRotation(lookAt - p));
            }, 50f);
        }

        /// <summary>True if something solid (not a person) is between two points.</summary>
        static bool Blocked(Vector3 a, Vector3 b)
        {
            foreach (var hit in Physics.RaycastAll(a, (b - a).normalized, Vector3.Distance(a, b), ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponentInParent<NpcBrain>() == null) return true;
            return false;
        }

        /// <summary>The scope up in a place, the crosshair gliding from one person to another.</summary>
        IEnumerator ScopeSlide(string scene, float seconds, int zoom, Func<(Vector3 from, Vector3 to)> people)
        {
            yield return Load(scene, gameUi: true, scopeZoom: zoom); // the cut lands with the scope already up
            var aim = FindFirstObjectByType<AimController>();
            hands.HoldBreath = true;
            SetSwayAmplitude(FindFirstObjectByType<WeaponSway>(), 0.25f);
            Vector3 eye = sceneCamera.transform.position;
            for (int f = 0, n = Frames(seconds - ScopeSettle); f < n; f++) // the wait for the scope comes off it, on the beat
            {
                var (from, to) = people();
                LookAt(aim, eye, Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(f / (n * 0.8f)))));
                yield return null;
            }
        }

        /// <summary>For this one shot: the ride a little closer, slower and turning more, and a longer look at the fall.</summary>
        static void SlowerBulletCam(BulletCam cam)
        {
            if (cam == null) return;
            void Set(string field, object value) => typeof(BulletCam).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(cam, value);
            Set("rideSeconds", 2.6f);
            Set("cameraOffset", new Vector3(0.045f, 0.025f, -0.2f));
            Set("orbitSpeed", 34f);
            Set("watchSeconds", 2.6f);
            Set("easeOutSeconds", 1.1f);
        }

        IEnumerator FadeMusic(float from, float to, float seconds)
        {
            for (int f = 0, n = Frames(seconds); f <= n; f++)
            {
                musicLevel = Mathf.Lerp(from, to, f / (float)n);
                yield return null;
            }
        }

        /// <summary>A shallow depth of field for the teacup close-ups (off everywhere else).</summary>
        void BuildFocus()
        {
            var go = new GameObject("Trailer Focus");
            go.transform.SetParent(transform);
            focusVolume = go.AddComponent<Volume>();
            focusVolume.isGlobal = true;
            focusVolume.priority = 100f;
            focusVolume.weight = 0f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            focus = profile.Add<DepthOfField>(true);
            focus.mode.Override(DepthOfFieldMode.Bokeh);
            focus.focusDistance.Override(0.4f);
            focus.aperture.Override(2.2f);
            focus.focalLength.Override(55f);
            focusVolume.sharedProfile = profile;
        }

        // ---------- The gameplay video: one real contract, uncut, the game's own sound ----------

        /// <summary>Play the gameplay video instead of the trailer.</summary>
        [HideInInspector] public bool gameplay;

        IEnumerator Gameplay()
        {
            // The safehouse: the kettle on, a look at the town map
            yield return Seconds(1f);
            sceneCamera = Camera.main;
            GameServices.Register(hands);
            var menu = FindFirstObjectByType<SniperGame.Safehouse.SafehouseMenu>();
            var spots = FindObjectsByType<SniperGame.Safehouse.SafehouseHotspot>(FindObjectsSortMode.None);
            yield return Seconds(2f);
            var kettle = spots.FirstOrDefault(s => s.Kind == SniperGame.Safehouse.HotspotKind.Kettle);
            if (kettle != null) menu.Choose(kettle);
            yield return Seconds(4f);
            var map = spots.FirstOrDefault(s => s.Kind == SniperGame.Safehouse.HotspotKind.Map);
            if (map != null) menu.Choose(map);
            yield return Seconds(4f);
            SceneFlow.Load("L03_HarborDocks");
            while (SceneManager.GetActiveScene().name != "L03_HarborDocks") yield return null;
            yield return Seconds(1.2f);
            sceneCamera = Camera.main;
            GameServices.Register(hands);

            // The dossier, read properly
            yield return Seconds(7f);
            FindFirstObjectByType<DossierScreen>().Begin();
            yield return Seconds(1f);

            var aim = FindFirstObjectByType<AimController>();
            var scope = FindFirstObjectByType<ScopeController>();
            var brandt = NpcBrain.All.First(n => n.IsTarget);
            var agent = brandt.GetComponent<NavMeshAgent>();
            Vector3 eye = sceneCamera.transform.position;
            Vector3 look = eye + sceneCamera.transform.forward * 300f;

            // A look round the docks without the scope
            Vector3 toBrandt = BodyCentre(brandt);
            Vector3 side = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(toBrandt - eye, Vector3.up).normalized);
            Vector3 left = toBrandt - side * 90f, right = toBrandt + side * 70f;
            yield return Pan(aim, eye, look, left, 3.5f);
            yield return Pan(aim, eye, left, right, 5f);
            look = right;

            // Scope up at 4×, sweep back to the orange hard hat, then 8×
            hands.Scoping = true;
            SetZoom(scope, 0);
            yield return Seconds(0.8f);
            yield return Pan(aim, eye, look, BodyCentre(brandt), 6f);
            SetZoom(scope, 1);

            // Follow him until he stops by his crates (the patience part), at most two minutes
            Vector3 point = BodyCentre(brandt);
            int still = 0;
            for (int f = 0; f < Frames(120f) && still < Frames(1.2f); f++)
            {
                point = Vector3.Lerp(point, BodyCentre(brandt), 0.06f);
                LookAt(aim, eye, point);
                still = agent.velocity.magnitude < 0.05f ? still + 1 : 0;
                yield return null;
            }

            // 12×, a held breath, one shot
            SetZoom(scope, 2);
            for (int f = 0; f < Frames(1.5f); f++) { LookAt(aim, eye, BodyCentre(brandt)); yield return null; }
            hands.HoldBreath = true;
            var sway = FindFirstObjectByType<WeaponSway>();
            for (int f = 0, n = Frames(1.8f); f < n; f++)
            {
                SetSwayAmplitude(sway, 0f); // a steady hand for the camera (the real game would drift a touch)
                LookAt(aim, eye, BodyCentre(brandt));
                yield return null;
            }
            var profile = FindFirstObjectByType<RifleController>().Ballistics;
            Vector3 target = BodyCentre(brandt) + agent.velocity * (Vector3.Distance(eye, BodyCentre(brandt)) / (profile.muzzleSpeed * 0.85f));
            LookAt(aim, eye, HoldFor(profile, eye, target));
            hands.Fire = true;

            // The bullet cam, the fall, the journal page, then home
            yield return Seconds(4f);
            hands.HoldBreath = false;
            hands.Scoping = false;
            yield return Seconds(6f);
            var page = FindFirstObjectByType<JournalScreen>();
            var home = page != null ? (Button)typeof(JournalScreen).GetField("homeButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(page) : null;
            if (home != null) home.onClick.Invoke();
            else SceneFlow.GoHome();
            while (SceneManager.GetActiveScene().name != SceneFlow.Safehouse) yield return null;
            yield return Seconds(2f);
            GameServices.Register(hands);
            FindFirstObjectByType<SniperGame.Safehouse.SafehouseMenu>().Book.Show();
            yield return Seconds(6f);
        }

        IEnumerator Pan(AimController aim, Vector3 eye, Vector3 from, Vector3 to, float seconds)
        {
            for (int f = 0, n = Frames(seconds); f < n; f++)
            {
                LookAt(aim, eye, Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, f / (float)(n - 1))));
                yield return null;
            }
        }

        // ---------- Helpers ----------

        static int Frames(float seconds) => Mathf.RoundToInt(seconds * Fps);

        static IEnumerator Seconds(float seconds)
        {
            for (int f = 0, n = Frames(seconds); f < n; f++) yield return null;
        }

        /// <summary>
        /// When a place has just loaded, people who share a route start in the very same spot (in play they spread
        /// out within seconds). The trailer films them straight away, so anyone standing inside someone else is
        /// stepped 1–2.5 m aside on the walkable ground first.
        /// </summary>
        static void SpreadPeople()
        {
            var people = NpcBrain.All.Where(n => n != null && n.isActiveAndEnabled && n.IsActiveInTown).ToList();
            var random = new System.Random(7);
            for (int i = 0; i < people.Count; i++)
                for (int j = i + 1; j < people.Count; j++)
                {
                    Vector3 a = people[i].transform.position, b = people[j].transform.position;
                    if (Vector3.ProjectOnPlane(a - b, Vector3.up).magnitude >= 0.65f) continue;
                    var agent = people[j].GetComponent<NavMeshAgent>();
                    for (int tries = 0; tries < 8; tries++)
                    {
                        float angle = (float)random.NextDouble() * 360f, step = 1f + (float)random.NextDouble() * 1.5f;
                        Vector3 spot = b + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * step;
                        if (!NavMesh.SamplePosition(spot, out var hit, 0.6f, NavMesh.AllAreas)) continue;
                        if (people.Any(p => p != people[j] && Vector3.ProjectOnPlane(p.transform.position - hit.position, Vector3.up).magnitude < 0.7f)) continue;
                        if (agent != null && agent.isOnNavMesh) agent.Warp(hit.position);
                        else people[j].transform.position = hit.position;
                        break;
                    }
                }
            Physics.SyncTransforms();
        }

        IEnumerator Load(string scene, bool gameUi, bool keepDossier = false, int scopeZoom = -1)
        {
            // Hold the last picture of the shot on screen while the next place loads and settles (two frames), so the
            // cut goes straight to the new shot: no glimpse of its own camera or menus before the trailer sets them
            if (hold != null && !shownAShot) // the very first frames: black, not the room the editor started in
            {
                hold.texture = null;
                hold.color = Color.black;
                hold.enabled = true;
            }
            else if (hold != null)
            {
                hold.texture = holdPicture;
                hold.color = Color.white;
                yield return new WaitForEndOfFrame();
                if (holdPicture.width != Screen.width || holdPicture.height != Screen.height) // the Recorder sizes the view after Start
                {
                    holdPicture.Release();
                    holdPicture = new RenderTexture(Screen.width, Screen.height, 0);
                    hold.texture = holdPicture;
                }
                ScreenCapture.CaptureScreenshotIntoRenderTexture(holdPicture);
                hold.enabled = true;
            }
            SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
            sceneCamera = Camera.main;
            SpreadPeople();
            var dossier = FindFirstObjectByType<DossierScreen>();
            if (dossier != null && !keepDossier) dossier.Begin();
            GameServices.Register(hands);
            foreach (var source in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            {
                if (source == musicSource || source.clip == null) continue;
                string clip = source.clip.name;
                if (clip.Contains("simple_loop") || clip.Contains("chill") || clip.Contains("catmint") || clip.Contains("first_light"))
                    source.Stop(); // the safehouse radio would play over the trailer's music
            }
            SetGameUi(gameUi);
            UseDrone(!gameUi);

            // A shot that starts in the scope: raise it behind the held picture, so the cut lands with it already up
            // (it takes about a third of a second to settle)
            if (scopeZoom >= 0)
            {
                hands.Scoping = true;
                SetZoom(FindFirstObjectByType<ScopeController>(), scopeZoom);
                yield return Seconds(ScopeSettle);
            }
            if (hold != null) hold.enabled = false; // drawn from the next frame, which shows the new shot
            shownAShot = true; // the very first place has no shot before it to hold
        }

        /// <summary>How long a shot that starts in the scope waits for it to come up (taken off that shot's length).</summary>
        const float ScopeSettle = 0.35f;

        Camera sceneCamera;

        void HideMenusOnLoad(Scene scene, LoadSceneMode mode) => SetGameUi(false);

        void OnDestroy() => SceneManager.sceneLoaded -= HideMenusOnLoad;

        void SetGameUi(bool on)
        {
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (canvas.isRootCanvas && canvas != overlay) canvas.enabled = on;
        }

        void UseDrone(bool on)
        {
            var main = sceneCamera;
            if (droneCamera == null)
            {
                var go = new GameObject("Trailer Camera");
                go.transform.SetParent(transform);
                droneCamera = go.AddComponent<Camera>();
                var data = go.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            }
            if (main != null && main != droneCamera)
            {
                droneCamera.CopyFrom(main);
                droneCamera.farClipPlane = Mathf.Max(main.farClipPlane, 4000f);
                main.enabled = !on;
            }
            droneCamera.depth = 50f;
            droneCamera.enabled = on;
        }

        IEnumerator Drone(float seconds, Func<float, (Vector3, Quaternion)> pose, float fov)
        {
            droneCamera.fieldOfView = fov;
            for (int f = 0, n = Frames(seconds); f < n; f++)
            {
                var (p, r) = pose(Mathf.SmoothStep(0f, 1f, f / (float)(n - 1)));
                droneCamera.transform.SetPositionAndRotation(p, r);
                yield return null;
            }
        }

        /// <summary>The 7g hero picture of each place (Branding/Screenshots), as camera position, a point to look at, and fov.</summary>
        static (Vector3 position, Vector3 look, float fov) HeroPose(string scene)
        {
            var points = FindObjectsByType<VantagePoint>(FindObjectsSortMode.None).OrderBy(p => p.name, StringComparer.Ordinal).ToArray();
            Vector3 eye = points[0].transform.position;
            var target = FindFirstObjectByType<TargetData>();
            Vector3 t = target != null ? target.transform.position : eye + points[0].transform.forward * 200f;
            Vector3 flat = Vector3.ProjectOnPlane(t - eye, Vector3.up);
            float dist = flat.magnitude;
            flat.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, flat);
            switch (scene)
            {
                case "L05_MountainPass": // the wide one, with the peaks
                {
                    Vector3 cam = eye - flat * 20f + side * 30f + Vector3.up * 25f;
                    return (cam, t + flat * 150f + Vector3.up * 60f, 50f);
                }
                case "L07_EmbassyGala": // the close one, on the garden party
                    return (eye + flat * dist * 0.72f + Vector3.up * 14f, t + flat * 10f, 40f);
                case "L08_TheDam": // the high one, along the crest
                    return (t - flat * 140f + side * 90f + Vector3.up * 70f, t + flat * 40f, 45f);
                default:
                    return (eye + flat * dist * 0.45f + Vector3.up * 18f, t + flat * 25f, 38f);
            }
        }

        static Vector3 StillSpot(NpcBrain npc)
        {
            var route = (WaypointRoute)typeof(NpcBrain).GetField("route", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(npc);
            var still = route != null ? route.GetComponentsInChildren<Waypoint>().FirstOrDefault(p => p.IsStillMoment) : null;
            return still != null ? still.transform.position : npc.transform.position;
        }

        static void Freeze(NpcBrain npc, Vector3 at)
        {
            npc.enabled = false;
            var agent = npc.GetComponent<NavMeshAgent>();
            agent.Warp(at);
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            npc.transform.rotation = Quaternion.LookRotation(Vector3.forward);
        }

        static Vector3 BodyCentre(NpcBrain npc)
        {
            var body = npc.GetComponentsInChildren<Collider>().FirstOrDefault(c => c.name == "Body");
            return body != null ? body.bounds.center : npc.transform.position + Vector3.up * 1.3f;
        }

        /// <summary>Points the scope (from the camera's eye, not the rig's pivot) at a spot.</summary>
        static void LookAt(AimController aim, Vector3 eye, Vector3 point)
        {
            aim.LookAt(aim.transform.position + (point - eye));
            aim.transform.rotation = Quaternion.Euler(-aim.Pitch, aim.Yaw, 0f);
        }

        /// <summary>Where to put the crosshair so the bullet (drop and wind) lands on <paramref name="target"/>.</summary>
        static Vector3 HoldFor(BallisticsProfile profile, Vector3 eye, Vector3 target)
        {
            Vector3 aimPoint = target;
            for (int k = 0; k < 8; k++)
            {
                Vector3 fwd = (aimPoint - eye).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                Vector3 dir = Quaternion.AngleAxis(-BallisticsMath.ZeroElevation(profile), right) * fwd;
                var s = new BulletState { Position = eye, Velocity = dir * profile.muzzleSpeed };
                float along = Vector3.Dot(target - eye, fwd);
                for (int n = 0; n < 20000 && Vector3.Dot(s.Position - eye, fwd) < along; n++)
                    BallisticsMath.Step(ref s, WindManager.Sample(s.Position), profile.dragPerMetre, profile.gravity, 0.0005f);
                Vector3 miss = Vector3.ProjectOnPlane(target - s.Position, fwd);
                if (miss.magnitude < 0.005f) break;
                aimPoint += miss;
            }
            return aimPoint;
        }

        static readonly System.Reflection.FieldInfo ZoomField = typeof(ScopeController).GetField("zoomIndex", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        static readonly System.Reflection.FieldInfo SwayField = typeof(WeaponSway).GetField("amplitudeMils", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        static void SetZoom(ScopeController scope, int level) { if (scope != null) ZoomField?.SetValue(scope, level); }
        static float SwayAmplitude(WeaponSway sway) => sway != null && SwayField != null ? (float)SwayField.GetValue(sway) : 0f;
        static void SetSwayAmplitude(WeaponSway sway, float mils) { if (sway != null) SwayField?.SetValue(sway, mils); }

        // ---------- Title cards ----------

        void BuildOverlay()
        {
            var go = new GameObject("Trailer Overlay");
            go.transform.SetParent(transform);
            overlay = go.AddComponent<Canvas>();
            overlay.renderMode = RenderMode.ScreenSpaceOverlay;
            overlay.sortingOrder = 900;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;

            // The held picture between shots (Load), full screen, under the captions and the logo
            holdPicture = new RenderTexture(Screen.width, Screen.height, 0);
            var held = NewChild(go.transform, "Held Picture");
            held.anchorMin = Vector2.zero;
            held.anchorMax = Vector2.one;
            held.sizeDelta = Vector2.zero;
            hold = held.gameObject.AddComponent<RawImage>();
            hold.texture = holdPicture;
            hold.raycastTarget = false;
            hold.enabled = false;
            // Where the graphics card's pictures start at the top (DirectX), the captured frame comes out upside down
            if (SystemInfo.graphicsUVStartsAtTop) hold.uvRect = new Rect(0f, 1f, 1f, -1f);

            // The caption: big cream words outlined in cocoa, over the picture in the lower third
            var card = NewChild(go.transform, "Caption");
            captionGroup = card.gameObject.AddComponent<CanvasGroup>();
            captionGroup.alpha = 0f;
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.2f);
            card.sizeDelta = new Vector2(1700, 160);
            // A dark copy of the words just behind and below them: a shadow, so cream words still read over a
            // cream card or a pale sky. (A shader shadow this soft reached into the next letters in the font's
            // atlas and drew thin streaks above the words.)
            captionShadow = NewText(card, "", 104f);
            captionShadow.color = new Color(Cocoa.r, Cocoa.g, Cocoa.b, 0.75f);
            captionShadow.outlineWidth = 0.22f; // the same as the words' own outline, which never streaked
            captionShadow.outlineColor = new Color32(0x4A, 0x33, 0x26, 0xC0);
            captionShadow.characterSpacing = 2f;
            captionShadow.rectTransform.anchoredPosition = new Vector2(3f, -6f);
            caption = NewText(card, "", 104f);
            caption.color = Cream;
            caption.outlineWidth = 0.22f;
            caption.outlineColor = Cocoa;
            caption.characterSpacing = 2f;

            // The end card: cream, the stacked logo, the line under it
            var end = NewChild(go.transform, "Logo");
            end.anchorMin = Vector2.zero;
            end.anchorMax = Vector2.one;
            end.sizeDelta = Vector2.zero;
            logoGroup = end.gameObject.AddComponent<CanvasGroup>();
            logoGroup.alpha = 0f;
            end.gameObject.AddComponent<Image>().color = Cream;
            var picture = NewChild(end, "Mark").gameObject.AddComponent<RawImage>();
            picture.texture = logo;
            float height = 520f;
            picture.rectTransform.sizeDelta = logo != null ? new Vector2(height * logo.width / logo.height, height) : new Vector2(520, 520);
            picture.rectTransform.anchoredPosition = new Vector2(0, 60);
            // The line goes under the name: place its box on the screen (the text fills the box)
            var lineBox = NewChild(end, "Line");
            lineBox.anchorMin = lineBox.anchorMax = new Vector2(0.5f, 0.17f);
            lineBox.sizeDelta = new Vector2(1200, 80);
            NewText(lineBox, "A cozy sniper game", 44f);
        }

        static RectTransform NewChild(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        TMP_Text NewText(RectTransform parent, string text, float size)
        {
            var label = NewChild(parent, "Text").gameObject.AddComponent<TextMeshProUGUI>();
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.sizeDelta = Vector2.zero;
            if (titleFont != null) label.font = titleFont;
            label.fontSize = size;
            label.color = Cocoa;
            label.alignment = TextAlignmentOptions.Center;
            label.text = text;
            return label;
        }

        /// <param name="height">Where on the screen, 0 = bottom, 1 = top (the lower third unless a card is there).</param>
        IEnumerator Caption(string text, float delay, float hold, float height = 0.2f)
        {
            yield return Seconds(delay);
            caption.text = text;
            captionShadow.text = text;
            var box = (RectTransform)captionGroup.transform;
            box.anchorMin = box.anchorMax = new Vector2(0.5f, height);
            for (int f = 0, n = Frames(0.4f); f <= n; f++) { captionGroup.alpha = f / (float)n; yield return null; }
            yield return Seconds(hold);
            for (int f = 0, n = Frames(0.4f); f <= n; f++) { captionGroup.alpha = 1f - f / (float)n; yield return null; }
        }
    }
}
