using System.Collections.Generic;
using SniperGame.DevTools;
using SniperGame.Mission;
using SniperGame.NPC;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SniperGame.Editor.EditorAssetUtil;
using static SniperGame.Editor.GreyboxKit;

namespace SniperGame.Editor
{
    /// <summary>
    /// Builds the daily contract scenes for the story locations: Market Square, Harbor Docks, the Grand
    /// Hotel, the Mountain Pass, the Rain District, the Embassy Gala and the Dam. Each is the story level's
    /// place (same vantage points, light and weather) with its everyday crowd and five regulars who each stop
    /// somewhere for about 18 s; each day DailyContract makes one of them the target. No story target, no
    /// guards, no convoy or helicopter, no challenges: dailies are the relaxed part of the day.
    /// A location joins the daily pool once its chapter is finished (DailyLocations).
    /// Menu: SniperGame > Build Daily Locations.
    /// </summary>
    public static class DailyPoolBuilder
    {
        const float StopSeconds = 18f;

        [MenuItem("SniperGame/Build Daily Locations", priority = 5)]
        public static void BuildAll()
        {
            BuildMarket();
            BuildHarbor();
            BuildHotel();
            BuildMountain();
            BuildRain();
            BuildGala();
            BuildDam();
        }

        delegate Transform Place(GameObject building, GameObject exit, out NpcExit escape, out Transform cover);

        /// <summary>
        /// The steps every daily scene shares; <paramref name="people"/> adds the crowd and returns the regulars.
        /// <paramref name="look"/> sets the light (the warm sun unless given).
        /// </summary>
        static void Build(string scene, Place place, System.Action<GameObject> vantages,
            System.Func<GameObject, Transform, Transform, (NpcBrain, string)[]> people, System.Action sounds,
            System.Action<LevelDefinition> fill, DressCode dress = DressCode.Everyday, System.Action look = null)
        {
            var newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Everything below loads or creates assets, so it must come after NewScene
            if (look != null) look();
            else WarmSun();
            Moods.ApplyFor(scene); // the place's time of day, as in its level
            var buildingPrefab = LevelPrefabBuilder.BuildBuilding();
            var exitPrefab = LevelPrefabBuilder.BuildExit();
            var vantagePrefab = LevelPrefabBuilder.BuildVantage();
            var personPrefab = NpcPrefabBuilder.BuildPerson();

            var walkable = place(buildingPrefab, exitPrefab, out var escape, out var cover);
            BakeNavMesh(walkable, $"Assets/_Game/Scenes/{scene}_NavMesh.asset");
            vantages(vantagePrefab);

            var root = new GameObject("People").transform;
            var routes = new GameObject("Routes").transform;
            routes.SetParent(root);
            var regulars = people(personPrefab, root, routes);

            new GameObject("Alert").AddComponent<AlertManager>();
            SpawnPlayer(endlessSpare: false);
            var dev = GameObject.Find("Dev Tools");
            SetBool(dev.AddComponent<DevAlertReadout>(), "visible", false); // F2 shows it
            sounds?.Invoke();
            DailyStreetBuilder.BuildDailyMission(regulars, cover, escape, scene, fill);

            PeopleDresser.DressAll(dress);
            string path = $"Assets/_Game/Scenes/{scene}.unity";
            SoundScapes.ApplyFor(scene); // this place's echo and extra sounds
            EditorSceneManager.SaveScene(newScene, path);
            AddSceneToBuildSettings(path);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SniperGame] Daily location built: {path}");
        }

        /// <summary>A regular: a looping route with one still moment (marked by <paramref name="stillAt"/>, the point's index).</summary>
        static NpcBrain Regular(GameObject prefab, Transform root, Transform routes, string name, int stillAt, Vector3 stillFacing, params Vector3[] points)
        {
            var route = new (Vector3, float, bool, Vector3)[points.Length];
            for (int i = 0; i < points.Length; i++)
                route[i] = (points[i], i == stillAt ? StopSeconds : 0f, i == stillAt, i == stillAt ? stillFacing : Vector3.forward);
            return Person(prefab, root, $"Regular - {name}", Route(routes, $"{name} Route", route)).GetComponent<NpcBrain>();
        }

