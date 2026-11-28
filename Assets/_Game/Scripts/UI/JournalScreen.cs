using System;
using System.Collections.Generic;
using SniperGame.Core;
using SniperGame.Mission;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace SniperGame.UI
{
    /// <summary>
    /// The journal page at the end of a contract: a short note about the shot and the stamps
    /// earned, like a scrapbook entry. "Back to the safehouse" goes home; "Play again" restarts the contract.
    /// </summary>
    public class JournalScreen : ScreenPanel
    {
        [SerializeField] TMP_Text date;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text body;
        [Tooltip("Stamp badges are copied from this (inactive) template into its parent row.")]
        [SerializeField] Graphic stampTemplate;
        [SerializeField] Button continueButton;
        [SerializeField] Button homeButton;

        [SerializeField] Color stampColor = new Color(0.89f, 0.63f, 0.31f);
        [SerializeField] Color messyColor = new Color(0.75f, 0.42f, 0.35f);

        readonly List<GameObject> badges = new List<GameObject>();
        Action onContinue;

        /// <summary>The text of the last page shown (handy for tests).</summary>
        public string BodyText => body != null ? body.text : "";

        protected override void Awake()
        {
            base.Awake();
            stampTemplate.gameObject.SetActive(false);
            continueButton.onClick.AddListener(Continue);
            if (homeButton != null) homeButton.onClick.AddListener(GoHome);
        }

        void GoHome()
        {
            if (!IsOpen) return;
            Close();
            SceneFlow.GoHome();
        }

        public void Show(JournalPage page, Action continueAction)
        {
            onContinue = continueAction;
            date.text = page.date;
            title.text = page.levelTitle;
            body.text = Describe(page);
            ShowStamps(page.stamps);
            Open();
        }

        public static string Describe(JournalPage page)
        {
            var lines = new List<string>();
            if (page.targetDown)
            {
                string kind = page.headshot ? "a headshot" : "a body shot";
                string shots = page.shotsFired == 1 ? "1 shot" : $"{page.shotsFired} shots";
                lines.Add($"{page.targetName}, {Mathf.RoundToInt(page.shotDistance)} m, {kind}. {shots} fired.");
            }
            else
            {
                lines.Add($"{page.targetName} got away this time.");
            }
            lines.Add($"Watched for {StampRules.Duration(page.secondsWatched)}.");
            lines.Add(page.calmness);
            if (page.notes != null) lines.AddRange(page.notes);
            if (page.stamps.Count == 0) lines.Add("No stamps today. There's always tomorrow.");
            return string.Join("\n", lines);
        }

        void ShowStamps(List<Stamp> stamps)
        {
            foreach (var badge in badges) Destroy(badge);
            badges.Clear();

            foreach (var stamp in stamps)
            {
                var badge = Instantiate(stampTemplate, stampTemplate.transform.parent);
                badge.gameObject.SetActive(true);
                badge.color = stamp == Stamp.Messy ? messyColor : stampColor;
                badge.GetComponentInChildren<TMP_Text>().text = StampRules.Title(stamp);
                badges.Add(badge.gameObject);
            }
        }

        void Continue()
        {
            if (!IsOpen) return;
            Close();
            onContinue?.Invoke();
        }
    }
}
