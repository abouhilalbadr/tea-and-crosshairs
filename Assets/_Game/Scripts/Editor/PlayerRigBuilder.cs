using SniperGame.Audio;
using SniperGame.Core;
using SniperGame.Input;
using SniperGame.Player;
using SniperGame.UI;
using SniperGame.Weapons;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static SniperGame.Editor.EditorAssetUtil;

namespace SniperGame.Editor
{
    /// <summary>
    /// Builds the two prefabs every level uses:
    ///  - PlayerInput: the keyboard/mouse/gamepad input and rumble.
    ///  - PlayerRig: camera, aiming, scope, binoculars, breath, sway, vantage switching,
    ///    rifle, bullets, bullet-cam and the HUD canvas.
    /// They are rebuilt from code each time, so change them here (or ask Claude) rather than by hand.
    /// </summary>
    public static class PlayerRigBuilder
    {
        public const string InputPrefabPath = "Assets/_Game/Prefabs/Systems/PlayerInput.prefab";
        public const string RigPrefabPath = "Assets/_Game/Prefabs/Player/PlayerRig.prefab";

        // Cozy palette
        static readonly Color Cream = new Color(0.98f, 0.95f, 0.88f);
        static readonly Color InkBrown = new Color(0.33f, 0.22f, 0.15f);
        static readonly Color Honey = new Color(0.89f, 0.63f, 0.31f);
        static readonly Color ReticleInk = new Color(0.07f, 0.05f, 0.04f);
        static readonly Color FadeColor = new Color(0.08f, 0.06f, 0.05f);

        /// <summary>Everything the rig needs from outside: data assets and the bullet/puff prefabs.</summary>
        public struct RigAssets
        {
            public DifficultyProfile Difficulty;
            public ControlSettings Settings;
            public BallisticsProfile Ballistics;
            public Projectile BulletPrefab;
            public ImpactPuff PuffPrefab;
            /// <summary>Spare rounds never run out (test range only).</summary>
            public bool EndlessSpare;
            public SoundLibrary Sounds;
        }

        public static GameObject BuildInputPrefab(ControlSettings settings)
        {
            var go = new GameObject("PlayerInput");
            SetRef(go.AddComponent<PcPlayerInput>(), "settings", settings);
            SetRef(go.AddComponent<GamepadHaptics>(), "settings", settings);
            return SaveAsPrefab(go, InputPrefabPath);
        }

