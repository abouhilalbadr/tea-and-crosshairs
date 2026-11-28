"""Tea & Crosshairs - Batch 1, People: the rigged Person with its actions, and the accessories.

Headless only (it never touches a Blender you have open):
    blender -b --factory-startup --python Art/People/Source/build_people.py -- [Person Cap ... preview]
With no names it builds and saves everything, then renders Preview.png.

Person: 1.8 m, feet at the origin, facing Blender -Y (Unity +Z), left side at Blender +X. Rest pose is a
T-pose for Unity Humanoid. The mesh is skinned to "Rig" (Mixamo-style bone names without the prefix).
Accessories have their pivot at a socket of the rig (empties parented to bones, exported with the Person):
put the accessory under that socket at local position 0 and rotation 0.
"""
import bpy, math, os, sys
from mathutils import Vector, Matrix, Quaternion, Euler

sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), "_Source"))
import tc_kit as K

OUT = os.path.join(K.ART, "People")

PERSON = {"Jacket": (0.47, 0.60, 0.74), "Trousers": (0.36, 0.33, 0.42), "Skin": (0.93, 0.76, 0.62),
          "Hair": (0.40, 0.27, 0.18), "Shoes": (0.30, 0.22, 0.18)}

# ---------------------------------------------------------------- skeleton (T-pose)
SX, SZ = 0.26, 1.39          # shoulder joint
EX, WX, HX = 0.51, 0.75, 0.80  # elbow, wrist, hand centre
LX = 0.105                   # leg x
BONES = {  # name: (head, tail, parent)
    "Hips": ((0, 0, 0.88), (0, 0, 0.98), None),
    "Spine": ((0, 0, 0.98), (0, 0, 1.2), "Hips"),
    "Chest": ((0, 0, 1.2), (0, 0, 1.45), "Spine"),
    "Neck": ((0, 0, 1.45), (0, 0, 1.53), "Chest"),
    "Head": ((0, 0, 1.53), (0, 0, 1.79), "Neck"),
}
for side, s in (("Left", 1), ("Right", -1)):
    BONES.update({
        side + "Shoulder": ((s * 0.06, 0, SZ), (s * SX, 0, SZ), "Chest"),
        side + "Arm": ((s * SX, 0, SZ), (s * EX, 0, SZ), side + "Shoulder"),
        side + "ForeArm": ((s * EX, 0, SZ), (s * WX, 0, SZ), side + "Arm"),
        side + "Hand": ((s * WX, 0, SZ), (s * 0.85, 0, SZ), side + "ForeArm"),
        side + "UpLeg": ((s * LX, 0, 0.88), (s * LX, 0, 0.49), "Hips"),
        side + "Leg": ((s * LX, 0, 0.49), (s * LX, 0, 0.08), side + "UpLeg"),
        side + "Foot": ((s * LX, 0, 0.08), (s * LX, -0.11, 0.03), side + "Leg"),
        side + "ToeBase": ((s * LX, -0.11, 0.03), (s * LX, -0.18, 0.03), side + "Foot"),
    })
ORDER = list(BONES)  # parents come before children
HEAD = {b: Vector(v[0]) for b, v in BONES.items()}
REST_DIR = {b: (Vector(BONES[b][1]) - Vector(BONES[b][0])).normalized() for b in BONES}
UPPER = HEAD["LeftForeArm"].x - HEAD["LeftArm"].x
LOWER = HX - EX  # forearm + hand to its centre

SOCKETS = {  # name: (bone, position, kind)
    "Socket Head": ("Head", (0, 0, 1.625), "world"),
    "Socket Chest": ("Chest", (0, 0, 1.2), "world"),
    "Socket RightHand": ("RightHand", (-HX, 0, SZ), "hand"),
    "Socket LeftHand": ("LeftHand", (HX, 0, SZ), "hand"),
}


SOCKET_FIX = Euler((math.radians(90), 0, 0)).to_quaternion()


def hang_rotation(side):
    """World rotation of the hand when the arm hangs as in Idle; the hand sockets line up with the character then."""
    s = 1 if side == "Left" else -1
    return REST_DIR[side + "ForeArm"].rotation_difference(Vector((s * 0.12, -0.10, -1)).normalized())


# ---------------------------------------------------------------- mesh

