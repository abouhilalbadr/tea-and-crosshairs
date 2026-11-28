using SniperGame.DevTools;
using SniperGame.NPC;
using SniperGame.Weapons;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SniperGame.Editor.EditorAssetUtil;
using static SniperGame.Editor.GreyboxKit;

namespace SniperGame.Editor
{
    /// <summary>
    /// Builds the ScopeTest scene (steps b and c): a small shooting range seen from three vantage
    /// points, wooden training dummies at 100–300 m (one walking behind a shed, one behind a low
    /// wall) that pop back up after dropping, and the PlayerRig with scope, rifle and HUD.
    /// The rifle has endless spare rounds here, for practice. Dressed in models (7c): the town kit on the buildings,
    /// a cabin and a hedge as cover, distance boards, trees and countryside; the greybox shapes stay as blockers.
    /// Menu: SniperGame > Setup > Build Scope Test Scene. Safe to run again; it rebuilds the scene and prefabs.
    /// </summary>
    public static class ScopeTestSceneBuilder
    {
        const string ScenePath = "Assets/_Game/Scenes/ScopeTest.unity";
        static readonly Vector3 RangeFocus = new Vector3(0f, 1f, 200f); // vantage points face this spot

        [MenuItem("SniperGame/Setup/Build Scope Test Scene")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Everything below loads or creates assets, so it must come after NewScene
            // (opening a scene unloads assets nothing uses yet).
            WarmSun();
            Moods.ApplyFor("ScopeTest"); // this place's time of day
            BuildEnvironment();
            BuildVantagePoints();
            BuildDummies(RangePrefabBuilder.BuildDummy());

            // Still air by default; raise Base Speed on this object to practise wind
            new GameObject("Wind").AddComponent<WindManager>();

            SpawnPlayer(endlessSpare: true);

            SoundScapes.ApplyFor("ScopeTest"); // this place's echo and extra sounds

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath); // the safehouse stays first
            AssetDatabase.SaveAssets();
            Debug.Log($"[SniperGame] Scope test scene built: {ScenePath}");
        }

        /// <summary>Entry point for command-line builds: Unity -batchmode -executeMethod SniperGame.Editor.ScopeTestSceneBuilder.BuildFromCommandLine</summary>
        public static void BuildFromCommandLine() => Build();

