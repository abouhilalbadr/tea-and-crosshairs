using SniperGame.Combat;
using UnityEngine;

namespace SniperGame.Weapons
{
    /// <summary>
    /// How the rifle's bullet flies and how hard it hits. Edit the asset in
    /// Assets/_Game/Data/Weapons in the Inspector; changes apply on the next shot.
    /// </summary>
    [CreateAssetMenu(menuName = "SniperGame/Ballistics Profile", fileName = "Ballistics")]
    public class BallisticsProfile : ScriptableObject
    {
        [Header("Flight")]
        [Tooltip("Bullet speed leaving the barrel, in metres per second.")]
        public float muzzleSpeed = 850f;
        [Tooltip("Air drag. Bigger = slows down faster. 0.0006 loses about a quarter of the speed by 500 m.")]
        public float dragPerMetre = 0.0006f;
        public float gravity = 9.81f;
        [Tooltip("At this distance the bullet lands exactly on the crosshair. Closer it hits a little high, further it drops.")]
        public float zeroDistance = 100f;
        [Tooltip("Bullets that fly longer than this without hitting anything are removed.")]
        public float maxFlightSeconds = 4f;

        [Header("Damage (a normal person has 100 health)")]
        public float headDamage = 400f;
        public float torsoDamage = 120f;
        public float limbDamage = 45f;

        public float DamageFor(HitboxRegion region) => region switch
        {
            HitboxRegion.Head => headDamage,
            HitboxRegion.Torso => torsoDamage,
            _ => limbDamage
        };
    }
}
