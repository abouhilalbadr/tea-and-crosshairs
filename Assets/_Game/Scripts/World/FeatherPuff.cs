using UnityEngine;

namespace SniperGame.World
{
    /// <summary>
    /// A few loose feathers: they burst outwards, lose their speed at once and then drift down, rocking and
    /// turning, until they fade from interest and are cleared away. Made with <see cref="Burst"/>.
    /// </summary>
    public class FeatherPuff : MonoBehaviour
    {
        const string FeatherPath = "Comic/Feather";
        const float Lifetime = 7f;
        const float FallSpeed = 0.55f;

        Transform[] feathers;
        Vector3[] velocities;
        Vector3[] spins;
        float[] offsets;
        float age;

        /// <summary>Lets go of <paramref name="count"/> feathers at a point, carried a little along <paramref name="carry"/>.</summary>
        public static FeatherPuff Burst(Vector3 at, Vector3 carry, int count = 6)
        {
            var prefab = Resources.Load<GameObject>(FeatherPath);
            if (prefab == null) return null;

            var puff = new GameObject("Feathers").AddComponent<FeatherPuff>();
            puff.transform.position = at;
            puff.feathers = new Transform[count];
            puff.velocities = new Vector3[count];
            puff.spins = new Vector3[count];
            puff.offsets = new float[count];
            for (int i = 0; i < count; i++)
            {
                var feather = Instantiate(prefab, at, Random.rotation, puff.transform).transform;
                feather.localScale *= Random.Range(0.8f, 1.3f);
                puff.feathers[i] = feather;
                puff.velocities[i] = Random.onUnitSphere * Random.Range(1.2f, 3f) + carry;
                puff.spins[i] = Random.onUnitSphere * Random.Range(120f, 320f);
                puff.offsets[i] = Random.value * 10f;
            }
            return puff;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            if (age > Lifetime)
            {
                Destroy(gameObject);
                return;
            }

            for (int i = 0; i < feathers.Length; i++)
            {
                // The burst dies away in a fraction of a second; after that only the slow rocking fall is left
                velocities[i] = Vector3.Lerp(velocities[i], Vector3.down * FallSpeed, 1f - Mathf.Exp(-5f * dt));
                float sway = Mathf.Sin(age * 2.3f + offsets[i]);
                Vector3 drift = new Vector3(sway, 0f, Mathf.Cos(age * 1.7f + offsets[i])) * 0.25f;
                feathers[i].position += (velocities[i] + drift) * dt;
                feathers[i].Rotate(spins[i] * (dt * Mathf.Lerp(1f, 0.25f, Mathf.Clamp01(age))), Space.Self);
            }
        }
    }
}
