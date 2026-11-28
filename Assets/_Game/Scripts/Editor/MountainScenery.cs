using System.Collections.Generic;
using System.Linq;
using SniperGame.NPC;
using SniperGame.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SniperGame.Editor.EditorAssetUtil;

namespace SniperGame.Editor
{
    /// <summary>
    /// Makes the Mountain Pass a place that makes sense, in the scenes already built (the level and its daily
    /// contract), without touching the roads, the convoy, the checkpoint or the two positions:
    ///  - one joined-up range instead of a tilted slab with separate cones standing on a plain: the slope the
    ///    road climbs runs on up to a snowy crest, a spur comes down on the west and a buttress stands on the east
    ///    (the two tunnels go into real rock), and the range curves round both ends of the valley;
    ///  - the road comes from somewhere: from a village in the valley, over a bridge, along the river and into
    ///    the west spur by a lower tunnel; it comes out on the first row, climbs the hairpins to the checkpoint and
    ///    leaves by the east tunnel for the pass;
    ///  - the valley is lived in: a winding river, the village with its church tower, fields, a few farms.
    /// The slope between the tunnels is left exactly as it was (the same plane), and no ground, tree or house may
    /// rise into a line from either position to the roads, the checkpoint or anywhere someone waits.
    /// Menu: SniperGame > Setup > Mountain Pass Scenery. Running it again rebuilds the scenery.
    /// </summary>
    public static class MountainScenery
    {
        const string Root = "Mountain Scenery";
        const string Assets = "Assets/_Game/Generated/Mountain/";
        static readonly float Tan = Mathf.Tan(15f * Mathf.Deg2Rad);
        const float Foot = 280f;      // where the slope starts (Level5Builder)
        const float Cell = 20f;       // the ground's grid
        const float TreeLine = 205f;

        // The valley road, from the west end of the valley to the lower tunnel in the west spur
        static readonly Vector3 LowerPortal = new Vector3(-288f, 4.5f, 280f);
        static readonly Vector3 Village = new Vector3(-470f, 0f, 8f);

        static List<(Vector3 eye, Vector3 to)> lines;
        static List<Vector3> road;

        [MenuItem("SniperGame/Setup/Mountain Pass Scenery")]
        public static string BuildEverywhere()
        {
            var log = new System.Text.StringBuilder();
            foreach (var path in new[] { Level5Builder.ScenePath, "Assets/_Game/Scenes/Daily_Mountain.unity" })
            {
                var scene = EditorSceneManager.OpenScene(path);
                log.AppendLine($"{scene.name}: {BuildOpenScene()}");
                EditorSceneManager.SaveScene(scene);
            }
            return log.ToString();
        }

        /// <summary>Builds the scenery in the open scene (not saved here). Returns a line about what it made.</summary>
        public static string BuildOpenScene()
        {
            var env = GameObject.Find("Environment").transform;
            var old = env.Find(Root);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject(Root).transform;
            root.SetParent(env, false);

            // What it replaces stays in the scene, switched off or unseen (their colliders stay as they were)
            foreach (var name in new[] { "Far Peaks", "River", "Valley Pines", "Mountainside Pines" })
                if (env.Find(name) != null) env.Find(name).gameObject.SetActive(false);
            if (env.Find("Mountainside") != null) ArtKit.HideKeepCollider(env.Find("Mountainside").gameObject);

            occupied.Clear();
            GatherLines();
            road = ValleyRoad();
            int lowered = Ground(root);
            River(root);
            Road(root);
            int houses = VillageAndFarms(root);
            int pines = Pines(root);
            return $"ground (lowered under a line of sight at {lowered} points), {houses} buildings, {pines} pines";
        }

        // ---------- Lines of sight ----------

