using System.Collections.Generic;
using System.Linq;
using SniperGame.NPC;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using static SniperGame.Editor.EditorAssetUtil;

namespace SniperGame.Editor
{
    /// <summary>What most people at a place wear (the level builder says which).</summary>
    public enum DressCode
    {
        Everyday, // town, market, streets
        Formal,   // hotel, gala: suits and dresses
        Work      // docks, dam: workwear
    }

    /// <summary>
    /// Gives every person in the open scene a Quaternius character (CC0) in place of the placeholder blocks.
    /// Each level builder calls DressAll just before it saves its scene. Who wears what comes from the
    /// person's role and build-time outfit:
    /// <list type="bullet">
    /// <item>the target: picked by hand per profile (Teo's adventurer jacket, the Buyer's dress);</item>
    /// <item>lookalikes (same jacket colour as a target): the target's body, so only the dossier's tells differ;</item>
    /// <item>a high-vis vest: the Worker outfit, its vest in the outfit's colour; a tie: a suit;</item>
    /// <item>guards and escorts: men in suits;</item>
    /// <item>everyone else: a random mix (about half women) in the level's dress code.</item>
    /// </list>
    /// Colours still come from NpcAppearance at runtime (CharacterModel tints the clothes). The same names
    /// always get the same people. Caps, hard hats, glasses and umbrellas stay the placeholder extras for now.
    /// </summary>
    public static class PeopleDresser
    {
        const string MenPath = "Assets/_Game/Models/People_Quaternius/QuaterniusMen.fbx";
        internal const string WomenPath = "Assets/_Game/Models/People_Quaternius/QuaterniusWomen.fbx";
        const string PersonModelPath = "Assets/_Game/Models/People/Person.fbx"; // our animation clips
        const string GlassesPath = "Assets/_Game/Models/People/Glasses.fbx";
        const string ControllerPath = "Assets/_Game/Animations/People/Person.controller";
        const float MenScale = 0.93f;   // 1.97 m to the top of the hair → about 1.83 m
        const float WomenScale = 0.9f;  // → about 1.76 m

        // Bodies (repeats make a choice more likely)
        static readonly string[] MenEveryday = { "Casual", "Casual", "Casual2", "Casual2", "Farmer", "Adventurer", "Beach", "Punk" };
        static readonly string[] MenFormal = { "Suit", "Suit", "Suit", "Casual2" };
        static readonly string[] MenWork = { "Worker", "Worker", "Farmer", "Casual2" };
        static readonly string[] WomenEveryday = { "Casual", "Casual", "Casual", "Suit", "Formal", "Punk" };
        static readonly string[] WomenFormal = { "Formal", "Formal", "Suit" };
        static readonly string[] WomenWork = { "Worker", "Worker", "Casual" };

        // Heads without hats (hats come from the outfit's extras); a punk head only on a punk
        static readonly string[] MenHeads = { "Casual", "Casual2", "Suit", "Beach", "Adventurer" };
        static readonly string[] WomenHeads = { "Casual", "Formal", "Suit" };

        /// <summary>Targets with their own look: (woman?, body, head, legs). Others get the rules.</summary>
        static readonly Dictionary<string, (bool woman, string body, string head, string legs)> Targets = new()
        {
            { "Target_Kessler", (false, "Casual", "Casual2", "Casual2") }, // red hoodie, long trousers
            { "Target_TeoVarga", (false, "Adventurer", "Casual2", "Adventurer") },
            { "Target_ForemanBrandt", (false, "Worker", "Casual", "Worker") },
            { "Target_VictorLane", (false, "Suit", "Suit", "Suit") },
            { "Target_IlanMoreau", (false, "Suit", "Casual", "Suit") },
            { "Target_Informant", (false, "Suit", "Casual2", "Suit") },
            { "Target_Dealer", (false, "Suit", "Suit", "Suit") },
            { "Target_Buyer", (true, "Formal", "Formal", "Formal") },
            { "Target_Broker", (false, "Suit", "Suit", "Suit") }
        };

        /// <summary>One person's look.</summary>
        struct Look
        {
            public bool woman;
            public string body, head, legs;
        }

        public static void DressAll(DressCode code)
        {
            var controller = Controller();
            var smoke = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimFolder + "Smoke_Adjusted.anim");
            var toast = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimFolder + "RaiseGlass_Adjusted.anim");
            var limp = Clip("Limp");
            var men = AssetDatabase.LoadAssetAtPath<GameObject>(MenPath);
            var women = AssetDatabase.LoadAssetAtPath<GameObject>(WomenPath);

            var people = Object.FindObjectsByType<NpcAppearance>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(p => p.GetComponent<NpcBrain>() != null && p.transform.Find("Model") == null)
                .OrderBy(p => p.name).ToList();

            // Targets first, so their lookalikes can copy them
            var targetLooks = new List<(Color jacket, Look look)>();
            foreach (var person in people)
            {
                var profile = ProfileOf(person);
                if (profile == null) continue;
                var look = Choose(person, profile.Outfit, profile.name, code, null);
                targetLooks.Add((profile.jacketColor, look));
            }

