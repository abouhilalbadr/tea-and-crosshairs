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
    /// Builds Level 7, "Embassy Gala" (Two Faces), as a greybox: a garden party behind an embassy's walls
    /// at golden hour. Two targets: the Dealer (navy tuxedo, white shirt front) and the Buyer (red evening
    /// dress). The Dealer has a body double in the same tuxedo; only the real one takes the silver briefcase
    /// from the Buyer at the gazebo (HandoverEvent, about 2:00, 20 s standing still). Drop one and the other
    /// runs (PartnerFlight): the Buyer for the gate, the Dealer for the underground garage.
    /// Three positions, 250–400 m: a church bell tower (west), a rooftop garden (east) and a crane (south).
    /// Menu: SniperGame > Build Level 7 Embassy Gala. Keeps your edits to the level and target data.
    /// </summary>
    public static class Level7Builder
    {
        public const string ScenePath = "Assets/_Game/Scenes/L07_EmbassyGala.unity";
        const string NavMeshPath = "Assets/_Game/Scenes/L07_EmbassyGala_NavMesh.asset";

        // The garden: x -50..50, z 260..340, the embassy north of it, the gate in the south wall at x 0
        internal static readonly Vector3 GazeboCentre = new Vector3(0f, 0f, 306f);
        internal static readonly Vector3 HandoverSpot = new Vector3(0f, 0f, 300f);   // in front of the gazebo
        // They stand 1.8 m apart on a north-east line, so none of the three positions sees one behind the other
        internal static readonly Vector3 BuyerSpot = HandoverSpot + new Vector3(0.65f, 0f, 0.65f);
        internal static readonly Vector3 DealerSpot = HandoverSpot + new Vector3(-0.65f, 0f, -0.65f);
        static readonly Vector3 GateExit = new Vector3(0f, 0.02f, 251f);
        static readonly Vector3 GarageExit = new Vector3(57f, 0.02f, 324f);
        static readonly Vector3 BellTowerEye = new Vector3(-298.4f, 15.6f, 280f);  // in the belfry, at the east arch
        static readonly Vector3 RooftopEye = new Vector3(234f, 21.8f, 176f);       // 1.7 m above the decking
        static readonly Vector3 CraneEye = new Vector3(70f, 37.7f, -73.2f);

        static readonly Color Navy = new Color(0.12f, 0.16f, 0.32f);
        static readonly Color ShirtFront = new Color(0.97f, 0.97f, 0.95f);
        static readonly Color Red = new Color(0.78f, 0.12f, 0.16f);

        [MenuItem("SniperGame/Build Level 7 Embassy Gala", priority = 7)]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Everything below loads or creates assets, so it must come after NewScene
            WarmSun();
            Moods.ApplyFor("L07_EmbassyGala"); // this place's time of day
            var buildingPrefab = LevelPrefabBuilder.BuildBuilding();
            var exitPrefab = LevelPrefabBuilder.BuildExit();
            var vantagePrefab = LevelPrefabBuilder.BuildVantage();
            var personPrefab = NpcPrefabBuilder.BuildPerson();

            var walkable = BuildCity(buildingPrefab, exitPrefab, out var gateExit, out var garageExit);
            BakeNavMesh(walkable, NavMeshPath);
            BuildVantagePoints(vantagePrefab);
            var (dealer, buyer) = BuildPeople(personPrefab, gateExit, garageExit);

            new GameObject("Alert").AddComponent<AlertManager>();
            SpawnPlayer(endlessSpare: false);
            var dev = GameObject.Find("Dev Tools");
            SetBool(dev.AddComponent<DevAlertReadout>(), "visible", false); // F2 shows it
            BuildHandover(dealer, buyer);
            GalaSounds();
            BuildMission();

            PeopleDresser.DressAll(DressCode.Formal);
            SoundScapes.ApplyFor("L07_EmbassyGala"); // this place's echo and extra sounds
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SniperGame] Level 7 greybox built: {ScenePath}");
        }

        // ---------- The city ----------

        internal static Transform BuildCity(GameObject buildingPrefab, GameObject exitPrefab, out NpcExit gateExit, out NpcExit garageExit)
        {
            var paving = GetMaterial("Debug_Paving", new Color(0.78f, 0.74f, 0.66f));
            var road = GetMaterial("Hotel_Road", new Color(0.46f, 0.46f, 0.48f));
            var lawn = GetMaterial("Embassy_Lawn", new Color(0.50f, 0.66f, 0.40f));
            var stone = GetMaterial("Embassy_Stone", new Color(0.93f, 0.90f, 0.84f));
            var pastels = new[]
            {
                GetMaterial("Debug_Pastel_Pink", new Color(0.92f, 0.76f, 0.74f)),
                GetMaterial("Debug_Pastel_Mint", new Color(0.74f, 0.86f, 0.78f)),
                GetMaterial("Debug_Pastel_Butter", new Color(0.95f, 0.88f, 0.66f)),
                GetMaterial("Debug_Pastel_Sky", new Color(0.74f, 0.82f, 0.90f))
            };

            var env = new GameObject("Environment").transform;
            Ground(env, "City Ground", new Vector3(0f, 0f, 150f), new Vector2(900f, 800f), paving);
            Ground(env, "Embassy Road", new Vector3(0f, 0.015f, 240f), new Vector2(900f, 14f), road);

            BuildEmbassy(env, stone);
            BuildChurch(env, buildingPrefab, stone);
            BuildRooftopGarden(env, buildingPrefab, pastels[2]);
            BuildCrane(env);

            // The rest of the city, kept off the three lines of sight: west to the bell tower (z 280–300),
            // east to the rooftop (x 50–234, z 300 down to 176) and south to the crane (x 0–70)
            for (int i = 0; i < 6; i++)
                BuildingKit.Wrap(Building(buildingPrefab, env, $"South Row West {i + 1}", new Vector3(-180f + i * 28f, 0f, 222f), new Vector3(22f, 7f + (i % 3) * 1.5f, 16f), pastels[i % pastels.Length]), new Vector3(-180f + i * 28f, 0f, 240f));
            for (int i = 0; i < 6; i++)
                BuildingKit.Wrap(Building(buildingPrefab, env, $"South Row East {i + 1}", new Vector3(60f + i * 30f, 0f, 222f), new Vector3(24f, 7f + (i % 2) * 2f, 16f), pastels[(i + 1) % pastels.Length]), new Vector3(60f + i * 30f, 0f, 240f));
            for (int i = 0; i < 9; i++)
                BuildingKit.Wrap(Building(buildingPrefab, env, $"North Row {i + 1}", new Vector3(-200f + i * 50f, 0f, 420f), new Vector3(40f, 14f + (i % 3) * 4f, 30f), pastels[(i + 2) % pastels.Length]), new Vector3(-200f + i * 50f, 0f, 390f));
            for (int i = 0; i < 4; i++)
                BuildingKit.Wrap(Building(buildingPrefab, env, $"West Houses {i + 1}", new Vector3(-90f - i * 45f, 0f, 345f), new Vector3(30f, 10f + (i % 2) * 3f, 24f), pastels[(i + 3) % pastels.Length]), new Vector3(-90f - i * 45f, 0f, 320f));
            for (int i = 0; i < 3; i++)
                BuildingKit.Wrap(Building(buildingPrefab, env, $"East Houses {i + 1}", new Vector3(95f + i * 45f, 0f, 350f), new Vector3(32f, 12f, 26f), pastels[i % pastels.Length]), new Vector3(95f + i * 45f, 0f, 320f));

            BuildSurroundings(buildingPrefab, env, pastels, paving);

            // Everything people walk on: the garden, the terrace, the pavement outside the gate, the garage drive
            var walkable = new GameObject("Embassy Grounds (walkable)").transform;
            walkable.SetParent(env);
            Ground(walkable, "Garden Lawn", new Vector3(0f, 0.02f, 300f), new Vector2(100f, 80f), lawn);
            Ground(walkable, "Terrace", new Vector3(0f, 0.025f, 337f), new Vector2(80f, 6f), stone);
            Ground(walkable, "Pavement", new Vector3(0f, 0.02f, 252f), new Vector2(140f, 10f), paving);
            Ground(walkable, "Gate Path", new Vector3(0f, 0.022f, 259f), new Vector2(8f, 6f), paving); // through the gate
            Ground(walkable, "Garage Drive", new Vector3(56f, 0.02f, 316f), new Vector2(12f, 30f), road);
            BuildGardenWalls(walkable, stone);
            BuildGazebo(walkable);
            BuildPartyProps(walkable);
            WindPropsBuilder.DressInModels(env); // the embassy flag and the party's lanterns

            var exitParent = new GameObject("Exits").transform;
            gateExit = Exit(exitParent, "Embassy gate", GateExit, exitPrefab);
            garageExit = Exit(exitParent, "Underground garage", GarageExit, exitPrefab);
            Exit(exitParent, "Terrace doors", new Vector3(-20f, 0.02f, 338.5f), exitPrefab);
            Exit(exitParent, "Pavement west", new Vector3(-65f, 0.02f, 252f), exitPrefab);
            Exit(exitParent, "Pavement east", new Vector3(65f, 0.02f, 252f), exitPrefab);
            return walkable;
        }

        /// <summary>
        /// Fills the bare city ground with streets of Town-kit houses on every side, and woods on the countryside
        /// beyond. TownFill keeps every house out of the three views of the garden (lowering or leaving it out).
        /// </summary>
        static void BuildSurroundings(GameObject prefab, Transform env, Material[] pastels, Material paving)
        {
            var town = new GameObject("City (surroundings)").transform;
            town.SetParent(env);
            var taken = new[]
            {
                new Rect(-60f, 245f, 125f, 135f),   // the embassy and its garden, the garage drive
                new Rect(-460f, 232f, 920f, 16f),   // the embassy road
                new Rect(-195f, 212f, 420f, 20f),   // the south rows
                new Rect(-225f, 403f, 455f, 34f),   // the north row
                new Rect(-245f, 331f, 170f, 28f),   // the west houses
                new Rect(77f, 335f, 126f, 30f),     // the east houses
                new Rect(-340f, 268f, 52f, 24f),    // the church
                new Rect(228f, 142f, 40f, 40f),     // the rooftop garden's building
                new Rect(40f, -105f, 70f, 60f),     // the crane and its building site
                new Rect(-292f, 262f, 242f, 78f)    // the bell tower's view down to the garden: the tree square, no houses
            };
            var targets = new List<Vector3>();
            for (float x = -45f; x <= 45f; x += 6f)
                for (float z = 265f; z <= 335f; z += 6f)
                {
                    targets.Add(new Vector3(x, 0.9f, z));
                    targets.Add(new Vector3(x, 1.7f, z));
                }
            var fill = new TownFill(prefab, town, pastels, new System.Random(707), new[] { BellTowerEye, RooftopEye, CraneEye }, targets, taken);

            // Streets running east–west every 52 m, a row of houses either side of each
            for (float s = 206f; s > -240f; s -= 52f)
            {
                fill.Row($"South Row {s:0} a", s - 13f, false, -440f, 440f, 14f, s);
                fill.Row($"South Row {s:0} b", s + 13f, false, -440f, 440f, 14f, s);
                TownFill.Paved(town, $"South Street {s:0}", new Vector3(0f, 0.01f, s), new Vector2(900f, 6f), paving);
            }
            for (float s = 455f; s < 540f; s += 52f)
            {
                fill.Row($"North Row {s:0} a", s - 13f, false, -440f, 440f, 14f, s);
                fill.Row($"North Row {s:0} b", s + 13f, false, -440f, 440f, 14f, s);
                TownFill.Paved(town, $"North Street {s:0}", new Vector3(0f, 0.01f, s), new Vector2(900f, 6f), paving);
            }
            // Either side of the embassy, between the road and the north row: streets running north–south
            foreach (float s in new[] { -400f, -348f, 128f, 180f, 232f, 284f, 336f, 388f })
            {
                fill.Row($"Side Row {s:0} a", s - 13f, true, 250f, 400f, 14f, s);
                fill.Row($"Side Row {s:0} b", s + 13f, true, 250f, 400f, 14f, s);
            }
            // Between the embassy road and the north rows, west and east of the garden: rows along the road. Here
            // most of them stand near a line of fire, so TownFill keeps them low or leaves them out where it must
            foreach (float z in new[] { 258f, 284f, 310f, 336f, 362f, 388f })
            {
                fill.Row($"Plaza Row W {z:0}", z, false, -440f, -64f, 14f, z - 13f);
                fill.Row($"Plaza Row E {z:0}", z, false, 68f, 440f, 14f, z - 13f);
            }
            Debug.Log($"[SniperGame] Gala city: {fill.Summary}");

            // Where no house may stand (the open view between the bell tower and the garden), a leafy square: lawn,
            // and trees wherever one hides nothing (each checked like a house)
            var square = new GameObject("Tower Square").transform;
            square.SetParent(town);
            Ground(square, "Square Lawn", new Vector3(-170f, 0.015f, 300f), new Vector2(220f, 90f), GetMaterial("Embassy_Lawn", new Color(0.50f, 0.66f, 0.40f)));
            var treeRandom = new System.Random(709);
            Physics.SyncTransforms();
            int trees = 0;
            var grove = new GameObject("Tower Square Trees (temp)").transform;
            for (float x = -278f; x <= -62f; x += 7f)
                for (float z = 258f; z <= 342f; z += 7f)
                {
                    var p = new Vector3(x + (float)(treeRandom.NextDouble() - 0.5) * 4f, 0f, z + (float)(treeRandom.NextDouble() - 0.5) * 4f);
                    bool large = treeRandom.Next(3) == 0;
                    float scale = 0.8f + (float)treeRandom.NextDouble() * 0.4f;
                    var size = new Vector3(4f, (large ? 10.1f : 8.1f) * scale, 4f) * 1f;
                    if (fill.HidesView(p, new Vector3(4f * scale, size.y, 4f * scale))) continue;
                    // ...and never inside a building or a wall (their blocks keep colliders; the ground's start lower)
                    if (Physics.CheckBox(p + Vector3.up * (0.6f + size.y / 2f), new Vector3(2.4f * scale, size.y / 2f, 2.4f * scale))) continue;
                    ArtKit.Place("Hotel", large ? "ParkTreeTall" : "ParkTree", grove, p, treeRandom.Next(360)).transform.localScale = Vector3.one * scale;
                    trees++;
                }
            // One mesh for all of them (a few draws instead of hundreds), still casting shadows
            ArtKit.Merge(grove.gameObject, "Assets/_Game/Generated/Gala/L07_TowerSquareTrees.asset", "Tower Square Trees").transform.SetParent(square, true);
            Object.DestroyImmediate(grove.gameObject);
            Debug.Log($"[SniperGame] Tower square: {trees} trees");

            // Countryside beyond the city, woods on it to the horizon
            Ground(env, "Countryside", new Vector3(0f, -0.02f, 150f), new Vector2(1700f, 1600f), GetMaterial("Debug_Ground", new Color(0.56f, 0.68f, 0.44f)));
            var random = new System.Random(708);
            var city = new Rect(-450f, -250f, 900f, 800f);
            TownFill.Woods(env, random, "L07", "Woods (west)", new Rect(-850f, -650f, 400f, 1600f), 12f, 0.25f, city);
            TownFill.Woods(env, random, "L07", "Woods (east)", new Rect(450f, -650f, 400f, 1600f), 12f, 0.25f, city);
            TownFill.Woods(env, random, "L07", "Woods (north)", new Rect(-450f, 550f, 900f, 400f), 12f, 0.25f, city);
            TownFill.Woods(env, random, "L07", "Woods (south)", new Rect(-450f, -650f, 900f, 400f), 12f, 0.25f, city);
        }

        /// <summary>The embassy: a pale stone block along the garden's north side, a flag on the roof.</summary>
        static void BuildEmbassy(Transform env, Material stone)
        {
            var embassy = new GameObject("Embassy").transform;
            embassy.SetParent(env);
            // Dressed in the Town kit in its pale stone, the garden side as its front (doors on the terrace), the
            // terrace's columns and the cornice in front
            var building = Box(embassy, "Embassy Building", new Vector3(0f, 8f, 356f), new Vector3(84f, 16f, 30f), stone);
            ArtKit.HideKeepCollider(building);
            var shell = (GameObject)PrefabUtility.InstantiatePrefab(LevelPrefabBuilder.BuildBuilding(), embassy);
            shell.name = "Embassy Facade";
            shell.transform.position = new Vector3(0f, 0f, 356f);
            shell.transform.localScale = new Vector3(84f, 16f, 30f);
            shell.GetComponentInChildren<Renderer>().sharedMaterial = stone;
            foreach (var c in shell.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); // the box above blocks
            BuildingKit.Wrap(shell, new Vector3(0f, 0f, 300f));
            var trim = GetMaterial("Hotel_Trim", new Color(0.62f, 0.50f, 0.38f));
            for (int i = 0; i < 6; i++)
                Box(embassy, "Terrace Column", new Vector3(-25f + i * 10f, 2f, 340.6f), new Vector3(0.8f, 4f, 0.8f), stone, PrimitiveType.Cylinder);
            Box(embassy, "Cornice", new Vector3(0f, 16.2f, 341f), new Vector3(84f, 0.4f, 1f), trim);
            WindPropsBuilder.Flag(embassy, "Embassy Flag", new Vector3(0f, 22f, 356f), 6f, new Color(0.30f, 0.45f, 0.70f));
        }

        /// <summary>Garden walls on three sides (2.2 m, a gate gap in the south, a gap east for the garage drive), a guard booth.</summary>
        static void BuildGardenWalls(Transform walkable, Material stone)
        {
            var walls = new GameObject("Garden Walls").transform;
            walls.SetParent(walkable);
            Box(walls, "South Wall West", new Vector3(-27f, 1.1f, 260f), new Vector3(46f, 2.2f, 0.6f), stone);
            Box(walls, "South Wall East", new Vector3(27f, 1.1f, 260f), new Vector3(46f, 2.2f, 0.6f), stone);
            Box(walls, "West Wall", new Vector3(-50f, 1.1f, 300f), new Vector3(0.6f, 2.2f, 80f), stone);
            Box(walls, "East Wall (south)", new Vector3(50f, 1.1f, 285f), new Vector3(0.6f, 2.2f, 50f), stone); // gap z 310..330 to the garage drive
            Box(walls, "East Wall (north)", new Vector3(50f, 1.1f, 335f), new Vector3(0.6f, 2.2f, 10f), stone);
            var iron = GetMaterial("Embassy_Iron", new Color(0.16f, 0.17f, 0.18f));
            foreach (var x in new[] { -4.3f, 4.3f })
                Box(walls, "Gate Pillar", new Vector3(x, 1.5f, 260f), new Vector3(0.9f, 3f, 0.9f), stone);
            ArtKit.HideKeepCollider(Box(walls, "Guard Booth", new Vector3(-8f, 1.3f, 263f), new Vector3(2.2f, 2.6f, 2.2f), GetMaterial("Debug_Pastel_Sky", new Color(0.74f, 0.82f, 0.90f))));
            ArtKit.Place("Mountain", "PoliceBooth", walls, new Vector3(-8f, 0f, 263f), 0f, "Guard Booth (model)").transform.localScale = Vector3.one * 0.85f;
            // The garage: a dark mouth with a ramp sign, at the end of the drive
            var mouth = Box(walls, "Garage Mouth", new Vector3(56f, 1.6f, 331.5f), new Vector3(8f, 3.2f, 0.3f), GetMaterial("Embassy_Dark", new Color(0.08f, 0.08f, 0.10f)));
            Object.DestroyImmediate(mouth.GetComponent<Collider>());
            Box(walls, "Garage Lintel", new Vector3(56f, 3.6f, 331.5f), new Vector3(10f, 0.8f, 1f), stone);
            Box(walls, "Garage Sign", new Vector3(56f, 4.4f, 331.2f), new Vector3(3f, 0.6f, 0.1f), iron);
        }

        /// <summary>The gazebo: a white octagon of posts on a low stone floor, a sage roof.</summary>
        static void BuildGazebo(Transform walkable)
        {
            var gazebo = new GameObject("Gazebo").transform;
            gazebo.SetParent(walkable);
            var white = GetMaterial("Embassy_GazeboWood", new Color(0.96f, 0.95f, 0.90f));
            var roof = GetMaterial("Embassy_GazeboRoof", new Color(0.56f, 0.66f, 0.56f));
            Box(gazebo, "Floor", GazeboCentre + Vector3.up * 0.15f, new Vector3(4.6f, 0.15f, 4.6f), GetMaterial("Embassy_Stone", new Color(0.93f, 0.90f, 0.84f)), PrimitiveType.Cylinder);
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * 45f * Mathf.Deg2Rad;
                Box(gazebo, "Post", GazeboCentre + new Vector3(Mathf.Sin(a) * 2.1f, 1.6f, Mathf.Cos(a) * 2.1f), new Vector3(0.15f, 2.6f, 0.15f), white);
            }
            Box(gazebo, "Roof Ring", GazeboCentre + Vector3.up * 3.0f, new Vector3(5.2f, 0.12f, 5.2f), white, PrimitiveType.Cylinder);
            var cap = Box(gazebo, "Roof", GazeboCentre + Vector3.up * 3.7f, new Vector3(5.0f, 1.6f, 5.0f), roof, PrimitiveType.Sphere);
            Object.DestroyImmediate(cap.GetComponent<Collider>());
            // What you see: the Gazebo model, its open side towards the handover spot (south); the posts still block
            ArtKit.HideKeepCollider(gazebo.gameObject);
            ArtKit.Place("Later", "Gazebo", gazebo, GazeboCentre, 180f, "Gazebo (model)");
        }

        /// <summary>The party: a long buffet table, round tables, string lights between lamp posts, low hedges along the paths.</summary>
        static void BuildPartyProps(Transform walkable)
        {
            var party = new GameObject("Party").transform;
            party.SetParent(walkable);
            var linen = GetMaterial("Hotel_Linen", new Color(0.97f, 0.96f, 0.93f));
            var hedge = GetMaterial("Hotel_Hedge", new Color(0.36f, 0.55f, 0.34f));
            ArtKit.HideKeepCollider(Box(party, "Buffet Table", new Vector3(-30f, 0.38f, 330f), new Vector3(12f, 0.76f, 1.2f), linen));
            ArtKit.Place("Hotel", "HeadTable", party, new Vector3(-30f, 0f, 330f), 0f, "Buffet Table (model)").transform.localScale = new Vector3(1.5f, 1f, 1.1f);
            var tables = new[] { new Vector3(-28f, 0f, 290f), new Vector3(-18f, 0f, 314f), new Vector3(22f, 0f, 322f), new Vector3(30f, 0f, 284f), new Vector3(14f, 0f, 274f) };
            foreach (var p in tables)
            {
                ArtKit.HideKeepCollider(Box(party, "Round Table", p + Vector3.up * 0.38f, new Vector3(1.6f, 0.38f, 1.6f), linen, PrimitiveType.Cylinder));
                ArtKit.Place("Hotel", "RoundTable", party, p, p.x * 9f, "Round Table (model)").transform.localScale = Vector3.one * 0.9f;
            }
            // Knee-high hedges along the garden's edges (well clear of the gazebo): GardenHedge sections, clipped low
            ArtKit.HideKeepCollider(Box(party, "Hedge West", new Vector3(-46f, 0.4f, 300f), new Vector3(1f, 0.8f, 60f), hedge));
            ArtKit.HideKeepCollider(Box(party, "Hedge East", new Vector3(46f, 0.4f, 288f), new Vector3(1f, 0.8f, 36f), hedge));
            var hedges = new GameObject("Hedges");
            for (float z = 272f; z < 330f; z += 4f) ArtKit.Place("Later", "GardenHedge", hedges.transform, new Vector3(-46f, 0f, z), 90f).transform.localScale = new Vector3(1f, 0.6f, 1f);
            for (float z = 272f; z < 306f; z += 4f) ArtKit.Place("Later", "GardenHedge", hedges.transform, new Vector3(46f, 0f, z), 90f).transform.localScale = new Vector3(1f, 0.6f, 1f);
            ArtKit.Merge(hedges, "Assets/_Game/Generated/Gala/L07_Hedges.asset", "Hedges").transform.SetParent(party, true);
            Object.DestroyImmediate(hedges);
            // String lights on posts across the terrace; the lanterns hang from them and sway
            foreach (var x in new[] { -16.4f, 0f, 16.4f })
                ArtKit.Place("Hotel", "StringLights", party, new Vector3(x, 0f, 326.4f));
            for (int i = 0; i < 6; i++)
                WindPropsBuilder.Lantern(party, $"String Light {i + 1}", new Vector3(-25f + i * 10f, 3.0f, 326f), new Color(0.98f, 0.86f, 0.50f), 0.4f);
        }

        /// <summary>A church to the west: the nave, and at its east end the bell tower with an open belfry at 13.9 m.</summary>
        static void BuildChurch(Transform env, GameObject buildingPrefab, Material stone)
        {
            var church = new GameObject("Church").transform;
            church.SetParent(env);
            var tower = new Vector3(BellTowerEye.x - 1.6f, 0f, BellTowerEye.z); // the eye stands at the east arch
            float floor = BellTowerEye.y - 1.7f;                                   // 13.9
            BuildingKit.Wrap(Building(buildingPrefab, church, "Nave", new Vector3(tower.x - 18f, 0f, tower.z), new Vector3(30f, 11f, 14f), GetMaterial("Debug_Pastel_Butter", new Color(0.95f, 0.88f, 0.66f))), new Vector3(tower.x - 18f, 0f, tower.z + 30f));
            Box(church, "Tower Shaft", tower + Vector3.up * (floor / 2f), new Vector3(4.6f, floor, 4.6f), stone);
            // The belfry: four corner piers, open arches all round, a bell, the roof above
            foreach (var x in new[] { -2f, 2f })
                foreach (var z in new[] { -2f, 2f })
                    Box(church, "Belfry Pier", tower + new Vector3(x, floor + 1.9f, z), new Vector3(0.6f, 3.8f, 0.6f), stone);
            Box(church, "Belfry Lintel", tower + Vector3.up * (floor + 4.0f), new Vector3(4.6f, 0.4f, 4.6f), stone);
            var bell = Box(church, "Bell", tower + new Vector3(-0.8f, floor + 3.1f, 0f), new Vector3(0.9f, 0.8f, 0.9f), GetMaterial("Embassy_Bronze", new Color(0.62f, 0.46f, 0.24f)), PrimitiveType.Sphere);
            Object.DestroyImmediate(bell.GetComponent<Collider>());
            var roof = Box(church, "Spire", tower + Vector3.up * (floor + 6.5f), new Vector3(3.6f, 5f, 3.6f), GetMaterial("Embassy_SpireRoof", new Color(0.78f, 0.42f, 0.30f)), PrimitiveType.Sphere);
            Object.DestroyImmediate(roof.GetComponent<Collider>());
            // What you see: the BellTower model (belfry floor at 13.9 m, open arches, the bell, a pyramid roof)
            foreach (Transform part in church)
                if (part.name != "Nave") ArtKit.HideKeepCollider(part.gameObject);
            ArtKit.Place("Later", "BellTower", church, tower, 0f, "Bell Tower (model)");
        }

        /// <summary>A block east of the embassy with a garden on its roof: planters, a pergola, you lie by the parapet.</summary>
        static void BuildRooftopGarden(Transform env, GameObject buildingPrefab, Material wall)
        {
            float roof = RooftopEye.y - 1.8f; // 20, with 0.1 m of decking on top
            var garden = new GameObject("Rooftop Garden").transform;
            garden.SetParent(env);
            var centre = new Vector3(RooftopEye.x + 14f, 0f, RooftopEye.z - 14f); // the eye at the roof's north-west corner
            // Wrapped in the kit without its parapet: the garden has its own low one where you lie
            BuildingKit.Wrap(Building(buildingPrefab, garden, "Garden Building", centre, new Vector3(34f, roof, 34f), wall), new Vector3(centre.x, 0f, centre.z + 40f), parapet: false);
            var deck = GetMaterial("Market_Wood", new Color(0.60f, 0.44f, 0.30f));
            var leaves = GetMaterial("Hotel_Hedge", new Color(0.36f, 0.55f, 0.34f));
            Box(garden, "Decking", new Vector3(centre.x, roof + 0.05f, centre.z), new Vector3(32f, 0.1f, 32f), deck);
            // A parapet on the north and west edges, low enough to shoot over lying down
            Box(garden, "Parapet North", new Vector3(centre.x, roof + 0.5f, centre.z + 17f), new Vector3(34f, 1f, 0.4f), wall);
            Box(garden, "Parapet West", new Vector3(centre.x - 17f, roof + 0.5f, centre.z), new Vector3(0.4f, 1f, 34f), wall);
            foreach (var p in new[] { new Vector3(8f, 0f, -6f), new Vector3(16f, 0f, -12f), new Vector3(4f, 0f, -16f) })
                Box(garden, "Planter", new Vector3(centre.x + p.x, roof + 0.4f, centre.z + p.z), new Vector3(3f, 0.8f, 1.2f), leaves);
            foreach (var x in new[] { 6f, 12f })
                foreach (var z in new[] { 2f, 8f })
                    Box(garden, "Pergola Post", new Vector3(centre.x + x, roof + 1.3f, centre.z + z), new Vector3(0.2f, 2.6f, 0.2f), deck);
            Box(garden, "Pergola Top", new Vector3(centre.x + 9f, roof + 2.65f, centre.z + 5f), new Vector3(7f, 0.15f, 7f), deck);
            // What you see: two RooftopGarden2 models (raised beds, a pergola with a vine, loungers, potted trees) over
            // the planters and the pergola, away from your corner; the decking and parapets stay
            foreach (Transform part in garden)
                if (part.name == "Planter" || part.name.StartsWith("Pergola")) ArtKit.HideKeepCollider(part.gameObject);
            ArtKit.Place("Later", "RooftopGarden2", garden, new Vector3(centre.x + 9f, roof + 0.1f, centre.z + 5f), 0f, "Garden (model)");
            ArtKit.Place("Later", "RooftopGarden2", garden, new Vector3(centre.x + 9f, roof + 0.1f, centre.z - 10f), 90f, "Garden 2 (model)");
            ArtKit.Place("Later", "RooftopGarden2", garden, new Vector3(centre.x - 4f, roof + 0.1f, centre.z - 9f), 180f, "Garden 3 (model)");
            ArtKit.Place("Later", "RooftopGarden2", garden, new Vector3(centre.x - 3f, roof + 0.1f, centre.z + 5f), 270f, "Garden 4 (model)");
        }

        /// <summary>A tower crane on a building site south of the embassy: you lie in the cab at the top of the mast.</summary>
        static void BuildCrane(Transform env)
        {
            var crane = new GameObject("Crane").transform;
            crane.SetParent(env);
            var yellow = GetMaterial("Harbor_Crane", new Color(0.95f, 0.70f, 0.20f));
            var steel = GetMaterial("Harbor_Steel", new Color(0.36f, 0.38f, 0.42f));
            float floor = CraneEye.y - 1.7f; // 36
            var mast = new Vector3(CraneEye.x, 0f, CraneEye.z - 2.8f);
            Box(crane, "Mast", mast + Vector3.up * (floor / 2f), new Vector3(2f, floor, 2f), yellow);
            Box(crane, "Cab Floor", new Vector3(CraneEye.x, floor - 0.1f, CraneEye.z - 0.8f), new Vector3(2.6f, 0.2f, 3.6f), steel);
            Box(crane, "Cab Back", new Vector3(CraneEye.x, floor + 1.5f, CraneEye.z - 2.5f), new Vector3(2.6f, 3f, 0.2f), steel);
            Box(crane, "Cab Roof", new Vector3(CraneEye.x, floor + 3.1f, CraneEye.z - 0.8f), new Vector3(2.6f, 0.2f, 3.6f), steel);
            Box(crane, "Jib", new Vector3(CraneEye.x + 25f, floor + 4f, mast.z), new Vector3(60f, 1.2f, 1.2f), yellow);
            Box(crane, "Counter Jib", new Vector3(CraneEye.x - 12f, floor + 4f, mast.z), new Vector3(18f, 1.2f, 1.2f), yellow);
            Box(crane, "Counterweight", new Vector3(CraneEye.x - 19f, floor + 2.8f, mast.z), new Vector3(3f, 2f, 2f), GetMaterial("Market_Concrete", new Color(0.70f, 0.70f, 0.68f)));
            // The building site at its foot: a half-built frame and a fence
            var concrete = GetMaterial("Market_Concrete", new Color(0.70f, 0.70f, 0.68f));
            Box(crane, "Site Slab", new Vector3(CraneEye.x + 20f, 3f, CraneEye.z - 18f), new Vector3(30f, 6f, 24f), concrete);
            Box(crane, "Site Fence", new Vector3(CraneEye.x + 10f, 1f, CraneEye.z + 14f), new Vector3(60f, 2f, 0.2f), steel);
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
            Point(prefab, parent, "Bell tower", 0, BellTowerEye, HandoverSpot);
            Point(prefab, parent, "Rooftop garden", 1, RooftopEye, HandoverSpot);
            Point(prefab, parent, "Crane", 2, CraneEye, HandoverSpot);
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

        static (NpcBrain dealer, NpcBrain buyer) BuildPeople(GameObject personPrefab, NpcExit gateExit, NpcExit garageExit)
        {
            var root = new GameObject("People");
            var routes = new GameObject("Routes").transform;
            routes.SetParent(root.transform);

            // The Dealer mingles on the north side of the lawn; at the handover he waits by the gazebo
            var dealerRoute = Route(routes, "Dealer Route",
                (new Vector3(-20f, 0f, 320f), 12f, false, Vector3.right),
                (new Vector3(-30f, 0f, 292f), 8f, false, Vector3.back),
                (new Vector3(10f, 0f, 330f), 10f, false, Vector3.back),
                (new Vector3(26f, 0f, 296f), 8f, false, Vector3.left));
            var dealer = Person(personPrefab, root.transform, "The Dealer (target)", dealerRoute);
            var dealerData = dealer.AddComponent<TargetData>();
            SetRef(dealerData, "profile", DealerProfile());
            SetRef(dealerData, "cover", Spot("Dealer Cover (by the garage drive)", new Vector3(46f, 0.02f, 327f)));
            SetRef(dealerData, "escapeExit", garageExit);

            // The Buyer came in by the gate with the case; she drifts between the tables
            var buyerRoute = Route(routes, "Buyer Route",
                (new Vector3(0f, 0f, 266f), 6f, false, Vector3.forward),
                (new Vector3(-16f, 0f, 296f), 10f, false, Vector3.right),
                (new Vector3(20f, 0f, 318f), 12f, false, Vector3.left),
                (new Vector3(32f, 0f, 276f), 6f, false, Vector3.forward));
            var buyer = Person(personPrefab, root.transform, "The Buyer (target)", buyerRoute);
            var buyerData = buyer.AddComponent<TargetData>();
            SetRef(buyerData, "profile", BuyerProfile());
            SetRef(buyerData, "cover", Spot("Buyer Cover (behind the guard booth)", new Vector3(-10.5f, 0.02f, 263f)));
            SetRef(buyerData, "escapeExit", gateExit);

            // The body double: the same tuxedo, his own loop of the garden, never at the gazebo
            var doubleRoute = Route(routes, "Body Double Route",
                (new Vector3(16f, 0f, 282f), 10f, false, Vector3.forward),
                (new Vector3(-26f, 0f, 326f), 8f, false, Vector3.back),
                (new Vector3(36f, 0f, 308f), 12f, false, Vector3.left),
                (new Vector3(-36f, 0f, 302f), 8f, false, Vector3.right));
            var bodyDouble = Person(personPrefab, root.transform, "Body Double (not him)", doubleRoute);
            bodyDouble.AddComponent<Decoy>();
            SetOutfit(bodyDouble.GetComponent<NpcAppearance>(), DealerProfile().Outfit);

            BuildGuests(personPrefab, root.transform);
            BuildGuards(personPrefab, root.transform, routes);
            return (dealer.GetComponent<NpcBrain>(), buyer.GetComponent<NpcBrain>());
        }

        static Transform Spot(string name, Vector3 position)
        {
            var spot = new GameObject(name).transform;
            spot.position = position;
            return spot;
        }

        /// <summary>Guests in evening wear: charcoal, black, green, gold and plum (no navy, no red, so the targets stand out).</summary>
        internal static void BuildGuests(GameObject personPrefab, Transform root)
        {
            var suits = new[]
            {
                new Color(0.22f, 0.22f, 0.24f), new Color(0.10f, 0.10f, 0.12f), new Color(0.20f, 0.42f, 0.34f),
                new Color(0.78f, 0.64f, 0.34f), new Color(0.42f, 0.26f, 0.44f), new Color(0.70f, 0.82f, 0.88f),
                new Color(0.86f, 0.80f, 0.68f)
            };
            var random = new System.Random(707);
            var spots = new List<Vector3>();
            foreach (var x in new[] { -38f, -24f, -10f, 10f, 24f, 38f })
                foreach (var z in new[] { 272f, 288f, 314f, 328f })
                    spots.Add(new Vector3(x, 0f, z));
            Crowd(personPrefab, root, "Guest", 20, spots, seed: 707, i => new Outfit
            {
                jacket = suits[random.Next(suits.Length)],
                trousers = new Color(0.14f, 0.14f, 0.17f),
                glasses = random.Next(4) == 0,
                tie = random.Next(3) == 0,
                tieColor = new Color(0.12f, 0.12f, 0.14f)
            });
            // Waiters in white jackets carry trays between the buffet and the tables
            var service = new List<Vector3> { new Vector3(-30f, 0f, 328f), new Vector3(-18f, 0f, 312f), new Vector3(22f, 0f, 320f), new Vector3(14f, 0f, 276f) };
            Crowd(personPrefab, root, "Waiter", 3, service, seed: 708, i => new Outfit
            {
                jacket = new Color(0.95f, 0.94f, 0.90f),
                trousers = new Color(0.10f, 0.10f, 0.12f),
                tie = true,
                tieColor = new Color(0.10f, 0.10f, 0.12f)
            });
        }

        /// <summary>Embassy security: one at the gate, one on the terrace looking out over the garden.</summary>
        static void BuildGuards(GameObject personPrefab, Transform root, Transform routes)
        {
            var gateRoute = Route(routes, "Gate Guard Route",
                (new Vector3(-6f, 0f, 264f), 14f, false, Vector3.back),
                (new Vector3(6f, 0f, 264f), 14f, false, Vector3.back));
            PlaceGuard(personPrefab, root, "Guard - Gate", gateRoute);

            var terraceRoute = Route(routes, "Terrace Guard Route",
                (new Vector3(-12f, 0f, 337f), 16f, false, Vector3.back),
                (new Vector3(12f, 0f, 337f), 16f, false, Vector3.back));
            PlaceGuard(personPrefab, root, "Guard - Terrace", terraceRoute);
        }

        static void PlaceGuard(GameObject personPrefab, Transform root, string name, WaypointRoute route)
        {
            var guard = Person(personPrefab, root, name, route);
            guard.AddComponent<Guard>();
            SetOutfit(guard.GetComponent<NpcAppearance>(), Guard.Uniform);
        }

        static TargetProfile DealerProfile() => LoadOrCreateTargetProfile("Target_Dealer", p =>
        {
            p.targetName = "The Dealer";
            p.description = "The Dealer: navy tuxedo, white shirt front. His body double wears the same; only the real one " +
                            "takes the silver briefcase at the gazebo, at about 2:00.";
            p.jacketColor = Navy;
            p.trousersColor = new Color(0.08f, 0.08f, 0.10f);
            p.wearsHat = false;
            p.tie = true;
            p.tieColor = ShirtFront;
            p.accessory = "";
            p.walkSpeed = 1.2f;
            p.escapeSpeed = 4.5f;
        });

        static TargetProfile BuyerProfile() => LoadOrCreateTargetProfile("Target_Buyer", p =>
        {
            p.targetName = "The Buyer";
            p.description = "The Buyer: red evening dress. Brings the silver briefcase and hands it over.";
            p.jacketColor = Red;
            p.trousersColor = Red;
            p.wearsHat = false;
            p.accessory = "Silver briefcase";
            p.walkSpeed = 1.1f;
            p.escapeSpeed = 4.0f;
        });

        // ---------- The handover, sound and mission ----------

        static void BuildHandover(NpcBrain dealer, NpcBrain buyer)
        {
            var handover = new GameObject("Handover").AddComponent<HandoverEvent>();
            var buyerSpot = new GameObject("Buyer Spot (gazebo)").transform;
            buyerSpot.SetParent(handover.transform);
            buyerSpot.SetPositionAndRotation(BuyerSpot + Vector3.up * 0.02f, Quaternion.LookRotation(DealerSpot - BuyerSpot)); // facing each other
            var dealerSpot = new GameObject("Dealer Spot (gazebo)").transform;
            dealerSpot.SetParent(handover.transform);
            dealerSpot.SetPositionAndRotation(DealerSpot + Vector3.up * 0.02f, Quaternion.LookRotation(BuyerSpot - DealerSpot));

            // The silver briefcase: no collider, so it never stops a bullet
            var briefcase = new GameObject("Silver Briefcase");
            briefcase.transform.SetParent(handover.transform);
            DressBriefcase(handover);

            SetRef(handover, "buyer", buyer);
            SetRef(handover, "dealer", dealer);
            SetRef(handover, "buyerSpot", buyerSpot);
            SetRef(handover, "dealerSpot", dealerSpot);
            SetRef(handover, "briefcase", briefcase.transform);
        }

        /// <summary>
        /// The real briefcase model (Models/People/Briefcase, silver, its origin the top of the handle) in place of
        /// the old grey box. The "Silver Briefcase" object stays (the tests find it and ask who holds it); only
        /// what draws it changes, and the handover holds it by the handle, just below the wrist.
        /// </summary>
        internal static void DressBriefcase(HandoverEvent handover)
        {
            var briefcase = handover.transform.Find("Silver Briefcase");
            if (briefcase == null) return;
            foreach (var c in briefcase.GetComponents<Component>())
                if (c is MeshRenderer || c is MeshFilter || c is Collider) Object.DestroyImmediate(c);
            for (int i = briefcase.childCount - 1; i >= 0; i--) Object.DestroyImmediate(briefcase.GetChild(i).gameObject);
            briefcase.localScale = Vector3.one;
            var model = ArtKit.PlaceLocal("People", "Briefcase", briefcase);
            model.name = "Briefcase (model)";
            ArtKit.Recolour(model, "Briefcase", new Color(0.82f, 0.84f, 0.88f), "Embassy");
            var so = new SerializedObject(handover);
            so.FindProperty("briefcase").objectReferenceValue = briefcase;
            so.FindProperty("inHand").vector3Value = new Vector3(0.02f, -0.08f, 0f);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Puts the briefcase model into every built scene that has a handover, without rebuilding them.</summary>
        [MenuItem("SniperGame/Setup/Briefcase Model In Built Scenes")]
        public static string DressBriefcasesEverywhere()
        {
            var log = new System.Text.StringBuilder();
            foreach (var entry in EditorBuildSettings.scenes)
            {
                var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(entry.path);
                var handovers = Object.FindObjectsByType<HandoverEvent>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (handovers.Length == 0) continue;
                foreach (var h in handovers) DressBriefcase(h);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
                log.AppendLine($"{scene.name}: {handovers.Length}");
            }
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
            return log.ToString();
        }

        internal static void GalaSounds()
        {
            var ambience = GameObject.Find("Town Sounds");
            var gala = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Sfx/ambience_gala.ogg");
            if (ambience == null || gala == null) return;
            ambience.name = "Gala Sounds";
            SetRef(ambience.GetComponent<SniperGame.Audio.AmbienceLoop>(), "clip", gala);
        }

        static void BuildMission()
        {
            var level = LoadOrCreateLevel("L07_EmbassyGala", l =>
            {
                l.title = "Embassy Gala";
                l.location = "A garden party at an embassy";
                l.timeOfDay = "Sunset";
                l.target = DealerProfile();
                l.secondTarget = BuyerProfile();
                l.briefing = "Mara: \"The Dealer brought a double tonight: same tuxedo, same walk. The real one takes the case " +
                             "from the woman in red at the gazebo. Drop one and the other runs, so choose who goes first.\"";
                l.windSpeed = 2f;        // 1–3 m/s
                l.windDirection = 200f;
                l.windGusts = 0.3f;
                l.longShotDistance = 300f;
                l.calmDownSeconds = 45f;
                l.focusTimerSeconds = 300f;
            });
            EnsureChallenges(level, new Challenge { kind = ChallengeKind.BothWithin, value = 5f }, new Challenge { kind = ChallengeKind.DecoyUntouched });

            var go = new GameObject("Mission");
            var mission = go.AddComponent<MissionManager>();
            var recorder = go.AddComponent<JournalRecorder>();
            go.AddComponent<PartnerFlight>(); // drop one and the other runs
            SetRef(mission, "level", level);
            SetRef(mission, "difficulty", LoadOrCreateDifficulty("Calm", 6f));
            SetRef(mission, "recorder", recorder);
            SetRef(mission, "dossier", Object.FindFirstObjectByType<DossierScreen>(FindObjectsInactive.Include));
            SetRef(mission, "journal", Object.FindFirstObjectByType<JournalScreen>(FindObjectsInactive.Include));
        }
    }
}
