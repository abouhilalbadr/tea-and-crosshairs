"""Tea & Crosshairs - Batch 7, Mountain Pass (Level5Builder).

Headless:  blender -b --factory-startup --python Art/Mountain/Source/build_mountain.py -- [names... preview]

Front = Blender -Y (Unity +Z). Pivot at the base centre unless noted.
"""
import bpy, bmesh, math, os, sys, random
from mathutils import Vector, Matrix, Euler, noise

sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), "_Source"))
import tc_kit as K

OUT = os.path.join(K.ART, "Mountain")


def police_booth(m):
    """2.6 x 2.6 x 2.2 booth with a 3 x 2.6 blue roof (top 2.85); door and counter window on the front (+Z)."""
    W, D, Hh = 2.6, 2.2, 2.6
    m.box("Paint", (W, D, 0.9), (0, 0, 0.45))
    for s in (1, -1):
        m.box("Paint", (0.25, D, Hh - 0.9), (s * (W / 2 - 0.125), 0, 0.9 + (Hh - 0.9) / 2))
    m.box("Paint", (W, 0.2, Hh - 0.9), (0, D / 2 - 0.1, 0.9 + (Hh - 0.9) / 2))
    m.box("Paint", (W, D, 0.3), (0, 0, Hh - 0.15))
    m.box("Glass", (W - 0.5, 0.04, 1.3), (0.3, -D / 2 + 0.02, 1.55))               # front window
    m.box("Glass", (0.04, D - 0.3, 1.3), (W / 2 - 0.02, 0, 1.55))
    m.box("Glass", (0.04, D - 0.3, 1.3), (-W / 2 + 0.02, 0, 1.55))
    m.box("Door", (0.8, 0.06, 2.1), (-0.75, -D / 2 - 0.01, 1.05))
    m.box("Trim", (1.2, 0.35, 0.06), (0.4, -D / 2 - 0.15, 0.95))                    # counter
    m.box("Trim", (W + 0.04, D + 0.04, 0.12), (0, 0, 0.92))
    m.box("Roof", (3.0, 2.6, 0.2), (0, 0, Hh + 0.15), bevel=0.03)
    m.box("Sign", (1.6, 0.05, 0.3), (0, -D / 2 - 0.03, Hh - 0.15))
    for k in range(6):
        m.box("SignLetter", (0.16, 0.02, 0.18), (-0.55 + k * 0.22, -D / 2 - 0.06, Hh - 0.15))
    m.cyl("Light", 0.12, 0.2, (0, 0, Hh + 0.25), seg=10)


def barrier_post(m):
    m.box("Post", (0.4, 0.4, 1.2), (0, 0, 0.6), bevel=0.03)
    m.box("Trim", (0.5, 0.5, 0.1), (0, 0, 0.05))
    m.cyl("Trim", 0.12, 0.5, (-0.25, 0, 1.0), (0, 90, 0), seg=10)                   # hinge housing


def barrier_arm(m):
    """The arm, lowered: from the hinge out along +Z (Unity) for 7 m, red and white; counterweight behind."""
    L = 7.0
    n = 10
    for i in range(n):
        y = -(0.25 + (i + 0.5) * L / n)
        m.box("Arm" if i % 2 == 0 else "ArmStripe", (0.12, L / n, 0.15), (0, y, 0), bevel=0.01)
    m.box("Trim", (0.25, 0.6, 0.3), (0, 0.4, 0), bevel=0.03)
    m.cyl("ArmStripe", 0.06, 0.08, (0, -L - 0.25, 0), (90, 0, 0), seg=8)


