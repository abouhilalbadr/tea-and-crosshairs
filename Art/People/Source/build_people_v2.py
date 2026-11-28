"""Tea & Crosshairs - People v2: a livelier man after Art/References/Characters (faceted, minimal, with a face,
hands with a thumb, a jacket over a shirt, creased trousers and shoes with soles). Same rig, sockets and
actions as build_people.py (imported from it), plus HoldUmbrella and PhoneToEar.

Headless:  blender -b --factory-startup --python Art/People/Source/build_people_v2.py -- [Man Hair_Short preview]

Saved as Man.blend / Man.fbx and Hair_Short.blend / .fbx for review; Person.* stays as it was until approved.
"""
import bpy, bmesh, math, os, sys, random
from mathutils import Vector, Matrix, Euler

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_people as P
K = P.K

OUT = P.OUT
SZ, LX = P.SZ, P.LX

MAN = {"Jacket": (0.42, 0.56, 0.76), "Trousers": (0.58, 0.57, 0.55), "Skin": (0.93, 0.76, 0.62),
       "Hair": (0.42, 0.27, 0.18), "Shoes": (0.58, 0.36, 0.22),
       "Shirt": (0.82, 0.82, 0.80), "Buttons": (0.32, 0.32, 0.34), "Features": (0.18, 0.13, 0.11),
       "Blush": (0.95, 0.68, 0.64), "Sole": (0.28, 0.20, 0.15)}

# the jacket's outline (radius, z) round the body; its depth is RY x the radius
JACKET = [(0, 0.80), (0.198, 0.80), (0.208, 0.86), (0.204, 0.98), (0.208, 1.12), (0.212, 1.26), (0.204, 1.35),
          (0.178, 1.42), (0.135, 1.47), (0.075, 1.495), (0, 1.5)]
HS = 1.09   # the head is a little bigger than v1's, as in the references
RY = 0.66


def jacket_r(z):
    for (r0, z0), (r1, z1) in zip(JACKET[1:], JACKET[2:]):
        if z0 <= z <= z1:
            return r0 + (r1 - r0) * (z - z0) / (z1 - z0)
    return JACKET[1][0]


def front_y(x, z, off=0.0):
    """The jacket's front surface at (x, z), pushed `off` further out."""
    r = jacket_r(z)
    return -RY * math.sqrt(max(0.0, r * r - x * x)) - off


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


def conform(m, mat, region, z0, z1, rows, cols, off, thick=0.0):
    """A patch lying on the jacket front between z0..z1, x from region(z); solidified if thick > 0."""
    bm = m.bm
    grid = []
    for i in range(rows + 1):
        z = z0 + (z1 - z0) * i / rows
        xa, xb = region(z)
        row = []
        for j in range(cols + 1):
            x = xa + (xb - xa) * j / cols
            row.append(bm.verts.new((x, front_y(x, z, off), z)))
        grid.append(row)
    faces = [bm.faces.new((grid[i][j], grid[i][j + 1], grid[i + 1][j + 1], grid[i + 1][j]))
             for i in range(rows) for j in range(cols)]
    if thick > 0:   # give the patch an edge, so the lapel or pocket shows as a step on the jacket
        before = set(bm.faces)
        bmesh.ops.solidify(bm, geom=faces, thickness=thick)
        faces = faces + list(set(bm.faces) - before)
    return m._done(faces, mat, False, weight=torso_w)


# ---------------------------------------------------------------- the man