def person_mesh(m):
    def torso_w(co):
        z = co.z
        if z < 0.95:
            return {"Hips": 1}
        if z < 1.01:
            t = (z - 0.95) / 0.06
            return {"Hips": 1 - t, "Spine": t}
        if z < 1.17:
            return {"Spine": 1}
        if z < 1.25:
            t = (z - 1.17) / 0.08
            return {"Spine": 1 - t, "Chest": t}
        return {"Chest": 1}

    m.lathe("Trousers", [(0, 0.79), (0.15, 0.79), (0.195, 0.83), (0.208, 0.9), (0.208, 0.98), (0, 0.98)],
            seg=14, scale=(1, 0.7, 1), weight="Hips")
    m.lathe("Jacket", [(0, 0.92), (0.218, 0.92), (0.226, 0.98), (0.228, 1.15), (0.224, 1.3), (0.21, 1.4),
                       (0.175, 1.46), (0.1, 1.495), (0, 1.5)], seg=14, scale=(1, 0.66, 1), weight=torso_w)
    m.cyl("Skin", 0.052, 0.12, (0, 0, 1.44), seg=8, weight="Neck")
    # head, nose, ears and a shell of hair
    hc = Vector((0, 0, 1.625))
    m.sphere("Skin", 0.13, hc, (0.95, 1.0, 1.08), seg=14, rings=9, weight="Head")
    m.sphere("Skin", 0.024, hc + Vector((0, -0.128, -0.01)), (0.8, 1, 1), seg=8, rings=5, weight="Head")
    for s in (1, -1):
        m.sphere("Skin", 0.026, hc + Vector((s * 0.122, 0.005, -0.005)), (0.5, 1, 1.25), seg=8, rings=5, weight="Head")
    hair = m.sphere("Hair", 0.14, hc + Vector((0, 0.006, 0.01)), (0.97, 1.03, 1.08), seg=16, rings=10, weight="Head")
    verts = {v for f in hair for v in f.verts}
    drop = []
    for v in verts:
        t = min(1, max(0, ((v.co.y - hc.y) / 0.144 + 1) / 2))  # 0 at the forehead, 1 at the nape
        if v.co.z - hc.z < 0.05 - 0.14 * t:
            drop.append(v)
    import bmesh
    bmesh.ops.delete(m.bm, geom=drop, context="VERTS")
    # arms (T-pose along X)
    for side, s in (("Left", 1), ("Right", -1)):
        m.lathe("Jacket", [(0, 0), (0.04, 0.006), (0.06, 0.025), (0.066, 0.06), (0.064, 0.26), (0.055, 0.29),
                           (0.03, 0.305), (0, 0.31)], (s * 0.22, 0, SZ), (0, s * 90, 0), seg=10, weight=side + "Arm")
        m.lathe("Jacket", [(0, 0), (0.05, 0.006), (0.058, 0.03), (0.054, 0.21), (0.05, 0.245), (0, 0.25)],
                (s * 0.50, 0, SZ), (0, s * 90, 0), seg=10, weight=side + "ForeArm")
        m.sphere("Skin", 1.0, (s * 0.795, 0, SZ), (0.055, 0.045, 0.03), seg=10, rings=6, weight=side + "Hand")
        m.sphere("Skin", 0.019, (s * 0.77, -0.042, SZ + 0.004), (1.2, 1, 0.9), seg=8, rings=5, weight=side + "Hand")
        # legs
        m.lathe("Trousers", [(0, 0.47), (0.06, 0.475), (0.074, 0.5), (0.082, 0.6), (0.088, 0.8), (0.084, 0.88), (0, 0.9)],
                (s * LX, 0, 0), seg=10, weight=side + "UpLeg")
        m.lathe("Trousers", [(0, 0.07), (0.058, 0.075), (0.064, 0.12), (0.07, 0.4), (0.068, 0.47), (0.05, 0.5), (0, 0.51)],
                (s * LX, 0, 0), seg=10, weight=side + "Leg")
        m.box("Shoes", (0.105, 0.25, 0.085), (s * LX, -0.05, 0.0425), bevel=0.028, segments=2,
              weight=lambda co: {"LeftToeBase" if co.x > 0 else "RightToeBase": 1} if co.y < -0.11
              else {"LeftFoot" if co.x > 0 else "RightFoot": 1})


def build_person():
    sc = bpy.context.scene
    arm_data = bpy.data.armatures.new("Rig")
    arm = bpy.data.objects.new("Rig", arm_data)
    sc.collection.objects.link(arm)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    for name, (h, t, p) in BONES.items():
        eb = arm_data.edit_bones.new(name)
        eb.head, eb.tail, eb.roll = h, t, 0.0
        if p:
            eb.parent = arm_data.edit_bones[p]
    bpy.ops.object.mode_set(mode="OBJECT")
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"

    m = K.Model("Person", PERSON)
    person_mesh(m)
    tris = m.tris()
    mesh = m.build()
    mesh.parent = arm
    mod = mesh.modifiers.new("Armature", "ARMATURE")
    mod.object = arm

    sockets = []
    for name, (bone, pos, kind) in SOCKETS.items():
        e = K.empty(name, size=0.06)
        e.parent, e.parent_type, e.parent_bone = arm, "BONE", bone
        # hand sockets line up with the character when the arm hangs (Idle), like the head and chest ones
        rot = Quaternion() if kind == "world" else hang_rotation("Right" if "Right" in name else "Left").inverted()
        # Unity reads a node's local +Y as up and +Z as forward, while these empties live in Blender's Z-up
        # axes (Person.fbx keeps Blender space under its root). A +90 deg turn about the socket's own X makes
        # its Unity axes line up with the character: up = +Y, forward = +Z.
        rot = rot @ SOCKET_FIX
        bpy.context.view_layer.update()
        e.matrix_world = Matrix.Translation(pos) @ rot.to_matrix().to_4x4()
        sockets.append(e)
    bpy.context.view_layer.update()
    return arm, mesh, sockets, tris


# ---------------------------------------------------------------- posing

def q_e(e):
    return Euler([math.radians(a) for a in e]).to_quaternion()


def rx(v, deg):
    return Matrix.Rotation(math.radians(deg), 3, "X") @ Vector(v)


