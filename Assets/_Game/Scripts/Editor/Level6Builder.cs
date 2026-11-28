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
    /// Builds Level 6, "Rain District" (Blackout), as a greybox: a neon-lit street at night in a storm, on
    /// the north bank of a canal. The Informant (yellow umbrella, long dark coat, a limp in his left leg)
    /// waits about 30 s under the café's awning, lit by its sign; another man carries the same yellow
    /// umbrella but walks evenly. Thunder about every 40 s covers a shot. Two positions across the canal:
    /// a neon sign gantry on a rooftop (about 160 m) and an apartment balcony (about 205 m). A taxi waits
    /// at the corner for his getaway.
    /// Menu: SniperGame > Build Level 6 Rain District. Keeps your edits to the level and target data.
    /// </summary>
    public static class Level6Builder
    {
        public const string ScenePath = "Assets/_Game/Scenes/L06_RainDistrict.unity";
        const string NavMeshPath = "Assets/_Game/Scenes/L06_RainDistrict_NavMesh.asset";

        // The street runs along x; the canal is south of it (z 100..140), the café on its north side
        const float Facades = 161f;                                           // the north row of buildings starts here
        // In front of the café, just out from under the awning (its edge is at 157.8 and 1.8 m up): under it, his
        // open yellow umbrella went up through the awning
        internal static readonly Vector3 CafeSpot = new Vector3(0f, 0f, 157.0f);
        static readonly Vector3 TaxiExit = new Vector3(43f, 0.02f, 156.5f);
        static readonly Vector3 GantryEye = new Vector3(-120f, 23.7f, 52f);
        static readonly Vector3 BalconyEye = new Vector3(160f, 16.6f, 31.6f);

        static readonly Color Yellow = new Color(0.98f, 0.82f, 0.18f);
        static readonly Color DarkCoat = new Color(0.16f, 0.16f, 0.20f);

        [MenuItem("SniperGame/Build Level 6 Rain District", priority = 6)]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Everything below loads or creates assets, so it must come after NewScene
            var lightning = LookBuilder.ApplyNight();
            var buildingPrefab = LevelPrefabBuilder.BuildBuilding();
            var exitPrefab = LevelPrefabBuilder.BuildExit();
            var vantagePrefab = LevelPrefabBuilder.BuildVantage();
            var personPrefab = NpcPrefabBuilder.BuildPerson();

            var walkable = BuildDistrict(buildingPrefab, exitPrefab, out var taxiExit, out var cover);
            BakeNavMesh(walkable, NavMeshPath);
            BuildVantagePoints(buildingPrefab, vantagePrefab);
            BuildPeople(personPrefab, taxiExit, cover);

            new GameObject("Alert").AddComponent<AlertManager>();
            SpawnPlayer(endlessSpare: false);
            var dev = GameObject.Find("Dev Tools");
            SetBool(dev.AddComponent<DevAlertReadout>(), "visible", false); // F2 shows it
            NightKitBuilder.Rain();
            NightKitBuilder.Storm(lightning, AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Sfx/thunder.ogg"));
            RainSounds();
            BuildMission();

            PeopleDresser.DressAll(DressCode.Everyday);
            SoundScapes.ApplyFor("L06_RainDistrict"); // this place's echo and extra sounds
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SniperGame] Level 6 greybox built: {ScenePath}");
        }

        // ---------- The district ----------

        internal static Transform BuildDistrict(GameObject buildingPrefab, GameObject exitPrefab, out NpcExit taxiExit, out Transform cover)
        {
            var asphalt = NightKitBuilder.WetGround("Asphalt", new Color(0.10f, 0.10f, 0.12f));
            var paving = NightKitBuilder.WetGround("Paving", new Color(0.13f, 0.13f, 0.15f));
            var stone = GetMaterial("Rain_Stone", new Color(0.30f, 0.30f, 0.33f));
            var facades = new[]
            {
                GetMaterial("Rain_Facade_Brick", new Color(0.42f, 0.28f, 0.26f)),
                GetMaterial("Rain_Facade_Teal", new Color(0.24f, 0.36f, 0.38f)),
                GetMaterial("Rain_Facade_Slate", new Color(0.30f, 0.31f, 0.36f)),
                GetMaterial("Rain_Facade_Ochre", new Color(0.46f, 0.38f, 0.26f))
            };

            var env = new GameObject("Environment").transform;
            // Banks on either side of the canal, the water below
            Ground(env, "North Bank", new Vector3(0f, 0f, 195f), new Vector2(600f, 110f), paving);
            Ground(env, "South Bank", new Vector3(0f, 0f, 25f), new Vector2(600f, 150f), paving);
            Ground(env, "Canal Water", new Vector3(0f, -1.5f, 120f), new Vector2(600f, 40f), CanalWater()); // dark, gently rippling
            foreach (var z in new[] { 100f, 140f })
                Box(env, "Canal Wall", new Vector3(0f, -1f, z), new Vector3(600f, 2f, 0.6f), stone);
            Ground(env, "South Bank Road", new Vector3(0f, 0.01f, 80f), new Vector2(600f, 14f), asphalt);

            // The north row: buildings with lit windows and neon, the café in the middle, an alley at x 22..28
            float x = -110f;
            int i = 0;
            float[] widths = { 16f, 12f, 14f, 18f, 11f, 15f };
            while (x < 110f)
            {
                float w = widths[i % widths.Length];
                if (x < 28f && x + w > 22f) { x = 28f; continue; }                 // leave the alley open
                if (x < 6.6f && x + w > -6.6f) { x = 6.6f; continue; }                // the café goes here (with a gap, so no two walls share a plane and flicker)
                float h = 12f + (i % 3) * 4f;
                NightBuilding(Building(buildingPrefab, env, $"North {i + 1}", new Vector3(x + w / 2f, 0f, Facades + 12f), new Vector3(w, h, 24f), facades[i % facades.Length]),
                    new Vector3(x + w / 2f, 0f, 150f), i);
                x += w + 0.5f;
                i++;
            }
            BuildCafe(env, buildingPrefab);
            // Neon signs on the facades (the models stand out from the wall, over the kit's windows)
            NeonSign(env, "Neon Hotel", "NeonSignOpen", new Vector3(-45f, 7f, Facades - 0.16f), 3f, new Color(0.35f, 0.75f, 1f));
            NeonSign(env, "Neon Noodles", "NeonSignArrow", new Vector3(-20f, 5.5f, Facades - 0.16f), 1.7f, new Color(1f, 0.55f, 0.15f));
            NeonSign(env, "Neon Bar", "NeonSignCup", new Vector3(40f, 6.5f, Facades - 0.16f), 1.6f, new Color(0.75f, 0.35f, 1f));
            NeonSign(env, "Neon Pharmacy", "NeonSignOpen", new Vector3(75f, 5f, Facades - 0.16f), 0.8f, new Color(0.3f, 1f, 0.5f));

            // The south bank: a row of low buildings and the two blocks you shoot from (added with the vantage points)
            for (int s = 0; s < 6; s++)
                NightBuilding(Building(buildingPrefab, env, $"South {s + 1}", new Vector3(-60f + s * 30f, 0f, 25f), new Vector3(24f, 10f + (s % 3) * 3f, 40f), facades[(s + 2) % facades.Length]),
                    new Vector3(-60f + s * 30f, 0f, 80f), 20 + s);
            NightBuilding(Building(buildingPrefab, env, "South West", new Vector3(-175f, 0f, 25f), new Vector3(40f, 14f, 40f), facades[1]), new Vector3(-175f, 0f, 80f), 30);
            BuildSurroundings(buildingPrefab, env, facades, paving);

            // Everything people walk on: the two pavements, the street between them, and the alley
            var walkable = new GameObject("Street (walkable)").transform;
            walkable.SetParent(env);
            Ground(walkable, "South Pavement", new Vector3(0f, 0.02f, 143f), new Vector2(240f, 4f), paving);
            Ground(walkable, "Street", new Vector3(0f, 0.02f, 150f), new Vector2(240f, 10f), asphalt);
            Ground(walkable, "North Pavement", new Vector3(0f, 0.02f, 158f), new Vector2(240f, 6f), paving);
            Ground(walkable, "Alley", new Vector3(25f, 0.02f, 167f), new Vector2(6f, 12f), paving);
            var art = new GameObject("District Art").transform; // models: no colliders, the greybox shapes still block
            art.SetParent(env);
            foreach (var tx in new[] { -3.6f, 3.6f })
            {
                ArtKit.HideKeepCollider(Box(walkable, "Cafe Table", new Vector3(tx, 0.38f, 159.4f), new Vector3(0.8f, 0.38f, 0.8f), GetMaterial("Rain_Table", new Color(0.22f, 0.20f, 0.18f)), PrimitiveType.Cylinder));
                ArtKit.Place("Hotel", "BistroTable", art, new Vector3(tx, 0f, 159.4f), 90f);
            }
            ArtKit.HideKeepCollider(Box(walkable, "Canal Railing", new Vector3(0f, 0.5f, 141.2f), new Vector3(240f, 1f, 0.1f), GetMaterial("Night_LampPost", new Color(0.18f, 0.19f, 0.22f))));
            var railing = new GameObject("Canal Railing (models)");
            for (float rx = -118f; rx <= 118f; rx += 4f) ArtKit.Place("Later", "Railing", railing.transform, new Vector3(rx, 0f, 141.2f));
            ArtKit.Merge(railing, "Assets/_Game/Generated/Rain/L06_CanalRailing.asset", "Canal Railing (models)").transform.SetParent(art, true);
            Object.DestroyImmediate(railing);

            // Lamps along both pavements and the south bank road
            var lamps = new GameObject("Street Lamps").transform;
            lamps.SetParent(env);
            for (float lx = -100f; lx <= 100f; lx += 20f)
            {
                NightKitBuilder.StreetLamp(lamps, new Vector3(lx, 0f, 155.6f));
                NightKitBuilder.StreetLamp(lamps, new Vector3(lx + 10f, 0f, 142f));
            }
            for (float lx = -160f; lx <= 160f; lx += 32f)
                NightKitBuilder.StreetLamp(lamps, new Vector3(lx, 0f, 72f));

            BuildTaxi(env);

            var exits = new GameObject("Exits").transform;
            taxiExit = Exit(exits, "Taxi at the corner", TaxiExit, exitPrefab);
            Exit(exits, "Alley", new Vector3(25f, 0.02f, 171f), exitPrefab);
            Exit(exits, "Hotel door", new Vector3(-45f, 0.02f, Facades - 0.5f), exitPrefab);
            Exit(exits, "Bar door", new Vector3(40f, 0.02f, Facades - 0.5f), exitPrefab);
            Exit(exits, "West end", new Vector3(-112f, 0.02f, 150f), exitPrefab);

            // In the alley, out of sight of both positions across the canal
            cover = new GameObject("Informant Cover (in the alley)").transform;
            cover.position = new Vector3(25f, 0.02f, 168f);
            return walkable;
        }

        /// <summary>
        /// Fills the night city round the canal: streets of Town-kit blocks behind the north row and the south bank,
        /// and along the canal street either side, their windows lit or dark like the rest. TownFill keeps every block
        /// out of both views of the street.
        /// </summary>
        static void BuildSurroundings(GameObject prefab, Transform env, Material[] facades, Material paving)
        {
            // The ground goes on north and south of the canal (the canal's water runs on east and west under the gap)
            Ground(env, "City North", new Vector3(0f, -0.01f, 470f), new Vector2(1400f, 660f), paving);
            Ground(env, "City South", new Vector3(0f, -0.01f, -250f), new Vector2(1400f, 700f), paving);
            Ground(env, "Canal Water (far)", new Vector3(0f, -1.52f, 120f), new Vector2(1400f, 40f), CanalWater());
            var town = new GameObject("City (surroundings)").transform;
            town.SetParent(env);
            var taken = new[]
            {
                new Rect(-700f, 95f, 1400f, 50f),   // the canal
                new Rect(-115f, 140f, 230f, 50f),   // the street, the north row
                new Rect(-200f, -12f, 390f, 66f),   // the south bank's buildings
                new Rect(-700f, 70f, 1400f, 20f)    // the south bank road
            };
            var targets = new List<Vector3>();
            for (float x = -60f; x <= 60f; x += 6f)
                foreach (var z in new[] { 143f, 150f, 157.5f })
                {
                    targets.Add(new Vector3(x, 0.9f, z));
                    targets.Add(new Vector3(x, 1.7f, z));
                }
            var fill = new TownFill(prefab, town, facades, new System.Random(616), new[] { GantryEye, BalconyEye }, targets, taken)
            {
                Dress = (house, kit) => NightGlass(kit, house.name.GetHashCode())
            };
            // Along the canal street, east and west of the north row
            fill.Row("Street Row West", 175f, false, -420f, -118f, 24f, 150f);
            fill.Row("Street Row East", 175f, false, 118f, 420f, 24f, 150f);
            TownFill.Paved(town, "Street (west)", new Vector3(-400f, 0.01f, 150f), new Vector2(560f, 10f), paving);
            TownFill.Paved(town, "Street (east)", new Vector3(400f, 0.01f, 150f), new Vector2(560f, 10f), paving);
            // Behind the north row, and behind the south bank, streets every 52 m
            for (float s = 212f; s < 470f; s += 52f) // out to where the night haze swallows them
            {
                fill.Row($"North Row {s:0} a", s - 13f, false, -420f, 420f, 14f, s);
                fill.Row($"North Row {s:0} b", s + 13f, false, -420f, 420f, 14f, s);
                TownFill.Paved(town, $"North Street {s:0}", new Vector3(0f, 0.01f, s), new Vector2(1200f, 6f), paving);
            }
            fill.Row("South Bank Row West", 25f, false, -420f, -200f, 34f, 80f);
            fill.Row("South Bank Row East", 25f, false, 190f, 420f, 34f, 80f);
            for (float s = -40f; s > -300f; s -= 52f)
            {
                fill.Row($"South Row {s:0} a", s - 13f, false, -420f, 420f, 14f, s);
                fill.Row($"South Row {s:0} b", s + 13f, false, -420f, 420f, 14f, s);
                TownFill.Paved(town, $"South Street {s:0}", new Vector3(0f, 0.01f, s), new Vector2(1200f, 6f), paving);
            }
            Debug.Log($"[SniperGame] Rain city: {fill.Summary}");
        }

        /// <summary>The café: a lit window front, a canvas awning over the pavement, and a pink neon sign that lights the spot below.</summary>
        static void BuildCafe(Transform env, GameObject buildingPrefab)
        {
            var cafe = new GameObject("Cafe").transform;
            cafe.SetParent(env);
            var building = Building(buildingPrefab, cafe, "Cafe Building", new Vector3(0f, 0f, Facades + 12f), new Vector3(12f, 14f, 24f), GetMaterial("Rain_Facade_Cafe", new Color(0.36f, 0.24f, 0.30f)));
            // The kit leaves the ground floor's front to the café's own lit window and door
            NightBuilding(building, new Vector3(0f, 0f, 150f), 99, new[] { new BuildingKit.Opening(new Vector3(0f, 0f, Facades), 12f, 0f, 0.1f) });
            var window = Box(cafe, "Cafe Window (lit)", new Vector3(0f, 1.6f, Facades - 0.04f), new Vector3(9f, 2.2f, 0.06f), GetEmissiveMaterial("Rain_CafeWindow", new Color(1f, 0.78f, 0.52f), 1.6f));
            Object.DestroyImmediate(window.GetComponent<Collider>());
            // (just behind the lit window, not through it, so the two never flicker)
            var front = Box(cafe, "Cafe Front", new Vector3(0f, 1.5f, Facades + 0.12f), new Vector3(12f, 3f, 0.1f), GetMaterial("Rain_Facade_Cafe", new Color(0.36f, 0.24f, 0.30f)));
            Object.DestroyImmediate(front.GetComponent<Collider>());
            // The striped awning over the pavement (the model stretched to the old one's 10 × 3.2 m), the cup sign above
            var awning = ArtKit.Place("Later", "CafeAwning", cafe, new Vector3(0f, -0.2f, Facades), 180f, "Awning");
            awning.transform.localScale = new Vector3(10f / 4.1f, 1f, 3.2f / 1.7f);
            ArtKit.Recolour(awning, "Awning", new Color(0.72f, 0.22f, 0.30f), "Rain");
            NeonSign(cafe, "Neon Cafe", "NeonSignCup", new Vector3(0f, 4.6f, Facades - 0.16f), 1.6f, new Color(1f, 0.35f, 0.65f));

            // The sign's glow on whoever waits under the awning
            var glow = new GameObject("Cafe Sign Light").AddComponent<Light>();
            glow.transform.SetParent(cafe);
            glow.transform.position = new Vector3(0f, 2.4f, 156.8f); // on the street side of him, so his front is lit
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.55f, 0.70f);
            glow.range = 8f;
            glow.intensity = 4f;
            glow.shadows = LightShadows.None;
        }

        /// <summary>
        /// Dresses a block in the Town kit for the night: its facade colour, shop fronts on the street, and its windows
        /// either warmly lit or dark (decided per building, so the street has a lived-in mix).
        /// </summary>
        static void NightBuilding(GameObject block, Vector3 street, int seed, BuildingKit.Opening[] openings = null)
        {
            NightGlass(BuildingKit.Wrap(block, street, openings), seed);
        }

        /// <summary>A dressed building''s windows at night: warmly lit or dark, decided per building.</summary>
        static void NightGlass(GameObject kit, int seed)
        {
            bool lit = new System.Random(seed * 31 + 7).Next(5) < 3;
            SwapMaterial(kit, "Glass", lit ? GetEmissiveMaterial("Rain_KitGlassLit", new Color(1f, 0.78f, 0.50f), 0.9f)
                                           : GetMaterial("Rain_KitGlassDark", new Color(0.10f, 0.13f, 0.18f)));
        }

        /// <summary>A neon sign model on a north-row facade, facing the street, glowing in <paramref name="color"/>.</summary>
        static void NeonSign(Transform parent, string name, string model, Vector3 wallPoint, float scale, Color color)
        {
            var sign = ArtKit.Place("Later", model, parent, wallPoint, 180f, name);
            sign.transform.localScale = Vector3.one * scale;
            SwapMaterial(sign, "Neon", NeonMaterial(color));
            SwapMaterial(sign, "NeonDots", NeonMaterial(Color.Lerp(color, Color.white, 0.4f)));
        }

        static Material NeonMaterial(Color color) => GetEmissiveMaterial($"Neon_{ColorUtility.ToHtmlStringRGB(color)}", color, 4f);

        /// <summary>Gives every renderer under <paramref name="root"/> <paramref name="replacement"/> wherever it used the material named <paramref name="name"/>.</summary>
        static void SwapMaterial(GameObject root, string name, Material replacement)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                    if (mats[m] != null && mats[m].name == name) mats[m] = replacement;
                r.sharedMaterials = mats;
            }
        }

        /// <summary>The canal: the stylised water, very dark, with the moon and lamps glinting on its ripples.</summary>
        static Material CanalWater()
        {
            const string path = "Assets/_Game/Materials/Canal_Water.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) { mat.SetFloat("_Fresnel", 0.12f); return mat; }
            mat = new Material(Shader.Find("SniperGame/Stylized Water"));
            mat.SetColor("_ShallowColor", new Color(0.05f, 0.08f, 0.12f, 0.95f));
            mat.SetColor("_DeepColor", new Color(0.03f, 0.05f, 0.08f, 0.97f));
            mat.SetFloat("_RippleScale", 0.45f);
            mat.SetFloat("_RippleSpeed", 1.2f);
            mat.SetFloat("_WaveHeight", 0f);
            mat.SetFloat("_Glint", 1.6f);
            mat.SetFloat("_Fresnel", 0.12f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>The taxi at the corner kerb; at his escape it drives off east along the street.</summary>
        static void BuildTaxi(Transform env)
        {
            var taxi = VehicleBuilder.Car(env, "Taxi (getaway)", Yellow, suv: false, model: "taxi"); // the taxi model brings its roof sign
            taxi.transform.SetPositionAndRotation(new Vector3(45f, 0f, 153.4f), Quaternion.LookRotation(Vector3.right));
            var getaway = taxi.gameObject.AddComponent<SniperGame.NPC.GetawayVehicle>();
            SetVector3(getaway, "awayDirection", Vector3.right);
            SetFloat(getaway, "topSpeed", 14f);
            SetFloat(getaway, "goneDistance", 180f);
            SetBool(getaway, "bob", false);
        }

        /// <summary>The rooftop with the big neon sign (you lie on its catwalk) and the apartment block with the balcony.</summary>
        internal static void BuildVantagePoints(GameObject buildingPrefab, GameObject prefab)
        {
            var env = GameObject.Find("Environment").transform;
            var steel = GetMaterial("Harbor_Steel", new Color(0.36f, 0.38f, 0.42f));
            float roof = GantryEye.y - 1.7f;
            // The parapet leaves a gap where the catwalk meets the roof's edge, so nothing sits in front of you
            NightBuilding(Building(buildingPrefab, env, "Gantry Building", new Vector3(GantryEye.x, 0f, GantryEye.z - 18f), new Vector3(40f, roof, 40f), GetMaterial("Rain_Facade_Slate", new Color(0.30f, 0.31f, 0.36f))),
                new Vector3(GantryEye.x, 0f, 80f), 40, new[] { new BuildingKit.Opening(new Vector3(GantryEye.x, roof, GantryEye.z + 2f), 18f, roof - 0.1f, roof + 0.1f) });
            foreach (var dx in new[] { -7f, 7f })
                ArtKit.HideKeepCollider(Box(env, "Gantry Post", new Vector3(GantryEye.x + dx, roof + 4f, GantryEye.z - 2.5f), new Vector3(0.4f, 8f, 0.4f), steel));
            // The SignGantry model's frame, its panels glowing neon pink (the old sign's colour)
            var gantry = ArtKit.Place("Later", "SignGantry", env, new Vector3(GantryEye.x, roof, GantryEye.z - 2.5f), 0f, "Gantry Sign");
            SwapMaterial(gantry, "Sign", NeonMaterial(new Color(1f, 0.30f, 0.45f)));
            SwapMaterial(gantry, "SignText", NeonMaterial(new Color(1f, 0.92f, 0.70f)));
            Box(env, "Gantry Catwalk", new Vector3(GantryEye.x, roof + 0.1f, GantryEye.z - 1f), new Vector3(15f, 0.2f, 3f), steel);

            float floor = BalconyEye.y - 1.6f;
            NightBuilding(Building(buildingPrefab, env, "Apartment Block", new Vector3(BalconyEye.x, 0f, 15f), new Vector3(50f, 30f, 30f), GetMaterial("Rain_Facade_Ochre", new Color(0.46f, 0.38f, 0.26f))),
                new Vector3(BalconyEye.x, 0f, 80f), 41);
            ArtKit.HideKeepCollider(Box(env, "Balcony", new Vector3(BalconyEye.x, floor - 0.1f, 31f), new Vector3(6f, 0.2f, 2f), GetMaterial("Rain_Stone", new Color(0.30f, 0.30f, 0.33f))));
            var rail = Box(env, "Balcony Railing", new Vector3(BalconyEye.x, floor + 0.5f, 32f), new Vector3(6f, 1f, 0.06f), steel);
            Object.DestroyImmediate(rail.GetComponent<Collider>()); // a thin rail: you shoot between its bars
            ArtKit.HideKeepCollider(rail);
            // Balconies up the block's canal face (the model, pivot on the wall at the slab's top); yours is the
            // big one in the middle, stretched to the old balcony's 6 × 2 m
            var balconies = new GameObject("Balconies");
            for (float by = 3f; by < 29f; by += 3f)
                for (float bx = BalconyEye.x - 20f; bx <= BalconyEye.x + 20f; bx += 10f)
                {
                    bool yours = Mathf.Approximately(bx, BalconyEye.x) && Mathf.Abs(by - floor) < 0.5f;
                    if ((int)(bx + by * 7f) % 3 == 0 && !yours) continue; // not every flat has one
                    var b = ArtKit.Place("Later", "ApartmentBalcony", balconies.transform, new Vector3(bx, by, 30f));
                    if (yours) b.transform.localScale = new Vector3(2f, 1f, 1.6f);
                }
            ArtKit.Merge(balconies, "Assets/_Game/Generated/Rain/L06_Balconies.asset", "Balconies").transform.SetParent(env, true);
            Object.DestroyImmediate(balconies);
            var windowLit = Box(env, "Balcony Door (lit)", new Vector3(BalconyEye.x, floor + 1.1f, 30.02f), new Vector3(1.4f, 2.2f, 0.04f), GetEmissiveMaterial("Rain_WindowLit", new Color(1f, 0.80f, 0.55f), 1.4f));
            Object.DestroyImmediate(windowLit.GetComponent<Collider>());

            var parent = new GameObject("Vantage Points").transform;
            Point(prefab, parent, "Neon sign gantry", 0, GantryEye, CafeSpot);
            Point(prefab, parent, "Apartment balcony", 1, BalconyEye, CafeSpot);
            WindPropsBuilder.Flag(env, "Gantry Flag", new Vector3(GantryEye.x + 9f, roof, GantryEye.z - 3f), 4f, new Color(0.35f, 0.75f, 1f), 1.1f);
            WindPropsBuilder.DressInModels(env);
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

        // ---------- People ----------

        static void BuildPeople(GameObject personPrefab, NpcExit taxiExit, Transform cover)
        {
            var root = new GameObject("People");
            var routes = new GameObject("Routes").transform;
            routes.SetParent(root.transform);

            // The Informant: along the north pavement, 30 s under the café awning, on east, back along the south side
            var route = Route(routes, "Informant Route",
                (new Vector3(-60f, 0f, 157.5f), 0f, false, Vector3.right),
                (CafeSpot, 30f, true, Vector3.back),                                   // by the café, facing the street
                (new Vector3(55f, 0f, 157.5f), 0f, false, Vector3.right),
                (new Vector3(55f, 0f, 143f), 0f, false, Vector3.back),
                (new Vector3(-60f, 0f, 143f), 0f, false, Vector3.left));
            var informant = Person(personPrefab, root.transform, "The Informant (target)", route);
            var data = informant.AddComponent<TargetData>();
            SetRef(data, "profile", InformantProfile());
            SetRef(data, "cover", cover);
            SetRef(data, "escapeExit", taxiExit);

            // The other yellow umbrella: same coat, walks evenly, waits at the bus stop on the canal side
            var lookalikeRoute = Route(routes, "Yellow Umbrella Route",
                (new Vector3(70f, 0f, 143f), 0f, false, Vector3.left),
                (new Vector3(-30f, 0f, 142.6f), 20f, false, Vector3.forward),
                (new Vector3(-80f, 0f, 157.5f), 0f, false, Vector3.right),
                (new Vector3(20f, 0f, 157.8f), 6f, false, Vector3.back));
            var lookalike = Person(personPrefab, root.transform, "Yellow Umbrella (not him)", lookalikeRoute);
            SetOutfit(lookalike.GetComponent<NpcAppearance>(), new Outfit { jacket = DarkCoat, trousers = new Color(0.12f, 0.12f, 0.14f), umbrella = true, umbrellaColor = Yellow });

            BuildPedestrians(personPrefab, root.transform, 16);
        }

        /// <summary>People along both pavements, most under umbrellas of every colour but yellow (the Informant's).</summary>
        internal static void BuildPedestrians(GameObject personPrefab, Transform root, int count)
        {
            var umbrellas = new[]
            {
                new Color(0.10f, 0.10f, 0.12f), new Color(0.16f, 0.22f, 0.40f), new Color(0.62f, 0.16f, 0.18f),
                new Color(0.20f, 0.42f, 0.30f), new Color(0.80f, 0.82f, 0.86f), new Color(0.45f, 0.25f, 0.50f)
            };
            var coats = new[] { new Color(0.22f, 0.22f, 0.26f), new Color(0.32f, 0.26f, 0.22f), new Color(0.20f, 0.26f, 0.34f), new Color(0.36f, 0.34f, 0.30f) };
            var random = new System.Random(606);
            var spots = new List<Vector3>();
            foreach (var sx in new[] { -90f, -60f, -35f, -12f, 14f, 40f, 65f, 90f })
            {
                spots.Add(new Vector3(sx, 0f, 157.6f));
                spots.Add(new Vector3(sx + 6f, 0f, 143f));
            }
            Crowd(personPrefab, root, "Pedestrian", count, spots, seed: 606, i => new Outfit
            {
                jacket = coats[random.Next(coats.Length)],
                trousers = new Color(0.14f, 0.14f, 0.16f),
                umbrella = random.Next(5) != 0,
                umbrellaColor = umbrellas[random.Next(umbrellas.Length)],
                hat = random.Next(6) == 0 ? HatStyle.Cap : HatStyle.None,
                hatColor = new Color(0.10f, 0.10f, 0.12f)
            });
        }

        static TargetProfile InformantProfile() => LoadOrCreateTargetProfile("Target_Informant", p =>
        {
            p.targetName = "The Informant";
            p.description = "Yellow umbrella, long dark coat, walks with a limp in his left leg. Waits under the café " +
                            "awning, lit by its sign, for about 30 s. Another man carries a yellow umbrella too: watch how they walk.";
            p.jacketColor = DarkCoat;
            p.trousersColor = new Color(0.12f, 0.12f, 0.14f);
            p.wearsHat = false;
            p.umbrella = true;
            p.umbrellaColor = Yellow;
            p.limp = true;
            p.walkSpeed = 1.0f;
            p.accessory = "";
        });

        // ---------- Sound and mission ----------

        internal static void RainSounds()
        {
            var ambience = GameObject.Find("Town Sounds");
            var rain = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Sfx/ambience_rain.ogg");
            if (ambience == null || rain == null) return;
            ambience.name = "Rain Sounds";
            SetRef(ambience.GetComponent<SniperGame.Audio.AmbienceLoop>(), "clip", rain);
        }

        static void BuildMission()
        {
            var level = LoadOrCreateLevel("L06_RainDistrict", l =>
            {
                l.title = "Rain District";
                l.location = "A neon street by the canal";
                l.timeOfDay = "Night, in a storm";
                l.target = InformantProfile();
                l.briefing = "Mara: \"The Informant sells the Broker's names. Two yellow umbrellas on that street tonight; " +
                             "ours limps. Wait for the lightning, count a breath, and the thunder will do the rest.\"";
                l.windSpeed = 3.5f;      // 2–5 m/s
                l.windDirection = 90f;
                l.windGusts = 0.4f;
                l.longShotDistance = 200f;
                l.calmDownSeconds = 45f;
                l.focusTimerSeconds = 300f;
            });
            EnsureChallenges(level, new Challenge { kind = ChallengeKind.ShotUnderThunder }, new Challenge { kind = ChallengeKind.OneBullet });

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
