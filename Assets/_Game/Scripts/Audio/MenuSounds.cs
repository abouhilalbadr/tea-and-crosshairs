using SniperGame.NPC;
using SniperGame.UI;
using UnityEngine;

namespace SniperGame.Audio
{
    /// <summary>
    /// A soft paper sound when a card opens (dossier, notes, pause, journal) and a little chime when
    /// the binoculars tag someone. Button clicks are played by ButtonSound on each button.
    /// </summary>
    public class MenuSounds : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] float pageVolume = 0.6f;
        [SerializeField, Range(0f, 1f)] float tagVolume = 0.5f;

        void OnEnable()
        {
            UiScreens.ScreenOpened += OnScreenOpened;
            Taggable.TaggedSomeone += OnTagged;
        }

        void OnDisable()
        {
            UiScreens.ScreenOpened -= OnScreenOpened;
            Taggable.TaggedSomeone -= OnTagged;
        }

        void OnScreenOpened()
        {
            var library = SoundPlayer.Library;
            if (library != null) SoundPlayer.Play(library.page, SoundCategory.Menu, pageVolume);
        }

        void OnTagged(Taggable _)
        {
            var library = SoundPlayer.Library;
            if (library != null) SoundPlayer.Play(library.tag, SoundCategory.Menu, tagVolume, pitchJitter: 0.02f);
        }
    }
}
