using System.Collections.Generic;
using SniperGame.DevTools;
using SniperGame.Mission;
using SniperGame.NPC;
using SniperGame.UI;
using SniperGame.Vehicles;
using SniperGame.Weapons;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SniperGame.Editor.EditorAssetUtil;
using static SniperGame.Editor.GreyboxKit;

namespace SniperGame.Editor
{
    /// <summary>
    /// Builds Level 8, "The Dam" (The Long Walk), the last chapter, as a greybox: a hydro dam across a
    /// canyon, a reservoir behind it. The Broker (charcoal overcoat, walks with a cane) crosses the crest
    /// to his helicopter and back while it refuels, four bodyguards around him whose ring swings so the
    /// gaps open and close; he stops at the midpoint railing for about 8 s each way.
    /// Two wind areas: the air over the dam and the gorge below it, and the canyon further down, which
    /// blow almost opposite ways, so a shot from the ridge crosses both.
    /// Two positions: the canyon ridge (about 850 m) and the spillway tower in the reservoir (about 600 m;
    /// the helipad guards face that way, and they catch a scope's glint at long range here).
    /// Finishing it ends the story: Mara's last note on the page, the epilogue in the journal.
    /// Menu: SniperGame > Build Level 8 The Dam. Keeps your edits to the level and target data.
    /// </summary>
    public static class Level8Builder
    {
        public const string ScenePath = "Assets/_Game/Scenes/L08_TheDam.unity";
        const string NavMeshPath = "Assets/_Game/Scenes/L08_TheDam_NavMesh.asset";

        // The crest runs along x (−160..160) at z −2.5..2.5, its road at 40 m; the canyon runs off to +z, the reservoir to −z
        internal const float Crest = 40f;
        const float HalfRoad = 2.5f;
        const float BayHalfWidth = 6f, BayFront = 6.5f; // the viewing bay at the middle juts out over the air face
        internal static readonly Vector3 RailingSpot = new Vector3(0f, Crest, 4f);    // in the viewing bay, facing down the canyon
        static readonly Vector3 HelicopterPad = new Vector3(200f, Crest, 0f);
        static readonly Vector3 HelicopterExit = new Vector3(192f, Crest + 0.02f, 3f);
        static readonly Vector3 RidgeEye = new Vector3(-175f, 95f, 830f);
        static readonly Vector3 SpillwayEye = new Vector3(120f, 51.7f, -586.5f);

        static readonly Color Charcoal = new Color(0.30f, 0.30f, 0.33f);
        static readonly Color BlackSuit = new Color(0.08f, 0.08f, 0.09f);

        [MenuItem("SniperGame/Build Level 8 The Dam", priority = 8)]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Everything below loads or creates assets, so it must come after NewScene
            WarmSun();
            Moods.ApplyFor("L08_TheDam"); // dusk, with clear mountain air so the Broker still reads at 850 m (the mood thins the haze)
            var buildingPrefab = LevelPrefabBuilder.BuildBuilding();
            var exitPrefab = LevelPrefabBuilder.BuildExit();
            var vantagePrefab = LevelPrefabBuilder.BuildVantage();
            var personPrefab = NpcPrefabBuilder.BuildPerson();

            var walkable = BuildValley(buildingPrefab, exitPrefab, out var helicopterExit, out var cover);
            BakeNavMesh(walkable, NavMeshPath);
            BuildVantagePoints(vantagePrefab);
            BuildWindAreas();
            BuildHelicopter();
            BuildPeople(personPrefab, helicopterExit, cover);

            new GameObject("Alert").AddComponent<AlertManager>();
            SpawnPlayer(endlessSpare: false);
            var dev = GameObject.Find("Dev Tools");
            SetBool(dev.AddComponent<DevAlertReadout>(), "visible", false); // F2 shows it
            // Late sun on a long lens: the helipad guards can catch your glint from the spillway tower
            var glint = Object.FindFirstObjectByType<ScopeGlint>(FindObjectsInactive.Include);
            if (glint != null) SetFloat(glint, "range", 700f);
            CanyonSounds();
            BuildMission();

