using SniperGame.Combat;
using UnityEngine;

namespace SniperGame.NPC
{
    /// <summary>
    /// Slides a training dummy back and forth along a rail at walking pace, so you can practise
    /// leading a moving target. Put it on the dummy, as a child of the rail: it travels from its
    /// start position along the rail's right (red) axis (its own, if it has no parent).
    /// Stops while the dummy is down.
    /// </summary>
    public class RailMover : MonoBehaviour
    {
        [Tooltip("Length of the rail in metres.")]
        [SerializeField] float length = 10f;
        [Tooltip("Speed in metres per second (1.4 = a brisk walk).")]
        [SerializeField] float speed = 1.4f;

        Vector3 start;
        Vector3 axis;
        float travelled;
        Health health;
        Vector3 lastPosition;

        /// <summary>Current velocity in m/s (zero while down).</summary>
        public Vector3 Velocity { get; private set; }

        void Awake()
        {
            start = transform.position;
            axis = transform.parent != null ? transform.parent.right : transform.right;
            health = GetComponent<Health>();
            lastPosition = start;
        }

        void Update()
        {
            if (health != null && health.IsDead)
            {
                Velocity = Vector3.zero;
                return;
            }
            travelled += speed * Time.deltaTime;
            transform.position = start + axis * Mathf.PingPong(travelled, length);
            Velocity = Time.deltaTime > 0f ? (transform.position - lastPosition) / Time.deltaTime : Vector3.zero;
            lastPosition = transform.position;
        }

        void OnDrawGizmos()
        {
            Vector3 from = Application.isPlaying ? start : transform.position;
            Vector3 dir = Application.isPlaying ? axis : (transform.parent != null ? transform.parent.right : transform.right);
            Gizmos.color = new Color(0.89f, 0.63f, 0.31f);
            Gizmos.DrawLine(from, from + dir * length);
        }
    }
}
