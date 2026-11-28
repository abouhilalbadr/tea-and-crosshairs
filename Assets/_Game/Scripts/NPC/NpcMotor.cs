using UnityEngine;
using UnityEngine.AI;

namespace SniperGame.NPC
{
    /// <summary>
    /// Moves a person around the NavMesh: walk or run to a spot, stop, turn to look at something.
    /// A thin wrapper around Unity's NavMeshAgent so the brain doesn't deal with its details.
    /// Walking is unhurried (they ease into their stride and turn in an arc); running is snappier.
    /// A point they only pass through isn't braked for: they start turning for the next one a step early.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class NpcMotor : MonoBehaviour
    {
        [Tooltip("How fast they turn on the spot, in degrees per second.")]
        [SerializeField] float turnSpeed = 240f;

        // Faster than this (m/s) is running: quicker off the mark and quicker to turn
        const float RunFrom = 2.5f;
        // How close (m) counts as reaching a point they don't stop at, so a corner is rounded instead of pivoted on
        const float PassRadius = 0.9f;

        NavMeshAgent agent;
        float passRadius;

        public float CurrentSpeed => agent.enabled ? agent.speed : 0f;

        void Awake() => agent = GetComponent<NavMeshAgent>();

        /// <summary>
        /// Walk or run to a spot. <paramref name="passingThrough"/>: they carry straight on from it, so they don't
        /// slow down for it and count as there a step early.
        /// </summary>
        public void MoveTo(Vector3 destination, float speed, bool passingThrough = false)
        {
            if (!agent.enabled || !agent.isOnNavMesh) return;
            bool running = speed > RunFrom;
            agent.speed = speed;
            agent.acceleration = running ? 10f : 4f;
            agent.angularSpeed = running ? 420f : 220f;
            agent.autoBraking = !passingThrough;
            passRadius = passingThrough ? PassRadius : 0f;
            agent.isStopped = false;
            agent.SetDestination(destination);
        }

        /// <summary>Change pace on the way (a glance over the shoulder slows a runner for a moment).</summary>
        public void SetSpeed(float speed)
        {
            if (agent.enabled) agent.speed = speed;
        }

        /// <summary>Who gives way when two people meet: lower numbers are walked around (0–99).</summary>
        public void SetPriority(int priority) => agent.avoidancePriority = priority;

        /// <summary>True once they've reached the last destination (or have none).</summary>
        public bool Arrived =>
            !agent.enabled || !agent.isOnNavMesh ||
            (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.1f + passRadius);

        public void Stop()
        {
            if (!agent.enabled || !agent.isOnNavMesh) return;
            agent.isStopped = true;
            agent.ResetPath();
        }

        /// <summary>Turn (on the spot) towards a point. Call every frame while looking.</summary>
        public void Face(Vector3 point)
        {
            Vector3 flat = point - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flat), turnSpeed * Time.deltaTime);
        }

        /// <summary>Jump straight to a spot on the NavMesh (used when respawning).</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            agent.enabled = true;
            agent.Warp(position);
            transform.rotation = rotation;
        }

        /// <summary>Hands the transform over completely (when they drop, so the fall isn't fought).</summary>
        public void Shutdown() => agent.enabled = false;
    }
}
