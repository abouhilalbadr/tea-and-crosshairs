using SniperGame.Player;
using SniperGame.Weapons;
using UnityEngine;

namespace SniperGame.UI
{
    public enum OpticView
    {
        RifleScope,  // shown while the scope is up
        Binoculars,  // shown while the binoculars are up
        NakedEye     // shown when neither is up (the small aiming dot)
    }

    /// <summary>
    /// Shows one optic's screen overlay (lens mask + vignette + reticle) and fades it in and out.
    /// The mask image is sized to the screen height; two black side panels cover the rest
    /// on wide screens. Needs a CanvasGroup on the same object.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ScopeOverlay : MonoBehaviour
    {
        [SerializeField] OpticView view = OpticView.RifleScope;
        [SerializeField] ScopeController scope;
        [SerializeField] BinocularsController binoculars;

        [Header("Layout (leave empty for the aiming dot)")]
        [Tooltip("The lens mask image, anchored in the centre.")]
        [SerializeField] RectTransform mask;
        [Tooltip("Width ÷ height of the mask image (1 for the scope, 2 for the binoculars).")]
        [SerializeField] float maskAspect = 1f;
        [SerializeField] RectTransform leftFill;
        [SerializeField] RectTransform rightFill;

        [Tooltip("How fast it fades, in full fades per second.")]
        [SerializeField] float fadeSpeed = 8f;

        CanvasGroup group;
        RectTransform area;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.alpha = 0f;
            area = (RectTransform)transform;
        }

        void LateUpdate()
        {
            bool scopeUp = scope != null && scope.IsScoped;
            bool binocularsUp = binoculars != null && binoculars.IsActive;
            bool show = view switch
            {
                OpticView.RifleScope => scopeUp,
                OpticView.Binoculars => binocularsUp,
                _ => !scopeUp && !binocularsUp && (scope == null || !scope.IsZoomedIn)
            };

            group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, fadeSpeed * Time.unscaledDeltaTime);
            if (group.alpha > 0f) Layout();
        }

        void Layout()
        {
            if (mask == null) return;
            float height = area.rect.height;
            float width = height * maskAspect;
            mask.sizeDelta = new Vector2(width, height);

            // +2 px overlap so no bright seam shows between the mask and the side panels
            float side = Mathf.Max(0f, (area.rect.width - width) * 0.5f) + 2f;
            if (leftFill != null) leftFill.sizeDelta = new Vector2(side, 0f);
            if (rightFill != null) rightFill.sizeDelta = new Vector2(side, 0f);
        }
    }
}
