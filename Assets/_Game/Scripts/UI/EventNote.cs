using SniperGame.Mission;
using UnityEngine;
using TMPro;

namespace SniperGame.UI
{
    /// <summary>
    /// A small note at the top of the bottom-left stack for levels with a timed moment:
    /// "The toast · in 1:12", "The toast · now", then the applause; or the gala's handover. Hidden in levels without one.
    /// Needs a CanvasGroup on the same object.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class EventNote : MonoBehaviour
    {
        [SerializeField] TMP_Text label;

        CanvasGroup group;

        /// <summary>What the note says right now (empty when hidden).</summary>
        public string Text => label != null && group.alpha > 0f ? label.text : "";

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
        }

        void Update()
        {
            var toast = ToastEvent.Current;
            var handover = HandoverEvent.Current;
            var mission = MissionManager.Current;
            bool show = (toast != null || handover != null) && mission != null && mission.ContractRunning && mission.Phase == MissionPhase.Playing;
            group.alpha = show ? 1f : 0f;
            if (!show || label == null) return;

            string text = toast != null ? toast.NoteText : handover.NoteText;
            if (label.text != text) label.text = text;
        }
    }
}
