using UnityEngine;

namespace SniperGame.Mission
{
    /// <summary>
    /// A little scene hidden around a level (a cat asleep on a roof, washing on a line). Keep the
    /// scope or binoculars on it for a moment to spot it: it then gets a page in your journal.
    /// Put it on the scene's root; the words come from the CuriosityCatalog by id.
    /// </summary>
    public class Curiosity : MonoBehaviour
    {
        [SerializeField] string id = "new-curiosity";
        [Tooltip("How close to the centre of the crosshair it counts as \"looking at it\", in metres around this point.")]
        [SerializeField] float radius = 1.5f;

        public string Id => id;
        public float Radius => radius;
        public Vector3 Centre => transform.position;

        public CuriosityCatalog.Entry Entry => CuriosityCatalog.Instance != null ? CuriosityCatalog.Instance.Find(id) : null;
        public string Title => Entry != null ? Entry.title : id;

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.89f, 0.63f, 0.31f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
