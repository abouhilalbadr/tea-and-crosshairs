using TMPro;
using SniperGame.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static SniperGame.Editor.EditorAssetUtil;

namespace SniperGame.Editor
{
    /// <summary>
    /// Builds the GameUI prefab: the dossier card, the journal page, the pause card with the settings
    /// sliders, and the gate that frees the mouse while a menu is open. Includes an EventSystem set up
    /// for the Input System, so mouse, keyboard and controller can all use the buttons.
    /// Everything is cream "paper" cards, matching the HUD. Rebuilt from code each time.
    /// </summary>
    public static class MenuBuilder
    {
        public const string PrefabPath = "Assets/_Game/Prefabs/UI/GameUI.prefab";

        internal static readonly Color Cream = new Color(0.98f, 0.95f, 0.88f);
        internal static readonly Color Paper = new Color(0.90f, 0.85f, 0.75f);
        internal static readonly Color Ink = new Color(0.33f, 0.22f, 0.15f);
        internal static readonly Color Muted = new Color(0.55f, 0.45f, 0.36f);
        internal static readonly Color Honey = new Color(0.89f, 0.63f, 0.31f);
        internal static readonly Color Dim = new Color(0.08f, 0.06f, 0.05f, 0.55f);
        internal static readonly Color Edge = new Color(0.86f, 0.78f, 0.64f);   // the card's rim and dividers
        internal static readonly Color Track = new Color(0.82f, 0.74f, 0.61f);  // empty slider track, switch when off
        internal static readonly Color Chip = new Color(0.91f, 0.85f, 0.74f);   // value chips
        internal static readonly Color Band = new Color(0.96f, 0.84f, 0.62f);   // the highlighted settings line

        internal static Sprite card, circle;

        /// <summary>The rounded card and circle sprites every control uses (call before building any UI).</summary>
        internal static void LoadSprites()
        {
            card = PlaceholderSprites.RoundedCard();
            circle = PlaceholderSprites.Circle();
        }

        public static GameObject BuildPrefab()
        {
            LoadSprites();

            var root = new GameObject("GameUI");
            root.AddComponent<GameplayGate>();

            var events = new GameObject("EventSystem");
            events.transform.SetParent(root.transform, false);
            events.AddComponent<EventSystem>();
            events.AddComponent<InputSystemUIInputModule>();

            var canvasGo = new GameObject("Menus Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(root.transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10; // above the HUD
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            canvasGo.AddComponent<GraphicRaycaster>();

            BuildDossier(canvasGo.transform);
            BuildNote(canvasGo.transform);
            BuildJournal(canvasGo.transform);
            BuildPause(canvasGo.transform);

            EnsureFolder("Assets/_Game/Prefabs/UI");
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ---------- Screens ----------

        internal static void BuildDossier(Transform canvas)
        {
            var content = Screen<DossierScreen>(canvas, "Dossier", new Vector2(780f, 700f), out var screen);
            var heading = Label(content, "Heading", "Contract", 22, Honey, FontStyle.Bold);
            var setting = Label(content, "Setting", "", 18, Muted);
            Spacer(content, 6f);
            Label(content, "Target Label", "TARGET", 15, Muted, FontStyle.Bold);
            var name = Label(content, "Target Name", "", 40, Ink, FontStyle.Bold);
            var description = Label(content, "Description", "", 22, Ink);
            Spacer(content, 6f);
            var briefing = Label(content, "Briefing", "", 20, Ink, FontStyle.Italic);
            Spacer(content, 2f); // a little air between Mara's words and the optional challenges
            var challenges = Label(content, "Challenges", "", 17, Muted);
            Spacer(content, 6f);
            var controls = Label(content, "Controls", "", 17, Muted);
            controls.gameObject.AddComponent<ControlPrompt>().Template =
                "{Scope} raise the scope · {Fire} shoot · {HoldBreath} hold breath · {Zoom} zoom\n" +
                "{Binoculars} binoculars (Fire tags) · {ChangePosition} move · {Pause} pause";
            Spacer(content, 8f);
            BuildDifficultyPicker(content);
            Spacer(content, 10f);
            var begin = ButtonRow(content, "Begin", "{Confirm}");

            SetRef(screen, "heading", heading);
            SetRef(screen, "setting", setting);
            SetRef(screen, "targetName", name);
            SetRef(screen, "description", description);
            SetRef(screen, "briefing", briefing);
            SetRef(screen, "challenges", challenges);
            SetRef(screen, "beginButton", begin);
            SetRef(screen, "firstSelected", begin);
        }

        /// <summary>"Difficulty: [Calm] [Normal] [Focus]" with a line describing the chosen one.</summary>
        internal static void BuildDifficultyPicker(Transform parent)
        {
            var row = UiObject("Difficulty", parent);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            var picker = row.gameObject.AddComponent<DifficultyPicker>();

            var label = Label(row, "Label", "Difficulty", 18, Muted, FontStyle.Bold);
            Place((RectTransform)label.transform, 0f, 110f);

            var buttons = new Button[3];
            string[] names = { "Calm", "Normal", "Focus" };
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i] = Button(row, names[i], 120f);
                buttons[i].colors = Colors(Color.white); // the picker tints each button: honey = chosen
                var rt = (RectTransform)buttons[i].transform;
                rt.sizeDelta = new Vector2(120f, 40f);
                Place(rt, 115f + i * 128f, 120f, 40f);
            }

            var description = Label(parent, "Difficulty Description", "", 16, Muted);
            SetRefArray(picker, "buttons", buttons);
            SetRef(picker, "description", description);
        }

