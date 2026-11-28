using SniperGame.Mission;
using SniperGame.NPC;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace SniperGame.UI
{
    /// <summary>
    /// A small cream note above the HUD card that tells you how the street is feeling, since the alert
    /// meter itself is never shown: heads turning, people hiding, the target running, and a countdown
    /// while the street calms down after an escape. Quiet moments show nothing.
    /// Needs a CanvasGroup on the same object.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class StreetMoodNote : MonoBehaviour
    {
        [SerializeField] TMP_Text label;
        [Tooltip("How long a passing message stays (messages about hiding or escaping stay while it lasts).")]
        [SerializeField] float showSeconds = 6f;
        [SerializeField] float fadeSeconds = 0.8f;

        CanvasGroup group;
        AlertState lastState = AlertState.Calm;
        float shownAt = float.NegativeInfinity;
        bool stays;
        bool countingDown;

        /// <summary>The message on the note right now (empty when hidden).</summary>
        public string Message { get; private set; } = "";

        public bool IsShowing => group != null && group.alpha > 0.01f;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
        }

        void OnEnable()
        {
            AlertManager.StateChanged += OnStateChanged;
            AlertManager.TargetGotAway += OnTargetGotAway;
            AlertManager.TownCalmed += OnTownCalmed;
        }

        void OnDisable()
        {
            AlertManager.StateChanged -= OnStateChanged;
            AlertManager.TargetGotAway -= OnTargetGotAway;
            AlertManager.TownCalmed -= OnTownCalmed;
        }

        /// <summary>The target still on his feet (with two targets, the one left); null once every target is down.</summary>
        static NpcBrain StandingTarget
        {
            get
            {
                foreach (var npc in NpcBrain.All)
                    if (npc.IsTarget && !npc.IsDown) return npc;
                return null;
            }
        }

        static string TargetName
        {
            get
            {
                var target = StandingTarget;
                return target != null && target.Target.Profile != null ? target.Target.Profile.targetName : "The target";
            }
        }

        void OnStateChanged(AlertState state)
        {
            bool rising = state > lastState;
            lastState = state;
            if (countingDown) return; // the escape countdown has the note until the street is calm

            if (rising)
            {
                // Once the target is down there's nobody left to hide or run: the note only talks about the people
                bool targetStanding = StandingTarget != null;
                switch (state)
                {
                    case AlertState.Suspicious:
                        Show("Heads turn. The street heard something.", false);
                        break;
                    case AlertState.Alarmed:
                    case AlertState.Full when !targetStanding:
                        Show(targetStanding
                            ? $"People are running for the doorways and {TargetName} is hiding. Stay quiet and the street will settle."
                            : "People are running for the doorways. Stay quiet and the street will settle.", true);
                        break;
                    case AlertState.Full:
                        Show($"{TargetName} is making a run for it!", true);
                        break;
                }
            }
            else
            {
                switch (state)
                {
                    case AlertState.Suspicious:
                        Show("The street is starting to settle.", false);
                        break;
                    case AlertState.Calm:
                        Show("All calm again. Everyone is back on their way.", false);
                        break;
                }
            }
        }

        void OnTargetGotAway()
        {
            countingDown = true;
            stays = true;
            shownAt = Time.unscaledTime;
        }

        void OnTownCalmed()
        {
            countingDown = false;
            Show(StandingTarget != null ? $"All calm again. {TargetName} is back on the usual walk." : "All calm again. Everyone is back on their way.", false);
        }

        void Show(string message, bool stayWhileItLasts)
        {
            Message = message;
            if (label != null) label.text = message;
            stays = stayWhileItLasts;
            shownAt = Time.unscaledTime;
        }

        void Update()
        {
            var alert = AlertManager.Current;
            if (countingDown && alert != null)
            {
                int seconds = Mathf.CeilToInt(alert.CalmDownRemaining);
                string message = $"{TargetName} slipped away. The street will be calm again in {seconds} s, then the usual walk starts over.";
                if (message != Message)
                {
                    Message = message;
                    if (label != null) label.text = message;
                }
            }

            // "Staying" messages last while the street is still alarmed (or the countdown runs)
            bool stillRelevant = countingDown || (stays && alert != null && alert.State >= AlertState.Alarmed);
            float age = Time.unscaledTime - shownAt;
            float alpha = stillRelevant || age < showSeconds ? 1f : Mathf.Clamp01(1f - (age - showSeconds) / fadeSeconds);
            group.alpha = Message.Length > 0 ? alpha : 0f;
        }
    }
}