def two_bone(S, T, pole, l1=UPPER, l2=LOWER):
    S, T, pole = Vector(S), Vector(T), Vector(pole)
    d = T - S
    dist = min(d.length, l1 + l2 - 1e-4)
    n = d.normalized()
    a = (l1 * l1 + dist * dist - l2 * l2) / (2 * l1 * dist)
    a = max(-1.0, min(1.0, a))
    p = (pole - n * pole.dot(n)).normalized()
    E = S + l1 * (n * a + p * math.sqrt(1 - a * a))
    return (E - S).normalized(), (S + n * dist - E).normalized()


def solve(pose):
    """pose: Euler (deg, global rest axes) per bone relative to its parent, optional 'root' offset,
    '<Side>ArmDir'/'<Side>ForeArmDir' (chest frame) or '<Side>IK' = (target xyz, pole xyz) in world."""
    W, P = {}, {}
    root = Vector(pose.get("root", (0, 0, 0)))
    for b in ORDER:
        parent = BONES[b][2]
        Wp = W[parent] if parent else Quaternion()
        P[b] = HEAD[b] + root if parent is None else P[parent] + Wp @ (HEAD[b] - HEAD[parent])
        side = "Left" if b.startswith("Left") else "Right"
        part = b[len(side):] if b.startswith(("Left", "Right")) else None
        if part in ("Arm", "ForeArm") and side + "IK" in pose:
            ik = pose[side + "IK"]
            d1, d2 = two_bone(P[side + "Arm"], ik[:3], ik[3:])
            W[b] = REST_DIR[b].rotation_difference(d1 if part == "Arm" else d2)
        elif part in ("Arm", "ForeArm") and b + "Dir" in pose:
            W[b] = W["Chest"] @ REST_DIR[b].rotation_difference(Vector(pose[b + "Dir"]).normalized())
        elif part == "Hand" and side + "HandRot" in pose:
            # any fixed hand orientation, relative to how it hangs in Idle (e.g. a phone against the ear)
            W[b] = W["Chest"] @ q_e(pose[side + "HandRot"]) @ hang_rotation(side)
        elif part == "Hand" and side + "HandYaw" in pose:
            # hold the hand as it hangs in Idle (so its socket stays upright), turned about the vertical:
            # the glass stays upright, the cigarette turns to the lips
            yaw = Euler((0, 0, math.radians(pose[side + "HandYaw"][0]))).to_quaternion()
            W[b] = W["Chest"] @ yaw @ hang_rotation(side)
        else:
            W[b] = Wp @ q_e(pose.get(b, (0, 0, 0)))
    local = {}
    for b in ORDER:
        parent = BONES[b][2]
        rel = W[parent].inverted() @ W[b] if parent else W[b]
        M = MB[b]
        local[b] = M.inverted() @ rel @ M
    return local, MB["Hips"].inverted() @ root


MB = {}


def base():
    return {"LeftArmDir": (0.15, 0.0, -1), "LeftForeArmDir": (0.12, -0.10, -1),
            "RightArmDir": (-0.15, 0.0, -1), "RightForeArmDir": (-0.12, -0.10, -1)}


def gait(t, amp=24, knee=42, bob=0.03, arm=18, lean=3, fore=12, twist=1.0, bad=None):
    p, ph = base(), 2 * math.pi * t
    for side, f in (("Left", ph), ("Right", ph + math.pi)):
        a_amp, k_amp = (amp, knee) if side != bad else (amp * 0.55, knee * 0.25)
        a = a_amp * math.sin(f) - (6 if amp > 30 else 0)
        k = 6 + k_amp * max(0, -math.cos(f))
        p[side + "UpLeg"] = (a, 0, 0)
        p[side + "Leg"] = (k, 0, 0)
        p[side + "Foot"] = (18 * max(0, math.sin(f)) ** 2 - 0.35 * k, 0, 0)
    z = -bob * (1 - math.cos(2 * ph)) / 2
    p["Hips"] = (0, 0, 5 * twist * math.sin(ph))
    p["Spine"] = (lean, 0, 0)
    p["Chest"] = (0, 0, -9 * twist * math.sin(ph))
    p["Head"] = (0, 0, 4 * twist * math.sin(ph))
    for side, s, sign in (("Left", 1, -1), ("Right", -1, 1)):
        beta = sign * arm * math.sin(ph)
        d = (s * 0.15, 0, -1)
        p[side + "ArmDir"] = tuple(rx(d, beta))
        p[side + "ForeArmDir"] = tuple(rx(d, beta - fore - 0.5 * max(0, -beta)))
    if bad:  # a limp: dip and lean onto the bad leg while it carries the weight, arm out for balance
        stance = max(0, math.cos(ph if bad == "Left" else ph + math.pi))
        z -= 0.04 * stance
        p["Spine"] = (lean + 4, 7 * stance * (1 if bad == "Left" else -1), 0)
        p["Head"] = (0, -5 * stance * (1 if bad == "Left" else -1), 0)
        s = 1 if bad == "Left" else -1
        p[bad + "ArmDir"] = (s * 0.45, 0.0, -1)
        p[bad + "ForeArmDir"] = (s * 0.5, -0.25, -1)
    p["root"] = (0, 0, z)
    return p


