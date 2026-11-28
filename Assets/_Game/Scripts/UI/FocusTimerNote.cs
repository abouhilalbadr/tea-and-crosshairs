using SniperGame.Mission;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace SniperGame.UI
{
    /// <summary>
    /// On Focus difficulty only: a small note above the HUD card counting down the contract's time
    /// ("Focus · 4:32 left"). Hidden on Calm and Normal. Needs a CanvasGroup on the same object.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class FocusTimerNote : MonoBehaviour
    {
        [SerializeField] TMP_Text label;

        CanvasGroup group;
        int shownSeconds = -1;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
        }

        void Update()
        {
            var mission = MissionManager.Current;
            bool show = mission != null && mission.UsesFocusTimer && mission.ContractRunning && mission.Phase == MissionPhase.Playing;
            group.alpha = show ? 1f : 0f;
            if (!show || label == null) return;

            int seconds = Mathf.Max(0, Mathf.CeilToInt(mission.FocusTimeLeft));
            if (seconds == shownSeconds) return;
            shownSeconds = seconds;
            label.text = $"Focus · {seconds / 60}:{seconds % 60:00} left";
        }
    }
}