        /// <summary>Every line that must stay clear: from each position to the roads, the checkpoint and wherever someone walks or waits.</summary>
        static void GatherLines()
        {
            var eyes = new List<Vector3> { Level5Builder.MastEye, Level5Builder.LedgeEye };
            foreach (var point in Object.FindObjectsByType<VantagePoint>(FindObjectsSortMode.None))
                eyes.Add(point.transform.position + Vector3.up * 1.6f);
            var targets = Level5Builder.RoadTargets();
            foreach (var waypoint in Object.FindObjectsByType<Waypoint>(FindObjectsSortMode.None))
            {
                targets.Add(waypoint.transform.position + Vector3.up * 1.7f);
                targets.Add(waypoint.transform.position + Vector3.up * 0.9f);
            }
            lines = new List<(Vector3, Vector3)>();
            foreach (var eye in eyes)
                foreach (var target in targets)
                    lines.Add((eye, target));
        }

        static bool CutsALine(Bounds box)
        {
            foreach (var (eye, to) in lines)
                if (box.IntersectRay(new Ray(eye, to - eye), out float d) && d < (to - eye).magnitude) return true;
            return false;
        }

        /// <summary>How high the ground may be at (x, z) without coming within a few metres of a line of sight passing over it.</summary>
        static float Ceiling(float x, float z)
        {
            float ceiling = float.MaxValue;
            var here = new Vector2(x, z);
            foreach (var (eye, to) in lines)
            {
                Vector2 a = new Vector2(eye.x, eye.z), b = new Vector2(to.x, to.z);
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(here - a, ab) / ab.sqrMagnitude);
                if (Vector2.Distance(here, a + ab * t) > Cell * 0.8f) continue;
                ceiling = Mathf.Min(ceiling, Mathf.Lerp(eye.y, to.y, t) - 5f);
            }
            return ceiling;
        }

        // ---------- The ground ----------

        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        static float Bump(float t) => Mathf.Abs(t) >= 1f ? 0f : (1f - t * t) * (1f - t * t);

        /// <summary>
        /// The height of the land at (x, z), before the lines of sight are cleared. Between the tunnels it is the
        /// old slope exactly; everywhere else it is the range: the slope carried on up to a crest of peaks and
        /// saddles, a spur on the west, a buttress on the east, and high ground curving round the valley's ends.
        /// </summary>
        internal static float Height(float x, float z)
        {
            float slope = Mathf.Max(0f, (z - Foot) * Tan);
            float exact = Smooth(1f - Mathf.Max(-172f - x, x - 160f, 0f) / 50f) * Smooth(1f - Mathf.Max(z - 430f, 0f) / 120f);
            if (exact >= 1f) return slope;

            float broad = Mathf.PerlinNoise(x * 0.004f + 11f, z * 0.004f + 5f);
            float rough = Mathf.PerlinNoise(x * 0.013f + 40f, z * 0.013f + 70f);
            float rise = Smooth((z - 520f) / 430f);
            float crest = 95f + 180f * Mathf.PerlinNoise(x * 0.0032f + 3.1f, 0.5f);
            float massif = slope * (1f - 0.35f * rise) + rise * rise * crest * (0.8f + 0.4f * broad);
            massif *= 1f - 0.45f * Smooth((z - 990f) / 160f); // the far side falls away

            float spur = Bump((x + 262f) / 92f) * Smooth((z - 222f) / 110f) * (36f + 42f * Smooth((z - 300f) / 260f));
            // (it stands by the east tunnel and sinks back into the slope further east, so it is a buttress and not a rampart)
            float buttress = Smooth((x - 165f) / 70f) * (1f - 0.65f * Smooth((x - 300f) / 180f)) * Smooth((z - 338f) / 105f) * (46f + 30f * rough);
            float ends = Smooth((Mathf.Abs(x) - 620f) / 420f) * (120f + 110f * broad) * Smooth((z + 760f) / 500f);

            float land = massif + spur + buttress + ends;
            land += (rough - 0.5f) * 14f * Mathf.Clamp01(land / 30f);
            return Mathf.Lerp(Mathf.Max(0f, land), slope, exact);
        }

        // The ground as it is drawn: heights on a grid (x from -1200, z from -700; z = 280, the slope's foot, is a grid line)
        const float GridX = -1200f, GridZ = -700f;
        const int CellsX = 121, CellsZ = 94;
        static float[,] heights;

