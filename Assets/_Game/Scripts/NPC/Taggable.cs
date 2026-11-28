using System;
using System.Collections.Generic;
using UnityEngine;

namespace SniperGame.NPC
{
    /// <summary>
    /// Lets the binoculars tag this person. Tagged people get a marker that shows
    /// through walls (drawn by the HUD's TagMarkers). Put it on the NPC's root object.
    /// </summary>
    public class Taggable : MonoBehaviour
    {
        [Tooltip("Where the marker floats, relative to this object (about a hand above the head).")]
        [SerializeField] Vector3 markerOffset = new Vector3(0f, 2.2f, 0f);

        static readonly List<Taggable> tagged = new List<Taggable>();

        /// <summary>Everyone tagged right now (disabled or destroyed people drop out).</summary>
        public static IReadOnlyList<Taggable> AllTagged => tagged;

        /// <summary>Raised when someone gets tagged (for a sound or a journal note later).</summary>
        public static event Action<Taggable> TaggedSomeone;

        public bool IsTagged { get; private set; }
        public Vector3 MarkerPosition => transform.position + markerOffset;

        public void Tag()
        {
            if (IsTagged) return;
            IsTagged = true;
            if (isActiveAndEnabled) tagged.Add(this);
            TaggedSomeone?.Invoke(this);
        }

        void OnEnable()
        {
            if (IsTagged && !tagged.Contains(this)) tagged.Add(this);
        }

        void OnDisable() => tagged.Remove(this);

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            tagged.Clear();
            TaggedSomeone = null;
        }
    }
}
