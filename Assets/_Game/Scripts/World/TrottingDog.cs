using UnityEngine;

namespace SniperGame.World
{
    /// <summary>
    /// The dog of the street gags: its legs trot in step with how fast it is being moved, its body bobs, its tail
    /// wags and the string of sausages in its mouth swings behind. Whoever uses it moves it and sets
    /// <see cref="Speed"/>. The prefab is Resources/Comic/Dog (made by ComicBuilder from Models/Town/Dog).
    /// </summary>
    public class TrottingDog : MonoBehaviour
    {
        [SerializeField] Transform body;
        [Tooltip("Front left, front right, back left, back right.")]
        [SerializeField] Transform[] legs = new Transform[4];
        [SerializeField] Transform tail;
        [SerializeField] Transform sausages;
        [Tooltip("Strides for every metre it covers.")]
        [SerializeField] float stridesPerMetre = 1.5f;
        [SerializeField] float legSwing = 34f;

        Quaternion[] legRest;
        Quaternion tailRest, sausagesRest;
        Vector3 bodyRest;
        float stride;

        /// <summary>Metres a second it is being moved at (0 = standing, with only the tail going).</summary>
        public float Speed { get; set; }

        void Awake()
        {
            legRest = new Quaternion[legs.Length];
            for (int i = 0; i < legs.Length; i++) legRest[i] = legs[i].localRotation;
            tailRest = tail.localRotation;
            sausagesRest = sausages.localRotation;
            bodyRest = body.localPosition;
        }

        void Update()
        {
            stride += Time.deltaTime * Speed * stridesPerMetre;
            float swing = Mathf.Sin(stride * 2f * Mathf.PI) * legSwing * Mathf.Clamp01(Speed);
            for (int i = 0; i < legs.Length; i++)
            {
                bool leads = i == 0 || i == 3; // a trot: the diagonal pairs move together
                legs[i].localRotation = legRest[i] * Quaternion.Euler(leads ? swing : -swing, 0f, 0f);
            }
            body.localPosition = bodyRest + Vector3.up * (Mathf.Abs(Mathf.Sin(stride * 2f * Mathf.PI)) * 0.02f * Mathf.Clamp01(Speed));
            tail.localRotation = tailRest * Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 22f) * 28f);
            sausages.localRotation = sausagesRest * Quaternion.Euler(Mathf.Sin(stride * 4f * Mathf.PI) * 10f, Mathf.Sin(stride * 2f * Mathf.PI) * 14f, 0f);
        }
    }
}