        // ---------- Market Square ----------

        static void BuildMarket()
        {
            Build("Daily_Market",
                (GameObject b, GameObject e, out NpcExit escape, out Transform cover) =>
                {
                    var square = Level2Builder.BuildTown(b, e, out var exits, out cover);
                    escape = exits[0]; // the metro
                    return square;
                },
                Level2Builder.BuildVantagePoints,
                (prefab, root, routes) =>
                {
                    Level2Builder.BuildShoppers(prefab, root, 18);
                    var stall = new Vector3(0f, 0f, 193.4f); // in front of the stall row
                    return new[]
                    {
                        (Regular(prefab, root, routes, "Fountain", 1, Vector3.forward,
                            new Vector3(-20f, 0f, 230f), Level2Builder.TeoWaitSpot, new Vector3(20f, 0f, 222f), new Vector3(-10f, 0f, 240f)), "the fountain"),
                        (Regular(prefab, root, routes, "Fruit stall", 1, Vector3.back,
                            new Vector3(-25f, 0f, 215f), Level2Builder.FruitStall + new Vector3(0f, 0f, 3.2f), new Vector3(-5f, 0f, 230f), new Vector3(-28f, 0f, 236f)), "the fruit stall"),
                        (Regular(prefab, root, routes, "Red stall", 1, Vector3.back,
                            new Vector3(-30f, 0f, 225f), stall + new Vector3(-26f, 0f, 0f), new Vector3(-18f, 0f, 205f), new Vector3(-31f, 0f, 240f)), "the red stall at the end of the row"),
                        (Regular(prefab, root, routes, "Soup stall", 1, Vector3.back,
                            new Vector3(25f, 0f, 210f), stall + new Vector3(10f, 0f, 0f), new Vector3(0f, 0f, 225f), new Vector3(18f, 0f, 240f)), "the soup stall"),
                        (Regular(prefab, root, routes, "Metro steps", 1, Vector3.forward,
                            new Vector3(5f, 0f, 200f), Level2Builder.MetroSpot + new Vector3(-4f, 0f, -4f), new Vector3(15f, 0f, 215f), new Vector3(-5f, 0f, 236f)), "the metro steps")
                    };
                },
                Level2Builder.MarketSounds,
                l =>
                {
                    l.location = "Market Square";
                    l.timeOfDay = "Morning";
                    l.briefing = "Mara: \"Someone new at the market today. Plenty of shoppers about, so match the dossier carefully " +
                                 "and wait for them to stop.\"";
                    l.windSpeed = 1.5f;
                    l.windDirection = 70f;
                    l.windGusts = 0.35f;
                });
        }

        // ---------- Harbor Docks ----------

        static void BuildHarbor()
        {
            Build("Daily_Harbor",
                (GameObject b, GameObject e, out NpcExit escape, out Transform cover) => Level3Builder.BuildDocks(b, e, out escape, out cover),
                Level3Builder.BuildVantagePoints,
                (prefab, root, routes) =>
                {
                    Level3Builder.BuildWorkers(prefab, root, 12);
                    return new[]
                    {
                        (Regular(prefab, root, routes, "Crates", 1, Vector3.forward,
                            new Vector3(0f, 0f, 415f), Level3Builder.BrandtStillSpot, new Vector3(55f, 0f, 450f), new Vector3(10f, 0f, 455f)), "the crates by the ship"),
                        (Regular(prefab, root, routes, "Office door", 1, Vector3.back,
                            new Vector3(-55f, 0f, 430f), Level3Builder.Office + new Vector3(0f, 0f, 4f), new Vector3(-10f, 0f, 425f), new Vector3(-45f, 0f, 455f)), "the office door"),
                        (Regular(prefab, root, routes, "Gangway", 1, Vector3.forward,
                            new Vector3(-20f, 0f, 430f), new Vector3(-5f, 0f, 459f), new Vector3(20f, 0f, 445f), new Vector3(-40f, 0f, 445f)), "the gangway"),
                        (Regular(prefab, root, routes, "Bollards", 1, Vector3.forward,
                            new Vector3(45f, 0f, 430f), new Vector3(62.5f, 0f, 461f), new Vector3(80f, 0f, 445f), new Vector3(40f, 0f, 455f)), "the bollards at the quay edge"),
                        (Regular(prefab, root, routes, "Crane", 1, Vector3.right,
                            new Vector3(250f, 0f, 440f), new Vector3(300f, 0f, 450f), new Vector3(280f, 0f, 425f), new Vector3(220f, 0f, 450f)), "the foot of the crane")
                    };
                },
                Level3Builder.HarborSounds,
                l =>
                {
                    l.location = "Harbor Docks";
                    l.timeOfDay = "Bright afternoon, a sea breeze";
                    l.briefing = "Mara: \"A new name on the docks today. The sea wind gusts, so watch the flags, " +
                                 "and wait for them to stop.\"";
                    l.windSpeed = 5.5f;
                    l.windDirection = 130f;
                    l.windGusts = 0.35f;
                    l.longShotDistance = 400f;
                },
                DressCode.Work);
        }

