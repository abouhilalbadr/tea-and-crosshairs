using System;
using SniperGame.Input;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace SniperGame.UI
{
    /// <summary>
    /// A short note card from Mara between phases ("Phase 2 · Moving targets ..."). Gameplay waits
    /// while it's open; Continue carries on.
    /// </summary>
    public class NoteScreen : ScreenPanel
    {
        [SerializeField] TMP_Text heading;
        [SerializeField] TMP_Text body;
        [SerializeField] Button continueButton;

        Action onContinue;

        protected override void Awake()
        {
            base.Awake();
            continueButton.onClick.AddListener(Continue);
        }

        public void Show(string title, string text, Action continueAction)
        {
            heading.text = title;
            body.text = ControlLabels.Format(text, ActiveDeviceTracker.Current); // "{Scope}" → "LT" etc.
            onContinue = continueAction;
            Open();
        }

        /// <summary>Close the note (the Continue button calls this).</summary>
        public void Continue()
        {
            if (!IsOpen) return;
            Close();
            onContinue?.Invoke();
        }
    }
}
