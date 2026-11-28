using SniperGame.Core;
using SniperGame.Player;
using UnityEngine;

namespace SniperGame.Weapons
{
    /// <summary>
    /// Raises the rifle scope (4x / 8x / 12x) and owns the camera's zoom.
    /// Zoom works by narrowing the field of view; the binoculars borrow it for their 6x view.
    /// </summary>
    [DefaultExecutionOrder(-5)] // after AimController, before overlays and sway read the zoom
    public class ScopeController : MonoBehaviour
    {
        [SerializeField] Camera viewCamera;
        [SerializeField] AimController aim;
        [SerializeField] BinocularsController binoculars;

        [Tooltip("Field of view with no zoom, in degrees.")]
        [SerializeField] float baseFov = 60f;
        [SerializeField] float[] zoomLevels = { 4f, 8f, 12f };
        [Tooltip("How fast the zoom catches up. Higher = snappier.")]
        [SerializeField] float zoomSharpness = 12f;

        int zoomIndex;

        /// <summary>True while the rifle scope is up (not the binoculars).</summary>
        public bool IsScoped { get; private set; }

        /// <summary>The zoom level being moved towards (1 = none).</summary>
        public float TargetMagnification { get; private set; } = 1f;

        /// <summary>The zoom on screen right now, smoothed (1 = none).</summary>
        public float CurrentMagnification { get; private set; } = 1f;

        /// <summary>The selected scope zoom (4, 8 or 12), even while the scope is down.</summary>
        public float SelectedScopeZoom => zoomLevels[zoomIndex];

        /// <summary>True once the view is noticeably zoomed (scope or binoculars). Breath holding needs this.</summary>
        public bool IsZoomedIn => CurrentMagnification > 1.5f;

        public float BaseFov => baseFov;

        void Awake()
        {
            if (viewCamera == null) viewCamera = Camera.main;
        }

        void Update()
        {
            var input = GameServices.PlayerInput;
            bool locked = aim != null && aim.Locked;
            bool binocularsUp = binoculars != null && binoculars.IsActive;

            IsScoped = input != null && input.IsScoping && !binocularsUp && !locked;

            if (IsScoped && input.ZoomStep != 0)
                zoomIndex = Mathf.Clamp(zoomIndex + input.ZoomStep, 0, zoomLevels.Length - 1);

            TargetMagnification = binocularsUp ? binoculars.Magnification
                                : IsScoped ? zoomLevels[zoomIndex]
                                : 1f;

            CurrentMagnification = ScopeMath.SmoothMagnification(CurrentMagnification, TargetMagnification, zoomSharpness, Time.unscaledDeltaTime);
            viewCamera.fieldOfView = ScopeMath.FovForMagnification(baseFov, CurrentMagnification);
        }
    }
}