def idle(t):
    p, ph = base(), 2 * math.pi * t
    p["Chest"] = (1.5 * math.sin(ph), 0, 0)
    p["Spine"] = (0, 1.2 * math.sin(ph), 0)
    p["Head"] = (2 * math.sin(2 * ph), 0, 5 * math.sin(ph))
    for side, s in (("Left", 1), ("Right", -1)):
        p[side + "ArmDir"] = tuple(rx((s * 0.15, 0, -1), -2 * math.sin(ph)))
    p["root"] = (0, 0, -0.004 * (1 - math.cos(ph)) / 2)
    return p


def sit(t):
    p, ph = base(), 2 * math.pi * t
    for side, s in (("Left", 1), ("Right", -1)):
        p[side + "UpLeg"] = (-88, 0, s * -4)
        p[side + "Leg"] = (88, 0, 0)
        p[side + "IK"] = (s * 0.16, -0.30, 1.0, s * 0.8, 0.6, -0.1)
    p["Spine"] = (-5, 0, 0)
    p["Chest"] = (1.5 * math.sin(ph), 0, 0)
    p["Head"] = (3, 0, 4 * math.sin(ph))
    return p


def keyed(keys, loop=True):
    """Interpolate a list of (time 0..1, pose dict) with smoothstep."""
    def fn(t):
        for (t0, a), (t1, b) in zip(keys, keys[1:]):
            if t0 <= t <= t1:
                s = 0 if t1 == t0 else (t - t0) / (t1 - t0)
                s = s * s * (3 - 2 * s)
                out = {}
                for k in set(a) | set(b):
                    va, vb = a.get(k, b.get(k)), b.get(k, a.get(k))
                    out[k] = tuple(x + (y - x) * s for x, y in zip(va, vb))
                return out
        return dict(keys[-1][1])
    return fn


def with_(d, **kw):
    out = dict(d)
    out.update(kw)
    return out


def smoke():
    rest = with_(base(), LeftIK=(0.05, -0.22, 1.06, 1, 0.3, -0.6), RightIK=(-0.22, -0.25, 1.12, -0.6, 0.6, -0.6),
                 RightHandYaw=(0,))
    # at the mouth the hand turns round so the cigarette's filter is at the lips
    # (the held hand hangs below the wrist, so the target sits a little higher and further out than the lips)
    puff = with_(rest, RightIK=(0.01, -0.22, 1.64, -0.8, 0.1, -0.6), Head=(3, 0, 0), RightHandYaw=(180,))
    exhale = with_(rest, Head=(-7, 0, 0), Chest=(2, 0, 0))
    return keyed([(0, rest), (0.16, rest), (0.3, puff), (0.48, with_(puff, Chest=(2.5, 0, 0))),
                  (0.62, exhale), (0.75, rest), (1, rest)])


def raise_glass():
    rest = with_(base(), RightIK=(-0.2, -0.3, 1.08, -0.5, 0.7, -0.5), RightHandYaw=(0,))   # glass stays upright
    up = with_(rest, RightIK=(-0.16, -0.47, 1.58, -0.6, 0.5, -0.6), Head=(-5, 0, 0), Chest=(-2, 0, 0))
    clink = with_(up, RightIK=(-0.14, -0.5, 1.6, -0.6, 0.5, -0.6))
    return keyed([(0, rest), (0.15, rest), (0.33, up), (0.4, clink), (0.47, up), (0.62, up), (0.8, rest), (1, rest)])


def fall():
    stand = base()
    buckle = with_(stand, root=(0, 0.02, -0.14), Spine=(12, 0, 0), Head=(10, 0, 0),
                   LeftUpLeg=(-25, 0, 0), RightUpLeg=(-22, 0, 0), LeftLeg=(55, 0, 0), RightLeg=(50, 0, 0),
                   LeftArmDir=(0.6, -0.5, -0.5), RightArmDir=(-0.6, -0.5, -0.5),
                   LeftForeArmDir=(0.5, -0.7, -0.3), RightForeArmDir=(-0.5, -0.7, -0.3))
    tip = with_(buckle, root=(0, 0.18, -0.42), Hips=(-45, 0, 0), Spine=(-5, 0, 0), Head=(14, 0, 0),
                LeftUpLeg=(-30, 0, 0), RightUpLeg=(-26, 0, 0), LeftLeg=(45, 0, 0), RightLeg=(40, 0, 0),
                LeftArmDir=(0.8, -0.3, 0.4), RightArmDir=(-0.8, -0.3, 0.4),
                LeftForeArmDir=(0.7, -0.2, 0.6), RightForeArmDir=(-0.7, -0.2, 0.6))
    down = with_(tip, root=(0, 0.3, -0.72), Hips=(-88, 0, 0), Spine=(0, 0, 0), Head=(-6, 0, 0),
                 LeftUpLeg=(4, 0, 5), RightUpLeg=(4, 0, -8), LeftLeg=(10, 0, 0), RightLeg=(6, 0, 0),
                 LeftArmDir=(1, 0.1, -0.05), RightArmDir=(-1, 0.1, -0.05),
                 LeftForeArmDir=(1, -0.1, -0.1), RightForeArmDir=(-1, 0.2, -0.1))
    settle = with_(down, root=(0, 0.3, -0.73), Head=(-10, 0, 18), LeftLeg=(14, 0, 0))
    return keyed([(0, stand), (0.18, buckle), (0.42, tip), (0.62, down), (0.75, settle), (1, settle)], loop=False)


