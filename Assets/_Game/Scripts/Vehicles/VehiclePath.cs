using System.Collections.Generic;
using UnityEngine;

namespace SniperGame.Vehicles
{
    /// <summary>
    /// A road for cars: a smooth curve through the child points (in order), usually a loop. The curve is
    /// a Catmull-Rom spline, sampled every half metre, so cars can ask "where am I after d metres, and
    /// which way am I facing?" and "how sharp is the bend here?".
    /// </summary>
    public class VehiclePath : MonoBehaviour
    {
        [SerializeField] bool loop = true;
        [SerializeField] float sampleSpacing = 0.5f;

        readonly List<Vector3> samples = new List<Vector3>();
        readonly List<float> distances = new List<float>();

        public bool Loop => loop;

        /// <summary>The length of the road in metres.</summary>
        public float Length { get; private set; }

        void Awake() => Build();

        /// <summary>Recalculate the curve from the child points (called on Awake).</summary>
        public void Build()
        {
            samples.Clear();
            distances.Clear();
            var points = new List<Vector3>();
            foreach (Transform child in transform) points.Add(child.position);
            if (points.Count < 2) return;

            int segments = loop ? points.Count : points.Count - 1;
            for (int i = 0; i < segments; i++)
            {
                Vector3 p0 = Point(points, i - 1), p1 = Point(points, i), p2 = Point(points, i + 1), p3 = Point(points, i + 2);
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(p1, p2) / sampleSpacing));
                for (int s = 0; s < steps; s++)
                    samples.Add(CatmullRom(p0, p1, p2, p3, s / (float)steps));
            }
            samples.Add(loop ? samples[0] : points[points.Count - 1]);

            float total = 0f;
            distances.Add(0f);
            for (int i = 1; i < samples.Count; i++)
            {
                total += Vector3.Distance(samples[i - 1], samples[i]);
                distances.Add(total);
            }
            Length = total;
        }

        Vector3 Point(List<Vector3> points, int i)
        {
            if (loop) return points[(i % points.Count + points.Count) % points.Count];
            return points[Mathf.Clamp(i, 0, points.Count - 1)];
        }

        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
        }

        /// <summary>A distance along the road brought into range (wrapped round on a loop).</summary>
        public float Wrap(float d) => loop && Length > 0f ? (d % Length + Length) % Length : Mathf.Clamp(d, 0f, Length);

        public Vector3 PositionAt(float d)
        {
            if (samples.Count == 0) return transform.position;
            d = Wrap(d);
            int i = Index(d);
            float span = distances[i + 1] - distances[i];
            float t = span > 0f ? (d - distances[i]) / span : 0f;
            return Vector3.Lerp(samples[i], samples[i + 1], t);
        }

        /// <summary>Which way the road runs at d (includes slope).</summary>
        public Vector3 ForwardAt(float d)
        {
            Vector3 ahead = PositionAt(d + 1f) - PositionAt(d - 1f);
            return ahead.sqrMagnitude > 0.0001f ? ahead.normalized : transform.forward;
        }

        /// <summary>How sharply the road turns at d, in degrees per metre (0 on a straight).</summary>
        public float TurnRateAt(float d)
        {
            Vector3 a = Vector3.ProjectOnPlane(ForwardAt(d - 2f), Vector3.up);
            Vector3 b = Vector3.ProjectOnPlane(ForwardAt(d + 2f), Vector3.up);
            return Vector3.Angle(a, b) / 4f;
        }

        /// <summary>The distance along the road of the point nearest to <paramref name="position"/>.</summary>
        public float NearestDistance(Vector3 position)
        {
            float best = float.MaxValue, at = 0f;
            for (int i = 0; i < samples.Count; i++)
            {
                float d = (samples[i] - position).sqrMagnitude;
                if (d < best) { best = d; at = distances[i]; }
            }
            return at;
        }

        int Index(float d)
        {
            int lo = 0, hi = distances.Count - 2;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (distances[mid] <= d) lo = mid;
                else hi = mid - 1;
            }
            return lo;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.89f, 0.63f, 0.31f);
            Transform previous = null;
            foreach (Transform child in transform)
            {
                if (previous != null) Gizmos.DrawLine(previous.position, child.position);
                previous = child;
            }
            if (loop && previous != null && transform.childCount > 1) Gizmos.DrawLine(previous.position, transform.GetChild(0).position);
        }
    }
}
