using UnityEngine;

namespace SniperGame.NPC
{
    /// <summary>
    /// A looping walk: its child objects with a Waypoint component, visited in order and then
    /// back to the first. Drag the children around in the Scene view to change the route.
    /// </summary>
    public class WaypointRoute : MonoBehaviour
    {
        Waypoint[] points;

        public int Count => Points.Length;
        public Waypoint Get(int index) => Points[((index % Count) + Count) % Count];

        Waypoint[] Points => points ??= GetComponentsInChildren<Waypoint>();

        void OnDrawGizmos()
        {
            var all = GetComponentsInChildren<Waypoint>();
            if (all.Length == 0) return;
            for (int i = 0; i < all.Length; i++)
            {
                Vector3 a = all[i].transform.position + Vector3.up * 0.1f;
                Vector3 b = all[(i + 1) % all.Length].transform.position + Vector3.up * 0.1f;
                Gizmos.color = new Color(0.46f, 0.6f, 0.36f);
                Gizmos.DrawLine(a, b);
                Gizmos.color = all[i].IsStillMoment ? new Color(0.7f, 0.23f, 0.18f) : all[i].IdleSeconds > 0f ? new Color(0.89f, 0.63f, 0.31f) : Color.white;
                Gizmos.DrawSphere(a, all[i].IdleSeconds > 0f ? 0.35f : 0.2f);
            }
        }
    }
}