def radio_mast(m):
    """Concrete base 10 x 4 x 10, four legs at +-2 m, lattice bracing, the platform at 55.0 m (eye 56.7)
    with a railing, and an aerial up to 76 m with a red beacon."""
    m.box("Concrete", (10, 10, 4), (0, 0, 2), bevel=0.1)
    m.box("Door", (1.2, 0.08, 2.2), (0, -5.02, 1.1))
    legs = [(sx * 2, sy * 2) for sx in (1, -1) for sy in (1, -1)]
    for x, y in legs:
        m.box("Steel", (0.4, 0.4, 51.0), (x, y, 4 + 25.5))
    levels = [4 + k * 5.1 for k in range(11)]
    sides = [((2, 2), (2, -2)), ((2, -2), (-2, -2)), ((-2, -2), (-2, 2)), ((-2, 2), (2, 2))]
    for z0, z1 in zip(levels, levels[1:]):
        for (ax, ay), (bx, by) in sides:
            m.strip("Steel", (ax, ay, z1), (bx, by, z1), 0.14, 0.14)
            m.strip("Steel", (ax, ay, z0), (bx, by, z1), 0.1, 0.1)
            m.strip("Steel", (bx, by, z0), (ax, ay, z1), 0.1, 0.1)
    m.box("Steel", (6, 6, 0.3), (0, 0, 54.85))
    for (ax, ay), (bx, by) in [((3, 3), (3, -3)), ((3, -3), (-3, -3)), ((-3, -3), (-3, 3)), ((-3, 3), (3, 3))]:
        m.strip("Steel", (ax, ay, 56.1), (bx, by, 56.1), 0.06, 0.06)
        m.strip("Steel", (ax, ay, 55.0), (ax, ay, 56.1), 0.06, 0.06)
    for k in range(50):                                                              # ladder on one leg
        m.box("Steel", (0.5, 0.04, 0.04), (0, -2.15, 4.5 + k * 1.0))
    for s in (1, -1):
        m.box("Steel", (0.05, 0.05, 50.5), (s * 0.25, -2.15, 29.5))
    m.cyl("Steel", 0.18, 21.0, (0, 0, 55.0), r2=0.08, seg=8)                          # aerial to 76 m
    m.sphere("Beacon", 0.25, (0, 0, 76.1), seg=8, rings=5)
    for z, a in ((50.0, 30), (44.0, 200)):                                           # dishes
        d = Vector((math.cos(math.radians(a)), math.sin(math.radians(a)), 0))
        p = d * 2.6
        m.lathe("Dish", [(0, 0), (0.5, 0.15), (0.75, 0.35), (0, 0.3)], (p.x, p.y, z), (90, 0, a + 90), seg=12)


def rock_ledge(m):
    """24 x 38 x 18 rock pillar; its flat top is at 38.0 m (eye 39.7, 1.5 m from the north edge).
    Pivot: the base centre = the level's (LedgeEye.x -100, 0, LedgeEye.z - 7.5)."""
    rnd = random.Random(55)
    m.box("Rock", (22, 16, 38), (0, 0, 19))
    for i in range(34):                                                              # boulders over every face
        side = i % 4
        t = rnd.uniform(-0.85, 0.85)
        r = rnd.uniform(3.0, 5.5)
        sz = rnd.uniform(0.6, 1.0)
        z = min(rnd.uniform(2, 34), 37.0 - r * sz)                                    # never above the flat top
        c = ((11.0, t * 8, z), (-11.0, t * 8, z), (t * 11, 8.0, z), (t * 11, -8.0, z))[side]
        m.sphere("Rock" if i % 3 else "RockLight", r, c, (1.0, 0.8, sz), (0, 0, rnd.uniform(0, 90)), ico=1, smooth=False)
    m.box("RockLight", (24, 18, 1.2), (0, 0, 37.4), bevel=0.4)                       # the flat top (38.0)
    for i in range(10):
        m.sphere("Grass", rnd.uniform(0.4, 0.9), (rnd.uniform(-10, 10), rnd.uniform(-7, 7), 38.0), (1, 1, 0.4), ico=1, smooth=False)
    for i in range(5):                                                               # a little cairn
        m.sphere("RockLight", 0.5 - i * 0.07, (8, 4, 38.2 + i * 0.6), (1.2, 1, 0.7), ico=1, smooth=False)


