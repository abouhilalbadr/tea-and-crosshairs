using System.Collections.Generic;
using UnityEngine;

namespace SniperGame.Editor
{
    /// <summary>
    /// Natural rock made in code, low-poly and flat-shaded:
    /// <list type="bullet">
    /// <item>a crag: stacked, uneven rock slabs, flaring into a scree slope at the foot, with a flat grassy top at an
    /// exact height (a vantage point you lie on);</item>
    /// <item>a road ribbon: asphalt with lines, gravel shoulders and an earth bed under it, along a curve (hairpin bends).</item>
    /// </list>
    /// Only pictures: the greybox shapes keep their colliders. Meshes are saved under Generated/Mountain.
    /// </summary>
    public static class CragBuilder
    {
        /// <summary>
        /// A crag over a <paramref name="footprint"/> (x, z) rising from <paramref name="baseY"/>, whose top is flat at exactly <paramref name="baseY"/> + <paramref name="height"/>.
        /// The top covers the footprint and reaches a little past it; the sides only ever lean out below the top, so
        /// nothing rises into the view from it. <paramref name="carve"/> (optional) moves any corner, e.g. back out of a tunnel mouth.
        /// Materials: rock, lighter rock, grass (the RockLedge model's).
        /// </summary>
        public static GameObject Crag(Transform parent, string name, Rect footprint, float height, int seed, string assetPath, float baseY = 0f, System.Func<Vector3, Vector3> carve = null, float roughness = 1f, int sides = 36)
        {
            // (roughness scales the strata, bumps and scree for big rock masses; the top always stays near the footprint)
            var random = new System.Random(seed);
            // Ring heights: the foot sunk into the ground, uneven strata, the top exactly at the height
            var heights = new List<float> { -2f };
            for (float y = 2.5f * roughness; y < height - 3f; y += (3.2f + (float)random.NextDouble() * 2.2f) * Mathf.Max(1f, roughness * 0.6f)) heights.Add(y);
            heights.Add(height - 1.2f);
            heights.Add(height);

            var centre = footprint.center;
            float hx = footprint.width / 2f, hz = footprint.height / 2f;
            // A rounded rectangle through the footprint's edge, at this angle
            Vector2 Edge(float a)
            {
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float t = Mathf.Min(hx / Mathf.Max(Mathf.Abs(d.x), 1e-4f), hz / Mathf.Max(Mathf.Abs(d.y), 1e-4f));
                return d * t;
            }
            var rings = new List<Vector3[]>();
            for (int r = 0; r < heights.Count; r++)
            {
                float y = heights[r];
                float f = Mathf.Clamp01(y / height);
                var ring = new Vector3[sides];
                // Slabs: every other stratum juts out, the one above tucks in
                float strata = (r % 2 == 0 ? 0.9f : -0.3f) * roughness;
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    var e = Edge(a);
                    float noise = Mathf.PerlinNoise(s * 0.37f + seed, y * 0.11f) - 0.35f;     // -0.35..0.65
                    float scree = Mathf.Pow(1f - f, 3f) * 9f * roughness;                       // the foot spreads out
                    float outward = r == heights.Count - 1 ? 0.6f + Mathf.Max(0f, noise) * 1.2f  // the top: just past the edge
                                  : r == heights.Count - 2 ? 1.0f + noise * 1.6f                // its lip
                                  : scree + strata + noise * 2.6f * roughness + 0.6f;
                    var p = centre + e + e.normalized * Mathf.Max(0.3f, outward);
                    float jitter = r == 0 || r >= heights.Count - 2 ? 0f : ((float)random.NextDouble() - 0.5f) * 1.2f * roughness;
                    ring[s] = new Vector3(p.x, baseY + y + jitter, p.y);
                    if (carve != null) ring[s] = carve(ring[s]);
                }
                rings.Add(ring);
            }

            var verts = new List<Vector3>();
            var rock = new List<int>();
            var light = new List<int>();
            var grass = new List<int>();
            void Tri(List<int> sub, Vector3 a, Vector3 b, Vector3 c) { sub.Add(verts.Count); verts.Add(a); sub.Add(verts.Count); verts.Add(b); sub.Add(verts.Count); verts.Add(c); }
            for (int r = 0; r + 1 < rings.Count; r++)
                for (int s = 0; s < sides; s++)
                {
                    var a = rings[r][s]; var b = rings[r][(s + 1) % sides];
                    var c = rings[r + 1][s]; var d = rings[r + 1][(s + 1) % sides];
                    // Lighter faces where the rock catches the light in patches; grass creeping over the lip
                    var sub = r == rings.Count - 2 && random.NextDouble() < 0.45 ? grass
                            : Mathf.PerlinNoise(s * 0.5f + seed, r * 0.7f) > 0.55f ? light : rock;
                    Tri(sub, a, c, b);
                    Tri(sub, b, c, d);
                }
            // The flat top: a fan from the middle, all at the exact height
            var top = rings[^1];
            var mid = new Vector3(centre.x, baseY + height, centre.y);
            for (int s = 0; s < sides; s++) Tri(grass, mid, top[s], top[(s + 1) % sides]);

            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.subMeshCount = 3;
            mesh.SetTriangles(rock, 0);
            mesh.SetTriangles(light, 1);
            mesh.SetTriangles(grass, 2);
            FixWinding(mesh, new Vector3(centre.x, baseY + height * 0.4f, centre.y));
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var model = ArtKit.Model("Mountain", "RockLedge");
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = ArtKit.SaveMesh(mesh, assetPath);
            go.AddComponent<MeshRenderer>().sharedMaterials = new[] { Material(model, "Rock"), Material(model, "RockLight"), Material(model, "Grass") };
            return go;
        }

