using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace SniperGame.UI
{
    /// <summary>
    /// A full-screen colour that fades in and out, with an optional caption in the middle
    /// (used to show the vantage point name while moving). Needs a CanvasGroup on the same object.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ScreenFader : MonoBehaviour
    {
        [SerializeField] TMP_Text caption;

        CanvasGroup group;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
        }

        public void SetCaption(string text)
        {
            if (caption != null) caption.text = text;
        }

        /// <summary>Fades to the given opacity (0 = clear, 1 = covered). Ignores pause/slow motion.</summary>
        public IEnumerator FadeTo(float alpha, float seconds)
        {
            float start = group.alpha;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.SmoothStep(start, alpha, t / seconds);
                yield return null;
            }
            group.alpha = alpha;
        }
    }
}