def pine(m, h):
    """Trunk and three stacked cones; about 2.6 m wide like the placeholder's crowns."""
    m.cyl("Trunk", 0.25, h * 0.35, seg=6, r2=0.18, smooth=False)
    for k, (z0, r, ht) in enumerate(((0.25, 1.5, 0.45), (0.5, 1.2, 0.38), (0.72, 0.85, 0.3))):
        m.cyl("Pine" if k % 2 == 0 else "PineLight", r * h / 7.5, ht * h, (0, 0, z0 * h), r2=0.05, seg=7, smooth=False)


def tunnel_portal(m):
    """A concrete headwall 12 x 8 m with a 7 x 5.5 arched mouth, dark inside for 8 m. Pivot: the middle of
    the road at the mouth (front = Unity +Z): west tunnel turn +90 deg, east tunnel -90 deg."""
    W, Hh, ow, oh = 12.0, 8.0, 7.0, 5.5
    spring = oh - 1.5
    m.box("Concrete", ((W - ow) / 2, 1.0, Hh), (-(W + ow) / 4, 0.5, Hh / 2))
    m.box("Concrete", ((W - ow) / 2, 1.0, Hh), ((W + ow) / 4, 0.5, Hh / 2))
    m.box("Concrete", (ow, 1.0, Hh - oh), (0, 0.5, oh + (Hh - oh) / 2))
    arch = [(ow / 2 * math.cos(math.radians(a)), spring + 1.5 * math.sin(math.radians(a))) for a in range(0, 181, 15)]
    for (x0, z0), (x1, z1) in zip(arch, arch[1:]):
        m.prism("Concrete", [(x0, z0), (x1, z1), (x1, oh), (x0, oh)], 1.0, (0, 0.5, 0))
    for a in range(0, 181, 22):
        x, z = (ow / 2 + 0.3) * math.cos(math.radians(a)), spring + 1.8 * math.sin(math.radians(a))
        m.box("ConcreteTrim", (0.6, 0.2, 0.5), (x, -0.08, z), (0, -(a - 90), 0))
    m.box("ConcreteTrim", (W + 0.4, 1.3, 0.4), (0, 0.4, Hh + 0.2))
    m.box("Dark", (ow - 0.1, 8.0, 0.1), (0, 5.0, oh + 0.3))                           # inside: dark roof, walls, back
    for s in (1, -1):
        m.box("Dark", (0.1, 8.0, oh), (s * (ow / 2 - 0.05), 5.0, oh / 2))
    m.box("Dark", (ow, 0.1, oh + 0.5), (0, 9.0, (oh + 0.5) / 2))
    m.box("Road", (ow, 9.0, 0.05), (0, 4.5, 0.025))
    m.cyl("Lamp", 0.15, 0.1, (0, 0.95, spring + 1.3), (-90, 0, 0), seg=8)
    m.box("Sign", (2.4, 0.08, 0.6), (0, -0.05, oh + 0.9))


def guard_rail(m):
    """A 4 m section of steel guard rail (W-beam at 0.6-0.9 m) on two posts; sections join end to end along X."""
    L = 4.0
    for x in (-L / 2 + 0.2, L / 2 - 0.2):
        m.box("Post", (0.12, 0.12, 0.95), (x, 0.08, 0.475))
        m.box("Post", (0.1, 0.18, 0.1), (x, -0.02, 0.75))
    m.box("Steel", (L, 0.05, 0.12), (0, -0.12, 0.82))
    m.box("Steel", (L, 0.05, 0.12), (0, -0.12, 0.66))
    m.box("Steel", (L, 0.08, 0.06), (0, -0.1, 0.74))
    m.box("Reflector", (0.06, 0.02, 0.06), (0, -0.15, 0.74))


def road_bed(m):
    """A 10 m piece of road on its bed: 7 m asphalt (centre line dashed), a 3.5 m gravel shoulder on the valley
    side (Unity -Z) and 1 m on the hill side; the bed goes 8 m down. Pivot: the road centre at road level."""
    L = 10.0
    m.box("Bed", (L, 11.5, 8.0), (0, 1.25, -4.0))                                    # Unity z -7..4.5, like the level's beds
    m.box("Road", (L, 7.0, 0.04), (0, 0, 0.02))
    m.box("Gravel", (L, 3.5, 0.03), (0, 5.25, 0.015))
    m.box("Gravel", (L, 1.0, 0.03), (0, -4.0, 0.015))
    for y in (3.35, -3.35):
        m.box("Line", (L, 0.12, 0.01), (0, y, 0.045))
    for k in range(3):
        m.box("Line", (2.0, 0.12, 0.01), (-3.3 + k * 3.33, 0, 0.045))


