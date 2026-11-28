using SniperGame.DevTools;
using SniperGame.Mission;
using SniperGame.NPC;
using SniperGame.UI;
using SniperGame.Vehicles;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SniperGame.Editor.EditorAssetUtil;
using static SniperGame.Editor.GreyboxKit;

namespace SniperGame.Editor
{
    /// <summary>
    /// Builds Level 5, "Mountain Pass" (Convoy), as a greybox: a mountainside (a 15° slope) with a road
    /// that climbs it in three switchback rows, a police checkpoint on the top row, and tunnel mouths at
    /// both ends; out of sight, the road loops back through the mountain. A three-car convoy drives it:
    /// Ilan Moreau rides in the back of the middle SUV and steps out at the checkpoint to smoke; his two
    /// bodyguards ride behind. Two positions across the valley: an old radio mast (about 375 m) and a rock
    /// ledge (about 510 m). Valley wind 2–4 m/s. At full alert the convoy races off.
    /// Menu: SniperGame > Build Level 5 Mountain Pass. Keeps your edits to the level and target data.
    /// </summary>
    public static class Level5Builder
    {
        public const string ScenePath = "Assets/_Game/Scenes/L05_MountainPass.unity";
        const string NavMeshPath = "Assets/_Game/Scenes/L05_MountainPass_NavMesh.asset";

        // The mountainside: a plane rising 15° to the north from the valley floor at z 280
        const float SlopeDegrees = 15f;
        const float SlopeFoot = 280f;
        static float Slope(float z) => (z - SlopeFoot) * Mathf.Tan(SlopeDegrees * Mathf.Deg2Rad);
        // Roads sit on beds 1.5 m above the slope, so the hill never covers them
        internal static float RoadY(float z) => Slope(z) + 1.5f;

        internal const float Row1 = 300f, Row2 = 330f, Row3 = 360f;
        static readonly Vector3 Checkpoint = new Vector3(0f, RoadY(Row3), 365f);
        internal static readonly Vector3 MastEye = new Vector3(248.5f, 56.7f, 82f);
        internal static readonly Vector3 LedgeEye = new Vector3(-100f, 39.7f, -142.5f);

        static readonly Color Grey = new Color(0.55f, 0.56f, 0.58f);
        static readonly Color SuitBlack = new Color(0.09f, 0.09f, 0.10f);

        [MenuItem("SniperGame/Build Level 5 Mountain Pass", priority = 5)]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Everything below loads or creates assets, so it must come after NewScene
            WarmSun();
            Moods.ApplyFor("L05_MountainPass"); // this place's time of day
            var exitPrefab = LevelPrefabBuilder.BuildExit();
            var vantagePrefab = LevelPrefabBuilder.BuildVantage();
            var personPrefab = NpcPrefabBuilder.BuildPerson();

            var env = new GameObject("Environment").transform;
            BuildValley(env);
            var shoulder = BuildMountain(env, exitPrefab, out var boothExit);
            BakeNavMesh(shoulder, NavMeshPath);
            BuildVantagePoints(env, vantagePrefab);
            var path = BuildRoad(env);
            BuildConvoy(path, personPrefab);
            BuildPolice(personPrefab);

            new GameObject("Alert").AddComponent<AlertManager>();
            SpawnPlayer(endlessSpare: false);
            var dev = GameObject.Find("Dev Tools");
            SetBool(dev.AddComponent<DevAlertReadout>(), "visible", false); // F2 shows it
            MountainSounds();
            BuildMission();