        internal static void BuildNote(Transform canvas)
        {
            // Mara's short note between training phases
            var content = Screen<NoteScreen>(canvas, "Note From Mara", new Vector2(640f, 300f), out var screen);
            var heading = Label(content, "Heading", "Phase", 26, Honey, FontStyle.Bold);
            var body = Label(content, "Body", "", 21, Ink);
            Spacer(content, 10f);
            var go = ButtonRow(content, "Continue", "{Confirm}");

            SetRef(screen, "heading", heading);
            SetRef(screen, "body", body);
            SetRef(screen, "continueButton", go);
            SetRef(screen, "firstSelected", go);
        }

        internal static void BuildJournal(Transform canvas)
        {
            var content = Screen<JournalScreen>(canvas, "Journal Page", new Vector2(700f, 560f), out var screen);
            var date = Label(content, "Date", "", 17, Muted);
            var title = Label(content, "Title", "", 30, Honey, FontStyle.Bold);
            Spacer(content, 6f);
            var body = Label(content, "Body", "", 22, Ink);
            Spacer(content, 8f);

            // A row of stamp badges, copied from the template
            var row = UiObject("Stamps", content);
            var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 10f;
            rowLayout.childControlWidth = rowLayout.childControlHeight = false;
            rowLayout.childForceExpandWidth = rowLayout.childForceExpandHeight = false;
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;
            var badge = UiObject("Stamp Template", row);
            badge.sizeDelta = new Vector2(132f, 44f);
            var badgeImage = Shape(badge, Honey, 22f);
            var badgeText = Label(badge, "Text", "Stamp", 20, Cream, FontStyle.Bold);
            Stretch((RectTransform)badgeText.transform);
            badgeText.alignment = TextAlignmentOptions.Center;

            Spacer(content, 12f);
            var buttons = ButtonLine(content);
            var home = Button(buttons, "Back to the safehouse", 330f);
            var again = Button(buttons, "Play again", 220f);

            SetRef(screen, "date", date);
            SetRef(screen, "title", title);
            SetRef(screen, "body", body);
            SetRef(screen, "stampTemplate", badgeImage);
            SetRef(screen, "continueButton", again);
            SetRef(screen, "homeButton", home);
            SetRef(screen, "firstSelected", home);
        }