            foreach (var person in people)
            {
                var profile = ProfileOf(person);
                var outfit = profile != null ? profile.Outfit : Preset(person);
                Look? copy = null;
                if (profile == null && outfit.HasValue)
                    foreach (var t in targetLooks)
                        if (Close(outfit.Value.jacket, t.jacket)) copy = t.look;
                var look = Choose(person, outfit, profile != null ? profile.name : null, code, copy);
                bool civilian = profile == null && !outfit.HasValue && !IsGuard(person);
                if (civilian && code == DressCode.Formal) // evening colours, not the everyday pastels
                    GreyboxKit.SetOutfit(person, EveningOutfit(person, targetLooks.Select(t => t.jacket)));
                // Something in the hand: the dossier's accessory, or for some of the crowd a cigarette (with the
                // smoking idle) or, at formal places, a champagne glass (now and then a toast)
                // (the crowd: not a target, a guard or a lookalike, whatever they wear; waiters have their trays)
                bool crowd = profile == null && copy == null && !IsGuard(person) && !IsPolice(person); // (no cigarette or grey hair on duty)
                string prop = profile != null ? PropFor(profile.accessory) : null;
                if (crowd)
                {
                    double roll = Random(person, "idle").NextDouble();
                    if (roll < 0.1) prop = "Cigarette";
                    else if (code == DressCode.Formal && roll < 0.55 && !person.name.StartsWith("Waiter")) prop = "ChampagneGlass";
                }
                var idle = prop == "Cigarette" ? smoke : prop == "ChampagneGlass" ? toast : null;
                // White hair where the dossier says so; grey on a few of the crowd
                Color hair = profile != null && TargetHair.TryGetValue(profile.name, out var h) ? h
                    : crowd && Random(person, "hair").NextDouble() < 0.12 ? new Color(0.72f, 0.71f, 0.69f) : Color.clear;
                Dress(person, look, look.woman ? women : men, controller, idle, limp, prop, hair);
            }
        }

        /// <summary>The model in Models/People for a dossier's accessory (some, like Teo's package, have none).</summary>
        static string PropFor(string accessory)
        {
            string a = (accessory ?? "").ToLowerInvariant();
            return a.Contains("clipboard") ? "Clipboard" : a.Contains("cane") ? "Cane"
                : a.Contains("cigarette") ? "Cigarette" : a.Contains("champagne") ? "ChampagneGlass" : null;
        }

        /// <summary>Hair colours from the dossiers (the Broker's white hair, which the greybox showed as a white cap).</summary>
        static readonly Dictionary<string, Color> TargetHair = new()
        {
            { "Target_Broker", new Color(0.93f, 0.92f, 0.89f) }
        };

        /// <summary>How each hand prop sits relative to the hand bone (the wrist): a little lower, in the palm; the cane a bit shorter.</summary>
        static readonly Dictionary<string, (Vector3 offset, float scale)> Props = new()
        {
            { "Clipboard", (new Vector3(0f, -0.05f, 0.02f), 0.9f) },
            { "Cane", (new Vector3(0f, -0.05f, 0.02f), 1.05f) }, // tip on the ground under a hanging hand
            { "Cigarette", (new Vector3(0f, -0.06f, 0.05f), 1f) },
            { "ChampagneGlass", (new Vector3(0f, -0.09f, 0.04f), 1f) }
        };

        // Suits and dresses for the hotel and the gala; colours near a target's are left out so nobody is mistaken for him
        static readonly Color[] Evening =
        {
            new Color(0.22f, 0.22f, 0.24f), new Color(0.10f, 0.10f, 0.11f), new Color(0.62f, 0.62f, 0.64f),
            new Color(0.42f, 0.24f, 0.38f), new Color(0.16f, 0.40f, 0.30f), new Color(0.86f, 0.78f, 0.60f),
            new Color(0.32f, 0.38f, 0.48f), new Color(0.90f, 0.86f, 0.76f)
        };

        static Outfit EveningOutfit(Component person, IEnumerable<Color> targetJackets)
        {
            var allowed = Evening.Where(c => targetJackets.All(t => Mathf.Abs(c.r - t.r) + Mathf.Abs(c.g - t.g) + Mathf.Abs(c.b - t.b) > 0.3f)).ToArray();
            var random = Random(person, "evening");
            return new Outfit
            {
                jacket = allowed[random.Next(allowed.Length)],
                trousers = random.NextDouble() < 0.7 ? new Color(0.12f, 0.12f, 0.14f) : new Color(0.24f, 0.24f, 0.26f)
            };
        }

        static TargetProfile ProfileOf(Component person)
        {
            var data = person.GetComponent<TargetData>();
            return data != null ? data.Profile : null;
        }

        /// <summary>The outfit a level builder set on this person, or null for a random everyday one.</summary>
        static Outfit? Preset(NpcAppearance person)
        {
            var so = new SerializedObject(person);
            if (!so.FindProperty("usePreset").boolValue) return null;
            var p = so.FindProperty("preset");
            return new Outfit
            {
                jacket = p.FindPropertyRelative("jacket").colorValue,
                trousers = p.FindPropertyRelative("trousers").colorValue,
                hat = (HatStyle)p.FindPropertyRelative("hat").enumValueIndex,
                backpack = p.FindPropertyRelative("backpack").boolValue,
                vest = p.FindPropertyRelative("vest").boolValue,
                tie = p.FindPropertyRelative("tie").boolValue
            };
        }

        static bool IsGuard(Component person) => person.GetComponent<Guard>() != null || person.GetComponent<Escort>() != null;

        static bool IsPolice(Component person) => person.name.StartsWith("Police");

        /// <summary>The police uniform: a mid-blue shirt under the black vest, and navy trousers. No cap.</summary>
        internal static readonly Color PoliceShirt = new Color(0.30f, 0.44f, 0.68f), PoliceNavy = new Color(0.12f, 0.16f, 0.28f);

        /// <summary>
        /// Dresses the police again in the scenes already built (the Mountain Pass and its daily contract), after a
        /// change to what they wear, without rebuilding the levels.
        /// </summary>
        [MenuItem("SniperGame/Setup/Police Uniforms In Built Scenes")]
        public static string RedressPolice()
        {
            var log = new System.Text.StringBuilder();
            foreach (var entry in EditorBuildSettings.scenes)
            {
                if (!System.IO.File.ReadAllText(entry.path).Contains("Police Officer")) continue;
                var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(entry.path);
                int count = 0;
                foreach (var person in Object.FindObjectsByType<NpcAppearance>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (!IsPolice(person) || !Undress(person)) continue;
                    count++;
                    // The uniform's colours, as Level5Builder.BuildPolice now sets them
                    var so = new SerializedObject(person);
                    var preset = so.FindProperty("preset");
                    preset.FindPropertyRelative("jacket").colorValue = PoliceShirt;
                    preset.FindPropertyRelative("trousers").colorValue = PoliceNavy;
                    preset.FindPropertyRelative("hat").enumValueIndex = (int)HatStyle.None; // bare-headed
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                if (count == 0) continue;
                DressAll(DressCode.Everyday); // dresses whoever has no model: only them
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
                log.AppendLine($"{scene.name}: {count}");
            }
            return log.ToString();
        }

        /// <summary>
        /// Takes a dressed person back to the placeholder figure, so that <see cref="DressAll"/> dresses them afresh:
        /// the model goes (and the mouth on its head with it), so does a hand prop, and the umbrella goes back to
        /// how the placeholder had it. The hats, glasses and hitboxes are simply fitted again.
        /// </summary>
        static bool Undress(NpcAppearance person)
        {
            var root = person.transform;
            var model = root.Find("Model");
            if (model == null) return false;
            Object.DestroyImmediate(model.gameObject);
            for (int i = root.childCount - 1; i >= 0; i--)
                if (root.GetChild(i).name.StartsWith("Prop ")) Object.DestroyImmediate(root.GetChild(i).gameObject);

            var umbrella = root.Find("Umbrella");
            if (umbrella != null && umbrella.Find("Canopy (model)") != null)
            {
                foreach (var part in new[] { "Canopy (model)", "Handle (model)" })
                    if (umbrella.Find(part) != null) Object.DestroyImmediate(umbrella.Find(part).gameObject);
                Vector3 grip = umbrella.localPosition; // FitExtras moved its origin to the grip; put it back
                foreach (Transform part in umbrella) part.localPosition += grip;
                umbrella.localPosition = Vector3.zero;
            }
            return true;
        }

        static Look Choose(NpcAppearance person, Outfit? outfit, string profileName, DressCode code, Look? copy)
        {
            var random = Random(person, "look");
            var look = new Look();
            if (profileName != null && Targets.TryGetValue(profileName, out var set))
            {
                look.woman = set.woman;
                look.body = set.body;
                look.head = set.head;
                look.legs = set.legs;
                return look;
            }

            bool guard = IsGuard(person);
            double womanChance = guard ? 0 : code == DressCode.Work ? 0.25 : 0.5;
            look.woman = copy?.woman ?? random.NextDouble() < womanChance;
            if (copy.HasValue) look.body = copy.Value.body;
            else if (outfit.HasValue && outfit.Value.vest) look.body = "Worker";
            else if ((outfit.HasValue && outfit.Value.tie) || guard) look.body = "Suit";
            else look.body = Pick(random, look.woman
                ? code == DressCode.Formal ? WomenFormal : code == DressCode.Work ? WomenWork : WomenEveryday
                : code == DressCode.Formal ? MenFormal : code == DressCode.Work ? MenWork : MenEveryday);

            look.head = look.body == "Punk" ? "Punk" : Pick(random, look.woman ? WomenHeads : MenHeads);
            // The women's punk outfit (half a crop top over a bare middle) read as broken clothes: she keeps the
            // hair and wears everyday things (ClothesFix does the same for the scenes already built)
            if (look.woman && look.body == "Punk") look.body = "Casual";
            // The police: a uniform, not whatever the crowd drew (one officer had a mohawk under her cap). The cast's
            // own security outfits (a shirt under a black vest, uniform trousers, boots) and a head with short,
            // tidy hair that a cap sits on properly
            if (IsPolice(person))
            {
                look.body = look.woman ? "Soldier" : "Swat";
                look.head = look.woman ? "Soldier" : "Suit";
            }
            if (copy.HasValue && person.GetComponent<Decoy>() != null) look.head = copy.Value.head; // a body double has his face too
            // Matching trousers mostly; now and then everyday men mix them (never under a dress)
            look.legs = look.body;
            if (!look.woman && code == DressCode.Everyday && !copy.HasValue && !IsPolice(person) && random.NextDouble() < 0.3)
                look.legs = Pick(random, new[] { "Casual", "Casual2", "Adventurer", "Worker" });
            return look;
        }

        /// <summary>Puts the chosen parts inside the person, removes the rest, and sets up CharacterModel.</summary>
        static void Dress(NpcAppearance person, Look look, GameObject prefab, RuntimeAnimatorController controller,
                          AnimationClip idle, AnimationClip limp, string prop, Color hairColor)
        {
            var root = person.gameObject;
            if (PrefabUtility.IsPartOfPrefabInstance(root)) // so extras can move onto the model's bones
                PrefabUtility.UnpackPrefabInstance(PrefabUtility.GetOutermostPrefabInstanceRoot(root), PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);

            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one * (look.woman ? WomenScale : MenScale);
            var animator = model.GetComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            var keep = new HashSet<string> { look.head + "_Head", look.body + "_Body", look.legs + "_Legs", look.legs + "_Pants", look.legs + "_Feet", "Backpack" };
            var parts = new Dictionary<string, SkinnedMeshRenderer>();
            foreach (var part in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!keep.Contains(part.name)) { Object.DestroyImmediate(part.gameObject); continue; }
                parts[part.name.Contains('_') ? part.name.Substring(part.name.IndexOf('_') + 1) : part.name] = part;
            }
            var body = Find(parts, "Body");
            var legs = Find(parts, "Legs") ?? Find(parts, "Pants");
            var bag = Find(parts, "Backpack");

            var view = root.GetComponent<CharacterModel>();
            if (view == null) view = root.AddComponent<CharacterModel>();
            SetRef(view, "model", animator);
            SetRef(view, "idleOverride", idle);
            SetRef(view, "limpWalk", limp);
            SetRef(view, "sitIdle", Clip("Sit")); // while riding in a car

            // The hair (every head's hair materials), tinted at runtime when a colour is set
            var headPart = Find(parts, "Head");
            var hairSlots = new List<(Renderer, int)>();
            if (headPart != null)
                for (int i = 0; i < headPart.sharedMaterials.Length && i < headPart.sharedMesh.subMeshCount; i++)
                    if (headPart.sharedMaterials[i] != null && headPart.sharedMaterials[i].name.StartsWith("Hair") && headPart.sharedMesh.GetSubMesh(i).indexCount > 0)
                        hairSlots.Add((headPart, i));
            SetTintList(view, "hair", hairSlots);
            var so = new SerializedObject(view);
            so.FindProperty("hairColor").colorValue = hairColor;
            so.ApplyModifiedPropertiesWithoutUndo();

            // A prop in the right hand (from the art set; no collider, so it never stops a bullet)
            if (prop != null)
            {
                var item = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Models/People/{prop}.fbx"), root.transform);
                PrefabUtility.UnpackPrefabInstance(item, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                item.name = "Prop " + prop;
                foreach (var c in item.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                var (offset, scale) = Props[prop];
                item.transform.localScale = Vector3.one * scale;
                SetRef(view, "handProp", item.transform);
                so = new SerializedObject(view);
                so.FindProperty("handPropOffset").vector3Value = offset;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            SetTints(view, "jacket", body, Biggest(body, "Skin", "Hair", "Eye", "Tie", "Worker_Vest"));
            SetTints(view, "trousers", legs, Biggest(legs, "Skin", "Hair"));
            SetTints(view, "vest", body, Named(body, "Worker_Vest"));
            SetTints(view, "tie", body, Named(body, "Tie"));
            if (IsPolice(person))
            {
                // The uniform's colour goes on the cloth (the "Swat" material); the vest and the boots stay black
                if (Named(body, "Swat") >= 0) SetTints(view, "jacket", body, Named(body, "Swat"));
                if (Named(legs, "Swat") >= 0) SetTints(view, "trousers", legs, Named(legs, "Swat"));
            }
            SetRef(view, "backpack", bag != null ? bag.gameObject : null);
            SetTints(view, "backpackTint", bag, Biggest(bag));

            // Extras the model draws itself (the men's backpack part, the Worker's vest, the suit's tie)
            var hide = new List<Object>();
            if (hairColor.a > 0f && hairColor.r > 0.85f) hide.Add(Child(root, "Cap")); // the greybox's stand-in for white hair
            if (bag != null) hide.Add(Child(root, "Backpack"));
            if (Named(body, "Worker_Vest") >= 0) hide.Add(Child(root, "High-vis Vest"));
            if (Named(body, "Tie") >= 0) hide.Add(Child(root, "Tie"));
            SetRefArray(view, "alsoHide", hide.Where(h => h != null).ToArray());

            FitExtras(view, root.transform, model.transform, animator.avatar, Find(parts, "Head"), body);
            ClothesFix.Fix(view); // real models for the backpack, cap and tie stand-ins, whole trousers, and a mouth
        }

        // ---------- Extras on the model ----------

        /// <summary>
        /// Moves and sizes the placeholder extras to this model (measured in its rest pose) and makes each one
        /// follow a bone: hats and glasses the head, a tie, vest or bag the chest. The umbrella's origin moves
        /// to its grip, for the right hand. Each extra is mapped by one point on the placeholder figure
        /// (the top of its head, its eyes, the front of its collar...) to the same point on the model.
        /// </summary>
        static void FitExtras(CharacterModel view, Transform root, Transform model, Avatar avatar, SkinnedMeshRenderer head, SkinnedMeshRenderer body)
        {
            var headBone = Bone(model, avatar, "Head");
            var chestBone = Bone(model, avatar, "UpperChest") ?? Bone(model, avatar, "Chest");
            float neckY = root.InverseTransformPoint(Bone(model, avatar, "Neck").position).y;
            float hipsY = root.InverseTransformPoint(Bone(model, avatar, "Hips").position).y;

            var headPoints = Points(head, root);
            var headBox = Box(headPoints);
            var eyes = Points(head, root, Named(head, "Eye"));
            Vector3 eye = eyes.Count > 0 ? new Vector3(headBox.center.x, eyes.Average(p => p.y), eyes.Max(p => p.z)) : headBox.center + Vector3.forward * headBox.extents.z;

            // The torso at the collar (below the neck) and at the chest (below the armpits, clear of the T-posed arms)
            var bodyPoints = Points(body, root);
            var collar = bodyPoints.Where(p => Mathf.Abs(p.x) < 0.08f && p.y > neckY - 0.3f && p.y < neckY - 0.06f).ToList();
            var chest = bodyPoints.Where(p => p.y > neckY - 0.45f && p.y < neckY - 0.25f && Mathf.Abs(p.x) < 0.3f).ToList();
            float collarFront = collar.Count > 0 ? collar.Max(p => p.z) : 0.12f;
            float chestFront = chest.Count > 0 ? chest.Max(p => p.z) : 0.12f;
            float chestBack = chest.Count > 0 ? chest.Min(p => p.z) : -0.12f;
            float chestWidth = chest.Count > 0 ? chest.Max(p => Mathf.Abs(p.x)) * 2f : 0.4f;

            var followers = new List<CharacterModel.Follower>();
            void Fit(string name, Transform bone, Vector3 from, Vector3 to, Vector3 scale)
            {
                var item = root.Find(name);
                if (item == null || bone == null) return;
                item.localScale = scale;
                item.localPosition = to - Vector3.Scale(scale, from);
                item.localRotation = Quaternion.identity;
                followers.Add(new CharacterModel.Follower
                {
                    item = item,
                    bone = bone,
                    position = bone.InverseTransformPoint(item.position),
                    rotation = Quaternion.Inverse(bone.rotation) * item.rotation
                });
            }

            // Real frames (the art set's Glasses model) in place of the placeholder's black bar, as wide as the face
            // at the eyes; set so the front of the lenses lands where the bar was, then fitted like the rest
            var glasses = root.Find("Glasses");
            if (glasses != null)
            {
                var faceAtEyes = headPoints.Where(p => Mathf.Abs(p.y - eye.y) < 0.03f).ToList();
                float faceWidth = faceAtEyes.Count > 0 ? faceAtEyes.Max(p => p.x) - faceAtEyes.Min(p => p.x) : 0.2f;
                for (int i = glasses.childCount - 1; i >= 0; i--) Object.DestroyImmediate(glasses.GetChild(i).gameObject);
                var frames = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GlassesPath), glasses);
                PrefabUtility.UnpackPrefabInstance(frames, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                float k = faceWidth * 1.08f / (0.26f * 0.85f); // 0.26 m wide model, inside a group scaled 0.85 below
                frames.transform.localScale = Vector3.one * k;
                frames.transform.localPosition = new Vector3(0f, 1.65f, 0.135f) - new Vector3(0f, 0.02f, 0.149f) * k; // lens front: (0, 0.02, 0.149) on the model

                // Sunglasses for bodyguards and for a target whose dossier says so (Moreau)
                var profile = ProfileOf(root);
                bool dark = IsGuard(root) || (profile != null && profile.description.ToLowerInvariant().Contains("sunglasses"));
                if (dark)
                    foreach (var r in frames.GetComponentsInChildren<Renderer>())
                    {
                        var mats = r.sharedMaterials;
                        for (int i = 0; i < mats.Length; i++)
                            if (mats[i] != null && mats[i].name.StartsWith("Lens")) mats[i] = GetMaterial("People_SunglassLens", new Color(0.08f, 0.08f, 0.10f));
                        r.sharedMaterials = mats;
                    }
            }

            float hatSize = Mathf.Clamp(headBox.size.x / 0.26f, 0.85f, 1.4f);
            // Placeholder points: top of the head (0, 1.75, 0), eyes (0, 1.65, 0.135), collar (0, 1.43, 0.15),
            // middle of the body (0, 1.16, 0), back of the body (0, 1.18, -0.14)
            Fit("Cap", headBone, new Vector3(0f, 1.75f, 0f), new Vector3(headBox.center.x, headBox.max.y - 0.03f, headBox.center.z), Vector3.one * hatSize);
            Fit("Hard Hat", headBone, new Vector3(0f, 1.75f, 0f), new Vector3(headBox.center.x, headBox.max.y - 0.02f, headBox.center.z), Vector3.one * hatSize);
            Fit("Glasses", headBone, new Vector3(0f, 1.65f, 0.135f), eye + Vector3.forward * 0.012f, Vector3.one * 0.85f);
            Fit("Tie", chestBone, new Vector3(0f, 1.43f, 0.15f), new Vector3(0f, neckY - 0.05f, collarFront + 0.005f), Vector3.one * 0.85f);
            Fit("High-vis Vest", chestBone, new Vector3(0f, 1.16f, 0f), new Vector3(0f, (neckY + hipsY) * 0.5f, (chestFront + chestBack) * 0.5f),
                new Vector3(chestWidth * 1.15f / 0.5f, (neckY - hipsY) * 1.05f / 0.6f, (chestFront - chestBack) * 1.2f / 0.32f));
            Fit("Backpack", chestBone, new Vector3(0f, 1.18f, -0.14f), new Vector3(0f, neckY - 0.27f, chestBack - 0.005f), Vector3.one * 0.85f);
            // The hitboxes too (the placeholder's own parts, which keep their names and colliders)
            var faceRow = headPoints.Where(p => Mathf.Abs(p.y - eye.y) < 0.03f).ToList();
            float face = faceRow.Count > 0 ? faceRow.Max(p => p.x) - faceRow.Min(p => p.x) : 0.2f;
            FitHitboxes(root, model, avatar, eye, face, neckY, hipsY, chestFront, chestBack, chestWidth, headBone, chestBone, followers);
            SetFollowers(view, followers);

            // The umbrella: move its origin to the grip (low on the handle, which runs 1.05–2.05) so the right hand can hold it there
            var umbrella = root.Find("Umbrella");
            if (umbrella == null) return;
            var grip = new Vector3(0.22f, 1.25f, 0.12f);
            foreach (Transform part in umbrella) part.localPosition -= grip;
            umbrella.localPosition = grip;
            SetRef(view, "umbrella", umbrella);

            // What you see: the Umbrella model (ribbed canopy, wooden handle, hooked grip; its origin is the grip) in
            // place of the placeholder ball on a stick. Its canopy is a part of its own, so the outfit tints only that
            foreach (Transform part in umbrella)
                foreach (var r in part.GetComponentsInChildren<Renderer>(true)) Object.DestroyImmediate(r);
            var (canopy, handle) = UmbrellaParts();
            var canopyRenderer = UmbrellaPart(umbrella, "Canopy (model)", canopy.mesh, canopy.materials);
            UmbrellaPart(umbrella, "Handle (model)", handle.mesh, handle.materials);
            SetRefArray(root.GetComponent<NpcAppearance>(), "umbrellaRenderers", new Object[] { canopyRenderer });
        }

        const float UmbrellaScale = 0.9f; // the canopy a metre across and just above the head, the arm held up

        static Renderer UmbrellaPart(Transform umbrella, string name, Mesh mesh, Material[] materials)
        {
            var part = new GameObject(name);
            part.transform.SetParent(umbrella, false);
            part.transform.localScale = Vector3.one * UmbrellaScale;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = part.AddComponent<MeshRenderer>();
            r.sharedMaterials = materials;
            return r;
        }

        /// <summary>
        /// The Umbrella model split in two (saved under Generated/People, keeping their ids): the canopy with the band
        /// round its edge, which each person's colour tints, and the rest in its own colours (the wooden J handle, the
        /// metal shaft and rib tips), one sub-mesh each.
        /// </summary>
        static ((Mesh mesh, Material[] materials) canopy, (Mesh mesh, Material[] materials) rest) UmbrellaParts()
        {
            var model = ArtKit.Model("People", "Umbrella");
            var filter = model.GetComponentInChildren<MeshFilter>();
            var materials = filter.GetComponent<MeshRenderer>().sharedMaterials;
            var source = filter.sharedMesh;
            int Index(string n) => System.Array.FindIndex(materials, m => m != null && m.name == n);
            Mesh NewMesh(string file)
            {
                var mesh = new Mesh { name = "Umbrella " + file };
                mesh.SetVertices(source.vertices);
                mesh.SetNormals(source.normals);
                if (source.uv.Length > 0) mesh.SetUVs(0, source.uv);
                return mesh;
            }

            // The canopy and the band round its edge are one piece, in the person's umbrella colour (the colours
            // stay as they were; the user wanted the new shape, not new colours)
            var canopy = NewMesh("Umbrella");
            canopy.SetTriangles(new[] { "Umbrella", "UmbrellaTrim" }.Where(n => Index(n) >= 0).SelectMany(n => source.GetTriangles(Index(n))).ToArray(), 0);
            canopy.RecalculateBounds();

            // The wooden handle and the metal shaft and rib tips, one sub-mesh each
            var parts = new[] { "UmbrellaHandle", "UmbrellaShaft" }.Where(n => Index(n) >= 0).ToArray();
            var rest = NewMesh("UmbrellaHandle");
            rest.subMeshCount = parts.Length;
            for (int s = 0; s < parts.Length; s++) rest.SetTriangles(source.GetTriangles(Index(parts[s])), s);
            rest.RecalculateBounds();

            return ((ArtKit.SaveMesh(canopy, "Assets/_Game/Generated/People/Umbrella_Umbrella.asset"), new[] { materials[Index("Umbrella")] }),
                    (ArtKit.SaveMesh(rest, "Assets/_Game/Generated/People/Umbrella_UmbrellaHandle.asset"), parts.Select(n => materials[Index(n)]).ToArray()));
        }

        /// <summary>
        /// The new umbrella in every built scene without rebuilding them: the two meshes are saved again (same ids, so
        /// every umbrella picks them up) and each umbrella's handle part gets its two colours (wood and metal).
        /// </summary>
        [MenuItem("SniperGame/Setup/Umbrella Model In Built Scenes")]
        public static string RefreshUmbrellasEverywhere()
        {
            var (_, rest) = UmbrellaParts();
            AssetDatabase.SaveAssets();
            var log = new System.Text.StringBuilder();
            foreach (var entry in EditorBuildSettings.scenes)
            {
                var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(entry.path);
                int n = 0;
                foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (r.name == "Handle (model)" && r.transform.parent != null && r.transform.parent.name == "Umbrella")
                    {
                        r.sharedMaterials = rest.materials;
                        n++;
                    }
                if (n == 0) continue;
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
                log.AppendLine($"{scene.name}: {n}");
            }
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
            return log.ToString();
        }

        /// <summary>
        /// Fits the hitboxes to the model's skeleton (in its rest pose) and makes them follow it, so a bullet hits
        /// what the player sees: a sphere around the skull on the head bone, a capsule from hips to neck on the chest,
        /// and a capsule for each upper arm, forearm, thigh and shin on its own bone (the placeholder's arm and leg
        /// become the upper arm and thigh; the forearms and shins are added, as limbs too).
        /// </summary>
        static void FitHitboxes(Transform root, Transform model, Avatar avatar, Vector3 eye, float faceWidth, float neckY, float hipsY,
            float chestFront, float chestBack, float chestWidth, Transform headBone, Transform chestBone, List<CharacterModel.Follower> followers)
        {
            Vector3 At(string bone) => root.InverseTransformPoint(Bone(model, avatar, bone).position);
            void Place(string name, Transform bone, Vector3 position, Quaternion rotation, Vector3 scale)
            {
                var part = root.Find(name);
                if (part == null || bone == null) return;
                part.localPosition = position;
                part.localRotation = rotation;
                part.localScale = scale;
                followers.Add(new CharacterModel.Follower
                {
                    item = part,
                    bone = bone,
                    position = bone.InverseTransformPoint(part.position),
                    rotation = Quaternion.Inverse(bone.rotation) * part.rotation
                });
            }
            // A capsule (the primitive is 2 m long on its Y axis, 1 m across) from a to b
            void Limb(string name, string bone, Vector3 a, Vector3 b, float thickness) =>
                Place(name, Bone(model, avatar, bone), (a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, b - a),
                    new Vector3(thickness, (b - a).magnitude * 0.5f + thickness * 0.25f, thickness));

            // The skull: centred a little below the eyes and behind them (not the hair, which a bullet would pass)
            float radius = Mathf.Clamp(faceWidth * 0.58f, 0.1f, 0.14f);
            Place("Head", headBone, new Vector3(eye.x, eye.y - 0.02f, eye.z - radius * 0.9f), Quaternion.identity, Vector3.one * radius * 2f);
            Place("Body", chestBone, new Vector3(0f, (hipsY + neckY) * 0.5f, (chestFront + chestBack) * 0.5f), Quaternion.identity,
                new Vector3(chestWidth, (neckY - hipsY) * 0.5f, chestFront - chestBack));
            foreach (var side in new[] { "Left", "Right" })
            {
                Vector3 shoulder = At(side + "UpperArm"), elbow = At(side + "LowerArm"), hand = At(side + "Hand");
                Limb(side + " Arm", side + "UpperArm", shoulder, elbow, 0.11f);
                Limb(AddLimb(root, side + " Forearm", side + " Arm"), side + "LowerArm", elbow, hand, 0.09f);
                Vector3 hip = At(side + "UpperLeg"), knee = At(side + "LowerLeg"), ankle = At(side + "Foot");
                Limb(side + " Leg", side + "UpperLeg", hip, knee, 0.16f);
                Limb(AddLimb(root, side + " Shin", side + " Leg"), side + "LowerLeg", knee, ankle, 0.12f);
            }
        }

        /// <summary>A new limb hitbox like <paramref name="like"/> (capsule, collider, Hitbox), unless it's there already; returns its name.</summary>
        static string AddLimb(Transform root, string name, string like)
        {
            if (root.Find(name) != null) return name;
            var original = root.Find(like);
            var part = Object.Instantiate(original.gameObject, root);
            part.name = name;
            return name;
        }

        static void SetFollowers(CharacterModel view, List<CharacterModel.Follower> followers)
        {
            var so = new SerializedObject(view);
            var list = so.FindProperty("followers");
            list.arraySize = followers.Count;
            for (int i = 0; i < followers.Count; i++)
            {
                var f = list.GetArrayElementAtIndex(i);
                f.FindPropertyRelative("item").objectReferenceValue = followers[i].item;
                f.FindPropertyRelative("bone").objectReferenceValue = followers[i].bone;
                f.FindPropertyRelative("position").vector3Value = followers[i].position;
                f.FindPropertyRelative("rotation").quaternionValue = followers[i].rotation;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The part's vertices in its rest pose, in the person's space; only one material's if <paramref name="slot"/> ≥ 0.</summary>
        static List<Vector3> Points(SkinnedMeshRenderer part, Transform root, int slot = -1)
        {
            var points = new List<Vector3>();
            if (part == null) return points;
            var baked = new Mesh();
            // Baked without the transform's scale, the points already have the model's size (they come from the scaled
            // bones), so only the part's position and rotation are added (checked against the renderer's bounds)
            part.BakeMesh(baked, false);
            var verts = baked.vertices;
            IEnumerable<int> which = slot >= 0 && slot < baked.subMeshCount ? baked.GetIndices(slot).Distinct() : Enumerable.Range(0, verts.Length);
            foreach (int i in which)
                points.Add(root.InverseTransformPoint(part.transform.position + part.transform.rotation * verts[i]));
            Object.DestroyImmediate(baked);
            return points;
        }

        static Bounds Box(List<Vector3> points)
        {
            var box = new Bounds(points[0], Vector3.zero);
            foreach (var p in points) box.Encapsulate(p);
            return box;
        }

        // ---------- Seated figures (drivers) ----------

        /// <summary>
        /// A Quaternius man sitting (our Sit clip) with his feet at <paramref name="feet"/>, in the parent's space: a
        /// car's driver. Only scenery: no brain, no hitboxes. The Sit clip keeps the head at standing height, so the
        /// cars' seat markers (feet just below the ground) put his head and shoulders in the windows.
        /// </summary>
        public static GameObject SeatedFigure(Transform parent, Vector3 feet, int seed)
        {
            var random = new System.Random(seed);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MenPath), parent);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Driver";
            model.transform.localPosition = feet;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one * MenScale;
            string head = Pick(random, MenHeads), body = Pick(random, new[] { "Casual", "Casual2", "Suit", "Worker" });
            foreach (var part in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (part.name != head + "_Head" && part.name != body + "_Body" && part.name != body + "_Legs" && part.name != body + "_Feet")
                    Object.DestroyImmediate(part.gameObject);
            var animator = model.GetComponent<Animator>();
            animator.runtimeAnimatorController = SittingController();
            animator.applyRootMotion = false;
            return model;
        }

        /// <summary>One looping state: the Sit clip. Made once and kept.</summary>
        static AnimatorController SittingController()
        {
            const string path = AnimFolder + "Sitting.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller != null) return controller;
            controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.layers[0].stateMachine.AddState("Sit").motion = Clip("Sit");
            AssetDatabase.SaveAssets();
            return controller;
        }

        // ---------- Helpers ----------

        /// <summary>
        /// The idle / walk / run blend ("Move": 0, 1, 2) on our Person.fbx clips, plus an "Arm Up" layer (right arm
        /// only, weight 0 until CharacterModel raises it for an umbrella). Made once and kept: scenes refer to it.
        /// </summary>
        public static AnimatorController Controller()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
                controller.AddParameter("Move", AnimatorControllerParameterType.Float);
                var state = controller.CreateBlendTreeInController("Locomotion", out var tree);
                tree.blendParameter = "Move";
                tree.useAutomaticThresholds = false;
                tree.AddChild(Clip("Idle"), 0f);
                tree.AddChild(Clip("Walk"), 1f);
                tree.AddChild(Clip("Run"), 2f);
                controller.layers[0].stateMachine.defaultState = state;
            }
            var hold = HoldUpClip();
            if (controller.layers.Length < 2) AddArmUpLayer(controller, hold);
            AddFallState(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        /// <summary>The "Fall" state (our Fall clip, played once and held on its last frame), which CharacterModel plays when shot.</summary>
        static void AddFallState(AnimatorController controller)
        {
            BakeFallIntoPose();
            var machine = controller.layers[0].stateMachine;
            foreach (var child in machine.states)
                if (child.state.name == "Fall") return;
            var fall = machine.AddState("Fall", new Vector3(300f, 120f, 0f));
            fall.motion = Clip("Fall");
            fall.writeDefaultValues = false;
        }

        /// <summary>
        /// The Fall clip drops the body to the ground and back a little; our characters don't use root motion, so
        /// that movement must be "baked into the pose" (Unity's import option) or the body lies down in mid-air at
        /// standing height. Only the Fall clip: the walk and run clips keep their settings.
        /// </summary>
        static void BakeFallIntoPose()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(PersonModelPath);
            var clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
            bool changed = false;
            foreach (var clip in clips)
            {
                if (clip.name != "Fall" || (clip.lockRootHeightY && clip.lockRootPositionXZ && clip.lockRootRotation)) continue;
                clip.lockRootRotation = clip.lockRootHeightY = clip.lockRootPositionXZ = true;
                clip.keepOriginalOrientation = clip.keepOriginalPositionY = clip.keepOriginalPositionXZ = true;
                changed = true;
            }
            if (!changed) return;
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        const string AnimFolder = "Assets/_Game/Animations/People/";

        /// <summary>
        /// The right arm holding an umbrella (the controller's arm layer; a glass or cigarette swaps in its own).
        /// HandPoses measures and writes it (with the glass and cigarette poses); here it's only made if missing.
        /// </summary>
        static AnimationClip HoldUpClip()
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimFolder + "HoldUp.anim");
            if (clip != null) return clip;
            HandPoses.FindAll();
            return AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimFolder + "HoldUp.anim");
        }

        /// <summary>A layer for the right arm only (weight 0 until CharacterModel raises it for an umbrella).</summary>
        static void AddArmUpLayer(AnimatorController controller, AnimationClip hold)
        {
            var mask = new AvatarMask();
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++) mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);
            AssetDatabase.CreateAsset(mask, AnimFolder + "RightArm.mask");

            controller.AddLayer("Arm Up");
            var layers = controller.layers;
            layers[1].avatarMask = mask;
            layers[1].defaultWeight = 0f;
            controller.layers = layers;
            controller.layers[1].stateMachine.AddState("Hold Up").motion = hold;
        }

        public static AnimationClip Clip(string name)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(PersonModelPath))
                if (asset is AnimationClip clip && clip.name == name) return clip;
            return null;
        }

        /// <summary>The transform the avatar maps to a body part ("Chest"). GetBoneTransform isn't ready in edit mode.</summary>
        public static Transform Bone(Transform root, Avatar avatar, string humanName)
        {
            foreach (var bone in avatar.humanDescription.human)
                if (bone.humanName == humanName)
                    foreach (var t in root.GetComponentsInChildren<Transform>(true))
                        if (t.name == bone.boneName) return t;
            return null;
        }

        static GameObject Child(GameObject root, string name)
        {
            var t = root.transform.Find(name);
            return t != null ? t.gameObject : null;
        }

        static SkinnedMeshRenderer Find(Dictionary<string, SkinnedMeshRenderer> parts, string key) =>
            parts.TryGetValue(key, out var r) ? r : null;

        /// <summary>The material slot with the most triangles whose name has none of <paramref name="skip"/>; -1 if none.</summary>
        internal static int Biggest(SkinnedMeshRenderer part, params string[] skip)
        {
            if (part == null) return -1;
            int best = -1, most = 0;
            var mats = part.sharedMaterials;
            for (int i = 0; i < mats.Length && i < part.sharedMesh.subMeshCount; i++)
            {
                int count = (int)part.sharedMesh.GetSubMesh(i).indexCount;
                if (mats[i] != null && !skip.Any(s => mats[i].name.Contains(s)) && count > most) { most = count; best = i; }
            }
            return best;
        }

        /// <summary>The slot using the material with this name (and some triangles); -1 if none.</summary>
        static int Named(SkinnedMeshRenderer part, string material)
        {
            if (part == null) return -1;
            var mats = part.sharedMaterials;
            for (int i = 0; i < mats.Length && i < part.sharedMesh.subMeshCount; i++)
                if (mats[i] != null && mats[i].name == material && part.sharedMesh.GetSubMesh(i).indexCount > 0) return i;
            return -1;
        }

        static void SetTintList(CharacterModel view, string field, List<(Renderer renderer, int slot)> slots)
        {
            var so = new SerializedObject(view);
            var tints = so.FindProperty(field);
            tints.arraySize = slots.Count;
            for (int i = 0; i < slots.Count; i++)
            {
                var tint = tints.GetArrayElementAtIndex(i);
                tint.FindPropertyRelative("renderer").objectReferenceValue = slots[i].renderer;
                tint.FindPropertyRelative("slot").intValue = slots[i].slot;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void SetTints(CharacterModel view, string field, Renderer part, int slot)
        {
            var so = new SerializedObject(view);
            var tints = so.FindProperty(field);
            tints.arraySize = part != null && slot >= 0 ? 1 : 0;
            if (tints.arraySize == 1)
            {
                var tint = tints.GetArrayElementAtIndex(0);
                tint.FindPropertyRelative("renderer").objectReferenceValue = part;
                tint.FindPropertyRelative("slot").intValue = slot;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static string Pick(System.Random random, string[] from) => from[random.Next(from.Length)];

        /// <summary>The same person (by name) always gets the same choices.</summary>
        static System.Random Random(Object person, string what)
        {
            unchecked
            {
                int hash = (int)2166136261;
                foreach (char c in person.name + "/" + what) hash = (hash ^ c) * 16777619;
                return new System.Random(hash);
            }
        }

        static bool Close(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.05f;
    }
}
