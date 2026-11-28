using UnityEngine;

namespace SniperGame.Vehicles
{
    /// <summary>
    /// A place on a VehiclePath where a convoy stops for a while (a police checkpoint). Put it beside the
    /// road: the convoy's lead car stops level with it. Passengers can get out here (CarPassenger).
    /// </summary>
    public class VehicleStop : MonoBehaviour
    {
        [Tooltip("What the place is called, e.g. \"the checkpoint\" (passengers and dossiers use this).")]
        [SerializeField] string label = "the checkpoint";
        [SerializeField] float seconds = 15f;

        public string Label => label;
        public float Seconds => seconds;

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.86f, 0.36f, 0.30f);
            Gizmos.DrawWireCube(transform.position + Vector3.up, new Vector3(0.6f, 2f, 0.6f));
        }
    }
}
