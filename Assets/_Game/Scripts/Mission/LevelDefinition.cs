using SniperGame.NPC;
using UnityEngine;

namespace SniperGame.Mission
{
    /// <summary>
    /// Everything about one contract that isn't the scene itself: the dossier, the target,
    /// wind, the long-shot distance for the stamp, and the Focus-difficulty timer.
    /// One asset per level in Assets/_Game/Data/Levels. Edit it in the Inspector.
    /// </summary>
    [CreateAssetMenu(menuName = "SniperGame/Level Definition", fileName = "Level")]
    public class LevelDefinition : ScriptableObject
    {
        [Header("Dossier")]
        public string title = "Rooftop Training";
        public string location = "A closed-off city street";
        public string timeOfDay = "Golden hour";
        public TargetProfile target;
        [Tooltip("Optional: a second target. The contract is done once both are down.")]
        public TargetProfile secondTarget;
        [Tooltip("Optional: a last word from Mara, added to the journal page when this contract is finished (the story's final chapter).")]
        [TextArea(2, 6)]
        public string closingNote = "";
        [TextArea(3, 8)]
        public string briefing ="Mara: \"Take your time. Find the man in the dossier, wait for him to stand still, and take one calm shot.\"";

        [Header("Wind")]
        [Range(0f, 12f)] public float windSpeed;
        [Tooltip("Compass direction the wind blows towards, in degrees.")]
        [Range(0f, 360f)] public float windDirection = 90f;
        [Range(0f, 1f)] public float windGusts = 0.3f;

        [Header("Stamps and challenges")]
        [Tooltip("A kill shot at least this far earns the Long shot stamp.")]
        public float longShotDistance = 250f;
        [Tooltip("Optional extra goals (two per story level), shown in the dossier and checked at the end.")]
        public Challenge[] challengeRules = new Challenge[0];

        /// <summary>"Victor Lane", or "The Dealer & The Buyer" for a contract with two targets.</summary>
        public string TargetNames
        {
            get
            {
                string first = target != null ? target.targetName : "The target";
                return secondTarget != null ? $"{first} & {secondTarget.targetName}" : first;
            }
        }

        /// <summary>The dossier's description: one line per target.</summary>
        public string TargetDescriptions
        {
            get
            {
                string first = target != null ? target.description : "";
                return secondTarget != null ? $"{first}\n{secondTarget.description}" : first;
            }
        }

        /// <summary>The challenges as the dossier shows them.</summary>
        public string[] ChallengeTexts
        {
            get
            {
                if (challengeRules == null) return new string[0];
                var texts = new string[challengeRules.Length];
                for (int i = 0; i < texts.Length; i++) texts[i] = challengeRules[i].Describe(target != null ? target.targetName : "");
                return texts;
            }
        }

        [Header("Calm and Focus")]
        [Tooltip("After the target escapes, seconds until the town calms and his routine restarts.")]
        public float calmDownSeconds = 60f;
        [Tooltip("Focus difficulty only: seconds before the target leaves for good.")]
        public float focusTimerSeconds = 360f;
    }
}