def man_mesh(m):
    hc = Vector((0, 0, 1.625))
    hm = Matrix.Translation(hc) @ Matrix.Diagonal((HS, HS, HS, 1)) @ Matrix.Translation(-hc)   # the face is made at v1 size, then scaled
    # --- head: a faceted ball with a narrower jaw and a flatter face
    head = m.sphere("Skin", 0.13, hc, (0.93, 1.0, 1.1), seg=16, rings=12, smooth=False, weight="Head")
    for v in {v for f in head for v in f.verts}:
        d = v.co - hc
        if d.z < -0.02:
            t = min(1.0, (-0.02 - d.z) / 0.12)
            d.x *= 1 - 0.24 * t
            if d.y > 0:
                d.y *= 1 - 0.2 * t
        if d.y < -0.08:
            d.y = (d.y + 0.08) * 0.55 - 0.08
        v.co = hc + d
    parts = list(head)
    parts += m.cyl("Skin", 0.02, 0.036, (0, -0.1, 1.606), (102, 0, 0), r2=0.0, seg=4, smooth=False, weight="Head")   # nose
    for s in (1, -1):
        parts += m.sphere("Skin", 1.0, (s * 0.117, 0.004, 1.612), (0.016, 0.03, 0.042), (0, 0, s * -12), seg=8, rings=5,
                          smooth=False, weight="Head")                                                        # ears
        parts += m.sphere("Features", 1.0, (s * 0.04, -0.103, 1.636), (0.0095, 0.006, 0.015), seg=8, rings=5, smooth=False,
                          weight="Head")                                                                      # eyes
        parts += m.box("Hair", (0.034, 0.008, 0.008), (s * 0.042, -0.101, 1.668), (0, s * 5, 0), weight="Head")    # brows, relaxed
        parts += m.cyl("Blush", 0.0145, 0.002, (s * 0.064, -0.0965, 1.596), (90, 0, s * 28), seg=8, smooth=False, weight="Head")
    parts += m.tube("Features", [(-0.022, -0.1, 1.567), (-0.009, -0.103, 1.561), (0.009, -0.103, 1.561), (0.022, -0.1, 1.567)],
                    0.0028, seg=4, smooth=False, weight="Head")                                               # smile
    bmesh.ops.transform(m.bm, matrix=hm, verts=list({v for f in parts if f.is_valid for v in f.verts}))
    m.cyl("Skin", 0.05, 0.11, (0, 0, 1.43), seg=8, smooth=False, weight="Neck")
    # --- shirt and jacket
    m.lathe("Trousers", [(0, 0.79), (0.14, 0.79), (0.18, 0.83), (0.19, 0.9), (0.19, 0.98), (0, 0.98)],
            seg=12, scale=(1, 0.7, 1), smooth=False, weight="Hips")
    m.lathe("Jacket", JACKET, seg=20, scale=(1, RY, 1), smooth=False, weight=torso_w)
    w = lambda z: 0.06 * max(0.0, z - 1.17) / 0.3
    conform(m, "Shirt", lambda z: (-w(z), w(z)), 1.17, 1.47, 6, 4, 0.004)                                   # shirt in the V
    m.torus("Shirt", 0.058, 0.012, (0, -0.005, 1.475), seg=10, tseg=4, scale=(1.0, 0.95, 1), smooth=False, weight="Chest")
    for s in (1, -1):                                                                                       # lapels
        conform(m, "Jacket", lambda z, s=s: tuple(sorted((s * (w(z) - 0.002), s * (w(z) + 0.012 + 0.05 * max(0.0, z - 1.18) / 0.27)))),
                1.18, 1.45, 5, 2, 0.006, thick=0.008)
        conform(m, "Jacket", lambda z, s=s: tuple(sorted((s * 0.07, s * 0.17))), 0.86, 0.955, 2, 3, 0.004, thick=0.006)     # pockets
        conform(m, "Jacket", lambda z, s=s: tuple(sorted((s * 0.065, s * 0.175))), 0.955, 0.985, 1, 3, 0.01, thick=0.006)  # flaps
    m.torus("Jacket", 0.076, 0.021, (0, 0.0, 1.47), arc=(5, 175), seg=10, tseg=4, scale=(1.12, 0.9, 1), smooth=False, weight="Chest")
    for z in (1.12, 1.03):
        m.cyl("Buttons", 0.011, 0.006, (-0.012, front_y(0.012, z, 0.001), z), (90, 0, 0), seg=8, smooth=False, weight=torso_w)
    m.box("Jacket", (0.006, 0.006, 0.3), (0.0, front_y(0, 0.95, 0.002), 0.95), weight=torso_w)               # front edge
    # --- arms, shirt cuffs, hands with a thumb
    for side, s in (("Left", 1), ("Right", -1)):
        m.lathe("Jacket", [(0, 0), (0.05, 0.0), (0.057, 0.03), (0.058, 0.06), (0.055, 0.225), (0.05, 0.255), (0, 0.265)],
                (s * 0.255, 0, SZ), (0, s * 90, 0), seg=12, smooth=False, weight=side + "Arm")   # starts at the joint
        m.lathe("Jacket", [(0, 0), (0.048, 0.005), (0.052, 0.03), (0.049, 0.2), (0.048, 0.235), (0.048, 0.245), (0, 0.25)],
                (s * 0.495, 0, SZ), (0, s * 90, 0), seg=12, smooth=False, weight=side + "ForeArm")
        m.cyl("Shirt", 0.039, 0.03, (s * 0.735, 0, SZ), (0, s * 90, 0), seg=12, smooth=False, weight=side + "ForeArm")
        # a shoulder cap shared by the chest and the arm, so the hanging arm grows out of a sloped shoulder
        m.sphere("Jacket", 1.0, (s * 0.218, 0, SZ - 0.012), (0.072, 0.066, 0.046), seg=10, rings=6, smooth=False,
                 weight=lambda co, side=side: {"Chest": 0.55, side + "Arm": 0.45} if abs(co.x) > 0.2 else {"Chest": 1.0})
        m.box("Skin", (0.1, 0.092, 0.036), (s * 0.805, 0, SZ), bevel=0.013, weight=side + "Hand")             # palm
        for y in (-0.0225, 0.0225):   # mitten fingers in two blocks with a small split between them
            m.box("Skin", (0.082, 0.041, 0.027), (s * 0.89, y, SZ - 0.01), (0, s * 14, 0), bevel=0.009, weight=side + "Hand")
        m.tube("Skin", [(s * 0.772, -0.035, SZ - 0.004), (s * 0.804, -0.067, SZ - 0.013), (s * 0.834, -0.082, SZ - 0.02)],
               0.016, seg=6, smooth=False, weight=side + "Hand")                                               # thumb
        # --- legs with a crease down the front, shoes with soles and laces
        for prof, bone in (([(0, 0.47), (0.07, 0.475), (0.08, 0.52), (0.085, 0.7), (0.09, 0.86), (0.08, 0.9), (0, 0.91)], "UpLeg"),
                           ([(0, 0.075), (0.072, 0.08), (0.072, 0.2), (0.071, 0.45), (0.066, 0.5), (0, 0.51)], "Leg")):
            faces = m.lathe("Trousers", prof, (s * LX, 0, 0), seg=12, smooth=False, weight=side + bone)   # a vertex at the front
            for v in {v for f in faces for v in f.verts}:
                if abs(v.co.x - s * LX) < 1e-4 and v.co.y < -0.03:
                    v.co.y -= 0.01                                                                             # the crease
        foot_w = lambda co, side=side: {side + ("ToeBase" if co.y < -0.11 else "Foot"): 1}
        m.box("Shoes", (0.112, 0.27, 0.088), (s * LX, -0.06, 0.07), bevel=0.03, weight=foot_w)
        m.box("Sole", (0.12, 0.284, 0.028), (s * LX, -0.062, 0.014), bevel=0.006, weight=foot_w)
        m.box("Sole", (0.11, 0.075, 0.034), (s * LX, 0.045, 0.022), weight=foot_w)
        for k, y in enumerate((-0.08, -0.106, -0.132)):
            m.box("Sole", (0.056, 0.009, 0.007), (s * LX, y, 0.112 - k * 0.007), (-14, 0, 0), weight=foot_w)