        // ---------- The Grand Hotel ----------

        static void BuildHotel()
        {
            Build("Daily_Hotel",
                (GameObject b, GameObject e, out NpcExit escape, out Transform cover) => Level4Builder.BuildCity(b, e, out escape, out cover),
                Level4Builder.BuildVantagePoints,
                (prefab, root, routes) =>
                {
                    Level4Builder.BuildGuests(prefab, root, 12);
                    float door = Level4Builder.DoorX;
                    return new[]
                    {
                        (Regular(prefab, root, routes, "Terrace", 1, Vector3.back,
                            new Vector3(15f, 0f, 320f), Level4Builder.TerraceSpot, new Vector3(46f, 0f, 328f), new Vector3(20f, 0f, 310f)), "the terrace"),
                        (Regular(prefab, root, routes, "Front steps", 1, Vector3.back,
                            new Vector3(-10f, 0f, 288f), new Vector3(door - 4f, 0f, 293f), new Vector3(30f, 0f, 290f), new Vector3(door, 0f, 306f)), "the front steps"),
                        (Regular(prefab, root, routes, "Head table", 1, Vector3.forward,
                            new Vector3(-15f, 0f, 316f), Level4Builder.ToastSpot, new Vector3(10f, 0f, 320f), new Vector3(-20f, 0f, 328f)), "the head table (behind the windows)"),
                        (Regular(prefab, root, routes, "Windows", 1, Vector3.back,
                            new Vector3(15f, 0f, 327f), new Vector3(20f, 0f, 303f), new Vector3(5f, 0f, 318f), new Vector3(25f, 0f, 318f)), "the tall windows"),
                        (Regular(prefab, root, routes, "Lane corner", 1, Vector3.left,
                            new Vector3(45f, 0f, 312f), new Vector3(58f, 0f, 318f), new Vector3(60f, 0f, 295f), new Vector3(30f, 0f, 290f)), "the corner of Hotel Lane")
                    };
                },
                null,
                l =>
                {
                    l.location = "The Grand Hotel";
                    l.timeOfDay = "Evening";
                    l.briefing = "Mara: \"Someone new at the Grand Hotel tonight. Mind the windows: they'll spoil a first shot.\"";
                    l.windSpeed = 1.5f;
                    l.windDirection = 60f;
                    l.windGusts = 0.3f;
                },
                DressCode.Formal);
        }

        // ---------- Mountain Pass ----------