        /// <summary>The height of the drawn ground at (x, z): the grid's own triangles, so things stand on it exactly.</summary>
        static float GroundAt(float x, float z)
        {
            float fx = Mathf.Clamp((x - GridX) / Cell, 0f, CellsX - 1.001f), fz = Mathf.Clamp((z - GridZ) / Cell, 0f, CellsZ - 1.001f);
            int i = (int)fx, j = (int)fz;
            float u = fx - i, v = fz - j;
            float h00 = heights[i, j], h10 = heights[i + 1, j], h01 = heights[i, j + 1], h11 = heights[i + 1, j + 1];
            if ((i + j) % 2 == 0) return v >= u ? h00 + v * (h01 - h00) + u * (h11 - h01) : h00 + u * (h10 - h00) + v * (h11 - h10);
            return u + v <= 1f ? h00 + u * (h10 - h00) + v * (h01 - h00) : h11 + (1f - u) * (h01 - h11) + (1f - v) * (h10 - h11);
        }

        static int Ground(Transform root)
        {
            const float x0 = GridX, z0 = GridZ;
            int nx = CellsX, nz = CellsZ;
            heights = new float[nx, nz];
            int lowered = 0;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    float x = x0 + i * Cell, z = z0 + j * Cell;
                    float h = Height(x, z);
                    // Never below the old slope (which is known to be clear), but no higher than the lines of sight allow
                    float slope = Mathf.Max(0f, (z - Foot) * Tan);
                    if (h > slope + 0.5f)
                    {
                        float ceiling = Ceiling(x, z);
                        if (h > ceiling) { h = Mathf.Max(slope, ceiling); lowered++; }
                    }
                    heights[i, j] = Mathf.Min(h, RoadCutting(x, z));
                }