ACTIONS = [  # name, frames (30 fps), pose function, loops
    ("Idle", 72, idle, True),
    ("Walk", 32, lambda t: gait(t), True),
    ("Run", 20, lambda t: gait(t, amp=38, knee=85, bob=0.05, arm=32, lean=10, fore=80, twist=1.3), True),
    ("Limp", 40, lambda t: gait(t, amp=22, knee=40, bob=0.02, arm=10, lean=2, bad="Left"), True),
    ("Smoke", 150, smoke(), True),
    ("RaiseGlass", 120, raise_glass(), True),
    ("Sit", 60, sit, True),
    ("Fall", 45, fall(), False),
]


def apply_pose(arm, pose):
    local, loc = solve(pose)
    for b in ORDER:
        arm.pose.bones[b].rotation_quaternion = local[b]
    arm.pose.bones["Hips"].location = loc


def make_actions(arm):
    arm.animation_data_create()
    for name, frames, fn, loop in ACTIONS:
        act = bpy.data.actions.new(name)
        act.use_fake_user = True
        arm.animation_data.action = act
        prev = {}
        for f in range(frames + 1):
            t = (f % frames) / frames if loop else f / frames
            local, loc = solve(fn(t))
            for b in ORDER:
                pb = arm.pose.bones[b]
                q = local[b]
                if b in prev:
                    q.make_compatible(prev[b])
                prev[b] = q
                pb.rotation_quaternion = q
                pb.keyframe_insert("rotation_quaternion", frame=f, group=b)
            pb = arm.pose.bones["Hips"]
            pb.location = loc
            pb.keyframe_insert("location", frame=f, group="Hips")
        act.frame_range = (0, frames)
        act.use_frame_range = True
        try:
            act.use_cyclic = loop
        except AttributeError:
            pass
    arm.animation_data.action = bpy.data.actions["Idle"]


def setup_person():
    arm, mesh, sockets, tris = build_person()
    for b in ORDER:
        MB[b] = arm.data.bones[b].matrix_local.to_quaternion()
    return arm, mesh, sockets, tris


# ---------------------------------------------------------------- accessories (pivot = socket)

def cap(m):
    m.lathe("Cap", [(0, 0.172), (0.06, 0.168), (0.11, 0.15), (0.14, 0.115), (0.153, 0.075), (0.153, 0.045), (0, 0.045)],
            seg=16, scale=(1, 1.06, 1))
    m.cyl("Cap", 0.105, 0.012, (0, -0.185, 0.04), (-8, 0, 0), seg=14, scale=(1, 0.75, 1), smooth=False)
    m.sphere("Cap", 0.013, (0, 0, 0.172), seg=8, rings=5)


def hard_hat(m):
    m.lathe("HardHat", [(0, 0.205), (0.07, 0.2), (0.12, 0.175), (0.15, 0.135), (0.162, 0.09), (0.162, 0.065), (0, 0.065)],
            seg=18, scale=(1, 1.08, 1))
    m.cyl("HardHat", 0.19, 0.012, (0, -0.025, 0.058), seg=20, scale=(1, 1.12, 1), smooth=False)
    m.box("HardHat", (0.035, 0.3, 0.025), (0, -0.01, 0.19), (0, 0, 0), bevel=0.01)


def glasses(m):
    for s in (1, -1):
        m.torus("Glasses", 0.032, 0.0055, (s * 0.047, -0.137, 0.02), (90, 0, 0), seg=14, tseg=5)
        m.cyl("Lens", 0.031, 0.003, (s * 0.047, -0.136, 0.02), (90, 0, 0), seg=14, smooth=False)
        m.tube("Glasses", [(s * 0.078, -0.135, 0.028), (s * 0.118, -0.11, 0.03), (s * 0.126, 0.0, 0.025),
                           (s * 0.122, 0.02, 0.0)], 0.0045, seg=5)
    m.tube("Glasses", [(-0.016, -0.14, 0.03), (0, -0.145, 0.034), (0.016, -0.14, 0.03)], 0.004, seg=5)


def tie(m):
    m.box("Tie", (0.042, 0.03, 0.036), (0, -0.14, 0.245), (12, 0, 0), bevel=0.01)
    m.prism("Tie", [(-0.018, 0.232), (0.018, 0.232), (0.036, -0.06), (0, -0.1), (-0.036, -0.06)], 0.008,
            (0, -0.158, 0), (4, 0, 0))


def backpack(m):
    m.box("Backpack", (0.32, 0.16, 0.42), (0, 0.235, -0.02), bevel=0.045, segments=2)
    m.box("Backpack", (0.24, 0.06, 0.16), (0, 0.33, -0.12), bevel=0.02)
    m.box("BackpackTrim", (0.25, 0.008, 0.02), (0, 0.362, -0.05))
    m.torus("BackpackTrim", 0.035, 0.009, (0, 0.2, 0.19), (90, 0, 0), arc=(0, 180), seg=8, tseg=5)
    for s in (1, -1):
        m.tube("BackpackTrim", [(s * 0.09, 0.17, 0.16), (s * 0.095, 0.08, 0.28), (s * 0.1, -0.06, 0.275),
                                (s * 0.11, -0.15, 0.15), (s * 0.12, -0.155, 0.0), (s * 0.15, -0.08, -0.12),
                                (s * 0.13, 0.17, -0.16)], 0.012, seg=5, smooth=False)