        internal static void BuildPause(Transform canvas)
        {
            var content = Screen<PauseMenu>(canvas, "Pause Menu", new Vector2(SettingsCardWidth, 500f), out var screen);
            TitleLine(content, "Paused", "Saved as you change them");
            var first = SettingsPages(content);

            Spacer(content, 12f);
            var buttons = ButtonLine(content);
            var resume = Button(buttons, "Resume", 150f);
            var restart = Button(buttons, "Restart contract", 230f);
            var home = Button(buttons, "Safehouse", 180f);

            SetRef(screen, "resumeButton", resume);
            SetRef(screen, "restartButton", restart);
            SetRef(screen, "homeButton", home);
            SetRef(screen, "firstSelected", first);
        }

        /// <summary>Width of the cards that hold settings (pause, safehouse settings, radio).</summary>
        internal const float SettingsCardWidth = 680f;

        /// <summary>A big honey title with a small muted note on the same line, at the right.</summary>
        internal static TextMeshProUGUI TitleLine(Transform parent, string title, string note)
        {
            var line = UiObject("Title Line", parent);
            line.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            var t = Label(line, "Title", title, 32, Honey, FontStyle.Bold);
            Stretch((RectTransform)t.transform);
            var n = Label(line, "Note", note, 15, Muted);
            Stretch((RectTransform)n.transform);
            n.alignment = TextAlignmentOptions.Right;
            return n;
        }

        /// <summary>
        /// Every setting, split into tabbed pages (Aiming, Controller, Display, Sound, Help) with LB/RB chips
        /// either side of the tabs. Returns the first control of the first page.
        /// </summary>
        internal static Selectable SettingsPages(Transform parent)
        {
            int pageCount = SettingsBinding.TabNames.Length;

            // Tab bar: [LB] Aiming Controller Sound Help [RB]
            var bar = UiObject("Tabs", parent);
            var barLayout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            barLayout.spacing = 8f;
            barLayout.childAlignment = TextAnchor.MiddleLeft;
            barLayout.childControlWidth = barLayout.childControlHeight = false;
            barLayout.childForceExpandWidth = barLayout.childForceExpandHeight = false;
            bar.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;
            var prevChip = KeyChip(bar, ControlAction.PrevTab, out var prevText);
            var tabs = new Button[pageCount];
            for (int i = 0; i < pageCount; i++)
            {
                string name = SettingsBinding.TabNames[i];
                tabs[i] = Button(bar, name, 26f + name.Length * 10f, 38f, 18); // five tabs fit the card
                tabs[i].colors = Colors(Color.white); // SettingsTabs paints them: honey = the page showing
            }
            var nextChip = KeyChip(bar, ControlAction.NextTab, out var nextText);
            var chips = bar.gameObject.AddComponent<SniperGame.UI.KeyHints>();
            SetEnumArray(chips, "actions", new[] { (int)ControlAction.PrevTab, (int)ControlAction.NextTab });
            SetRefArray(chips, "keys", new Object[] { prevText, nextText });
            foreach (var chip in new[] { prevChip, nextChip })
            {
                // The tab bar doesn't size its children, so each chip fits itself to its text
                var fit = chip.gameObject.AddComponent<ContentSizeFitter>();
                fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }

            Divider(parent);

            // The pages sit on top of each other; only the one showing is visible and selectable
            int tallest = 0;
            for (int i = 0; i < pageCount; i++)
            {
                int count = 0;
                foreach (SettingId id in System.Enum.GetValues(typeof(SettingId))) if (SettingsBinding.TabOf(id) == i) count++;
                tallest = Mathf.Max(tallest, count);
            }
            var stack = UiObject("Pages", parent);
            stack.gameObject.AddComponent<LayoutElement>().preferredHeight = tallest * 50f;

            var pages = new CanvasGroup[pageCount];
            Selectable first = null;
            for (int i = 0; i < pageCount; i++)
            {
                var page = UiObject(SettingsBinding.TabNames[i], stack);
                Stretch(page);
                pages[i] = page.gameObject.AddComponent<CanvasGroup>();
                if (i > 0) Hide(pages[i]); // only the first page shows until a tab is chosen
                var layout = page.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.spacing = 4f;
                layout.childControlWidth = layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = false;
                foreach (SettingId id in System.Enum.GetValues(typeof(SettingId)))
                {
                    if (SettingsBinding.TabOf(id) != i) continue;
                    var control = SettingLine(page, id);
                    if (first == null) first = control;
                }
            }

            var tabsComponent = stack.gameObject.AddComponent<SettingsTabs>();
            SetRefArray(tabsComponent, "tabs", tabs);
            SetRefArray(tabsComponent, "pages", pages);
            return first;
        }