            // Flat-shaded, in three colours: meadow, rock where it is steep, snow high up
            var parts = new[] { new List<int>(), new List<int>(), new List<int>() };
            var vertices = new List<Vector3>();
            void Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                if (a.y < 0.02f && b.y < 0.02f && c.y < 0.02f) return; // the valley floor is already there
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                float top = Mathf.Max(a.y, b.y, c.y);
                float snowLine = 250f + 45f * Mathf.PerlinNoise(a.x * 0.01f, a.z * 0.01f);
                int part = top > snowLine ? 2 : normal.y < 0.74f ? 1 : 0;
                int n = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                parts[part].Add(n); parts[part].Add(n + 1); parts[part].Add(n + 2);
            }
            for (int i = 0; i < nx - 1; i++)
                for (int j = 0; j < nz - 1; j++)
                {
                    Vector3 P(int di, int dj) => new Vector3(x0 + (i + di) * Cell, heights[i + di, j + dj], z0 + (j + dj) * Cell);
                    if ((i + j) % 2 == 0) { Triangle(P(0, 0), P(0, 1), P(1, 1)); Triangle(P(0, 0), P(1, 1), P(1, 0)); }
                    else { Triangle(P(0, 0), P(0, 1), P(1, 0)); Triangle(P(1, 0), P(0, 1), P(1, 1)); }
                }

            var mesh = new Mesh { name = "Mountain Range", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.subMeshCount = 3;
            for (int s = 0; s < 3; s++) mesh.SetTriangles(parts[s], s);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh = ArtKit.SaveMesh(mesh, Assets + "L05_Range.asset");

            var ground = new GameObject("Range");
            ground.transform.SetParent(root, false);
            ground.AddComponent<MeshFilter>().sharedMesh = mesh;
            ground.AddComponent<MeshRenderer>().sharedMaterials = new[]
            {
                GetMaterial("Mountain_Hill", new Color(0.52f, 0.60f, 0.40f)),
                GetMaterial("Mountain_RangeRock", new Color(0.56f, 0.54f, 0.52f)),
                GetMaterial("Mountain_Snow", new Color(0.95f, 0.96f, 0.98f))
            };
            ground.AddComponent<MeshCollider>().sharedMesh = mesh; // a bullet that strays lands on the mountain, not inside it
            return lowered;
        }

        // ---------- The river, the valley road, the village ----------

        static float RiverZ(float x) => 150f + 24f * Mathf.Sin(x / 140f) + 9f * Mathf.Sin(x / 53f + 1f);

        static void River(Transform root)
        {
            var water = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/River_Water.mat");
            var temp = new GameObject("River (temp)");
            const float step = 16f;
            for (float x = -1150f; x < 1150f; x += step)
            {
                Vector3 a = new Vector3(x, 0.05f, RiverZ(x)), b = new Vector3(x + step, 0.05f, RiverZ(x + step));
                var piece = Cube(temp.transform, (a + b) * 0.5f, new Vector3(14f, 0.06f, Vector3.Distance(a, b) + 3f), water);
                piece.transform.rotation = Quaternion.LookRotation(b - a);
            }
            ArtKit.Merge(temp, Assets + "L05_River.asset", "River (winding)").transform.SetParent(root, true);
            Object.DestroyImmediate(temp);
        }

        /// <summary>The valley road's centre line: in from the west, through the village, over the bridge, up to the lower tunnel.</summary>
        static List<Vector3> ValleyRoad()
        {
            float bridgeX = -372f;
            var knots = new[]
            {
                new Vector3(-1150f, 0.15f, -90f), new Vector3(-800f, 0.15f, -60f), new Vector3(-600f, 0.15f, -20f), Village + new Vector3(0f, 0.15f, 0f),
                new Vector3(-405f, 0.15f, 70f), new Vector3(bridgeX, 0.6f, RiverZ(bridgeX) - 16f), new Vector3(bridgeX, 0.6f, RiverZ(bridgeX) + 16f),
                new Vector3(-350f, 0.3f, 215f), new Vector3(-322f, 2.2f, 250f), LowerPortal, LowerPortal + new Vector3(10f, 0.3f, 12f)
            };
            var line = new List<Vector3>();
            for (int i = 0; i < knots.Length - 1; i++)
            {
                Vector3 p0 = knots[Mathf.Max(i - 1, 0)], p1 = knots[i], p2 = knots[i + 1], p3 = knots[Mathf.Min(i + 2, knots.Length - 1)];
                int steps = Mathf.Max(2, Mathf.RoundToInt(Vector3.Distance(p1, p2) / 6f));
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps; // Catmull-Rom through the knots
                    line.Add(0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (3f * p1 - p0 - 3f * p2 + p3) * t * t * t));
                }
            }
            line.Add(knots[knots.Length - 1]);
            return line;
        }

        /// <summary>
        /// How high the ground may stand beside the valley road, so the road runs in a cutting up to the lower
        /// tunnel instead of under the hill: level with the road close by, banking up 1 in 2 further out. The
        /// last stretch, inside the tunnel, cuts nothing.
        /// </summary>
        static float RoadCutting(float x, float z)
        {
            float cap = float.MaxValue;
            foreach (var p in road)
            {
                if (p.z > LowerPortal.z + 0.5f) break; // past the portal: inside the spur
                float d = Mathf.Sqrt((p.x - x) * (p.x - x) + (p.z - z) * (p.z - z));
                if (d < 40f) cap = Mathf.Min(cap, Mathf.Max(0f, p.y - 0.5f) + Mathf.Max(0f, d - 12f) * 0.5f);
            }
            return cap;
        }

        static float DistanceToRoad(float x, float z)
        {
            float best = float.MaxValue;
            foreach (var p in road) best = Mathf.Min(best, (p.x - x) * (p.x - x) + (p.z - z) * (p.z - z));
            return Mathf.Sqrt(best);
        }

        static void Road(Transform root)
        {
            CragBuilder.Road(root, "Valley Road", road, 1.2f, Assets + "L05_ValleyRoad.asset");

            // The bridge: a stone deck with low walls, where the road crosses the river
            var stone = GetMaterial("Mountain_BridgeStone", new Color(0.70f, 0.66f, 0.60f));
            float x = -372f, z = RiverZ(x);
            var bridge = new GameObject("Bridge (temp)");
            Cube(bridge.transform, new Vector3(x, 0.15f, z), new Vector3(10.5f, 0.7f, 26f), stone);
            foreach (float side in new[] { -5f, 5f })
                Cube(bridge.transform, new Vector3(x + side, 0.95f, z), new Vector3(0.5f, 0.9f, 26f), stone);
            foreach (float along in new[] { -8f, 8f })
                Cube(bridge.transform, new Vector3(x, -0.6f, z + along), new Vector3(9f, 1.6f, 2f), stone); // piers
            ArtKit.Merge(bridge, Assets + "L05_Bridge.asset", "Bridge").transform.SetParent(root, true);
            Object.DestroyImmediate(bridge);

            // The lower tunnel: the same portal as the two above, set into the foot of the west spur
            Vector3 into = (road[road.Count - 1] - LowerPortal).normalized;
            float yaw = Mathf.Atan2(into.x, into.z) * Mathf.Rad2Deg;
            ArtKit.Place("Mountain", "TunnelPortal", root, LowerPortal, yaw + 180f, "Lower Tunnel Portal");
            var dark = Cube(root, LowerPortal + into * 8.9f + Vector3.up * 3f, new Vector3(8.5f, 6.5f, 0.05f), GetUnlitMaterial("Mountain_TunnelDepth", new Color(0.02f, 0.02f, 0.025f)));
            dark.name = "Lower Tunnel Darkness";
            dark.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Vector3 behind = LowerPortal + into * 16f;
            CragBuilder.Crag(root, "Lower Tunnel (crag)", new Rect(behind.x - 15f, behind.z - 12f, 30f, 24f), 19f, 733, Assets + "L05_LowerTunnel.asset", 0f,
                p => Vector3.Dot(p - LowerPortal, into) < 9.5f && Mathf.Abs(Vector3.Dot(p - LowerPortal, Vector3.Cross(Vector3.up, into))) < 7f && p.y < LowerPortal.y + 9.4f
                    ? p + into * (9.5f - Vector3.Dot(p - LowerPortal, into)) : p);
        }

        static int VillageAndFarms(Transform root)
        {
            var wall = GetMaterial("Mountain_ChaletWall", new Color(0.95f, 0.90f, 0.80f));
            var wood = GetMaterial("Mountain_ChaletWood", new Color(0.50f, 0.36f, 0.26f));
            var roofs = new[] { GetMaterial("Mountain_ChaletRoof", new Color(0.70f, 0.36f, 0.28f)), GetMaterial("Mountain_ChaletRoofDark", new Color(0.42f, 0.30f, 0.26f)) };
            var fields = new[] { GetMaterial("Mountain_FieldGold", new Color(0.86f, 0.76f, 0.42f)), GetMaterial("Mountain_FieldGreen", new Color(0.50f, 0.66f, 0.36f)), GetMaterial("Mountain_FieldEarth", new Color(0.62f, 0.50f, 0.38f)) };
            var random = new System.Random(511);
            var temp = new GameObject("Village (temp)");
            int count = 0;

            void Chalet(Vector3 at, float yaw, float width, float depth, float height)
            {
                var size = new Vector3(Mathf.Max(width, depth) + 2f, height + 4f, Mathf.Max(width, depth) + 2f);
                if (CutsALine(new Bounds(at + Vector3.up * size.y * 0.5f, size))) return;
                var house = new GameObject("Chalet").transform;
                house.SetParent(temp.transform);
                house.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
                Cube(house, new Vector3(0f, height * 0.3f, 0f), new Vector3(width, height * 0.6f, depth), wall, true);
                Cube(house, new Vector3(0f, height * 0.8f, 0f), new Vector3(width, height * 0.4f, depth), wood, true); // the timbered upper floor
                var roof = roofs[random.Next(roofs.Length)];
                float pitch = 32f, half = width * 0.5f + 0.7f, run = half / Mathf.Cos(pitch * Mathf.Deg2Rad);
                foreach (float side in new[] { -1f, 1f })
                {
                    var pane = Cube(house, new Vector3(side * half * 0.5f, height + half * 0.5f * Mathf.Tan(pitch * Mathf.Deg2Rad), 0f), new Vector3(run, 0.3f, depth + 1.4f), roof, true);
                    pane.transform.localRotation = Quaternion.Euler(0f, 0f, -side * pitch);
                }
                count++;
            }

            // The village: a main street along the valley road, and a church
            for (int i = 0; i < 16; i++)
            {
                float along = -70f + i * 9.5f + (float)random.NextDouble() * 3f;
                float side = (i % 2 == 0 ? 1f : -1f) * (12f + (float)random.NextDouble() * 9f + (i % 4 < 2 ? 0f : 16f));
                Vector3 at = Village + new Vector3(along * 0.92f, 0f, along * 0.28f) + new Vector3(-0.28f, 0f, 0.92f) * side;
                if (DistanceToRoad(at.x, at.z) < 9f) continue;
                Chalet(at, 17f + random.Next(-12, 13) + (random.Next(2) == 0 ? 90f : 0f), 7f + random.Next(4), 9f + random.Next(5), 5f + (float)random.NextDouble() * 2f);
            }
            Vector3 church = Village + new Vector3(18f, 0f, 44f);
            if (!CutsALine(new Bounds(church + Vector3.up * 12f, new Vector3(18f, 24f, 24f))))
            {
                Chalet(church, 17f, 9f, 18f, 8f);
                ArtKit.Place("Later", "BellTower", root, church + Quaternion.Euler(0f, 17f, 0f) * new Vector3(0f, 0f, -13f), 17f, "Church Tower");
            }

            // Farms up and down the valley, each with a barn
            foreach (var (x, z) in new[] { (-640f, 150f), (-180f, 60f), (60f, -40f), (330f, -120f), (470f, 60f), (620f, 190f), (-90f, 215f), (150f, 222f), (-760f, -180f), (520f, -260f) })
            {
                if (Mathf.Abs(z - RiverZ(x)) < 22f || DistanceToRoad(x, z) < 12f) continue;
                float yaw = random.Next(360);
                Chalet(new Vector3(x, GroundAt(x, z), z), yaw, 8f, 11f, 5.5f);
                Vector3 barn = new Vector3(x, 0f, z) + Quaternion.Euler(0f, yaw, 0f) * new Vector3(15f, 0f, 4f);
                Chalet(new Vector3(barn.x, GroundAt(barn.x, barn.z), barn.z), yaw + 90f, 7f, 13f, 4.5f);
            }

            // Fields round the village and between it and the river
            foreach (var (x, z, w, d, yaw) in new[]
            {
                (-560f, 70f, 70f, 46f, 12f), (-520f, 118f, 60f, 34f, 12f), (-610f, 20f, 54f, 40f, 20f), (-440f, -70f, 80f, 50f, 8f), (-350f, -30f, 60f, 44f, 15f),
                (-300f, 60f, 56f, 40f, 10f), (-250f, 105f, 50f, 32f, 4f), (-520f, -90f, 64f, 40f, 16f), (-170f, 20f, 60f, 36f, 30f), (430f, 20f, 70f, 44f, 350f), (640f, 150f, 60f, 40f, 20f)
            })
            {
                if (Mathf.Abs(z - RiverZ(x)) < d * 0.5f + 10f || DistanceToRoad(x, z) < Mathf.Max(w, d) * 0.5f + 5f) continue;
                Cube(temp.transform, new Vector3(x, 0.04f, z), new Vector3(w, 0.06f, d), fields[random.Next(fields.Length)]).transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }

            ArtKit.Merge(temp, Assets + "L05_Village.asset", "Village and farms").transform.SetParent(root, true);
            Object.DestroyImmediate(temp);
            return count;
        }

        // ---------- The woods ----------

        static int Pines(Transform root)
        {
            // Where no tree may stand: the rows, the hairpins, the tunnel mouths, the checkpoint (as Level5Builder), the positions
            var keepClear = new[]
            {
                new Rect(-172f, 290f, 296f, 18f), new Rect(-125f, 320f, 269f, 18f), new Rect(-138f, 350f, 300f, 18f),
                new Rect(116f, 286f, 48f, 58f), new Rect(-164f, 316f, 48f, 58f), new Rect(-205f, 285f, 46f, 40f), new Rect(146f, 345f, 46f, 42f),
                new Rect(-50f, 348f, 100f, 24f), new Rect(Level5Builder.LedgeEye.x - 26f, Level5Builder.LedgeEye.z - 34f, 52f, 52f), new Rect(236f, 66f, 28f, 28f),
                new Rect(Village.x - 95f, Village.z - 45f, 190f, 110f), new Rect(LowerPortal.x - 20f, LowerPortal.z - 14f, 44f, 40f)
            };
            var random = new System.Random(506);
            var temp = new GameObject("Pines (temp)");
            int count = 0;
            const float spacing = 10f;
            for (float gx = -900f; gx < 900f; gx += spacing)
                for (float gz = -560f; gz < 820f; gz += spacing)
                {
                    float x = gx + (float)(random.NextDouble() - 0.5) * spacing * 0.9f;
                    float z = gz + (float)(random.NextDouble() - 0.5) * spacing * 0.9f;
                    bool onTheMountain = z > 262f;
                    if (Mathf.PerlinNoise(x * 0.02f + 3f, z * 0.02f + 17f) < (onTheMountain ? 0.34f : 0.5f)) continue; // a meadow
                    if (System.Array.Exists(keepClear, r => r.Contains(new Vector2(x, z)))) continue;
                    if (Mathf.Abs(z - RiverZ(x)) < 13f || DistanceToRoad(x, z) < 9f) continue;
                    float y = GroundAt(x, z);
                    if (y > TreeLine - 30f * (float)random.NextDouble()) continue;
                    // Not on a cliff
                    if (Mathf.Abs(GroundAt(x + 4f, z) - GroundAt(x - 4f, z)) > 6.5f || Mathf.Abs(GroundAt(x, z + 4f) - GroundAt(x, z - 4f)) > 6.5f) continue;
                    if (OnAField(x, z)) continue;

                    bool large = random.NextDouble() < 0.35;
                    float scale = 0.75f + (float)random.NextDouble() * 0.6f;
                    float height = (large ? 11.2f : 7.1f) * scale;
                    if (CutsALine(new Bounds(new Vector3(x, y + height / 2f, z), new Vector3(3.5f * scale, height, 3.5f * scale)))) continue;
                    var tree = ArtKit.Place("Mountain", large ? "PineTreeLarge" : "PineTree", temp.transform, new Vector3(x, y - 0.3f, z), random.Next(360));
                    tree.transform.localScale = new Vector3(scale, scale * (0.9f + (float)random.NextDouble() * 0.25f), scale);
                    count++;
                }
            ArtKit.Merge(temp, Assets + "L05_Scenery_Pines.asset", "Pines").transform.SetParent(root, true);
            Object.DestroyImmediate(temp);
            return count;
        }

        // The fields and buildings, as (x, z) boxes, so no pine grows through a roof or in the wheat
        static readonly List<Rect> occupied = new List<Rect>();
        static bool OnAField(float x, float z) => occupied.Exists(r => r.Contains(new Vector2(x, z)));

        // ---------- Small things ----------

        static GameObject Cube(Transform parent, Vector3 position, Vector3 size, Material material, bool local = false)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(cube.GetComponent<Collider>());
            cube.transform.SetParent(parent, false);
            if (local) cube.transform.localPosition = position;
            else cube.transform.position = position;
            cube.transform.localScale = size;
            cube.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!local || parent.parent != null)
            {
                Vector3 centre = cube.transform.position;
                float reach = Mathf.Max(size.x, size.z) * 0.75f;
                occupied.Add(new Rect(centre.x - reach, centre.z - reach, reach * 2f, reach * 2f));
            }
            return cube;
        }
    }
}
