using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static SniperGame.Editor.EditorAssetUtil;

namespace SniperGame.Editor
{
    /// <summary>
    /// Open sea in the park pond's style (the SniperGame/Stylized Water shader, tuned bigger and deeper): a big
    /// rippling surface that's fine-grained near the land and coarse far out, with foam where it meets the quay, the
    /// ship and the rocks, and a sea floor below so the shallows show something. Only scenery: the old flat sea keeps
    /// its collider (shots into the water still land) and is no longer drawn.
    /// </summary>
    public static class SeaBuilder
    {
        /// <param name="area">The whole sea (x, z).</param>
        /// <param name="detail">Where it meets the land: finer grid there, so the foam follows the shore.</param>
        /// <param name="land">Everything the water touches (x, z rectangles; turned ones as four corners).</param>
        public static void Build(Transform parent, float level, Rect area, Rect detail, List<Vector2[]> land, string key)
        {
            var xs = Steps(area.xMin, area.xMax, detail.xMin, detail.xMax);
            var zs = Steps(area.yMin, area.yMax, detail.yMin, detail.yMax);
            var verts = new List<Vector3>();
            var colours = new List<Color>();
            foreach (var z in zs)
                foreach (var x in xs)
                {
                    verts.Add(new Vector3(x, level, z));
                    // Red: how far out from the shore (0 at the land, 1 from 30 m out): the shader's foam and shallows
                    colours.Add(new Color(Mathf.Clamp01(DistanceToLand(new Vector2(x, z), land) / 30f), 0f, 0f, 1f));
                }
            var tris = new List<int>();
            int w = xs.Count;
            for (int j = 0; j + 1 < zs.Count; j++)
                for (int i = 0; i + 1 < w; i++)
                {
                    int a = j * w + i, b = a + 1, c = a + w, d = c + 1;
                    tris.AddRange(new[] { a, c, b, b, c, d });
                }
            var mesh = new Mesh { name = "Sea", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.SetColors(colours);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var sea = new GameObject("Sea (water)");
            sea.transform.SetParent(parent, false);
            sea.AddComponent<MeshFilter>().sharedMesh = ArtKit.SaveMesh(mesh, $"Assets/_Game/Generated/Sea/{key}_Sea.asset");
            var r = sea.AddComponent<MeshRenderer>();
            r.sharedMaterial = SeaMaterial();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // The sea floor, a few metres down: seen through the shallows, gone in the deep
            var floor = GreyboxKit.Ground(parent, "Sea Floor", new Vector3(area.center.x, level - 4f, area.center.y), area.size,
                GetMaterial("Sea_Floor", new Color(0.24f, 0.36f, 0.38f)));
            Object.DestroyImmediate(floor.GetComponent<Collider>());
        }

        /// <summary>Grid lines every 6 m inside the detail band, every 60 m outside it.</summary>
        static List<float> Steps(float from, float to, float detailFrom, float detailTo)
        {
            var list = new List<float>();
            float v = from;
            while (v < to)
            {
                list.Add(v);
                float next = v + (v >= detailFrom && v < detailTo ? 6f : 60f);
                if (v < detailFrom && next > detailFrom) next = detailFrom; // start the band exactly on its edge
                v = next;
            }
            list.Add(to);
            return list;
        }

        static float DistanceToLand(Vector2 p, List<Vector2[]> land)
        {
            float best = float.MaxValue;
            foreach (var shape in land)
            {
                if (Inside(p, shape)) return 0f;
                for (int i = 0; i < shape.Length; i++)
                {
                    var a = shape[i];
                    var ab = shape[(i + 1) % shape.Length] - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                    best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
                }
            }
            return best;
        }

        static bool Inside(Vector2 p, Vector2[] shape)
        {
            bool inside = false;
            for (int i = 0, j = shape.Length - 1; i < shape.Length; j = i++)
                if ((shape[i].y > p.y) != (shape[j].y > p.y) && p.x < (shape[j].x - shape[i].x) * (p.y - shape[i].y) / (shape[j].y - shape[i].y) + shape[i].x)
                    inside = !inside;
            return inside;
        }

        /// <summary>The same water as the park pond, with bigger, slower swells and deeper colours.</summary>
        static Material SeaMaterial()
        {
            const string path = "Assets/_Game/Materials/Sea_Water.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("SniperGame/Stylized Water"));
            mat.SetColor("_ShallowColor", new Color(0.30f, 0.62f, 0.66f, 0.7f));
            mat.SetColor("_DeepColor", new Color(0.12f, 0.33f, 0.48f, 0.94f));
            mat.SetFloat("_FoamWidth", 0.16f);
            mat.SetFloat("_RippleScale", 0.11f);
            mat.SetFloat("_RippleSpeed", 0.45f);
            mat.SetFloat("_RippleStrength", 0.55f);
            mat.SetFloat("_WaveHeight", 0.22f);
            mat.SetFloat("_Glint", 1.2f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>A rectangle (x, z) as four corners.</summary>
        public static Vector2[] Box(float xMin, float zMin, float xMax, float zMax) =>
            new[] { new Vector2(xMin, zMin), new Vector2(xMax, zMin), new Vector2(xMax, zMax), new Vector2(xMin, zMax) };

        /// <summary>A strip <paramref name="width"/> wide from <paramref name="a"/> to <paramref name="b"/> (a breakwater).</summary>
        public static Vector2[] Strip(Vector2 a, Vector2 b, float width)
        {
            var side = Vector2.Perpendicular((b - a).normalized) * width / 2f;
            return new[] { a - side, b - side, b + side, a + side };
        }
    }
}