        /// <summary>The checkpoint shoulder without the convoy: hikers stretching their legs, the two police officers.</summary>
        static void BuildMountain()
        {
            Transform env = null;
            float y = Level5Builder.RoadY(Level5Builder.Row3);
            Build("Daily_Mountain",
                (GameObject b, GameObject e, out NpcExit escape, out Transform cover) =>
                {
                    env = new GameObject("Environment").transform;
                    Level5Builder.BuildValley(env);
                    var shoulder = Level5Builder.BuildMountain(env, e, out escape);
                    Level5Builder.BuildRoad(env); // just the road: no convoy on a daily
                    cover = new GameObject("Cover (by the booth)").transform;
                    cover.position = new Vector3(-15f, y + 0.02f, 364f);
                    return shoulder;
                },
                prefab => Level5Builder.BuildVantagePoints(env, prefab),
                (prefab, root, routes) =>
                {
                    Level5Builder.BuildPolice(prefab);
                    var spots = new List<Vector3>();
                    foreach (var x in new[] { -38f, -25f, -12f, 12f, 25f, 38f })
                        spots.Add(new Vector3(x, y, x < 0 ? 355f : 361f));
                    Crowd(prefab, root, "Hiker", 6, spots, seed: 505);
                    return new[]
                    {
                        (Regular(prefab, root, routes, "Booth", 1, Vector3.forward,
                            new Vector3(-30f, y, 357f), new Vector3(-4f, y, 362.6f), new Vector3(20f, y, 356f), new Vector3(-10f, y, 354f)), "the police booth"),
                        (Regular(prefab, root, routes, "Barrier", 1, Vector3.left,
                            new Vector3(30f, y, 357f), new Vector3(8.5f, y, 362.5f), new Vector3(-15f, y, 356f), new Vector3(25f, y, 355f)), "the barrier"),
                        (Regular(prefab, root, routes, "West view", 1, Vector3.back,
                            new Vector3(-10f, y, 358f), new Vector3(-36f, y, 353f), new Vector3(-20f, y, 362f), new Vector3(0f, y, 355f)), "the west end, looking over the valley"),
                        (Regular(prefab, root, routes, "East end", 1, Vector3.right,
                            new Vector3(5f, y, 356f), new Vector3(39f, y, 357f), new Vector3(20f, y, 362f), new Vector3(-5f, y, 360f)), "the east end of the shoulder"),
                        (Regular(prefab, root, routes, "Lay-by", 1, Vector3.back,
                            new Vector3(35f, y, 361f), new Vector3(18f, y, 353.5f), new Vector3(-25f, y, 357f), new Vector3(10f, y, 362f)), "the lay-by edge")
                    };
                },
                Level5Builder.MountainSounds,
                l =>
                {
                    l.location = "Mountain Pass";
                    l.timeOfDay = "Clear afternoon";
                    l.briefing = "Mara: \"A new name up at the checkpoint today, no convoy. The valley wind crosses your shot, " +
                                 "so read the flags and wait for them to stop.\"";
                    l.windSpeed = 3f;
                    l.windDirection = 270f;
                    l.windGusts = 0.33f;
                    l.longShotDistance = 450f;
                });
        }

        // ---------- Rain District ----------

