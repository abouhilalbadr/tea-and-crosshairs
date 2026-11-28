using UnityEngine;
using UnityEngine.UI;

namespace SniperGame.UI
{
    /// <summary>
    /// Draws a classic mil-dot crosshair inside its RectTransform: a fine cross with four dots on each
    /// arm, and thick posts further out. Like most real scopes it stays the same size on screen and is
    /// exact at the highest zoom: at 12x one dot is exactly 1 mil (1 m at 1000 m, 30 cm at 300 m).
    /// At lower zoom each dot covers more (8x: 1.5 mil, 4x: 3 mil). Drawn as a mesh, so it stays sharp.
    /// Make the RectTransform the same size as the scope lens.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class MilDotReticle : MaskableGraphic
    {
        [Tooltip("The zoom at which one dot is exactly one mil.")]
        [SerializeField] float calibratedMagnification = 12f;
        [Tooltip("The unzoomed field of view (must match the ScopeController's Base Fov).")]
        [SerializeField] float baseFov = 60f;
        [Tooltip("Thickness of the fine centre lines, in canvas pixels.")]
        [SerializeField] float thinWidth = 1.6f;
        [Tooltip("Thickness of the heavy outer posts.")]
        [SerializeField] float postWidth = 6f;
        [Tooltip("Where the heavy posts start, in mils from the centre (5 on a classic mil-dot).")]
        [SerializeField] float postStartMils = 5f;
        [SerializeField] float dotDiameter = 4.5f;
        [SerializeField, Range(1, 6)] int dotsPerArm = 4;
        [Tooltip("At night the reticle lights up in this colour, so it shows against the dark.")]
        [SerializeField] Color litColor = new Color(1f, 0.42f, 0.25f);

        Color dayColor;
        bool lit;

        protected override void Awake()
        {
            base.Awake();
            dayColor = color;
        }

        void Update()
        {
            // Illuminated at night (Rain District), plain black by day
            bool night = SniperGame.World.NightSettings.IsNight;
            if (night == lit) return;
            lit = night;
            color = night ? litColor : dayColor;
        }

        /// <summary>True while the reticle is lit for the night.</summary>
        public bool IsLit => lit;

        /// <summary>Distance between dots in canvas pixels: one mil at the calibrated zoom.</summary>
        public float DotSpacingPixels
        {
            get
            {
                float fov = Weapons.ScopeMath.FovForMagnification(baseFov, calibratedMagnification);
                return Weapons.ScopeMath.PixelsPerMil(fov, CanvasHeight);
            }
        }

        /// <summary>How many mils one dot covers at this zoom (1 at 12x, 3 at 4x).</summary>
        public float MilsPerDot(float magnification) => calibratedMagnification / Mathf.Max(1f, magnification);

        /// <summary>Height of the whole canvas in canvas units (1080 with the HUD's scaler, at any resolution).</summary>
        float CanvasHeight
        {
            get
            {
                var root = canvas != null ? canvas.rootCanvas : null;
                return root != null ? ((RectTransform)root.transform).rect.height : 1080f;
            }
        }

        float Radius => Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * 0.5f;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Vector2 c = rectTransform.rect.center;
            float r = Radius;
            float step = DotSpacingPixels;
            float inner = Mathf.Min(r * 0.9f, step * postStartMils);

            // Thin cross through the middle
            AddRect(vh, c, new Vector2(inner * 2f, thinWidth));
            AddRect(vh, c, new Vector2(thinWidth, inner * 2f));

            // Heavy posts on all four sides, from postStart out to the lens edge
            float postLength = r - inner;
            float postMid = inner + postLength * 0.5f;
            AddRect(vh, c + new Vector2(-postMid, 0f), new Vector2(postLength, postWidth));
            AddRect(vh, c + new Vector2(postMid, 0f), new Vector2(postLength, postWidth));
            AddRect(vh, c + new Vector2(0f, -postMid), new Vector2(postWidth, postLength));
            AddRect(vh, c + new Vector2(0f, postMid), new Vector2(postWidth, postLength));

            // Dots along each arm, one mil apart (at the calibrated zoom)
            for (int i = 1; i <= dotsPerArm; i++)
            {
                float d = step * i;
                AddDot(vh, c + new Vector2(d, 0f));
                AddDot(vh, c + new Vector2(-d, 0f));
                AddDot(vh, c + new Vector2(0f, d));
                AddDot(vh, c + new Vector2(0f, -d));
            }
        }

        void AddRect(VertexHelper vh, Vector2 center, Vector2 size)
        {
            Vector2 h = size * 0.5f;
            int start = vh.currentVertCount;
            vh.AddVert(center + new Vector2(-h.x, -h.y), color, Vector2.zero);
            vh.AddVert(center + new Vector2(-h.x, h.y), color, Vector2.zero);
            vh.AddVert(center + new Vector2(h.x, h.y), color, Vector2.zero);
            vh.AddVert(center + new Vector2(h.x, -h.y), color, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start + 2, start + 3, start);
        }

        void AddDot(VertexHelper vh, Vector2 center)
        {
            const int segments = 12;
            float radius = dotDiameter * 0.5f;
            int start = vh.currentVertCount;
            vh.AddVert(center, color, Vector2.zero);
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                vh.AddVert(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, color, Vector2.zero);
            }
            for (int i = 0; i < segments; i++)
                vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % segments);
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            SetVerticesDirty(); // redraw at the new size
        }

        protected override void OnCanvasHierarchyChanged()
        {
            base.OnCanvasHierarchyChanged();
            SetVerticesDirty(); // the dot spacing depends on the canvas height
        }
    }
}
