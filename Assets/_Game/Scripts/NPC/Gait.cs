using UnityEngine;
using UnityEngine.AI;

namespace SniperGame.NPC
{
    /// <summary>
    /// Makes the placeholder people walk instead of glide: legs and arms swing, and the body bobs a little
    /// with each step. With Limp on, the left leg barely swings and the whole body dips and leans on that
    /// side every other step, so you can pick him out by how he moves (Rain District).
    /// Moves the person's own parts (legs, arms, body); they return to rest when he stops.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class Gait : MonoBehaviour
    {
        [SerializeField] bool limp;
        [Tooltip("Metres covered by one step.")]
        [SerializeField] float stepLength = 0.7f;
        [SerializeField] float legSwing = 28f;
        [SerializeField] float armSwing = 20f;
        [SerializeField] float bob = 0.03f;
        [Tooltip("With a limp: how far the body drops (m) and leans (degrees) on the bad leg.")]
        [SerializeField] float limpDip = 0.09f;
        [SerializeField] float limpLean = 9f;

        const float HipHeight = 0.86f, ShoulderHeight = 1.42f;

        NavMeshAgent agent;
        Transform[] parts;
        Vector3[] restPositions;
        Quaternion[] restRotations;
        Transform leftLeg, rightLeg, leftArm, rightArm;
        float phase;
        float amount; // 0 standing → 1 walking, eased

        public bool Limp
        {
            get => limp;
            set => limp = value;
        }

        /// <summary>How far down the body is pushed right now (m): for tests and the dev tools.</summary>
        public float CurrentDip { get; private set; }

        /// <summary>How far the body leans sideways right now (degrees).</summary>
        public float CurrentLean { get; private set; }

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            // The placeholder's own parts (also the hitboxes); a character model has an Animator and walks by itself
            var own = new System.Collections.Generic.List<Transform>();
            foreach (Transform child in transform)
                if (child.GetComponent<Animator>() == null) own.Add(child);
            parts = own.ToArray();
            restPositions = new Vector3[parts.Length];
            restRotations = new Quaternion[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                restPositions[i] = parts[i].localPosition;
                restRotations[i] = parts[i].localRotation;
            }
            leftLeg = transform.Find("Left Leg");
            rightLeg = transform.Find("Right Leg");
            leftArm = transform.Find("Left Arm");
            rightArm = transform.Find("Right Arm");
        }

        void LateUpdate()
        {
            float speed = agent.enabled ? agent.velocity.magnitude : 0f;
            amount = Mathf.MoveTowards(amount, speed > 0.2f ? 1f : 0f, Time.deltaTime * 4f);
            if (amount <= 0f && CurrentDip == 0f) return;
            phase += speed / stepLength * Mathf.PI * Time.deltaTime; // one half-cycle per step

            float swing = Mathf.Sin(phase);
            float step = Mathf.Abs(swing);                 // 0 at mid-stride, 1 at full stride
            bool badStep = limp && swing > 0f;            // every other step lands on the bad (left) leg
            CurrentDip = amount * (bob * (1f - step) + (badStep ? limpDip * step : 0f));
            CurrentLean = amount * (badStep ? limpLean * step : 0f);

            // The whole body: down by the dip, leaning left about the feet
            var lean = Quaternion.AngleAxis(CurrentLean, Vector3.forward);
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] == null || parts[i].parent != transform) continue; // not on him just now (a hat knocked off)
                parts[i].localPosition = lean * restPositions[i] + Vector3.down * CurrentDip;
                parts[i].localRotation = lean * restRotations[i];
            }

            // Legs and arms swing about the hips and shoulders (the bad leg hardly bends)
            float legAngle = swing * legSwing * amount;
            Swing(leftLeg, HipHeight, limp ? -legAngle * 0.3f : -legAngle, lean);
            Swing(rightLeg, HipHeight, legAngle, lean);
            Swing(leftArm, ShoulderHeight, swing * armSwing * amount, lean);
            Swing(rightArm, ShoulderHeight, -swing * armSwing * amount, lean);
        }

        void Swing(Transform limb, float pivotHeight, float degrees, Quaternion lean)
        {
            if (limb == null) return;
            int i = System.Array.IndexOf(parts, limb);
            var turn = Quaternion.AngleAxis(degrees, Vector3.right);
            Vector3 pivot = new Vector3(restPositions[i].x, pivotHeight, 0f);
            Vector3 local = pivot + turn * (restPositions[i] - pivot);
            limb.localPosition = lean * local + Vector3.down * CurrentDip;
            limb.localRotation = lean * turn * restRotations[i];
        }
    }
}
