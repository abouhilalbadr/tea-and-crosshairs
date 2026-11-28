using SniperGame.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace SniperGame.NPC
{
    /// <summary>
    /// Shows a rigged character (the Quaternius cast) instead of the placeholder blocks. The blocks stay
    /// for their colliders (the hitboxes), so shooting, hiding and tagging work as before; only their
    /// drawing is switched off, plus any extras the model shows itself (its own backpack, vest or tie).
    /// The model's Animator stands, walks and runs with the NavMeshAgent's speed (the clips walk on the
    /// spot, so the playback rate is matched to the speed to keep the feet from sliding), limps when the
    /// Gait says so, and collapses onto its back when the person is shot (TryCollapse, asked by DropOnDeath;
    /// a rider just freezes). Put the model as a child; PeopleDresser sets it up.
    /// The clothes wear the outfit's colours: jacket, trousers, vest and tie materials are tinted, and the
    /// model's own backpack shows when the outfit has one. The placeholder extras (hats, glasses, a tie, a
    /// vest, a bag) stay where they are in the hierarchy but follow a bone of the model every frame; an
    /// umbrella or a hand prop sits in the closed right hand (following the palm, so it stays in the hand
    /// whatever the arm does), a carried briefcase hangs below it. The right arm is held up for the umbrella,
    /// and half up for a glass or a cigarette.
    /// Runs after Gait, which still swings the hitboxes.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [DefaultExecutionOrder(100)]
    public class CharacterModel : MonoBehaviour
    {
        /// <summary>One material slot of one renderer, to tint.</summary>
        [System.Serializable]
        public struct Tint
        {
            public Renderer renderer;
            public int slot;
        }

        /// <summary>A placeholder extra that follows a bone (a cap on the head), at a pose fitted when the level was built.</summary>
        [System.Serializable]
        public struct Follower
        {
            public Transform item;
            public Transform bone;
            public Vector3 position;    // in the bone's space
            public Quaternion rotation; // relative to the bone
        }

        [SerializeField] Animator model;
        [SerializeField] Tint[] jacket;
        [SerializeField] Tint[] trousers;
        [Tooltip("The model's own backpack, shown and tinted when the outfit has one.")]
        [SerializeField] GameObject backpack;
        [SerializeField] Tint[] backpackTint;
        [Tooltip("A high-vis vest that is part of the model's clothes (the Worker outfit), tinted when the outfit has one.")]
        [SerializeField] Tint[] vest;
        [Tooltip("A tie that is part of the model's clothes (the men's suit).")]
        [SerializeField] Tint[] tie;
        [Tooltip("Placeholder extras the model shows itself, so they're not drawn twice.")]
        [SerializeField] GameObject[] alsoHide;
        [Tooltip("Placeholder extras that ride on the model: hats and glasses on the head, a tie, vest or bag on the chest.")]
        [SerializeField] Follower[] followers;
        [Tooltip("The umbrella (its origin is the grip), held up in the right hand when the outfit has one.")]
        [SerializeField] Transform umbrella;
        [Tooltip("Something always in the right hand (a cane, a clipboard, a glass, a cigarette), unless it holds an umbrella.")]
        [SerializeField] Transform handProp;
        [SerializeField] Vector3 handPropOffset;
        [Tooltip("The hair's material slots, and a colour for them (white hair); clear = keep the model's own.")]
        [SerializeField] Tint[] hair;
        [SerializeField] Color hairColor = Color.clear;
        [Tooltip("Stand with a hand to the chin instead of the plain idle (some of the crowd).")]
        [SerializeField] AnimationClip idleOverride;
        [SerializeField] AnimationClip limpWalk;
        [Tooltip("Played instead of the idle while riding in a car (the Sit clip), so no legs show under it.")]
        [SerializeField] AnimationClip sitIdle;
        [Tooltip("The speed (m/s) the walk and run clips cover at normal playback, measured from their feet.")]
        [SerializeField] float walkClipSpeed = 1.07f;
        [SerializeField] float runClipSpeed = 3.78f;
        [SerializeField] float limpClipSpeed = 0.57f;

        // Blend tree: 0 idle, 1 walk, 2 run
        static readonly int Move = Animator.StringToHash("Move");
        // The collapse: knees buckle and the body falls backwards onto its back (our Fall clip)
        static readonly int FallState = Animator.StringToHash("Fall");
        // The clip stands still for its first 0.3 s; start a little in so the hit reacts at once
        const float FallStart = 0.2f / 1.875f;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        NavMeshAgent agent;
        Health health;
        Gait gait;
        NpcAppearance appearance;
        NpcBrain brain;
        RuntimeAnimatorController baseController;
        bool limping;
        bool sitting;
        bool armUp;
        bool collapsing;
        float walkSpeed;
        Transform rightHand;
        // The knuckles (the roots of the index, middle and little fingers) and the middle joints of the first two
        // fingers: the way the hand is turned, read from the bones, so a held thing turns with it
        Transform indexRoot, middleRoot, littleRoot, indexMiddle, middleMiddle;
        Transform carried;
        Vector3 carriedOffset;
        bool carriedInPalm; // in the closed hand (a prop, the umbrella), not hanging below the wrist (a briefcase)
        Vector3 handPropGrip; // handPropOffset measured from the palm instead of the wrist (a clipboard, a cane)
        Held held; // what the hand holds the proper way, with its own arm pose
        Vector3 gripOnItem; // the point of the held thing that sits in the hand (its own axes)
        Vector3 itemAlong; // its long axis (its own axes): a glass's and an umbrella's up, a cigarette's length

        enum Held { Nothing, Glass, Cigarette, Umbrella, Case, Cane }

        const int ArmLayer = 1; // the controller's "Arm Up" layer: the right arm only

        // The right arm's pose for each (HandPoses found them on the real models: Resources/People)
        static AnimationClip glassPose, cigarettePose, casePose, canePose, timePose;

        // Looking about: the head (with a little of the neck and chest) turns to what the brain's eyes are on, on
        // top of whatever the clip is doing; a flinch bends the back. Kept in degrees and eased, never snapped.
        Transform headBone, neckBone, spineBone, chestBone;
        float headYaw, headPitch, yawVelocity, pitchVelocity, hunch, sway, swayRate;
        Quaternion headSet; // how LateUpdate last left the head: still the same means the Animator hasn't run since
        bool headTurned;
        float nodPhase;
        const float MaxHeadYaw = 75f;
        bool handFree;   // nothing in the right hand: it can come up to check the time
        float timeCheck; // 0 arm down to 1 wrist up in front of the chest
        bool ready;
        const float CaneLength = 0.9f; // the Cane model, from the top of its crook to its tip
        const float CaseClearance = 0.045f; // the briefcase's middle, out from the fist (away from the leg)

        public Animator Model => model;

        /// <summary>
        /// 0 = standing as the clip has him, 1 = bent right down, knees bent, a hand at the ground (a comic moment
        /// sets it, frame by frame: he has seen a coin on the pavement). Added on top of the clip like the head turn.
        /// </summary>
        public float Stoop { get; set; }

        /// <summary>True while he holds his free hand up to look at what he found (the same pose as checking the time).</summary>
        public bool AdmiringFind { get; set; }

        /// <summary>The umbrella held up in his hand right now, or null.</summary>
        public Transform OpenUmbrella => umbrella != null && carried == umbrella && umbrella.gameObject.activeInHierarchy ? umbrella : null;

        /// <summary>The cap or hard hat he is wearing right now (one that shows), or null.</summary>
        public Transform Hat
        {
            get
            {
                if (followers == null) return null;
                foreach (var f in followers)
                    if (f.item != null && (f.item.name == "Cap" || f.item.name == "Hard Hat") && Shows(f.item)) return f.item;
                return null;
            }
        }

        /// <summary>The middle of the hat he is wearing (the hat's own origin is down by his feet); above his head if he has none.</summary>
        public Vector3 HatCentre
        {
            get
            {
                var hat = Hat;
                Bounds? box = null;
                if (hat != null)
                    foreach (var r in hat.GetComponentsInChildren<Renderer>())
                    {
                        if (!r.enabled || r.forceRenderingOff) continue;
                        var filter = r.GetComponent<MeshFilter>();
                        if (filter != null && filter.sharedMesh == null) continue;
                        if (box.HasValue) { var b = box.Value; b.Encapsulate(r.bounds); box = b; }
                        else box = r.bounds;
                    }
                return box.HasValue ? box.Value.center : transform.position + Vector3.up * 1.75f;
            }
        }

        static bool Shows(Transform item)
        {
            if (!item.gameObject.activeInHierarchy) return false;
            foreach (var r in item.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r.forceRenderingOff) continue;
                var filter = r.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh != null) return true;
            }
            return false;
        }

        /// <summary>
        /// True: the hat stops following his head (a comic moment has knocked it off and moves it itself).
        /// False: it is back on his head.
        /// </summary>
        public void LetGoOfHat(bool loose) => looseHat = loose ? Hat : null;

        Transform looseHat;

        /// <summary>The right hand's bone (null before Start, or on a figure without one).</summary>
        public Transform RightHand => rightHand;

        // The stoop's bones, and how far the model is let down for the bent knees
        Transform upperArmR, upperArmL;
        readonly Transform[] thighs = new Transform[2], shins = new Transform[2], feet = new Transform[2];
        float stoopDrop;
        Quaternion thighSet;
        bool stooped;

        /// <summary>
        /// Plays the collapse (falling backwards onto the back) and returns true, or returns false when there is
        /// none to play: no model, or riding in a car (DropOnDeath then tips the whole body over as before).
        /// </summary>
        public bool TryCollapse()
        {
            if (model == null || Riding || model.runtimeAnimatorController == null || !model.HasState(0, FallState)) return false;
            collapsing = true;
            model.speed = 1f;
            // Keep falling even when no camera sees it, and keep the drawing boxes fitted to the lying body (they're
            // sized for a standing person, so a scope aimed low at the body would otherwise skip drawing it)
            model.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>()) skin.updateWhenOffscreen = true;
            SetArmUp(false); // let go of the umbrella's pose; it still rides in the hand
            model.CrossFade(FallState, 0.08f, 0, FallStart);
            return true;
        }

        /// <summary>
        /// Carry something in the right hand (a briefcase): it stays this person's child but follows the hand,
        /// kept upright, <paramref name="offsetFromHand"/> away (in the person's own axes). Stops when it's given away.
        /// </summary>
        public void Carry(Transform item, Vector3 offsetFromHand)
        {
            carried = item;
            carriedOffset = offsetFromHand;
            carriedInPalm = false;
            if (model != null && baseController != null) SetClips(); // the arm hangs, the fist closes on the handle
        }

        /// <summary>A briefcase (handed over in Carry), as opposed to the umbrella or the person's own prop.</summary>
        bool CarryingCase => carried != null && carried != umbrella && carried != handProp;

        /// <summary>
        /// Hold something in the closed right hand: it follows the palm (so it stays in the hand when the hand
        /// lifts or turns), kept upright, <paramref name="offsetFromPalm"/> away in the person's own axes.
        /// </summary>
        void Hold(Transform item, Vector3 offsetFromPalm)
        {
            carried = item;
            carriedOffset = offsetFromPalm;
            carriedInPalm = true;
        }

        /// <summary>An item's outline in its own axes (from its meshes), to find where it's held and which way it's long.</summary>
        static Bounds OwnBounds(Transform item)
        {
            var bounds = new Bounds();
            bool any = false;
            foreach (var filter in item.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;
                var toItem = item.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                var b = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = toItem.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3(i & 1, (i >> 1) & 1, (i >> 2) & 1) * 2f - Vector3.one));
                    if (!any) { bounds = new Bounds(corner, Vector3.zero); any = true; }
                    else bounds.Encapsulate(corner);
                }
            }
            return bounds;
        }

        /// <summary>Where the right hand closes: between the wrist and the root of the middle finger.</summary>
        Vector3 Palm() => middleRoot != null ? Vector3.Lerp(rightHand.position, middleRoot.position, 0.6f) : rightHand.position;

        /// <summary>
        /// Puts the held thing in the hand the way a hand holds it, from the finger bones: a glass by the stem and
        /// an umbrella by the handle along the knuckle line, through the curled fingers; a cigarette between the
        /// first two fingers, sticking out of the back of the hand.
        /// </summary>
        void PlaceInFingers(Transform item, Held kind)
        {
            Vector3 fingers = (middleRoot.position - rightHand.position).normalized;
            Vector3 knuckles = (indexRoot.position - littleRoot.position).normalized; // little finger to index
            Vector3 palmFaces = Vector3.Cross(fingers, knuckles).normalized;
            Quaternion turn;
            Vector3 at;
            if (kind == Held.Case)
            {
                // Hanging straight down from the closed fist: the top of the handle (its origin) just above the grip.
                // The case sits on the outside of the fist, its inner face clear of the leg and the skirt (it's 10 cm
                // thick; centred on the hand, half of it went into the thigh)
                turn = transform.rotation;
                at = Vector3.Lerp(rightHand.position, middleRoot.position, 0.9f) + transform.right * CaseClearance + Vector3.up * 0.04f;
                item.SetPositionAndRotation(at, turn);
                return;
            }
            if (kind == Held.Cane)
            {
                // The palm resting on top of the crook, the stick straight down beside the foot: stretched (or
                // shortened) a little so its tip just meets the ground, whatever the person's height
                turn = transform.rotation;
                at = Vector3.Lerp(rightHand.position, middleRoot.position, 0.5f) + palmFaces * 0.02f;
                float reach = Mathf.Max(0.3f, at.y - transform.position.y);
                item.SetPositionAndRotation(at, turn);
                item.localScale = new Vector3(1f, reach / CaneLength, 1f);
                return;
            }
            if (kind == Held.Cigarette)
            {
                turn = Quaternion.FromToRotation(itemAlong, -palmFaces);
                at = (indexMiddle.position + middleMiddle.position) * 0.5f;
            }
            else
            {
                // Along the knuckles, kept close to upright (a glass of champagne doesn't tip); straight up while the
                // hand isn't in its holding pose yet (the first moments after a place loads)
                Vector3 up = Vector3.Dot(knuckles, Vector3.up) < 0.8f ? Vector3.up
                    : Vector3.Slerp(knuckles, Vector3.up, kind == Held.Glass ? 0.6f : 0.3f).normalized;
                turn = Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.forward, up), up);
                at = Vector3.Lerp(rightHand.position, middleRoot.position, 0.85f) + palmFaces * 0.025f;
            }
            Vector3 grip = kind == Held.Umbrella ? Vector3.zero : gripOnItem; // the umbrella's origin is its grip
            item.SetPositionAndRotation(at - turn * grip, turn);
        }

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<Health>();
            gait = GetComponent<Gait>();
            appearance = GetComponent<NpcAppearance>();
            brain = GetComponent<NpcBrain>();
            if (model == null) return;
            if (appearance != null) appearance.Changed += Wear; // civilians dress in Start; a daily target later

            // Hide the blocks (the parts with hitbox colliders) and the extras the model has itself.
            // forceRenderingOff, because the brain switches renderers on and off when someone hides.
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                if (!r.transform.IsChildOf(model.transform) && r.GetComponent<Collider>() != null) r.forceRenderingOff = true;
            if (alsoHide != null)
                foreach (var extra in alsoHide)
                    if (extra != null)
                        foreach (var r in extra.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true;

            model.applyRootMotion = false;
            baseController = model.runtimeAnimatorController;
            walkSpeed = walkClipSpeed;
        }

        void Start()
        {
            if (model == null) return;
            rightHand = model.GetBoneTransform(HumanBodyBones.RightHand);
            indexRoot = model.GetBoneTransform(HumanBodyBones.RightIndexProximal);
            middleRoot = model.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            littleRoot = model.GetBoneTransform(HumanBodyBones.RightLittleProximal);
            indexMiddle = model.GetBoneTransform(HumanBodyBones.RightIndexIntermediate);
            middleMiddle = model.GetBoneTransform(HumanBodyBones.RightMiddleIntermediate);
            if (handProp != null && rightHand != null)
            {
                // A clipboard or a cane: its offset was fitted from the wrist in the plain idle; measure it from
                // the palm instead, in that same pose, so it looks the same there and stays in the hand elsewhere
                model.Update(0f);
                handPropGrip = handPropOffset - Quaternion.Inverse(transform.rotation) * (Palm() - rightHand.position);
                held = handProp.name.Contains("Glass") ? Held.Glass : handProp.name.Contains("Cigarette") ? Held.Cigarette
                     : handProp.name.Contains("Cane") ? Held.Cane : Held.Nothing;
                if (held != Held.Nothing && middleMiddle == null) held = Held.Nothing; // a rig without finger bones
                if (held != Held.Nothing)
                {
                    var outline = OwnBounds(handProp);
                    if (held == Held.Glass)
                    {
                        itemAlong = Vector3.up;
                        gripOnItem = new Vector3(outline.center.x, outline.min.y + outline.size.y * 0.3f, outline.center.z); // the stem
                    }
                    else
                    {
                        Vector3 s = outline.size; // its length is its longest side; held a third of the way along
                        itemAlong = s.x >= s.y && s.x >= s.z ? Vector3.right : s.y >= s.z ? Vector3.up : Vector3.forward;
                        gripOnItem = outline.center - Vector3.Scale(itemAlong, outline.extents) * 0.35f;
                    }
                }
            }
            // The target's profile may have dressed him (and set his limp) before this script was listening
            if (appearance != null && appearance.Current.jacket.a > 0f) Wear(appearance.Current);
            if (hairColor.a > 0f) Paint(hair, hairColor);
            if (handProp != null && carried == null) Hold(handProp, handPropGrip);
            headBone = model.GetBoneTransform(HumanBodyBones.Head);
            neckBone = model.GetBoneTransform(HumanBodyBones.Neck);
            spineBone = model.GetBoneTransform(HumanBodyBones.Spine);
            chestBone = model.GetBoneTransform(HumanBodyBones.Chest);
            var hips = model.GetBoneTransform(HumanBodyBones.Hips);
            standingHips = hips != null ? hips.position.y - transform.position.y : 0.9f;
            upperArmR = model.GetBoneTransform(HumanBodyBones.RightUpperArm);
            upperArmL = model.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            thighs[0] = model.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            thighs[1] = model.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            shins[0] = model.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            shins[1] = model.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            feet[0] = model.GetBoneTransform(HumanBodyBones.LeftFoot);
            feet[1] = model.GetBoneTransform(HumanBodyBones.RightFoot);
            nodPhase = Random.value * 6f;
            swayRate = Random.Range(0.5f, 0.9f); // a lean each way every seven to twelve seconds
            ready = true;
            SetClips();
            model.Update(Random.value * 3f); // so a crowd doesn't move in step
        }

        /// <summary>
        /// Turns the head towards what he's looking at (NpcBrain.TryGetGaze), nods along in a chat, looks down at
        /// his wrist while checking the time, and bends the back for a flinch. Added to the clip's own pose each
        /// frame, so it never fights the walk or the idle.
        /// </summary>
        void TurnHead()
        {
            if (headBone == null || neckBone == null || brain == null || collapsing || (health != null && health.IsDead)) return;
            if (headTurned && headBone.localRotation.Equals(headSet)) return; // the Animator is asleep (nobody sees him): already turned

            bool looking = brain.TryGetGaze(out Vector3 point);
            if (timeCheck > 0.3f && rightHand != null) { point = rightHand.position; looking = true; }
            float wantYaw = 0f, wantPitch = 0f;
            if (looking)
            {
                Vector3 local = Quaternion.Inverse(transform.rotation) * (point - headBone.position);
                float flat = new Vector2(local.x, local.z).magnitude;
                if (flat > 0.05f || Mathf.Abs(local.y) > 0.05f)
                {
                    wantYaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -MaxHeadYaw, MaxHeadYaw);
                    wantPitch = Mathf.Clamp(-Mathf.Atan2(local.y, Mathf.Max(flat, 0.01f)) * Mathf.Rad2Deg, -25f, 40f);
                }
            }
            if (brain.IsChatting) wantPitch += Mathf.Sin(Time.time * 3.5f + nodPhase) * 5f;
            headYaw = Mathf.SmoothDamp(headYaw, wantYaw, ref yawVelocity, 0.22f);
            headPitch = Mathf.SmoothDamp(headPitch, wantPitch, ref pitchVelocity, 0.22f);
            hunch = Mathf.MoveTowards(hunch, brain.Hunch, Time.deltaTime * 5f);
            // Standing about, he shifts his weight: the upper body leans slowly from one side to the other
            bool standing = (brain.State == NpcState.Idle || brain.State == NpcState.Looking) && (!agent.enabled || agent.velocity.sqrMagnitude < 0.01f);
            float wantSway = standing ? Mathf.Sin(Time.time * swayRate + nodPhase) * 2.4f : 0f;
            sway = Mathf.MoveTowards(sway, wantSway, Time.deltaTime * 3f);
            if (Mathf.Abs(headYaw) < 0.2f && Mathf.Abs(headPitch) < 0.2f && hunch < 0.005f && Mathf.Abs(sway) < 0.05f) { headTurned = false; return; }

            Vector3 up = transform.up, right = transform.right;
            if (spineBone != null)
            {
                spineBone.rotation = Quaternion.AngleAxis(sway, transform.forward) * Quaternion.AngleAxis(hunch * 16f, right) * spineBone.rotation;
                if (chestBone != null) chestBone.rotation = Quaternion.AngleAxis(hunch * 14f, right) * chestBone.rotation;
                headBone.rotation = Quaternion.AngleAxis(-sway * 0.8f, transform.forward) * headBone.rotation; // the head stays level
            }
            // The turn is shared out down the neck, so it reads as a person looking, not an owl
            if (chestBone != null) chestBone.rotation = Quaternion.AngleAxis(headYaw * 0.15f, up) * chestBone.rotation;
            neckBone.rotation = Quaternion.AngleAxis(headYaw * 0.3f, up) * neckBone.rotation;
            Vector3 across = Quaternion.AngleAxis(headYaw, up) * right;
            headBone.rotation = Quaternion.AngleAxis(headPitch + hunch * 10f, across) * Quaternion.AngleAxis(headYaw * 0.55f, up) * headBone.rotation;
            headSet = headBone.localRotation;
            headTurned = true;
        }

        const float StoopKnees = 70f;  // degrees the thighs come forward (the shins go back twice that): a deep crouch
        const float StoopSpine = 42f, StoopChest = 26f;

        /// <summary>
        /// Bends him down by <see cref="Stoop"/>: the knees fold with the feet staying where they are (the model is
        /// let down by what the folded legs lose in height), the back bends forward, and the right arm hangs
        /// straight down to the ground. Like the head turn it is added to the clip's pose each frame.
        /// </summary>
        void BendDown()
        {
            float amount = Mathf.SmoothStep(0f, 1f, Stoop);
            if (amount <= 0f || collapsing || spineBone == null || thighs[0] == null || shins[0] == null || feet[0] == null)
            {
                if (stooped) { stooped = false; stoopDrop = 0f; model.transform.localPosition = new Vector3(0f, -benchDrop, 0f); }
                return;
            }
            if (stooped && thighs[0].localRotation.Equals(thighSet)) return; // the Animator is asleep: already bent

            Vector3 right = transform.right;
            float knees = StoopKnees * amount, drop = 0f;
            for (int i = 0; i < 2; i++)
            {
                if (thighs[i] == null || shins[i] == null || feet[i] == null) continue;
                float thigh = Vector3.Distance(thighs[i].position, shins[i].position), shin = Vector3.Distance(shins[i].position, feet[i].position);
                thighs[i].rotation = Quaternion.AngleAxis(-knees, right) * thighs[i].rotation;
                shins[i].rotation = Quaternion.AngleAxis(2f * knees, right) * shins[i].rotation;
                feet[i].rotation = Quaternion.AngleAxis(-knees, right) * feet[i].rotation; // flat on the ground still
                drop = (thigh + shin) * (1f - Mathf.Cos(knees * Mathf.Deg2Rad));
            }
            float bend = (StoopSpine + StoopChest) * amount;
            spineBone.rotation = Quaternion.AngleAxis(StoopSpine * amount, right) * spineBone.rotation;
            if (chestBone != null) chestBone.rotation = Quaternion.AngleAxis(StoopChest * amount, right) * chestBone.rotation;
            // The arms would point backwards with the back; the right one reaches down in front of the feet, the left hangs
            if (upperArmR != null) upperArmR.rotation = Quaternion.AngleAxis(-(bend + 12f * amount), right) * upperArmR.rotation;
            if (upperArmL != null) upperArmL.rotation = Quaternion.AngleAxis(-bend * 0.7f, right) * upperArmL.rotation;
            if (headBone != null) headBone.rotation = Quaternion.AngleAxis(-25f * amount, right) * headBone.rotation; // eyes on the ground ahead, not on his knees

            stoopDrop = drop;
            model.transform.localPosition = new Vector3(0f, -(benchDrop + stoopDrop), 0f);
            thighSet = thighs[0].localRotation;
            stooped = true;
        }

        bool Riding => brain != null && brain.IsRiding && sitIdle != null;

        /// <summary>On a bench: the same sitting pose, with the whole model let down until the hips rest on the seat.</summary>
        bool OnBench => brain != null && brain.IsSitting && sitIdle != null;

        float standingHips; // how high the hips are when he stands (the Sit clip keeps them there)
        float benchDrop;    // how far the model is let down right now

        /// <summary>The idle variant (sitting while in a car), and the limping walk while the Gait limps.</summary>
        void SetClips()
        {
            limping = gait != null && gait.Limp && limpWalk != null;
            sitting = Riding || OnBench;
            walkSpeed = limping ? limpClipSpeed : walkClipSpeed;
            // A glass or cigarette is held by the arm layer's own pose instead of the toast or smoke idle (on these
            // models the toast read as pointing, and the smoke clip clasped both hands together)
            var hold = HoldPose();
            var idle = sitting ? sitIdle : hold != null ? null : idleOverride;
            // An empty right hand can come up to check the time: the arm layer gets that pose (its weight stays 0
            // until he does)
            handFree = hold == null && carried == null && !armUp && !sitting && TimePose() != null;
            timeCheck = 0f;
            if (idle == null && !limping && hold == null && !handFree) model.runtimeAnimatorController = baseController;
            else
            {
                var swap = new AnimatorOverrideController(baseController);
                if (idle != null) swap["Idle"] = idle;
                if (limping) swap["Walk"] = limpWalk;
                if (hold != null) swap["HoldUp"] = hold; // the umbrella's arm pose becomes the glass or cigarette one
                else if (handFree) swap["HoldUp"] = TimePose();
                model.runtimeAnimatorController = swap;
            }
            SetArmUp(armUp); // a new controller starts with its default layer weights
        }

        static AnimationClip TimePose() => timePose != null ? timePose : timePose = Resources.Load<AnimationClip>("People/CheckTime");

        /// <summary>The arm pose for the glass or cigarette in the hand right now (null: none, or an umbrella).</summary>
        AnimationClip HoldPose()
        {
            if (CarryingCase) return casePose != null ? casePose : casePose = Resources.Load<AnimationClip>("People/CarryCase");
            if (carried != handProp || held == Held.Nothing) return null;
            if (held == Held.Glass) return glassPose != null ? glassPose : glassPose = Resources.Load<AnimationClip>("People/HoldGlass");
            if (held == Held.Cane) return canePose != null ? canePose : canePose = Resources.Load<AnimationClip>("People/LeanCane");
            return cigarettePose != null ? cigarettePose : cigarettePose = Resources.Load<AnimationClip>("People/HoldCigarette");
        }

        void SetArmUp(bool up)
        {
            armUp = up;
            bool holding = HoldPose() != null && !collapsing;
            if (model != null && model.runtimeAnimatorController != null && model.layerCount > ArmLayer)
                model.SetLayerWeight(ArmLayer, up || holding ? 1f : 0f);
        }

        void LateUpdate()
        {
            TurnHead(); // before the hats and glasses below, so they turn with the head
            BendDown();
            if (followers != null)
                foreach (var f in followers)
                    if (f.item != null && f.bone != null && f.item.gameObject.activeSelf && f.item != looseHat)
                        f.item.SetPositionAndRotation(f.bone.TransformPoint(f.position), f.bone.rotation * f.rotation);

            if (carried == null) return;
            if (carried.parent != transform && carried != umbrella) // given to someone else: the arm relaxes again
            {
                carried = null;
                if (handProp != null) Hold(handProp, handPropGrip);
                SetClips();
                return;
            }
            if (rightHand == null) return;
            var kind = carried == umbrella ? Held.Umbrella : carried == handProp ? held : Held.Case;
            if (kind != Held.Nothing && indexRoot != null && littleRoot != null && middleRoot != null && middleMiddle != null)
                PlaceInFingers(carried, kind);
            else
                carried.SetPositionAndRotation((carriedInPalm ? Palm() : rightHand.position) + transform.rotation * carriedOffset, transform.rotation);
        }

        void OnEnable()
        {
            if (health != null) health.Died += OnDied;
        }

        void OnDisable()
        {
            if (health != null) health.Died -= OnDied;
        }

        void Update()
        {
            if (model == null || !model.enabled || model.speed == 0f || collapsing) return;
            if (gait != null && (gait.Limp && limpWalk != null) != limping) SetClips(); // a daily target can start limping
            if ((Riding || OnBench) != sitting) SetClips(); // got into (or out of) a car, sat down or stood up
            // On a bench the model is let down so the hips rest on the seat (a thigh's thickness above it)
            float drop = OnBench ? Mathf.Max(0f, standingHips - brain.SeatHeight - 0.1f) : 0f;
            if (benchDrop != drop)
            {
                benchDrop = Mathf.MoveTowards(benchDrop, drop, Time.deltaTime * 1.6f);
                model.transform.localPosition = new Vector3(0f, -(benchDrop + stoopDrop), 0f);
            }
            float speed = agent.enabled ? agent.velocity.magnitude : 0f;
            model.SetFloat(Move, MoveValue(speed), 0.15f, Time.deltaTime);
            model.speed = PlaybackRate(speed);

            // Checking the time: the free hand comes up in front of the chest, and goes down again
            if (!handFree || brain == null) return;
            float want = brain.IsCheckingTime || AdmiringFind ? 1f : 0f;
            if (timeCheck == want) return;
            timeCheck = Mathf.MoveTowards(timeCheck, want, Time.deltaTime / 0.45f);
            if (model.layerCount > ArmLayer) model.SetLayerWeight(ArmLayer, Mathf.SmoothStep(0f, 1f, timeCheck));
        }

        /// <summary>Where on the idle–walk–run blend this speed sits: fully walking from 40% of the walk's speed.</summary>
        float MoveValue(float speed)
        {
            if (speed <= walkSpeed) return Mathf.Min(1f, speed / (0.4f * walkSpeed));
            return 1f + Mathf.Clamp01((speed - walkSpeed) / (runClipSpeed - walkSpeed));
        }

        /// <summary>How fast to play the clips so the feet keep up with the ground.</summary>
        float PlaybackRate(float speed)
        {
            if (speed < 0.05f) return 1f;
            if (speed <= walkSpeed) return Mathf.Max(0.4f, speed / walkSpeed);
            if (speed >= runClipSpeed) return speed / runClipSpeed;
            return 1f; // between walk and run the blend itself matches the speed
        }

        void OnDestroy()
        {
            if (appearance != null) appearance.Changed -= Wear;
        }

        /// <summary>Paint the outfit's colours onto the model's clothes (only models set up with tints).</summary>
        void Wear(Outfit outfit)
        {
            Paint(jacket, outfit.jacket);
            Paint(trousers, outfit.trousers);
            if (outfit.vest) Paint(vest, outfit.vestColor);
            if (outfit.tie) Paint(tie, outfit.tieColor);
            if (umbrella != null)
            {
                if (outfit.umbrella) Hold(umbrella, Vector3.zero); // its origin is the grip
                else if (carried == umbrella) // back to whatever the hand held before
                {
                    carried = null;
                    if (handProp != null) Hold(handProp, handPropGrip);
                }
                SetArmUp(outfit.umbrella);
                if (ready) SetClips(); // the arm layer holds the umbrella's pose, or (hand empty) the time-check one
                if (handProp != null) handProp.gameObject.SetActive(carried != umbrella);
            }
            if (backpack == null) return;
            backpack.SetActive(outfit.backpack);
            if (outfit.backpack) Paint(backpackTint, outfit.backpackColor);
        }

        static void Paint(Tint[] tints, Color color)
        {
            if (tints == null) return;
            var block = new MaterialPropertyBlock();
            foreach (var t in tints)
            {
                if (t.renderer == null) continue;
                t.renderer.GetPropertyBlock(block, t.slot);
                block.SetColor(BaseColor, color);
                t.renderer.SetPropertyBlock(block, t.slot);
            }
        }

        void OnDied(Health _, DamageInfo __)
        {
            if (model != null && !collapsing) model.speed = 0f; // no collapse: the drop tips the whole body over; hold the pose
        }
    }
}