def far_peak(m):
    """A big faceted peak for the horizon: about 300 x 230 x 260 m, snow on top. Pivot: base centre."""
    bm = m.bm
    n = 16
    grid = []
    for i in range(n + 1):
        row = []
        for j in range(n + 1):
            u, w = i / n * 2 - 1, j / n * 2 - 1
            r = math.hypot(u, w * 1.15)
            ridge = 0.25 * max(0.0, 1 - abs(w + 0.3 * u) * 3) * max(0.0, 1 - r)   # a shoulder running off the summit
            h = 230 * max(0.0, 1 - r) ** 1.35 + 60 * ridge + 14 * noise.noise(Vector((u * 3, w * 3, 0.5)))
            h = max(h, -6.0) if r < 1 else -6.0
            row.append(bm.verts.new((u * 150, w * 130, h)))
        grid.append(row)
    rock, snow = [], []
    for i in range(n):
        for j in range(n):
            q = (grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1])
            for tri in ((q[0], q[1], q[2]), (q[0], q[2], q[3])):   # triangles keep the facets crisp
                f = bm.faces.new(tri)
                (snow if f.calc_center_median().z > 150 else rock).append(f)
    bmesh.ops.recalc_face_normals(bm, faces=rock + snow)
    for f in rock + snow:
        if f.normal.z < 0:
            f.normal_flip()
    m._done(rock, "FarRock", False)
    m._done(snow, "Snow", False)


PAL = {
    "PoliceBooth": {"Paint": (0.92, 0.92, 0.88), "Roof": (0.26, 0.36, 0.58), "Glass": {"rgb": (0.62, 0.78, 0.86), "alpha": 0.4, "rough": 0.1},
                    "Door": (0.26, 0.36, 0.58), "Trim": (0.36, 0.38, 0.42), "Sign": (0.26, 0.36, 0.58),
                    "SignLetter": (0.97, 0.96, 0.92), "Light": {"rgb": (0.40, 0.60, 0.95), "emit": 1.5}},
    "Barrier": {"Post": (0.55, 0.52, 0.48), "Trim": (0.30, 0.30, 0.32), "Arm": (0.86, 0.30, 0.26), "ArmStripe": (0.97, 0.96, 0.92)},
    "RadioMast": {"Concrete": (0.55, 0.52, 0.48), "Door": (0.36, 0.38, 0.42), "Steel": (0.36, 0.38, 0.42),
                  "Beacon": {"rgb": (0.95, 0.25, 0.20), "emit": 2.0}, "Dish": (0.90, 0.90, 0.88)},
    "RockLedge": {"Rock": (0.55, 0.52, 0.48), "RockLight": (0.64, 0.61, 0.56), "Grass": (0.52, 0.62, 0.38)},
    "Pine": {"Trunk": (0.45, 0.34, 0.26), "Pine": (0.30, 0.46, 0.32), "PineLight": (0.38, 0.54, 0.38)},
    "TunnelPortal": {"Concrete": (0.72, 0.70, 0.66), "ConcreteTrim": (0.80, 0.78, 0.74), "Dark": (0.08, 0.08, 0.09),
                     "Road": (0.36, 0.36, 0.38), "Lamp": {"rgb": (1.0, 0.85, 0.55), "emit": 1.5}, "Sign": (0.30, 0.50, 0.40)},
    "GuardRail": {"Steel": {"rgb": (0.75, 0.76, 0.78), "metal": 0.5, "rough": 0.4}, "Post": (0.50, 0.50, 0.52), "Reflector": {"rgb": (0.98, 0.70, 0.25), "emit": 0.5}},
    "RoadBed": {"Bed": (0.62, 0.56, 0.48), "Road": (0.36, 0.36, 0.38), "Gravel": (0.70, 0.66, 0.58), "Line": (0.97, 0.96, 0.90)},
    "FarPeak": {"FarRock": (0.62, 0.66, 0.72), "Snow": (0.95, 0.96, 0.98)},
}


