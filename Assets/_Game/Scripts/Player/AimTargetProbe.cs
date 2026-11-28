using SniperGame.Combat;
using UnityEngine;

namespace SniperGame.Player
{
    /// <summary>
    /// Casts a ray from the centre of the view every frame and remembers what it hits.
    /// Feeds the aim slowdown (over a person?), the binocular tagging and the HUD distance.
    /// </summary>
    [DefaultExecutionOrder(-20)] // before AimController, which reads IsOverTarget
    public class AimTargetProbe : MonoBehaviour
    {
        [SerializeField] Camera viewCamera;
        [SerializeField] float maxDistance = 1500f;
        [Tooltip("Layers the ray can hit. Walls block it, so the slowdown never works through cover.")]
        [SerializeField] LayerMask layers = ~0;

        /// <summary>True when the ray hit anything within range.</summary>
        public bool HasHit { get; private set; }

        /// <summary>Metres to whatever is under the crosshair (only valid when HasHit).</summary>
        public float Distance { get; private set; }

        /// <summary>The body part under the crosshair, or null.</summary>
        public Hitbox Hitbox { get; private set; }

        public bool IsOverTarget => Hitbox != null;

        void Awake()
        {
            if (viewCamera == null) viewCamera = Camera.main;
        }

        void Update()
        {
            Ray ray = viewCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            // The rangefinder reads through windows, to whoever is behind them
            HasHit = Physics.Raycast(ray, out RaycastHit hit, maxDistance, layers & SniperGame.Combat.GlassPane.SeeThroughMask, QueryTriggerInteraction.Collide);
            Distance = HasHit ? hit.distance : 0f;
            Hitbox = HasHit && hit.collider.TryGetComponent(out Hitbox hitbox) ? hitbox : null;
        }
    }
}
