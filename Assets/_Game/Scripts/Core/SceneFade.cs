using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SniperGame.Core
{
    /// <summary>
    /// The soft change between places (7f): the picture and the sound fade to a warm dark brown, the next scene
    /// loads, and it fades back in. Made on first use and kept across scenes. Clicks are blocked only while it
    /// darkens, so the new scene is usable as soon as it shows.
    /// </summary>
    public class SceneFade : MonoBehaviour
    {
        const float OutSeconds = 0.35f;
        const float InSeconds = 0.6f;
        static readonly Color Cover = new Color(0.13f, 0.10f, 0.08f);

        static SceneFade instance;
        CanvasGroup group;
        bool busy;

        /// <summary>Fades out, loads <paramref name="scene"/>, fades back in. A second call while one is under way is ignored.</summary>
        public static void To(string scene)
        {
            if (instance == null) instance = Create();
            if (!instance.busy) instance.StartCoroutine(instance.Run(scene));
        }

        static SceneFade Create()
        {
            var go = new GameObject("Scene Fade");
            DontDestroyOnLoad(go);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000; // over every menu and the HUD
            var fade = go.AddComponent<SceneFade>();
            fade.group = go.AddComponent<CanvasGroup>();
            fade.group.alpha = 0f;
            fade.group.blocksRaycasts = false;
            fade.group.interactable = false;

            var cover = new GameObject("Cover").AddComponent<Image>();
            cover.transform.SetParent(go.transform, false);
            cover.color = Cover;
            var rect = cover.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return fade;
        }

        IEnumerator Run(string scene)
        {
            busy = true;
            group.blocksRaycasts = true;
            yield return FadeTo(1f, OutSeconds);
            SceneManager.LoadScene(scene);
            yield return null; // the new scene is in
            group.blocksRaycasts = false;
            yield return FadeTo(0f, InSeconds);
            busy = false;
        }

        /// <summary>Fades the cover (and, the other way, the sound). Ignores pause and slow motion.</summary>
        IEnumerator FadeTo(float alpha, float seconds)
        {
            float start = group.alpha;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.SmoothStep(start, alpha, t / seconds);
                AudioListener.volume = 1f - group.alpha;
                yield return null;
            }
            group.alpha = alpha;
            AudioListener.volume = 1f - alpha;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
            AudioListener.volume = 1f;
        }

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;
    }
}
