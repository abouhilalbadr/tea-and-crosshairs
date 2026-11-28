using System.Collections;
using SniperGame.Core;
using SniperGame.Mission;
using SniperGame.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace SniperGame.Safehouse
{
    /// <summary>
    /// The safehouse, the game's main menu: a cosy room seen from a fixed view. Choose an object
    /// with the mouse, or move between them with the stick / arrow keys and press Confirm:
    ///  map → contracts, journal → the journal book, radio → music, kettle → tea, door → quit.
    /// Esc / Menu opens the settings. The mouse stays free here; aiming is off.
    /// </summary>
    public class SafehouseMenu : MonoBehaviour
    {
        [SerializeField] HotspotButton[] hotspots = new HotspotButton[0];
        [SerializeField] TMP_Text captionName;
        [SerializeField] TMP_Text captionHint;
        [SerializeField] MapScreen map;
        [SerializeField] RadioScreen radio;
        [SerializeField] MessageScreen message;
        [SerializeField] SettingsScreen settings;
        [SerializeField] JournalBook book;
        [SerializeField] Button settingsButton;
        [SerializeField] ParticleSystem kettleSteam;
        [SerializeField] float steamSeconds = 6f;

        GameObject lastSelected;
        bool kettleOn, teaReady;

        public static SafehouseMenu Current { get; private set; }

        public MapScreen Map => map;
        public RadioScreen Radio => radio;
        public MessageScreen Message => message;
        public SettingsScreen Settings => settings;
        public JournalBook Book => book;
        public bool TeaReady => teaReady;

        void OnEnable()
        {
            Current = this;
            UiScreens.Changed += OnScreensChanged;
        }

        void OnDisable()
        {
            if (Current == this) Current = null;
            UiScreens.Changed -= OnScreensChanged;
        }

        IEnumerator Start()
        {
            settingsButton.onClick.AddListener(() => settings.Show());
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            yield return null; // let the hotspot buttons find their place on screen first
            GameServices.PlayerInput?.SetGameplayEnabled(false); // no aiming here, only menus (Pause still works)
            if (hotspots.Length > 0) Select(hotspots[0].gameObject);
        }

        void Update()
        {
            var input = GameServices.PlayerInput;
            // Esc / Menu opens Settings, but not with the same press that just closed a card (that's Back)
            if (input != null && input.PausePressed && !UiScreens.AnyOpen && !UiScreens.JustClosed) settings.Show();

            // Remember what was highlighted, to come back to it when a card closes
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected != null && !UiScreens.AnyOpen) lastSelected = selected;
        }

        /// <summary>Choosing an object (clicked, or Confirm on the highlighted one).</summary>
        public void Choose(SafehouseHotspot hotspot)
        {
            if (hotspot == null || UiScreens.AnyOpen) return;
            switch (hotspot.Kind)
            {
                case HotspotKind.Map: map.Show(); break;
                case HotspotKind.Radio: radio.Show(); break;
                case HotspotKind.Journal: book.Show(); break;
                case HotspotKind.Kettle: PutTheKettleOn(hotspot); break;
                case HotspotKind.Door:
                    // "Stay" is the first button and what Back does, so a double tap never quits by accident
                    message.Show("Call it a day?", "Your journal and progress are saved.\nSee you tomorrow.",
                        "Stay a while", null, "Head out", Quit);
                    break;
            }
        }

        public void ShowCaption(SafehouseHotspot hotspot)
        {
            captionName.text = hotspot.DisplayName;
            captionHint.text = hotspot.Kind == HotspotKind.Kettle && kettleOn ? (teaReady ? "Tea's ready. Take your time." : "The kettle's on…")
                : hotspot.Hint;
        }

        void PutTheKettleOn(SafehouseHotspot kettle)
        {
            if (kettleOn && !teaReady) return;
            StartCoroutine(Brew(kettle));
        }

        IEnumerator Brew(SafehouseHotspot kettle)
        {
            kettleOn = true;
            teaReady = false;
            if (kettleSteam != null) kettleSteam.Play();
            ShowCaption(kettle);
            yield return new WaitForSecondsRealtime(steamSeconds);
            if (kettleSteam != null) kettleSteam.Stop();
            teaReady = true;
            if (kettle.IsHighlighted) ShowCaption(kettle);
        }

        void OnScreensChanged()
        {
            // A card closed: put the highlight back on the object you came from
            if (!UiScreens.AnyOpen && lastSelected != null && lastSelected.activeInHierarchy) Select(lastSelected);
        }

        static void Select(GameObject go)
        {
            if (EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(go);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode(); // in the Editor, "head out" stops Play Mode
#else
            Application.Quit();
#endif
        }

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;
    }
}
