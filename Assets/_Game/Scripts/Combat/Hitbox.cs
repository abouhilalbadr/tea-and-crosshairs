using UnityEngine;

namespace SniperGame.Combat
{
    public enum HitboxRegion
    {
        Head,
        Torso,
        Limb
    }

    /// <summary>
    /// Marks a collider as part of a person's body. Put it on each body-part collider
    /// (head, torso, arms, legs) of an NPC prefab. Bullets pass their damage to the
    /// Health on a parent object; the aim slowdown also uses it.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Hitbox : MonoBehaviour
    {
        [SerializeField] HitboxRegion region = HitboxRegion.Torso;

        Health health;

        public HitboxRegion Region => region;

        /// <summary>The Health this body part belongs to (null for props).</summary>
        public Health Health => health;

        void Awake() => health = GetComponentInParent<Health>();

        public DamageOutcome ApplyHit(DamageInfo info)
        {
            info.Region = region;
            return health != null ? health.TakeDamage(info) : DamageOutcome.NoHealth;
        }
    }
}
