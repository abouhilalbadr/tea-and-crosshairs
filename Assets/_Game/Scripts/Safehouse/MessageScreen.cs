using System;
using SniperGame.UI;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace SniperGame.Safehouse
{
    /// <summary>
    /// A small card with a title, a few lines and one or two buttons, e.g. "Call it a day?"
    /// [Head out] [Stay a while]. The second button closes the card when it has no action.
    /// </summary>
    public class MessageScreen : ScreenPanel
    {
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text body;
        [SerializeField] Button primaryButton;
        [SerializeField] Button secondaryButton;

        Action primaryAction, secondaryAction;

        public string BodyText => body.text;
        public Button PrimaryButton => primaryButton;
        public Button SecondaryButton => secondaryButton;

        protected override void Awake()
        {
            base.Awake();
            primaryButton.onClick.AddListener(() => Answer(primaryAction));
            secondaryButton.onClick.AddListener(() => Answer(secondaryAction));
        }

        /// <summary>Show the card. Leave <paramref name="secondaryLabel"/> empty for a single button.</summary>
        public void Show(string heading, string text, string primaryLabel, Action onPrimary,
            string secondaryLabel = "", Action onSecondary = null)
        {
            title.text = heading;
            body.text = text;
            SetLabel(primaryButton, primaryLabel);
            primaryAction = onPrimary;
            secondaryButton.gameObject.SetActive(!string.IsNullOrEmpty(secondaryLabel));
            SetLabel(secondaryButton, secondaryLabel);
            secondaryAction = onSecondary;
            Open();
        }

        static void SetLabel(Button button, string text) => button.GetComponentInChildren<TMP_Text>().text = text;

        void Answer(Action action)
        {
            if (!IsOpen) return;
            Close();
            action?.Invoke();
        }
    }
}