            PeopleDresser.DressAll(DressCode.Everyday);
            SoundScapes.ApplyFor("L05_MountainPass"); // this place's echo and extra sounds
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SniperGame] Level 5 greybox built: {ScenePath}");
        }

        // ---------- The valley and the mountain ----------

        internal static void BuildValley(Transform env)
        {
            var grass = GetMaterial("Mountain_Meadow", new Color(0.58f, 0.68f, 0.42f));
            Ground(env, "Valley Floor", new Vector3(0f, 0f, 100f), new Vector2(2400f, 1600f), grass); // wide enough to reach the haze from both positions
            var river = Box(env, "River", new Vector3(0f, 0.04f, 150f), new Vector3(900f, 0.08f, 14f), RiverWater());
            Object.DestroyImmediate(river.GetComponent<Collider>());

            // The rock ledge (south-west) and the old radio mast (south-east) across the valley: the RockLedge and
            // RadioMast models over the shapes, which keep their colliders (ledge top 38.0 m, mast platform 55.0 m)
            var rock = GetMaterial("Harbor_Rock", new Color(0.55f, 0.52f, 0.48f));
            ArtKit.HideKeepCollider(Box(env, "Rock Ledge", new Vector3(LedgeEye.x, 19f, LedgeEye.z - 7.5f), new Vector3(24f, 38f, 18f), rock));
            // A natural crag in code (strata, scree at the foot, a grassy top at exactly 38.0 m over the block's top)
            CragBuilder.Crag(env, "Rock Ledge (crag)", new Rect(LedgeEye.x - 12f, LedgeEye.z - 16.5f, 24f, 18f), 38f, 507, "Assets/_Game/Generated/Mountain/L05_RockLedge.asset");
            var steel = GetMaterial("Harbor_Steel", new Color(0.36f, 0.38f, 0.42f));
            var mast = new GameObject("Radio Mast").transform;
            mast.SetParent(env);
            Vector3 foot = new Vector3(250f, 0f, 80f);
            Box(mast, "Base", foot + new Vector3(0f, 2f, 0f), new Vector3(10f, 4f, 10f), rock);
            foreach (var x in new[] { -2f, 2f })
                foreach (var z in new[] { -2f, 2f })
                    Box(mast, "Leg", foot + new Vector3(x, 29.5f, z), new Vector3(0.4f, 51f, 0.4f), steel);
            Box(mast, "Platform", foot + new Vector3(0f, 54.85f, 0f), new Vector3(6f, 0.3f, 6f), steel);
            var aerial = Box(mast, "Aerial", foot + new Vector3(0f, 62f, 0f), new Vector3(0.25f, 14f, 0.25f), steel);
            Object.DestroyImmediate(aerial.GetComponent<Collider>());
            ArtKit.HideKeepCollider(mast.gameObject);
            ArtKit.Place("Mountain", "RadioMast", mast, foot);

            // Pine woods on the valley floor, in clumps and clearings; none in a line of fire
            Pines(env, "Valley", new Rect(-700f, -500f, 1400f, 750f), 9f, 0.45f, z => 0f, 505,
                new Rect(-700f, 136f, 1400f, 28f),                              // the river
                new Rect(LedgeEye.x - 26f, LedgeEye.z - 34f, 52f, 52f),         // the rock ledge
                new Rect(236f, 66f, 28f, 28f));                                 // the mast

            // Snowy peaks all along the far side, closing the view
            var far = GetMaterial("Mountain_Far", new Color(0.62f, 0.66f, 0.72f));
            float[] peaksX = { -320f, -120f, 90f, 290f };
            for (int i = 0; i < peaksX.Length; i++)
            {
                float size = 230f + (i % 2) * 70f;
                var peak = Box(env, "Peak", new Vector3(peaksX[i], 30f, 820f + (i % 2) * 60f), Vector3.one * size, far);
                peak.transform.rotation = Quaternion.Euler(45f, 45f, 0f);
                ArtKit.HideKeepCollider(peak);
            }
            var peaks = new GameObject("Far Peaks").transform;
            peaks.SetParent(env);
            foreach (var (x, z, s, yaw) in new[]
            {
                (-560f, 760f, 0.9f, 20f), (-330f, 840f, 1.1f, 70f), (-120f, 900f, 1.25f, 140f), (90f, 840f, 1.05f, 200f),
                (300f, 900f, 1.2f, 260f), (520f, 780f, 0.95f, 320f), (-760f, 560f, 0.85f, 110f), (740f, 560f, 0.9f, 30f)
            })
            {
                var peak = ArtKit.Place("Mountain", "FarPeak", peaks, new Vector3(x, 0f, z), yaw);
                peak.transform.localScale = new Vector3(s, s * 0.95f, s);
                foreach (var r in peak.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        /// <summary>The river (and the gala's pond style): the stylised water, a gentle flow, no foam on a box.</summary>
        static Material RiverWater()
        {
            const string path = "Assets/_Game/Materials/River_Water.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("SniperGame/Stylized Water"));
            mat.SetColor("_DeepColor", new Color(0.24f, 0.50f, 0.58f, 0.92f));
            mat.SetFloat("_RippleScale", 0.3f);
            mat.SetFloat("_RippleSpeed", 1.1f);
            mat.SetFloat("_WaveHeight", 0f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>
        /// Pines (the PineTree models, small and large) on a jittered grid over <paramref name="area"/> (x, z), in
        /// clumps where a soft noise pattern says so, standing on the ground at <paramref name="groundY"/>. Any tree
        /// that would stand in a line of fire to the roads or the checkpoint is left out. Merged into one mesh.
        /// </summary>
        static void Pines(Transform env, string name, Rect area, float spacing, float openness, System.Func<float, float> groundY, int seed, params Rect[] avoid)
        {
            var random = new System.Random(seed);
            var targets = RoadTargets();
            var temp = new GameObject(name + " Pines (temp)");
            int count = 0;
            for (float x = area.xMin; x < area.xMax; x += spacing)
                for (float z = area.yMin; z < area.yMax; z += spacing)
                {
                    float px = x + (float)(random.NextDouble() - 0.5) * spacing * 0.9f;
                    float pz = z + (float)(random.NextDouble() - 0.5) * spacing * 0.9f;
                    if (Mathf.PerlinNoise(px * 0.02f + 3f, pz * 0.02f + 17f) < openness) continue; // a meadow
                    if (System.Array.Exists(avoid, r => r.Contains(new Vector2(px, pz)))) continue; // roads, river, the positions
                    bool large = random.NextDouble() < 0.35;
                    float scale = 0.75f + (float)random.NextDouble() * 0.6f;
                    float height = (large ? 11.2f : 7.1f) * scale;
                    float y = groundY(pz);
                    var box = new Bounds(new Vector3(px, y + height / 2f, pz), new Vector3(3.5f * scale, height, 3.5f * scale));
                    if (CutsALine(box, targets)) continue;
                    var tree = ArtKit.Place("Mountain", large ? "PineTreeLarge" : "PineTree", temp.transform, new Vector3(px, y - 0.2f, pz), random.Next(360));
                    tree.transform.localScale = new Vector3(scale, scale * (0.9f + (float)random.NextDouble() * 0.25f), scale);
                    count++;
                }
            var merged = ArtKit.Merge(temp, $"Assets/_Game/Generated/Mountain/L05_Pines_{name}.asset", name + " Pines");
            merged.transform.SetParent(env, true);
            Object.DestroyImmediate(temp);
            Debug.Log($"[SniperGame] {name} pines: {count}");
        }

        /// <summary>What both positions must see: the three road rows and the checkpoint shoulder, at car and head height.</summary>
        internal static System.Collections.Generic.List<Vector3> RoadTargets()
        {
            var points = new System.Collections.Generic.List<Vector3>();
            foreach (var (row, from, to) in new[] { (Row1, -160f, 110f), (Row2, -115f, 130f), (Row3, -128f, 150f) })
                for (float x = from; x <= to; x += 8f)
                    foreach (var up in new[] { 1.0f, 1.8f })
                        points.Add(new Vector3(x, RoadY(row) + up, row - 3f));
            for (float x = -45f; x <= 45f; x += 6f) points.Add(new Vector3(x, RoadY(Row3) + 1.7f, 355f));
            return points;
        }

        static bool CutsALine(Bounds box, System.Collections.Generic.List<Vector3> targets)
        {
            foreach (var eye in new[] { MastEye, LedgeEye })
                foreach (var target in targets)
                {
                    Vector3 to = target - eye;
                    if (box.IntersectRay(new Ray(eye, to), out float d) && d < to.magnitude) return true;
                }
            return false;
        }

        /// <summary>The mountainside, road beds, tunnel mouths and the checkpoint. Returns the walkable shoulder.</summary>
        internal static Transform BuildMountain(Transform env, GameObject exitPrefab, out NpcExit boothExit)
        {
            var hill = GetMaterial("Mountain_Hill", new Color(0.52f, 0.60f, 0.40f));
            var bed = GetMaterial("Mountain_Bed", new Color(0.62f, 0.56f, 0.48f));
            var rock = GetMaterial("Harbor_Rock", new Color(0.55f, 0.52f, 0.48f));
            var dark = GetMaterial("Mountain_TunnelDark", new Color(0.08f, 0.08f, 0.09f));

            // One big tilted slab: its top face is the slope; the hidden part of the road runs inside it
            var slope = Quaternion.Euler(-SlopeDegrees, 0f, 0f);
            Vector3 normal = slope * Vector3.up;
            float midZ = 485f;
            var slab = Box(env, "Mountainside", new Vector3(0f, Slope(midZ), midZ) - normal * 15f, new Vector3(700f, 30f, 445f), hill);
            slab.transform.rotation = slope;

            // Flat road beds for the three rows (with a shoulder on the valley side), and fills under the hairpins.
            // What you see on the rows: RoadBed pieces (asphalt, lines, gravel) and guard rails on the valley side,
            // except along the checkpoint, where people stand
            var art = new GameObject("Road Art").transform;
            art.SetParent(env);
            foreach (var (name, centreX, length, row) in new[] { ("Road Bed 1", -26f, 276f, Row1), ("Road Bed 2", 7.5f, 249f, Row2), ("Road Bed 3", 10f, 280f, Row3) })
            {
                ArtKit.HideKeepCollider(Box(env, name, new Vector3(centreX, RoadY(row) - 4f, row - 1.25f), new Vector3(length, 8f, 11.5f), bed));
                int pieces = Mathf.RoundToInt(length / 10f);
                float piece = length / pieces;
                for (int i = 0; i < pieces; i++)
                {
                    float x = centreX - length / 2f + (i + 0.5f) * piece;
                    ArtKit.Place("Mountain", "RoadBed", art, new Vector3(x, RoadY(row), row)).transform.localScale = new Vector3(piece / 10f, 1f, 1f);
                }
                int rails = Mathf.FloorToInt(length / 4f);
                for (int i = 0; i < rails; i++)
                {
                    float x = centreX - length / 2f + (i + 0.5f) * 4f;
                    if (row == Row3 && Mathf.Abs(x) < 48f) continue; // the checkpoint shoulder
                    ArtKit.Place("Mountain", "GuardRail", art, new Vector3(x, RoadY(row), row - 6.7f));
                }
            }
            var roadArt = ArtKit.Merge(art.gameObject, "Assets/_Game/Generated/Mountain/L05_Road.asset", "Road Art (merged)");
            Object.DestroyImmediate(art.gameObject);
            roadArt.transform.SetParent(env, true);
            foreach (var (x, z) in new[] { (140f, 315f), (-140f, 345f) })
            {
                var top = new Vector3(x, Slope(z) + 1.5f, z);
                var fill = Box(env, "Hairpin Bed", top - normal * 1.5f, new Vector3(40f, 3f, 50f), bed);
                fill.transform.rotation = slope;
                ArtKit.HideKeepCollider(fill); // BuildRoad draws the bend's own road and bed
            }

            // Tunnel mouths: rock blocks with a dark opening facing the road
            Box(env, "Tunnel West", new Vector3(-182f, 10f, 304.5f), new Vector3(36f, 20f, 31f), rock);
            ArtKit.HideKeepCollider(Box(env, "Tunnel West Mouth", new Vector3(-163.9f, RoadY(Row1) + 2.5f, Row1), new Vector3(0.1f, 5f, 7f), dark));
            Box(env, "Tunnel East", new Vector3(168f, 25f, 366f), new Vector3(36f, 30f, 34f), rock);
            ArtKit.HideKeepCollider(Box(env, "Tunnel East Mouth", new Vector3(149.9f, RoadY(Row3) + 2.5f, Row3), new Vector3(0.1f, 5f, 7f), dark));
            ArtKit.Place("Mountain", "TunnelPortal", env, new Vector3(-163.9f, RoadY(Row1), Row1), 90f);
            ArtKit.Place("Mountain", "TunnelPortal", env, new Vector3(149.9f, RoadY(Row3), Row3), -90f);
            // The rock round each tunnel: a crag over the old block (which keeps its collider), set 10 m back from the
            // road so the portal stands clear in front of it
            // Behind each portal the rock is carved back past the portal's 9 m dark mouth, so nothing blocks the road:
            // (the portal's front x, which way the road leaves it, the road's z and height)
            foreach (var (name, footprint, baseY, top, mouthX, outward, roadZ, roadY) in new[]
            {
                ("Tunnel West", new Rect(-200f, 289f, 26f, 31f), 0f, 20f, -163.9f, 1f, Row1, RoadY(Row1)),
                ("Tunnel East", new Rect(160f, 349f, 26f, 34f), 10f, 30f, 149.9f, -1f, Row3, RoadY(Row3))
            })
            {
                float back = mouthX - outward * 9.5f; // just behind the portal's dark inside
                Vector3 Carve(Vector3 p)
                {
                    if (Mathf.Abs(p.z - roadZ) > 7f || p.y < roadY - 1f || p.y > roadY + 9.4f) return p;
                    if ((p.x - back) * outward > 0f) p.x = back; // was in front of the recess
                    return p;
                }
                ArtKit.HideKeepCollider(env.Find(name).gameObject);
                CragBuilder.Crag(env, name + " (crag)", footprint, top, name.Length * 31, $"Assets/_Game/Generated/Mountain/L05_{name.Replace(" ", "")}.asset", baseY, Carve);
                // The portal's dark inside is open at the back: close it with darkness, so the road seems to run on
                // deep into the mountain (the convoy drives through it and is gone)
                var depth = Box(env, name + " Darkness", new Vector3(mouthX - outward * 8.9f, roadY + 3f, roadZ), new Vector3(0.05f, 6.5f, 8.5f),
                    GetUnlitMaterial("Mountain_TunnelDepth", new Color(0.02f, 0.02f, 0.025f)));
                Object.DestroyImmediate(depth.GetComponent<Collider>());
            }

            // The checkpoint: a flat shoulder people can walk on, a booth and a raised barrier
            var shoulder = new GameObject("Checkpoint (walkable)").transform;
            shoulder.SetParent(env);
            Box(shoulder, "Shoulder", new Vector3(0f, RoadY(Row3) - 1f, 359f), new Vector3(90f, 2f, 14f), bed);
            ArtKit.HideKeepCollider(Box(shoulder, "Police Booth", new Vector3(-4f, RoadY(Row3) + 1.3f, 365.2f), new Vector3(2.6f, 2.6f, 2.2f), GetMaterial("Mountain_Booth", new Color(0.92f, 0.92f, 0.88f))));
            ArtKit.HideKeepCollider(Box(shoulder, "Booth Roof", new Vector3(-4f, RoadY(Row3) + 2.75f, 365.2f), new Vector3(3f, 0.2f, 2.6f), GetMaterial("Mountain_BoothRoof", new Color(0.26f, 0.36f, 0.58f))));
            ArtKit.HideKeepCollider(Box(shoulder, "Barrier Post", new Vector3(6f, RoadY(Row3) + 0.6f, 364.6f), new Vector3(0.4f, 1.2f, 0.4f), rock));
            ArtKit.Place("Mountain", "PoliceBooth", env, new Vector3(-4f, RoadY(Row3), 365.2f), 180f);
            // The barrier's arm stands raised, so the convoy can pass (the model's arm turned up about its hinge)
            var barrier = ArtKit.Place("Mountain", "Barrier", env, new Vector3(6f, RoadY(Row3), 364.6f), 180f);
            barrier.transform.Find("Arm").localRotation = Quaternion.Euler(-90f, 0f, 0f);
            WindPropsBuilder.Flag(env, "Checkpoint Flag", new Vector3(-8f, RoadY(Row3), 365.5f), 6f, new Color(0.26f, 0.36f, 0.58f));
            boothExit = Exit(new GameObject("Exits").transform, "Police booth", new Vector3(-4f, RoadY(Row3), 363.8f), exitPrefab);

            // Pines on the mountainside: thick above the top row and on the flanks, and between the rows only where
            // they hide nothing (most of those are left out by the line-of-fire check)
            Pines(env, "Mountainside", new Rect(-340f, 268f, 680f, 420f), 8f, 0.32f, z => Slope(z), 506,
                new Rect(-172f, Row1 - 10f, 296f, 18f), new Rect(-125f, Row2 - 10f, 269f, 18f), new Rect(-138f, Row3 - 10f, 300f, 18f), // the rows
                new Rect(116f, 286f, 48f, 58f), new Rect(-164f, 316f, 48f, 58f),  // the hairpins
                new Rect(-205f, 285f, 46f, 40f), new Rect(146f, 345f, 46f, 42f),  // the tunnel mouths
                new Rect(-50f, 348f, 100f, 24f));                                 // the checkpoint
            return shoulder;
        }

        // ---------- The road and the convoy ----------

        internal static VehiclePath BuildRoad(Transform env)
        {
            var path = new GameObject("Road (path)").AddComponent<VehiclePath>();
            void Add(float x, float y, float z)
            {
                var p = new GameObject($"Point {path.transform.childCount + 1}").transform;
                p.SetParent(path.transform);
                p.position = new Vector3(x, y, z);
            }

            // Row 1, west to east, out of the west tunnel
            foreach (var x in new[] { -160f, -100f, -40f, 20f, 80f, 110f }) Add(x, RoadY(Row1), Row1);
            // Hairpin up to row 2
            Add(138f, RoadY(307f), 307f); Add(146f, RoadY(320f), 320f); Add(130f, RoadY(Row2), Row2);
            // Row 2, east to west
            foreach (var x in new[] { 90f, 30f, -30f, -90f, -115f }) Add(x, RoadY(Row2), Row2);
            // Hairpin up to row 3
            Add(-140f, RoadY(338f), 338f); Add(-146f, RoadY(352f), 352f); Add(-128f, RoadY(Row3), Row3);
            // Row 3, past the checkpoint, into the east tunnel
            foreach (var x in new[] { -90f, -45f, 0f, 45f, 90f, 150f }) Add(x, RoadY(Row3), Row3);
            // Out of sight, inside the mountain, back round to the west tunnel
            Add(185f, 23.5f, 380f); Add(200f, 24f, 410f); Add(0f, 20f, 420f); Add(-200f, 16f, 410f); Add(-212f, 8f, 330f); Add(-190f, RoadY(Row1), Row1);

            // The rows and the bends have their own road pieces, so the plain tiles would only cover their lines
            VehicleTestSceneBuilder.DrawRoad(env, path, 7f);
            Object.DestroyImmediate(env.Find("Road Surface").gameObject);
            Hairpin(env, path, "Hairpin East", new Vector3(112f, RoadY(Row1), Row1), new Vector3(132f, RoadY(Row2), Row2), new Vector3(140f, 0f, 315f));
            Hairpin(env, path, "Hairpin West", new Vector3(-117f, RoadY(Row2), Row2), new Vector3(-130f, RoadY(Row3), Row3), new Vector3(-140f, 0f, 345f));
            return path;
        }

        /// <summary>
        /// A hairpin bend's road: asphalt with lines, gravel and an earth bed (CragBuilder.Road) along the convoy's
        /// path between the two rows' road pieces, and guard rails round the outside of the bend.
        /// </summary>
        static void Hairpin(Transform env, VehiclePath path, string name, Vector3 from, Vector3 to, Vector3 bendCentre)
        {
            float d0 = path.NearestDistance(from) - 1f, d1 = path.NearestDistance(to) + 1f;
            var line = new System.Collections.Generic.List<Vector3>();
            for (float d = d0; d <= d1; d += 1f) line.Add(path.PositionAt(d));
            CragBuilder.Road(env, name, line, 4f, $"Assets/_Game/Generated/Mountain/L05_{name.Replace(" ", "")}.asset");

            var rails = new GameObject(name + " Rails");
            for (float d = d0 + 2f; d <= d1 - 2f; d += 4f)
            {
                var p = path.PositionAt(d);
                var right = Vector3.Cross(Vector3.up, path.ForwardAt(d)).normalized;
                var outer = Vector3.Dot(right, p - bendCentre) > 0f ? right : -right;
                ArtKit.Place("Mountain", "GuardRail", rails.transform, p + outer * 5.4f).transform.rotation = Quaternion.LookRotation(outer);
            }
            ArtKit.Merge(rails, $"Assets/_Game/Generated/Mountain/L05_{name.Replace(" ", "")}_Rails.asset", name + " Rails").transform.SetParent(env, true);
            Object.DestroyImmediate(rails);
        }

        static void BuildConvoy(VehiclePath path, GameObject personPrefab)
        {
            var stop = new GameObject("Stop - the checkpoint").AddComponent<VehicleStop>();
            stop.transform.position = Checkpoint;
            SetString(stop, "label", "the checkpoint");
            SetFloat(stop, "seconds", 24f);

            var root = new GameObject("Convoy");
            var lead = VehicleBuilder.Car(root.transform, "Lead Car", new Color(0.20f, 0.24f, 0.34f), suv: false);
            var middle = VehicleBuilder.Car(root.transform, "Moreau's SUV", new Color(0.11f, 0.11f, 0.13f), suv: true);
            var rear = VehicleBuilder.Car(root.transform, "Bodyguards' SUV", new Color(0.11f, 0.11f, 0.13f), suv: true);
            var convoy = root.AddComponent<Convoy>();
            SetRef(convoy, "path", path);
            SetRefArray(convoy, "vehicles", new Object[] { lead, middle, rear });
            SetRefArray(convoy, "stops", new Object[] { stop });
            path.Build();
            SetFloat(convoy, "startDistance", path.NearestDistance(new Vector3(60f, RoadY(Row2), Row2))); // about 40 s from the checkpoint
            SetFloat(convoy, "awayDistance", 250f);

            // Moreau: back right seat; at the checkpoint (or if the tyres are shot) he steps out on the valley side
            var people = new GameObject("People").transform;
            var moreau = Rider(personPrefab, people, "Ilan Moreau (target)", middle, seat: 2, new Vector3(3.4f, 0f, -1f), new Vector3(-20f, RoadY(Row3), 356f));
            var escape = Exit(middle.transform, "Back to the car", middle.transform.TransformPoint(new Vector3(1.7f, 0f, -0.7f)));
            var data = moreau.gameObject.AddComponent<TargetData>();
            SetRef(data, "profile", MoreauProfile());
            SetRef(data, "escapeExit", escape);

            // His bodyguards ride behind and stand by their car while he smokes
            foreach (var (name, seat, spot) in new[] { ("Bodyguard 1", 2, new Vector3(3.2f, 0f, 0.8f)), ("Bodyguard 2", 1, new Vector3(3.6f, 0f, -1.8f)) })
            {
                var guard = Rider(personPrefab, people, name, rear, seat, spot, new Vector3(-30f, RoadY(Row3), 356f));
                guard.gameObject.AddComponent<Guard>();
                SetOutfit(guard.GetComponent<NpcAppearance>(), new Outfit { jacket = SuitBlack, trousers = SuitBlack, glasses = true });
            }

            var alarm = root.AddComponent<ConvoyAlarm>();
            SetRef(alarm, "convoy", convoy);
            SetRef(alarm, "target", moreau);

            var engine = root.AddComponent<EngineSound>();
            SetRef(engine, "convoy", convoy);
            SetRef(engine, "clip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Sfx/engine.ogg"));
        }

        /// <summary>A person who rides in a car and gets out (on the valley side) at the checkpoint or a forced stop.</summary>
        static CarPassenger Rider(GameObject prefab, Transform parent, string name, Vehicle car, int seat, Vector3 standLocal, Vector3 startOnShoulder)
        {
            var person = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            person.name = name;
            person.transform.position = startOnShoulder; // seated as soon as the level starts
            var spot = new GameObject($"{name} - stands here").transform;
            spot.SetParent(car.transform, false);
            spot.localPosition = standLocal;
            spot.localRotation = Quaternion.LookRotation(Vector3.right); // looking out over the valley
            var rider = person.AddComponent<CarPassenger>();
            SetRef(rider, "vehicle", car);
            SetInt(rider, "seat", seat);
            SetString(rider, "getOutAt", "the checkpoint");
            SetBool(rider, "getOutWhenForced", true);
            SetRef(rider, "door", car.transform.Find("Door Right"));
            SetRef(rider, "standSpot", spot);
            return rider;
        }

        /// <summary>Two police officers at the checkpoint (they're the people who'd see something).</summary>
        internal static void BuildPolice(GameObject personPrefab)
        {
            var root = GameObject.Find("People").transform;
            var routes = new GameObject("Routes").transform;
            routes.SetParent(root);
            var uniform = new Outfit
            {
                jacket = PeopleDresser.PoliceShirt, trousers = PeopleDresser.PoliceNavy,
                hat = HatStyle.None // bare-headed: the cap never sat right on these heads
            };
            float y = RoadY(Row3);
            var a = Person(personPrefab, root, "Police Officer 1", Route(routes, "Officer 1 Route",
                (new Vector3(-10f, y, 355.5f), 10f, false, Vector3.back), (new Vector3(12f, y, 355.5f), 10f, false, Vector3.back)));
            var b = Person(personPrefab, root, "Police Officer 2", Route(routes, "Officer 2 Route",
                (new Vector3(-22f, y, 354.5f), 8f, false, Vector3.right), (new Vector3(-38f, y, 356.5f), 8f, false, Vector3.back)));
            SetOutfit(a.GetComponent<NpcAppearance>(), uniform);
            SetOutfit(b.GetComponent<NpcAppearance>(), uniform);
        }

        internal static void BuildVantagePoints(Transform env, GameObject prefab)
        {
            var parent = new GameObject("Vantage Points").transform;
            Point(prefab, parent, "Radio mast", 0, MastEye, Checkpoint);
            Point(prefab, parent, "Rock ledge", 1, LedgeEye, Checkpoint);
            WindPropsBuilder.Flag(env, "Mast Flag", new Vector3(252.5f, 55f, 77.5f), 3f, new Color(0.86f, 0.36f, 0.30f), 1.1f);
            WindPropsBuilder.Flag(env, "Ledge Cairn Flag", new Vector3(LedgeEye.x - 8f, 38f, LedgeEye.z - 4f), 2.5f, new Color(0.95f, 0.80f, 0.30f), 1f);
            WindPropsBuilder.DressInModels(env); // every flag here, the checkpoint's too
        }

        static void Point(GameObject prefab, Transform parent, string name, int order, Vector3 eye, Vector3 lookAt)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = $"Vantage {order + 1} - {name}";
            Vector3 flat = lookAt - eye;
            flat.y = 0f;
            go.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(flat) * Quaternion.Euler(2f, 0f, 0f));
            var point = go.GetComponent<SniperGame.Player.VantagePoint>();
            SetString(point, "displayName", name);
            SetInt(point, "order", order);
        }

        static GameObject Box(Transform parent, string name, Vector3 position, Vector3 scale, Material mat, PrimitiveType shape = PrimitiveType.Cube) =>
            Block(parent, name, position, scale, mat, shape);

        static TargetProfile MoreauProfile() => LoadOrCreateTargetProfile("Target_IlanMoreau", p =>
        {
            p.targetName = "Ilan Moreau";
            p.description = "Grey suit, sunglasses. Rides in the back of the middle SUV; steps out at the police " +
                            "checkpoint to smoke for about 15 s. Two bodyguards in black ride behind him.";
            p.jacketColor = Grey;
            p.trousersColor = Grey;
            p.wearsHat = false;
            p.glasses = true;
            p.accessory = "Cigarette";
        });

        // ---------- Sound and mission ----------

        internal static void MountainSounds()
        {
            var ambience = GameObject.Find("Town Sounds");
            var mountain = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Sfx/ambience_mountain.ogg");
            var gusts = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Sfx/ambience_wind.ogg");
            if (ambience == null || mountain == null) return;
            ambience.name = "Mountain Sounds";
            SetRef(ambience.GetComponent<SniperGame.Audio.AmbienceLoop>(), "clip", mountain);
            if (gusts == null) return;
            var wind = new GameObject("Wind Sounds").AddComponent<SniperGame.Audio.AmbienceLoop>();
            SetRef(wind, "clip", gusts);
            SetFloat(wind, "volume", 0.3f);
        }

        static void BuildMission()
        {
            var level = LoadOrCreateLevel("L05_MountainPass", l =>
            {
                l.title = "Mountain Pass";
                l.location = "A mountain road above the valley";
                l.timeOfDay = "Clear afternoon";
                l.target = MoreauProfile();
                l.briefing = "Mara: \"Moreau moves the Broker's money by road. His convoy stops at the police checkpoint every time; " +
                             "he can't help stepping out for a smoke. Shoot a tyre and they'll stop anywhere, but everyone will know.\"";
                l.windSpeed = 3f;        // valley wind 2–4 m/s
                l.windDirection = 270f;  // down the valley, across both lines of fire
                l.windGusts = 0.33f;
                l.longShotDistance = 450f;
                l.calmDownSeconds = 45f;
                l.focusTimerSeconds = 240f;
            });
            EnsureChallenges(level, new Challenge { kind = ChallengeKind.HitWhileMoving }, new Challenge { kind = ChallengeKind.BodyguardsUntouched });

            var go = new GameObject("Mission");
            var mission = go.AddComponent<MissionManager>();
            var recorder = go.AddComponent<JournalRecorder>();
            SetRef(mission, "level", level);
            SetRef(mission, "difficulty", LoadOrCreateDifficulty("Calm", 6f));
            SetRef(mission, "recorder", recorder);
            SetRef(mission, "dossier", Object.FindFirstObjectByType<DossierScreen>(FindObjectsInactive.Include));
            SetRef(mission, "journal", Object.FindFirstObjectByType<JournalScreen>(FindObjectsInactive.Include));
        }
    }
}
