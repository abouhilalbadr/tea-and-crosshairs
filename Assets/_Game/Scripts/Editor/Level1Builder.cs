using System.Collections.Generic;
using System.Linq;
using SniperGame.Combat;
using SniperGame.DevTools;
using SniperGame.Mission;
using SniperGame.NPC;
using SniperGame.UI;
using SniperGame.Weapons;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SniperGame.Editor.EditorAssetUtil;
using static SniperGame.Editor.GreyboxKit;

namespace SniperGame.Editor
{
    /// <summary>
    /// Builds Level 1, "Rooftop Training", as a greybox: a closed-off city street running away from
    /// the rooftop (100–320 m), seen from the rooftop (A) and a taller water tower (B).
    ///  Phase 1: four still dummies at 100, 150, 220 and 300 m.
    ///  Phase 2: two dummies gliding on rails at about 180 and 260 m.
    ///  Phase 3, the final exam: five people walk the street; Instructor Kessler (red jacket,
    ///  black cap) stops at the bus shelter 260 m from the rooftop. The alert is on only here.
    /// Menu: SniperGame > Build Level 1 Greybox. Safe to run again: it rebuilds the scene and prefabs,
    /// but keeps your edits to the level data (Assets/_Game/Data/Levels/L01_RooftopTraining).
    /// </summary>
    public static class Level1Builder
    {
        public const string ScenePath = "Assets/_Game/Scenes/L01_RooftopTraining.unity";
        const string NavMeshPath = "Assets/_Game/Scenes/L01_RooftopTraining_NavMesh.asset";

        static readonly Vector3 RooftopEye = new Vector3(0f, 19.7f, -4f);
        static readonly Vector3 TowerEye = new Vector3(-32f, 27.7f, 18f);
        internal static readonly Vector3 BusShelterSpot = new Vector3(5.2f, 0f, 258f); // where Kessler stands still

        [MenuItem("SniperGame/Build Level 1 Greybox", priority = 0)]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Everything below loads or creates assets, so it must come after NewScene
            WarmSun();
            Moods.ApplyFor("L01_RooftopTraining"); // this place's time of day
            var buildingPrefab = LevelPrefabBuilder.BuildBuilding();
            var exitPrefab = LevelPrefabBuilder.BuildExit();
            var vantagePrefab = LevelPrefabBuilder.BuildVantage();
            var dummyPrefab = RangePrefabBuilder.BuildDummy();
            var railPrefab = LevelPrefabBuilder.BuildRailDummy(dummyPrefab);
            var personPrefab = NpcPrefabBuilder.BuildPerson();

            var street = BuildTown(buildingPrefab, exitPrefab, out var exits, out var cover);
            CuriosityBuilder.BuildOldStreet(); // little scenes to spot with the scope or binoculars
            BakeNavMesh(street, NavMeshPath);
            BuildVantagePoints(vantagePrefab);

            var phase1 = BuildStillDummies(dummyPrefab);
            var phase2 = BuildRailDummies(railPrefab);
            var phase3 = BuildPeople(personPrefab, exits, cover);

            var alert = new GameObject("Alert").AddComponent<AlertManager>();
            var rig = SpawnPlayer(endlessSpare: false); // the real 5 + 10 rounds; Mara restocks between phases
            var dev = GameObject.Find("Dev Tools");
            SetBool(dev.AddComponent<DevAlertReadout>(), "visible", false); // F2 shows it

            BuildMission(alert, rig.GetComponent<RifleController>(), phase1, phase2, phase3);
            BuildTutorial(rig);

