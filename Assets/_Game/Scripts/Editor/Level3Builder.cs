using System.Collections.Generic;
using System.Linq;
using SniperGame.DevTools;
using SniperGame.Mission;
using SniperGame.NPC;
using SniperGame.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SniperGame.Editor.EditorAssetUtil;
using static SniperGame.Editor.GreyboxKit;

namespace SniperGame.Editor
{
    /// <summary>
    /// Builds Level 3, "Harbor Docks" (Crosswind), as a greybox: a working quay with a cargo ship, an
    /// office cabin and container blocks, warehouses behind it, and a long terminal with a gantry crane
    /// to the east. Three vantage points, 300–450 m out: the crane cab, a container stack in the yard
    /// and a lighthouse on its island. Gusty sea wind (4–7 m/s). About 16 dock workers in hard hats;
    /// Foreman Brandt wears the only orange one. Two guards: one on the quay, one by the crane.
    /// He escapes by speedboat from the jetty.
    /// Menu: SniperGame > Build Level 3 Harbor Docks. Keeps your edits to the level and target data.
    /// </summary>
    public static class Level3Builder
    {
        public const string ScenePath = "Assets/_Game/Scenes/L03_HarborDocks.unity";
        const string NavMeshPath = "Assets/_Game/Scenes/L03_HarborDocks_NavMesh.asset";

        // The quay runs along z 385..463 (the edge at 465, sea beyond); the main quay is x -95..95,
        // the crane terminal carries on east to x 360.
        const float QuayEdge = 465f;
        internal static readonly Vector3 Office = new Vector3(-30f, 0f, 396f);
        internal static readonly Vector3 BrandtStillSpot = new Vector3(30f, 0f, 440f);   // checking the cargo, facing the ship
        static readonly Vector3 JettyExit = new Vector3(-85f, 0.02f, 462f);
        const float CraneX = 346f;                                                // centre of the gantry
        static readonly Vector3 CraneCabEye = new Vector3(332f, 29f, 454f);       // the cab hangs west of the legs, clear of them
        static readonly Vector3 StackEye = new Vector3(40f, 17.3f, 70.5f); // three big containers high (15.6 m)
        // North-east, out at sea: it looks south-west at the docks, with the low sun (ESE) off to the side,
        // and its line to Brandt's crates passes east of the ship
        static readonly Vector3 LighthouseFoot = new Vector3(430f, 0f, 620f);

        const float YardScale = 2f; // every container: the model's shape, twice as big in every direction (12.2 × 5.2 × 4.9 m)

        static readonly Color BrandtOrange = new Color(0.98f, 0.50f, 0.12f);
        static readonly Color VestWhite = new Color(0.95f, 0.95f, 0.92f);
        static readonly Color HatYellow = new Color(0.98f, 0.85f, 0.20f);
        static readonly Color VestOrange = new Color(0.98f, 0.55f, 0.15f);
        static readonly Color VestYellow = new Color(0.85f, 0.95f, 0.25f);

        // Where things stand on the main quay (x/z rectangles), so workers' stops avoid them
        static readonly Rect[] QuayObstacles =
        {
            Rect.MinMaxRect(-35f, 393f, -25f, 399f),     // office cabin
            Rect.MinMaxRect(-75f, 398f, -61f, 416f),     // west container block
            Rect.MinMaxRect(59f, 396f, 73f, 414f),       // east container block
            Rect.MinMaxRect(27f, 435f, 34f, 439f)        // crates by Brandt's spot
        };

        [MenuItem("SniperGame/Build Level 3 Harbor Docks", priority = 3)]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Everything below loads or creates assets, so it must come after NewScene
            WarmSun();
            Moods.ApplyFor("L03_HarborDocks"); // this place's time of day
            var buildingPrefab = LevelPrefabBuilder.BuildBuilding();
            var exitPrefab = LevelPrefabBuilder.BuildExit();
            var vantagePrefab = LevelPrefabBuilder.BuildVantage();
            var personPrefab = NpcPrefabBuilder.BuildPerson();

            var quay = BuildDocks(buildingPrefab, exitPrefab, out var jetty, out var cover);
            BakeNavMesh(quay, NavMeshPath);
            BuildVantagePoints(vantagePrefab);
            BuildPeople(personPrefab, jetty, cover);

            new GameObject("Alert").AddComponent<AlertManager>();
            SpawnPlayer(endlessSpare: false);
            var dev = GameObject.Find("Dev Tools");
            SetBool(dev.AddComponent<DevAlertReadout>(), "visible", false); // F2 shows it
            HarborSounds();
            BuildMission();

