using System.Linq;
using SniperGame.Audio;
using SniperGame.Safehouse;
using SniperGame.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static SniperGame.Editor.EditorAssetUtil;

namespace SniperGame.Editor
{
    /// <summary>
    /// Builds the safehouse, the game's main menu: a cosy room on an upper floor at golden hour,
    /// seen from a fixed view. On the desk: the journal, the radio and the kettle; on the wall: the
    /// town map and a window over the rooftops; on the left: the door.
    /// Menu: SniperGame > Build Safehouse. It becomes the first scene in Build Settings (the game opens here).
    /// All shapes are placeholders: put a Blender model inside each object (Map, Journal, Radio, Kettle,
    /// Door) and delete the cubes; the highlight and the clickable area follow whatever is inside.
    /// </summary>
    public static class SafehouseBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/Safehouse.unity";

        static readonly Vector3 Eye = new Vector3(0f, 1.5f, -1.7f);
        static readonly Vector3 LookAt = new Vector3(0f, 1.12f, 1.6f);

        [MenuItem("SniperGame/Build Safehouse", priority = -10)]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Everything below loads or creates assets, so it must come after NewScene
            GreyboxKit.WarmSun();
            var sun = RenderSettings.sun;
            if (sun != null) sun.transform.rotation = Quaternion.Euler(14f, 200f, 0f); // low, shining in through the window

            var cam = SetUpCamera();
            var room = new GameObject("Room").transform;
            BuildRoom(room);
            BuildView(room);
            BuildFurniture(room);
            BuildLights(room);

            var map = BuildMap(room);
            var journal = BuildJournal(room);
            var radio = BuildRadio(room);
            var kettle = BuildKettle(room, out var steam);
            var door = BuildDoor(room);

