using UnityEngine;
using UnityEngine.UI;

namespace SniperGame.UI
{
    /// <summary>
    /// Makes a Toggle look like a little pill switch: the knob slides right and the track turns
    /// honey when it's on. Works while the game is paused (uses real time).
    /// </summary>
    [RequireComponent(typeof(Toggle))]
    public class SwitchVisual : MonoBehaviour
    {
        [SerializeField] Graphic track;
        [SerializeField] RectTransform knob;
        [SerializeField] Color offColor = new Color(0.82f, 0.74f, 0.61f);
        [SerializeField] Color onColor = new Color(0.89f, 0.63f, 0.31f);
        [Tooltip("How far the knob sits left/right of the centre.")]
        [SerializeField] float travel = 15f;

        Toggle toggle;
        float position; // 0 = off, 1 = on

        void Awake() => toggle = GetComponent<Toggle>();

        void OnEnable()
        {
            position = toggle.isOn ? 1f : 0f; // no slide when a menu opens
            Apply();
        }

        void Update()
        {
            float goal = toggle.isOn ? 1f : 0f;
            if (Mathf.Approximately(position, goal)) return;
            position = Mathf.MoveTowards(position, goal, Time.unscaledDeltaTime * 8f);
            Apply();
        }

        void Apply()
        {
            float eased = Mathf.SmoothStep(0f, 1f, position);
            if (knob != null) knob.anchoredPosition = new Vector2(Mathf.Lerp(-travel, travel, eased), 0f);
            if (track != null) track.color = Color.Lerp(offColor, onColor, eased);
        }
    }
}