def vest(m):
    prof = [(0.234, -0.25), (0.238, -0.15), (0.238, 0.0), (0.233, 0.11), (0.22, 0.2), (0.185, 0.265), (0.13, 0.29)]
    m.lathe("HighVisVest", prof, seg=16, scale=(1, 0.69, 1), cap=False)
    for z in (-0.13, -0.03):
        m.torus("VestStripe", 0.24, 0.012, (0, 0, z), seg=16, tseg=4, scale=(1, 0.69, 1), smooth=False)


def clipboard(m):
    """Carried at the side with the arm hanging, gripped by its top edge, the paper facing out."""
    m.box("Clipboard", (0.012, 0.23, 0.32), (0, -0.02, -0.17), bevel=0.003)
    m.box("Paper", (0.002, 0.2, 0.27), (-0.008, -0.02, -0.19))
    m.box("ClipMetal", (0.014, 0.08, 0.035), (-0.006, -0.02, -0.03), bevel=0.003)


def arc_points(centre, radius, a0, a1, steps=8):
    """Points on a circle in the YZ plane (the model's forward-up plane), from angle a0 to a1 in degrees."""
    return [(centre[0], centre[1] + radius * math.cos(math.radians(a)), centre[2] + radius * math.sin(math.radians(a)))
            for a in [a0 + (a1 - a0) * i / steps for i in range(steps + 1)]]


def umbrella(m):
    """Like the user's reference (Art/References/HandHeld): eight domed panels with a contrasting trim round the
    edge, a thin metal shaft with a tip on top and a point at each rib, and a wooden J-hook handle. The origin is
    the grip (the straight part of the handle). The canopy is its own material, so each person's colour tints it."""
    m.tube("UmbrellaHandle", [(0, 0, -0.02), (0, 0, 0.17)], 0.019, seg=8)
    m.tube("UmbrellaHandle", arc_points((0, -0.055, -0.02), 0.055, 0, -180, 10), 0.017, seg=8)  # the J hook
    m.tube("UmbrellaShaft", [(0, 0, 0.16), (0, 0, 1.26)], 0.008, seg=6)
    canopy = [(0.53, 1.0), (0.48, 1.08), (0.37, 1.16), (0.21, 1.225), (0.06, 1.255), (0, 1.26)]
    m.lathe("Umbrella", canopy, seg=8, smooth=False)
    m.lathe("UmbrellaTrim", [(0.537, 0.997), (0.501, 1.052)], seg=8, smooth=False, cap=False)  # the band round the edge
    m.cyl("UmbrellaShaft", 0.011, 0.075, (0, 0, 1.25), seg=6)
    for k in range(8):  # a little point at the end of each rib
        a = math.radians(k * 45)
        m.sphere("UmbrellaShaft", 0.012, (0.535 * math.cos(a), 0.535 * math.sin(a), 0.995), seg=6, rings=4)


def briefcase(m):
    """Silver (the Gala's "silver briefcase"), in the shape of the user's reference: a flap folding over the top
    and down each face, a brass clasp on it, and the handle on top. The origin is the top of the handle."""
    m.box("Briefcase", (0.095, 0.42, 0.30), (0, 0, -0.22), bevel=0.012, segments=2)
    m.box("BriefcaseFlap", (0.103, 0.405, 0.008), (0, 0, -0.068), bevel=0.003)
    for x in (-0.0505, 0.0505):
        m.box("BriefcaseFlap", (0.006, 0.405, 0.12), (x, 0, -0.124), bevel=0.002)
        m.box("BriefcaseClasp", (0.012, 0.05, 0.03), (x * 1.11, 0, -0.19), bevel=0.003)
        m.box("BriefcaseClasp", (0.008, 0.028, 0.03), (x * 1.06, 0, -0.215), bevel=0.002)
    m.torus("BriefcaseHandle", 0.05, 0.011, (0, 0, -0.06), (90, 0, 90), arc=(0, 180), seg=8, tseg=5)
    for y in (-0.05, 0.05):
        m.box("BriefcaseHandle", (0.03, 0.022, 0.02), (0, y, -0.066), bevel=0.003)


def cane(m):
    """A walking stick with a round crook: the hand rests on top of the crook (the origin), the stick goes
    straight down from the front of the crook to the ground, 0.9 m below."""
    crook_centre = (0, 0.0, -0.06)
    m.tube("Cane", arc_points(crook_centre, 0.046, -35, 180, 12), 0.015, seg=8)  # over the top, from the back end round to the front
    m.tube("Cane", [(0, -0.046, -0.06), (0, -0.046, -0.86)], 0.014, seg=8)
    m.cyl("CaneTip", 0.017, 0.04, (0, -0.046, -0.9), seg=8)


