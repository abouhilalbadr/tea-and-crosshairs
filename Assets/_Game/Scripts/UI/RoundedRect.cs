using UnityEngine;
using UnityEngine.UI;

namespace SniperGame.UI
{
    /// <summary>
    /// A UI shape with rounded corners (a card, a pill-shaped button, a round knob), drawn by the
    /// "SniperGame/UI/Rounded" shader. It has no picture behind it, so its edges stay sharp at any
    /// screen size or zoom. Set the radius in canvas units: half the height makes a pill, half the
    /// size of a square makes a circle. Softness blurs the edge outwards (for shadows).
    /// Works with buttons, sliders and colour fades like an ordinary Image.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class RoundedRect : MaskableGraphic
    {
        [SerializeField] float radius = 20f;
        [SerializeField] float softness;

        static Material sharedMaterial;

        public float Radius
        {
            get => radius;
            set { radius = value; SetVerticesDirty(); }
        }

        public float Softness
        {
            get => softness;
            set { softness = value; SetVerticesDirty(); }
        }

        /// <summary>The material with the rounded-shape shader (from Assets/_Game/Resources, so builds include it).</summary>
        public override Material defaultMaterial
        {
            get
            {
                if (sharedMaterial == null) sharedMaterial = Resources.Load<Material>("UI_Rounded");
                return sharedMaterial != null ? sharedMaterial : base.defaultMaterial;
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            // The shape's size and radius travel in the extra texture channels; the canvas must pass them on
            var root = canvas != null ? canvas.rootCanvas : null;
            if (root != null)
                root.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = GetPixelAdjustedRect();
            var halfSize = new Vector2(rect.width, rect.height) * 0.5f;
            var centre = rect.center;
            float grow = softness + 2f; // a little room outside the edge for the smoothing and the softness

            var corners = new[]
            {
                new Vector2(-halfSize.x - grow, -halfSize.y - grow),
                new Vector2(-halfSize.x - grow, halfSize.y + grow),
                new Vector2(halfSize.x + grow, halfSize.y + grow),
                new Vector2(halfSize.x + grow, -halfSize.y - grow)
            };
            foreach (var local in corners)
            {
                var v = UIVertex.simpleVert;
                v.position = centre + local;
                v.color = color;
                v.uv0 = new Vector4(local.x, local.y, 0f, 0f);
                v.uv1 = new Vector4(halfSize.x, halfSize.y, 0f, 0f);
                v.uv2 = new Vector4(radius, softness, 0f, 0f);
                vh.AddVert(v);
            }
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            SetVerticesDirty();
        }
#endif
    }
}
