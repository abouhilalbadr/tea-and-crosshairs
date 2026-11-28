using System.Collections.Generic;
using SniperGame.Combat;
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
    /// Builds Level 4, "Grand Hotel" (The Toast), as a greybox: an evening reception in the hotel's
    /// ground-floor hall, behind a wall of tall windows, with a garden terrace to the side. Victor Lane
    /// gives a toast at 2:30 (ToastEvent): he stands at the head table, his back to the windows, then the
    /// room applauds (a shot is half as noticeable). Two positions: an office tower across the park
    /// (sees the hall only through glass) and a billboard on a roof down the avenue (sees the terrace).
    /// He escapes by car from the front steps.
    /// Menu: SniperGame > Build Level 4 Grand Hotel. Keeps your edits to the level and target data.
    /// </summary>
    public static class Level4Builder
    {
        public const string ScenePath = "Assets/_Game/Scenes/L04_GrandHotel.unity";
        const string NavMeshPath = "Assets/_Game/Scenes/L04_GrandHotel_NavMesh.asset";

        // The hotel stands at x -30..30, z 300..335; its glass front faces south onto the forecourt and avenue
        const float Front = 300f;
        internal const float DoorX = 12f;                                          // the entrance (no glass)
        internal static readonly Vector3 ToastSpot = new Vector3(0f, 0f, 302.8f); // behind the head table, back to the windows
        internal static readonly Vector3 TerraceSpot = new Vector3(42f, 0f, 318f); // a breath of fresh air
        static readonly Vector3 CarExit = new Vector3(DoorX + 4f, 0.02f, 281f);         // the kerb by the waiting car
        static readonly Vector3 OfficeEye = new Vector3(-70f, 37.7f, 52f);
        static readonly Vector3 BillboardEye = new Vector3(261f, 17.7f, 318f);

        static readonly Color Cream = new Color(0.93f, 0.89f, 0.78f);
        static readonly Color TieBlue = new Color(0.20f, 0.35f, 0.70f);

        [MenuItem("SniperGame/Build Level 4 Grand Hotel", priority = 4)]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Everything below loads or creates assets, so it must come after NewScene
            WarmSun();
            Moods.ApplyFor("L04_GrandHotel"); // this place's time of day
            var buildingPrefab = LevelPrefabBuilder.BuildBuilding();
            var exitPrefab = LevelPrefabBuilder.BuildExit();
            var vantagePrefab = LevelPrefabBuilder.BuildVantage();
            var personPrefab = NpcPrefabBuilder.BuildPerson();

            var walkable = BuildCity(buildingPrefab, exitPrefab, out var carExit, out var cover);
            BakeNavMesh(walkable, NavMeshPath);
            BuildVantagePoints(vantagePrefab);
            var victor = BuildPeople(personPrefab, carExit, cover);

            new GameObject("Alert").AddComponent<AlertManager>();
            SpawnPlayer(endlessSpare: false);
            var dev = GameObject.Find("Dev Tools");
            SetBool(dev.AddComponent<DevAlertReadout>(), "visible", false); // F2 shows it
            BuildToast(victor);
            BuildMission();

            PeopleDresser.DressAll(DressCode.Formal);
            SoundScapes.ApplyFor("L04_GrandHotel"); // this place's echo and extra sounds
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SniperGame] Level 4 greybox built: {ScenePath}");
        }

        // ---------- The city ----------

        /// <summary>The hotel and the city around it (also used by the daily contract here). Returns the walkable grounds.</summary>
        internal static Transform BuildCity(GameObject buildingPrefab, GameObject exitPrefab, out NpcExit carExit, out Transform cover)
        {
            var paving = GetMaterial("Debug_Paving", new Color(0.78f, 0.74f, 0.66f));
            var road = GetMaterial("Hotel_Road", new Color(0.46f, 0.46f, 0.48f));
            var grass = GetMaterial("Debug_Ground", new Color(0.56f, 0.68f, 0.44f));
            var concrete = GetMaterial("Market_Concrete", new Color(0.70f, 0.70f, 0.68f));
            var pastels = new[]
            {
                GetMaterial("Debug_Pastel_Pink", new Color(0.92f, 0.76f, 0.74f)),
                GetMaterial("Debug_Pastel_Mint", new Color(0.74f, 0.86f, 0.78f)),
                GetMaterial("Debug_Pastel_Butter", new Color(0.95f, 0.88f, 0.66f)),
                GetMaterial("Debug_Pastel_Sky", new Color(0.74f, 0.82f, 0.90f))
            };

            var env = new GameObject("Environment").transform;
            Ground(env, "City Ground", new Vector3(60f, 0f, 220f), new Vector2(700f, 600f), paving);
            ArtKit.HideKeepCollider(Ground(env, "Park", new Vector3(-30f, 0.01f, 150f), new Vector2(200f, 170f), grass)); // the park's own lawn is drawn instead
            Ground(env, "Avenue", new Vector3(60f, 0.015f, 265f), new Vector2(700f, 18f), road);

            BuildOfficeTower(env, concrete);
            BuildBillboard(buildingPrefab, env, pastels[3]);
            BuildPark(env);

            // The rest of the city, dressed in the Town kit with its shop fronts on the street it faces: across the
            // avenue (south-east, out of the office tower's view) and behind the hotel (north), leaving the
            // billboard's line along z 305–330 clear
            for (int i = 0; i < 6; i++)
                BuildingKit.Wrap(Building(buildingPrefab, env, $"Avenue South {i + 1}", new Vector3(80f + i * 34f, 0f, 236f), new Vector3(28f, 12f + (i % 3) * 4f, 22f), pastels[i % pastels.Length]), new Vector3(80f + i * 34f, 0f, 265f));
            for (int i = 0; i < 8; i++)
                BuildingKit.Wrap(Building(buildingPrefab, env, $"Behind {i + 1}", new Vector3(-60f + i * 40f, 0f, 365f), new Vector3(34f, 14f + (i % 3) * 5f, 26f), pastels[(i + 1) % pastels.Length]), new Vector3(-60f + i * 40f, 0f, 340f));
            for (int i = 0; i < 4; i++)
                BuildingKit.Wrap(Building(buildingPrefab, env, $"Avenue North {i + 1}", new Vector3(80f + i * 40f, 0f, 345f), new Vector3(30f, 10f + (i % 2) * 4f, 14f), pastels[(i + 2) % pastels.Length]), new Vector3(80f + i * 40f, 0f, 380f));

            // Hotel Lane: a side street from the terrace to the billboard (the billboard looks straight down it),
            // with a row of shops on its south side
            Ground(env, "Hotel Lane", new Vector3(156f, 0.016f, 318f), new Vector2(208f, 10f), road);
            for (int i = 0; i < 6; i++)
                BuildingKit.Wrap(Building(buildingPrefab, env, $"Lane Shops {i + 1}", new Vector3(75f + i * 30f, 0f, 298f), new Vector3(24f, 8f + (i % 3) * 3f, 16f), pastels[(i + 3) % pastels.Length]), new Vector3(75f + i * 30f, 0f, 318f));
            for (int i = 0; i < 5; i++)
                BuildingKit.Wrap(Building(buildingPrefab, env, $"Lane North {i + 1}", new Vector3(70f + i * 38f, 0f, 331f), new Vector3(30f, 6f + (i % 2) * 3f, 8f), pastels[i % pastels.Length]), new Vector3(70f + i * 38f, 0f, 318f));

            BuildSurroundings(buildingPrefab, env, pastels, paving);

            // Everything people walk on, with what stands on it: the forecourt, the hall, the terrace, the pavement
            var walkable = new GameObject("Hotel Grounds (walkable)").transform;
            walkable.SetParent(env);
            Ground(walkable, "Forecourt", new Vector3(10f, 0.02f, 308f), new Vector2(110f, 56f), GetMaterial("Hotel_Forecourt", new Color(0.84f, 0.80f, 0.72f)));
            Ground(walkable, "Pavement", new Vector3(110f, 0.02f, 278f), new Vector2(280f, 8f), paving);

            BuildHotel(walkable, env);
            BuildTerrace(walkable);
            BuildCar(env);
            WindPropsBuilder.DressInModels(env); // the hotel's flag and the terrace lanterns

            var exitParent = new GameObject("Exits").transform;
            carExit = Exit(exitParent, "Car at the front steps", CarExit, exitPrefab);
            Exit(exitParent, "Avenue west", new Vector3(-40f, 0.02f, 285f), exitPrefab);
            Exit(exitParent, "Avenue east", new Vector3(240f, 0.02f, 278f), exitPrefab);
            Exit(exitParent, "Service door", new Vector3(47f, 0.02f, 333f), exitPrefab);

            // At the back of the hall: the windows don't reach that far, and the walls hide it from the billboard
            cover = new GameObject("Victor Cover (back of the hall)").transform;
            cover.position = new Vector3(-24f, 0.02f, 331f);
            return walkable;
        }

        /// <summary>
        /// Fills the empty city ground with more streets and Town-kit rows on every side (the park stays a park),
        /// and woods beyond the city out to the horizon. Each house is checked against the views from the office
        /// and the billboard to the hall, the terrace, the forecourt, the lane and the avenue (TownFill).
        /// </summary>
        static void BuildSurroundings(GameObject prefab, Transform env, Material[] pastels, Material paving)
        {
            var town = new GameObject("City (surroundings)").transform;
            town.SetParent(env);
            var taken = new[]
            {
                new Rect(-47f, 278f, 115f, 60f),    // the hotel, its forecourt and terrace
                new Rect(-300f, 255f, 720f, 20f),   // the avenue
                new Rect(64f, 223f, 200f, 26f),     // Avenue South
                new Rect(-80f, 350f, 340f, 30f),    // Behind
                new Rect(63f, 336f, 154f, 18f),     // Avenue North
                new Rect(61f, 288f, 193f, 20f),     // the lane shops
                new Rect(50f, 311f, 215f, 14f),     // Hotel Lane
                new Rect(53f, 325f, 166f, 12f),     // Lane North
                new Rect(258f, 298f, 32f, 40f),     // the billboard's building
                new Rect(-88f, 17f, 36f, 40f),      // the office tower
                new Rect(-132f, 63f, 204f, 174f)    // the park
            };
            var fill = new TownFill(prefab, town, pastels, new System.Random(404), new[] { OfficeEye, BillboardEye }, SightTargets(), taken);

            // South-east, behind Avenue South: rows facing streets every 52 m
            for (float s = 218f; s > -80f; s -= 52f)
            {
                fill.Row($"South-East Row {s:0} a", s - 13f, false, 78f, 400f, 14f, s);
                fill.Row($"South-East Row {s:0} b", s - 39f, false, 78f, 400f, 14f, s - 52f);
                TownFill.Paved(town, $"South-East Street {s:0}", new Vector3(239f, 0.01f, s), new Vector2(325f, 6f), paving);
            }
            // West of the park and the hotel: rows along streets running north
            foreach (var s in new[] { -135f, -187f, -239f })
            {
                fill.Row($"West Row {s:0} a", s - 13f, true, -75f, 515f, 14f, s);
                fill.Row($"West Row {s:0} b", s - 39f, true, -75f, 515f, 14f, s - 52f);
                TownFill.Paved(town, $"West Street {s:0}", new Vector3(s, 0.01f, 220f), new Vector2(6f, 600f), paving);
            }
            // Between the park's west edge and the hotel, north of the avenue
            fill.Row("Hotel West Row", -58f, true, 278f, 380f, 12f, -46f);
            fill.Row("Hotel West Row b", -84f, true, 278f, 380f, 12f, -97f);
            fill.Row("Hotel West Row c", -110f, true, 278f, 380f, 12f, -97f);
            // North, behind the hotel's back row
            foreach (var (z, s) in new[] { (395f, 383f), (421f, 434f), (447f, 434f), (473f, 486f), (499f, 486f) })
                fill.Row($"North Row {z:0}", z, false, -130f, 405f, 14f, s);
            foreach (var s in new[] { 383f, 434f, 486f })
                TownFill.Paved(town, $"North Street {s:0}", new Vector3(137f, 0.01f, s), new Vector2(540f, 6f), paving);
            // East of the billboard, behind you on its catwalk
            foreach (var (x, s) in new[] { (310f, 297f), (336f, 349f), (362f, 349f), (388f, 401f) })
                fill.Row($"East Row {x:0}", x, true, 280f, 380f, 14f, s);
            // South of the office tower
            foreach (var (z, s) in new[] { (2f, 15f), (-24f, -37f), (-50f, -37f) })
                fill.Row($"Tower South Row {z:0}", z, false, -130f, 72f, 14f, s);
            Debug.Log($"[SniperGame] Hotel city: {fill.Summary}");

            // Countryside beyond the city, and woods on it out to the horizon
            Ground(env, "Countryside", new Vector3(60f, -0.02f, 220f), new Vector2(1400f, 1300f), GetMaterial("Debug_Ground", new Color(0.56f, 0.68f, 0.44f)));
            var random = new System.Random(406);
            var city = new Rect(-300f, -90f, 720f, 620f);
            TownFill.Woods(env, random, "L04", "Woods (west)", new Rect(-640f, -430f, 340f, 1300f), 12f, 0.25f, city);
            TownFill.Woods(env, random, "L04", "Woods (east)", new Rect(420f, -430f, 340f, 1300f), 12f, 0.25f, city);
            TownFill.Woods(env, random, "L04", "Woods (north)", new Rect(-300f, 530f, 720f, 340f), 12f, 0.25f, city);
            TownFill.Woods(env, random, "L04", "Woods (south)", new Rect(-300f, -430f, 720f, 340f), 12f, 0.25f, city);
        }

        /// <summary>What the office and the billboard must still see: the hall, the terrace, the forecourt, the lane, the avenue.</summary>
        static List<Vector3> SightTargets()
        {
            var points = new List<Vector3>();
            foreach (var y in new[] { 0.9f, 1.7f })
            {
                for (float x = -28f; x <= 28f; x += 4f)
                    for (float z = 302f; z <= 332f; z += 5f) points.Add(new Vector3(x, y, z));     // the hall
                for (float x = 30f; x <= 50f; x += 5f)
                    for (float z = 302f; z <= 334f; z += 4f) points.Add(new Vector3(x, y, z));     // the terrace
                for (float x = -40f; x <= 60f; x += 10f)
                    for (float z = 282f; z <= 298f; z += 8f) points.Add(new Vector3(x, y, z));     // the forecourt
                for (float x = 55f; x <= 255f; x += 10f) points.Add(new Vector3(x, y, 318f));    // Hotel Lane
                for (float x = 18f; x <= 200f; x += 15f) points.Add(new Vector3(x, y, 271.5f));  // the getaway car's lane
            }
            return points;
        }

        /// <summary>The hotel: a ground-floor hall behind a wall of windows (one pane per bay), upper floors above.</summary>
        static void BuildHotel(Transform walkable, Transform env)
        {
            var stone = GetMaterial("Hotel_Stone", new Color(0.92f, 0.88f, 0.80f));
            var trim = GetMaterial("Hotel_Trim", new Color(0.62f, 0.50f, 0.38f));
            var glass = GetGlassMaterial("Hotel_Glass", new Color(0.70f, 0.84f, 0.92f, 0.22f));
            var carpet = GetMaterial("Hotel_Carpet", new Color(0.62f, 0.30f, 0.30f));
            var linen = GetMaterial("Hotel_Linen", new Color(0.97f, 0.96f, 0.93f));

            var hotel = new GameObject("Grand Hotel").transform;
            hotel.SetParent(walkable);
            Box(hotel, "Hall Carpet", new Vector3(0f, 0.025f, 317.5f), new Vector3(58f, 0.01f, 33f), carpet);
            Object.DestroyImmediate(hotel.Find("Hall Carpet").GetComponent<Collider>());

            // Walls: back, west, and east with the door out to the terrace (z 312–316)
            Box(hotel, "Back Wall", new Vector3(0f, 2.5f, 334.5f), new Vector3(60f, 5f, 1f), stone);
            Box(hotel, "West Wall", new Vector3(-29.5f, 2.5f, 317.5f), new Vector3(1f, 5f, 35f), stone);
            Box(hotel, "East Wall (front)", new Vector3(29.5f, 2.5f, 306f), new Vector3(1f, 5f, 12f), stone);
            Box(hotel, "East Wall (back)", new Vector3(29.5f, 2.5f, 325.5f), new Vector3(1f, 5f, 19f), stone);

            // The front: fifteen 4 m bays, each a tall pane between stone posts, except the entrance bay
            var front = new GameObject("Front Windows").transform;
            front.SetParent(hotel);
            for (int i = 0; i <= 15; i++)
                Box(front, "Post", new Vector3(-30f + i * 4f, 2.5f, Front), new Vector3(0.3f, 5f, 0.4f), stone);
            Box(front, "Lintel", new Vector3(0f, 4.75f, Front), new Vector3(60f, 0.5f, 0.45f), trim);
            for (int i = 0; i < 15; i++)
            {
                float x = -28f + i * 4f;
                if (Mathf.Approximately(x, DoorX)) continue; // the entrance
                Pane(front, $"Window {i + 1}", new Vector3(x, 2.25f, Front), new Vector3(3.7f, 4.5f, 0.06f), glass);
            }
            Box(hotel, "Entrance Canopy", new Vector3(DoorX, 4.4f, Front - 4f), new Vector3(6f, 0.25f, 8f), trim);

            // Upper floors (not walkable)
            var upper = Box(env, "Hotel Upper Floors", new Vector3(0f, 15.25f, 317.5f), new Vector3(60f, 20.5f, 35f), stone);
            upper.transform.SetParent(env);
            WindPropsBuilder.Flag(env, "Hotel Flag", new Vector3(0f, 25.5f, 330f), 6f, new Color(0.86f, 0.36f, 0.30f));

            // Inside: the head table at the front, round tables with white cloths
            Box(hotel, "Head Table", new Vector3(0f, 0.38f, 304.4f), new Vector3(8f, 0.76f, 1.1f), linen);
            var tables = new List<Vector3> { new Vector3(0f, 0f, 324f) };
            foreach (var x in new[] { -20f, -10f, 10f, 20f })
                foreach (var z in new[] { 313f, 324f })
                    tables.Add(new Vector3(x, 0f, z));
            foreach (var at in tables)
                Box(hotel, "Round Table", at + Vector3.up * 0.38f, new Vector3(1.8f, 0.38f, 1.8f), linen, PrimitiveType.Cylinder);

            // What you see: the HotelFacade model (turned to face the avenue) over the front, the upper floors and
            // the canopy. Its panes are named like the level's and ride under them, so they break with them; the
            // hall's walls stay as they are (inside, behind the glass). Tables are the RoundTable and HeadTable models.
            var art = new GameObject("Hotel Art").transform;
            art.SetParent(env);
            var facade = ArtKit.Place("Hotel", "HotelFacade", art, new Vector3(0f, 0f, Front), 180f);
            ArtKit.HideKeepCollider(upper);
            foreach (Transform part in front)
            {
                if (part.GetComponent<GlassPane>() == null) { ArtKit.HideKeepCollider(part.gameObject); continue; }
                ArtKit.StripRenderers(part.gameObject);
                var glassModel = facade.transform.Find(part.name);
                if (glassModel != null) glassModel.SetParent(part, true);
            }
            ArtKit.HideKeepCollider(hotel.Find("Entrance Canopy").gameObject);
            ArtKit.HideKeepCollider(hotel.Find("Head Table").gameObject);
            ArtKit.Place("Hotel", "HeadTable", art, new Vector3(0f, 0f, 304.4f));
            foreach (Transform t in hotel)
                if (t.name == "Round Table") ArtKit.HideKeepCollider(t.gameObject);
            foreach (var at in tables)
                ArtKit.Place("Hotel", "RoundTable", art, at, at.x * 13f + at.z);
        }

        /// <summary>A window pane: see-through, on the glass layer, breaks when shot (GlassPane).</summary>
        static void Pane(Transform parent, string name, Vector3 position, Vector3 scale, Material glass)
        {
            var pane = Box(parent, name, position, scale, glass);
            pane.layer = GlassPane.Layer;
            var renderer = pane.GetComponent<Renderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pane.AddComponent<GlassPane>();
        }

        /// <summary>The garden terrace on the hall's east side: planters along the edges, a pergola, a few chairs.</summary>
        static void BuildTerrace(Transform walkable)
        {
            var terrace = new GameObject("Garden Terrace").transform;
            terrace.SetParent(walkable);
            var deck = GetMaterial("Market_Wood", new Color(0.60f, 0.44f, 0.30f));
            var hedge = GetMaterial("Hotel_Hedge", new Color(0.36f, 0.55f, 0.34f));
            Box(terrace, "Deck", new Vector3(40f, 0.05f, 318f), new Vector3(20f, 0.1f, 34f), deck);
            Object.DestroyImmediate(terrace.Find("Deck").GetComponent<Collider>());
            Box(terrace, "Planter South", new Vector3(37f, 0.4f, 301.3f), new Vector3(14f, 0.8f, 0.8f), hedge);   // a gap at the corner to the forecourt
            Box(terrace, "Planter East (front)", new Vector3(50.3f, 0.4f, 309f), new Vector3(0.8f, 0.8f, 14f), hedge);
            Box(terrace, "Planter East (back)", new Vector3(50.3f, 0.4f, 327f), new Vector3(0.8f, 0.8f, 14f), hedge);
            Box(terrace, "Terrace Back Wall", new Vector3(40f, 1.5f, 334.5f), new Vector3(20f, 3f, 1f), GetMaterial("Hotel_Stone", new Color(0.92f, 0.88f, 0.80f)));
            foreach (var z in new[] { 306f, 324f })
                Box(terrace, "Bistro Table", new Vector3(36f, 0.38f, z), new Vector3(0.9f, 0.38f, 0.9f), GetMaterial("Hotel_Linen", new Color(0.97f, 0.96f, 0.93f)), PrimitiveType.Cylinder);
            // String lights across the terrace sway in the breeze
            for (int i = 0; i < 4; i++)
                WindPropsBuilder.Lantern(terrace, $"Terrace Light {i + 1}", new Vector3(34f + i * 4f, 3.2f, 318f), new Color(0.98f, 0.86f, 0.50f), 0.4f);

            // What you see: the models over the shapes (which keep their colliders): planters, bistro tables, the
            // string of lights the lanterns hang from, and the stone back wall stays as it is
            foreach (Transform part in terrace)
            {
                if (part.name.StartsWith("Planter")) ArtKit.HideKeepCollider(part.gameObject);
                if (part.name == "Bistro Table") ArtKit.HideKeepCollider(part.gameObject);
            }
            ArtKit.Place("Hotel", "TerracePlanter", terrace, new Vector3(37f, 0f, 301.3f));
            ArtKit.Place("Hotel", "TerracePlanter", terrace, new Vector3(50.3f, 0f, 309f), 90f);
            ArtKit.Place("Hotel", "TerracePlanter", terrace, new Vector3(50.3f, 0f, 327f), 90f);
            foreach (var z in new[] { 306f, 324f })
                ArtKit.Place("Hotel", "BistroTable", terrace, new Vector3(36f, 0f, z));
            ArtKit.Place("Hotel", "StringLights", terrace, new Vector3(40f, 0f, 318f));
        }

        /// <summary>The getaway car at the kerb by the front steps; it drives off east along the avenue.</summary>
        static void BuildCar(Transform env)
        {
            var car = new GameObject("Car (getaway)").transform;
            car.SetParent(env);
            car.position = new Vector3(DoorX + 6f, 0f, 271.5f); // in the near lane, by the kerb
            car.rotation = Quaternion.LookRotation(Vector3.right);
            var paint = GetMaterial("Hotel_Car", new Color(0.18f, 0.20f, 0.26f));
            var glass = GetMaterial("Harbor_Glass", new Color(0.62f, 0.78f, 0.86f));
            var tyre = GetMaterial("Hotel_Tyre", new Color(0.12f, 0.12f, 0.13f));
            Part(car, "Body", new Vector3(0f, 0.6f, 0f), new Vector3(1.9f, 0.7f, 4.6f), paint);
            Part(car, "Cabin", new Vector3(0f, 1.2f, -0.2f), new Vector3(1.7f, 0.55f, 2.4f), glass);
            foreach (var x in new[] { -0.9f, 0.9f })
                foreach (var z in new[] { -1.5f, 1.5f })
                    Part(car, "Wheel", new Vector3(x, 0.32f, z), new Vector3(0.3f, 0.64f, 0.64f), tyre);
            // What you see: the Kenney sedan in the car's dark paint, with a driver waiting; the boxes keep their colliders
            ArtKit.StripRenderers(car.gameObject);
            KenneyCar.Dress(car, "sedan", new Color(0.18f, 0.20f, 0.26f), 1.9f, 1.6f, 4.6f);
            PeopleDresser.SeatedFigure(car, new Vector3(-0.45f, -0.17f, 0.45f), 404);
            var getaway = car.gameObject.AddComponent<GetawayVehicle>();
            SetVector3(getaway, "awayDirection", Vector3.right);
            SetFloat(getaway, "topSpeed", 15f);
            SetFloat(getaway, "goneDistance", 260f);
            SetBool(getaway, "bob", false);
        }

        /// <summary>
        /// The office tower across the park: solid floors with one open office on the 10th floor, its window
        /// open onto the hotel. You lie on the office floor a step back from the opening.
        /// </summary>
        static void BuildOfficeTower(Transform env, Material concrete)
        {
            var tower = new GameObject("Office Tower").transform;
            tower.SetParent(env);
            var glassBlue = GetMaterial("Hotel_TowerGlass", new Color(0.50f, 0.62f, 0.72f));
            float floor = OfficeEye.y - 1.7f;  // 36
            Box(tower, "Floors Below", new Vector3(OfficeEye.x, floor / 2f, 37f), new Vector3(30f, floor, 34f), glassBlue);
            Box(tower, "Floors Above", new Vector3(OfficeEye.x, floor + 4f + 12f, 37f), new Vector3(30f, 24f, 34f), glassBlue);
            // The open office: back and side walls, open to the north
            Box(tower, "Office Back", new Vector3(OfficeEye.x, floor + 2f, 20.5f), new Vector3(30f, 4f, 1f), concrete);
            Box(tower, "Office West", new Vector3(OfficeEye.x - 14.5f, floor + 2f, 37f), new Vector3(1f, 4f, 34f), concrete);
            Box(tower, "Office East", new Vector3(OfficeEye.x + 14.5f, floor + 2f, 37f), new Vector3(1f, 4f, 34f), concrete);
            Box(tower, "Desk", new Vector3(OfficeEye.x + 3f, floor + 0.38f, OfficeEye.z - 3f), new Vector3(1.6f, 0.76f, 0.8f), GetMaterial("Market_Wood", new Color(0.60f, 0.44f, 0.30f)));

            // The north face of the office: tinted panels either side of one open window (6 m wide), with a sill
            float face = 53.8f;
            Box(tower, "Office Facade West", new Vector3((OfficeEye.x - 15f + OfficeEye.x - 3f) / 2f, floor + 2f, face), new Vector3(12f, 4f, 0.2f), glassBlue);
            Box(tower, "Office Facade East", new Vector3((OfficeEye.x + 3f + OfficeEye.x + 15f) / 2f, floor + 2f, face), new Vector3(12f, 4f, 0.2f), glassBlue);
            Box(tower, "Window Sill", new Vector3(OfficeEye.x, floor + 0.45f, face), new Vector3(6f, 0.9f, 0.3f), concrete);
            Box(tower, "Window Header", new Vector3(OfficeEye.x, floor + 3.7f, face), new Vector3(6f, 0.6f, 0.3f), concrete);

            // What you see on the 10th floor: the OfficeTowerFloor model (desks, walls, the open window), its floor at
            // the office floor; the shapes keep their colliders. The floors above and below stay tinted blocks.
            foreach (Transform part in tower)
                if (!part.name.StartsWith("Floors")) ArtKit.HideKeepCollider(part.gameObject);
            ArtKit.Place("Hotel", "OfficeTowerFloor", tower, new Vector3(OfficeEye.x, floor, 37f));

            // The floors below and above: a glass office curtain wall over each block (which keeps its collider)
            var footprint = new Rect(OfficeEye.x - 15f, 20f, 30f, 34f);
            CurtainWall(tower, "Floors Below", footprint, 0f, floor, lobby: true, roof: false);
            CurtainWall(tower, "Floors Above", footprint, floor + 4f, floor + 28f, lobby: false, roof: true);
        }

        /// <summary>
        /// Dresses one of the tower's blocks as glass offices: a glass band on every 4 m storey, a pale frame at
        /// each floor line, slim mullions every 3 m and corner columns; a taller glass lobby at the bottom, or a
        /// roof with a parapet and plant boxes at the top. Merged into one mesh (Generated/Buildings), and the
        /// block is no longer drawn, though it still blocks.
        /// </summary>
        static void CurtainWall(Transform tower, string blockName, Rect footprint, float from, float to, bool lobby, bool roof)
        {
            var glass = GetMaterial("Hotel_OfficeGlass", new Color(0.46f, 0.62f, 0.74f));
            glass.SetFloat("_Smoothness", 0.85f);
            var frame = GetMaterial("Hotel_OfficeFrame", new Color(0.90f, 0.88f, 0.84f));
            var mullion = GetMaterial("Hotel_OfficeMullion", new Color(0.32f, 0.36f, 0.42f));
            var temp = new GameObject(blockName + " (curtain wall)").transform;
            void Piece(Vector3 centre, Vector3 size, Material mat)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.transform.SetParent(temp, false);
                go.transform.position = centre;
                go.transform.localScale = size;
                go.GetComponent<Renderer>().sharedMaterial = mat;
            }

            var centre2 = footprint.center;
            float height = to - from;
            // The four faces: (outward normal, half the depth to the face, the face's length)
            foreach (var (normal, half, length) in new[]
            {
                (Vector3.forward, footprint.height / 2f, footprint.width), (Vector3.back, footprint.height / 2f, footprint.width),
                (Vector3.right, footprint.width / 2f, footprint.height), (Vector3.left, footprint.width / 2f, footprint.height)
            })
            {
                var along = Vector3.Cross(Vector3.up, normal);
                var faceCentre = new Vector3(centre2.x, 0f, centre2.y) + normal * half;
                Vector3 Across(float l, float h, float d) => new Vector3(Mathf.Abs(along.x) * l + Mathf.Abs(normal.x) * d, h, Mathf.Abs(along.z) * l + Mathf.Abs(normal.z) * d);

                // The glass skin, just outside the block
                Piece(faceCentre + normal * 0.05f + Vector3.up * (from + height / 2f), Across(length, height, 0.1f), glass);
                // A frame band at every floor line (a taller one over the lobby), and the top edge
                float first = lobby ? 6f : from;
                if (lobby) Piece(faceCentre + normal * 0.2f + Vector3.up * 6f, Across(length + 0.4f, 0.8f, 0.4f), frame);
                for (float y = lobby ? 10f : from; y <= to + 0.01f; y += 4f)
                    Piece(faceCentre + normal * 0.2f + Vector3.up * y, Across(length + 0.4f, 0.45f, 0.4f), frame);
                // Mullions every 3 m (heavier ones at the lobby)
                int count = Mathf.RoundToInt(length / 3f);
                for (int i = 1; i < count; i++)
                {
                    var at = faceCentre + along * (-length / 2f + i * length / count) + normal * 0.15f;
                    Piece(at + Vector3.up * (first + (to - first) / 2f), Across(0.18f, to - first, 0.25f), mullion);
                    if (lobby) Piece(at + Vector3.up * 3f, Across(0.5f, 6f, 0.5f), frame);
                }
            }
            // Corner columns
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f })
                    Piece(new Vector3(centre2.x + sx * footprint.width / 2f, from + height / 2f, centre2.y + sz * footprint.height / 2f), new Vector3(0.9f, height, 0.9f), frame);

            if (roof)
            {
                // A parapet, then a lift room and two plant boxes on the roof
                foreach (var (c, s) in new[]
                {
                    (new Vector3(centre2.x, to + 0.6f, footprint.yMax), new Vector3(footprint.width + 0.9f, 1.2f, 0.4f)),
                    (new Vector3(centre2.x, to + 0.6f, footprint.yMin), new Vector3(footprint.width + 0.9f, 1.2f, 0.4f)),
                    (new Vector3(footprint.xMax, to + 0.6f, centre2.y), new Vector3(0.4f, 1.2f, footprint.height + 0.9f)),
                    (new Vector3(footprint.xMin, to + 0.6f, centre2.y), new Vector3(0.4f, 1.2f, footprint.height + 0.9f))
                })
                    Piece(c, s, frame);
                Piece(new Vector3(centre2.x - 6f, to + 2f, centre2.y - 4f), new Vector3(8f, 4f, 6f), frame);
                Piece(new Vector3(centre2.x + 7f, to + 1.2f, centre2.y + 5f), new Vector3(5f, 2.4f, 4f), mullion);
                Piece(new Vector3(centre2.x + 7f, to + 1.2f, centre2.y - 6f), new Vector3(5f, 2.4f, 4f), mullion);
            }

            var merged = ArtKit.Merge(temp.gameObject, $"Assets/_Game/Generated/Buildings/L04_OfficeTower_{blockName.Replace(" ", "")}.asset", blockName + " (curtain wall)");
            merged.transform.SetParent(tower, true);
            Object.DestroyImmediate(temp.gameObject);
            ArtKit.HideKeepCollider(tower.Find(blockName).gameObject);
        }

        /// <summary>The billboard on a roof down the avenue: you lie on its catwalk, the sign at your back.</summary>
        static void BuildBillboard(GameObject buildingPrefab, Transform env, Material wall)
        {
            float roof = BillboardEye.y - 1.7f; // 16
            // No parapet: it would sit right in front of you when you lie on the catwalk
            BuildingKit.Wrap(Building(buildingPrefab, env, "Billboard Building", new Vector3(BillboardEye.x + 13f, 0f, BillboardEye.z), new Vector3(28f, roof, 36f), wall),
                new Vector3(BillboardEye.x - 20f, 0f, BillboardEye.z), parapet: false);
            var sign = new GameObject("Billboard").transform;
            sign.SetParent(env);
            var steel = GetMaterial("Harbor_Steel", new Color(0.36f, 0.38f, 0.42f));
            foreach (var z in new[] { -6f, 6f })
                Box(sign, "Post", new Vector3(BillboardEye.x + 3f, roof + 4f, BillboardEye.z + z), new Vector3(0.4f, 8f, 0.4f), steel);
            Box(sign, "Board", new Vector3(BillboardEye.x + 3.3f, roof + 5.5f, BillboardEye.z), new Vector3(0.3f, 5f, 15f), GetMaterial("Hotel_Billboard", new Color(0.96f, 0.80f, 0.36f)));
            Box(sign, "Picture", new Vector3(BillboardEye.x + 3.1f, roof + 5.5f, BillboardEye.z), new Vector3(0.1f, 3.6f, 9f), GetMaterial("Hotel_BillboardArt", new Color(0.30f, 0.55f, 0.75f)));
            Box(sign, "Catwalk", new Vector3(BillboardEye.x + 1.5f, roof + 0.1f, BillboardEye.z), new Vector3(3f, 0.2f, 15f), steel);
            // What you see: the Billboard model (the teacup-and-sun poster facing west, its catwalk where this one is)
            ArtKit.HideKeepCollider(sign.gameObject);
            ArtKit.Place("Hotel", "Billboard", sign, new Vector3(BillboardEye.x + 3f, roof, BillboardEye.z), -90f);
        }

        /// <summary>
        /// The park between the office tower and the avenue (ParkBuilder): gentle bumps, a pond with a natural bank,
        /// winding dirt paths, trees in clusters with bushes, grass and flowers. Nothing may stand in the office's
        /// view of the hotel or the billboard's.
        /// </summary>
        static void BuildPark(Transform env)
        {
            var targets = SightTargets();
            bool BlocksView(Bounds box)
            {
                foreach (var eye in new[] { OfficeEye, BillboardEye })
                    foreach (var target in targets)
                    {
                        Vector3 to = target - eye;
                        if (box.IntersectRay(new Ray(eye, to), out float d) && d < to.magnitude) return true;
                    }
                return false;
            }
            var paths = new[]
            {
                // From the tower's side, round the pond's east end, out to the avenue
                new[] { new Vector2(-55f, 66f), new Vector2(-40f, 100f), new Vector2(-8f, 125f), new Vector2(2f, 155f), new Vector2(-8f, 185f), new Vector2(-22f, 207f), new Vector2(-15f, 234f) },
                // From the west edge, south of the pond, joining it
                new[] { new Vector2(-129f, 118f), new Vector2(-95f, 126f), new Vector2(-65f, 129f), new Vector2(-38f, 121f), new Vector2(-8f, 125f) },
                // Out to the east edge
                new[] { new Vector2(2f, 155f), new Vector2(34f, 149f), new Vector2(69f, 160f) }
            };
            new ParkBuilder(new Rect(-130f, 65f, 200f, 170f), new Vector2(-30f, 160f), new Vector2(20f, 12f), paths, BlocksView, 404, "L04").Build(env);
        }

        static void Part(Transform parent, string name, Vector3 local, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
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
            Point(prefab, parent, "Office tower", 0, OfficeEye, ToastSpot);
            Point(prefab, parent, "Billboard", 1, BillboardEye, TerraceSpot);
        }

        static void Point(GameObject prefab, Transform parent, string name, int order, Vector3 eye, Vector3 lookAt)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = $"Vantage {order + 1} - {name}";
            Vector3 flat = lookAt - eye;
            flat.y = 0f;
            go.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(flat) * Quaternion.Euler(5f, 0f, 0f));
            var point = go.GetComponent<SniperGame.Player.VantagePoint>();
            SetString(point, "displayName", name);
            SetInt(point, "order", order);
        }

        // ---------- People ----------

        static NpcBrain BuildPeople(GameObject personPrefab, NpcExit carExit, Transform cover)
        {
            var root = new GameObject("People");
            var routes = new GameObject("Routes").transform;
            routes.SetParent(root.transform);

            // Victor mingles: a table on the west side, one on the east, out to the terrace for air, then a look out of the windows
            var victorRoute = Route(routes, "Victor Route",
                (new Vector3(-15f, 0f, 316f), 10f, false, Vector3.left),
                (new Vector3(15f, 0f, 327f), 10f, false, Vector3.right),
                (TerraceSpot, 20f, true, Vector3.back),                                 // fresh air on the terrace
                (new Vector3(20f, 0f, 303f), 6f, false, Vector3.back));                // looking out at the avenue
            var victor = Person(personPrefab, root.transform, "Victor Lane (target)", victorRoute);
            var data = victor.AddComponent<TargetData>();
            SetRef(data, "profile", VictorProfile());
            SetRef(data, "cover", cover);
            SetRef(data, "escapeExit", carExit);

            BuildGuests(personPrefab, root.transform);
            BuildGuards(personPrefab, root.transform, routes);
            return victor.GetComponent<NpcBrain>();
        }

        /// <summary>Guests in evening wear (dark suits and bright dresses, a few in cream to make you look twice) and passers-by.</summary>
        internal static void BuildGuests(GameObject personPrefab, Transform root, int hallGuests = 18)
        {
            var suits = new[]
            {
                new Color(0.16f, 0.18f, 0.24f), new Color(0.22f, 0.22f, 0.24f), new Color(0.12f, 0.12f, 0.14f),
                new Color(0.55f, 0.20f, 0.26f), new Color(0.20f, 0.45f, 0.38f), new Color(0.78f, 0.62f, 0.30f)
            };
            var random = new System.Random(404);
            Outfit Guest() => new Outfit
            {
                jacket = suits[random.Next(suits.Length)],
                trousers = new Color(0.14f, 0.14f, 0.17f),
                glasses = random.Next(4) == 0,
                tie = random.Next(3) == 0,
                tieColor = random.Next(2) == 0 ? new Color(0.55f, 0.18f, 0.20f) : new Color(0.12f, 0.12f, 0.14f)
            };
            var lookalikes = new[]
            {
                new Outfit { jacket = Cream, trousers = Cream, tie = true, tieColor = new Color(0.55f, 0.18f, 0.20f), glasses = true },  // cream suit, red tie
                new Outfit { jacket = new Color(0.82f, 0.74f, 0.58f), trousers = new Color(0.82f, 0.74f, 0.58f), tie = true, tieColor = TieBlue }, // beige suit, blue tie, no glasses
                new Outfit { jacket = Cream, trousers = new Color(0.20f, 0.20f, 0.24f), glasses = true }                                    // cream jacket, no tie
            };

            var hall = new List<Vector3>();
            foreach (var x in new[] { -24f, -15f, -5f, 5f, 15f, 24f })
                foreach (var z in new[] { 309f, 318f, 329f })
                    hall.Add(new Vector3(x, 0f, z));
            Crowd(personPrefab, root, "Guest", hallGuests, hall, seed: 404, i => i < lookalikes.Length ? lookalikes[i] : Guest());

            var terrace = new List<Vector3> { new Vector3(38f, 0f, 308f), new Vector3(46f, 0f, 312f), new Vector3(38f, 0f, 326f), new Vector3(45f, 0f, 330f), new Vector3(34f, 0f, 316f) };
            Crowd(personPrefab, root, "Terrace Guest", 4, terrace, seed: 405, i => Guest());

            var street = new List<Vector3> { new Vector3(-20f, 0f, 290f), new Vector3(30f, 0f, 292f), new Vector3(60f, 0f, 279f), new Vector3(110f, 0f, 278f), new Vector3(0f, 0f, 280f) };
            Crowd(personPrefab, root, "Passer-by", 5, street, seed: 406);
        }

        /// <summary>Hotel security: one at the front steps, one walking the avenue towards the billboard (mind the glint).</summary>
        static void BuildGuards(GameObject personPrefab, Transform root, Transform routes)
        {
            var doorRoute = Route(routes, "Door Guard Route",
                (new Vector3(DoorX - 4f, 0f, 294f), 12f, false, Vector3.back),
                (new Vector3(DoorX + 8f, 0f, 294f), 12f, false, Vector3.back));
            PlaceGuard(personPrefab, root, "Guard - Front Steps", doorRoute);

            var avenueRoute = Route(routes, "Avenue Guard Route",
                (new Vector3(120f, 0f, 278f), 8f, false, Vector3.back),
                (new Vector3(200f, 0f, 278f), 10f, false, Vector3.right),               // looking up the avenue, towards the billboard
                (new Vector3(160f, 0f, 278f), 0f, false, Vector3.left));
            PlaceGuard(personPrefab, root, "Guard - Avenue", avenueRoute);
        }

        static void PlaceGuard(GameObject personPrefab, Transform root, string name, WaypointRoute route)
        {
            var guard = Person(personPrefab, root, name, route);
            guard.AddComponent<Guard>();
            SetOutfit(guard.GetComponent<NpcAppearance>(), Guard.Uniform);
        }

        static TargetProfile VictorProfile() => LoadOrCreateTargetProfile("Target_VictorLane", p =>
        {
            p.targetName = "Victor Lane";
            p.description = "Cream suit, blue tie, glasses. Gives the toast at 2:30, standing at the head table " +
                            "with his back to the windows; slips out to the terrace for some air now and then.";
            p.jacketColor = Cream;
            p.trousersColor = Cream;
            p.wearsHat = false;
            p.glasses = true;
            p.tie = true;
            p.tieColor = TieBlue;
            p.accessory = "Champagne glass";
        });

        // ---------- The toast and the mission ----------

        static void BuildToast(NpcBrain victor)
        {
            var spot = new GameObject("Toast Spot (head table)").transform;
            spot.SetPositionAndRotation(ToastSpot + Vector3.up * 0.02f, Quaternion.LookRotation(Vector3.forward)); // facing the room
            var toast = new GameObject("Toast").AddComponent<ToastEvent>();
            SetRef(toast, "speaker", victor);
            SetRef(toast, "toastSpot", spot);
        }

        static void BuildMission()
        {
            var level = LoadOrCreateLevel("L04_GrandHotel", l =>
            {
                l.title = "Grand Hotel";
                l.location = "An evening reception at the Grand Hotel";
                l.timeOfDay = "Evening";
                l.target = VictorProfile();
                l.briefing = "Mara: \"Lane raises a glass at half past. When the room applauds, nobody hears much else. " +
                             "The windows will spoil a first shot, so either wait for the terrace or make the second one count.\"";
                l.windSpeed = 1.5f;
                l.windDirection = 60f;
                l.windGusts = 0.3f;
                l.longShotDistance = 250f;
                l.calmDownSeconds = 45f;
                l.focusTimerSeconds = 360f;
            });
            EnsureChallenges(level, new Challenge { kind = ChallengeKind.ShotDuringApplause }, new Challenge { kind = ChallengeKind.NoGlassBroken });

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
