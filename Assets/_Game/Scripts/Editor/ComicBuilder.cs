using SniperGame.UI;
using SniperGame.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SniperGame.Editor.EditorAssetUtil;

namespace SniperGame.Editor
{
    /// <summary>
    /// The props of the comic moments, as prefabs the game loads by name (Resources/Comic): the flying pigeon and
    /// a loose feather, the dog with its sausages and the coin, from the models in Models/Town
    /// (Art/Town/Source/build_comic.py). Also adds the "Comic moments" and "Test mode" switches to the Help page
    /// of the settings cards that are already built (the pause menu in the GameUI prefab and the safehouse's own
    /// card), without rebuilding them.
    /// </summary>
    public static class ComicBuilder
    {
        const string Folder = "Assets/_Game/Resources/Comic";
        /// <summary>The model is a plump 0.55 m; a town pigeon is nearer 0.4.</summary>
        const float PigeonScale = 0.75f;

        [MenuItem("SniperGame/Setup/Build Comic Moments (pigeon, settings switch)")]
        public static void Build()
        {
            BuildProps();
            AudioBuilder.LoadOrCreateLibrary(); // makes the pigeon's sounds and puts them in their slots
            AddSettingsSwitch();
        }

        public static void BuildProps()
        {
            EnsureFolder(Folder);

            // Root (moved by whoever flies it) > Body (rocks and bobs) > the model, whose wings flap
            var root = new GameObject("FlyingPigeon");
            var body = new GameObject("Body").transform;
            body.SetParent(root.transform, false);
            var model = ArtKit.Place("Town", "FlyingPigeon", body, Vector3.zero, objectName: "Model");
            model.transform.localScale *= PigeonScale;
            var pigeon = root.AddComponent<FlyingPigeon>();
            SetRef(pigeon, "body", body);
            SetRef(pigeon, "leftWing", Child(model.transform, "WingL"));
            SetRef(pigeon, "rightWing", Child(model.transform, "WingR"));
            PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/FlyingPigeon.prefab");
            Object.DestroyImmediate(root);

            var feather = ArtKit.Place("Town", "Feather", null, Vector3.zero);
            foreach (var r in feather.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            PrefabUtility.SaveAsPrefabAsset(feather, $"{Folder}/Feather.prefab");
            Object.DestroyImmediate(feather);

            // The dog of the street gags: Root (moved along its way) > Body (bobs) > the model, whose legs, tail and sausages move
            var dogRoot = new GameObject("Dog");
            var dogBody = new GameObject("Body").transform;
            dogBody.SetParent(dogRoot.transform, false);
            var dogModel = ArtKit.Place("Town", "Dog", dogBody, Vector3.zero, objectName: "Model");
            var dog = dogRoot.AddComponent<TrottingDog>();
            SetRef(dog, "body", dogBody);
            SetRefArray(dog, "legs", new Object[] { Child(dogModel.transform, "LegFL"), Child(dogModel.transform, "LegFR"), Child(dogModel.transform, "LegBL"), Child(dogModel.transform, "LegBR") });
            SetRef(dog, "tail", Child(dogModel.transform, "Tail"));
            SetRef(dog, "sausages", Child(dogModel.transform, "Sausages"));
            PrefabUtility.SaveAsPrefabAsset(dogRoot, $"{Folder}/Dog.prefab");
            Object.DestroyImmediate(dogRoot);

            // The coin the lucky target bends down for: a little bigger than life, and bright, so it catches the eye
            var coin = new GameObject("Coin");
            coin.transform.localScale = new Vector3(0.05f, 0.004f, 0.05f);
            coin.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
            var coinRenderer = coin.AddComponent<MeshRenderer>();
            coinRenderer.sharedMaterial = GetEmissiveMaterial("Comic_Coin", new Color(1f, 0.78f, 0.22f), 1.4f);
            coinRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            PrefabUtility.SaveAsPrefabAsset(coin, $"{Folder}/Coin.prefab");
            Object.DestroyImmediate(coin);

            AssetDatabase.SaveAssets();
            Debug.Log($"[SniperGame] Comic props built in {Folder}");
        }

        static Transform Child(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            Debug.LogError($"[SniperGame] {root.name} has no part called {name}");
            return null;
        }

        /// <summary>One more line on every built Help page that hasn't got it yet.</summary>
        public static void AddSettingsSwitch()
        {
            MenuBuilder.LoadSprites();

            var ui = PrefabUtility.LoadPrefabContents(MenuBuilder.PrefabPath);
            bool added = AddTo(ui);
            if (added) PrefabUtility.SaveAsPrefabAsset(ui, MenuBuilder.PrefabPath);
            PrefabUtility.UnloadPrefabContents(ui);

            var scene = EditorSceneManager.OpenScene(SafehouseBuilder.ScenePath, OpenSceneMode.Single);
            bool inScene = false;
            foreach (var root in scene.GetRootGameObjects()) inScene |= AddTo(root);
            if (inScene) EditorSceneManager.SaveScene(scene);

            Debug.Log($"[SniperGame] Comic moments switch: pause menu {(added ? "added" : "already there")}, safehouse {(inScene ? "added" : "already there")}");
        }

        static bool AddTo(GameObject root)
        {
            bool added = false;
            foreach (var tabs in root.GetComponentsInChildren<SettingsTabs>(true))
            {
                // A card of the scene's own, not one that comes from the GameUI prefab (that one is done in the prefab)
                if (PrefabUtility.IsPartOfPrefabInstance(tabs)) continue;
                foreach (var id in new[] { SettingId.ComicMoments, SettingId.TestMode })
                {
                    var page = tabs.transform.Find(SettingsBinding.TabNames[SettingsBinding.TabOf(id)]);
                    if (page == null) continue;
                    bool has = false;
                    foreach (var row in page.GetComponentsInChildren<SettingRow>(true)) has |= row.Setting == id;
                    if (has) continue;
                    MenuBuilder.SettingLine(page, id);
                    added = true;
                }
            }
            return added;
        }
    }
}
