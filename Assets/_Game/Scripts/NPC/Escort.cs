using UnityEngine;
using UnityEngine.AI;

namespace SniperGame.NPC
{
    /// <summary>
    /// A bodyguard who keeps close to the person he protects (The Dam's Broker). The four of them stand
    /// on a ring around him that slowly swings back and forth, so from any one position the gaps between
    /// them open and close: wait for a gap. The ring is laid out along <see cref="axis"/> (the dam crest),
    /// and each place on it is moved onto walkable ground, so nobody steps through the railing.
    /// When the protected person drops, the guard stops escorting and his own brain takes over.
    /// </summary>
    [RequireComponent(typeof(NpcMotor), typeof(NpcBrain))]
    public class Escort : MonoBehaviour
    {
        [SerializeField] NpcBrain protectee;
        [Tooltip("His place on the ring, in degrees (0 = ahead along the axis, 90 = to the side the axis's right points).")]
        [SerializeField] float slotAngle;
        [Tooltip("The walkway's direction (flat, world space).")]
        [SerializeField] Vector3 axis = Vector3.right;
        [Tooltip("Ring size along the walkway and across it (m).")]
        [SerializeField] float alongRadius = 1.5f;
        [SerializeField] float acrossRadius = 1.6f;
        [Tooltip("How far the ring swings either way (degrees) and how long one swing takes (s).")]
        [SerializeField] float swingDegrees = 40f;
        [SerializeField] float swingSeconds = 9f;
        [SerializeField] float catchUpSpeed = 2.4f;

        NpcMotor motor;
        NpcBrain brain;

        public NpcBrain Protectee => protectee;

        /// <summary>Where the ring would put him right now.</summary>
        public Vector3 Slot
        {
            get
            {
                float swing = swingDegrees * Mathf.Sin(Time.time * 2f * Mathf.PI / Mathf.Max(0.1f, swingSeconds));
                float a = (slotAngle + swing) * Mathf.Deg2Rad;
                Vector3 along = new Vector3(axis.x, 0f, axis.z).normalized;
                Vector3 across = Vector3.Cross(Vector3.up, along); // the axis's right
                Vector3 centre = protectee.transform.position;
                Vector3 slot = centre + along * (Mathf.Cos(a) * alongRadius) + across * (Mathf.Sin(a) * acrossRadius);
                // Stay where people can walk (never through the railing): the nearest point on the NavMesh
                return NavMesh.SamplePosition(slot, out var hit, 3f, NavMesh.AllAreas) ? hit.position : centre;
            }
        }

        void Awake()
        {
            motor = GetComponent<NpcMotor>();
            brain = GetComponent<NpcBrain>();
        }

        void Update()
        {
            if (protectee == null || protectee.IsDown || protectee.IsHidden || brain.IsDown) return;
            if (brain.State == NpcState.Looking) return; // turned to look at something: his brain has him for a moment

            Vector3 slot = Slot;
            float gap = Vector3.Distance(transform.position, slot);
            float hisSpeed = protectee.GetComponent<NpcMotor>().CurrentSpeed; // walking, or running for the helicopter
            if (gap > 0.15f) motor.MoveTo(slot, Mathf.Clamp(gap * 2.5f, 0.6f, catchUpSpeed + hisSpeed));
            else
            {
                motor.Stop();
                motor.Face(transform.position + protectee.transform.forward); // look where he looks
            }
        }
    }
}
