using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static SniperGame.Editor.EditorAssetUtil;
using Random = System.Random;

namespace SniperGame.Editor
{
    /// <summary>
    /// A natural-looking park, made in code (low-poly, flat-shaded like the rest of the game):
    /// <list type="bullet">
    /// <item>a lawn with gentle bumps, sinking into an irregular pond with a darker bed, a soft dirt bank and stones;</item>
    /// <item>stylised water (SniperGame/Stylized Water) and a winding dirt path;</item>
    /// <item>trees in natural clusters (varied kind, size and turn) with bushes, grass tufts and flowers at their feet,
    /// reeds and flowers round the pond.</item>
    /// </list>
    /// Only scenery: no colliders except the tree trunks (bullets stop at a trunk, as they did). Anything that would
    /// hide part of a view (<c>blocksView</c>) is left out. The meshes are saved under Generated/Park.
    /// </summary>
    public sealed class ParkBuilder
    {
        readonly Rect area;
        readonly Vector2 pond, pondRadii;
        readonly List<Vector2> path = new();
        readonly Func<Bounds, bool> blocksView;
        readonly Random random;
        readonly string key;
        const float Step = 1.5f;     // the lawn's grid
        const float WaterLevel = 0.04f;

        public ParkBuilder(Rect area, Vector2 pond, Vector2 pondRadii, Vector2[][] pathLines, Func<Bounds, bool> blocksView, int seed, string key)
        {
            this.area = area;
            this.pond = pond;
            this.pondRadii = pondRadii;
            this.blocksView = blocksView;
            random = new Random(seed);
            this.key = key;
            foreach (var line in pathLines) path.AddRange(Spline(line));
            path.Add(new Vector2(float.NaN, float.NaN)); // (a break between lines is marked by NaN)
        }

        public void Build(Transform parent)
        {
            var park = new GameObject("Park (scenery)").transform;
            park.SetParent(parent);
            Lawn(park);
            Water(park);
            Stones(park);
            var trees = Trees(park);
            Foliage(park, trees);
        }

        // ---------- The shape of the ground ----------

        /// <summary>How far a point is out from the pond's middle, in pond radii (1 = the water's edge; a wobbly oval).</summary>
        float PondRatio(Vector2 p)
        {
            var d = p - pond;
            float angle = Mathf.Atan2(d.y, d.x);
            float wobble = 1f + 0.14f * Mathf.Sin(3f * angle + 1f) + 0.07f * Mathf.Sin(5f * angle + 2.3f);
            var e = new Vector2(d.x / pondRadii.x, d.y / pondRadii.y);
            return e.magnitude / wobble;
        }

        /// <summary>How far a point is from the path's centre line (metres).</summary>
        float PathDistance(Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i + 1 < path.Count; i++)
            {
                var a = path[i];
                var b = path[i + 1];
                if (float.IsNaN(a.x) || float.IsNaN(b.x)) continue;
                var ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }

        /// <summary>The ground's height: soft bumps (none at the park's edges), flattened on the path, sunk under the pond.</summary>
        public float Height(Vector2 p)
        {
            float bumps = 0.55f * Mathf.PerlinNoise(p.x * 0.028f + 11f, p.y * 0.028f + 3f) + 0.3f * Mathf.PerlinNoise(p.x * 0.08f + 5f, p.y * 0.08f + 9f);
            float edge = Mathf.Clamp01(Mathf.Min(Mathf.Min(p.x - area.xMin, area.xMax - p.x), Mathf.Min(p.y - area.yMin, area.yMax - p.y)) / 14f);
            float h = bumps * edge;
            h = Mathf.Lerp(h * 0.45f, h, Mathf.Clamp01((PathDistance(p) - 1.5f) / 3f)); // the path runs low and smooth
            float q = PondRatio(p);
            if (q < 1f) return WaterLevel - 0.7f * (1f - q * q);                      // the pond bed
            if (q < 1.35f) return Mathf.Lerp(WaterLevel + 0.02f, h, Mathf.SmoothStep(0f, 1f, (q - 1f) / 0.35f)); // the bank
            return h;
        }

        // ---------- Lawn, bank, path, pond bed ----------