        static void BuildEnvironment()
        {
            var groundMat = GetMaterial("Debug_Ground", new Color(0.56f, 0.68f, 0.44f));
            var roofMat = GetMaterial("Debug_Roof", new Color(0.72f, 0.42f, 0.29f));
            var wallMat = GetMaterial("Debug_Wall", new Color(0.86f, 0.78f, 0.64f));
            var trunkMat = GetMaterial("Debug_Trunk", new Color(0.45f, 0.32f, 0.22f));
            var leafMat = GetMaterial("Debug_Leaves", new Color(0.42f, 0.56f, 0.30f));
            var butter = GetMaterial("Debug_Pastel_Butter", new Color(0.95f, 0.88f, 0.66f));
            var mint = GetMaterial("Debug_Pastel_Mint", new Color(0.74f, 0.86f, 0.78f));

            var env = new GameObject("Environment").transform;
            Ground(env, "Ground", new Vector3(0f, 0f, 400f), new Vector2(2400f, 2400f), groundMat); // out past the hills
            var art = new GameObject("Range Art").transform; // models: no colliders, the greybox shapes still block
            art.SetParent(env);
            var buildingPrefab = LevelPrefabBuilder.BuildBuilding();

            // The three buildings the vantage points sit on, same sizes as ever (eyes 1.7 m above their tops).
            // Your rooftop wears the town kit, with the parapet, teacup and plant in front of you.
            var rooftop = Building(buildingPrefab, env, "Rooftop Building", new Vector3(0f, 0f, -2f), new Vector3(8f, 12f, 8f), butter);
            BuildingKit.Wrap(rooftop, new Vector3(0f, 0f, 100f), new[] { new BuildingKit.Opening(new Vector3(0f, 12f, 2f), 4.1f, 11.9f, 12.1f) });
            ArtKit.Place("Town", "RooftopLedge", art, new Vector3(0f, 12f, 1.76f), 180f);
            var tower = Building(buildingPrefab, env, "Water Tower", new Vector3(-40f, 0f, -10f), new Vector3(6f, 18f, 6f), roofMat);
            ArtKit.Place("Town", "WaterTower", art, tower.transform.position + Vector3.down * 8f); // its deck (26 m on the model) at 18 m
            ArtKit.HideKeepCollider(tower);
            var balcony = Building(buildingPrefab, env, "Balcony House", new Vector3(35f, 0f, 0f), new Vector3(10f, 9f, 6f), mint);
            BuildingKit.Wrap(balcony, new Vector3(35f, 0f, 100f));
            ArtKit.Place("Later", "ApartmentBalcony", art, new Vector3(35f, 9f, 3f)); // its slab (9 m) under the eye at 10.7

            // Cover on the range: a little cabin the walker passes behind, and a clipped hedge hiding a body.
            // The models are fitted to the old shapes, which stay as the invisible blockers.
            var shed = Block(env, "Shed", new Vector3(4f, 1.5f, 178f), new Vector3(5f, 3f, 4f), wallMat);
            ArtKit.Place("Harbor", "OfficeCabin", art, new Vector3(4f, 0f, 178f), 180f).transform.localScale = new Vector3(0.61f, 0.94f, 0.82f);
            ArtKit.HideKeepCollider(shed);
            var wall = Block(env, "Low Wall", new Vector3(6f, 0.6f, 257f), new Vector3(6f, 1.2f, 0.4f), wallMat);
            ArtKit.Place("Later", "GardenHedge", art, new Vector3(6f, 0f, 257f)).transform.localScale = new Vector3(1.5f, 0.77f, 0.5f);
            ArtKit.HideKeepCollider(wall);

            // A mown firing lane, and a cream board at each dummy's distance
            TownFill.Paved(art, "Firing Lane", new Vector3(0f, 0.02f, 175f), new Vector2(26f, 310f), GetMaterial("Range_Lane", new Color(0.62f, 0.74f, 0.48f)));
            foreach (int metres in new[] { 100, 150, 220, 300 }) DistanceBoard(art, metres);

            // The trees for scale (and to see the sway against), now real trees round the old trunk and canopy
            var random = new System.Random(7);
            for (int i = 0; i < 14; i++)
            {
                float x = (float)(random.NextDouble() * 120 - 60);
                float z = (float)(random.NextDouble() * 280 + 60);
                if (Mathf.Abs(x) < 12f) x += Mathf.Sign(x) * 14f; // keep the firing lane clear
                var tree = new GameObject($"Tree {i + 1}").transform;
                tree.SetParent(env);
                tree.position = new Vector3(x, 0f, z);
                Block(tree, "Trunk", tree.position + Vector3.up * 1.5f, new Vector3(0.5f, 3f, 0.5f), trunkMat, PrimitiveType.Cylinder);
                Block(tree, "Canopy", tree.position + Vector3.up * 4.2f, Vector3.one * 3.6f, leafMat, PrimitiveType.Sphere);
                ArtKit.HideKeepCollider(tree.gameObject);
                ArtKit.Place("Town", "TreeSmall", art, tree.position, random.Next(360)).transform.localScale = Vector3.one * 1.25f;
            }

            // Fields: low hedgerows along the lane (with gaps) and across the meadows either side, and one behind the
            // targets. At 1.6 m they stay well under every line from the three positions to the dummies.
            var hedges = new GameObject("Hedgerows").transform;
            hedges.SetParent(art);
            foreach (float x in new[] { -14f, 14f }) HedgeRow(hedges, new Vector3(x, 0f, 30f), new Vector3(x, 0f, 320f));
            foreach (float z in new[] { 110f, 230f })
            {
                HedgeRow(hedges, new Vector3(-70f, 0f, z), new Vector3(-18f, 0f, z));
                HedgeRow(hedges, new Vector3(18f, 0f, z), new Vector3(70f, 0f, z));
            }
            HedgeRow(hedges, new Vector3(-60f, 0f, 340f), new Vector3(60f, 0f, 340f));
            ArtKit.Merge(hedges.gameObject, "Assets/_Game/Generated/Range/Hedgerows.asset", "Hedgerows (merged)");
            Object.DestroyImmediate(hedges.gameObject);

            // Countryside all round in clumps, kept off the lane and the three views, and hills on the horizon
            Physics.SyncTransforms();
            TownFill.Woods(env, new System.Random(11), "Range", "Woods", new Rect(-450f, -150f, 900f, 1000f), 7f, 0.5f, new Rect(-70f, -40f, 140f, 420f));
            // Small trees round the three buildings: here every line to the dummies is still 10 m up, well over them
            TownFill.Woods(env, new System.Random(12), "Range", "Near Trees", new Rect(-70f, -40f, 140f, 60f), 8f, 0.3f, new Rect(-15f, -40f, 30f, 60f),
                kinds: new[] { ("Town", "TreeSmall") });
            var hills = new GameObject("Far Hills").transform;
            hills.SetParent(art);
            for (int i = 0; i < 7; i++)
            {
                var peak = ArtKit.Place("Mountain", "FarPeak", hills, new Vector3(-900f + i * 300f + random.Next(-60, 60), -40f, 1350f + random.Next(-150, 150)), random.Next(360));
                peak.transform.localScale = Vector3.one * (0.45f + (float)random.NextDouble() * 0.25f);
            }
        }

