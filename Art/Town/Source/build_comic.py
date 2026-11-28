"""Tea & Crosshairs - the animals of the comic moments (the pigeon that flies through a shot).

Headless:  blender -b --factory-startup --python Art/Town/Source/build_comic.py -- [names...]

Front = Blender -Y (Unity +Z). Unlike the Town kit these are several objects in one file, because the game
moves the parts itself: FlyingPigeon = Body with WingL and WingR as children, each wing's pivot at its
shoulder, lying flat (the game flaps them about the bird's length). WingL is the bird's own left (Unity -X).
"""
import bpy, math, os, sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), "_Source"))
import tc_kit as K

OUT = os.path.join(K.ART, "Town")

# The same greys as the three pigeons on the bench (build_town.py)
PIGEON = {"Feathers": (0.55, 0.57, 0.62), "Wing": (0.48, 0.50, 0.56), "WingBar": (0.30, 0.31, 0.36), "Head": (0.35, 0.37, 0.42),
          "Neck": (0.42, 0.55, 0.52), "Beak": (0.30, 0.28, 0.28), "Feet": (0.86, 0.50, 0.50), "Eye": (0.95, 0.55, 0.15)}
SHOULDER = (0.055, -0.045, 0.03)


def body(m):
    """Stretched out in flight, 0.42 m from beak to tail; pivot = the middle of the body."""
    m.sphere("Feathers", 1.0, (0, 0, 0), (0.075, 0.16, 0.07), seg=10, rings=7)
    m.sphere("Feathers", 1.0, (0, 0.2, 0.005), (0.065, 0.1, 0.012), (-6, 0, 0), seg=8, rings=5)      # tail fan
    m.sphere("Neck", 0.052, (0, -0.125, 0.012), (1, 1.25, 1), seg=8, rings=5)
    m.sphere("Head", 0.046, (0, -0.175, 0.022), seg=10, rings=6)
    m.cyl("Beak", 0.012, 0.035, (0, -0.215, 0.016), (90, 0, 0), r2=0.004, seg=5)
    for s in (1, -1):
        m.sphere("Eye", 0.009, (s * 0.036, -0.19, 0.034), seg=6, rings=4)
        m.tube("Feet", [(s * 0.025, 0.04, -0.062), (s * 0.025, 0.1, -0.066)], 0.008, seg=4)       # tucked up


def wing(m, side):
    """One wing lying flat, its pivot at the shoulder; side = 1 for the bird's left (Blender +X)."""
    # Outline seen from above as (out from the shoulder, back along the body); the prism is turned to lie flat
    outline = [(0.0, -0.06), (0.12, -0.078), (0.24, -0.045), (0.32, 0.02), (0.28, 0.055), (0.17, 0.08), (0.06, 0.095), (0.0, 0.075)]
    tip = [(0.2, -0.055), (0.24, -0.045), (0.32, 0.02), (0.28, 0.055), (0.2, 0.074)]
    for mat, pts, th, lift in (("Wing", outline, 0.014, 0.0), ("WingBar", tip, 0.018, 0.0)):
        pts = [(side * x, y) for x, y in pts]
        m.prism(mat, pts if side > 0 else pts[::-1], th, (0, 0, lift), (-90, 0, 0), bevel=0.004)
    for y in (0.035, 0.065):                                                                       # the two dark bars
        m.box("WingBar", (0.13, 0.014, 0.017), (side * 0.085, y, 0.0), (0, 0, side * -6))


def feather(m):
    """A single small feather, 9 cm, lying flat with its quill at the pivot and its tip towards Unity +Z."""
    outline = [(0.0, 0.0), (0.012, -0.02), (0.014, -0.05), (0.008, -0.08), (0.0, -0.09), (-0.008, -0.08), (-0.014, -0.05), (-0.012, -0.02)]
    m.prism("Feathers", outline, 0.003, rot=(-90, 0, 0))
    m.box("Wing", (0.003, 0.085, 0.004), (0, -0.045, 0))