        void Lawn(Transform park)
        {
            var verts = new List<Vector3>();
            var subs = new[] { new List<int>(), new List<int>(), new List<int>() }; // lawn, dirt (bank and path), pond bed
            int nx = Mathf.CeilToInt(area.width / Step), nz = Mathf.CeilToInt(area.height / Step);
            Vector3 At(int i, int j)
            {
                var p = new Vector2(area.xMin + Mathf.Min(i * Step, area.width), area.yMin + Mathf.Min(j * Step, area.height));
                return new Vector3(p.x, Height(p), p.y);
            }
            void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                var mid = new Vector2((a.x + b.x + c.x) / 3f, (a.z + b.z + c.z) / 3f);
                float q = PondRatio(mid);
                float jag = 0.25f * (Mathf.PerlinNoise(mid.x * 0.3f, mid.y * 0.3f) - 0.5f); // a ragged, natural edge
                int s = q < 0.97f ? 2 : q < 1.18f + jag || PathDistance(mid) < 1.4f + jag * 3f ? 1 : 0;
                subs[s].Add(verts.Count); verts.Add(a);
                subs[s].Add(verts.Count); verts.Add(b);
                subs[s].Add(verts.Count); verts.Add(c);
            }
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    var a = At(i, j); var b = At(i + 1, j); var c = At(i, j + 1); var d = At(i + 1, j + 1);
                    if ((i + j) % 2 == 0) { Tri(a, c, b); Tri(b, c, d); } else { Tri(a, c, d); Tri(a, d, b); }
                }
            var mesh = new Mesh { name = "Park Lawn", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.subMeshCount = 3;
            for (int s = 0; s < 3; s++) mesh.SetTriangles(subs[s], s);
            mesh.RecalculateNormals(); // each triangle has its own corners, so this is flat-shaded
            mesh.RecalculateBounds();
            var lawn = Drawn(park, "Lawn", ArtKit.SaveMesh(mesh, $"{Folder}{key}_Lawn.asset"),
                GetMaterial("Park_Lawn", new Color(0.52f, 0.70f, 0.40f)), GetMaterial("Park_Dirt", new Color(0.66f, 0.53f, 0.38f)),
                GetMaterial("Park_PondBed", new Color(0.33f, 0.42f, 0.33f)));
            lawn.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Water(Transform park)
        {
            const int rings = 8, spokes = 72;
            var verts = new List<Vector3>();
            var colours = new List<Color>();
            var tris = new List<int>();
            verts.Add(new Vector3(pond.x, WaterLevel, pond.y));
            colours.Add(Color.white);
            for (int r = 1; r <= rings; r++)
                for (int s = 0; s < spokes; s++)
                {
                    float angle = s * Mathf.PI * 2f / spokes;
                    // Out along this spoke to just past the water's edge (the bank hides the rim)
                    var dir = new Vector2(Mathf.Cos(angle) * pondRadii.x, Mathf.Sin(angle) * pondRadii.y);
                    float edge = 1.03f / Mathf.Max(PondRatio(pond + dir), 0.01f);
                    var p = pond + dir * edge * r / rings;
                    verts.Add(new Vector3(p.x, WaterLevel, p.y));
                    float t = 1f - (float)r / rings;
                    colours.Add(new Color(Mathf.SmoothStep(0f, 1f, t * 1.6f), 0f, 0f, 1f));
                }
            for (int s = 0; s < spokes; s++) { tris.Add(0); tris.Add(1 + (s + 1) % spokes); tris.Add(1 + s); }
            for (int r = 1; r < rings; r++)
                for (int s = 0; s < spokes; s++)
                {
                    int a = 1 + (r - 1) * spokes + s, b = 1 + (r - 1) * spokes + (s + 1) % spokes;
                    int c = a + spokes, d = b + spokes;
                    tris.AddRange(new[] { a, b, c, b, d, c });
                }
            var mesh = new Mesh { name = "Pond Water" };
            mesh.SetVertices(verts);
            mesh.SetColors(colours);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var water = Drawn(park, "Pond Water", ArtKit.SaveMesh(mesh, $"{Folder}{key}_Water.asset"), WaterMaterial());
            water.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static Material WaterMaterial()
        {
            const string path = "Assets/_Game/Materials/Park_Water.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("SniperGame/Stylized Water"));
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>Stones half-sunk along the bank, in little groups with gaps (the harbour's rock, made small).</summary>
        void Stones(Transform park)
        {
            var temp = new GameObject("Stones");
            for (float angle = 0f; angle < Mathf.PI * 2f; angle += 0.09f + (float)random.NextDouble() * 0.12f)
            {
                if (Mathf.PerlinNoise(angle * 2f, 7f) < 0.42f) continue; // a gap in the stones
                var dir = new Vector2(Mathf.Cos(angle) * pondRadii.x, Mathf.Sin(angle) * pondRadii.y);
                float edge = 1f / Mathf.Max(PondRatio(pond + dir), 0.01f);
                var p = pond + dir * edge * (1.0f + (float)random.NextDouble() * 0.07f);
                if (PathDistance(p) < 2.5f) continue;
                var stone = ArtKit.Place("Harbor", "BreakwaterRock", temp.transform, new Vector3(p.x, Height(p) - 0.12f, p.y), random.Next(360));
                float s = 0.07f + (float)random.NextDouble() * 0.1f;
                stone.transform.localScale = new Vector3(s, s * (0.7f + (float)random.NextDouble() * 0.5f), s);
            }
            ArtKit.Merge(temp, $"{Folder}{key}_Stones.asset", "Pond Stones").transform.SetParent(park, true);
            UnityEngine.Object.DestroyImmediate(temp);
        }

        // ---------- Trees ----------

        /// <summary>Trees in clusters of 3–7, each a different kind, size and turn; never on the path, in the pond or in a view.</summary>
        List<Vector2> Trees(Transform park)
        {
            var placed = new List<Vector2>();
            var holder = new GameObject("Trees").transform;
            holder.SetParent(park);
            var kinds = new[] { ("Hotel", "ParkTree", 5f), ("Hotel", "ParkTreeTall", 7f), ("Town", "TreeLarge", 6f), ("Town", "TreeSmall", 4f) };
            for (int c = 0, tries = 0; c < 16 && tries < 400; tries++)
            {
                var centre = new Vector2(Mathf.Lerp(area.xMin + 10f, area.xMax - 10f, (float)random.NextDouble()), Mathf.Lerp(area.yMin + 10f, area.yMax - 10f, (float)random.NextDouble()));
                if (PondRatio(centre) < 1.6f || PathDistance(centre) < 6f) continue;
                int count = 3 + random.Next(5), made = 0;
                for (int t = 0; t < count * 4 && made < count; t++)
                {
                    float r = 2.5f + (float)random.NextDouble() * 8f, a = (float)random.NextDouble() * Mathf.PI * 2f;
                    var p = centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (!area.Contains(p) || PondRatio(p) < 1.5f || PathDistance(p) < 3.5f) continue;
                    if (placed.Exists(q => Vector2.Distance(q, p) < 3.2f)) continue;
                    var (folder, model, trunk) = kinds[random.Next(kinds.Length)];
                    float scale = 0.75f + (float)random.NextDouble() * 0.55f;
                    float height = (trunk + 4f) * scale;
                    if (blocksView(new Bounds(new Vector3(p.x, height / 2f, p.y), new Vector3(4.5f * scale, height, 4.5f * scale)))) continue;
                    var tree = ArtKit.Place(folder, model, holder, new Vector3(p.x, Height(p) - 0.1f, p.y), random.Next(360));
                    tree.transform.localScale = new Vector3(scale, scale * (0.9f + (float)random.NextDouble() * 0.2f), scale);
                    // The trunk stops a bullet, as the old park trees did
                    var trunkBox = new GameObject("Trunk").AddComponent<BoxCollider>();
                    trunkBox.transform.SetParent(tree.transform, false);
                    trunkBox.size = new Vector3(0.45f, trunk, 0.45f);
                    trunkBox.center = new Vector3(0f, trunk / 2f, 0f);
                    placed.Add(p);
                    made++;
                }
                if (made > 0) c++;
            }
            return placed;
        }

        // ---------- Bushes, grass, reeds, flowers ----------

        void Foliage(Transform park, List<Vector2> trees)
        {
            var temp = new GameObject("Foliage");
            var bushDark = GetMaterial("Park_Bush", new Color(0.33f, 0.52f, 0.29f));
            var bushLight = GetMaterial("Park_BushLight", new Color(0.46f, 0.63f, 0.33f));
            var grass = GetMaterial("Park_Grass", new Color(0.58f, 0.74f, 0.38f));
            var reed = GetMaterial("Park_Reed", new Color(0.50f, 0.62f, 0.36f));
            var flowers = new[]
            {
                GetMaterial("Park_FlowerPink", new Color(0.95f, 0.62f, 0.72f)),
                GetMaterial("Park_FlowerYellow", new Color(0.98f, 0.86f, 0.36f)),
                GetMaterial("Park_FlowerWhite", new Color(0.97f, 0.96f, 0.92f)),
                GetMaterial("Park_FlowerLilac", new Color(0.72f, 0.62f, 0.90f))
            };
            var bushes = new Mesh[6];
            var tufts = new Mesh[6];
            var reeds = new Mesh[4];
            var heads = Blob(0.09f, 0.2f, 99);
            for (int i = 0; i < bushes.Length; i++) bushes[i] = Blob(0.55f, 0.28f, i);
            for (int i = 0; i < tufts.Length; i++) tufts[i] = Tuft(7 + i, 0.35f, 0.75f, 0.35f, 10 + i);
            for (int i = 0; i < reeds.Length; i++) reeds[i] = Tuft(9 + i, 0.9f, 1.6f, 0.15f, 30 + i);

            void Put(Mesh mesh, Material mat, Vector2 p, float scale, float sink = 0f)
            {
                var go = new GameObject("piece");
                go.transform.SetParent(temp.transform, false);
                go.transform.SetPositionAndRotation(new Vector3(p.x, Height(p) - sink * scale, p.y), Quaternion.Euler(0f, random.Next(360), 0f));
                go.transform.localScale = Vector3.one * scale;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            }
            bool Free(Vector2 p) => area.Contains(p) && PondRatio(p) > 1.12f && PathDistance(p) > 2f;
            Vector2 Near(Vector2 c, float r) { float a = (float)random.NextDouble() * Mathf.PI * 2f, d = (float)Math.Sqrt(random.NextDouble()) * r; return c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d; }
            void Bush(Vector2 p)
            {
                // Two to four blobs, light and dark, bunched together
                int n = 2 + random.Next(3);
                for (int b = 0; b < n; b++)
                {
                    var q = Near(p, 0.9f);
                    if (Free(q)) Put(bushes[random.Next(bushes.Length)], b % 2 == 0 ? bushDark : bushLight, q, 1.1f + (float)random.NextDouble() * 0.9f, 0.1f);
                }
            }
            void Flowers(Vector2 p, int n)
            {
                var mat = flowers[random.Next(flowers.Length)];
                for (int f = 0; f < n; f++)
                {
                    var q = Near(p, 1.4f);
                    if (!Free(q)) continue;
                    Put(tufts[random.Next(tufts.Length)], grass, q, 0.5f);
                    var head = new GameObject("flower");
                    head.transform.SetParent(temp.transform, false);
                    head.transform.position = new Vector3(q.x, Height(q) + 0.28f + (float)random.NextDouble() * 0.12f, q.y);
                    head.AddComponent<MeshFilter>().sharedMesh = heads;
                    head.AddComponent<MeshRenderer>().sharedMaterial = mat;
                }
            }

            // At the trees' feet
            foreach (var t in trees)
            {
                if (random.NextDouble() < 0.7) Bush(Near(t, 3f));
                for (int g = 0; g < 3 + random.Next(4); g++) { var q = Near(t, 3.5f); if (Free(q)) Put(tufts[random.Next(tufts.Length)], grass, q, 0.8f + (float)random.NextDouble() * 0.6f); }
                if (random.NextDouble() < 0.4) Flowers(Near(t, 3f), 6);
            }
            // Round the pond: reeds at the water's edge, bushes and flowers on the bank
            for (float angle = 0f; angle < Mathf.PI * 2f; angle += 0.07f)
            {
                var dir = new Vector2(Mathf.Cos(angle) * pondRadii.x, Mathf.Sin(angle) * pondRadii.y);
                float edge = 1f / Mathf.Max(PondRatio(pond + dir), 0.01f);
                var p = pond + dir * edge * (1.02f + (float)random.NextDouble() * 0.1f);
                if (PathDistance(p) < 2.5f || Mathf.PerlinNoise(angle * 3f, 2f) < 0.35f) continue;
                Put(reeds[random.Next(reeds.Length)], reed, p, 0.8f + (float)random.NextDouble() * 0.5f);
                var outer = pond + dir * edge * (1.3f + (float)random.NextDouble() * 0.15f);
                if (random.NextDouble() < 0.18) Bush(outer);
                else if (random.NextDouble() < 0.2) Flowers(outer, 5);
            }
            // Along the path's edges, and scattered over the lawn
            for (int i = 0; i + 1 < path.Count; i += 3)
            {
                if (float.IsNaN(path[i].x) || float.IsNaN(path[i + 1].x)) continue;
                var along = (path[i + 1] - path[i]).normalized;
                var side = new Vector2(-along.y, along.x) * (random.Next(2) == 0 ? 1f : -1f);
                var p = path[i] + side * (2.4f + (float)random.NextDouble());
                if (!Free(p)) continue;
                if (random.NextDouble() < 0.25) Flowers(p, 4); else Put(tufts[random.Next(tufts.Length)], grass, p, 0.9f);
            }
            for (int i = 0; i < 260; i++)
            {
                var p = new Vector2(Mathf.Lerp(area.xMin, area.xMax, (float)random.NextDouble()), Mathf.Lerp(area.yMin, area.yMax, (float)random.NextDouble()));
                if (Free(p)) Put(tufts[random.Next(tufts.Length)], grass, p, 0.7f + (float)random.NextDouble() * 0.6f);
            }
            for (int i = 0; i < 14; i++)
            {
                var p = new Vector2(Mathf.Lerp(area.xMin + 8f, area.xMax - 8f, (float)random.NextDouble()), Mathf.Lerp(area.yMin + 8f, area.yMax - 8f, (float)random.NextDouble()));
                if (Free(p)) Flowers(p, 10);
            }

            var merged = ArtKit.Merge(temp, $"{Folder}{key}_Foliage.asset", "Park Foliage");
            merged.transform.SetParent(park, true);
            UnityEngine.Object.DestroyImmediate(temp);
        }

        // ---------- Little meshes ----------

        /// <summary>A lumpy, faceted ball (an icosahedron split once, its corners pushed in and out): a bush or a flower head.</summary>
        static Mesh Blob(float radius, float lumpiness, int seed)
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3>
            {
                new(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0), new(0, -1, t), new(0, 1, t),
                new(0, -1, -t), new(0, 1, -t), new(t, 0, -1), new(t, 0, 1), new(-t, 0, -1), new(-t, 0, 1)
            };
            var f = new List<int> { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                                    3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            var split = new List<int>();
            var mids = new Dictionary<long, int>();
            int Mid(int a, int b)
            {
                long k = Math.Min(a, b) * 1000L + Math.Max(a, b);
                if (!mids.TryGetValue(k, out int m)) { m = v.Count; v.Add((v[a] + v[b]) / 2f); mids[k] = m; }
                return m;
            }
            for (int i = 0; i < f.Count; i += 3)
            {
                int a = f[i], b = f[i + 1], c = f[i + 2], ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                split.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }
            var rnd = new Random(seed);
            for (int i = 0; i < v.Count; i++)
            {
                var n = v[i].normalized;
                v[i] = Vector3.Scale(n * radius * (1f + ((float)rnd.NextDouble() - 0.5f) * lumpiness * 2f), new Vector3(1f, 0.8f, 1f));
            }
            return FlatMesh("Blob", v, split);
        }

        /// <summary>A tuft of thin, leaning blades (seen from both sides): grass, or reeds when tall.</summary>
        static Mesh Tuft(int blades, float minHeight, float maxHeight, float spread, int seed)
        {
            var rnd = new Random(seed);
            var v = new List<Vector3>();
            var tris = new List<int>();
            for (int b = 0; b < blades; b++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
                var root = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * spread * (float)rnd.NextDouble();
                var side = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * 0.045f;
                float h = Mathf.Lerp(minHeight, maxHeight, (float)rnd.NextDouble());
                var tip = root + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * h * 0.35f + Vector3.up * h;
                int i = v.Count;
                v.Add(root - side - Vector3.up * 0.05f); v.Add(root + side - Vector3.up * 0.05f); v.Add(tip);
                tris.AddRange(new[] { i, i + 2, i + 1, i, i + 1, i + 2 }); // both faces
            }
            return FlatMesh("Tuft", v, tris);
        }

        /// <summary>A mesh where every triangle has its own corners, so the facets show (the game's low-poly look).</summary>
        static Mesh FlatMesh(string name, List<Vector3> corners, List<int> tris)
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            foreach (var i in tris) { t.Add(v.Count); v.Add(corners[i]); }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // ---------- Helpers ----------

        const string Folder = "Assets/_Game/Generated/Park/";

        static GameObject Drawn(Transform parent, string name, Mesh mesh, params Material[] materials)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = materials;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        /// <summary>A smooth curve through the points (Catmull-Rom), about every metre.</summary>
        static IEnumerable<Vector2> Spline(Vector2[] points)
        {
            for (int i = 0; i + 1 < points.Length; i++)
            {
                var p0 = points[Mathf.Max(i - 1, 0)]; var p1 = points[i]; var p2 = points[i + 1]; var p3 = points[Mathf.Min(i + 2, points.Length - 1)];
                int steps = Mathf.Max(2, Mathf.CeilToInt(Vector2.Distance(p1, p2)));
                for (int s = 0; s < steps; s++)
                {
                    float t = (float)s / steps, t2 = t * t, t3 = t2 * t;
                    yield return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
                }
            }
            yield return points[^1];
            yield return new Vector2(float.NaN, float.NaN);
        }
    }
}
