using System.Collections.Generic;
using SniperGame.Audio;
using SniperGame.Mission;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SniperGame.UI
{
    /// <summary>
    /// The journal book in the safehouse: an open book with two pages side by side. The first page
    /// sums up your journal; after it comes one page per contract, oldest first, then one page per
    /// curiosity you've spotted. It opens on your
    /// latest pages. Turn pages with LB / RB (L1 / R1, Q / E) or the Earlier / Later buttons; Back closes it.
    /// </summary>
    public class JournalBook : ScreenPanel
    {
        [SerializeField] BookPageView leftPage;
        [SerializeField] BookPageView rightPage;
        [SerializeField] TMP_Text pageLabel;
        [SerializeField] Button earlierButton;
        [SerializeField] Button laterButton;
        [SerializeField] Button backButton;
        [Tooltip("How long the pages take to fade in after a turn (real seconds).")]
        [SerializeField] float turnSeconds = 0.18f;

        List<BookPage> pages = new List<BookPage>();
        CanvasGroup leftGroup, rightGroup;
        float fade = 1f;

        /// <summary>Which pair of pages is open: 0 = the first two pages.</summary>
        public int Spread { get; private set; }
        public int SpreadCount => Mathf.Max(1, (pages.Count + 1) / 2);
        public int PageCount => pages.Count;
        public BookPageView Left => leftPage;
        public BookPageView Right => rightPage;

        protected override void Awake()
        {
            base.Awake();
            leftGroup = leftPage.GetComponent<CanvasGroup>();
            rightGroup = rightPage.GetComponent<CanvasGroup>();
            earlierButton.onClick.AddListener(() => Turn(-1));
            laterButton.onClick.AddListener(() => Turn(1));
            backButton.onClick.AddListener(Hide);
        }

        /// <summary>Open the book on the latest pages.</summary>
        public void Show()
        {
            var save = SniperGame.Core.SaveStore.Data;
            pages = JournalBookPages.Build(JournalStore.LoadAll(), save.curiositiesFound, save.curiosityDates, CuriosityCatalog.Instance,
                StoryProgress.IsComplete(save));
            Spread = SpreadCount - 1;
            Refresh(animate: false);
            Open();
            Select(earlierButton.interactable ? earlierButton : backButton);
        }

        public void Hide()
        {
            if (IsOpen) Close();
        }

        /// <summary>Turn the page: -1 = earlier, +1 = later. Does nothing past the first or last page.</summary>
        public void Turn(int step)
        {
            int next = Mathf.Clamp(Spread + step, 0, SpreadCount - 1);
            if (next == Spread) return;
            Spread = next;
            Refresh(animate: true);
            var library = SoundPlayer.Library;
            if (library != null) SoundPlayer.Play(library.page, SoundCategory.Menu, 0.5f);
        }

        void Update()
        {
            if (!IsOpen) return;
            int step = MenuInput.ShoulderStep(); // LB / RB, or Q / E
            if (step != 0) Turn(step);

            if (fade < 1f)
            {
                fade = Mathf.MoveTowards(fade, 1f, Time.unscaledDeltaTime / Mathf.Max(0.01f, turnSeconds));
                if (leftGroup != null) leftGroup.alpha = fade;
                if (rightGroup != null) rightGroup.alpha = fade;
            }
        }

        void Refresh(bool animate)
        {
            int first = Spread * 2;
            leftPage.Show(PageAt(first));
            rightPage.Show(PageAt(first + 1));

            int last = Mathf.Min(first + 2, pages.Count);
            pageLabel.text = last > first + 1 ? $"Pages {first + 1}–{last} of {pages.Count}" : $"Page {first + 1} of {pages.Count}";

            earlierButton.interactable = Spread > 0;
            laterButton.interactable = Spread < SpreadCount - 1;
            // Never leave the highlight on a button that just stopped working
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected == earlierButton.gameObject && !earlierButton.interactable) Select(laterButton.interactable ? laterButton : backButton);
            if (selected == laterButton.gameObject && !laterButton.interactable) Select(earlierButton.interactable ? earlierButton : backButton);

            fade = animate ? 0f : 1f;
            if (leftGroup != null) leftGroup.alpha = fade;
            if (rightGroup != null) rightGroup.alpha = fade;
        }

        BookPage PageAt(int index) => index >= 0 && index < pages.Count ? pages[index] : null;

        static void Select(Selectable selectable)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(selectable.gameObject);
        }
    }
}