        /// <summary>A dashed-looking thin line under a title or the tabs.</summary>
        internal static void Divider(Transform parent)
        {
            var line = UiObject("Divider", parent);
            line.gameObject.AddComponent<LayoutElement>().preferredHeight = 10f;
            var bar = UiObject("Line", line);
            bar.anchorMin = new Vector2(0f, 0.5f);
            bar.anchorMax = new Vector2(1f, 0.5f);
            bar.sizeDelta = new Vector2(0f, 2f);
            AddImage(bar, null, Edge);
        }

        /// <summary>A dark rounded chip with a button name inside, e.g. [A] or [Esc]; sizes itself to the text.</summary>
        internal static RectTransform KeyChip(Transform parent, ControlAction action, out TextMeshProUGUI text)
        {
            var chip = UiObject($"Key {action}", parent);
            Shape(chip, Ink, 7f);
            var layout = chip.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(9, 9, 3, 3);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            text = Label(chip, "Key", ControlLabels.Label(action, SniperGame.Input.ControlDevice.KeyboardMouse), 15, Cream, FontStyle.Bold);
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return chip;
        }

        /// <summary>
        /// Key chips with words beside them: KeyHints(parent, (Confirm, "choose"), (Pause, "settings"))
        /// shows [A] choose  [Menu] settings, following the device in use. Sizes itself to fit.
        /// </summary>
        internal static RectTransform KeyHints(Transform parent, params (ControlAction action, string words)[] hints)
        {
            var row = UiObject("Key Hints", parent);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;

            var keys = new Object[hints.Length];
            var actions = new int[hints.Length];
            for (int i = 0; i < hints.Length; i++)
            {
                KeyChip(row, hints[i].action, out var keyText);
                keys[i] = keyText;
                actions[i] = (int)hints[i].action;
                if (!string.IsNullOrEmpty(hints[i].words))
                {
                    var words = Label(row, "Words", hints[i].words + (i < hints.Length - 1 ? "    " : ""), 16, Muted);
                    words.textWrappingMode = TextWrappingModes.NoWrap;
                }
            }
            var component = row.gameObject.AddComponent<SniperGame.UI.KeyHints>();
            SetEnumArray(component, "actions", actions);
            SetRefArray(component, "keys", keys);
            return row;
        }

        static void SetEnumArray(Object target, string field, int[] values)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).enumValueIndex = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A row for buttons side by side (each keeps its own width).</summary>
        internal static RectTransform ButtonLine(Transform parent)
        {
            var buttons = UiObject("Buttons", parent);
            var layout = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.MiddleLeft; // key chips sit level with the buttons
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            buttons.gameObject.AddComponent<LayoutElement>().preferredHeight = 54f;
            return buttons;
        }

        /// <summary>A full-screen dim with a centred cream card; returns the card (children stack inside it).</summary>
        internal static RectTransform Screen<T>(Transform canvas, string name, Vector2 size, out T screen) where T : ScreenPanel
        {
            var root = UiObject(name, canvas);
            Stretch(root);
            AddImage(root, null, Dim);
            Hide(root.gameObject.AddComponent<CanvasGroup>()); // hidden in the editor too; the game opens it when needed
            screen = root.gameObject.AddComponent<T>();

            var paper = UiObject("Card", root);
            paper.sizeDelta = size;
            CardBackground(paper);

            // The card stacks its contents top to bottom and grows to fit them (width stays fixed)
            var layout = paper.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(40, 40, 32, 34);
            layout.spacing = 8f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            paper.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return paper;
        }