DOG = {"Fur": (0.86, 0.72, 0.50), "FurDark": (0.55, 0.38, 0.24), "FurLight": (0.96, 0.90, 0.78), "Nose": (0.20, 0.16, 0.15),
       "Collar": (0.86, 0.30, 0.25), "Sausage": (0.80, 0.42, 0.36), "SausageEnd": (0.93, 0.86, 0.74)}
DOG_HIP = 0.25           # how high the legs' pivots are: the legs are this long
DOG_LEGS = {"LegFL": (0.06, -0.15), "LegFR": (-0.06, -0.15), "LegBL": (0.06, 0.16), "LegBR": (-0.06, 0.16)}
DOG_TAIL = (0, 0.24, 0.38)
DOG_MOUTH = (0, -0.43, 0.40)


def dog_body(m):
    """A small terrier, 0.7 m nose to tail, 0.5 m to the top of the head; pivot on the ground under its middle."""
    m.sphere("Fur", 1.0, (0, 0, 0.32), (0.105, 0.25, 0.105), seg=10, rings=7)
    m.sphere("FurLight", 1.0, (0, -0.1, 0.285), (0.085, 0.13, 0.07), seg=8, rings=5)          # chest and belly
    m.sphere("FurDark", 1.0, (0.02, 0.1, 0.375), (0.08, 0.1, 0.06), seg=8, rings=5)          # a saddle patch
    m.sphere("Fur", 0.085, (0, -0.2, 0.36), (0.9, 1.1, 1.0), seg=8, rings=5)                 # neck
    m.sphere("Fur", 0.092, (0, -0.28, 0.44), seg=10, rings=7)                                 # head
    m.sphere("FurLight", 1.0, (0, -0.37, 0.415), (0.05, 0.075, 0.045), seg=8, rings=5)        # muzzle
    m.sphere("Nose", 0.02, (0, -0.44, 0.43), seg=6, rings=4)
    m.torus("Collar", 0.08, 0.014, (0, -0.21, 0.37), (65, 0, 0), seg=10, tseg=5)
    for s in (1, -1):
        m.sphere("Nose", 0.012, (s * 0.045, -0.35, 0.47), seg=6, rings=4)                    # eyes
        m.sphere("FurDark", 1.0, (s * 0.075, -0.26, 0.5), (0.035, 0.045, 0.06), (0, s * -25, 0), seg=6, rings=4)  # ears, flopped


def dog_leg(m):
    """One leg hanging from its pivot (the hip), with a paw."""
    m.cyl("Fur", 0.03, DOG_HIP - 0.03, (0, 0, -DOG_HIP + 0.03), r2=0.034, seg=6)
    m.sphere("FurLight", 1.0, (0, -0.012, -DOG_HIP + 0.028), (0.036, 0.05, 0.028), seg=6, rings=4)


def dog_tail(m):
    """Up and a little back from its pivot at the rump."""
    m.tube("Fur", [(0, 0, 0), (0, 0.04, 0.07), (0, 0.05, 0.13)], 0.02, seg=5)
    m.sphere("FurLight", 0.026, (0, 0.05, 0.15), seg=6, rings=4)


def sausages(m):
    """Four links on a string, hanging from the mouth (the pivot) and trailing back under the chest, between the
    front legs, so they show from either side."""
    pts = [(0, 0.02, -0.08), (0, 0.1, -0.19), (0, 0.2, -0.245), (0, 0.31, -0.26)]
    for i, p in enumerate(pts):
        tilt = (-55, -35, -12, 0)[i]
        m.sphere("Sausage", 1.0, p, (0.024, 0.052, 0.024), (tilt, 0, 0), seg=7, rings=5)
        m.sphere("SausageEnd", 0.012, (p[0], p[1] + 0.05, p[2] - 0.035 * math.sin(math.radians(-tilt))), seg=5, rings=3)