def cigarette(m):
    """Across the fingertips: the filter end towards the thumb side, the lit end sticking out the other way.
    In Smoke the hand turns to face the mouth, which puts the filter at the lips."""
    y = -0.06
    m.tube("CigaretteFilter", [(-0.03, y, 0.0), (-0.014, y, 0.0)], 0.0047, seg=6)
    m.tube("Cigarette", [(-0.015, y, 0.0), (0.05, y + 0.022, 0.0)], 0.0045, seg=6)
    m.sphere("CigaretteTip", 0.005, (0.051, y + 0.022, 0.0), seg=6, rings=4)


def champagne_glass(m):
    m.cyl("ChampagneGlass", 0.032, 0.004, (0, -0.03, -0.07), seg=12)
    m.tube("ChampagneGlass", [(0, -0.03, -0.066), (0, -0.03, 0.025)], 0.0035, seg=6)
    m.lathe("ChampagneGlass", [(0, 0.022), (0.016, 0.03), (0.026, 0.07), (0.028, 0.12), (0.027, 0.16)],
            (0, -0.03, 0), seg=12, cap=False)
    m.lathe("Champagne", [(0, 0.026), (0.015, 0.033), (0.024, 0.07), (0.026, 0.12), (0, 0.12)], (0, -0.03, 0), seg=12)


def phone(m):
    ph = Matrix.Translation((0.0, -0.05, 0.02)) @ Euler((math.radians(-35), 0, 0)).to_matrix().to_4x4()
    m.box("Phone", (0.075, 0.155, 0.009), parent=ph, bevel=0.004)
    m.box("PhoneScreen", (0.066, 0.142, 0.001), (0, 0, 0.0047), parent=ph)


ACCESSORIES = [  # name, builder, socket, palette, how it's worn
    ("Cap", cap, "Socket Head", {"Cap": (0.33, 0.42, 0.55)}, "on the head"),
    ("HardHat", hard_hat, "Socket Head", {"HardHat": (0.98, 0.78, 0.22)}, "on the head"),
    ("Glasses", glasses, "Socket Head", {"Glasses": (0.12, 0.12, 0.14), "Lens": {"rgb": (0.55, 0.65, 0.72), "alpha": 0.45}},
     "on the face; tint Lens dark for sunglasses"),
    ("Tie", tie, "Socket Chest", {"Tie": (0.70, 0.25, 0.22)}, "on the shirt front"),
    ("Backpack", backpack, "Socket Chest", {"Backpack": (0.85, 0.55, 0.30), "BackpackTrim": (0.36, 0.30, 0.26)}, "on the back"),
    ("HighVisVest", vest, "Socket Chest", {"HighVisVest": (0.86, 0.95, 0.28), "VestStripe": (0.85, 0.86, 0.86)}, "over the jacket"),
    ("Clipboard", clipboard, "Socket RightHand", {"Clipboard": (0.62, 0.45, 0.30), "Paper": (0.97, 0.95, 0.90),
                                                  "ClipMetal": (0.70, 0.71, 0.73)}, "held in front, forearm forward"),
    ("Umbrella", umbrella, "Socket RightHand", {"Umbrella": (0.80, 0.36, 0.33), "UmbrellaHandle": (0.45, 0.28, 0.16),
                                                 "UmbrellaShaft": {"rgb": (0.76, 0.77, 0.79), "metal": 0.6, "rough": 0.35},
                                                 "UmbrellaTrim": (0.95, 0.80, 0.30)},
     "open, held up with the forearm forward"),
    ("Briefcase", briefcase, "Socket RightHand", {"Briefcase": {"rgb": (0.78, 0.79, 0.81), "metal": 0.6, "rough": 0.35},
                                                  "BriefcaseFlap": {"rgb": (0.68, 0.69, 0.72), "metal": 0.6, "rough": 0.4},
                                                  "BriefcaseClasp": {"rgb": (0.85, 0.66, 0.28), "metal": 0.8, "rough": 0.3},
                                                  "BriefcaseHandle": (0.20, 0.19, 0.20)}, "carried with the arm hanging"),
    ("Cane", cane, "Socket RightHand", {"Cane": (0.36, 0.24, 0.17), "CaneTip": (0.15, 0.14, 0.14)},
     "with the arm hanging, tip on the ground"),
    ("Cigarette", cigarette, "Socket RightHand", {"Cigarette": (0.96, 0.95, 0.92), "CigaretteFilter": (0.89, 0.63, 0.31),
                                                  "CigaretteTip": {"rgb": (1.0, 0.45, 0.15), "emit": 4.0}}, "between the fingers"),
    ("ChampagneGlass", champagne_glass, "Socket RightHand", {"ChampagneGlass": {"rgb": (0.85, 0.92, 0.95), "alpha": 0.35, "rough": 0.1},
                                                             "Champagne": (0.95, 0.82, 0.45)}, "upright in the hand"),
    ("Phone", phone, "Socket RightHand", {"Phone": (0.16, 0.16, 0.18), "PhoneScreen": {"rgb": (0.60, 0.78, 0.92), "emit": 0.6}},
     "in the palm, screen up"),
]


# ---------------------------------------------------------------- save