def hair_short(m):
    """Short, side-swept hair of chunky locks round a cap; pivot = Socket Head (the head's centre)."""
    c = Vector((0, 0.006, 0.012))
    cap = m.sphere("Hair", 0.137, c, (0.97, 1.04, 1.1), seg=14, rings=10, smooth=False)
    drop = []
    for v in {v for f in cap for v in f.verts}:
        t = min(1, max(0, ((v.co.y - c.y) / 0.142 + 1) / 2))                    # 0 = forehead, 1 = nape
        side = abs(v.co.x) / 0.133
        if v.co.z - c.z < 0.05 - 0.13 * t - 0.03 * side:
            drop.append(v)
    bmesh.ops.delete(m.bm, geom=drop, context="VERTS")
    # flat, angular locks lying on the cap, swept from the crown to the front and over to one side
    locks = [((0.02, -0.085, 0.118), (0.085, 0.05, 0.022), (28, -8, -24)),     # the swoop over the forehead
             ((-0.05, -0.07, 0.112), (0.06, 0.05, 0.022), (30, 10, 28)),
             ((-0.03, -0.02, 0.142), (0.075, 0.07, 0.026), (12, 4, 18)),
             ((0.045, -0.03, 0.14), (0.075, 0.07, 0.026), (14, -6, -16)),
             ((0.0, 0.04, 0.142), (0.08, 0.075, 0.026), (-14, 0, 6)),
             ((0.0, 0.1, 0.09), (0.085, 0.05, 0.03), (-55, 0, 0))]
    for loc, scale, rot in locks:
        m.sphere("Hair", 1.0, loc, scale, rot, seg=6, rings=4, smooth=False)
    m.transform(Matrix.Diagonal((HS, HS, HS, 1)))   # sized to the v2 head


# ---------------------------------------------------------------- new actions

def hold_umbrella(t):
    p = P.idle(t)
    p.update(RightIK=(-0.2, -0.3, 1.27, -0.5, 0.6, -0.6), RightHandYaw=(0,))   # forearm forward, hand at chest height
    return p