        public static GameObject BuildRigPrefab(RigAssets assets)
        {
            var rig = new GameObject("PlayerRig");

            // Camera (child, so the sway can wobble it on top of the aim)
            var cam = NewCamera("Main Camera", rig.transform, 60f, 0.1f);
            cam.tag = "MainCamera";
            cam.gameObject.AddComponent<AudioListener>();
            var sway = cam.gameObject.AddComponent<WeaponSway>();

            // A second camera that only switches on for the bullet-cam
            var bulletCamera = NewCamera("Bullet Cam", rig.transform, 40f, 0.02f);
            bulletCamera.enabled = false;

            // Gameplay components on the rig root
            var probe = rig.AddComponent<AimTargetProbe>();
            var aim = rig.AddComponent<AimController>();
            var binoculars = rig.AddComponent<BinocularsController>();
            var scope = rig.AddComponent<ScopeController>();
            var breath = rig.AddComponent<BreathController>();
            var switcher = rig.AddComponent<VantagePointSwitcher>();
            var pool = rig.AddComponent<ProjectilePool>();
            var rifle = rig.AddComponent<RifleController>();
            var bulletCam = rig.AddComponent<BulletCam>();
            var impacts = rig.AddComponent<ImpactEffects>();

            SetRef(probe, "viewCamera", cam);
            SetRef(aim, "scope", scope);
            SetRef(aim, "probe", probe);
            SetRef(binoculars, "aim", aim);
            SetRef(binoculars, "probe", probe);
            SetRef(scope, "viewCamera", cam);
            SetRef(scope, "aim", aim);
            SetRef(scope, "binoculars", binoculars);
            SetRef(breath, "scope", scope);
            SetRef(breath, "difficulty", assets.Difficulty);
            SetRef(sway, "breath", breath);
            SetRef(switcher, "aim", aim);

            SetRef(pool, "prefab", assets.BulletPrefab);
            SetRef(rifle, "viewCamera", cam);
            SetRef(rifle, "aim", aim);
            SetRef(rifle, "scope", scope);
            SetRef(rifle, "binoculars", binoculars);
            SetRef(rifle, "sway", sway);
            SetRef(rifle, "pool", pool);
            SetRef(rifle, "ballistics", assets.Ballistics);
            SetBool(rifle, "endlessSpare", assets.EndlessSpare);
            SetRef(impacts, "puffPrefab", assets.PuffPrefab);

            var hud = BuildHud(rig.transform, cam, scope, binoculars, breath, probe, rifle, out var fader);
            SetRef(switcher, "fader", fader);

            SetRef(bulletCam, "rifle", rifle);
            SetRef(bulletCam, "aim", aim);
            SetRef(bulletCam, "mainCamera", cam);
            SetRef(bulletCam, "bulletCamera", bulletCamera);
            SetRef(bulletCam, "hud", hud);
            SetRef(bulletCam, "settings", assets.Settings);

            // Sounds: one player for everything, plus small listeners for each source of sound
            SetRef(rig.AddComponent<SoundPlayer>(), "library", assets.Sounds);
            SetRef(rig.AddComponent<RifleSounds>(), "rifle", rifle);
            rig.AddComponent<ImpactSounds>();
            SetRef(rig.AddComponent<BreathSounds>(), "breath", breath);
            rig.AddComponent<MenuSounds>();

            // Curiosities: keep the scope or binoculars on one for a moment to spot it
            var spotter = rig.AddComponent<SniperGame.Mission.CuriositySpotter>();
            SetRef(spotter, "scope", scope);
            SetRef(spotter, "binoculars", binoculars);
            SetRef(spotter, "view", cam);

            // Guards can catch the glint of your scope
            var glint = rig.AddComponent<SniperGame.Mission.ScopeGlint>();
            SetRef(glint, "scope", scope);
            SetRef(glint, "view", cam);
            SetRef(glint, "hint", rig.GetComponentInChildren<HintCard>(true));

            return SaveAsPrefab(rig, RigPrefabPath);
        }

        static Camera NewCamera(string name, Transform parent, float fov, float near)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov;
            cam.nearClipPlane = near;
            cam.farClipPlane = 2000f;
            LookBuilder.SetUpCamera(cam); // colour grade + edge smoothing
            return cam;
        }