        /// <summary>
        /// The paper look of every card: cream with a soft darker-paper rim. The rim is the card's own
        /// image; the cream sits inside it, ignored by the card's layout.
        /// </summary>
        internal static void CardBackground(RectTransform cardRect)
        {
            Shape(cardRect, Edge, 22f);
            var fill = UiObject("Paper", cardRect);
            fill.SetAsFirstSibling();
            Stretch(fill);
            fill.offsetMin = new Vector2(3f, 3f);
            fill.offsetMax = new Vector2(-3f, -3f);
            Shape(fill, Cream, 19f);
            fill.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        }

        /// <summary>
        /// A settings line: the name on the left; the slider or switch and its value chip on the right,
        /// always inside the card. A honey band shows behind the line while it's highlighted.
        /// </summary>
        internal static Selectable SettingLine(Transform parent, SettingId id)
        {
            const float right = 10f, gap = 16f;
            // The chip fits "160 °/s" and "100%"; a screen size ("2560 × 1440") gets a wider one and a shorter slider
            float chipWidth = id == SettingId.Resolution ? 124f : 80f;
            float sliderWidth = 186f - (chipWidth - 80f);
            var line = UiObject(id.ToString(), parent);
            line.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;
            var row = line.gameObject.AddComponent<SettingRow>();

            var band = UiObject("Band", line);
            Stretch(band);
            var bandImage = Shape(band, Band, 12f);
            bandImage.enabled = false;
            // A clear catcher, so pointing at the line works while the band is hidden
            var catcher = AddImage(line, null, new Color(1f, 1f, 1f, 0f));
            catcher.raycastTarget = true;

            var label = Label(line, "Label", SettingsBinding.Label(id), 19, Ink);
            var lrt = (RectTransform)label.transform;
            Stretch(lrt);
            lrt.offsetMin = new Vector2(14f, 0f);
            lrt.offsetMax = new Vector2(-(right + chipWidth + gap + 196f), 0f);

            Selectable control;
            if (SettingsBinding.IsOnOff(id))
            {
                var toggle = Toggle(line);
                PlaceRight((RectTransform)toggle.transform, right + chipWidth + gap, 62f, 32f);
                SetRef(row, "toggle", toggle);
                control = toggle;
            }
            else
            {
                var slider = Slider(line);
                PlaceRight((RectTransform)slider.transform, right + chipWidth + gap, sliderWidth, 30f);
                SetRef(row, "slider", slider);
                control = slider;
            }

            // The value, in a little chip
            var chip = UiObject("Value Chip", line);
            PlaceRight(chip, right, chipWidth, 30f);
            Shape(chip, Chip, 9f);
            var value = Label(chip, "Value", "", 16, Ink, FontStyle.Bold);
            Stretch((RectTransform)value.transform);
            value.alignment = TextAlignmentOptions.Center;

            SetInt(row, "setting", (int)id);
            SetRef(row, "valueText", value);
            SetRef(row, "band", bandImage);
            return control;
        }

