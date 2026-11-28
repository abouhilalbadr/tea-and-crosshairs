using UnityEngine;

namespace SniperGame.Weapons
{
    /// <summary>
    /// Something hanging that the wind pushes aside: a crane hook on its cable, a lantern on a string,
    /// bunting. It leans downwind from its pivot (the top), further in a stronger wind, and swings a
    /// little with the gusts. Put it on the pivot; the hanging part is below it.
    /// </summary>
    public class WindSway : MonoBehaviour
    {
        [Tooltip("Lean (degrees) per m/s of wind.")]
        [SerializeField] float degreesPerMetre = 4f;
        [SerializeField] float maxLean = 35f;
        [SerializeField] float swing = 3f;

        Quaternion rest;
        float seed;

        /// <summary>How far it leans right now (degrees), for tests.</summary>
        public float Lean { get; private set; }

        void Awake()
        {
            rest = transform.rotation;
            seed = Random.value * 100f;
        }

        void Update()
        {
            var wind = WindManager.Sample(transform.position);
            var flat = new Vector3(wind.x, 0f, wind.z);
            float speed = flat.magnitude;
            float target = Mathf.Min(maxLean, speed * degreesPerMetre) + Mathf.Sin(Time.time * 1.7f + seed) * swing * Mathf.Clamp01(speed / 2f);
            Lean = Mathf.Lerp(Lean, target, 1f - Mathf.Exp(-2f * Time.deltaTime));

            // Tip the hanging part (below the pivot) downwind: rotate about the horizontal axis across the wind
            var axis = speed > 0.01f ? Vector3.Cross(flat / speed, Vector3.up) : Vector3.right;
            transform.rotation = Quaternion.AngleAxis(Lean, axis) * rest;
        }
    }
}