def phone_to_ear(t):
    p = P.idle(t)
    ph = 2 * math.pi * t
    p.update(RightIK=(-0.17, -0.05, 1.58, -0.25, -0.7, -0.65), RightHandRot=(0, 90, 0),   # elbow down and forward
             Head=(0, -6, 4 * math.sin(ph)))
    return p


P.ACTIONS = P.ACTIONS + [("HoldUmbrella", 72, hold_umbrella, True), ("PhoneToEar", 90, phone_to_ear, True)]
P.person_mesh = man_mesh
P.PERSON = MAN


# ---------------------------------------------------------------- save and preview

def save_man():
    K.fresh("Man")
    arm, mesh, sockets, tris = P.setup_person()
    P.make_actions(arm)
    K.save_blend(os.path.join(OUT, "Man.blend"))
    K.export_fbx([arm, mesh] + sockets, os.path.join(OUT, "Man.fbx"), apply_transform=False, anim=True,
                 types=("ARMATURE", "MESH", "EMPTY"))
    print("[TC] Man tris", tris, "dims", K.dims_unity(mesh), "mats", [s.material.name for s in mesh.material_slots])


def save_hair():
    K.fresh("Hair_Short")
    m = K.Model("Hair_Short", {"Hair": MAN["Hair"]})
    hair_short(m)
    tris = m.tris()
    o = m.build()
    K.save_blend(os.path.join(OUT, "Hair_Short.blend"))
    K.export_fbx([o], os.path.join(OUT, "Hair_Short.fbx"))
    print("[TC] Hair_Short tris", tris, "dims", K.dims_unity(o))


def preview(name="Preview_v2.png", poses=None, eye=(0, -9.5, 1.05), target=(0, 0, 0.92), lens=12.5, height=440):
    sc = K.fresh("Preview")
    arm, mesh, sockets, _ = P.setup_person()
    hm = K.Model("Hair_Short", {"Hair": MAN["Hair"]})
    hair_short(hm)
    hair = hm.build()
    views = poses or [(0, P.idle, 0.0), (-90, P.idle, 0.0), (180, P.idle, 0.0)]
    for i, (rot, fn, t) in enumerate(views):
        a2, m2 = arm.copy(), mesh.copy()
        sc.collection.objects.link(a2)
        sc.collection.objects.link(m2)
        m2.parent, m2.modifiers["Armature"].object = a2, a2
        a2.location = ((i - (len(views) - 1) / 2) * 0.95, 0, 0)
        a2.rotation_euler = (0, 0, math.radians(rot))
        head = None
        for e in sockets:
            e2 = e.copy()
            e2.parent = a2
            sc.collection.objects.link(e2)
            if e.name == "Socket Head":
                head = e2
        P.apply_pose(a2, fn(t))
        if len(views) == 2 and lens < 10:   # close-up: stand the two side by side
            a2.location.x = (i - 0.5) * 0.45
        h2 = hair.copy()
        sc.collection.objects.link(h2)
        h2.parent = head
        h2.matrix_parent_inverse = Matrix.Identity(4)
        h2.location, h2.rotation_euler = (0, 0, 0), (-P.SOCKET_FIX.to_euler().x, 0, 0)
    for o in [arm, mesh, hair] + sockets:
        bpy.data.objects.remove(o)
    g = K.Model("Ground", {"Ground": (0.88, 0.78, 0.62)})
    g.box("Ground", (12, 8, 0.02), (0, 0, -0.01))
    g.build()
    n = len(views)
    K.preview_setup(sc, eye=eye, target=target, lens_angle=lens, size=(320 * n, height),
                    sun_dir=(0.35, 0.8, -0.5), world=(0.93, 0.82, 0.66), world_strength=0.8, sun=3.2)
    sc.view_settings.view_transform = "Standard"   # closer to the references' warm, saturated look
    K.render(os.path.join(OUT, name) if name == "Preview_v2.png" else os.path.join(os.environ.get("TC_SCRATCH", OUT), name))


if __name__ == "__main__":
    want = K.args()
    if not want or "Man" in want:
        save_man()
    if not want or "Hair_Short" in want:
        save_hair()
    if not want or "preview" in want:
        preview()
    if "faces" in want:
        preview("faces.png", [(0, P.idle, 0.0), (-35, P.idle, 0.0)])
    if "head" in want:
        preview("head.png", [(0, P.idle, 0.0), (-40, P.idle, 0.0)], eye=(0, -4.0, 1.62), target=(0, 0, 1.58), lens=9, height=360)
    if "poses" in want:
        preview("poses.png", [(0, hold_umbrella, 0.0), (0, phone_to_ear, 0.0), (-90, phone_to_ear, 0.0)])