def dog_parts():
    """The dog as objects: Body, with the four legs, the tail and the sausages as its children."""
    tris = 0
    b = K.Model("Body", DOG)
    dog_body(b)
    tris += b.tris()
    root = b.build()
    objs = [root]

    def child(name, fn, at):
        nonlocal tris
        c = K.Model(name, DOG)
        fn(c)
        tris += c.tris()
        obj = c.build()
        obj.parent, obj.location = root, at
        objs.append(obj)
        return obj

    for name, (x, y) in DOG_LEGS.items():
        child(name, dog_leg, (x, y, DOG_HIP))
    child("Tail", dog_tail, DOG_TAIL)
    child("Sausages", sausages, DOG_MOUTH)
    return objs, tris


def save_dog():
    K.fresh("Dog")
    objs, tris = dog_parts()
    K.save_blend(os.path.join(OUT, "Dog.blend"))
    K.export_fbx(objs, os.path.join(OUT, "Dog.fbx"))
    print("[TC] Dog tris", tris, "dims", K.dims_unity(objs))


def preview_dog():
    sc = K.fresh("Preview")
    objs, _ = dog_parts()
    for o in objs:
        if o.name in ("LegFL", "LegBR"):
            o.rotation_euler = (math.radians(28), 0, 0)
        elif o.name in ("LegFR", "LegBL"):
            o.rotation_euler = (math.radians(-28), 0, 0)
    K.preview_setup(sc, (1.0, -1.1, 0.6), (0, 0, 0.28), 38, world=(0.86, 0.80, 0.70))
    K.render(os.path.join(OUT, "Previews", "Dog.png"))
    print("[TC] dog preview written")


def save_pigeon():
    K.fresh("FlyingPigeon")
    b = K.Model("Body", PIGEON)
    body(b)
    tris = b.tris()
    root = b.build()
    wings = []
    for name, side in (("WingL", 1), ("WingR", -1)):
        w = K.Model(name, PIGEON)
        wing(w, side)
        tris += w.tris()
        obj = w.build()
        obj.parent = root
        obj.location = (side * SHOULDER[0], SHOULDER[1], SHOULDER[2])
        wings.append(obj)
    K.save_blend(os.path.join(OUT, "FlyingPigeon.blend"))
    K.export_fbx([root] + wings, os.path.join(OUT, "FlyingPigeon.fbx"))
    print("[TC] FlyingPigeon tris", tris, "dims", K.dims_unity([root] + wings))


def save_feather():
    K.fresh("Feather")
    f = K.Model("Feather", PIGEON)
    feather(f)
    tris = f.tris()
    obj = f.build()
    K.save_blend(os.path.join(OUT, "Feather.blend"))
    K.export_fbx([obj], os.path.join(OUT, "Feather.fbx"))
    print("[TC] Feather tris", tris, "dims", K.dims_unity(obj))


def preview():
    sc = K.fresh("Preview")
    b = K.Model("Body", PIGEON)
    body(b)
    root = b.build()
    for name, side, flap in (("WingL", 1, -25), ("WingR", -1, 25)):
        w = K.Model(name, PIGEON)
        wing(w, side)
        obj = w.build()
        obj.parent = root
        obj.location = (side * SHOULDER[0], SHOULDER[1], SHOULDER[2])
        obj.rotation_euler = (0, math.radians(flap), 0)
    K.preview_setup(sc, (0.55, -0.75, 0.4), (0, 0, 0), 38, world=(0.74, 0.84, 0.92))
    K.render(os.path.join(OUT, "Previews", "FlyingPigeon.png"))
    print("[TC] preview written")


if __name__ == "__main__":
    names = K.args()
    if not names or "FlyingPigeon" in names:
        save_pigeon()
    if not names or "Feather" in names:
        save_feather()
    if not names or "Dog" in names:
        save_dog()
    if "preview" in names:
        preview()
    if "preview_dog" in names:
        preview_dog()
