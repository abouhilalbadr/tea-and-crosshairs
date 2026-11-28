using UnityEngine;

namespace SniperGame.NPC
{
    /// <summary>
    /// Marks this person as the contract's target. Applies the profile's clothing on start,
    /// and says where he hides when alarmed (cover) and where he runs when the alert is full (exit).
    /// </summary>
    public class TargetData : MonoBehaviour
    {
        [SerializeField] TargetProfile profile;
        [Tooltip("Where he waits when the town is alarmed. Empty = he keeps to his route.")]
        [SerializeField] Transform cover;
        [Tooltip("Where he escapes to at full alert.")]
        [SerializeField] NpcExit escapeExit;

        public TargetProfile Profile => profile;
        public Transform Cover => cover;
        public NpcExit EscapeExit => escapeExit;

        void Awake() => ApplyOutfit();

        /// <summary>Make this person the target at runtime (the daily contract picks someone new each day).</summary>
        public void Assign(TargetProfile newProfile, Transform newCover, NpcExit exit)
        {
            profile = newProfile;
            cover = newCover;
            escapeExit = exit;
            ApplyOutfit();
        }

        void ApplyOutfit()
        {
            if (profile == null) return;
            var appearance = GetComponent<NpcAppearance>();
            if (appearance != null) appearance.Apply(profile.Outfit);
            var gait = GetComponent<Gait>();
            if (gait != null && profile.limp) gait.Limp = true;
        }
    }
}