        /// <summary>Place a child against the right edge: <paramref name="fromRight"/> pixels in, centred vertically.</summary>
        internal static void PlaceRight(RectTransform rt, float fromRight, float width, float height)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = new Vector2(-fromRight, 0f);
            rt.sizeDelta = new Vector2(width, height);
        }

        // ---------- Controls ----------

        /// <summary>
        /// A button with something beside it: a key chip when the prompt is a single "{Action}" token
        /// (e.g. "{Confirm}" → [A]), otherwise a short muted description.
        /// </summary>
        internal static Button ButtonRow(Transform parent, string text, string promptTemplate)
        {
            var row = UiObject($"{text} Row", parent);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 54f;
            var button = Button(row, text, 240f);
            var rt = (RectTransform)button.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = Vector2.zero;

            var token = System.Text.RegularExpressions.Regex.Match(promptTemplate ?? "", @"^\{(\w+)\}$");
            if (token.Success && System.Enum.TryParse(token.Groups[1].Value, out ControlAction action))
            {
                var hints = KeyHints(row, (action, ""));
                hints.anchorMin = hints.anchorMax = hints.pivot = new Vector2(0f, 0.5f);
                hints.anchoredPosition = new Vector2(256f, 0f);
                var fit = hints.gameObject.AddComponent<ContentSizeFitter>();
                fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }
            else
            {
                var prompt = Label(row, "Prompt", "", 17, Muted);
                Place((RectTransform)prompt.transform, 256f, 340f);
                prompt.gameObject.AddComponent<ControlPrompt>().Template = promptTemplate;
            }
            return button;
        }

        internal static Button Button(Transform parent, string text, float width, float height = 52f, int fontSize = 22)
        {
            var rt = UiObject(text, parent);
            rt.sizeDelta = new Vector2(width, height);
            var image = Shape(rt, Color.white, height / 2f); // a pill
            image.raycastTarget = true;
            var button = rt.gameObject.AddComponent<Button>();
            rt.gameObject.AddComponent<SniperGame.Audio.ButtonSound>(); // a soft click
            button.targetGraphic = image;
            button.colors = Colors(Honey);

            var label = Label(rt, "Text", text, fontSize, Ink, FontStyle.Bold);
            Stretch((RectTransform)label.transform);
            label.alignment = TextAlignmentOptions.Center;
            return button;
        }

        /// <summary>A thick rounded track with a honey fill and a round cream knob with a dark rim.</summary>
        internal static Slider Slider(Transform parent, float height = 30f)
        {
            const float knob = 26f;
            var rt = UiObject("Slider", parent);
            var slider = rt.gameObject.AddComponent<Slider>();

            var background = UiObject("Track", rt);
            background.anchorMin = new Vector2(0f, 0.5f);
            background.anchorMax = new Vector2(1f, 0.5f);
            background.sizeDelta = new Vector2(0f, 12f);
            var track = Shape(background, Track, 6f);
            track.raycastTarget = true;

            // Fill and knob travel between the knob's half-widths, so the knob never pokes out of the track
            var fillArea = UiObject("Fill Area", rt);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.offsetMin = new Vector2(knob / 2f, -6f);
            fillArea.offsetMax = new Vector2(-knob / 2f, 6f);
            var fill = UiObject("Fill", fillArea);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0f, 1f);
            fill.offsetMin = new Vector2(-knob / 2f, 0f); // reaches back to the start of the track
            fill.offsetMax = Vector2.zero;
            Shape(fill, Honey, 6f);

            var handleArea = UiObject("Handle Area", rt);
            Stretch(handleArea);
            handleArea.offsetMin = new Vector2(knob / 2f, 0f);
            handleArea.offsetMax = new Vector2(-knob / 2f, 0f);
            var handle = UiObject("Knob", handleArea);
            // The slider stretches the knob to the full height of the slider, so take the difference off to keep it round
            handle.sizeDelta = new Vector2(knob, knob - height);
            var rim = Shape(handle, Ink, knob / 2f);
            rim.raycastTarget = true;
            var middle = UiObject("Middle", handle);
            middle.sizeDelta = new Vector2(knob - 8f, knob - 8f);
            var centre = Shape(middle, Color.white, knob / 2f);

            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = centre; // the knob's middle turns honey when highlighted
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            var colors = ColorBlock.defaultColorBlock;
            colors.normalColor = Cream;
            colors.highlightedColor = Color.Lerp(Cream, Honey, 0.4f);
            colors.selectedColor = Honey;
            colors.pressedColor = Color.Lerp(Honey, Ink, 0.3f);
            slider.colors = colors;
            return slider;
        }

        /// <summary>A pill switch: the knob slides right and the track turns honey when on (see SwitchVisual).</summary>
        internal static Toggle Toggle(Transform parent)
        {
            var rt = UiObject("Switch", parent);
            var toggle = rt.gameObject.AddComponent<Toggle>();
            var track = Shape(rt, Track, 16f);
            track.raycastTarget = true;

            var knob = UiObject("Knob", rt);
            knob.sizeDelta = new Vector2(24f, 24f);
            Shape(knob, Ink, 12f);
            var middle = UiObject("Middle", knob);
            middle.sizeDelta = new Vector2(18f, 18f);
            Shape(middle, Cream, 9f);

            toggle.transition = Selectable.Transition.None; // the row's band shows the highlight
            toggle.targetGraphic = track;
            toggle.graphic = null;
            var visual = rt.gameObject.AddComponent<SwitchVisual>();
            SetRef(visual, "track", track);
            SetRef(visual, "knob", knob);
            return toggle;
        }

        /// <summary>Button colours: a clear darker highlight so the controller's selection is easy to see.</summary>
        internal static ColorBlock Colors(Color baseColor)
        {
            var c = ColorBlock.defaultColorBlock;
            c.normalColor = baseColor;
            c.highlightedColor = Color.Lerp(baseColor, Color.white, 0.25f);
            c.selectedColor = Color.Lerp(baseColor, Ink, 0.35f);
            c.pressedColor = Color.Lerp(baseColor, Ink, 0.5f);
            c.colorMultiplier = 1f;
            return c;
        }

        // ---------- Small helpers ----------

        /// <summary>A crisp TextMeshPro label: Fredoka for big bold titles, Nunito for the rest; wraps, never cut off.</summary>
        internal static TextMeshProUGUI Label(Transform parent, string name, string text, int size, Color color, FontStyle style = FontStyle.Normal)
        {
            var rt = UiObject(name, parent);
            var font = UiFonts.For(size, style, out var fontStyle);
            return UiFonts.AddLabel(rt.gameObject, text, size, color, TextAnchor.MiddleLeft, font, fontStyle);
        }

        internal static void Spacer(Transform parent, float height) =>
            UiObject("Space", parent).gameObject.AddComponent<LayoutElement>().preferredHeight = height;

        /// <summary>Place a child at x (from the left edge), with a width, centred vertically.</summary>
        internal static void Place(RectTransform rt, float x, float width, float height = 40f)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(x, 0f);
            rt.sizeDelta = new Vector2(width, height);
        }

        internal static RectTransform UiObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        internal static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// A sharp rounded shape (card, pill, circle) drawn by a shader instead of a picture, so it never
        /// blurs. Radius in canvas units: half the height = a pill; half the size of a square = a circle.
        /// </summary>
        internal static RoundedRect Shape(RectTransform rt, Color color, float radius, float softness = 0f)
        {
            RoundedMaterial();
            var shape = rt.gameObject.AddComponent<RoundedRect>();
            shape.color = color;
            shape.Radius = radius;
            shape.Softness = softness;
            shape.raycastTarget = false;
            return shape;
        }

        /// <summary>Invisible and not clickable (how every card starts).</summary>
        internal static void Hide(CanvasGroup group)
        {
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
        }

        /// <summary>The material for RoundedRect, kept in Assets/_Game/Resources so the game can always find it.</summary>
        internal static Material RoundedMaterial()
        {
            const string path = "Assets/_Game/Resources/UI_Rounded.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            EnsureFolder("Assets/_Game/Resources");
            material = new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Game/UI/Shaders/RoundedUI.shader")) { name = "UI_Rounded" };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        internal static Image AddImage(RectTransform rt, Sprite sprite, Color color, bool sliced = false)
        {
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            if (sliced) image.type = Image.Type.Sliced;
            return image;
        }
    }
}