        static Canvas BuildHud(Transform rig, Camera cam, ScopeController scope, BinocularsController binoculars,
            BreathController breath, AimTargetProbe probe, RifleController rifle, out ScreenFader fader)
        {
            var canvasGo = new GameObject("HUD Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(rig, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f; // scale with height, so the scope circle keeps its size on wide screens

            Sprite circle = PlaceholderSprites.Circle();
            Sprite card = PlaceholderSprites.RoundedCard();

            // Drawn in this order: later children cover earlier ones
            BuildTagMarkers(canvasGo.transform, cam, circle);
            BuildAimDot(canvasGo.transform, scope, binoculars, circle);
            BuildOptic(canvasGo.transform, "Scope View", OpticView.RifleScope, scope, binoculars, PlaceholderSprites.ScopeMask(), 1f, true);
            BuildOptic(canvasGo.transform, "Binocular View", OpticView.Binoculars, scope, binoculars, PlaceholderSprites.BinocularMask(), 2f, false);
            BuildCard(canvasGo.transform, cam, scope, binoculars, breath, probe, rifle, card, circle);
            BuildShotFeedback(canvasGo.transform, card);
            BuildMoodNote(canvasGo.transform, card);
            BuildHintCard(canvasGo.transform, card);
            BuildFocusNote(canvasGo.transform, card);
            BuildEventNote(canvasGo.transform, card);
            BuildCuriosityNote(canvasGo.transform, card);
            fader = BuildFader(canvasGo.transform);
            return canvas;
        }

        static void BuildTagMarkers(Transform canvas, Camera cam, Sprite circle)
        {
            var root = UiObject("Tag Markers", canvas);
            Stretch(root);
            var markers = root.gameObject.AddComponent<TagMarkers>();

            // Template: honey ring with a dark centre, copied once per tagged person
            var marker = UiObject("Marker Template", root);
            marker.sizeDelta = new Vector2(22f, 22f);
            AddImage(marker, circle, Honey);
            var centre = UiObject("Centre", marker);
            centre.sizeDelta = new Vector2(10f, 10f);
            AddImage(centre, circle, InkBrown);
            marker.gameObject.SetActive(false);

            SetRef(markers, "viewCamera", cam);
            SetRef(markers, "markerTemplate", marker);
        }

        static void BuildAimDot(Transform canvas, ScopeController scope, BinocularsController binoculars, Sprite circle)
        {
            var root = UiObject("Aim Dot", canvas);
            Stretch(root);
            root.gameObject.AddComponent<CanvasGroup>();
            var overlay = root.gameObject.AddComponent<ScopeOverlay>();
            SetInt(overlay, "view", (int)OpticView.NakedEye);
            SetRef(overlay, "scope", scope);
            SetRef(overlay, "binoculars", binoculars);

            var dot = UiObject("Dot", root);
            dot.sizeDelta = new Vector2(7f, 7f);
            AddImage(dot, circle, new Color(Cream.r, Cream.g, Cream.b, 0.85f));
        }

        static void BuildOptic(Transform canvas, string name, OpticView view, ScopeController scope,
            BinocularsController binoculars, Sprite maskSprite, float aspect, bool milDot)
        {
            var root = UiObject(name, canvas);
            Stretch(root);
            root.gameObject.AddComponent<CanvasGroup>();
            var overlay = root.gameObject.AddComponent<ScopeOverlay>();

            var mask = UiObject("Lens Mask", root);
            mask.sizeDelta = new Vector2(1080f * aspect, 1080f);
            AddImage(mask, maskSprite, Color.white);

            if (milDot)
            {
                // The lens is 96% of the mask (radius 0.48), so the reticle fills that much
                var reticleRt = UiObject("Mil-Dot Reticle", mask);
                reticleRt.anchorMin = new Vector2(0.02f, 0.02f);
                reticleRt.anchorMax = new Vector2(0.98f, 0.98f);
                reticleRt.offsetMin = reticleRt.offsetMax = Vector2.zero;
                reticleRt.gameObject.AddComponent<CanvasRenderer>();
                var reticle = reticleRt.gameObject.AddComponent<MilDotReticle>();
                reticle.color = ReticleInk;
                reticle.raycastTarget = false;
            }
            else
            {
                // Binoculars: a faint little cross in the middle for tagging
                var h = UiObject("Cross H", mask);
                h.sizeDelta = new Vector2(26f, 2f);
                AddImage(h, null, new Color(ReticleInk.r, ReticleInk.g, ReticleInk.b, 0.6f));
                var v = UiObject("Cross V", mask);
                v.sizeDelta = new Vector2(2f, 26f);
                AddImage(v, null, new Color(ReticleInk.r, ReticleInk.g, ReticleInk.b, 0.6f));
            }

            var left = SideFill("Left Fill", root, 0f);
            var right = SideFill("Right Fill", root, 1f);

            SetInt(overlay, "view", (int)view);
            SetRef(overlay, "scope", scope);
            SetRef(overlay, "binoculars", binoculars);
            SetRef(overlay, "mask", mask);
            SetFloat(overlay, "maskAspect", aspect);
            SetRef(overlay, "leftFill", left);
            SetRef(overlay, "rightFill", right);
        }

        static RectTransform SideFill(string name, Transform parent, float side)
        {
            var rt = UiObject(name, parent);
            rt.anchorMin = new Vector2(side, 0f);
            rt.anchorMax = new Vector2(side, 1f);
            rt.pivot = new Vector2(side, 0.5f);
            rt.sizeDelta = new Vector2(420f, 0f); // ScopeOverlay resizes this to fit the screen
            AddImage(rt, null, new Color(0.06f, 0.045f, 0.035f));
            return rt;
        }

        static void BuildCard(Transform canvas, Camera view, ScopeController scope, BinocularsController binoculars,
            BreathController breath, AimTargetProbe probe, RifleController rifle, Sprite card, Sprite circle)
        {
            // Bottom-left "paper note": distance on top; breath dots, rounds and spares below
            var root = PaperCard("HUD Card", canvas, card, new Vector2(40f, 40f), new Vector2(300f, 96f), out var paper);
            root.gameObject.AddComponent<CanvasGroup>();
            var hud = root.gameObject.AddComponent<HudCard>();

            var distanceRt = UiObject("Distance", paper);
            distanceRt.anchorMin = new Vector2(0f, 0.45f);
            distanceRt.anchorMax = new Vector2(1f, 1f);
            distanceRt.offsetMin = new Vector2(20f, 0f);
            distanceRt.offsetMax = new Vector2(-16f, -6f);
            var distance = AddText(distanceRt, 34, TextAnchor.MiddleLeft, "– m", UiFonts.Title); // HUD numbers in Fredoka

            var dots = new Graphic[4];
            for (int i = 0; i < dots.Length; i++)
                dots[i] = AddImage(Corner($"Breath Dot {i + 1}", paper, new Vector2(22f + i * 28f, 18f), new Vector2(18f, 18f)), circle, Honey);

            // Rounds in the magazine: five little brass pills
            var pips = new Graphic[5];
            for (int i = 0; i < pips.Length; i++)
                pips[i] = AddImage(Corner($"Round {i + 1}", paper, new Vector2(150f + i * 15f, 15f), new Vector2(9f, 24f)), circle, Honey);

            var spareRt = Corner("Spare Rounds", paper, new Vector2(228f, 12f), new Vector2(64f, 30f));
            var spare = AddText(spareRt, 20, TextAnchor.MiddleLeft, "+10", UiFonts.Bold);
            spare.textWrappingMode = TMPro.TextWrappingModes.NoWrap;

            // Top right, beside the distance: the wind (Calm only)
            var windRt = UiObject("Wind", paper);
            windRt.anchorMin = new Vector2(0.45f, 0.45f);
            windRt.anchorMax = new Vector2(1f, 1f);
            windRt.offsetMin = new Vector2(0f, 0f);
            windRt.offsetMax = new Vector2(-16f, -8f);
            var wind = AddText(windRt, 17, TextAnchor.MiddleRight, "Wind 2 m/s →", UiFonts.Bold);
            SetRef(hud, "windText", wind);
            SetRef(hud, "view", view);

            SetRef(hud, "probe", probe);
            SetRef(hud, "scope", scope);
            SetRef(hud, "binoculars", binoculars);
            SetRef(hud, "breath", breath);
            SetRef(hud, "rifle", rifle);
            SetRef(hud, "distanceText", distance);
            SetRefArray(hud, "breathDots", dots);
            SetRefArray(hud, "roundPips", pips);
            SetRef(hud, "spareText", spare);
        }

        static void BuildShotFeedback(Transform canvas, Sprite card)
        {
            // A smaller note just above the HUD card: "Head · 152 m · down"
            var root = PaperCard("Shot Note", canvas, card, new Vector2(40f, 150f), new Vector2(300f, 46f), out var paper);
            root.gameObject.AddComponent<CanvasGroup>();
            var feedback = root.gameObject.AddComponent<ShotFeedback>();

            var labelRt = UiObject("Label", paper);
            Stretch(labelRt);
            labelRt.offsetMin = new Vector2(20f, 0f);
            labelRt.offsetMax = new Vector2(-12f, 0f);
            SetRef(feedback, "label", AddText(labelRt, 22, TextAnchor.MiddleLeft, "", UiFonts.Bold));
        }

        static void BuildMoodNote(Transform canvas, Sprite card)
        {
            // Above the shot note: how the street feels ("People are running for the doorways...")
            var root = PaperCard("Street Mood Note", canvas, card, new Vector2(40f, 206f), new Vector2(460f, 96f), out var paper);
            root.gameObject.AddComponent<CanvasGroup>();
            var note = root.gameObject.AddComponent<StreetMoodNote>();

            var labelRt = UiObject("Label", paper);
            Stretch(labelRt);
            labelRt.offsetMin = new Vector2(20f, 8f);
            labelRt.offsetMax = new Vector2(-16f, -8f);
            var label = AddText(labelRt, 19, TextAnchor.MiddleLeft, "");
            label.lineSpacing = -4f; // a touch tighter (TextMeshPro counts in em/100)
            SetRef(note, "label", label);
        }

        static void BuildFocusNote(Transform canvas, Sprite card)
        {
            // Focus difficulty only: "Focus · 4:32 left", at the top of the bottom-left stack
            var root = PaperCard("Focus Timer Note", canvas, card, new Vector2(40f, 314f), new Vector2(240f, 44f), out var paper);
            root.gameObject.AddComponent<CanvasGroup>();
            var note = root.gameObject.AddComponent<FocusTimerNote>();

            var labelRt = UiObject("Label", paper);
            Stretch(labelRt);
            labelRt.offsetMin = new Vector2(18f, 0f);
            labelRt.offsetMax = new Vector2(-12f, 0f);
            SetRef(note, "label", AddText(labelRt, 20, TextAnchor.MiddleLeft, "", UiFonts.Bold));
        }

        static void BuildEventNote(Transform canvas, Sprite card)
        {
            // Levels with a timed moment: "The toast · in 1:12", above the Focus note
            var root = PaperCard("Event Note", canvas, card, new Vector2(40f, 366f), new Vector2(310f, 44f), out var paper);
            root.gameObject.AddComponent<CanvasGroup>();
            var note = root.gameObject.AddComponent<EventNote>();

            var labelRt = UiObject("Label", paper);
            Stretch(labelRt);
            labelRt.offsetMin = new Vector2(18f, 0f);
            labelRt.offsetMax = new Vector2(-12f, 0f);
            var label = AddText(labelRt, 20, TextAnchor.MiddleLeft, "", UiFonts.Bold);
            label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            SetRef(note, "label", label);
        }

        static void BuildCuriosityNote(Transform canvas, Sprite card)
        {
            // Top centre: "Curiosity spotted · A cat asleep on the bus shelter" / "A new page in your journal."
            var root = PaperCard("Curiosity Note", canvas, card, Vector2.zero, new Vector2(640f, 84f), out var paper);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 1f);
            root.anchoredPosition = new Vector2(0f, -40f);
            root.gameObject.AddComponent<CanvasGroup>().alpha = 0f;
            var note = root.gameObject.AddComponent<CuriosityNote>();

            var titleRt = UiObject("Title", paper);
            titleRt.anchorMin = new Vector2(0f, 0.5f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.offsetMin = new Vector2(24f, 0f);
            titleRt.offsetMax = new Vector2(-24f, -10f);
            var title = AddText(titleRt, 22, TextAnchor.MiddleCenter, "", UiFonts.Bold);
            title.color = Honey;

            var detailRt = UiObject("Detail", paper);
            detailRt.anchorMin = new Vector2(0f, 0f);
            detailRt.anchorMax = new Vector2(1f, 0.5f);
            detailRt.offsetMin = new Vector2(24f, 10f);
            detailRt.offsetMax = new Vector2(-24f, 0f);
            var detail = AddText(detailRt, 18, TextAnchor.MiddleCenter, "");

            SetRef(note, "title", title);
            SetRef(note, "detail", detail);
        }

        static void BuildHintCard(Transform canvas, Sprite card)
        {
            // Bottom centre: "Tip · Hold LT to raise the scope." (driven by a TutorialDirector, Level 1)
            var root = PaperCard("Hint Card", canvas, card, Vector2.zero, new Vector2(760f, 64f), out var paper);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0f);
            root.anchoredPosition = new Vector2(0f, 40f);
            root.gameObject.AddComponent<CanvasGroup>();
            var hint = root.gameObject.AddComponent<HintCard>();

            var labelRt = UiObject("Label", paper);
            Stretch(labelRt);
            labelRt.offsetMin = new Vector2(22f, 6f);
            labelRt.offsetMax = new Vector2(-22f, -6f);
            var label = AddText(labelRt, 21, TextAnchor.MiddleCenter, "");
            SetRef(hint, "label", label);
        }

