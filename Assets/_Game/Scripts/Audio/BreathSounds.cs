using SniperGame.Weapons;
using UnityEngine;

namespace SniperGame.Audio
{
    /// <summary>A soft breath in when you start holding your breath, and out when you let go (or run out).</summary>
    public class BreathSounds : MonoBehaviour
    {
        [SerializeField] BreathController breath;
        [SerializeField, Range(0f, 1f)] float volume = 0.45f;
        [Tooltip("Breathing out after running out of breath is a little louder.")]
        [SerializeField, Range(0f, 1f)] float windedVolume = 0.65f;

        bool wasHolding;

        void Update()
        {
            bool holding = breath.IsHolding;
            if (holding == wasHolding) return;
            wasHolding = holding;

            var library = SoundPlayer.Library;
            if (library == null) return;
            if (holding) SoundPlayer.Play(library.breathIn, SoundCategory.Effects, volume);
            else SoundPlayer.Play(library.breathOut, SoundCategory.Effects, breath.IsWinded ? windedVolume : volume);
        }
    }
}