        /// <summary>The neon street at night, in the rain and the storm, with its umbrellas (none of them yellow).</summary>
        static void BuildRain()
        {
            Light lightning = null;
            GameObject buildings = null;
            Build("Daily_Rain",
                (GameObject b, GameObject e, out NpcExit escape, out Transform cover) =>
                {
                    buildings = b;
                    return Level6Builder.BuildDistrict(b, e, out escape, out cover);
                },
                prefab => Level6Builder.BuildVantagePoints(buildings, prefab),
                (prefab, root, routes) =>
                {
                    Level6Builder.BuildPedestrians(prefab, root, 14);
                    return new[]
                    {
                        (Regular(prefab, root, routes, "Cafe", 1, Vector3.back,
                            new Vector3(-40f, 0f, 157.5f), Level6Builder.CafeSpot, new Vector3(40f, 0f, 157.5f), new Vector3(40f, 0f, 143f)), "the café awning"),
                        (Regular(prefab, root, routes, "Bus stop", 1, Vector3.forward,
                            new Vector3(60f, 0f, 143f), new Vector3(-30f, 0f, 142.6f), new Vector3(-70f, 0f, 157.5f), new Vector3(10f, 0f, 157.5f)), "the bus stop by the canal"),
                        (Regular(prefab, root, routes, "Alley", 1, Vector3.forward,
                            new Vector3(-20f, 0f, 157.5f), new Vector3(25f, 0f, 158.5f), new Vector3(70f, 0f, 157.6f), new Vector3(70f, 0f, 143f)), "the mouth of the alley"),
                        (Regular(prefab, root, routes, "Canal", 1, Vector3.back,
                            new Vector3(-90f, 0f, 143f), new Vector3(-60f, 0f, 141.6f), new Vector3(-20f, 0f, 143f), new Vector3(-50f, 0f, 157.6f)), "the canal wall"),
                        (Regular(prefab, root, routes, "Neon corner", 1, Vector3.back,
                            new Vector3(-60f, 0f, 157.6f), new Vector3(-90f, 0f, 157.8f), new Vector3(-80f, 0f, 143f), new Vector3(-40f, 0f, 143f)), "the neon corner")
                    };
                },
                () =>
                {
                    NightKitBuilder.Rain();
                    NightKitBuilder.Storm(lightning, AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Sfx/thunder.ogg"));
                    Level6Builder.RainSounds();
                },
                l =>
                {
                    l.location = "Rain District";
                    l.timeOfDay = "Night, in the rain";
                    l.briefing = "Mara: \"Someone new on the canal street tonight. Umbrellas everywhere, so take your time; " +
                                 "the thunder hides a shot.\"";
                    l.windSpeed = 3.5f;
                    l.windDirection = 90f;
                    l.windGusts = 0.4f;
                    l.longShotDistance = 200f;
                },
                look: () => lightning = LookBuilder.ApplyNight());
        }

        // ---------- Embassy Gala ----------

        /// <summary>The embassy garden party at golden hour: guests and waiters, no guards, no handover.</summary>
        static void BuildGala()
        {
            Build("Daily_Gala",
                (GameObject b, GameObject e, out NpcExit escape, out Transform cover) =>
                {
                    var garden = Level7Builder.BuildCity(b, e, out escape, out _); // out by the gate
                    cover = new GameObject("Cover (by the garage drive)").transform;
                    cover.position = new Vector3(46f, 0.02f, 327f);
                    return garden;
                },
                Level7Builder.BuildVantagePoints,
                (prefab, root, routes) =>
                {
                    Level7Builder.BuildGuests(prefab, root);
                    return new[]
                    {
                        (Regular(prefab, root, routes, "Gazebo", 1, Vector3.forward,
                            new Vector3(-20f, 0f, 290f), Level7Builder.HandoverSpot, new Vector3(20f, 0f, 290f), new Vector3(0f, 0f, 280f)), "the gazebo"),
                        (Regular(prefab, root, routes, "Gate", 1, Vector3.forward,
                            new Vector3(-16f, 0f, 282f), new Vector3(0f, 0f, 266f), new Vector3(16f, 0f, 282f), new Vector3(0f, 0f, 292f)), "the garden gate"),
                        (Regular(prefab, root, routes, "Buffet", 1, Vector3.back,
                            new Vector3(-36f, 0f, 302f), new Vector3(-26f, 0f, 326f), new Vector3(-10f, 0f, 330f), new Vector3(-16f, 0f, 296f)), "the buffet"),
                        (Regular(prefab, root, routes, "South lawn", 1, Vector3.forward,
                            new Vector3(20f, 0f, 318f), new Vector3(32f, 0f, 276f), new Vector3(10f, 0f, 282f), new Vector3(36f, 0f, 300f)), "the south lawn"),
                        (Regular(prefab, root, routes, "North lawn", 1, Vector3.left,
                            new Vector3(-20f, 0f, 320f), new Vector3(20f, 0f, 318f), new Vector3(30f, 0f, 296f), new Vector3(0f, 0f, 330f)), "the north lawn")
                    };
                },
                Level7Builder.GalaSounds,
                l =>
                {
                    l.location = "Embassy Gala";
                    l.timeOfDay = "Sunset";
                    l.briefing = "Mara: \"A garden party at the embassy again, and a new name on the guest list. " +
                                 "Everyone's dressed alike, so go by the dossier.\"";
                    l.windSpeed = 2f;
                    l.windDirection = 200f;
                    l.windGusts = 0.3f;
                    l.longShotDistance = 300f;
                },
                DressCode.Formal);
        }

        // ---------- The Dam ----------

        /// <summary>The dam crest with walkers and dam workers, its two winds and the clear mountain air; no helicopter.</summary>
        static void BuildDam()
        {
            float crest = Level8Builder.Crest;
            Build("Daily_Dam",
                (GameObject b, GameObject e, out NpcExit escape, out Transform cover) =>
                {
                    var dam = Level8Builder.BuildValley(b, e, out _, out cover);
                    escape = GameObject.Find("Exit - Control building door").GetComponent<NpcExit>(); // no helicopter today
                    Level8Builder.BuildWindAreas();
                    return dam;
                },
                Level8Builder.BuildVantagePoints,
                (prefab, root, routes) =>
                {
                    var crestSpots = new List<Vector3>();
                    for (float x = -150f; x <= 150f; x += 30f) crestSpots.Add(new Vector3(x, crest, x % 60f == 0f ? -1f : 1f));
                    Crowd(prefab, root, "Walker", 8, crestSpots, seed: 818);
                    var workerSpots = new List<Vector3> { new Vector3(-185f, crest, -6f), new Vector3(-165f, crest, 1f), new Vector3(-205f, crest, -4f), new Vector3(-150f, crest, -1f) };
                    Crowd(prefab, root, "Dam Worker", 3, workerSpots, seed: 808, i => new Outfit
                    {
                        jacket = new Color(0.40f, 0.44f, 0.52f),
                        trousers = new Color(0.22f, 0.24f, 0.30f),
                        hat = HatStyle.HardHat,
                        hatColor = new Color(0.98f, 0.92f, 0.86f),
                        vest = true,
                        vestColor = new Color(0.98f, 0.62f, 0.18f)
                    });
                    return new[]
                    {
                        (Regular(prefab, root, routes, "Railing", 1, Vector3.forward,
                            new Vector3(-40f, crest, 0f), Level8Builder.RailingSpot, new Vector3(40f, crest, 0f), new Vector3(0f, crest, -1f)), "the midpoint railing"),
                        (Regular(prefab, root, routes, "Control building", 1, Vector3.back,
                            new Vector3(-150f, crest, 0f), new Vector3(-190f, crest, -6f), new Vector3(-120f, crest, 1f), new Vector3(-175f, crest, 1f)), "the control building"),
                        (Regular(prefab, root, routes, "West shelf", 1, Vector3.back,
                            new Vector3(-170f, crest, 0f), new Vector3(-225f, crest, -14f), new Vector3(-200f, crest, 5f), new Vector3(-160f, crest, -1f)), "the west shelf, over the reservoir"),
                        (Regular(prefab, root, routes, "East shelf", 1, Vector3.back,
                            new Vector3(170f, crest, 0f), new Vector3(225f, crest, -14f), new Vector3(240f, crest, 5f), new Vector3(160f, crest, 1f)), "the east shelf, over the reservoir"),
                        (Regular(prefab, root, routes, "Helipad", 1, Vector3.right,
                            new Vector3(120f, crest, 0f), new Vector3(186f, crest, 4f), new Vector3(150f, crest, -1f), new Vector3(90f, crest, 1f)), "the edge of the empty helipad")
                    };
                },
                Level8Builder.CanyonSounds,
                l =>
                {
                    l.location = "The Dam";
                    l.timeOfDay = "Dusk";
                    l.briefing = "Mara: \"Someone new on the dam today, no bodyguards in sight. The wind turns between the dam " +
                                 "and the canyon, so watch both flags.\"";
                    l.windSpeed = 6f;
                    l.windDirection = 250f;
                    l.windGusts = 0.35f;
                    l.longShotDistance = 600f;
                },
                DressCode.Work,
                null); // the light: the dam's dusk mood (Moods), as in Level 8
        }
    }
}