        /// <summary>A bottom-left anchored card with a soft shadow; returns the root, and the cream paper to put things on.</summary>
        static RectTransform PaperCard(string name, Transform canvas, Sprite card, Vector2 position, Vector2 size, out RectTransform paper)
        {
            var root = UiObject(name, canvas);
            root.anchorMin = root.anchorMax = root.pivot = Vector2.zero;
            root.anchoredPosition = position;
            root.sizeDelta = size;

            var shadow = UiObject("Shadow", root);
            Stretch(shadow);
            shadow.offsetMin = new Vector2(3f, -5f);
            shadow.offsetMax = new Vector2(3f, -5f);
            MenuBuilder.Shape(shadow, new Color(0.2f, 0.12f, 0.06f, 0.22f), 20f, softness: 6f); // a soft shadow

            paper = UiObject("Card", root);
            Stretch(paper);
            MenuBuilder.Shape(paper, Cream, 20f);
            return root;
        }

        static ScreenFader BuildFader(Transform canvas)
        {
            var root = UiObject("Screen Fader", canvas);
            Stretch(root);
            AddImage(root, null, FadeColor);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            var fader = root.gameObject.AddComponent<ScreenFader>();

            var captionRt = UiObject("Caption", root);
            Stretch(captionRt);
            var caption = AddText(captionRt, 40, TextAnchor.MiddleCenter, "", UiFonts.Title);
            caption.color = Cream;

            SetRef(fader, "caption", caption);
            return fader;
        }

        static RectTransform UiObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>A child placed from the parent's bottom-left corner.</summary>
        static RectTransform Corner(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var rt = UiObject(name, parent);
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// The placeholder circle and rounded-card sprites become sharp shader-drawn shapes (a circle, or a
        /// pill when the box isn't square; a rounded card). Anything else (the scope masks) stays a picture.
        /// </summary>
        static Graphic AddImage(RectTransform rt, Sprite sprite, Color color)
        {
            if (sprite != null && sprite == PlaceholderSprites.Circle()) return MenuBuilder.Shape(rt, color, 1000f);
            if (sprite != null && sprite == PlaceholderSprites.RoundedCard()) return MenuBuilder.Shape(rt, color, 20f);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>A crisp TextMeshPro label in the ink-brown HUD colour (wraps, never cut off).</summary>
        static TMPro.TextMeshProUGUI AddText(RectTransform rt, int size, TextAnchor alignment, string text, TMPro.TMP_FontAsset font = null) =>
            UiFonts.AddLabel(rt.gameObject, text, size, InkBrown, alignment, font);

        static GameObject SaveAsPrefab(GameObject root, string path)
        {
            EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