def save_person():
    K.fresh("Person")
    arm, mesh, sockets, tris = setup_person()
    make_actions(arm)
    K.save_blend(os.path.join(OUT, "Person.blend"))
    # Apply Transform is off for the rig: Blender documents it as broken with armatures and animation
    K.export_fbx([arm, mesh] + sockets, os.path.join(OUT, "Person.fbx"), apply_transform=False, anim=True,
                 types=("ARMATURE", "MESH", "EMPTY"))
    print("[TC] Person tris", tris, "dims", K.dims_unity(mesh))


def save_accessory(name):
    fn, socket, pal = next((a[1], a[2], a[3]) for a in ACCESSORIES if a[0] == name)
    K.fresh(name)
    m = K.Model(name, pal)
    fn(m)
    tris = m.tris()
    obj = m.build()
    K.save_blend(os.path.join(OUT, name + ".blend"))
    K.export_fbx([obj], os.path.join(OUT, name + ".fbx"))
    print("[TC]", name, "tris", tris, "dims", K.dims_unity(obj))


VIEWS = {  # name: (file, eye, target, lens angle, size)
    "preview": ("Preview.png", (0, -13.5, 2.6), (0, 0, 0.85), 22, (800, 340)),
    "close": ("close.png", (-1.6, -4.2, 1.5), (-2.6, 0, 0.95), 28, (640, 360)),
    "side": ("side.png", (-9.0, -2.0, 1.4), (0, 0, 0.9), 26, (800, 340)),
}


def preview(view="preview"):
    file, eye, target, lens, size = VIEWS[view]
    sc = K.fresh("Preview")
    arm, mesh, sockets, _ = setup_person()
    acc = {}
    for name, fn, socket, pal, _ in ACCESSORIES:
        m = K.Model(name, pal)
        fn(m)
        acc[name] = (m.build(), socket)
    lineup = [
        (idle, 0.3, ["Cap", "Briefcase"], {"Jacket": (0.47, 0.60, 0.74)}),
        (lambda t: gait(t), 0.2, ["HardHat", "HighVisVest", "Clipboard"], {"Jacket": (0.40, 0.42, 0.45)}),
        (lambda t: gait(t, amp=38, knee=85, bob=0.05, arm=32, lean=10, fore=80, twist=1.3), 0.25, ["Backpack", "Cap"], {"Jacket": (0.62, 0.74, 0.52)}),
        (lambda t: gait(t, amp=22, knee=40, bob=0.02, arm=10, lean=2, bad="Left"), 0.0, ["Cane"], {"Jacket": (0.62, 0.50, 0.40)}),
        (smoke(), 0.4, ["Glasses", "Cigarette"], {"Jacket": (0.80, 0.55, 0.45)}),
        (raise_glass(), 0.45, ["Tie", "Glasses", "ChampagneGlass"], {"Jacket": (0.25, 0.27, 0.32)}),
        (lambda t: with_(base(), RightIK=(-0.26, -0.29, 1.12, -0.5, 0.6, -0.6), RightHandYaw=(0,)), 0, ["Umbrella"], {"Jacket": (0.85, 0.76, 0.52)}),
        (sit, 0.0, ["Phone"], {"Jacket": (0.55, 0.45, 0.65)}),
        (fall(), 1.0, [], {"Jacket": (0.70, 0.40, 0.38)}),
    ]
    for i, (fn, t, items, colours) in enumerate(lineup):
        a2, m2 = arm.copy(), mesh.copy()
        m2.data = mesh.data.copy()
        for slot in m2.material_slots:
            if slot.material.name in colours:
                mat = slot.material.copy()
                bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
                bsdf.inputs["Base Color"].default_value = (*[K._lin(c) for c in colours[slot.material.name]], 1)
                slot.material = mat
        sc.collection.objects.link(a2)
        sc.collection.objects.link(m2)
        m2.parent = a2
        m2.modifiers["Armature"].object = a2
        a2.location = ((i - 4) * 1.05, 0, 0)
        socks = {}
        for e in sockets:
            e2 = e.copy()
            e2.parent = a2
            sc.collection.objects.link(e2)
            socks[e.name] = e2
        apply_pose(a2, fn(t))
        for it in items:
            o, socket = acc[it]
            o2 = o.copy()
            sc.collection.objects.link(o2)
            o2.parent = socks[socket]
            o2.matrix_parent_inverse = Matrix.Identity(4)
            # the exported FBX holds the mesh Y-up; here it is Z-up, so undo the socket's +90 deg turn
            o2.location, o2.rotation_euler = (0, 0, 0), (-SOCKET_FIX.to_euler().x, 0, 0)
    for o in [arm, mesh] + sockets + [a[0] for a in acc.values()]:
        bpy.data.objects.remove(o)
    ground = K.Model("Ground", {"Ground": (0.80, 0.74, 0.62)})
    ground.box("Ground", (14, 6, 0.02), (0, 0, -0.01))
    ground.build()
    K.preview_setup(sc, eye=eye, target=target, lens_angle=lens, size=size, sun_dir=(0.4, 0.7, -0.6))
    scratch = os.environ.get("TC_SCRATCH", OUT)
    K.render(os.path.join(OUT if view == "preview" else scratch, file))


if __name__ == "__main__":
    want = K.args()
    if not want or "Person" in want:
        save_person()
    for a in ACCESSORIES:
        if not want or a[0] in want:
            save_accessory(a[0])
    for v in VIEWS:
        if (not want and v == "preview") or v in want:
            preview(v)
