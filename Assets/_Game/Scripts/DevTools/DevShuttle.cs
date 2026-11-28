using SniperGame.Combat;
using UnityEngine;

namespace SniperGame.DevTools
{
    /// <summary>
    /// TEST ONLY until real NPC routines (step d). Walks an object back and forth along
    /// its own right axis, so there is a moving dummy to track, tag and lead. Stops while it's down.
    /// </summary>
    public class DevShuttle : MonoBehaviour
    {
        [SerializeField] float distance = 12f;
        [Tooltip("Walking speed in metres per second (people stroll at about 1.4).")]
        [SerializeField] float speed = 1.4f;

        Vector3 start;
        Vector3 axis;
        float walked;
        Health health;

        void Start()
        {
            start = transform.position;
            axis = transform.right;
            health = GetComponent<Health>();
        }

        void Update()
        {
            if (health != null && health.IsDead) return;
            walked += speed * Time.deltaTime;
            transform.position = start + axis * Mathf.PingPong(walked, distance);
        }
    }
}
