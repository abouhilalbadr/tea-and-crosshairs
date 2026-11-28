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
    /// Builds the daily contract scene: Level 1's street, seen from the same rooftop and water tower,
    /// with five regulars who each stop somewhere different (bus shelter, kiosk, bench, bakery door,
    /// courtyard gate) and two passers-by. Each day DailyContract makes one of the regulars the target.
    /// Menu: SniperGame > Build Daily Street. Keeps your edits to the level data
    /// (Assets/_Game/Data/Levels/Daily_Street).
    /// </summary>
    public static class DailyStreetBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/Daily_Street.unity";
        const string NavMeshPath = "Assets/_Game/Scenes/Daily_Street_NavMesh.asset";
        const float StopSeconds = 18f;

        [MenuItem("SniperGame/Build Daily Street", priority = 1)]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Everything below loads or creates assets, so it must come after NewScene
            WarmSun();
            Moods.ApplyFor("Daily_Street"); // this place's time of day
            var buildingPrefab = LevelPrefabBuilder.BuildBuilding();
            var exitPrefab = LevelPrefabBuilder.BuildExit();
            var vantagePrefab = LevelPrefabBuilder.BuildVantage();
            var personPrefab = NpcPrefabBuilder.BuildPerson();

            var street = Level1Builder.BuildTown(buildingPrefab, exitPrefab, out var exits, out var cover);
            CuriosityBuilder.BuildOldStreet(); // the same little scenes as Level 1 (found once, in either)
            BakeNavMesh(street, NavMeshPath);
            Level1Builder.BuildVantagePoints(vantagePrefab);
            var regulars = BuildPeople(personPrefab);

            new GameObject("Alert").AddComponent<AlertManager>();
            SpawnPlayer(endlessSpare: false);
            var dev = GameObject.Find("Dev Tools");
            SetBool(dev.AddComponent<DevAlertReadout>(), "visible", false); // F2 shows it

            BuildDailyMission(regulars, cover, exits[0], "Daily_Street", l =>
            {
                l.location = "The old street";
                l.timeOfDay = "Golden hour";
                l.briefing = "Mara: \"A fresh face on the old street today. Read the dossier, find them among the regulars, " +
                             "and wait for the moment they stop. No rush; they'll come round again.\"";
            });

            PeopleDresser.DressAll(DressCode.Everyday);
            SoundScapes.ApplyFor("Daily_Street"); // this place's echo and extra sounds
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SniperGame] Daily street built: {ScenePath}");
        }

        /// <summary>Five regulars (each with a still moment somewhere) and two passers-by.</summary>
        static (NpcBrain person, string place)[] BuildPeople(GameObject personPrefab)
        {
            var root = new GameObject("People");
            var routes = new GameObject("Routes").transform;
            routes.SetParent(root.transform);
            Vector3 towardsStreet = Vector3.left, towardsShops = Vector3.right;

            NpcBrain Regular(string name, params (Vector3 position, float idle, bool still, Vector3 facing)[] points) =>
                Person(personPrefab, root.transform, name, Route(routes, $"{name} Route", points)).GetComponent<NpcBrain>();

            var regulars = new[]
            {
                (Regular("Regular - Bus shelter",
                    (new Vector3(-4.5f, 0f, 236f), 0f, false, Vector3.forward),
                    (new Vector3(-4.5f, 0f, 252f), 0f, false, Vector3.forward),
                    (Level1Builder.BusShelterSpot, StopSeconds, true, towardsStreet),
                    (new Vector3(5.2f, 0f, 296f), 0f, false, Vector3.forward),
                    (new Vector3(-4.5f, 0f, 300f), 0f, false, Vector3.back)), "the bus shelter"),
                (Regular("Regular - Kiosk",
                    (new Vector3(4f, 0f, 220f), 0f, false, Vector3.forward),
                    (new Vector3(-3.4f, 0f, 270f), StopSeconds, true, Vector3.left),
                    (new Vector3(-3f, 0f, 300f), 0f, false, Vector3.forward),
                    (new Vector3(4f, 0f, 290f), 0f, false, Vector3.back)), "the kiosk"),
                (Regular("Regular - Bench",
                    (new Vector3(-5.5f, 0f, 150f), 0f, false, Vector3.forward),
                    (new Vector3(-6.2f, 0f, 200f), StopSeconds, true, towardsShops),
                    (new Vector3(-5.5f, 0f, 240f), 0f, false, Vector3.forward),
                    (new Vector3(-2f, 0f, 180f), 0f, false, Vector3.back)), "the bench"),
                (Regular("Regular - Bakery",
                    (new Vector3(6f, 0f, 130f), 0f, false, Vector3.forward),
                    (new Vector3(6.5f, 0f, 175f), StopSeconds, true, towardsShops),
                    (new Vector3(6f, 0f, 210f), 0f, false, Vector3.forward),
                    (new Vector3(2f, 0f, 160f), 0f, false, Vector3.back)), "the bakery door"),
                (Regular("Regular - Courtyard",
                    (new Vector3(-5f, 0f, 200f), 0f, false, Vector3.forward),
                    (new Vector3(-6.5f, 0f, 232f), StopSeconds, true, towardsStreet * -1f),
                    (new Vector3(-5f, 0f, 265f), 0f, false, Vector3.forward),
                    (new Vector3(-2f, 0f, 240f), 0f, false, Vector3.back)), "the courtyard gate")
            };

            // Passers-by, never the target
            Person(personPrefab, root.transform, "Dog Walker", Route(routes, "Dog Walker Route",
                (new Vector3(-6f, 0f, 120f), 0f, false, Vector3.forward),
                (new Vector3(-6f, 0f, 230f), 4f, false, towardsStreet)));
            Person(personPrefab, root.transform, "Shopper", Route(routes, "Shopper Route",
                (new Vector3(6.5f, 0f, 225f), 5f, false, towardsShops),
                (new Vector3(6.5f, 0f, 290f), 4f, false, towardsShops),
                (new Vector3(2f, 0f, 250f), 0f, false, Vector3.back)));

            return regulars;
        }

        /// <summary>
        /// The mission for a daily contract scene (the old street and every daily location): the level data
        /// (<paramref name="fill"/> sets the place, briefing and wind when it's first made), the mission
        /// manager, and a DailyContract that knows the regulars and where they stop.
        /// </summary>
        internal static void BuildDailyMission((NpcBrain person, string place)[] regulars, Transform cover, NpcExit exit,
            string levelName, System.Action<LevelDefinition> fill)
        {
            var level = LoadOrCreateLevel(levelName, l =>
            {
                l.title = "Daily contract";
                l.target = null; // DailyContract fills in today's target
                l.longShotDistance = 250f;
                l.calmDownSeconds = 45f;
                l.focusTimerSeconds = 300f;
                fill(l);
            });
            EnsureChallenges(level); // the daily contract has none

            var go = new GameObject("Mission");
            var mission = go.AddComponent<MissionManager>();
            var recorder = go.AddComponent<JournalRecorder>();
            SetRef(mission, "level", level);
            SetRef(mission, "difficulty", LoadOrCreateDifficulty("Calm", 6f));
            SetRef(mission, "recorder", recorder);
            SetRef(mission, "dossier", Object.FindFirstObjectByType<DossierScreen>(FindObjectsInactive.Include));
            SetRef(mission, "journal", Object.FindFirstObjectByType<JournalScreen>(FindObjectsInactive.Include));

            var daily = go.AddComponent<DailyContract>();
            SetRef(daily, "mission", mission);
            SetRef(daily, "level", level);
            SetRef(daily, "cover", cover);
            SetRef(daily, "escapeExit", exit);
            var so = new SerializedObject(daily);
            var list = so.FindProperty("regulars");
            list.arraySize = regulars.Length;
            for (int i = 0; i < regulars.Length; i++)
            {
                var item = list.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("person").objectReferenceValue = regulars[i].person;
                item.FindPropertyRelative("stopPlace").stringValue = regulars[i].place;
                item.FindPropertyRelative("stopSeconds").floatValue = StopSeconds;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
