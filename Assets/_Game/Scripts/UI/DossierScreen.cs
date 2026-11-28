using System;
using SniperGame.Mission;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace SniperGame.UI
{
    /// <summary>
    /// The briefing card shown before a contract: who the target is, what he looks like,
    /// Mara's note, the optional challenges and the controls. "Begin" starts watching.
    /// </summary>
    public class DossierScreen : ScreenPanel
    {
        [SerializeField] TMP_Text heading;
        [SerializeField] TMP_Text setting;
        [SerializeField] TMP_Text targetName;
        [SerializeField] TMP_Text description;
        [SerializeField] TMP_Text briefing;
        [SerializeField] TMP_Text challenges;
        [SerializeField] Button beginButton;

        Action onBegin;

        protected override void Awake()
        {
            base.Awake();
            beginButton.onClick.AddListener(Begin);
        }

        public void Show(LevelDefinition level, Action begin)
        {
            onBegin = begin;
            if (level != null)
            {
                heading.text = $"Contract · {level.title}";
                setting.text = $"{level.location} · {level.timeOfDay}";
                targetName.text = level.target != null ? level.TargetNames : "Unknown";
                description.text = level.TargetDescriptions;
                briefing.text = level.briefing;
                challenges.text = level.ChallengeTexts.Length > 0
                    ? "Optional: " + string.Join(" · ", level.ChallengeTexts)
                    : "";
            }
            Open();
        }

        /// <summary>Close the dossier and start (the Begin button calls this).</summary>
        public void Begin()
        {
            if (!IsOpen) return;
            Close();
            onBegin?.Invoke();
        }
    }
}
