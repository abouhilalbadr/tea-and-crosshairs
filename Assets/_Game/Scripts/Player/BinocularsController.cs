using SniperGame.Core;
using SniperGame.NPC;
using UnityEngine;

namespace SniperGame.Player
{
    /// <summary>
    /// Binoculars: press Binoculars to raise or lower them. They zoom 6x, the rifle can't fire
    /// while they're up, and Fire tags the person under the crosshair (a marker that shows through walls).
    /// </summary>
    [DefaultExecutionOrder(-6)] // before ScopeController, which reads IsActive
    public class BinocularsController : MonoBehaviour
    {
        [SerializeField] AimController aim;
        [SerializeField] AimTargetProbe probe;
        [SerializeField] float magnification = 6f;

        public bool IsActive { get; private set; }
        public float Magnification => magnification;

        void Update()
        {
            var input = GameServices.PlayerInput;
            if (input == null) return;

            // Moving between vantage points lowers them
            if (aim != null && aim.Locked)
            {
                IsActive = false;
                return;
            }

            if (input.BinocularsPressed)
                IsActive = !IsActive;

            if (IsActive && input.FirePressed)
                TryTag();
        }

        void TryTag()
        {
            if (probe == null || probe.Hitbox == null) return;
            var person = probe.Hitbox.GetComponentInParent<Taggable>();
            if (person != null) person.Tag();
        }
    }
}
