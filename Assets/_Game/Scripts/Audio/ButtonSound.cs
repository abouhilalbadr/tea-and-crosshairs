using UnityEngine;
using UnityEngine.UI;

namespace SniperGame.Audio
{
    /// <summary>A soft click when this button is pressed (mouse, keyboard or controller).</summary>
    [RequireComponent(typeof(Button))]
    public class ButtonSound : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] float volume = 0.6f;

        void Awake() => GetComponent<Button>().onClick.AddListener(Click);

        void Click()
        {
            var library = SoundPlayer.Library;
            if (library != null) SoundPlayer.Play(library.click, SoundCategory.Menu, volume, pitchJitter: 0.03f);
        }
    }
}