        /// <summary>A cream board on a post beside the lane, "100 m", facing the shooters. No collider: it never stops a bullet.</summary>
        static void DistanceBoard(Transform parent, int metres)
        {
            var board = new GameObject($"Board {metres} m").transform;
            board.SetParent(parent);
            board.position = new Vector3(-10f, 0f, metres); // its face (and the text) towards the shooters at -Z
            var wood = GetMaterial("Range_BoardPost", new Color(0.55f, 0.38f, 0.27f));
            var cream = GetMaterial("Range_Board", new Color(0.97f, 0.93f, 0.84f));
            BoardPart(board, PrimitiveType.Cube, new Vector3(0f, 0.9f, 0.04f), new Vector3(0.12f, 1.8f, 0.12f), wood);
            BoardPart(board, PrimitiveType.Cube, new Vector3(0f, 1.75f, 0f), new Vector3(1.6f, 0.8f, 0.06f), cream);
            var label = new GameObject("Label");
            label.transform.SetParent(board, false);
            label.transform.localPosition = new Vector3(0f, 1.75f, -0.04f);
            var text = label.AddComponent<TMPro.TextMeshPro>();
            text.text = $"{metres} m";
            text.font = UiFonts.Title;
            text.fontSize = 4.5f;
            text.color = new Color(0.23f, 0.18f, 0.14f);
            text.alignment = TMPro.TextAlignmentOptions.Center;
            text.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta = new Vector2(1.5f, 0.7f);
        }

        /// <summary>GardenHedge sections end to end from <paramref name="from"/> to <paramref name="to"/>, with a gap (a gate) every ten or so.</summary>
        static void HedgeRow(Transform parent, Vector3 from, Vector3 to)
        {
            const float Section = 4f;
            Vector3 along = (to - from).normalized;
            float yaw = Quaternion.LookRotation(Vector3.Cross(Vector3.up, along)).eulerAngles.y + 180f; // sections join along their X
            int count = Mathf.FloorToInt(Vector3.Distance(from, to) / Section);
            for (int i = 0; i < count; i++)
            {
                if (i % 10 == 7) continue; // a gap
                ArtKit.Place("Later", "GardenHedge", parent, from + along * (Section * (i + 0.5f)), yaw);
            }
        }

        static void BoardPart(Transform parent, PrimitiveType shape, Vector3 localPosition, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(shape);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = size;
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

        static void BuildVantagePoints()
        {
            var parent = new GameObject("Vantage Points").transform;
            Vantage(parent, "Rooftop", 0, new Vector3(0f, 13.7f, 0f), RangeFocus);
            Vantage(parent, "Water tower", 1, new Vector3(-40f, 19.7f, -7.5f), RangeFocus);
            Vantage(parent, "Balcony", 2, new Vector3(35f, 10.7f, 3.5f), RangeFocus);
        }

        static void BuildDummies(GameObject dummyPrefab)
        {
            var parent = new GameObject("Dummies").transform;

            int[] distances = { 100, 150, 220, 300 };
            for (int i = 0; i < distances.Length; i++)
                Dummy(dummyPrefab, parent, $"Dummy {distances[i]} m", new Vector3(i % 2 == 0 ? -4f : 4f, 0f, distances[i]));

            // Head and shoulders showing over the low wall
            Dummy(dummyPrefab, parent, "Dummy behind wall", new Vector3(6f, 0f, 258f));

            // Strolls back and forth at walking pace, passing behind the shed
            var walker = Dummy(dummyPrefab, parent, "Dummy walking", new Vector3(-4f, 0f, 181f));
            walker.AddComponent<DevShuttle>();
        }

        /// <summary>A training dummy facing the rooftop, which pops back up a few seconds after it drops.</summary>
        static GameObject Dummy(GameObject prefab, Transform parent, string name, Vector3 feet)
        {
            var dummy = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            dummy.name = name;
            dummy.transform.SetPositionAndRotation(feet, Quaternion.Euler(0f, 180f, 0f));
            SetFloat(dummy.GetComponent<DropOnDeath>(), "standUpAfterSeconds", 4f);
            return dummy;
        }
    }
}
