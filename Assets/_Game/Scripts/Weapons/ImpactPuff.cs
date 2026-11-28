using UnityEngine;

namespace SniperGame.Weapons
{
    /// <summary>
    /// Where a bullet lands. On walls and ground: a dust puff that pops up, swells and shrinks away.
    /// On a person: no blood, just a soft burst of cloth flecks and a little cloud of lint puffing
    /// out of the clothes, drifting down as they fade. Hides itself when done.
    /// </summary>
    public class ImpactPuff : MonoBehaviour
    {
        [SerializeField] float size = 0.6f;
        [SerializeField] float seconds = 0.7f;
        [Tooltip("The dust ball (hidden for hits on people).")]
        [SerializeField] GameObject dust;
        [Tooltip("The cloth flecks for hits on people (a particle system that bursts once).")]
        [SerializeField] ParticleSystem flecks;

        float age;
        float lifetime;
        bool showDust;

        /// <summary>A puff for a hit on a wall or the ground.</summary>
        public void Play(Vector3 point, Vector3 normal) => Play(point, normal, -normal, false);

        /// <param name="direction">The way the bullet was flying (nudges the flecks that way).</param>
        /// <param name="person">True for a hit on a person or a dummy: flecks instead of the dust ball.</param>
        public void Play(Vector3 point, Vector3 normal, Vector3 direction, bool person)
        {
            showDust = !person || flecks == null;
            transform.position = point + normal * (size * 0.25f);
            transform.rotation = Quaternion.identity;
            transform.localScale = showDust ? Vector3.zero : Vector3.one;
            if (dust != null) dust.SetActive(showDust);
            age = 0f;
            lifetime = showDust ? seconds : 1.2f;
            gameObject.SetActive(true);

            if (!showDust)
            {
                // Burst out of the clothes back towards the shooter (so you see it through the scope), tipped a
                // little up and nudged along the bullet so the flecks float off before settling
                Vector3 along = direction.sqrMagnitude > 0.0001f ? direction.normalized : -normal;
                flecks.transform.rotation = Quaternion.LookRotation((normal + Vector3.up * 0.4f + along * 0.2f).normalized);
                flecks.Clear(true);
                flecks.Play(true);
            }
        }

        void Update()
        {
            age += Time.deltaTime;
            float t = age / lifetime;
            if (t >= 1f)
            {
                gameObject.SetActive(false);
                return;
            }
            if (!showDust) return; // the particles fade themselves

            // Fast swell, slow fade: a quick pop that lingers a moment
            float scale = Mathf.Sin(Mathf.Sqrt(t) * Mathf.PI) * size;
            transform.localScale = Vector3.one * scale;
        }
    }
}
