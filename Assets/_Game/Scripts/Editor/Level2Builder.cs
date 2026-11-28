using System.Collections.Generic;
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
    /// Builds Level 2, "Market Square" (The Courier), as a greybox: a busy morning market with a row of
    /// stalls, a fountain in the middle and a metro entrance, seen from a clock tower and a parking
    /// garage roof (150–280 m). About 25 shoppers, a few of them also in green jackets. The courier,
    /// Teo Varga, picks up a package at the fruit stall, then waits at the fountain for about 25 s,
    /// on the side away from the stalls. Light wind. He escapes into the metro.
    /// Menu: SniperGame > Build Level 2 Market Square. Keeps your edits to the level and target data.
    /// </summary>
    public static class Level2Builder
    {
        public const string ScenePath = "Assets/_Game/Scenes/L02_MarketSquare.unity";
        const string NavMeshPath = "Assets/_Game/Scenes/L02_MarketSquare_NavMesh.asset";

        // The square spans x -35..35, z 175..245; the fountain is in the middle, the stalls along its south side
        internal static readonly Vector3 Fountain = new Vector3(0f, 0f, 212f);
        internal static readonly Vector3 FruitStall = new Vector3(-14f, 0f, 190f);
        internal static readonly Vector3 TeoWaitSpot = new Vector3(2.9f, 0f, 215.5f);   // on the fountain's far side from the stalls
        internal static readonly Vector3 MetroSpot = new Vector3(28f, 0f, 238f);
        static readonly Vector2 MetroHole = new Vector2(4.6f, 4f); // the stairwell, between the entrance's walls (x × z)
        static readonly Vector3 ClockTowerEye = new Vector3(-30f, 25.7f, 20f);
        static readonly Vector3 GarageEye = new Vector3(60f, 13.7f, 58f);

        static readonly Color TeoGreen = new Color(0.18f, 0.55f, 0.30f);
        static readonly Color BagGrey = new Color(0.50f, 0.50f, 0.52f);

        [MenuItem("SniperGame/Build Level 2 Market Square", priority = 2)]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Everything below loads or creates assets, so it must come after NewScene
            WarmSun();
            Moods.ApplyFor("L02_MarketSquare"); // this place's time of day
            var buildingPrefab = LevelPrefabBuilder.BuildBuilding();
            var exitPrefab = LevelPrefabBuilder.BuildExit();
            var vantagePrefab = LevelPrefabBuilder.BuildVantage();
            var personPrefab = NpcPrefabBuilder.BuildPerson();

            var square = BuildTown(buildingPrefab, exitPrefab, out var exits, out var cover);
            BakeNavMesh(square, NavMeshPath);
            BuildVantagePoints(vantagePrefab);
            BuildPeople(personPrefab, exits[0], cover);

            new GameObject("Alert").AddComponent<AlertManager>();
            SpawnPlayer(endlessSpare: false);
            var dev = GameObject.Find("Dev Tools");
            SetBool(dev.AddComponent<DevAlertReadout>(), "visible", false); // F2 shows it
            MarketSounds();
            BuildMission();

            PeopleDresser.DressAll(DressCode.Everyday);
            SoundScapes.ApplyFor("L02_MarketSquare"); // this place's echo and extra sounds
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SniperGame] Level 2 greybox built: {ScenePath}");
        }

        // ---------- The market ----------

        /// <summary>The square and everything around it (also used by the daily contract here). Returns the walkable part.</summary>
        internal static Transform BuildTown(GameObject buildingPrefab, GameObject exitPrefab, out NpcExit[] exits, out Transform cover)
        {
            var grass = GetMaterial("Debug_Ground", new Color(0.56f, 0.68f, 0.44f));
            var paving = GetMaterial("Debug_Paving", new Color(0.78f, 0.74f, 0.66f));
            var cobbles = GetMaterial("Market_Cobbles", new Color(0.72f, 0.66f, 0.58f));
            var roof = GetMaterial("Debug_Roof", new Color(0.72f, 0.42f, 0.29f));
            var wood = GetMaterial("Market_Wood", new Color(0.60f, 0.44f, 0.30f));
            var stone = GetMaterial("Market_Stone", new Color(0.82f, 0.80f, 0.76f));
            var water = GetMaterial("Market_Water", new Color(0.45f, 0.65f, 0.80f));
            var concrete = GetMaterial("Market_Concrete", new Color(0.70f, 0.70f, 0.68f));
            var pastels = new[]
            {
                GetMaterial("Debug_Pastel_Pink", new Color(0.92f, 0.76f, 0.74f)),
                GetMaterial("Debug_Pastel_Mint", new Color(0.74f, 0.86f, 0.78f)),
                GetMaterial("Debug_Pastel_Butter", new Color(0.95f, 0.88f, 0.66f)),
                GetMaterial("Debug_Pastel_Sky", new Color(0.74f, 0.82f, 0.90f))
            };

            var env = new GameObject("Environment").transform;
            GroundAroundMetro(env, "Grass", new Rect(-450f, -350f, 900f, 1000f), 0f, grass); // out to the woods' far edge
            Ground(env, "Road to the square", new Vector3(0f, 0.01f, 110f), new Vector2(24f, 140f), paving);
            var art = new GameObject("Market Art").transform; // models: no colliders, the greybox shapes still block
            art.SetParent(env);

            // The two vantage points: a clock tower (south-west) and a parking garage (south-east). The models stand
            // over the blocks: the tower's floor is at 24.0 m and the garage's roof deck at 12.0 m, like the blocks' tops
            var tower = Building(buildingPrefab, env, "Clock Tower", new Vector3(-30f, 0f, 20f), new Vector3(8f, 24f, 8f), stone);
            ArtKit.HideKeepCollider(Box(env, "Clock Face", new Vector3(-30f, 20f, 24.05f), new Vector3(3f, 3f, 0.1f), GetMaterial("Market_ClockFace", new Color(0.98f, 0.96f, 0.90f))));
            OpenTowerView(ArtKit.Place("Market", "ClockTower", art, tower.transform.position));
            ArtKit.HideKeepCollider(tower);
            var garage = Building(buildingPrefab, env, "Parking Garage", new Vector3(70f, 0f, 40f), new Vector3(30f, 12f, 40f), concrete);
            ArtKit.Place("Market", "ParkingGarage", art, garage.transform.position);
            ArtKit.HideKeepCollider(garage);

            // Houses around the square: a row behind it (north) and along both sides, leaving the south open. Each is
            // dressed in the Town kit, its shop fronts towards the square
            var squareCentre = new Vector3(0f, 0f, 210f);
            float[] widths = { 14f, 10f, 12f, 16f, 11f, 13f };
            int colour = 0;
            for (float x = -50f, i = 0; x < 50f; i++)
            {
                float w = widths[(int)i % widths.Length];
                BuildingKit.Wrap(Building(buildingPrefab, env, $"House N{i + 1}", new Vector3(x + w / 2f, 0f, 260f), new Vector3(w, 12f + (i % 3) * 2f, 12f), pastels[colour++ % pastels.Length]), squareCentre);
                x += w + 1f;
            }
            for (int side = -1; side <= 1; side += 2)
                for (float z = 168f, i = 0; z < 250f; i++)
                {
                    float d = widths[((int)i + 2) % widths.Length];
                    BuildingKit.Wrap(Building(buildingPrefab, env, $"House {(side < 0 ? "W" : "E")}{i + 1}", new Vector3(side * 47f, 0f, z + d / 2f), new Vector3(10f, 10f + (i % 2) * 3f, d), pastels[colour++ % pastels.Length]), squareCentre);
                    z += d + 1.5f;
                }
            BuildSurroundings(buildingPrefab, env, pastels, paving);

            // The walkable square with everything that stands on it: only this gets a NavMesh
            var square = new GameObject("Square (walkable)").transform;
            square.SetParent(env);
            GroundAroundMetro(square, "Cobbles", new Rect(-35f, 175f, 70f, 70f), 0.02f, cobbles);

            // The fountain: a round basin too high to step into, water, and a slim column with a bowl (the model over them)
            ArtKit.HideKeepCollider(Box(square, "Fountain Basin", Fountain + new Vector3(0f, 0.45f, 0f), new Vector3(8f, 0.45f, 8f), stone, PrimitiveType.Cylinder));
            ArtKit.HideKeepCollider(Box(square, "Fountain Water", Fountain + new Vector3(0f, 0.86f, 0f), new Vector3(7.2f, 0.02f, 7.2f), water, PrimitiveType.Cylinder));
            ArtKit.HideKeepCollider(Box(square, "Fountain Column", Fountain + new Vector3(0f, 1.2f, 0f), new Vector3(0.7f, 0.7f, 0.7f), stone, PrimitiveType.Cylinder));
            ArtKit.HideKeepCollider(Box(square, "Fountain Bowl", Fountain + new Vector3(0f, 1.95f, 0f), new Vector3(2f, 0.12f, 2f), stone, PrimitiveType.Cylinder));
            ArtKit.Place("Market", "Fountain", art, Fountain);

            // The stalls along the south side, facing into the square; the fruit stall has crates of fruit
            var canopies = new[]
            {
                GetMaterial("Market_Canopy_Red", new Color(0.86f, 0.36f, 0.32f)),
                GetMaterial("Market_Canopy_Orange", new Color(0.95f, 0.62f, 0.25f)),
                GetMaterial("Market_Canopy_Blue", new Color(0.40f, 0.60f, 0.82f)),
                GetMaterial("Market_Canopy_Cream", new Color(0.96f, 0.92f, 0.80f))
            };
            float[] stallX = { -26f, -14f, -2f, 10f, 22f };
            for (int i = 0; i < stallX.Length; i++)
            {
                var at = new Vector3(stallX[i], 0f, 190f);
                bool fruit = Mathf.Approximately(stallX[i], FruitStall.x);
                Stall(square, art, fruit ? "Fruit Stall" : $"Stall {i + 1}", at, wood, canopies[fruit ? 1 : i % canopies.Length]);
                if (fruit) Fruit(art, at);
            }

            // The metro entrance: low walls on both sides and at the back, a sign, and stairs down through the hole in
            // the cobbles (an invisible ramp under them, so people walk down out of sight)
            ArtKit.HideKeepCollider(Box(square, "Metro Wall", MetroSpot + new Vector3(2.5f, 0.5f, 0f), new Vector3(0.3f, 1f, 4f), concrete));
            ArtKit.HideKeepCollider(Box(square, "Metro Wall (west)", MetroSpot + new Vector3(-2.5f, 0.5f, 0f), new Vector3(0.3f, 1f, 4f), concrete));
            ArtKit.HideKeepCollider(Box(square, "Metro Wall 2", MetroSpot + new Vector3(0f, 0.5f, 2f), new Vector3(5f, 1f, 0.3f), concrete));
            ArtKit.HideKeepCollider(Box(square, "Metro Sign", MetroSpot + new Vector3(0f, 2.6f, 2f), new Vector3(1.6f, 0.6f, 0.15f), GetMaterial("Market_MetroSign", new Color(0.25f, 0.40f, 0.70f))));
            var ramp = Box(square, "Metro Stairs (walkable ramp)", Vector3.zero, new Vector3(MetroHole.x, 0.2f, 5f), concrete);
            ramp.transform.SetPositionAndRotation(MetroSpot + new Vector3(0f, -1.5f, 0f), Quaternion.Euler(36.87f, 0f, 0f)); // 3 m down over 4 m
            ramp.transform.position -= ramp.transform.up * 0.1f; // its top face on the line of the steps
            ArtKit.HideKeepCollider(ramp);
            ArtKit.Place("Market", "MetroEntrance", art, MetroSpot);

            WindProps(env);

            var exitParent = new GameObject("Exits").transform;
            exits = new[]
            {
                Exit(exitParent, "Metro entrance", MetroSpot + new Vector3(0f, -1.5f, 0f), exitPrefab), // halfway down the stairs
                Exit(exitParent, "West street", new Vector3(-34f, 0.02f, 205f), exitPrefab),
                Exit(exitParent, "North alley", new Vector3(-8f, 0.02f, 244f), exitPrefab)
            };

            // Behind the far stall, out of view of the clock tower
            cover = new GameObject("Teo Cover (behind the end stall)").transform;
            cover.position = new Vector3(24f, 0.02f, 187.4f);
            return square;
        }

        // ---------- The town around the square ----------

        /// <summary>
        /// Fills the open grass round the market with more of the town: back streets and rows of houses on every
        /// side, rows along the road up from the vantage points (lowered or left out wherever they would hide any
        /// part of the square from the clock tower or the garage), and woods out to the horizon.
        /// </summary>
        static void BuildSurroundings(GameObject prefab, Transform env, Material[] pastels, Material paving)
        {
            var town = new GameObject("Town (surroundings)").transform;
            town.SetParent(env);
            var taken = new[]
            {
                new Rect(-53f, 166f, 106f, 102f),   // the square and its houses
                new Rect(-12.5f, 40f, 25f, 135f),   // the road up to the square
                new Rect(-42f, 8f, 24f, 24f),       // the clock tower
                new Rect(53f, 18f, 34f, 44f)        // the parking garage
            };
            var fill = new TownFill(prefab, town, pastels, new System.Random(202), new[] { ClockTowerEye, GarageEye }, SightTargets(), taken);

            // North, behind the square's own row: a back street, a row, a wider street, and a far row
            fill.Row("North Row", 284f, false, -105f, 105f, 12f, 272f);
            fill.Row("Far North Row", 310f, false, -105f, 105f, 14f, 297f);
            TownFill.Paved(town, "North Street", new Vector3(0f, 0.01f, 272f), new Vector2(220f, 6f), paving);
            TownFill.Paved(town, "Far North Street", new Vector3(0f, 0.01f, 297f), new Vector2(220f, 8f), paving);
            foreach (float side in new[] { -1f, 1f })
            {
                string s = side < 0 ? "W" : "E";
                // Behind the square's side rows, all the way from the vantage points to the north streets
                fill.Row($"Back Row {s}", side * 67f, true, side < 0 ? 40f : 95f, 300f, 12f, side * 58f); // east: room round the garage roof
                fill.Row($"Far Row {s}", side * 93f, true, 40f, 320f, 14f, side * 80f);
                TownFill.Paved(town, $"Back Street {s}", new Vector3(side * 58f, 0.01f, 170f), new Vector2(6f, 260f), paving);
                TownFill.Paved(town, $"Far Street {s}", new Vector3(side * 80f, 0.01f, 175f), new Vector2(8f, 270f), paving);
                // Along the road up to the square, and a street behind them
                fill.Row($"Road Row {s}", side * 19f, true, 45f, 160f, 10f, 0f);
                fill.Row($"Road Back Row {s}", side * 42f, true, side < 0 ? 40f : 70f, 160f, 12f, side * 31f);
                TownFill.Paved(town, $"Road Back Street {s}", new Vector3(side * 31f, 0.01f, 105f), new Vector2(6f, 130f), paving);
            }
            // Behind the clock tower and the garage, along the street they stand on
            fill.Row("South Row", -12f, false, -105f, 105f, 14f, 3f);
            TownFill.Paved(town, "South Street", new Vector3(0f, 0.01f, 3f), new Vector2(220f, 8f), paving);
            Debug.Log($"[SniperGame] Market town: {fill.Summary}");

            // Woods all round, out to the horizon
            var random = new System.Random(204);
            var built = new Rect(-110f, -25f, 220f, 345f);
            TownFill.Woods(env, random, "L02", "Woods (west)", new Rect(-420f, -320f, 310f, 940f), 11f, 0.25f, built);
            TownFill.Woods(env, random, "L02", "Woods (east)", new Rect(110f, -320f, 310f, 940f), 11f, 0.25f, built);
            TownFill.Woods(env, random, "L02", "Woods (north)", new Rect(-110f, 320f, 220f, 300f), 11f, 0.25f, built);
            TownFill.Woods(env, random, "L02", "Woods (south)", new Rect(-110f, -320f, 220f, 295f), 11f, 0.25f, built);
        }

        /// <summary>The points both vantage points must still see: the whole square, at waist and head height.</summary>
        static List<Vector3> SightTargets()
        {
            var points = new List<Vector3>();
            for (float x = -33f; x <= 33f; x += 6f)
                for (float z = 177f; z <= 243f; z += 6f)
                {
                    points.Add(new Vector3(x, 0.9f, z));
                    points.Add(new Vector3(x, 1.7f, z));
                }
            return points;
        }

        /// <summary>
        /// Things that show the (light) wind: flags on the clock tower and the north roofs, lanterns under
        /// the stall canopies, and steam from the soup stall's pot.
        /// </summary>
        static void WindProps(Transform env)
        {
            var wind = new GameObject("Wind Signs").transform;
            wind.SetParent(env);
            WindPropsBuilder.Flag(wind, "Clock Tower Flag", new Vector3(-28f, 24f, 22f), 4f, new Color(0.86f, 0.36f, 0.32f));
            WindPropsBuilder.Flag(wind, "Flagpole West", new Vector3(-20f, 0f, 249f), 9f, new Color(0.40f, 0.60f, 0.82f));
            WindPropsBuilder.Flag(wind, "Flagpole East", new Vector3(18f, 0f, 249f), 9f, new Color(0.95f, 0.80f, 0.30f));
            WindPropsBuilder.Flag(wind, "Metro Flag", MetroSpot + new Vector3(-2.2f, 0f, 2.2f), 4.5f, new Color(0.25f, 0.40f, 0.70f), 1f);

            float[] stallX = { -26f, -14f, -2f, 10f, 22f };
            foreach (var x in stallX)
                WindPropsBuilder.Lantern(wind, $"Lantern {x:0}", new Vector3(x + 1.2f, 2.45f, 191.2f), new Color(0.98f, 0.84f, 0.45f));

            // The soup stall (x 10): a pot on the counter, steaming
            ArtKit.Place("Market", "SoupPot", wind, new Vector3(10.6f, 1.0f, 190f)).name = "Soup Pot";
            WindPropsBuilder.Steam(wind, "Soup Steam", new Vector3(10.6f, 1.4f, 190f));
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

        /// <summary>
        /// Ground over <paramref name="area"/> (x, z) with a hole where the metro stairs go down: four pieces round
        /// the hole. For the cobbles that also means the NavMesh has the hole, so people only go in down the ramp.
        /// </summary>
        static void GroundAroundMetro(Transform parent, string name, Rect area, float y, Material mat)
        {
            var hole = new Rect(MetroSpot.x - MetroHole.x / 2f, MetroSpot.z - MetroHole.y / 2f, MetroHole.x, MetroHole.y);
            void Piece(string part, float x0, float x1, float z0, float z1) =>
                Ground(parent, name + part, new Vector3((x0 + x1) / 2f, y, (z0 + z1) / 2f), new Vector2(x1 - x0, z1 - z0), mat);
            Piece("", area.xMin, area.xMax, area.yMin, hole.yMin);
            Piece(" (north of the metro)", area.xMin, area.xMax, hole.yMax, area.yMax);
            Piece(" (west of the metro)", area.xMin, hole.xMin, hole.yMin, hole.yMax);
            Piece(" (east of the metro)", hole.xMax, area.xMax, hole.yMin, hole.yMax);
        }

        /// <summary>
        /// The clock tower model with the merlons on its north and east parapets (between your eye and the square)
        /// taken down to the coping, so they hide nothing you could otherwise see. Saved under Generated/Market.
        /// </summary>
        static void OpenTowerView(GameObject tower)
        {
            var filter = tower.GetComponentInChildren<MeshFilter>();
            var mesh = Object.Instantiate(filter.sharedMesh);
            mesh.name = "ClockTower_OpenView"; // matches the file, or Unity warns about the name
            var verts = mesh.vertices;
            for (int i = 0; i < verts.Length; i++)
                if (verts[i].y > 25f && (verts[i].z > 3f || verts[i].x > 3f)) verts[i].y = 24.95f; // merlon tops 25.3, coping 24.95
            mesh.vertices = verts;
            LiftFloor(mesh, filter.GetComponent<Renderer>().sharedMaterials);
            mesh.RecalculateBounds();
            filter.sharedMesh = ArtKit.SaveMesh(mesh, "Assets/_Game/Generated/Market/ClockTower_OpenView.asset");
        }

        /// <summary>
        /// The tower's floor and the top of its stone body are both at 24.0 m, so they flickered where you stand (both
        /// faces fight to be drawn). The floor goes 1 cm up; you still stand on the block's top, the eye height is unchanged.
        /// </summary>
        public static void LiftFloor(Mesh mesh, Material[] materials)
        {
            int floor = System.Array.FindIndex(materials, m => m != null && m.name.StartsWith("Floor"));
            if (floor < 0 || floor >= mesh.subMeshCount) return;
            var verts = mesh.vertices;
            var lifted = new System.Collections.Generic.HashSet<int>();
            foreach (int i in mesh.GetTriangles(floor))
                if (Mathf.Abs(verts[i].y - 24f) < 0.005f && lifted.Add(i)) verts[i].y = 24.01f;
            mesh.vertices = verts;
        }

        static GameObject Box(Transform parent, string name, Vector3 position, Vector3 scale, Material mat, PrimitiveType shape = PrimitiveType.Cube) =>
            Block(parent, name, position, scale, mat, shape);

        /// <summary>
        /// A market stall: a counter (people can't walk through it) and a coloured canopy on four posts. The
        /// MarketStall model in the canopy's colour stands over the hidden shapes.
        /// </summary>
        static void Stall(Transform parent, Transform art, string name, Vector3 at, Material wood, Material canopy)
        {
            var stall = new GameObject(name).transform;
            stall.SetParent(parent);
            Box(stall, "Counter", at + new Vector3(0f, 0.5f, 0f), new Vector3(3.2f, 1f, 1.4f), wood);
            foreach (var x in new[] { -1.5f, 1.5f })
                foreach (var z in new[] { -0.6f, 0.6f })
                {
                    var post = Box(stall, "Post", at + new Vector3(x, 1.25f, z), new Vector3(0.08f, 2.5f, 0.08f), wood);
                    Object.DestroyImmediate(post.GetComponent<Collider>());
                }
            Box(stall, "Canopy", at + new Vector3(0f, 2.55f, 0.2f), new Vector3(3.6f, 0.12f, 2.2f), canopy);
            ArtKit.HideKeepCollider(stall.gameObject);
            var model = ArtKit.Place("Market", "MarketStall", art, at, 0f, name);
            ArtKit.Recolour(model, "Canopy", canopy.GetColor("_BaseColor"), "Market");
        }

        /// <summary>Three crates of oranges, apples and pears on the fruit stall's counter (only to look at).</summary>
        static void Fruit(Transform art, Vector3 stall) => ArtKit.Place("Market", "FruitCrates", art, stall); // its pivot is the stall's

        internal static void BuildVantagePoints(GameObject prefab)
        {
            var parent = new GameObject("Vantage Points").transform;
            Point(prefab, parent, "Clock tower", 0, ClockTowerEye, Fountain);
            Point(prefab, parent, "Parking garage", 1, GarageEye, Fountain);
        }

        static void Point(GameObject prefab, Transform parent, string name, int order, Vector3 eye, Vector3 lookAt)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = $"Vantage {order + 1} - {name}";
            Vector3 flat = lookAt - eye;
            flat.y = 0f;
            go.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(flat) * Quaternion.Euler(6f, 0f, 0f));
            var point = go.GetComponent<SniperGame.Player.VantagePoint>();
            SetString(point, "displayName", name);
            SetInt(point, "order", order);
        }

        // ---------- People ----------

        static void BuildPeople(GameObject personPrefab, NpcExit metro, Transform cover)
        {
            var root = new GameObject("People");
            var routes = new GameObject("Routes").transform;
            routes.SetParent(root.transform);

            // Teo: from the metro to the fruit stall (the pickup), then to the fountain, then round again
            var teoRoute = Route(routes, "Teo Route",
                (new Vector3(22f, 0f, 234f), 0f, false, Vector3.back),
                (FruitStall + new Vector3(0f, 0f, 3.2f), 6f, false, Vector3.back),        // picking up the package
                (new Vector3(-6f, 0f, 203f), 0f, false, Vector3.forward),
                (TeoWaitSpot, 25f, true, Vector3.forward),                               // waiting, his back to the stalls
                (new Vector3(14f, 0f, 232f), 0f, false, Vector3.forward));
            var teo = Person(personPrefab, root.transform, "Teo Varga (target)", teoRoute);
            var data = teo.AddComponent<TargetData>();
            SetRef(data, "profile", TeoProfile());
            SetRef(data, "cover", cover);
            SetRef(data, "escapeExit", metro);

            BuildShoppers(personPrefab, root.transform);
        }

        /// <summary>Shoppers wander between the stalls and the square. A few also wear green, so look twice.</summary>
        internal static void BuildShoppers(GameObject personPrefab, Transform root, int count = 24)
        {
            var spots = new List<Vector3>();
            foreach (var x in new[] { -26f, -14f, -2f, 10f, 22f }) spots.Add(new Vector3(x, 0f, 193.4f)); // in front of each stall
            foreach (var x in new[] { -28f, -18f, -8f, 8f, 18f, 28f })
                foreach (var z in new[] { 200f, 222f, 232f, 240f })
                    spots.Add(new Vector3(x, 0f, z));
            var lookalikes = new Outfit?[]
            {
                new Outfit { jacket = TeoGreen, trousers = new Color(0.30f, 0.32f, 0.36f) },                                      // green, no bag
                new Outfit { jacket = TeoGreen, trousers = new Color(0.34f, 0.30f, 0.28f), backpack = true, backpackColor = new Color(0.45f, 0.30f, 0.20f) }, // brown bag
                new Outfit { jacket = new Color(0.40f, 0.48f, 0.24f), trousers = new Color(0.30f, 0.30f, 0.32f), backpack = true, backpackColor = BagGrey }   // olive, grey bag
            };
            Crowd(personPrefab, root, "Shopper", count, spots, seed: 202, i => i < lookalikes.Length ? lookalikes[i] : null);
        }

        static TargetProfile TeoProfile() => LoadOrCreateTargetProfile("Target_TeoVarga", p =>
        {
            p.targetName = "Teo Varga";
            p.description = "Green rain jacket, grey backpack, no hat. Picks up a package at the fruit stall, " +
                            "then waits at the fountain for about 25 s.";
            p.jacketColor = TeoGreen;
            p.trousersColor = new Color(0.24f, 0.25f, 0.30f);
            p.wearsHat = false;
            p.backpack = true;
            p.backpackColor = BagGrey;
            p.accessory = "Package";
        });

        // ---------- Sound and mission ----------

        internal static void MarketSounds()
        {
            var ambience = GameObject.Find("Town Sounds");
            var market = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Sfx/ambience_market.ogg");
            if (ambience == null || market == null) return;
            ambience.name = "Market Sounds";
            SetRef(ambience.GetComponent<SniperGame.Audio.AmbienceLoop>(), "clip", market);
        }

        static void BuildMission()
        {
            var level = LoadOrCreateLevel("L02_MarketSquare", l =>
            {
                l.title = "Market Square";
                l.location = "A busy morning market";
                l.timeOfDay = "Morning";
                l.target = TeoProfile();
                l.briefing = "Mara: \"The Broker's courier collects a package here every morning. Plenty of green jackets " +
                             "in this crowd, so tag him with the binoculars before you commit. Wait until he sits at the fountain.\"";
                l.windSpeed = 1.5f;      // light: 0–2 m/s
                l.windDirection = 70f;
                l.windGusts = 0.35f;
                l.longShotDistance = 230f;
                l.calmDownSeconds = 45f;
                l.focusTimerSeconds = 300f;
            });
            EnsureChallenges(level, new Challenge { kind = ChallengeKind.TagTargetFirst }, new Challenge { kind = ChallengeKind.ZeroWitnesses });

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
