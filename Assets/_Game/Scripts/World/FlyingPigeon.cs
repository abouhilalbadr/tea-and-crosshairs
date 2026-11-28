using UnityEngine;

namespace SniperGame.World
{
    /// <summary>
    /// A pigeon in the air: beats its wings (in game time, so slow motion slows them too) and can be flustered,
    /// which makes it rock from side to side for a moment. Whoever uses it moves it; this only makes it look alive.
    /// The prefab is Resources/Comic/FlyingPigeon (made by ComicBuilder from Models/Town/FlyingPigeon).
    /// </summary>
    public class FlyingPigeon : MonoBehaviour
    {
        [SerializeField] Transform body;
        [SerializeField] Transform leftWing;
        [SerializeField] Transform rightWing;
        [SerializeField] float beatsPerSecond = 7f;
        [Tooltip("How far the wings swing above and below level, in degrees.")]
        [SerializeField] float upAngle = 55f;
        [SerializeField] float downAngle = 40f;
        [Tooltip("The body rises and sinks this much (m) against each beat.")]
        [SerializeField] float bob = 0.015f;

        Quaternion leftRest, rightRest;
        Vector3 bodyRest;
        float beat;
        float fluster;

        void Awake()
        {
            leftRest = leftWing.localRotation;
            rightRest = rightWing.localRotation;
            bodyRest = body.localPosition;
            beat = Random.value;
        }

        /// <summary>A fright: quicker wings and a rocking body that settle over about a second.</summary>
        public void Fluster() => fluster = 1f;

        void Update()
        {
            float dt = Time.deltaTime;
            fluster = Mathf.MoveTowards(fluster, 0f, dt * 0.9f);
            beat += dt * beatsPerSecond * (1f + fluster * 0.8f);

            // The downstroke is quicker than the upstroke, as on a real bird
            float swing = Mathf.Sin(2f * Mathf.PI * beat + 0.5f * Mathf.Sin(2f * Mathf.PI * beat));
            float angle = swing > 0f ? swing * upAngle : swing * downAngle;
            leftWing.localRotation = leftRest * Quaternion.Euler(0f, 0f, -angle);
            rightWing.localRotation = rightRest * Quaternion.Euler(0f, 0f, angle);

            float rock = fluster * 38f * Mathf.Sin(Time.time * 19f);
            body.localRotation = Quaternion.Euler(0f, 0f, rock);
            body.localPosition = bodyRest - Vector3.up * (swing * bob);
        }
    }
}