def one(name, fn, pal, loc=(0, 0, 0)):
    m = K.Model(name, pal)
    fn(m)
    t = m.tris()
    o = m.build()
    o.location, o["tris"] = loc, t
    return o


def build(name):
    if name == "Barrier":
        return [one("Post", barrier_post, PAL["Barrier"]), one("Arm", barrier_arm, PAL["Barrier"], (0, 0, 1.0))]
    fns = {"PoliceBooth": police_booth, "RadioMast": radio_mast, "RockLedge": rock_ledge,
           "PineTree": lambda m: pine(m, 7.0), "PineTreeLarge": lambda m: pine(m, 11.0),
           "TunnelPortal": tunnel_portal, "GuardRail": guard_rail, "RoadBed": road_bed, "FarPeak": far_peak}
    pal = PAL["Pine"] if name.startswith("PineTree") else PAL[name]
    return [one(name, fns[name], pal)]


NAMES = ["PoliceBooth", "Barrier", "RadioMast", "RockLedge", "PineTree", "PineTreeLarge", "TunnelPortal", "GuardRail", "RoadBed", "FarPeak"]


def save(name):
    K.fresh(name)
    objs = build(name)
    K.save_blend(os.path.join(OUT, name + ".blend"))
    K.export_fbx(objs, os.path.join(OUT, name + ".fbx"))
    print("[TC]", name, "tris", sum(o["tris"] for o in objs), "dims", K.dims_unity(objs), "objects", [o.name for o in objs],
          "mats", sorted({s.material.name for o in objs for s in o.material_slots}))


def place(name, loc, rot_z=0, tag="", scale=1.0):
    objs = build(name)
    root = K.empty(name + tag + " root", loc, (0, 0, rot_z))
    root.scale = (scale,) * 3
    for o in objs:
        o.parent = root
        for slot in o.material_slots:
            if "_" not in slot.material.name:
                slot.material.name = name + tag + "_" + slot.material.name
    return root


def preview(view="preview"):
    sc = K.fresh("Preview")
    for k in range(4):
        place("RoadBed", (-15 + k * 10, 0, 8.0), tag=str(k))
        place("GuardRail", (-17 + k * 4 * 2, 5.6, 8.0), 0, tag=str(k))
    place("PoliceBooth", (4, -6.3, 8.0), 180)
    place("Barrier", (-6, -5.6, 8.0), 180)
    place("TunnelPortal", (26, 0, 8.0), -90)
    place("RockLedge", (-40, 30, 0))
    place("RadioMast", (40, 50, 0))
    for i, (x, y) in enumerate(((-20, 20), (-12, 26), (10, 24), (18, 16), (-28, 12))):
        place("PineTreeLarge" if i % 2 else "PineTree", (x, y, 0), tag=str(i))
    place("FarPeak", (0, -600, 0), scale=1.0)
    g = K.Model("Ground", {"Ground": (0.58, 0.68, 0.42)})
    g.box("Ground", (1400, 1400, 0.02), (0, -400, -0.01))
    g.build()
    views = {"preview": ((10, 95, 30), (0, -10, 16), 52), "close": ((-8, 18, 11), (0, -4, 9), 50)}
    eye, target, lens = views[view]
    K.preview_setup(sc, eye=eye, target=target, lens_angle=lens, size=(800, 450), sun_dir=(-0.4, -0.6, -0.55))
    K.render(os.path.join(OUT, "Preview.png") if view == "preview" else os.path.join(os.environ.get("TC_SCRATCH", OUT), view + ".png"))


if __name__ == "__main__":
    want = K.args()
    for n in NAMES:
        if not want or n in want:
            save(n)
    for v in ("preview", "close"):
        if (not want and v == "preview") or v in want:
            preview(v)
