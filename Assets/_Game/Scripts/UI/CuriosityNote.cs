using SniperGame.Audio;
using SniperGame.Mission;
using TMPro;
using UnityEngine;

namespace SniperGame.UI
{
    /// <summary>
    /// When you spot a curiosity: a soft chime and a little note at the top of the screen
    /// ("Curiosity spotted · A cat asleep on the bus shelter"), which fades away after a few seconds.
    /// Needs a CanvasGroup on the same object.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class CuriosityNote : MonoBehaviour
    {
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text detail;
        [SerializeField] float showSeconds = 4.5f;
        [SerializeField] float fadeSeconds = 0.6f;
        [SerializeField, Range(0f, 1f)] float chimeVolume = 0.7f;

        CanvasGroup group;
        float shownFor = float.MaxValue;

        public bool IsShowing => group != null && group.alpha > 0f;
        public string TitleText => title != null ? title.text : "";

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
        }

        void OnEnable() => CuriositySpotter.Found += Show;
        void OnDisable() => CuriositySpotter.Found -= Show;

        void Show(Curiosity curiosity) => Show($"Curiosity spotted · {curiosity.Title}", "A new page in your journal.");

        /// <summary>The same little note with other words (the comic moments use it).</summary>
        public void Show(string titleText, string detailText)
        {
            title.text = titleText;
            detail.text = detailText;
            shownFor = 0f;
            var library = SoundPlayer.Library;
            if (library != null) SoundPlayer.Play(library.tag, SoundCategory.Menu, chimeVolume, pitchJitter: 0f);
        }

        void Update()
        {
            if (shownFor > showSeconds + fadeSeconds) return;
            shownFor += Time.unscaledDeltaTime;
            float fadeIn = Mathf.Clamp01(shownFor / fadeSeconds);
            float fadeOut = Mathf.Clamp01((showSeconds + fadeSeconds - shownFor) / fadeSeconds);
            group.alpha = Mathf.Min(fadeIn, fadeOut);
        }
    }
}
