using UnityEngine;

namespace SniperGame.NPC
{
    /// <summary>
    /// One stop on a WaypointRoute. If Idle Seconds is above 0, the person waits here facing
    /// this object's blue (forward) arrow: looking in a shop window, sitting on a bench, on the phone.
    /// </summary>
    public class Waypoint : MonoBehaviour
    {
        [Tooltip("How long to stop here. 0 = walk straight past.")]
        [SerializeField] float idleSeconds;
        [Tooltip("The target's still moment (e.g. the bus shelter). A suspicious target skips it.")]
        [SerializeField] bool stillMoment;

        public float IdleSeconds => idleSeconds;
        public bool IsStillMoment => stillMoment;
    }
}