            BuildSystems();
            BuildMenu(cam, steam, map, journal, radio, kettle, door);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettingsFirst(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SniperGame] Safehouse built: {ScenePath} (first in Build Settings)");
        }

        // ---------- Room ----------

        static Camera SetUpCamera()
        {
            var cam = Camera.main;
            cam.name = "Safehouse Camera";
            cam.transform.SetPositionAndRotation(Eye, Quaternion.LookRotation(LookAt - Eye));
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 600f;
            LookBuilder.SetUpCamera(cam);
            return cam;
        }

        static void BuildRoom(Transform room)
        {
            var wood = Mat("Safehouse_Floor", new Color(0.62f, 0.45f, 0.32f));
            var wall = Mat("Safehouse_Wall", new Color(0.93f, 0.86f, 0.74f));
            var ceiling = Mat("Safehouse_Ceiling", new Color(0.95f, 0.92f, 0.86f));
            var trim = Mat("Safehouse_Trim", new Color(0.55f, 0.38f, 0.27f));

            var shell = Group(room, "Walls");
            Box(shell, "Floor", new Vector3(0f, -0.05f, -0.3f), new Vector3(5.4f, 0.1f, 4.8f), wood);
            Box(shell, "Ceiling", new Vector3(0f, 2.75f, -0.3f), new Vector3(5.4f, 0.1f, 4.8f), ceiling);
            Box(shell, "Left Wall", new Vector3(-2.65f, 1.35f, -0.3f), new Vector3(0.1f, 2.8f, 4.8f), wall);
            Box(shell, "Right Wall", new Vector3(2.65f, 1.35f, -0.3f), new Vector3(0.1f, 2.8f, 4.8f), wall);
            Box(shell, "Front Wall", new Vector3(0f, 1.35f, -2.75f), new Vector3(5.4f, 2.8f, 0.1f), wall);

            // The back wall, built around the window opening (x 0.5–1.9, y 1.0–2.2)
            Box(shell, "Back Wall (left)", new Vector3(-1.05f, 1.35f, 2.05f), new Vector3(3.1f, 2.8f, 0.1f), wall);
            Box(shell, "Back Wall (right)", new Vector3(2.25f, 1.35f, 2.05f), new Vector3(0.7f, 2.8f, 0.1f), wall);
            Box(shell, "Back Wall (under window)", new Vector3(1.2f, 0.5f, 2.05f), new Vector3(1.4f, 1.0f, 0.1f), wall);
            Box(shell, "Back Wall (over window)", new Vector3(1.2f, 2.475f, 2.05f), new Vector3(1.4f, 0.55f, 0.1f), wall);
            Box(shell, "Skirting", new Vector3(0f, 0.06f, 1.99f), new Vector3(5.3f, 0.12f, 0.02f), trim);

            // Window frame: sill and a cross of glazing bars
            var frame = Group(room, "Window");
            Box(frame, "Sill", new Vector3(1.2f, 1.0f, 1.97f), new Vector3(1.6f, 0.06f, 0.2f), trim);
            Box(frame, "Bar (upright)", new Vector3(1.2f, 1.6f, 2.05f), new Vector3(0.05f, 1.2f, 0.1f), trim);
            Box(frame, "Bar (across)", new Vector3(1.2f, 1.62f, 2.05f), new Vector3(1.4f, 0.05f, 0.1f), trim);
            Box(frame, "Frame (top)", new Vector3(1.2f, 2.2f, 2.03f), new Vector3(1.5f, 0.06f, 0.12f), trim);
            Box(frame, "Frame (left)", new Vector3(0.5f, 1.6f, 2.03f), new Vector3(0.06f, 1.26f, 0.12f), trim);
            Box(frame, "Frame (right)", new Vector3(1.9f, 1.6f, 2.03f), new Vector3(0.06f, 1.26f, 0.12f), trim);
        }

        /// <summary>The town outside the window: pastel houses, a bell tower and hills a few storeys below (one Blender model).</summary>
        static void BuildView(Transform room)
        {
            var view = Group(room, "View From The Window");
            Model(view, "WindowView", Vector3.zero);
        }

        static void BuildFurniture(Transform room)
        {
            var rug = Mat("Safehouse_Rug", new Color(0.85f, 0.62f, 0.38f));
            var furniture = Group(room, "Furniture");
            Box(furniture, "Rug", new Vector3(0f, 0.005f, 0.4f), new Vector3(2.6f, 0.01f, 1.8f), rug);
            Model(furniture, "Desk", new Vector3(0f, 0f, 1.25f));
            Model(furniture, "DeskLamp", new Vector3(-1.05f, 0.77f, 1.5f));
            Model(furniture, "Teacup", new Vector3(0.98f, 0.77f, 0.98f));
            Model(furniture, "Plant", new Vector3(1.12f, 0.77f, 1.52f));
        }

        /// <summary>
        /// One of the Blender models from Art/Safehouse (copied to Models/Safehouse), placed at a spot in the room.
        /// Each model's pivot is where its placeholder stood, so it drops in at the object's own position.
        /// </summary>
        static GameObject Model(Transform parent, string file, Vector3 position, Quaternion? rotation = null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Models/Safehouse/{file}.fbx");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(position, rotation ?? Quaternion.identity);
            return go;
        }

        static void BuildLights(Transform room)
        {
            var lights = Group(room, "Lights");
            Point(lights, "Desk Lamp Light", new Vector3(-1.05f, 1.05f, 1.35f), new Color(1f, 0.78f, 0.52f), 0.7f, 1.6f); // a soft pool on the desk, not on the map
            Point(lights, "Room Fill", new Vector3(0f, 2.3f, -0.6f), new Color(1f, 0.9f, 0.78f), 1.2f, 6f);
        }

        static void Point(Transform parent, string name, Vector3 position, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
        }

        // ---------- The objects you can choose ----------

        static SafehouseHotspot BuildMap(Transform room)
        {
            // Between the door and the window, above the desk lamp
            var root = Hotspot(room, "Map", HotspotKind.Map, "Town map", "Choose a contract", new Vector3(-0.6f, 1.72f, 1.97f));
            Model(root, "MapBoard", root.position); // cork board with the town map, pins, string and notes
            return root.GetComponent<SafehouseHotspot>();
        }

        static SafehouseHotspot BuildJournal(Transform room)
        {
            var root = Hotspot(room, "Journal", HotspotKind.Journal, "Journal", "Read your pages", new Vector3(-0.55f, 0.77f, 1.1f));
            root.rotation = Quaternion.Euler(0f, 12f, 0f);
            Model(root, "Journal", root.position, root.rotation);
            return root.GetComponent<SafehouseHotspot>();
        }

        static SafehouseHotspot BuildRadio(Transform room)
        {
            var root = Hotspot(room, "Radio", HotspotKind.Radio, "Radio", "Change the music", new Vector3(0.1f, 0.77f, 1.45f));
            Model(root, "Radio", root.position);
            return root.GetComponent<SafehouseHotspot>();
        }

        static SafehouseHotspot BuildKettle(Transform room, out ParticleSystem steam)
        {
            var root = Hotspot(room, "Kettle", HotspotKind.Kettle, "Kettle", "Put the kettle on", new Vector3(0.68f, 0.77f, 1.18f));
            Vector3 p = root.position;
            Model(root, "Kettle", p); // the spout tip is at about (-0.17, 0.15, 0), under the steam

            // Little puffs of steam from the spout while the kettle is on
            var go = new GameObject("Steam");
            go.transform.SetParent(root);
            go.transform.SetPositionAndRotation(p + new Vector3(-0.17f, 0.17f, 0f), Quaternion.Euler(-90f, 0f, 0f)); // emits upwards
            steam = go.AddComponent<ParticleSystem>();
            steam.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = steam.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = 2.2f;
            main.startSpeed = 0.12f;
            main.startSize = 0.05f;
            main.gravityModifier = -0.01f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = steam.emission;
            emission.rateOverTime = 5f;
            var shape = steam.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 10f;
            shape.radius = 0.01f;
            var size = steam.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0f)));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            renderer.sharedMaterial = GetUnlitMaterial("Safehouse_Steam", new Color(0.97f, 0.96f, 0.94f));
            return root.GetComponent<SafehouseHotspot>();
        }

        static SafehouseHotspot BuildDoor(Transform room)
        {
            var root = Hotspot(room, "Door", HotspotKind.Door, "Door", "Call it a day", new Vector3(-2.05f, 0f, 1.98f)); // in the corner, clear of the map
            Model(root, "Door", root.position); // slab, panels, brass knob and the trim casing
            return root.GetComponent<SafehouseHotspot>();
        }

        static Transform Hotspot(Transform room, string name, HotspotKind kind, string displayName, string hint, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(room);
            go.transform.position = position;
            var hotspot = go.AddComponent<SafehouseHotspot>();
            SetInt(hotspot, "kind", (int)kind);
            SetString(hotspot, "displayName", displayName);
            SetString(hotspot, "hint", hint);
            return go.transform;
        }

        // ---------- Sound, input, menus ----------

        static void BuildSystems()
        {
            var settings = LoadOrCreateControlSettings();
            EnsureDifficulties();
            PrefabUtility.InstantiatePrefab(PlayerRigBuilder.BuildInputPrefab(settings)); // device prompts and the Pause button

            var sounds = new GameObject("Sounds");
            SetRef(sounds.AddComponent<SoundPlayer>(), "library", AudioBuilder.LoadOrCreateLibrary());
            sounds.AddComponent<MenuSounds>();
            new GameObject("Radio Music").AddComponent<RadioMusic>();
            var town = AudioBuilder.AddAmbience();
            town.name = "Town Sounds (through the window)";
            SetFloat(town.GetComponent<AmbienceLoop>(), "volume", 0.25f);

            var events = new GameObject("EventSystem");
            events.AddComponent<EventSystem>();
            events.AddComponent<InputSystemUIInputModule>();
        }

        static void BuildMenu(Camera cam, ParticleSystem steam, params SafehouseHotspot[] hotspots)
        {
            MenuBuilder.LoadSprites();
            var canvasGo = new GameObject("Safehouse Canvas", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var menu = canvasGo.AddComponent<SafehouseMenu>();

            // Invisible buttons over each object (first, so the cards draw on top of them)
            var layer = MenuBuilder.UiObject("Hotspots", canvasGo.transform);
            MenuBuilder.Stretch(layer);
            var buttons = new HotspotButton[hotspots.Length];
            for (int i = 0; i < hotspots.Length; i++)
            {
                var rt = MenuBuilder.UiObject(hotspots[i].name, layer);
                var image = MenuBuilder.AddImage(rt, null, new Color(1f, 1f, 1f, 0f));
                image.raycastTarget = true;
                var button = rt.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None; // the object itself lights up instead
                rt.gameObject.AddComponent<ButtonSound>();
                buttons[i] = rt.gameObject.AddComponent<HotspotButton>();
                SetRef(buttons[i], "hotspot", hotspots[i]);
                SetRef(buttons[i], "view", cam);

                // A honey dot just above the object while it's highlighted
                var marker = MenuBuilder.UiObject("Marker", rt);
                marker.anchorMin = marker.anchorMax = new Vector2(0.5f, 1f);
                marker.anchoredPosition = new Vector2(0f, 6f);
                marker.sizeDelta = new Vector2(22f, 22f);
                MenuBuilder.Shape(marker, MenuBuilder.Honey, 11f);
                SetRef(buttons[i], "marker", marker.gameObject);
            }

            // Caption card, bottom-left (like the HUD card): the highlighted object's name and what it does
            var caption = MenuBuilder.UiObject("Caption", canvasGo.transform);
            caption.anchorMin = caption.anchorMax = caption.pivot = Vector2.zero;
            caption.anchoredPosition = new Vector2(48f, 48f);
            caption.sizeDelta = new Vector2(460f, 150f);
            MenuBuilder.CardBackground(caption);
            var captionLayout = caption.gameObject.AddComponent<VerticalLayoutGroup>();
            captionLayout.padding = new RectOffset(28, 28, 18, 20);
            captionLayout.spacing = 4f;
            captionLayout.childControlWidth = captionLayout.childControlHeight = true;
            captionLayout.childForceExpandWidth = true;
            captionLayout.childForceExpandHeight = false;
            var captionName = MenuBuilder.Label(caption, "Name", "Town map", 30, MenuBuilder.Honey, FontStyle.Bold);
            var captionHint = MenuBuilder.Label(caption, "Hint", "Choose a contract", 20, MenuBuilder.Ink);
            MenuBuilder.KeyHints(caption, (ControlAction.Confirm, "choose"), (ControlAction.Pause, "settings"));

            // Settings, bottom-right
            var settingsButton = MenuBuilder.Button(canvasGo.transform, "Settings", 180f);
            var srt = (RectTransform)settingsButton.transform;
            srt.anchorMin = srt.anchorMax = srt.pivot = new Vector2(1f, 0f);
            srt.anchoredPosition = new Vector2(-48f, 48f);
            LinkNavigation(buttons, settingsButton);

            // The cards
            var map = BuildMapCard(canvasGo.transform);
            SetRef(map, "chapters", BuildChaptersCard(canvasGo.transform, map));
            var radio = BuildRadioCard(canvasGo.transform);
            var settings = BuildSettingsCard(canvasGo.transform);
            var message = BuildMessageCard(canvasGo.transform);
            var book = BuildJournalBook(canvasGo.transform);

            SetRefArray(menu, "hotspots", buttons);
            SetRef(menu, "captionName", captionName);
            SetRef(menu, "captionHint", captionHint);
            SetRef(menu, "map", map);
            SetRef(menu, "radio", radio);
            SetRef(menu, "settings", settings);
            SetRef(menu, "message", message);
            SetRef(menu, "book", book);
            SetRef(menu, "settingsButton", settingsButton);
            SetRef(menu, "kettleSteam", steam);
        }

        /// <summary>
        /// Controller / arrow-key order, left to right as you see them: door, map, journal, radio, kettle,
        /// then the Settings button. Down from the map goes to the desk, up from the desk to the map.
        /// </summary>
        static void LinkNavigation(HotspotButton[] hotspots, Button settings)
        {
            Button Of(HotspotKind kind) => hotspots.First(h => h.Hotspot.Kind == kind).GetComponent<Button>();
            var order = new[] { Of(HotspotKind.Door), Of(HotspotKind.Map), Of(HotspotKind.Journal), Of(HotspotKind.Radio), Of(HotspotKind.Kettle), settings };
            var map = Of(HotspotKind.Map);
            for (int i = 0; i < order.Length; i++)
            {
                var nav = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = i > 0 ? order[i - 1] : null,
                    selectOnRight = i < order.Length - 1 ? order[i + 1] : null
                };
                if (order[i] == map) nav.selectOnDown = Of(HotspotKind.Journal);
                else if (i >= 2 && i <= 4) nav.selectOnUp = map;            // the desk things
                else if (order[i] == settings) nav.selectOnUp = Of(HotspotKind.Kettle);
                order[i].navigation = nav;
            }
        }

        static MapScreen BuildMapCard(Transform canvas)
        {
            var content = MenuBuilder.Screen<MapScreen>(canvas, "Map Card", new Vector2(720f, 420f), out var screen);
            MenuBuilder.Label(content, "Title", "Town map", 32, MenuBuilder.Honey, FontStyle.Bold);
            MenuBuilder.Label(content, "Hint", "Where to today?", 18, MenuBuilder.Muted);
            MenuBuilder.Spacer(content, 6f);
            var story = MenuBuilder.ButtonRow(content, "Story", "1 of 8 chapters open");
            var daily = MenuBuilder.ButtonRow(content, "Daily contract", "Coming soon");
            var range = MenuBuilder.ButtonRow(content, "Shooting range", "Practice, with endless rounds");
            MenuBuilder.Spacer(content, 8f);
            var back = MenuBuilder.ButtonRow(content, "Back", "{Back}");

            SetRef(screen, "storyButton", story);
            SetRef(screen, "dailyButton", daily);
            // These lines are written by the map card each time it opens, so they don't follow the device
            SetRef(screen, "storyNote", PlainNote(story));
            SetRef(screen, "dailyNote", PlainNote(daily));
            SetRef(screen, "rangeButton", range);
            SetRef(screen, "backButton", back);
            SetRef(screen, "firstSelected", story);
            SetRef(screen.gameObject.AddComponent<BackOnCancel>(), "backButton", back);
            return screen;
        }

        /// <summary>The line beside a ButtonRow's button, as plain text a card fills in itself.</summary>
        static TMPro.TMP_Text PlainNote(Button button)
        {
            var note = button.transform.parent.Find("Prompt");
            Object.DestroyImmediate(note.GetComponent<ControlPrompt>());
            return note.GetComponent<TMPro.TMP_Text>();
        }

        /// <summary>The story card: one row per chapter (button + a line saying open / coming soon / tomorrow / locked).</summary>
        static ChaptersScreen BuildChaptersCard(Transform canvas, MapScreen map)
        {
            var content = MenuBuilder.Screen<ChaptersScreen>(canvas, "Chapters Card", new Vector2(720f, 700f), out var screen);
            MenuBuilder.TitleLine(content, "Story", "One new chapter each day");
            MenuBuilder.Divider(content);
            var buttons = new Button[SniperGame.Mission.StoryProgress.Chapters.Count];
            var notes = new Object[buttons.Length];
            for (int i = 0; i < buttons.Length; i++)
            {
                var chapter = SniperGame.Mission.StoryProgress.Chapters[i];
                buttons[i] = MenuBuilder.ButtonRow(content, chapter.Title, $"Chapter {chapter.Number}");
                notes[i] = PlainNote(buttons[i]);
            }
            MenuBuilder.Spacer(content, 8f);
            var back = MenuBuilder.ButtonRow(content, "Back", "{Back}");

            SetRefArray(screen, "chapterButtons", buttons);
            SetRefArray(screen, "chapterNotes", notes);
            SetRef(screen, "backButton", back);
            SetRef(screen, "map", map);
            SetRef(screen, "firstSelected", buttons[0]);
            SetRef(screen.gameObject.AddComponent<BackOnCancel>(), "backButton", back);
            return screen;
        }

        static RadioScreen BuildRadioCard(Transform canvas)
        {
            // As wide as the settings cards, so the volume lines look the same (608 inside the padding)
            var content = MenuBuilder.Screen<RadioScreen>(canvas, "Radio Card", new Vector2(MenuBuilder.SettingsCardWidth, 420f), out var screen);
            MenuBuilder.TitleLine(content, "Radio", "Now playing");
            MenuBuilder.Divider(content);

            var dial = MenuBuilder.UiObject("Dial", content);
            dial.gameObject.AddComponent<LayoutElement>().preferredHeight = 60f;
            var previous = MenuBuilder.Button(dial, "‹ Prev", 130f);
            MenuBuilder.Place((RectTransform)previous.transform, 0f, 130f, 52f);
            var song = MenuBuilder.Label(dial, "Song", "Catmint", 28, MenuBuilder.Ink, FontStyle.Bold);
            song.alignment = TMPro.TextAlignmentOptions.Center;
            MenuBuilder.Place((RectTransform)song.transform, 142f, 324f, 52f);
            var next = MenuBuilder.Button(dial, "Next ›", 130f);
            MenuBuilder.PlaceRight((RectTransform)next.transform, 0f, 130f, 52f);

            MenuBuilder.Spacer(content, 6f);
            MenuBuilder.SettingLine(content, SettingId.MusicVolume);
            MenuBuilder.SettingLine(content, SettingId.MasterVolume);
            MenuBuilder.Spacer(content, 8f);
            var back = MenuBuilder.ButtonRow(content, "Back", "{Back}");

            SetRef(screen, "songName", song);
            SetRef(screen, "previousButton", previous);
            SetRef(screen, "nextButton", next);
            SetRef(screen, "backButton", back);
            SetRef(screen, "firstSelected", next);
            SetRef(screen.gameObject.AddComponent<BackOnCancel>(), "backButton", back);
            return screen;
        }

        static SettingsScreen BuildSettingsCard(Transform canvas)
        {
            var content = MenuBuilder.Screen<SettingsScreen>(canvas, "Settings Card", new Vector2(MenuBuilder.SettingsCardWidth, 500f), out var screen);
            MenuBuilder.TitleLine(content, "Settings", "Saved as you change them");
            var first = MenuBuilder.SettingsPages(content);
            MenuBuilder.Spacer(content, 12f);
            var back = MenuBuilder.ButtonRow(content, "Back", "{Back}");

            SetRef(screen, "backButton", back);
            SetRef(screen, "firstSelected", first);
            SetRef(screen.gameObject.AddComponent<BackOnCancel>(), "backButton", back);
            return screen;
        }

        /// <summary>
        /// The journal book: two pale pages side by side with a spine between them, a page count at the
        /// top, and Earlier / Later / Back underneath (LB / RB turn the pages too).
        /// </summary>
        static JournalBook BuildJournalBook(Transform canvas)
        {
            var content = MenuBuilder.Screen<JournalBook>(canvas, "Journal Book", new Vector2(1160f, 700f), out var book);
            var pageLabel = MenuBuilder.TitleLine(content, "Journal", "Pages 1–2 of 2");
            MenuBuilder.Divider(content);

            var spread = MenuBuilder.UiObject("Spread", content);
            spread.gameObject.AddComponent<LayoutElement>().preferredHeight = 470f;
            var row = spread.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 0f;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = true;
            var left = BookPageSide(spread, "Left Page");
            var spine = MenuBuilder.UiObject("Spine", spread);
            var spineLayout = spine.gameObject.AddComponent<LayoutElement>();
            spineLayout.preferredWidth = 18f;
            spineLayout.flexibleWidth = 0f;
            var spineLine = MenuBuilder.UiObject("Fold", spine);
            spineLine.anchorMin = new Vector2(0.5f, 0.04f);
            spineLine.anchorMax = new Vector2(0.5f, 0.96f);
            spineLine.sizeDelta = new Vector2(4f, 0f);
            MenuBuilder.Shape(spineLine, MenuBuilder.Edge, 2f);
            var right = BookPageSide(spread, "Right Page");

            MenuBuilder.Spacer(content, 6f);
            var buttons = MenuBuilder.ButtonLine(content);
            var earlier = MenuBuilder.Button(buttons, "‹ Earlier", 170f);
            var later = MenuBuilder.Button(buttons, "Later ›", 170f);
            var hints = MenuBuilder.KeyHints(buttons, (ControlAction.PrevTab, ""), (ControlAction.NextTab, "turn pages"));
            var fit = hints.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var back = MenuBuilder.Button(buttons, "Back", 150f);

            SetRef(book, "leftPage", left);
            SetRef(book, "rightPage", right);
            SetRef(book, "pageLabel", pageLabel);
            SetRef(book, "earlierButton", earlier);
            SetRef(book, "laterButton", later);
            SetRef(book, "backButton", back);
            SetRef(book, "firstSelected", back);
            SetRef(book.gameObject.AddComponent<BackOnCancel>(), "backButton", back);
            return book;
        }

        /// <summary>One page of the book: date line, title, the words, and a row of stamp badges.</summary>
        static BookPageView BookPageSide(Transform spread, string name)
        {
            var page = MenuBuilder.UiObject(name, spread);
            // Both pages exactly the same width, whatever is written on them: (card 1160 - padding 80 - spine 18) / 2
            var size = page.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = 531f;
            size.flexibleWidth = 0f;
            MenuBuilder.Shape(page, new Color(1f, 0.985f, 0.95f), 14f); // a whiter page on the cream card
            page.gameObject.AddComponent<CanvasGroup>();
            var layout = page.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(30, 30, 26, 24);
            layout.spacing = 8f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var view = page.gameObject.AddComponent<BookPageView>();
            var date = MenuBuilder.Label(page, "Date", "", 16, MenuBuilder.Muted);
            var title = MenuBuilder.Label(page, "Title", "", 28, MenuBuilder.Honey, FontStyle.Bold);
            var body = MenuBuilder.Label(page, "Body", "", 19, MenuBuilder.Ink);
            body.lineSpacing = 6f; // a little more air between the lines, like handwriting
            MenuBuilder.Spacer(page, 4f);

            var stamps = MenuBuilder.UiObject("Stamps", page);
            stamps.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
            var stampsLayout = stamps.gameObject.AddComponent<HorizontalLayoutGroup>();
            stampsLayout.spacing = 8f;
            stampsLayout.childControlWidth = stampsLayout.childControlHeight = false;
            stampsLayout.childForceExpandWidth = stampsLayout.childForceExpandHeight = false;
            var badge = MenuBuilder.UiObject("Stamp Template", stamps);
            badge.sizeDelta = new Vector2(116f, 36f);
            var badgeShape = MenuBuilder.Shape(badge, MenuBuilder.Honey, 18f);
            var badgeText = MenuBuilder.Label(badge, "Text", "Stamp", 17, MenuBuilder.Cream, FontStyle.Bold);
            MenuBuilder.Stretch((RectTransform)badgeText.transform);
            badgeText.alignment = TMPro.TextAlignmentOptions.Center;

            SetRef(view, "date", date);
            SetRef(view, "title", title);
            SetRef(view, "body", body);
            SetRef(view, "stampTemplate", badgeShape);
            return view;
        }

        static MessageScreen BuildMessageCard(Transform canvas)
        {
            var content = MenuBuilder.Screen<MessageScreen>(canvas, "Message Card", new Vector2(680f, 300f), out var screen);
            var title = MenuBuilder.Label(content, "Title", "", 30, MenuBuilder.Honey, FontStyle.Bold);
            var body = MenuBuilder.Label(content, "Body", "", 21, MenuBuilder.Ink);
            MenuBuilder.Spacer(content, 10f);
            var buttons = MenuBuilder.ButtonLine(content);
            var primary = MenuBuilder.Button(buttons, "OK", 240f);
            var secondary = MenuBuilder.Button(buttons, "Cancel", 240f);

            SetRef(screen, "title", title);
            SetRef(screen, "body", body);
            SetRef(screen, "primaryButton", primary);
            SetRef(screen, "secondaryButton", secondary);
            SetRef(screen, "firstSelected", primary);
            SetRef(screen.gameObject.AddComponent<BackOnCancel>(), "backButton", primary); // Back = the safe answer
            return screen;
        }

        // ---------- Small helpers ----------

        static Transform Group(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            return go.transform;
        }

        static GameObject Box(Transform parent, string name, Vector3 position, Vector3 scale, Material mat,
            PrimitiveType shape = PrimitiveType.Cube)
        {
            var go = GreyboxKit.Block(parent, name, position, scale, mat, shape);
            Object.DestroyImmediate(go.GetComponent<Collider>()); // nothing in the room needs physics
            return go;
        }

        /// <summary>A matte placeholder material (created once in Assets/_Game/Materials, then reused).</summary>
        static Material Mat(string name, Color color)
        {
            var mat = GetMaterial(name, color);
            if (mat.HasProperty("_Smoothness") && !Mathf.Approximately(mat.GetFloat("_Smoothness"), 0.12f))
            {
                mat.SetFloat("_Smoothness", 0.12f);
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }
    }
}