        /// <summary>
        /// A stretch of mountain road along a curve: 7 m of asphalt with edge lines and a dashed centre line, gravel
        /// shoulders and earth sides going down <paramref name="depth"/> metres. The points are the road's centre line.
        /// Materials are the RoadBed model's, so it joins the straight pieces seamlessly.
        /// </summary>
        public static GameObject Road(Transform parent, string name, IList<Vector3> centreLine, float depth, string assetPath)
        {
            var verts = new List<Vector3>();
            var subs = new[] { new List<int>(), new List<int>(), new List<int>(), new List<int>() }; // bed, road, gravel, line
            // Each quad both ways round (its own corners for each side), so it shows from wherever you look
            void Quad(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                subs[sub].AddRange(new[] { i, i + 1, i + 2, i + 1, i + 3, i + 2 });
                i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                subs[sub].AddRange(new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3 });
            }
            const float half = 3.5f, shoulder = 2.2f, lift = 0.06f;
            for (int i = 0; i + 1 < centreLine.Count; i++)
            {
                var p0 = centreLine[i]; var p1 = centreLine[i + 1];
                var f0 = Forward(centreLine, i); var f1 = Forward(centreLine, i + 1);
                var r0 = Vector3.Cross(Vector3.up, f0).normalized; var r1 = Vector3.Cross(Vector3.up, f1).normalized;
                Vector3 At(Vector3 p, Vector3 r, float across, float up = lift) => p + r * across + Vector3.up * up;
                // Strip across the road: (from, to, material)
                Quad(2, At(p0, r0, -half - shoulder), At(p1, r1, -half - shoulder), At(p0, r0, -half), At(p1, r1, -half));
                Quad(1, At(p0, r0, -half), At(p1, r1, -half), At(p0, r0, half), At(p1, r1, half));
                Quad(2, At(p0, r0, half), At(p1, r1, half), At(p0, r0, half + shoulder), At(p1, r1, half + shoulder));
                // Edge lines, and a dash every other metre down the middle
                foreach (var x in new[] { -half + 0.25f, half - 0.4f })
                    Quad(3, At(p0, r0, x, lift + 0.01f), At(p1, r1, x, lift + 0.01f), At(p0, r0, x + 0.15f, lift + 0.01f), At(p1, r1, x + 0.15f, lift + 0.01f));
                if (i % 4 < 2)
                    Quad(3, At(p0, r0, -0.08f, lift + 0.01f), At(p1, r1, -0.08f, lift + 0.01f), At(p0, r0, 0.08f, lift + 0.01f), At(p1, r1, 0.08f, lift + 0.01f));
                // The earth sides
                foreach (var side in new[] { -1f, 1f })
                {
                    float x = side * (half + shoulder);
                    var top0 = At(p0, r0, x); var top1 = At(p1, r1, x);
                    var a = side < 0 ? top1 : top0; var b = side < 0 ? top0 : top1;
                    Quad(0, a, b, a + Vector3.down * depth + r0 * side * 1.5f, b + Vector3.down * depth + r1 * side * 1.5f);
                }
            }
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.subMeshCount = 4;
            for (int s = 0; s < 4; s++) mesh.SetTriangles(subs[s], s);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var model = ArtKit.Model("Mountain", "RoadBed");
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = ArtKit.SaveMesh(mesh, assetPath);
            go.AddComponent<MeshRenderer>().sharedMaterials = new[] { Material(model, "Bed"), Material(model, "Road"), Material(model, "Gravel"), Material(model, "Line") };
            return go;
        }

        static Vector3 Forward(IList<Vector3> line, int i)
        {
            var f = line[Mathf.Min(i + 1, line.Count - 1)] - line[Mathf.Max(i - 1, 0)];
            f.y = 0f;
            return f.normalized;
        }

        /// <summary>Turns every triangle to face away from <paramref name="inside"/> (so the crag is seen from outside).</summary>
        static void FixWinding(Mesh mesh, Vector3 inside)
        {
            var v = mesh.vertices;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var t = mesh.GetTriangles(s);
                for (int i = 0; i < t.Length; i += 3)
                {
                    var n = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                    var c = (v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3f;
                    bool topFace = Mathf.Abs(n.normalized.y) > 0.99f;
                    bool facesIn = topFace ? n.y < 0f : Vector3.Dot(n, new Vector3(c.x - inside.x, 0f, c.z - inside.z)) < 0f;
                    if (facesIn) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
                }
                mesh.SetTriangles(t, s);
            }
        }

        static Material Material(GameObject model, string name)
        {
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                    if (m != null && m.name == name) return m;
            return null;
        }
    }
}