            PeopleDresser.DressAll(DressCode.Everyday);
            SoundScapes.ApplyFor("L01_RooftopTraining"); // this place's echo and extra sounds
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath); // the safehouse stays first
            AssetDatabase.SaveAssets();
            Debug.Log($"[SniperGame] Level 1 greybox built: {ScenePath}");
        }

        /// <summary>Entry point for command-line builds: Unity -batchmode -executeMethod SniperGame.Editor.Level1Builder.BuildFromCommandLine</summary>
        public static void BuildFromCommandLine() => Build();

        // ---------- Town ----------

        /// <summary>The street, its houses and props, exits and the cover spot (the daily contract reuses it).</summary>
        internal static Transform BuildTown(GameObject buildingPrefab, GameObject exitPrefab, out NpcExit[] exits, out Transform cover)
        {
            var grass = GetMaterial("Debug_Ground", new Color(0.56f, 0.68f, 0.44f));
            var paving = GetMaterial("Debug_Paving", new Color(0.78f, 0.74f, 0.66f));
            var roof = GetMaterial("Debug_Roof", new Color(0.72f, 0.42f, 0.29f));
            var wall = GetMaterial("Debug_Wall", new Color(0.86f, 0.78f, 0.64f));
            var pastels = new[]
            {
                GetMaterial("Debug_Pastel_Pink", new Color(0.92f, 0.76f, 0.74f)),
                GetMaterial("Debug_Pastel_Mint", new Color(0.74f, 0.86f, 0.78f)),
                GetMaterial("Debug_Pastel_Butter", new Color(0.95f, 0.88f, 0.66f)),
                GetMaterial("Debug_Pastel_Sky", new Color(0.74f, 0.82f, 0.90f))
            };

            var env = new GameObject("Environment").transform;
            Ground(env, "Grass", new Vector3(0f, 0f, 130f), new Vector2(900f, 960f), grass); // out to the woods' far edge
            var art = new GameObject("Street Art").transform; // models: no colliders, the greybox shapes still block
            art.SetParent(env);

            // The bakery front and the courtyard gate take the place of the house walls behind them; the rooftop
            // ledge (your foreground on Rooftop A) takes the place of a stretch of its parapet
            var openings = new[]
            {
                new BuildingKit.Opening(new Vector3(9f, 0f, 175f), 6f, 0f, 0.1f),
                new BuildingKit.Opening(new Vector3(-9f, 0f, 232f), 4.1f, 0f, 0.1f),
                new BuildingKit.Opening(new Vector3(0f, 18f, -2f), 4.1f, 17.9f, 18.1f)
            };

            // Vantage A: a six-storey roof. Vantage B: the water tower, higher and off to the left.
            var rooftop = Building(buildingPrefab, env, "Rooftop A (6 storeys)", new Vector3(0f, 0f, -8f), new Vector3(12f, 18f, 12f), pastels[2]);
            BuildingKit.Wrap(rooftop, new Vector3(0f, 0f, 100f), openings);
            ArtKit.Place("Town", "RooftopLedge", art, new Vector3(0f, 18f, -2.24f), 180f); // its front (teacup on the right) towards you
            var tower = Building(buildingPrefab, env, "Water Tower B", new Vector3(-32f, 0f, 18f), new Vector3(6f, 26f, 6f), roof);
            ArtKit.Place("Town", "WaterTower", art, tower.transform.position); // its deck is at 26.0 m, like the block's top
            ArtKit.HideKeepCollider(tower);

            // Houses along both sides, with alley gaps. The left side is kept low so the tower sees over it.
            float[] lengths = { 22f, 18f, 26f, 20f, 24f, 18f, 22f, 26f, 20f, 24f };
            int colour = 0;
            for (int side = -1; side <= 1; side += 2)
            {
                float z = 92f;
                for (int i = 0; z < 312f; i++)
                {
                    float length = Mathf.Min(lengths[(i + (side > 0 ? 3 : 0)) % lengths.Length], 312f - z);
                    float height = side < 0 ? 8f + (i % 2) * 2f : 11f + (i % 3) * 2f;
                    var house = Building(buildingPrefab, env, $"House {(side < 0 ? "L" : "R")}{i + 1}",
                        new Vector3(side * 14f, 0f, z + length / 2f), new Vector3(10f, height, length), pastels[colour++ % pastels.Length]);
                    BuildingKit.Wrap(house, new Vector3(0f, 0f, z + length / 2f), openings);
                    z += length + 4f; // a 4 m alley between houses
                }
            }
            // A house closing off the far end of the street, behind the alley exit
            var end = Building(buildingPrefab, env, "House at the end", new Vector3(0f, 0f, 330f), new Vector3(36f, 12f, 10f), pastels[1]);
            BuildingKit.Wrap(end, new Vector3(0f, 0f, 300f));
            BuildSurroundings(buildingPrefab, env, art, pastels, paving);

            var bakery = ArtKit.Place("Town", "BakeryFront", art, new Vector3(9f, 0f, 175f), -90f);
            ArtKit.Recolour(bakery, "Facade", HouseColourAt(env, new Vector3(14f, 0f, 175f)), "Kit");
            var gate = ArtKit.Place("Town", "CourtyardGate", art, new Vector3(-9f, 0f, 232f), 90f);
            ArtKit.Recolour(gate, "Facade", HouseColourAt(env, new Vector3(-14f, 0f, 232f)), "Kit");

            // Street lamps along both pavements, facing the street, and a few trees on the grass by the rooftop
            for (float lz = 100f; lz <= 300f; lz += 33f)
            {
                ArtKit.Place("Town", "StreetLamp", art, new Vector3(7.6f, 0f, lz), -90f);
                ArtKit.Place("Town", "StreetLamp", art, new Vector3(-7.6f, 0f, lz + 16f), 90f);
            }
            foreach (var (tx, tz, large) in new[] { (-18f, 45f, true), (20f, 48f, false), (-45f, 70f, false), (30f, 78f, true), (-48f, 5f, true) })
                ArtKit.Place("Town", large ? "TreeLarge" : "TreeSmall", art, new Vector3(tx, 0f, tz), tx * 7f);

            // The walkable street with its props: only this part gets a NavMesh
            var street = new GameObject("Street (walkable)").transform;
            street.SetParent(env);
            Ground(street, "Paving", new Vector3(0f, 0.02f, 205f), new Vector2(16f, 230f), paving);
            ArtKit.HideKeepCollider(Block(street, "Bus Shelter Roof", new Vector3(6.2f, 2.4f, 258f), new Vector3(1.6f, 0.15f, 4f), roof));
            ArtKit.HideKeepCollider(Block(street, "Bus Shelter Back", new Vector3(7f, 1.2f, 258f), new Vector3(0.1f, 2.4f, 4f), wall));
            ArtKit.Place("Town", "BusShelter", art, new Vector3(6.2f, 0f, 258f), -90f);
            ArtKit.HideKeepCollider(Block(street, "Kiosk", new Vector3(-5f, 1.2f, 270f), new Vector3(2f, 2.4f, 2.5f), pastels[2]));
            ArtKit.Place("Town", "Kiosk", art, new Vector3(-5f, 0f, 270f), 90f);
            ArtKit.HideKeepCollider(Block(street, "Bench", new Vector3(-7f, 0.25f, 200f), new Vector3(0.6f, 0.5f, 2f), roof));
            ArtKit.Place("Town", "Bench", art, new Vector3(-7f, 0f, 200f), 90f);

            var exitParent = new GameObject("Exits").transform;
            exits = new[]
            {
                Exit(exitParent, "Alley (far end)", new Vector3(-5f, 0.02f, 318f), exitPrefab),
                Exit(exitParent, "Bakery door", new Vector3(7.5f, 0.02f, 175f), exitPrefab),
                Exit(exitParent, "Courtyard", new Vector3(-7.5f, 0.02f, 232f), exitPrefab)
            };

            // Behind the kiosk, hidden from both vantage points
            cover = new GameObject("Kessler Cover (behind kiosk)").transform;
            cover.position = new Vector3(-5f, 0.02f, 272.6f);
            return street;
        }

        // ---------- The old town around the street ----------

        /// <summary>
        /// Fills the open grass around the street with more of the old town: rows of houses behind both sides,
        /// across the far end and behind the rooftop, the street carried on towards the rooftop, back streets and
        /// small squares between the rows, and trees. Nothing may cut a line of sight from either vantage point to
        /// the street, the dummies or the curiosities: a house that would is lowered a storey at a time, and left
        /// out if even the lowest one would.
        /// </summary>
        static void BuildSurroundings(GameObject prefab, Transform env, Transform art, Material[] pastels, Material paving)
        {
            var town = new GameObject("Old Town (surroundings)").transform;
            town.SetParent(env);
            var random = new System.Random(101);
            var taken = new[]
            {
                new Rect(-19.5f, 88f, 39f, 250f),   // the street and its two rows of houses, the end house
                new Rect(-8f, -16f, 16f, 16f),      // Rooftop A
                new Rect(-44f, 6f, 24f, 24f),       // the water tower and its square
                new Rect(-8.5f, -4f, 17f, 92f)      // the street on towards the rooftop
            };
            var fill = new TownFill(prefab, town, pastels, random, new[] { RooftopEye, TowerEye }, SightTargets(), taken);

            // Behind both sides of the street: a back street at x ±23, then two more rows
            foreach (float side in new[] { -1f, 1f })
            {
                fill.Row(side < 0 ? "Back Row W" : "Back Row E", side * 32f, true, -40f, 340f, 12f, side * 23f);
                fill.Row(side < 0 ? "Far Row W" : "Far Row E", side * 56f, true, -40f, 340f, 14f, side * 46f);
                TownFill.Paved(town, $"Back Street {(side < 0 ? "W" : "E")}", new Vector3(side * 23f, 0.01f, 150f), new Vector2(6f, 380f), paving);
                TownFill.Paved(town, $"Far Street {(side < 0 ? "W" : "E")}", new Vector3(side * 45f, 0.01f, 150f), new Vector2(8f, 380f), paving);
                // The main street's own row, carried on towards the rooftop
                fill.Row(side < 0 ? "Near Row W" : "Near Row E", side * 14f, true, 4f, 88f, 10f, 0f);
            }
            // Across the far end, and behind the rooftop
            fill.Row("End Row", 352f, false, -64f, 64f, 14f, 342f);
            fill.Row("Far End Row", 376f, false, -64f, 64f, 14f, 366f);
            fill.Row("Rooftop Row", -32f, false, -64f, 64f, 14f, -22f);
            TownFill.Paved(town, "End Street", new Vector3(0f, 0.01f, 341f), new Vector2(130f, 6f), paving);
            TownFill.Paved(town, "Rooftop Street", new Vector3(0f, 0.01f, -21f), new Vector2(130f, 6f), paving);
            // The street itself, on towards the rooftop (just paving to look at; people walk the part with the NavMesh)
            TownFill.Paved(town, "Street (to the rooftop)", new Vector3(0f, 0.01f, 44f), new Vector2(16f, 92f), paving);

            // A little square with trees where the town opens out by the water tower, and trees along the back streets
            TownFill.Paved(town, "Tower Square", new Vector3(-32f, 0.01f, 18f), new Vector2(22f, 22f), paving);
            foreach (var (tx, tz) in new[] { (-41f, 9f), (-23f, 27f), (-41f, 27f), (23f, 30f), (23f, 70f), (-23f, 120f), (23f, 190f), (-23f, 250f), (45f, 100f), (-45f, 220f), (45f, 300f) })
                ArtKit.Place("Town", random.Next(2) == 0 ? "TreeSmall" : "TreeLarge", art, new Vector3(tx, 0f, tz), random.Next(360));

            Debug.Log($"[SniperGame] Old town: {fill.Summary}");
            BuildWoods(env);
        }

        /// <summary>
        /// Trees all round the town out to the horizon: a park of tree clumps and open lawns on the west side, then
        /// woods. Only scenery (no colliders), well outside every line of sight, so they never change a shot.
        /// Each area is merged into one mesh (Generated/Woods), so a few thousand trees stay cheap.
        /// </summary>
        static void BuildWoods(Transform env)
        {
            var random = new System.Random(303);
            var town = new Rect(-66f, -45f, 132f, 433f); // the houses and streets
            // (area, spacing, how much of it is wooded: a park is mostly lawn with clumps, woods are thick)
            TownFill.Woods(env, random, "L01", "Park (west)", new Rect(-130f, -45f, 64f, 433f), 9f, 0.55f, town);
            TownFill.Woods(env, random, "L01", "Woods (west)", new Rect(-420f, -320f, 290f, 900f), 11f, 0.25f, town);
            TownFill.Woods(env, random, "L01", "Woods (east)", new Rect(66f, -320f, 354f, 900f), 11f, 0.25f, town);
            TownFill.Woods(env, random, "L01", "Woods (north)", new Rect(-130f, 388f, 196f, 192f), 11f, 0.25f, town);
            TownFill.Woods(env, random, "L01", "Woods (south)", new Rect(-130f, -320f, 196f, 275f), 11f, 0.25f, town);
        }

        /// <summary>The points both vantage points must still see: the street in front of both pavements, the dummies, the curiosities.</summary>
        static List<Vector3> SightTargets()
        {
            var points = new List<Vector3>();
            for (float z = 92f; z <= 320f; z += 6f)
                foreach (float x in new[] { -6f, -2f, 2f, 6f })
                {
                    points.Add(new Vector3(x, 0.9f, z));
                    points.Add(new Vector3(x, 1.7f, z));
                }
            points.AddRange(new[]
            {
                new Vector3(13f, 11.6f, 102f), new Vector3(-4.5f, 7.2f, 140f), new Vector3(4.5f, 7.2f, 140f), new Vector3(6.2f, 2.6f, 258f),
                new Vector3(-5f, 4.6f, 270f), new Vector3(-7f, 0.7f, 200f), new Vector3(1.5f, 0.1f, 165f)
            });
            return points;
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

        /// <summary>The colour of the house standing at a point (so a shop front on it matches its walls).</summary>
        static Color HouseColourAt(Transform env, Vector3 point)
        {
            foreach (Transform b in env)
            {
                if (!b.name.StartsWith("House")) continue;
                Vector3 half = b.localScale / 2f;
                if (Mathf.Abs(point.x - b.position.x) <= half.x && Mathf.Abs(point.z - b.position.z) <= half.z)
                    return ArtKit.ColourOf(b.gameObject);
            }
            return Color.white;
        }

        internal static void BuildVantagePoints(GameObject prefab)
        {
            var parent = new GameObject("Vantage Points").transform;
            Point(prefab, parent, "Rooftop (A)", 0, RooftopEye, new Vector3(0f, 1f, 200f));
            Point(prefab, parent, "Water tower (B)", 1, TowerEye, BusShelterSpot);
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

        // ---------- Phases ----------

        static GameObject BuildStillDummies(GameObject dummyPrefab)
        {
            var root = new GameObject("Phase 1 - Still Dummies");
            // z chosen so the straight-line distance from the rooftop eye is 100 / 150 / 220 / 300 m
            Dummy(dummyPrefab, root.transform, "Dummy 100 m", new Vector3(-3f, 0f, 94f));
            Dummy(dummyPrefab, root.transform, "Dummy 150 m", new Vector3(3f, 0f, 145f));
            Dummy(dummyPrefab, root.transform, "Dummy 220 m", new Vector3(-3f, 0f, 215f));
            Dummy(dummyPrefab, root.transform, "Dummy 300 m", new Vector3(3f, 0f, 295f));
            return root;
        }

        static void Dummy(GameObject prefab, Transform parent, string name, Vector3 feet)
        {
            var dummy = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            dummy.name = name;
            dummy.transform.SetPositionAndRotation(feet, Quaternion.Euler(0f, 180f, 0f)); // facing the rooftop
        }

        static GameObject BuildRailDummies(GameObject railPrefab)
        {
            var root = new GameObject("Phase 2 - Moving Dummies");
            Rail(railPrefab, root.transform, "Rail 180 m", new Vector3(-5f, 0f, 177f));
            Rail(railPrefab, root.transform, "Rail 260 m", new Vector3(-5f, 0f, 255f));
            return root;
        }

        static void Rail(GameObject prefab, Transform parent, string name, Vector3 start)
        {
            var rail = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            rail.name = name;
            rail.transform.position = start; // the rail runs 10 m across the street (along +X)
        }

        static GameObject BuildPeople(GameObject personPrefab, NpcExit[] exits, Transform cover)
        {
            var root = new GameObject("Phase 3 - People");
            var routes = new GameObject("Routes").transform;
            routes.SetParent(root.transform);
            Vector3 towardsStreet = Vector3.left; // from the right-hand pavement
            Vector3 towardsShops = Vector3.right;

            // Kessler: a short loop past the bus shelter, where he stands for 20 s (about 2.5 min a lap)
            var kesslerRoute = Route(routes, "Kessler Route",
                (new Vector3(-4.5f, 0f, 236f), 0f, false, Vector3.forward),
                (new Vector3(-4.5f, 0f, 252f), 0f, false, Vector3.forward),
                (BusShelterSpot, 20f, true, towardsStreet),
                (new Vector3(5.2f, 0f, 296f), 0f, false, Vector3.forward),
                (new Vector3(-4.5f, 0f, 300f), 0f, false, Vector3.back));
            var kessler = Person(personPrefab, root.transform, "Kessler (target)", kesslerRoute);
            var data = kessler.AddComponent<TargetData>();
            SetRef(data, "profile", LoadOrCreateTargetProfile("Target_Kessler"));
            SetRef(data, "cover", cover);
            SetRef(data, "escapeExit", exits[0]);

            Person(personPrefab, root.transform, "Baker", Route(routes, "Baker Route",
                (new Vector3(6.5f, 0f, 172f), 6f, false, towardsShops),
                (new Vector3(6.5f, 0f, 130f), 2f, false, towardsShops)));

            Person(personPrefab, root.transform, "Dog Walker", Route(routes, "Dog Walker Route",
                (new Vector3(-6f, 0f, 120f), 0f, false, Vector3.forward),
                (new Vector3(-6f, 0f, 230f), 4f, false, towardsStreet)));

            Person(personPrefab, root.transform, "Reader", Route(routes, "Reader Route",
                (new Vector3(-6f, 0f, 200f), 15f, false, towardsShops),
                (new Vector3(-2f, 0f, 160f), 0f, false, Vector3.back)));

            Person(personPrefab, root.transform, "Shopper", Route(routes, "Shopper Route",
                (new Vector3(6.5f, 0f, 225f), 5f, false, towardsShops),
                (new Vector3(6.5f, 0f, 290f), 4f, false, towardsShops),
                (new Vector3(2f, 0f, 250f), 0f, false, Vector3.back)));

            return root;
        }

        // ---------- Mission ----------

        static void BuildMission(AlertManager alert, RifleController rifle, GameObject phase1, GameObject phase2, GameObject phase3)
        {
            var level = LoadOrCreateLevel("L01_RooftopTraining", l =>
            {
                l.title = "Rooftop Training";
                l.location = "A closed-off city street";
                l.timeOfDay = "Golden hour";
                l.target = LoadOrCreateTargetProfile("Target_Kessler");
                l.briefing = "Mara: \"Welcome to the range. Three short exercises: still dummies, moving dummies, " +
                             "then a little exam on a real-looking street. Take your time; nothing here can go wrong.\"";
                l.longShotDistance = 250f;
                l.calmDownSeconds = 30f; // a training level: don't keep the player waiting long
                l.focusTimerSeconds = 360f;
            });
            EnsureChallenges(level, new Challenge { kind = ChallengeKind.TrainingNoMisses }, new Challenge { kind = ChallengeKind.Headshot });

            var go = new GameObject("Mission");
            var mission = go.AddComponent<MissionManager>();
            var recorder = go.AddComponent<JournalRecorder>();
            var director = go.AddComponent<PhaseDirector>();
            SetRef(mission, "level", level);
            SetRef(mission, "difficulty", LoadOrCreateDifficulty("Calm", 6f));
            SetRef(mission, "recorder", recorder);
            SetRef(mission, "dossier", Object.FindFirstObjectByType<DossierScreen>(FindObjectsInactive.Include));
            SetRef(mission, "journal", Object.FindFirstObjectByType<JournalScreen>(FindObjectsInactive.Include));
            SetBool(mission, "contractStartsAtBegin", false);

            SetRef(director, "mission", mission);
            SetRef(director, "notes", Object.FindFirstObjectByType<NoteScreen>(FindObjectsInactive.Include));
            SetRef(director, "alert", alert);
            SetRef(director, "rifle", rifle);

            SetPhases(director,
                ("Phase 1 · Still dummies",
                 "Four wooden dummies stand at 100, 150, 220 and 300 m. Raise the scope with {Scope} and check the " +
                 "distance on your card. The bullet drops on the way: at 300 m it falls about half a metre, so aim " +
                 "at the head to hit the chest. At 12x zoom each dot on the crosshair is one mil: hold about one and " +
                 "a half dots high at 300 m. Hold your breath with {HoldBreath} for a steadier aim.",
                 phase1, false),
                ("Phase 2 · Moving dummies",
                 "Two dummies glide along rails at walking pace, about 180 m and 260 m away. The bullet takes a " +
                 "moment to arrive, so aim a little ahead of them: about half a metre, a shoulder's width, in the " +
                 "direction they're moving.",
                 phase2, false),
                ("Final exam",
                 "Five people walk the street. One of them is Instructor Kessler: red jacket, black cap. He stops at " +
                 "the bus shelter for about 20 seconds each lap. From now on the street hears your shots, so take one " +
                 "calm shot. The water tower ({ChangePosition}) has a better view of the shelter.",
                 phase3, true));
        }

        /// <summary>The gentle tips (one at a time, the first time each control is needed).</summary>
        static void BuildTutorial(GameObject rig)
        {
            var tutorial = GameObject.Find("Mission").AddComponent<TutorialDirector>();
            SetRef(tutorial, "card", rig.GetComponentInChildren<HintCard>(true));
            SetRef(tutorial, "phases", Object.FindFirstObjectByType<PhaseDirector>());
            SetRef(tutorial, "scope", rig.GetComponent<ScopeController>());
            SetRef(tutorial, "breath", rig.GetComponent<BreathController>());
            SetRef(tutorial, "rifle", rig.GetComponent<RifleController>());
            SetRef(tutorial, "binoculars", rig.GetComponent<SniperGame.Player.BinocularsController>());
            SetRef(tutorial, "switcher", rig.GetComponent<SniperGame.Player.VantagePointSwitcher>());
        }

        static void SetPhases(PhaseDirector director, params (string title, string note, GameObject root, bool contract)[] phases)
        {
            var so = new SerializedObject(director);
            var list = so.FindProperty("phases");
            list.arraySize = phases.Length;
            for (int i = 0; i < phases.Length; i++)
            {
                var p = list.GetArrayElementAtIndex(i);
                p.FindPropertyRelative("title").stringValue = phases[i].title;
                p.FindPropertyRelative("note").stringValue = phases[i].note;
                p.FindPropertyRelative("isContract").boolValue = phases[i].contract;

                var objects = p.FindPropertyRelative("objects");
                objects.arraySize = 1;
                objects.GetArrayElementAtIndex(0).objectReferenceValue = phases[i].root;

                // Every dummy under the phase must drop (none for the contract phase)
                var healths = phases[i].contract ? new Health[0] : phases[i].root.GetComponentsInChildren<Health>(true);
                var targets = p.FindPropertyRelative("targets");
                targets.arraySize = healths.Length;
                for (int t = 0; t < healths.Length; t++)
                    targets.GetArrayElementAtIndex(t).objectReferenceValue = healths[t];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
