using UnityEngine;

namespace SniperGame.Vehicles
{
    /// <summary>Marks a wheel's collider as a tyre of its car (bullets that land on it count as tyre hits).</summary>
    [RequireComponent(typeof(Collider))]
    public class Tyre : MonoBehaviour
    {
        Vehicle vehicle;

        public Vehicle Vehicle => vehicle != null ? vehicle : vehicle = GetComponentInParent<Vehicle>();
    }
}
