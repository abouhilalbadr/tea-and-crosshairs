using UnityEngine;

namespace SniperGame.Safehouse
{
    /// <summary>What happens when you choose an object in the safehouse.</summary>
    public enum HotspotKind
    {
        Map,      // choose a contract
        Journal,  // your journal pages
        Radio,    // music and settings for sound
        Kettle,   // put the kettle on (just for the cosy feeling)
        Door      // call it a day (quit)
    }

    /// <summary>
    /// An object in the safehouse you can choose: the map, the journal, the radio, the kettle, the door.
    /// When it's highlighted it lifts a little and brightens. Put it on the object's root; all the
    /// renderers below it light up together, so a Blender model can replace the placeholder shapes.
    /// </summary>
    public class SafehouseHotspot : MonoBehaviour
    {
        [SerializeField] HotspotKind kind;
        [SerializeField] string displayName = "Object";
        [Tooltip("The line under the name, e.g. \"Choose a contract\".")]
        [SerializeField] string hint = "";
        [SerializeField] float liftWhenHighlighted = 0.02f;
        [SerializeField, Range(1f, 2f)] float brighten = 1.2f;

        Renderer[] renderers;
        Color[][] baseColors; // per renderer, per material (a Blender model has several colours in one mesh)
        MaterialPropertyBlock block;
        Vector3 restPosition;
        float glow;      // 0..1, eased
        bool highlighted;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public HotspotKind Kind => kind;
        public string DisplayName => displayName;
        public string Hint => hint;
        public bool IsHighlighted => highlighted;

        void Awake()
        {
            // The object itself, not effects like the kettle's steam (which would make its button far too big)
            renderers = System.Array.FindAll(GetComponentsInChildren<Renderer>(), r => !(r is ParticleSystemRenderer));
            baseColors = new Color[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
            {
                var mats = renderers[i].sharedMaterials;
                baseColors[i] = new Color[mats.Length];
                for (int m = 0; m < mats.Length; m++)
                    baseColors[i][m] = mats[m] != null && mats[m].HasProperty(BaseColor) ? mats[m].GetColor(BaseColor) : Color.white;
            }
            block = new MaterialPropertyBlock();
            restPosition = transform.localPosition;
        }

        public void SetHighlighted(bool on) => highlighted = on;

        /// <summary>The object's size on screen, for the invisible button that sits over it.</summary>
        public Bounds WorldBounds
        {
            get
            {
                if (renderers == null || renderers.Length == 0) return new Bounds(transform.position, Vector3.one * 0.2f);
                var bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                return bounds;
            }
        }

        void Update()
        {
            float goal = highlighted ? 1f : 0f;
            if (Mathf.Approximately(glow, goal)) return;
            glow = Mathf.MoveTowards(glow, goal, Time.unscaledDeltaTime * 6f);
            float eased = Mathf.SmoothStep(0f, 1f, glow);

            transform.localPosition = restPosition + Vector3.up * liftWhenHighlighted * eased;
            for (int i = 0; i < renderers.Length; i++)
                for (int m = 0; m < baseColors[i].Length; m++)
                {
                    renderers[i].GetPropertyBlock(block, m);
                    block.SetColor(BaseColor, baseColors[i][m] * Mathf.Lerp(1f, brighten, eased));
                    renderers[i].SetPropertyBlock(block, m);
                }
        }
    }
}