            PeopleDresser.DressAll(DressCode.Work);
            SoundScapes.ApplyFor("L08_TheDam"); // this place's echo and extra sounds
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SniperGame] Level 8 greybox built: {ScenePath}");
        }

        // ---------- The valley ----------

        internal static Transform BuildValley(GameObject buildingPrefab, GameObject exitPrefab, out NpcExit helicopterExit, out Transform cover)
        {
            var rock = GetMaterial("Dam_Rock", new Color(0.62f, 0.52f, 0.42f));
            var rockDark = GetMaterial("Dam_RockDark", new Color(0.50f, 0.42f, 0.36f));
            var concrete = GetMaterial("Market_Concrete", new Color(0.70f, 0.70f, 0.68f));
            var gravel = GetMaterial("Dam_Gravel", new Color(0.70f, 0.64f, 0.54f));

            var env = new GameObject("Environment").transform;
            // The canyon below the dam: a gravel floor with the river, walls 80 m high either side
            Ground(env, "Canyon Floor", new Vector3(0f, 0f, 560f), new Vector2(320f, 1100f), gravel);
            Ground(env, "River", new Vector3(0f, 0.3f, 560f), new Vector2(40f, 1100f), WaterMaterial("Dam_RiverWater", 1.4f));
            // Behind the dam: the reservoir between hills; rock shelves at crest height at either end of the dam
            Ground(env, "Reservoir", new Vector3(0f, 36f, -560f), new Vector2(920f, 1120f), WaterMaterial("Dam_LakeWater", 0.4f));
            Box(env, "Reservoir Bed", new Vector3(0f, 17f, -560f), new Vector3(320f, 34f, 1115f), rockDark); // stops shots under the water
            // The canyon walls, the hills round the reservoir and the cliffs either side of the dam: rock boxes that
            // keep their colliders, under big natural crags (layered rock, scree at the foot, a flat top at the same height)
            foreach (var (name, centre, size, r, seed) in new[]
            {
                ("Canyon Wall West", new Vector3(-310f, 40f, 565f), new Vector3(300f, 80f, 1090f), 4f, 801),
                ("Canyon Wall East", new Vector3(310f, 40f, 565f), new Vector3(300f, 80f, 1090f), 4f, 802),
                ("Hills West", new Vector3(-310f, 30f, -570f), new Vector3(300f, 60f, 1060f), 3.5f, 803),
                ("Hills East", new Vector3(310f, 30f, -570f), new Vector3(300f, 60f, 1060f), 3.5f, 804),
                ("Cliff West", new Vector3(-360f, 40f, -10f), new Vector3(200f, 80f, 60f), 2.5f, 805),
                ("Cliff East", new Vector3(360f, 40f, -10f), new Vector3(200f, 80f, 60f), 2.5f, 806)
            })
            {
                ArtKit.HideKeepCollider(Box(env, name, centre, size, name.StartsWith("Cliff") ? rockDark : rock));
                var footprint = new Rect(centre.x - size.x / 2f, centre.z - size.z / 2f, size.x, size.z);
                CragBuilder.Crag(env, name + " (crag)", footprint, size.y, seed, $"Assets/_Game/Generated/Dam/L08_{name.Replace(" ", "")}.asset", 0f, null, r, 48);
            }

            BuildRidge(env, rock);
            BuildSpillwayTower(env, concrete);
            BuildHighlands(env);

            var walkable = new GameObject("Dam (walkable)").transform;
            walkable.SetParent(env);
            BuildDam(walkable, concrete);
            Box(walkable, "Shelf West", new Vector3(-210f, Crest / 2f, -5f), new Vector3(100f, Crest, 50f), rock);
            Box(walkable, "Shelf East", new Vector3(210f, Crest / 2f, -5f), new Vector3(100f, Crest, 50f), rock);
            BuildingKit.Wrap(Building(buildingPrefab, walkable, "Control Building", new Vector3(-200f, Crest, -16f), new Vector3(22f, 8f, 12f), GetMaterial("Debug_Pastel_Butter", new Color(0.95f, 0.88f, 0.66f))), new Vector3(-200f, Crest, 0f));
            BuildHelipad(walkable);

            var exitParent = new GameObject("Exits").transform;
            helicopterExit = Exit(exitParent, "Helicopter", HelicopterExit, exitPrefab);
            Exit(exitParent, "Control building door", new Vector3(-196f, Crest + 0.02f, -9f), exitPrefab);
            Exit(exitParent, "Shelf east path", new Vector3(240f, Crest + 0.02f, -20f), exitPrefab);

            // Behind the helicopter, out of the ridge's sight
            cover = new GameObject("Broker Cover (behind the helicopter)").transform;
            cover.position = HelicopterPad + new Vector3(4f, 0.02f, -7f);
            return walkable;
        }

        /// <summary>The dam: the crest (road on top) with railings both sides, the stepped air face below it, lamps.</summary>
        static void BuildDam(Transform walkable, Material concrete)
        {
            var dam = new GameObject("Dam").transform;
            dam.SetParent(walkable);
            var road = GetMaterial("Hotel_Road", new Color(0.46f, 0.46f, 0.48f));
            Box(dam, "Crest", new Vector3(0f, Crest / 2f, 0f), new Vector3(320f, Crest, HalfRoad * 2f), concrete);
            var surface = Box(dam, "Crest Road", new Vector3(0f, Crest + 0.01f, 0f), new Vector3(320f, 0.02f, HalfRoad * 2f - 0.4f), road);
            Object.DestroyImmediate(surface.GetComponent<Collider>());
            // The downstream (air) face steps out towards the foot; the water face is sheer
            var darker = GetMaterial("Dam_ConcreteDark", new Color(0.60f, 0.60f, 0.58f));
            Box(dam, "Air Face Upper", new Vector3(0f, 15f, 5.5f), new Vector3(320f, 30f, 6f), darker);
            Box(dam, "Air Face Lower", new Vector3(0f, 7.5f, 11.25f), new Vector3(320f, 15f, 5.5f), darker);

            // The viewing bay at the middle: a square platform out over the air face, so there's room for his guards
            Box(dam, "Viewing Bay", new Vector3(0f, Crest / 2f, (HalfRoad + BayFront) / 2f), new Vector3(BayHalfWidth * 2f, Crest, BayFront - HalfRoad), concrete);

            // Railings: a thin top rail at 1 m on posts every 4 m (bullets pass between and over them).
            // The downstream one breaks for the bay, which has its own railing round three sides.
            var steel = GetMaterial("Harbor_Steel", new Color(0.36f, 0.38f, 0.42f));
            Rail(dam, steel, new Vector3(-160f, 0f, -HalfRoad + 0.05f), new Vector3(160f, 0f, -HalfRoad + 0.05f));
            Rail(dam, steel, new Vector3(-160f, 0f, HalfRoad - 0.05f), new Vector3(-BayHalfWidth, 0f, HalfRoad - 0.05f));
            Rail(dam, steel, new Vector3(BayHalfWidth, 0f, HalfRoad - 0.05f), new Vector3(160f, 0f, HalfRoad - 0.05f));
            Rail(dam, steel, new Vector3(-BayHalfWidth + 0.05f, 0f, HalfRoad), new Vector3(-BayHalfWidth + 0.05f, 0f, BayFront - 0.05f));
            Rail(dam, steel, new Vector3(BayHalfWidth - 0.05f, 0f, HalfRoad), new Vector3(BayHalfWidth - 0.05f, 0f, BayFront - 0.05f));
            Rail(dam, steel, new Vector3(-BayHalfWidth, 0f, BayFront - 0.05f), new Vector3(BayHalfWidth, 0f, BayFront - 0.05f));
            Box(dam, "Midpoint Plaque", new Vector3(0f, Crest + 0.6f, BayFront + 0.05f), new Vector3(1.2f, 0.5f, 0.1f), GetMaterial("Embassy_Bronze", new Color(0.62f, 0.46f, 0.24f)));
            for (float x = -140f; x <= 140f; x += 40f)
                Box(dam, "Lamp Post", new Vector3(x, Crest + 2.5f, -HalfRoad + 0.3f), new Vector3(0.15f, 5f, 0.15f), steel);

            // What you see: DamWall sections along the crest (the model's own lamps) with their solid parapets cut
            // away, and Railing models along the real railings, which stay thin so a bullet passes as before. The
            // shapes keep their colliders; the viewing bay stays as it is
            foreach (Transform part in dam)
                if (part.name != "Viewing Bay" && part.name != "Midpoint Plaque") ArtKit.HideKeepCollider(part.gameObject);
            var wall = new GameObject("Dam Wall (models)");
            for (float x = -150f; x <= 150f; x += 20f) ArtKit.Place("Later", "DamWall", wall.transform, new Vector3(x, 0f, 0f));
            var merged = ArtKit.Merge(wall, "Assets/_Game/Generated/Dam/L08_DamWall.asset", "Dam Wall (models)");
            Object.DestroyImmediate(wall);
            merged.transform.SetParent(dam, true);
            CutParapets(merged.GetComponent<MeshFilter>());
            var rails = new GameObject("Railings (models)");
            void Rails(Vector3 from, Vector3 to)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(from, to) / 4f));
                var dir = (to - from).normalized;
                for (int i = 0; i < n; i++)
                    ArtKit.Place("Later", "Railing", rails.transform, Vector3.Lerp(from, to, (i + 0.5f) / n) + Vector3.up * Crest).transform.rotation = Quaternion.LookRotation(Vector3.Cross(dir, Vector3.up));
            }
            Rails(new Vector3(-160f, 0f, -HalfRoad + 0.05f), new Vector3(160f, 0f, -HalfRoad + 0.05f));
            Rails(new Vector3(-160f, 0f, HalfRoad - 0.05f), new Vector3(-BayHalfWidth, 0f, HalfRoad - 0.05f));
            Rails(new Vector3(BayHalfWidth, 0f, HalfRoad - 0.05f), new Vector3(160f, 0f, HalfRoad - 0.05f));
            Rails(new Vector3(-BayHalfWidth + 0.05f, 0f, HalfRoad), new Vector3(-BayHalfWidth + 0.05f, 0f, BayFront - 0.05f));
            Rails(new Vector3(BayHalfWidth - 0.05f, 0f, HalfRoad), new Vector3(BayHalfWidth - 0.05f, 0f, BayFront - 0.05f));
            Rails(new Vector3(-BayHalfWidth, 0f, BayFront - 0.05f), new Vector3(BayHalfWidth, 0f, BayFront - 0.05f));
            ArtKit.Merge(rails, "Assets/_Game/Generated/Dam/L08_Railings.asset", "Railings (models)").transform.SetParent(dam, true);
            Object.DestroyImmediate(rails);
        }

        /// <summary>
        /// Flattens the DamWall's solid parapets (the long strips standing 1.05 m above the crest road at its edges,
        /// tops at 41.1) down to road level in the merged mesh, leaving the road, the lamps and the wall: the thin
        /// railings take their place, so nothing solid hides a fallen man or stands where bullets pass.
        /// </summary>
        static void CutParapets(MeshFilter filter)
        {
            const float road = Crest + 0.05f;
            var mesh = Object.Instantiate(filter.sharedMesh);
            var v = mesh.vertices;
            var flatten = new HashSet<int>();
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var tris = mesh.GetTriangles(s);
                for (int i = 0; i < tris.Length; i += 3)
                {
                    var a = v[tris[i]]; var b = v[tris[i + 1]]; var c = v[tris[i + 2]];
                    bool raised = Mathf.Min(a.y, Mathf.Min(b.y, c.y)) >= Crest - 0.01f && Mathf.Max(a.y, Mathf.Max(b.y, c.y)) <= Crest + 1.2f;
                    bool atEdge = Mathf.Min(Mathf.Abs(a.z), Mathf.Min(Mathf.Abs(b.z), Mathf.Abs(c.z))) >= HalfRoad;
                    if (raised && atEdge) // a parapet face (lamp posts reach higher, so they stay)
                        for (int k = 0; k < 3; k++) flatten.Add(tris[i + k]);
                }
            }
            foreach (int i in flatten) v[i].y = Mathf.Min(v[i].y, road);
            mesh.vertices = v;
            // The model's road surface faces down (it wasn't drawn from above, so the crest looked like a gap with the
            // reservoir showing through): give every road triangle a twin facing the other way
            var materials = filter.GetComponent<MeshRenderer>().sharedMaterials;
            int roadIndex = System.Array.FindIndex(materials, m => m != null && m.name == "Road");
            if (roadIndex >= 0)
            {
                // (with corners of their own, so the two sides keep their own normals)
                var all = new List<Vector3>(v);
                var uvs = new List<Vector2>(mesh.uv.Length == v.Length ? mesh.uv : new Vector2[v.Length]);
                var roadTris = new List<int>(mesh.GetTriangles(roadIndex));
                int count = roadTris.Count;
                for (int i = 0; i < count; i += 3)
                    foreach (int k in new[] { 0, 2, 1 })
                    {
                        roadTris.Add(all.Count);
                        all.Add(v[roadTris[i + k]]);
                        uvs.Add(uvs[roadTris[i + k]]);
                    }
                var subs = new List<int[]>();
                for (int s = 0; s < mesh.subMeshCount; s++) subs.Add(s == roadIndex ? roadTris.ToArray() : mesh.GetTriangles(s));
                mesh.SetVertices(all);
                mesh.SetUVs(0, uvs);
                for (int s = 0; s < subs.Count; s++) mesh.SetTriangles(subs[s], s);
            }
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            filter.sharedMesh = ArtKit.SaveMesh(mesh, "Assets/_Game/Generated/Dam/L08_DamWall_NoParapets.asset");
        }

        /// <summary>The stylised water for the dam's river and reservoir.</summary>
        static Material WaterMaterial(string name, float speed)
        {
            string path = $"Assets/_Game/Materials/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("SniperGame/Stylized Water"));
            mat.SetColor("_DeepColor", new Color(0.18f, 0.40f, 0.50f, 0.94f));
            mat.SetFloat("_RippleScale", 0.15f);
            mat.SetFloat("_RippleSpeed", speed);
            mat.SetFloat("_WaveHeight", 0f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>A straight railing on the crest between two points (heights ignored): the top rail and posts every 4 m.</summary>
        static void Rail(Transform parent, Material steel, Vector3 from, Vector3 to)
        {
            Vector3 mid = (from + to) / 2f;
            float length = Vector3.Distance(from, to);
            bool alongX = Mathf.Abs(to.x - from.x) > Mathf.Abs(to.z - from.z);
            Box(parent, "Railing Top", new Vector3(mid.x, Crest + 1f, mid.z), alongX ? new Vector3(length, 0.06f, 0.06f) : new Vector3(0.06f, 0.06f, length), steel);
            int posts = Mathf.Max(1, Mathf.RoundToInt(length / 4f));
            for (int i = 0; i <= posts; i++)
            {
                Vector3 p = Vector3.Lerp(from, to, i / (float)posts);
                Box(parent, "Railing Post", new Vector3(p.x, Crest + 0.5f, p.z), new Vector3(0.08f, 1f, 0.08f), steel);
            }
        }

        static void BuildHelipad(Transform walkable)
        {
            var pad = new GameObject("Helipad").transform;
            pad.SetParent(walkable);
            var paint = GetMaterial("Dam_PadPaint", new Color(0.95f, 0.80f, 0.28f));
            var deck = Box(pad, "Pad Circle", HelicopterPad + Vector3.up * 0.02f, new Vector3(16f, 0.01f, 16f), GetMaterial("Hotel_Road", new Color(0.46f, 0.46f, 0.48f)), PrimitiveType.Cylinder);
            Object.DestroyImmediate(deck.GetComponent<Collider>());
            var ring = Box(pad, "Pad Ring", HelicopterPad + Vector3.up * 0.025f, new Vector3(13f, 0.01f, 13f), paint, PrimitiveType.Cylinder);
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            WindPropsBuilder.Flag(pad, "Windsock", HelicopterPad + new Vector3(11f, 0f, 8f), 5f, new Color(0.95f, 0.50f, 0.20f), 1.6f);
            Box(pad, "Fuel Bowser", HelicopterPad + new Vector3(-6f, 1.1f, -9f), new Vector3(2.4f, 2.2f, 5f), GetMaterial("Dam_Bowser", new Color(0.80f, 0.24f, 0.20f)));
            // What you see: the Helipad model (its surface 1 m up, so it sits 1 m into the shelf) and a Kenney truck
            // as the fuel bowser; the shapes keep their colliders
            foreach (Transform part in pad)
                if (part.GetComponent<WindFlag>() == null && part.GetComponentInChildren<WindFlag>() == null) ArtKit.HideKeepCollider(part.gameObject);
            ArtKit.Place("Later", "Helipad", pad, HelicopterPad - Vector3.up * 1f, 0f, "Helipad (model)");
            ArtKit.Place("Vehicles/Kenney", "truck", pad, HelicopterPad + new Vector3(-6f, 0f, -9f), 0f, "Fuel Bowser (model)").transform.localScale = Vector3.one * 1.6f;
        }

        /// <summary>
        /// The land round the canyon and the reservoir: high ground beyond the rock walls, and pine woods on it and on
        /// the plateaus, kept back from the rims (so the crags show and no tree stands in a view) and clear of your
        /// ridge. Only scenery: the trees have no colliders.
        /// </summary>
        static void BuildHighlands(Transform env)
        {
            var meadow = GetMaterial("Mountain_Meadow", new Color(0.58f, 0.68f, 0.42f));
            foreach (var side in new[] { -1f, 1f })
                Ground(env, side < 0 ? "Highlands West" : "Highlands East", new Vector3(side * 1000f, 58f, 200f), new Vector2(1080f, 2800f), meadow);
            var pines = new[] { ("Mountain", "PineTree"), ("Mountain", "PineTreeLarge"), ("Mountain", "PineTree") };
            var random = new System.Random(808);
            var ridge = new Rect(RidgeEye.x - 45f, RidgeEye.z - 45f, 75f, 90f);
            foreach (var side in new[] { -1f, 1f })
            {
                string s = side < 0 ? "West" : "East";
                float inner = side < 0 ? -460f : 180f; // the plateaus start 20 m back from each rim
                TownFill.Woods(env, random, "L08", $"Canyon Rim {s}", new Rect(inner, 25f, 280f, 1080f), 13f, 0.35f, ridge, 80f, pines);
                TownFill.Woods(env, random, "L08", $"Reservoir Hills {s}", new Rect(inner, -1095f, 280f, 1050f), 13f, 0.35f, Rect.zero, 60f, pines);
                TownFill.Woods(env, random, "L08", $"Highlands {s}", new Rect(side < 0 ? -1000f : 470f, -1100f, 530f, 2500f), 14f, 0.3f, Rect.zero, 58f, pines);
            }
        }

        /// <summary>A rocky outcrop on the west canyon rim, far down the valley: you lie on top, the dam 850 m off.</summary>
        static void BuildRidge(Transform env, Material rock)
        {
            float top = RidgeEye.y - 1.7f; // 93.3
            ArtKit.HideKeepCollider(Box(env, "Ridge Outcrop", new Vector3(RidgeEye.x - 3f, (80f + top) / 2f, RidgeEye.z + 2f), new Vector3(10f, top - 80f, 10f), rock));
            // A natural crag on the rim, its flat top exactly where you lie
            CragBuilder.Crag(env, "Ridge Outcrop (crag)", new Rect(RidgeEye.x - 8f, RidgeEye.z - 3f, 10f, 10f), top - 80f, 807, "Assets/_Game/Generated/Dam/L08_Ridge.asset", 80f);
            WindPropsBuilder.Flag(env, "Ridge Cairn Flag", new Vector3(RidgeEye.x - 6f, top, RidgeEye.z + 5f), 2.5f, new Color(0.95f, 0.80f, 0.30f), 1.1f);
        }

        /// <summary>The spillway intake tower standing in the reservoir: you lie on its roof by the cap house.</summary>
        static void BuildSpillwayTower(Transform env, Material concrete)
        {
            float roof = SpillwayEye.y - 1.7f; // 50
            var tower = new GameObject("Spillway Tower").transform;
            tower.SetParent(env);
            var foot = new Vector3(SpillwayEye.x, 0f, SpillwayEye.z - 3.5f);
            ArtKit.HideKeepCollider(Box(tower, "Shaft", foot + Vector3.up * (roof / 2f), new Vector3(8f, roof, 8f), concrete));
            ArtKit.HideKeepCollider(Box(tower, "Cap House", foot + new Vector3(0f, roof + 1.5f, -2f), new Vector3(5f, 3f, 3.5f), GetMaterial("Debug_Pastel_Sky", new Color(0.74f, 0.82f, 0.90f))));
            WindPropsBuilder.Flag(tower, "Tower Flag", foot + new Vector3(3f, roof, -3.5f), 3f, new Color(0.40f, 0.60f, 0.82f), 1.1f);
            // What you see: the SpillwayTower model, its deck (26.5 m in the model) at the roof, the cap house behind
            // you and the footbridge stub pointing at the dam
            ArtKit.Place("Later", "SpillwayTower", tower, foot + Vector3.up * (roof - 26.5f), 0f, "Spillway Tower (model)");
        }

        static GameObject Building(GameObject prefab, Transform parent, string name, Vector3 footCentre, Vector3 size, Material mat)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            go.transform.position = footCentre;
            go.transform.localScale = size;
            go.GetComponentInChildren<Renderer>().sharedMaterial = mat;
            return go;
        }

        static GameObject Box(Transform parent, string name, Vector3 position, Vector3 scale, Material mat, PrimitiveType shape = PrimitiveType.Cube) =>
            Block(parent, name, position, scale, mat, shape);

        internal static void BuildVantagePoints(GameObject prefab)
        {
            var parent = new GameObject("Vantage Points").transform;
            Point(prefab, parent, "Canyon ridge", 0, RidgeEye, RailingSpot);
            Point(prefab, parent, "Spillway tower", 1, SpillwayEye, RailingSpot);
        }

        static void Point(GameObject prefab, Transform parent, string name, int order, Vector3 eye, Vector3 lookAt)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = $"Vantage {order + 1} - {name}";
            Vector3 flat = lookAt - eye;
            flat.y = 0f;
            go.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(flat) * Quaternion.Euler(3f, 0f, 0f));
            var point = go.GetComponent<SniperGame.Player.VantagePoint>();
            SetString(point, "displayName", name);
            SetInt(point, "order", order);
        }

        /// <summary>
        /// Two winds besides the level's own (which blows over the reservoir): the air over the dam and the gorge
        /// just below it, turned almost right round, and the canyon further down, stronger and gustier.
        /// </summary>
        internal static void BuildWindAreas()
        {
            var parent = new GameObject("Wind Areas").transform;
            Area(parent, "Wind - Dam Air", new Vector3(0f, 80f, 190f), new Vector3(520f, 160f, 420f), 0.7f, 160f, 0.3f, 13f);
            Area(parent, "Wind - Canyon", new Vector3(0f, 120f, 755f), new Vector3(1000f, 240f, 710f), 1.4f, 30f, 0.55f, 29f);
        }

        static void Area(Transform parent, string name, Vector3 centre, Vector3 size, float speedFactor, float turn, float gusts, float seed)
        {
            var area = new GameObject(name).AddComponent<WindArea>();
            area.transform.SetParent(parent);
            area.transform.position = centre;
            SetVector3(area, "size", size);
            SetFloat(area, "speedFactor", speedFactor);
            SetFloat(area, "directionOffset", turn);
            SetFloat(area, "gustStrength", gusts);
            SetFloat(area, "noiseSeed", seed);
            // Flags along the dam show the dam's wind; the ridge's flag shows the canyon's
            if (name.Contains("Dam"))
                foreach (var x in new[] { -60f, 60f })
                    WindPropsBuilder.Flag(area.transform, "Dam Flag", new Vector3(x, Crest, -HalfRoad + 0.3f), 4f, new Color(0.86f, 0.36f, 0.30f), 1.2f);
            WindPropsBuilder.DressInModels(area.transform);
        }

        /// <summary>The Broker's helicopter on the pad, rotors turning while it refuels; it lifts off if he gets to it.</summary>
        static void BuildHelicopter()
        {
            var heli = new GameObject("Helicopter").transform;
            heli.SetPositionAndRotation(HelicopterPad, Quaternion.LookRotation(Vector3.back));
            var paint = GetMaterial("Dam_HeliPaint", new Color(0.20f, 0.22f, 0.26f));
            var glass = GetMaterial("Harbor_Glass", new Color(0.62f, 0.78f, 0.86f));
            var steel = GetMaterial("Harbor_Steel", new Color(0.36f, 0.38f, 0.42f));
            Part(heli, "Cabin", new Vector3(0f, 1.6f, 0.4f), new Vector3(2.4f, 2.0f, 4.2f), paint);
            Part(heli, "Nose Glass", new Vector3(0f, 1.7f, 2.6f), new Vector3(2.0f, 1.4f, 0.6f), glass);
            Part(heli, "Tail Boom", new Vector3(0f, 2.1f, -4.6f), new Vector3(0.5f, 0.5f, 6f), paint);
            Part(heli, "Tail Fin", new Vector3(0f, 2.8f, -7.4f), new Vector3(0.15f, 1.4f, 0.9f), paint);
            foreach (var x in new[] { -1.1f, 1.1f })
                Part(heli, "Skid", new Vector3(x, 0.15f, 0.4f), new Vector3(0.12f, 0.12f, 4.4f), steel);
            var mast = Part(heli, "Rotor Mast", new Vector3(0f, 2.9f, 0.3f), new Vector3(0.25f, 0.6f, 0.25f), steel);
            var rotor = new GameObject("Main Rotor").transform;
            rotor.SetParent(heli, false);
            rotor.localPosition = new Vector3(0f, 3.25f, 0.3f);
            Part(rotor, "Blade", Vector3.zero, new Vector3(11f, 0.06f, 0.35f), steel);
            Part(rotor, "Blade", Vector3.zero, new Vector3(0.35f, 0.06f, 11f), steel);
            var tail = new GameObject("Tail Rotor").transform;
            tail.SetParent(heli, false);
            tail.localPosition = new Vector3(0.2f, 2.8f, -7.5f);
            Part(tail, "Blade", Vector3.zero, new Vector3(0.05f, 1.6f, 0.15f), steel);

            // What you see: the Kenney-style helicopter (made for us on Kenney's colour sheet; pivot on the ground under
            // the main rotor, like this root). The cabin box keeps its collider; the model's own rotors (pivots at
            // their hubs) are the ones that spin
            Object.DestroyImmediate(rotor.gameObject);
            Object.DestroyImmediate(tail.gameObject);
            Object.DestroyImmediate(mast);
            ArtKit.StripRenderers(heli.gameObject);
            var model = ArtKit.PlaceLocal("Vehicles/Kenney", "HelicopterKenney", heli);
            model.name = "Model";
            rotor = model.transform.Find("Main Rotor");
            tail = model.transform.Find("Tail Rotor");

            var helicopter = heli.gameObject.AddComponent<Helicopter>();
            SetRef(helicopter, "mainRotor", rotor);
            SetRef(helicopter, "tailRotor", tail);
            SetRef(helicopter, "idleLoop", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Sfx/helicopter_idle.wav"));
            SetRef(helicopter, "takeoff", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Sfx/helicopter_takeoff.wav"));
            SetVector3(helicopter, "awayDirection", new Vector3(0.3f, 0f, 1f)); // off down the valley
        }

        static GameObject Part(Transform parent, string name, Vector3 local, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        // ---------- People ----------

        static void BuildPeople(GameObject personPrefab, NpcExit helicopterExit, Transform cover)
        {
            var root = new GameObject("People");
            var routes = new GameObject("Routes").transform;
            routes.SetParent(root.transform);

            // The Broker: from the west end over to the helicopter and back, stopping at the midpoint railing each way
            var route = Route(routes, "Broker Route",
                (new Vector3(-40f, Crest, 0f), 0f, false, Vector3.right),
                (RailingSpot, 8f, true, Vector3.forward),                               // the view down the canyon
                (HelicopterPad + new Vector3(-14f, 0f, 2f), 20f, false, Vector3.right),  // by the helicopter while it refuels
                (RailingSpot, 8f, true, Vector3.forward),
                (new Vector3(-170f, Crest, 0f), 15f, false, Vector3.left));              // the control building end
            var broker = Person(personPrefab, root.transform, "The Broker (target)", route);
            var data = broker.AddComponent<TargetData>();
            SetRef(data, "profile", BrokerProfile());
            SetRef(data, "cover", cover);
            SetRef(data, "escapeExit", helicopterExit);
            var brokerBrain = broker.GetComponent<NpcBrain>();

            // Four bodyguards on a ring around him (45°, 135°, 225°, 315° from straight ahead), swinging together
            var suit = new Outfit { jacket = BlackSuit, trousers = BlackSuit, glasses = true, tie = true, tieColor = new Color(0.04f, 0.04f, 0.05f) };
            for (int i = 0; i < 4; i++)
            {
                float angle = 45f + i * 90f;
                var guardRoute = Route(routes, $"Bodyguard {i + 1} Start", (new Vector3(-40f, Crest, 0f) + Offset(angle), 0f, false, Vector3.right));
                var guard = Person(personPrefab, root.transform, $"Bodyguard {i + 1}", guardRoute);
                Object.DestroyImmediate(guardRoute.gameObject); // only for the start position: the escort decides where he goes
                SetRef(guard.GetComponent<NpcBrain>(), "route", null);
                guard.AddComponent<Guard>();
                SetOutfit(guard.GetComponent<NpcAppearance>(), suit);
                var escort = guard.AddComponent<Escort>();
                SetRef(escort, "protectee", brokerBrain);
                SetFloat(escort, "slotAngle", angle);
            }

            // Two guards by the helicopter, watching the reservoir (and the spillway tower)
            foreach (var x in new[] { -6f, 6f })
            {
                var watchRoute = Route(routes, $"Pad Guard {x:+0;-0} Route",
                    (HelicopterPad + new Vector3(x, 0f, -6f), 20f, false, Vector3.back),
                    (HelicopterPad + new Vector3(x * 0.5f, 0f, -7f), 20f, false, new Vector3(-0.4f, 0f, -1f)));
                var padGuard = Person(personPrefab, root.transform, $"Guard - Helipad {(x < 0 ? "West" : "East")}", watchRoute);
                padGuard.AddComponent<Guard>();
                SetOutfit(padGuard.GetComponent<NpcAppearance>(), Guard.Uniform);
            }

            // The pilot by the bowser, and two dam workers by the control building
            var pilotRoute = Route(routes, "Pilot Route",
                (HelicopterPad + new Vector3(-4f, 0f, -6f), 15f, false, Vector3.forward),
                (HelicopterPad + new Vector3(3f, 0f, 4f), 10f, false, Vector3.left));
            var pilot = Person(personPrefab, root.transform, "Pilot", pilotRoute);
            SetOutfit(pilot.GetComponent<NpcAppearance>(), new Outfit { jacket = new Color(0.36f, 0.42f, 0.30f), trousers = new Color(0.30f, 0.32f, 0.26f), hat = HatStyle.Cap, hatColor = new Color(0.30f, 0.34f, 0.26f), glasses = true });
            var workerSpots = new List<Vector3> { new Vector3(-185f, Crest, -6f), new Vector3(-165f, Crest, 1f), new Vector3(-205f, Crest, -4f), new Vector3(-150f, Crest, -1f) };
            Crowd(personPrefab, root.transform, "Dam Worker", 2, workerSpots, seed: 808, i => new Outfit
            {
                jacket = new Color(0.40f, 0.44f, 0.52f),
                trousers = new Color(0.22f, 0.24f, 0.30f),
                hat = HatStyle.HardHat,
                hatColor = new Color(0.98f, 0.92f, 0.86f),
                vest = true,
                vestColor = new Color(0.98f, 0.62f, 0.18f)
            });
        }

        /// <summary>A ring slot's offset from the Broker: 1.5 m along the crest, 1.6 m across (the Escort's defaults).</summary>
        static Vector3 Offset(float angle)
        {
            float a = angle * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(a) * 1.5f, 0f, Mathf.Clamp(-Mathf.Sin(a) * 1.6f, -2f, 2f)); // the crest's right is −z
        }

        static TargetProfile BrokerProfile() => LoadOrCreateTargetProfile("Target_Broker", p =>
        {
            p.targetName = "The Broker";
            p.description = "Charcoal overcoat, white hair, walks with a cane (a stiff left leg). Never without four " +
                            "bodyguards in black. Stops at the dam's midpoint railing for the view, about 8 s each way.";
            p.jacketColor = Charcoal;
            p.trousersColor = new Color(0.16f, 0.16f, 0.18f);
            p.wearsHat = true;                                // greybox stand-in for his white hair:
            p.hatColor = new Color(0.94f, 0.93f, 0.90f);      // a pale head among his guards' dark ones, even at 850 m
            p.limp = true;
            p.walkSpeed = 0.9f;
            p.escapeSpeed = 2.6f; // an old man with a cane, hurrying
            p.accessory = "Cane";
        });

        // ---------- Sound and mission ----------

        internal static void CanyonSounds()
        {
            var ambience = GameObject.Find("Town Sounds");
            var canyon = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Sfx/ambience_canyon.ogg");
            if (ambience == null || canyon == null) return;
            ambience.name = "Canyon Sounds";
            SetRef(ambience.GetComponent<SniperGame.Audio.AmbienceLoop>(), "clip", canyon);
        }

        static void BuildMission()
        {
            var level = LoadOrCreateLevel("L08_TheDam", l =>
            {
                l.title = "The Dam";
                l.location = "A hydro dam above a canyon";
                l.timeOfDay = "Dusk";
                l.target = BrokerProfile();
                l.briefing = "Mara: \"The Broker himself, at last. He walks the dam to his helicopter and back while it refuels, " +
                             "and stops in the middle for the view; he always does. The wind blows one way over the dam and " +
                             "the other down the canyon. Wait for a gap between his guards.\"";
                l.closingNote = "Mara: \"That's the Broker, and that's the last of his names. Thank you for your patience, " +
                                "all of it. Put the kettle on; the town is yours to watch now, just for the quiet of it.\"";
                l.windSpeed = 6f;         // 5–9 m/s with the canyon's gusts
                l.windDirection = 250f;
                l.windGusts = 0.35f;
                l.longShotDistance = 600f;
                l.calmDownSeconds = 60f;
                l.focusTimerSeconds = 90f; // on Focus he boards after a minute and a half
            });
            EnsureChallenges(level, new Challenge { kind = ChallengeKind.KillOver, value = 800f }, new Challenge { kind = ChallengeKind.OneBullet });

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