            PeopleDresser.DressAll(DressCode.Work);
            SoundScapes.ApplyFor("L03_HarborDocks"); // this place's echo and extra sounds
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SniperGame] Level 3 greybox built: {ScenePath}");
        }

        // ---------- The docks ----------

        /// <summary>The docks and everything around them (also used by the daily contract here). Returns the walkable quay.</summary>
        internal static Transform BuildDocks(GameObject buildingPrefab, GameObject exitPrefab, out NpcExit jetty, out Transform cover)
        {
            var concrete = GetMaterial("Harbor_Concrete", new Color(0.66f, 0.65f, 0.62f));
            var apron = GetMaterial("Harbor_Apron", new Color(0.72f, 0.70f, 0.66f));
            var sea = GetMaterial("Harbor_Sea", new Color(0.33f, 0.52f, 0.66f));
            var rock = GetMaterial("Harbor_Rock", new Color(0.55f, 0.52f, 0.48f));
            var wood = GetMaterial("Market_Wood", new Color(0.60f, 0.44f, 0.30f));
            var steel = GetMaterial("Harbor_Steel", new Color(0.36f, 0.38f, 0.42f));
            var craneYellow = GetMaterial("Harbor_Crane", new Color(0.93f, 0.72f, 0.22f));
            var shed = new[]
            {
                GetMaterial("Harbor_Shed_Blue", new Color(0.55f, 0.66f, 0.76f)),
                GetMaterial("Harbor_Shed_Sand", new Color(0.86f, 0.80f, 0.66f)),
                GetMaterial("Harbor_Shed_Rust", new Color(0.72f, 0.48f, 0.36f))
            };

            var env = new GameObject("Environment").transform;
            // The flat sea keeps its collider (shots into the water land on it); SeaBuilder draws the water
            ArtKit.HideKeepCollider(Ground(env, "Sea", new Vector3(150f, -1.2f, 600f), new Vector2(3000f, 3000f), sea));
            SeaBuilder.Build(env, -1.2f, new Rect(-1350f, -900f, 3000f, 3000f), new Rect(-460f, 380f, 1220f, 520f), new List<Vector2[]>
            {
                SeaBuilder.Box(-100f, -50f, 400f, QuayEdge),                          // the docks' slab
                SeaBuilder.Box(-400f, -50f, -100f, 400f), SeaBuilder.Box(400f, -50f, 700f, 400f), // the port land either side
                SeaBuilder.Box(-1400f, -1000f, 1700f, -50f),                         // the land to the south
                SeaBuilder.Box(-10f, 470f, 90f, 486f),                               // the ship's hull
                SeaBuilder.Box(-86.5f, 465f, -83.5f, 479f),                          // the jetty
                SeaBuilder.Box(LighthouseFoot.x - 13f, LighthouseFoot.z - 13f, LighthouseFoot.x + 13f, LighthouseFoot.z + 13f), // the island
                SeaBuilder.Strip(new Vector2(395f, QuayEdge), new Vector2(LighthouseFoot.x - 3f, LighthouseFoot.z - 12f), 6f) // the breakwater
            }, "L03");
            // The land is a slab, so the quay wall shows above the water
            Box(env, "Land", new Vector3(150f, -0.75f, (QuayEdge - 50f) / 2f), new Vector3(500f, 1.5f, QuayEdge + 50f), concrete);
            var art = new GameObject("Harbor Art").transform; // models: no colliders, the greybox shapes still block
            art.SetParent(env);

            // Warehouses behind the quay, with a yard road between them (the container stack looks through it). The
            // Warehouse model was made for the west one (46 × 10 m); the others stretch it to their size
            Warehouse(buildingPrefab, env, art, "Warehouse West", new Vector3(-70f, 0f, 371f), new Vector3(46f, 10f, 20f), shed[0]);
            Warehouse(buildingPrefab, env, art, "Warehouse Middle", new Vector3(-15f, 0f, 371f), new Vector3(54f, 9f, 20f), shed[1]);
            Warehouse(buildingPrefab, env, art, "Warehouse East", new Vector3(73.5f, 0f, 371f), new Vector3(43f, 11f, 20f), shed[2]);

            BuildContainerYard(env);
            BuildSurroundings(buildingPrefab, env, art, shed);
            BuildShip(env, art, steel);
            BuildLighthouse(env, art, rock);

            // The walkable quay with everything that stands on it: only this gets a NavMesh
            var quay = new GameObject("Quay (walkable)").transform;
            quay.SetParent(env);
            Ground(quay, "Apron", new Vector3(132.5f, 0.02f, 424f), new Vector2(455f, 78f), apron);

            ArtKit.HideKeepCollider(Box(quay, "Office Cabin", Office + new Vector3(0f, 1.5f, 0f), new Vector3(8f, 3f, 3.5f), GetMaterial("Harbor_Cabin", new Color(0.92f, 0.88f, 0.78f))));
            ArtKit.HideKeepCollider(Box(quay, "Office Door", Office + new Vector3(0f, 1.1f, 1.76f), new Vector3(1f, 2.1f, 0.05f), steel));
            ArtKit.Place("Harbor", "OfficeCabin", art, Office);
            ContainerBlock(quay, "West Containers", new Vector3(-68f, 0f, 401.5f), 3, new[] { 1, 1, 1 });
            ContainerBlock(quay, "East Containers", new Vector3(66f, 0f, 399.5f), 3, new[] { 1, 1, 1 });
            ContainerBlock(quay, "Terminal Containers A", new Vector3(210f, 0f, 400f), 3, new[] { 1, 2, 1 });
            ContainerBlock(quay, "Terminal Containers B", new Vector3(250f, 0f, 404f), 2, new[] { 2, 1 });

            // Brandt's crates: low enough that he stays visible from every vantage point
            var crate = GetMaterial("Market_Crate", new Color(0.78f, 0.62f, 0.42f));
            foreach (var (name, at) in new[] { ("Crate", new Vector3(29f, 0f, 437f)), ("Crate 2", new Vector3(31.4f, 0f, 437.2f)) })
            {
                ArtKit.HideKeepCollider(Box(quay, name, at + Vector3.up * 0.4f, new Vector3(1.2f, 0.8f, 1.2f), crate));
                ArtKit.Place("Harbor", "Crate", art, at, at.x * 11f, name);
            }

            for (float x = -80f; x <= 345f; x += 15f)
            {
                ArtKit.HideKeepCollider(Box(quay, "Bollard", new Vector3(x, 0.3f, QuayEdge - 1.5f), new Vector3(0.5f, 0.3f, 0.5f), steel, PrimitiveType.Cylinder));
                ArtKit.Place("Harbor", "Bollard", art, new Vector3(x, 0f, QuayEdge - 1.5f));
            }

            var crane = BuildCrane(quay, art, craneYellow, steel);

            // The jetty at the west end, with the getaway boat
            ArtKit.HideKeepCollider(Box(env, "Jetty", new Vector3(-85f, -0.2f, 472f), new Vector3(3f, 0.4f, 14f), wood));
            ArtKit.Place("Harbor", "Jetty", art, new Vector3(-85f, 0f, 472f)); // its pivot is the middle of the deck's top
            BuildSpeedboat(env);

            WindProps(env, crane);

            var exitParent = new GameObject("Exits").transform;
            jetty = Exit(exitParent, "Speedboat jetty", JettyExit, exitPrefab);
            Exit(exitParent, "West warehouse door", new Vector3(-70f, 0.02f, 386.5f), exitPrefab);
            Exit(exitParent, "Middle warehouse door", new Vector3(-15f, 0.02f, 386.5f), exitPrefab);
            Exit(exitParent, "East warehouse door", new Vector3(73f, 0.02f, 386.5f), exitPrefab);
            Exit(exitParent, "Terminal gate", new Vector3(355f, 0.02f, 400f), exitPrefab);

            // Behind the office cabin, out of view of the lighthouse and the crane
            cover = new GameObject("Brandt Cover (behind the office)").transform;
            cover.position = Office + new Vector3(0f, 0.02f, -4.5f);
            return quay;
        }

        /// <summary>
        /// A warehouse block (it keeps its collider) under the Warehouse model, which was made for the west one
        /// (46 × 10 m) and is stretched to this one's size, in its paint.
        /// </summary>
        static void Warehouse(GameObject prefab, Transform env, Transform art, string name, Vector3 centre, Vector3 size, Material paint)
        {
            ArtKit.HideKeepCollider(Building(prefab, env, name, centre, size, paint));
            var model = ArtKit.Place("Harbor", "Warehouse", art, centre, 0f, name);
            model.transform.localScale = new Vector3(size.x / 46f, size.y / 10f, size.z / 20f);
            ArtKit.Recolour(model, "Paint", paint.GetColor("_BaseColor"), "Harbor");
        }

        // ---------- The land around the docks ----------

        /// <summary>
        /// Fills the bare land round the docks. Along the coast it's all port: warehouses with container yards
        /// between them east of the yard, west and east of the docks, and in two rows behind the yard. A harbour
        /// town lies beyond them, and woods only further inland, away from the sea. Nothing may hide any part of the
        /// quay from the three vantage points (TownFill checks every building).
        /// </summary>
        static void BuildSurroundings(GameObject prefab, Transform env, Transform art, Material[] shed)
        {
            var town = new GameObject("Harbour Town (surroundings)").transform;
            town.SetParent(env);
            var paving = GetMaterial("Debug_Paving", new Color(0.78f, 0.74f, 0.66f));
            var pastels = new[]
            {
                GetMaterial("Debug_Pastel_Pink", new Color(0.92f, 0.76f, 0.74f)),
                GetMaterial("Debug_Pastel_Mint", new Color(0.74f, 0.86f, 0.78f)),
                GetMaterial("Debug_Pastel_Butter", new Color(0.95f, 0.88f, 0.66f)),
                GetMaterial("Debug_Pastel_Sky", new Color(0.74f, 0.82f, 0.90f))
            };

            // The land beyond the docks' slab: grass to the south, and more port (concrete) west and east of it up to
            // just short of the quay
            var grass = GetMaterial("Debug_Ground", new Color(0.56f, 0.68f, 0.44f));
            var concrete = GetMaterial("Harbor_Concrete", new Color(0.66f, 0.65f, 0.62f));
            Box(env, "Land (south)", new Vector3(150f, -0.75f, -375f), new Vector3(1500f, 1.5f, 650f), grass);
            Box(env, "Port (west)", new Vector3(-250f, -0.75f, 175f), new Vector3(300f, 1.5f, 450f), concrete);
            Box(env, "Port (east)", new Vector3(550f, -0.75f, 175f), new Vector3(300f, 1.5f, 450f), concrete);

            var toDocks = BrandtStillSpot - LighthouseFoot;
            toDocks.y = 0f;
            var lighthouseEye = LighthouseFoot + toDocks.normalized * 4.6f + Vector3.up * 30.1f;
            var taken = new[]
            {
                new Rect(-100f, 70f, 300f, 400f),   // the yard, the warehouses, the quay
                new Rect(100f, 380f, 300f, 90f),    // the terminal
                new Rect(25f, 60f, 30f, 20f)        // the vantage stack
            };
            var fill = new TownFill(prefab, town, pastels, new System.Random(303), new[] { CraneCabEye, StackEye, lighthouseEye }, QuayTargets(), taken);

            // Warehouses with container yards between their rows: east of the yard, and on the port land either side
            int n = 0;
            PortBlock(fill, prefab, town, art, shed, "East Yard", new Rect(209f, 95f, 185f, 270f), ref n);
            PortBlock(fill, prefab, town, art, shed, "West Port", new Rect(-395f, -40f, 290f, 430f), ref n);
            PortBlock(fill, prefab, town, art, shed, "East Port", new Rect(405f, -40f, 290f, 430f), ref n);

            // Two rows of warehouses behind the yard, along the yard street and the harbour street
            foreach (var z in new[] { 38f, 16f })
                for (float x = -75f; x <= 375f; x += 50f)
                {
                    var centre = new Vector3(x, 0f, z);
                    var size = new Vector3(44f, 9f + (n % 3), 18f);
                    if (!fill.Blocks(centre, size)) Warehouse(prefab, town, art, $"Warehouse {++n}", centre, size, shed[n % shed.Length]);
                }

            // The harbour town: rows along the streets on the slab's far side and on the land beyond it
            fill.Row("Back Row", -27f, false, -95f, 395f, 14f, -40f);
            fill.Row("Hill Row", -70f, false, -95f, 395f, 14f, -55f);
            fill.Row("Far Hill Row", -110f, false, -95f, 395f, 14f, -95f);
            foreach (var (name, z, width) in new[] { ("Yard Street", 55f, 6f), ("Harbour Street", 0f, 8f), ("Back Street", -40f, 6f), ("Hill Street", -55f, 6f), ("Far Hill Street", -95f, 6f) })
                TownFill.Paved(town, name, new Vector3(150f, 0.01f, z), new Vector2(500f, width), paving);
            Debug.Log($"[SniperGame] Harbour town: {n} warehouses, {fill.Summary}");

            // Woods inland, behind the town, out to the horizon (none by the sea)
            TownFill.Woods(env, new System.Random(306), "L03", "Woods (inland)", new Rect(-400f, -650f, 1100f, 490f), 11f, 0.25f, Rect.zero);
        }

        /// <summary>
        /// Port land: rows of warehouses across <paramref name="area"/> (x, z), each with a yard of 40 ft containers
        /// behind it and a street after that. Any building that would hide part of the quay is left out.
        /// </summary>
        static void PortBlock(TownFill fill, GameObject prefab, Transform town, Transform art, Material[] shed, string name, Rect area, ref int n)
        {
            for (float z = area.yMin + 10f; z + 10f <= area.yMax; z += 40f)
                for (float x = area.xMin + 23f; x + 23f <= area.xMax; x += 58f)
                {
                    var centre = new Vector3(x, 0f, z);
                    var size = new Vector3(46f, 9f + (n % 3), 20f);
                    if (fill.Blocks(centre, size)) continue;
                    Warehouse(prefab, town, art, $"{name} Warehouse {++n}", centre, size, shed[n % shed.Length]);
                    if (z + 30f > area.yMax) continue;
                    foreach (var dx in new[] { -14.5f, 0f, 14.5f })
                        ContainerBlock(town, $"{name} Containers {x + dx:0},{z:0}", new Vector3(x + dx, 0f, z + 13f), 3,
                            (n + (int)dx) % 2 == 0 ? new[] { 2, 1, 2 } : new[] { 1, 2, 1 });
                }
        }

        /// <summary>The points every vantage point must still see: the quay and the terminal, at waist and head height.</summary>
        static List<Vector3> QuayTargets()
        {
            var points = new List<Vector3>();
            for (float x = -95f; x <= 355f; x += 10f)
                for (float z = 388f; z <= 462f; z += 8f)
                {
                    points.Add(new Vector3(x, 0.9f, z));
                    points.Add(new Vector3(x, 1.7f, z));
                }
            return points;
        }

        /// <summary>
        /// A row of shipping containers side by side (long side along x), each column some levels high. Each box
        /// becomes an invisible blocker under a ShippingContainer model in its colour; a block's models are merged
        /// into one mesh (Generated/Harbor), so the thousands in the yards stay cheap. Every container is the model
        /// grown YardScale times in every direction (12.2 × 5.2 × 4.9 m), so they read well from far off.
        /// </summary>
        static void ContainerBlock(Transform parent, string name, Vector3 firstFoot, int columns, int[] heights)
        {
            const float scale = YardScale;
            var size = new Vector3(6.1f, 2.6f, 2.44f) * scale;
            float step = 2.6f * scale; // side by side, with a little gap
            var colours = new[]
            {
                GetMaterial("Container_Red", new Color(0.72f, 0.28f, 0.24f)),
                GetMaterial("Container_Blue", new Color(0.28f, 0.45f, 0.65f)),
                GetMaterial("Container_Green", new Color(0.35f, 0.55f, 0.40f)),
                GetMaterial("Container_Teal", new Color(0.30f, 0.58f, 0.60f)),
                GetMaterial("Container_Rust", new Color(0.70f, 0.45f, 0.25f))
            };
            var block = new GameObject(name).transform;
            block.SetParent(parent);
            var models = new GameObject(name + " (models)");
            int colour = name.Length; // varies the colours a little between blocks
            for (int c = 0; c < columns; c++)
                for (int level = 0; level < heights[c % heights.Length]; level++)
                {
                    var foot = firstFoot + new Vector3(0f, level * size.y, c * step);
                    var paint = colours[colour++ % colours.Length];
                    ArtKit.HideKeepCollider(Box(block, "Container", foot + Vector3.up * size.y / 2f, size, paint));
                    var model = ArtKit.Place("Harbor", "ShippingContainer", models.transform, foot, (c + level) % 2 == 0 ? 0f : 180f);
                    model.transform.localScale = new Vector3(size.x / 6.1f, size.y / 2.6f, size.z / 2.44f);
                    ArtKit.Recolour(model, "Paint", paint.GetColor("_BaseColor"), "Container");
                }
            string key = name.Replace(" ", "_").Replace(",", "_");
            ArtKit.Merge(models, $"Assets/_Game/Generated/Harbor/{key}.asset", name + " (models)").transform.SetParent(block, true);
            Object.DestroyImmediate(models);
        }

        /// <summary>The container yard inland, with the tall stack the player can lie on.</summary>
        static void BuildContainerYard(Transform env)
        {
            var yard = new GameObject("Container Yard").transform;
            yard.SetParent(env);
            Box(yard, "Yard Asphalt", new Vector3(50f, 0.01f, 215f), new Vector3(300f, 0.02f, 290f), GetMaterial("Harbor_Asphalt", new Color(0.52f, 0.52f, 0.54f)));
            // Packed rows of big containers (YardScale) either side of a clear lane (x 0..80), so the view from the
            // stack to the quay stays open: six deep, with narrow aisles between the rows and a driving lane every 36 m
            int row = 0;
            for (float z = 100f; z < 320f; z += 36f, row++)
            {
                int i = 0;
                foreach (var x in new[] { -93f, -78f, -63f, -48f, -33f, -18f })
                    ContainerBlock(yard, $"Yard West {x:0},{z:0}", new Vector3(x, 0f, z), 6, (row + i++) % 2 == 0 ? new[] { 2, 1, 2, 3, 2, 1 } : new[] { 1, 2, 2, 1, 3, 2 });
                foreach (var x in new[] { 89f, 104f, 119f, 134f, 149f, 164f, 179f, 193f })
                    ContainerBlock(yard, $"Yard East {x:0},{z:0}", new Vector3(x, 0f, z), 6, (row + i++) % 2 == 0 ? new[] { 1, 2, 2, 1, 3, 2 } : new[] { 2, 1, 1, 2, 2, 3 });
            }
            // The vantage stack: five high, with two lower neighbours
            var stack = new GameObject("Tall Stack (vantage)").transform;
            stack.SetParent(yard);
            ContainerBlock(stack, "Tall Stack", new Vector3(StackEye.x, 0f, StackEye.z), 1, new[] { 3 });
            ContainerBlock(stack, "Stack Neighbour West", new Vector3(StackEye.x - 13.2f, 0f, StackEye.z), 1, new[] { 2 });
            ContainerBlock(stack, "Stack Neighbour East", new Vector3(StackEye.x + 13.2f, 0f, StackEye.z), 1, new[] { 1 });
        }

        /// <summary>The cargo ship moored along the quay: hull, deck house and a steaming funnel (east end).</summary>
        static void BuildShip(Transform env, Transform art, Material steel)
        {
            var ship = new GameObject("Cargo Ship").transform;
            ship.SetParent(env);
            ArtKit.HideKeepCollider(Box(ship, "Hull", new Vector3(40f, 1f, 478f), new Vector3(100f, 8f, 16f), GetMaterial("Harbor_Hull", new Color(0.26f, 0.36f, 0.48f))));
            ArtKit.HideKeepCollider(Box(ship, "Hull Stripe", new Vector3(40f, 4.6f, 478f), new Vector3(100.1f, 0.6f, 16.1f), GetMaterial("Harbor_HullStripe", new Color(0.86f, 0.36f, 0.30f))));
            ArtKit.HideKeepCollider(Box(ship, "Deck House", new Vector3(80f, 9.5f, 478f), new Vector3(14f, 9f, 13f), GetMaterial("Harbor_DeckHouse", new Color(0.94f, 0.92f, 0.86f))));
            ArtKit.HideKeepCollider(Box(ship, "Funnel", new Vector3(82f, 17.5f, 478f), new Vector3(3f, 3.5f, 3f), GetMaterial("Harbor_Funnel", new Color(0.86f, 0.36f, 0.30f)), PrimitiveType.Cylinder));
            ContainerBlock(ship, "Deck Cargo", new Vector3(20f, 5f, 474f), 2, new[] { 1, 1 });
            // The model has its own gangway down to the quay; its pivot is the hull's centre at sea level
            ArtKit.Place("Harbor", "CargoShip", art, new Vector3(40f, 0f, 478f));
        }

        /// <summary>
        /// The lighthouse on its rock island, joined to the land by a stone breakwater. The island and the
        /// breakwater are covered in BreakwaterRock pieces (10 m long, some turned round for variety).
        /// </summary>
        static void BuildLighthouse(Transform env, Transform art, Material rock)
        {
            var root = new GameObject("Lighthouse").transform;
            root.SetParent(env);
            var white = GetMaterial("Harbor_Lighthouse", new Color(0.96f, 0.95f, 0.92f));
            var red = GetMaterial("Harbor_HullStripe", new Color(0.86f, 0.36f, 0.30f));
            ArtKit.HideKeepCollider(Box(root, "Island", LighthouseFoot + new Vector3(0f, -0.6f, 0f), new Vector3(26f, 1.8f, 26f), rock));
            ArtKit.HideKeepCollider(Box(root, "Tower", LighthouseFoot + new Vector3(0f, 14.3f, 0f), new Vector3(7f, 14f, 7f), white, PrimitiveType.Cylinder));
            ArtKit.HideKeepCollider(Box(root, "Red Band", LighthouseFoot + new Vector3(0f, 18f, 0f), new Vector3(7.05f, 2f, 7.05f), red, PrimitiveType.Cylinder));
            ArtKit.HideKeepCollider(Box(root, "Gallery", LighthouseFoot + new Vector3(0f, 28.4f, 0f), new Vector3(11f, 0.12f, 11f), GetMaterial("Harbor_Steel", new Color(0.36f, 0.38f, 0.42f)), PrimitiveType.Cylinder));
            ArtKit.HideKeepCollider(Box(root, "Lamp Room", LighthouseFoot + new Vector3(0f, 29.6f, 0f), new Vector3(4.5f, 1.2f, 4.5f), GetMaterial("Harbor_Lamp", new Color(0.98f, 0.90f, 0.60f)), PrimitiveType.Cylinder));
            ArtKit.HideKeepCollider(Box(root, "Roof", LighthouseFoot + new Vector3(0f, 31.3f, 0f), new Vector3(5f, 0.5f, 5f), red, PrimitiveType.Cylinder));
            ArtKit.Place("Harbor", "Lighthouse", art, LighthouseFoot);

            // The island: a 5 × 4 bed of overlapping rocks, their tops about level with the island's (0.3 m)
            int turn = 0;
            for (float x = -12f; x <= 12f; x += 6f)
                for (float z = -9f; z <= 9f; z += 6f)
                    ArtKit.Place("Harbor", "BreakwaterRock", art, LighthouseFoot + new Vector3(x, -0.4f, z), turn++ % 3 == 1 ? 180f : 0f, "Island Rock");

            // The breakwater from the east end of the terminal out to the island
            var from = new Vector3(395f, 0f, QuayEdge);
            var to = LighthouseFoot + new Vector3(-3f, 0f, -12f);
            var mid = (from + to) / 2f;
            var breakwater = Box(root, "Breakwater", new Vector3(mid.x, -0.4f, mid.z), new Vector3(6f, 1.6f, Vector3.Distance(from, to)), rock);
            breakwater.transform.rotation = Quaternion.LookRotation(to - from);
            ArtKit.HideKeepCollider(breakwater);
            float yaw = breakwater.transform.eulerAngles.y;
            int pieces = Mathf.CeilToInt(Vector3.Distance(from, to) / 10f);
            for (int i = 0; i < pieces; i++)
            {
                var at = Vector3.Lerp(from, to, (i + 0.5f) / pieces) + Vector3.up * -0.3f;
                ArtKit.Place("Harbor", "BreakwaterRock", art, at, yaw + (i % 3 == 1 ? 180f : 0f), "Breakwater Rock");
            }
        }

        /// <summary>
        /// The gantry crane on the terminal: four legs, cross beams, a boom out over the water and the cab. The
        /// GantryCrane model stands over them; returns it (its Hook goes onto the swinging hook in WindProps).
        /// </summary>
        static GameObject BuildCrane(Transform quay, Transform art, Material yellow, Material steel)
        {
            var crane = new GameObject("Gantry Crane").transform;
            crane.SetParent(quay);
            foreach (var x in new[] { CraneX - 10f, CraneX + 10f })
                foreach (var z in new[] { 447f, 461f })
                    Box(crane, "Leg", new Vector3(x, 15f, z), new Vector3(1.2f, 30f, 1.2f), yellow);
            foreach (var z in new[] { 447f, 461f })
                Box(crane, "Cross Beam", new Vector3(CraneX, 30.5f, z), new Vector3(22f, 1f, 1.2f), yellow);
            Box(crane, "Boom", new Vector3(CraneX, 31.5f, 485f), new Vector3(2.5f, 1.2f, 80f), yellow);

            // The cab hangs from a short arm on the west side, so the legs are behind you, not in the view.
            // It has no collider, so the view and the bullets pass through it.
            Box(crane, "Cab Arm", new Vector3((CraneCabEye.x + CraneX - 10f) / 2f, 30.6f, CraneCabEye.z), new Vector3(CraneX - 10f - CraneCabEye.x + 2f, 0.8f, 1f), yellow);
            var cab = Box(crane, "Cab", new Vector3(CraneCabEye.x + 0.5f, 28.6f, CraneCabEye.z), new Vector3(3f, 2.8f, 3f), GetMaterial("Harbor_Cab", new Color(0.92f, 0.88f, 0.78f)));
            Object.DestroyImmediate(cab.GetComponent<Collider>());
            var floor = Box(crane, "Cab Floor", new Vector3(CraneCabEye.x + 0.5f, 27.15f, CraneCabEye.z), new Vector3(3f, 0.1f, 3f), steel);
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            ArtKit.HideKeepCollider(crane.gameObject);
            return ArtKit.Place("Harbor", "GantryCrane", art, new Vector3(CraneX, 0f, 454f)); // the cab floor is at 27.2 m, the eye at 29
        }

        /// <summary>The getaway speedboat moored at the jetty; GetawayVehicle sends it out to sea.</summary>
        static void BuildSpeedboat(Transform env)
        {
            var boat = new GameObject("Speedboat (getaway)").transform;
            boat.SetParent(env);
            boat.position = new Vector3(-81f, -0.95f, 475f);
            var white = GetMaterial("Harbor_Boat", new Color(0.96f, 0.95f, 0.92f));
            Part(boat, "Hull", new Vector3(0f, 0f, 0f), new Vector3(2.4f, 0.8f, 7f), white);
            Part(boat, "Bow", new Vector3(0f, 0f, 3.9f), new Vector3(1.7f, 0.8f, 1.7f), white, 45f);
            Part(boat, "Stripe", new Vector3(0f, 0.15f, 0f), new Vector3(2.45f, 0.18f, 7.02f), GetMaterial("Harbor_HullStripe", new Color(0.86f, 0.36f, 0.30f)));
            Part(boat, "Windscreen", new Vector3(0f, 0.75f, 0.6f), new Vector3(2f, 0.6f, 0.15f), GetMaterial("Harbor_Glass", new Color(0.62f, 0.78f, 0.86f)));
            Part(boat, "Engine", new Vector3(0f, 0.6f, -3.3f), new Vector3(0.6f, 0.9f, 0.5f), GetMaterial("Harbor_Steel", new Color(0.36f, 0.38f, 0.42f)));
            // What you see: Kenney's speedboat (Watercraft Kit, CC0; 1.8 × 4.3 m, pivot under the keel), grown to
            // the hull's 2.4 m width and stretched a little to its 7.8 m length, its keel at the hull's bottom
            ArtKit.StripRenderers(boat.gameObject);
            var model = ArtKit.PlaceLocal("Vehicles/KenneyWatercraft", "boat-speed-j", boat, new Vector3(0f, -0.4f, 0f));
            model.name = "Model";
            model.transform.localScale = new Vector3(1.34f, 1.34f, 1.83f);
            boat.gameObject.AddComponent<GetawayVehicle>();
        }

        static void Part(Transform parent, string name, Vector3 local, Vector3 scale, Material mat, float yaw = 0f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        /// <summary>
        /// Things that show the gusty sea wind: flags on the office, the ship, the crane, the lighthouse and
        /// a warehouse roof, the crane's hook swinging on its cable, and the ship's funnel smoke.
        /// </summary>
        static void WindProps(Transform env, GameObject crane)
        {
            var wind = new GameObject("Wind Signs").transform;
            wind.SetParent(env);
            WindPropsBuilder.Flag(wind, "Office Flag", Office + new Vector3(5f, 0f, 2.5f), 7f, new Color(0.40f, 0.60f, 0.82f));
            WindPropsBuilder.Flag(wind, "Ship Flag", new Vector3(88f, 5f, 478f), 6f, new Color(0.86f, 0.36f, 0.30f));
            WindPropsBuilder.Flag(wind, "Bow Flag", new Vector3(-8f, 5f, 478f), 5f, new Color(0.95f, 0.80f, 0.30f), 1.1f);
            WindPropsBuilder.Flag(wind, "Crane Flag", new Vector3(CraneX + 10f, 31f, 447f), 3f, new Color(0.40f, 0.60f, 0.82f), 1.2f);
            WindPropsBuilder.Flag(wind, "Lighthouse Flag", LighthouseFoot + new Vector3(-3.5f, 28.5f, 3.5f), 3f, new Color(0.86f, 0.36f, 0.30f), 1.1f);
            WindPropsBuilder.Flag(wind, "Warehouse Flag", new Vector3(-70f, 10f, 371f), 4f, new Color(0.95f, 0.80f, 0.30f));
            WindPropsBuilder.Flag(wind, "Jetty Flag", JettyExit + new Vector3(-2.5f, 0f, 0f), 5f, new Color(0.96f, 0.95f, 0.92f), 1.1f);

            // The crane's hook, hanging from the boom out over the water on a long cable
            // (the crane model's own cable and hook, its pivot at the cable's top, swings in place of the shapes)
            var hook = WindPropsBuilder.Lantern(wind, "Crane Hook", new Vector3(CraneX, 30.9f, 505f), new Color(0.30f, 0.30f, 0.32f), 14f).transform;
            foreach (var part in new[] { "String", "Lantern" }) Object.DestroyImmediate(hook.Find(part).gameObject);
            var modelHook = crane.transform.Find("Hook");
            modelHook.SetParent(hook, false);
            modelHook.localPosition = Vector3.zero;

            // Funnel smoke: a big slow plume
            WindPropsBuilder.Steam(wind, "Funnel Smoke", new Vector3(82f, 21.3f, 478f), 1.4f, 3f);
            WindPropsBuilder.DressInModels(wind);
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
            Point(prefab, parent, "Crane cab", 0, CraneCabEye, BrandtStillSpot);
            Point(prefab, parent, "Container stack", 1, StackEye, BrandtStillSpot);
            // On the lighthouse gallery, on the side facing the docks
            var toDocks = (BrandtStillSpot - LighthouseFoot);
            toDocks.y = 0f;
            Point(prefab, parent, "Lighthouse", 2, LighthouseFoot + toDocks.normalized * 4.6f + Vector3.up * 30.1f, BrandtStillSpot);
        }

        static void Point(GameObject prefab, Transform parent, string name, int order, Vector3 eye, Vector3 lookAt)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = $"Vantage {order + 1} - {name}";
            Vector3 flat = lookAt - eye;
            flat.y = 0f;
            go.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(flat) * Quaternion.Euler(4f, 0f, 0f));
            var point = go.GetComponent<SniperGame.Player.VantagePoint>();
            SetString(point, "displayName", name);
            SetInt(point, "order", order);
        }

        // ---------- People ----------

        static void BuildPeople(GameObject personPrefab, NpcExit jetty, Transform cover)
        {
            var root = new GameObject("People");
            var routes = new GameObject("Routes").transform;
            routes.SetParent(root.transform);

            // Brandt: paperwork in the office, a word at the ship's gangway, then the cargo check by the crates
            var brandtRoute = Route(routes, "Brandt Route",
                (Office + new Vector3(0f, 0f, 4f), 8f, false, Vector3.back),            // at the office door
                (new Vector3(-5f, 0f, 459f), 6f, false, Vector3.forward),               // at the gangway
                (BrandtStillSpot, 25f, true, Vector3.forward),                          // checking the cargo, facing the ship
                (new Vector3(10f, 0f, 415f), 0f, false, Vector3.back));
            var brandt = Person(personPrefab, root.transform, "Foreman Brandt (target)", brandtRoute);
            var data = brandt.AddComponent<TargetData>();
            SetRef(data, "profile", BrandtProfile());
            SetRef(data, "cover", cover);
            SetRef(data, "escapeExit", jetty);

            BuildWorkers(personPrefab, root.transform);
            BuildGuards(personPrefab, root.transform, routes);
        }

        /// <summary>Dock workers: everyone wears a hard hat, yellow or white. Nobody else wears orange on their head.</summary>
        internal static void BuildWorkers(GameObject personPrefab, Transform root, int count = 16)
        {
            var spots = new List<Vector3>();
            foreach (var x in new[] { -80f, -55f, -40f, -15f, 5f, 20f, 45f, 58f, 80f })
                foreach (var z in new[] { 392f, 408f, 425f, 445f, 458f })
                {
                    var spot = new Vector3(x, 0f, z);
                    if (!QuayObstacles.Any(r => r.Contains(new Vector2(x, z)))) spots.Add(spot);
                }
            var random = new System.Random(303);
            var jackets = new[]
            {
                new Color(0.30f, 0.42f, 0.62f), new Color(0.50f, 0.50f, 0.52f),
                new Color(0.48f, 0.36f, 0.26f), new Color(0.65f, 0.25f, 0.22f)
            };
            var lookalikes = new[]
            {
                new Outfit { jacket = jackets[1], trousers = new Color(0.25f, 0.25f, 0.28f), hat = HatStyle.HardHat, hatColor = new Color(0.97f, 0.72f, 0.20f), vest = true, vestColor = VestWhite }, // amber hat, white vest
                new Outfit { jacket = jackets[0], trousers = new Color(0.25f, 0.25f, 0.28f), hat = HatStyle.HardHat, hatColor = HatYellow, vest = true, vestColor = VestWhite },                    // yellow hat, white vest
                new Outfit { jacket = jackets[2], trousers = new Color(0.30f, 0.28f, 0.26f), hat = HatStyle.HardHat, hatColor = VestWhite, vest = true, vestColor = VestOrange }                    // white hat, orange vest
            };
            Crowd(personPrefab, root, "Dock Worker", count, spots, seed: 303, i => i < lookalikes.Length ? lookalikes[i] : new Outfit
            {
                jacket = jackets[random.Next(jackets.Length)],
                trousers = new Color(0.24f, 0.25f, 0.30f),
                hat = HatStyle.HardHat,
                hatColor = random.Next(2) == 0 ? HatYellow : VestWhite,
                vest = random.Next(3) > 0,
                vestColor = random.Next(2) == 0 ? VestOrange : VestYellow
            });
        }

        /// <summary>Two guards: one walking the quay, one by the crane (scope him from the cab for too long and he'll see the glint).</summary>
        static void BuildGuards(GameObject personPrefab, Transform root, Transform routes)
        {
            var quayRoute = Route(routes, "Quay Guard Route",
                (new Vector3(-55f, 0f, 450f), 10f, false, Vector3.back),
                (new Vector3(20f, 0f, 455f), 10f, false, Vector3.left),
                (new Vector3(55f, 0f, 430f), 6f, false, Vector3.forward));
            PlaceGuard(personPrefab, root, "Guard - Quay", quayRoute);

            var craneRoute = Route(routes, "Crane Guard Route",
                (new Vector3(250f, 0f, 445f), 8f, false, Vector3.right),              // looking towards the crane
                (new Vector3(300f, 0f, 452f), 8f, false, Vector3.left),               // looking back along the quay
                (new Vector3(285f, 0f, 430f), 0f, false, Vector3.left));
            PlaceGuard(personPrefab, root, "Guard - Crane", craneRoute);
        }

        static void PlaceGuard(GameObject personPrefab, Transform root, string name, WaypointRoute route)
        {
            var guard = Person(personPrefab, root, name, route);
            guard.AddComponent<SniperGame.NPC.Guard>();
            SetOutfit(guard.GetComponent<NpcAppearance>(), SniperGame.NPC.Guard.Uniform);
        }

        static TargetProfile BrandtProfile() => LoadOrCreateTargetProfile("Target_ForemanBrandt", p =>
        {
            p.targetName = "Foreman Brandt";
            p.description = "Orange hard hat (the only one on the docks), white high-vis vest, clipboard. " +
                            "Checks the cargo by the crates at the quay edge for about 25 s each round.";
            p.jacketColor = new Color(0.30f, 0.34f, 0.30f);
            p.trousersColor = new Color(0.25f, 0.25f, 0.28f);
            p.wearsHat = true;
            p.hatStyle = HatStyle.HardHat;
            p.hatColor = BrandtOrange;
            p.vest = true;
            p.vestColor = VestWhite;
            p.accessory = "Clipboard";
        });

        // ---------- Sound and mission ----------

        internal static void HarborSounds()
        {
            var ambience = GameObject.Find("Town Sounds");
            var gulls = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Sfx/ambience_harbor.ogg");
            var gusts = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Sfx/ambience_wind.ogg");
            if (ambience == null || gulls == null) return;
            ambience.name = "Harbor Sounds";
            SetRef(ambience.GetComponent<SniperGame.Audio.AmbienceLoop>(), "clip", gulls);

            // The wind, quietly underneath the gulls
            if (gusts == null) return;
            var wind = new GameObject("Wind Sounds").AddComponent<SniperGame.Audio.AmbienceLoop>();
            SetRef(wind, "clip", gusts);
            SetFloat(wind, "volume", 0.35f);
        }

        static void BuildMission()
        {
            var level = LoadOrCreateLevel("L03_HarborDocks", l =>
            {
                l.title = "Harbor Docks";
                l.location = "A working harbour";
                l.timeOfDay = "Bright afternoon, a sea breeze";
                l.target = BrandtProfile();
                l.briefing = "Mara: \"Brandt runs the Broker's shipments. Two guards on the docks, one by the crane: " +
                             "don't keep your scope on them, they'll catch the glint. The sea wind gusts, so watch the flags.\"";
                l.windSpeed = 5.5f;       // gusty: about 4–7 m/s
                l.windDirection = 130f;   // off the sea, across all three lines of fire
                l.windGusts = 0.35f;
                l.longShotDistance = 400f;
                l.calmDownSeconds = 45f;
                l.focusTimerSeconds = 360f;
            });
            EnsureChallenges(level, new Challenge { kind = ChallengeKind.KillOver, value = 400f }, new Challenge { kind = ChallengeKind.GuardsNeverAlerted });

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
