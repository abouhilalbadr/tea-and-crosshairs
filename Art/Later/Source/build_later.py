"""Tea & Crosshairs - Batch 8, for levels not built yet: Rain District, Embassy, Dam (rough sizes).

Headless:  blender -b --factory-startup --python Art/Later/Source/build_later.py -- [names... preview]

Front = Blender -Y (Unity +Z). Pivot at the base centre unless noted.
"""
import bpy, bmesh, math, os, sys, random
from mathutils import Vector, Matrix, Euler

sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), "_Source"))
import tc_kit as K

OUT = os.path.join(K.ART, "Later")


# ---------------------------------------------------------------- Rain District

def neon_backing(m, w, h):
    m.box("Frame", (w, 0.08, h), (0, 0.06, 0), bevel=0.02)
    for x in (-w / 3, w / 3):
        m.box("Frame", (0.06, 0.25, 0.06), (x, 0.2, h / 2 - 0.1))


NEON_BACK = 0.325   # the brackets' back face, moved onto the pivot so the sign stands out from the wall (+Z)


def wall_mount(fn):
    def built(m):
        fn(m)
        m.transform(Matrix.Translation((0, -NEON_BACK, 0)))
    return built


def neon_cup(m):
    """A teacup in neon tubes on a dark backing, 1.6 x 1.3 m. Pivot: the wall behind its centre."""
    neon_backing(m, 1.8, 1.5)
    r = 0.025
    cup = [(-0.45, 0.3), (-0.4, -0.2), (-0.25, -0.38), (0.25, -0.38), (0.4, -0.2), (0.45, 0.3), (-0.45, 0.3)]
    m.tube("Neon", [(x, -0.02, z) for x, z in cup], r, seg=6)
    m.tube("Neon", [(0.45, -0.02, 0.15), (0.62, -0.02, 0.12), (0.64, -0.02, -0.05), (0.42, -0.02, -0.12)], r, seg=6)
    m.tube("Neon", [(-0.65, -0.02, -0.5), (0.65, -0.02, -0.5)], r, seg=6)
    for k in range(3):
        x = -0.18 + k * 0.18
        m.tube("Neon", [(x, -0.02, 0.38), (x + 0.06, -0.02, 0.5), (x - 0.04, -0.02, 0.6), (x + 0.03, -0.02, 0.68)], r, seg=6)


def neon_arrow(m):
    """An arrow pointing left with a dotted chase line, 2.2 x 0.8 m."""
    neon_backing(m, 2.4, 1.0)
    r = 0.028
    pts = [(1.0, 0.12), (-0.55, 0.12), (-0.55, 0.32), (-1.05, 0.0), (-0.55, -0.32), (-0.55, -0.12), (1.0, -0.12), (1.0, 0.12)]
    m.tube("Neon", [(x, -0.02, z) for x, z in pts], r, seg=6)
    for k in range(5):
        m.sphere("NeonDots", 0.05, (0.85 - k * 0.3, -0.04, -0.4), seg=8, rings=5)


def neon_open(m):
    """A rounded bar sign with three blocky letters' worth of strokes, 1.8 x 0.6 m."""
    neon_backing(m, 2.0, 0.8)
    r = 0.025
    outline = [(0.85 * math.cos(math.radians(a)) * (1 if abs(math.cos(math.radians(a))) > 0.0 else 1),
                0.28 * math.sin(math.radians(a))) for a in range(0, 361, 20)]
    outline = [(max(-0.85, min(0.85, x * 1.25)), z) for x, z in outline]
    m.tube("Neon", [(x, -0.02, z) for x, z in outline], r, seg=6)
    for x0 in (-0.5, 0.0, 0.5):
        m.tube("NeonDots", [(x0 - 0.12, -0.03, -0.12), (x0 - 0.12, -0.03, 0.12), (x0 + 0.12, -0.03, 0.12), (x0 + 0.12, -0.03, -0.12), (x0 - 0.12, -0.03, -0.12)], r, seg=6)


def cafe_awning(m):
    """A 4 m striped cafe awning, 1.6 m deep, sloping from 3.0 m at the wall; brackets and a scalloped valance.
    Pivot: the bottom of the wall under the awning's centre."""
    n = 10
    for i in range(n):
        x = -2.0 + (i + 0.5) * 4.0 / n
        mat = "Awning" if i % 2 == 0 else "AwningStripe"
        m.box(mat, (4.0 / n, 1.7, 0.04), (x, -0.8, 2.75), (-17, 0, 0))
        m.cyl(mat, 4.0 / n / 2, 0.03, (x, -1.62, 2.38), (90, 0, 0), seg=8, smooth=False)
        m.box(mat, (4.0 / n, 0.03, 0.1), (x, -1.62, 2.45))
    m.box("Frame", (4.1, 0.08, 0.08), (0, -0.02, 3.0))
    for x in (-1.95, 1.95):
        m.strip("Frame", (x, 0.0, 2.3), (x, -1.6, 2.5), 0.05, 0.05)
    m.box("Sign", (1.6, 0.06, 0.35), (0, -1.66, 2.2), bevel=0.02)


def apartment_balcony(m):
    """3 x 1.2 m balcony on a facade: slab, railing, a flower box, a chair and a little table.
    Pivot: the wall face at the slab's top centre."""
    m.box("Slab", (3.0, 1.2, 0.18), (0, -0.6, -0.09), bevel=0.02)
    for x in [-1.45 + k * 0.29 for k in range(11)]:
        m.box("Railing", (0.03, 0.03, 0.95), (x, -1.15, 0.47))
    for x in (-1.45, 1.45):
        for y in [-0.15 - k * 0.25 for k in range(4)]:
            m.box("Railing", (0.03, 0.03, 0.95), (x, y, 0.47))
    m.box("Railing", (3.0, 0.06, 0.05), (0, -1.15, 0.97))
    for x in (-1.45, 1.45):
        m.box("Railing", (0.06, 1.15, 0.05), (x, -0.6, 0.97))
    m.box("Planter", (1.2, 0.2, 0.2), (-0.6, -1.25, 0.88))
    for k in range(6):
        m.sphere("Flowers" if k % 2 else "Leaves", 0.09, (-1.1 + k * 0.2, -1.25, 1.03), seg=6, rings=4)
    m.box("Chair", (0.45, 0.45, 0.04), (0.6, -0.55, 0.45))
    m.box("Chair", (0.45, 0.04, 0.45), (0.6, -0.33, 0.68))
    for dx in (-0.2, 0.2):
        for dy in (-0.2, 0.2):
            m.box("Chair", (0.03, 0.03, 0.45), (0.6 + dx, -0.55 + dy, 0.22))
    m.cyl("Chair", 0.25, 0.03, (1.15, -0.6, 0.6), seg=12)
    m.cyl("Chair", 0.02, 0.6, (1.15, -0.6, 0), seg=6)


def sign_gantry(m):
    """An overhead road sign gantry over a 12 m road: two 7.5 m posts, a truss at 6.5 m and two sign panels
    facing the oncoming traffic (+Z)."""
    span = 14.0
    for x in (-span / 2, span / 2):
        m.cyl("Steel", 0.2, 7.5, (x, 0, 0), seg=10)
        m.box("Concrete", (1.0, 1.0, 0.4), (x, 0, 0.2))
    for z in (6.4, 7.2):
        for y in (-0.35, 0.35):
            m.strip("Steel", (-span / 2, y, z), (span / 2, y, z), 0.1, 0.1)
    for k in range(14):
        x0 = -span / 2 + k * 1.0
        m.strip("Steel", (x0, -0.35, 6.4), (x0 + 1.0, -0.35, 7.2), 0.06, 0.06)
        m.strip("Steel", (x0, 0.35, 6.4), (x0 + 1.0, 0.35, 7.2), 0.06, 0.06)
    for cx, w in ((-3.0, 5.0), (3.2, 4.2)):
        m.box("Sign", (w, 0.1, 2.0), (cx, -0.5, 6.6), bevel=0.04)
        m.box("SignText", (w - 1.0, 0.02, 0.25), (cx, -0.56, 7.0))
        m.box("SignText", (w - 2.0, 0.02, 0.25), (cx - 0.5, -0.56, 6.5))
        m.prism("SignText", [(-0.3, 0), (0.3, 0), (0.3, 0.35), (0.55, 0.35), (0, 0.75), (-0.55, 0.35), (-0.3, 0.35)], 0.02,
                (cx + w / 2 - 0.7, -0.56, 5.8))


# ---------------------------------------------------------------- Embassy

def gazebo(m):
    """An octagonal garden gazebo, 4.4 m across, roof top at 4.6 m, two steps up."""
    R = 2.2
    m.cyl("Stone", R + 0.2, 0.3, seg=8, smooth=False)
    m.cyl("Stone", R, 0.3, (0, 0, 0.3), seg=8, smooth=False)
    for k in range(8):
        a = (k + 0.5) * math.pi / 4
        p = (R * 0.92 * math.cos(a), R * 0.92 * math.sin(a))
        m.cyl("Wood", 0.08, 2.6, (p[0], p[1], 0.6), seg=6)
        if k != 6:   # leave the front open (towards -Y)
            b = (k + 1.5) * math.pi / 4
            q = (R * 0.92 * math.cos(b), R * 0.92 * math.sin(b))
            m.strip("Wood", (p[0], p[1], 1.5), (q[0], q[1], 1.5), 0.08, 0.06)
            m.strip("Wood", (p[0], p[1], 0.75), (q[0], q[1], 0.75), 0.05, 0.05)
    m.cyl("Wood", R + 0.15, 0.2, (0, 0, 3.2), seg=8, smooth=False)
    m.cyl("Roof", R + 0.5, 1.3, (0, 0, 3.4), r2=0.2, seg=8, smooth=False)
    m.cyl("Wood", 0.12, 0.4, (0, 0, 4.7), r2=0.02, seg=6)
    m.box("Wood", (2.0, 0.4, 0.06), (0, 1.3, 1.05))                                   # bench at the back


def bell_tower(m):
    """An embassy chapel bell tower: 4 x 4 m, 16 m to the belfry floor, open arches and a bell, a pyramid roof to 22 m."""
    m.box("Stone", (4, 4, 13.5), (0, 0, 6.75))
    m.box("StoneTrim", (4.5, 4.5, 0.8), (0, 0, 0.4))
    m.box("StoneTrim", (4.4, 4.4, 0.3), (0, 0, 13.6))
    for k in range(4):
        r = Euler((0, 0, math.radians(k * 90))).to_matrix().to_4x4()
        m.box("Window", (0.5, 0.1, 1.4), (0, -2.0, 7.0), parent=r)
        m.box("Stone", (0.7, 0.4, 3.0), (1.65, -1.8, 15.2), parent=r)                 # belfry piers
        m.box("Stone", (0.7, 0.4, 3.0), (-1.65, -1.8, 15.2), parent=r)
        m.box("Stone", (4.0, 0.4, 0.8), (0, -1.8, 17.1), parent=r)
        m.cyl("Clock", 0.6, 0.08, (0, -2.03, 11.0), (90, 0, 0), seg=16, parent=r)
    m.box("Floor", (3.8, 3.8, 0.2), (0, 0, 13.8))
    m.lathe("Bell", [(0, 14.6), (0.25, 14.6), (0.55, 14.9), (0.65, 15.4), (0.4, 15.9), (0.15, 16.0), (0, 16.05)], seg=12)
    m.box("Wood", (3.6, 0.2, 0.2), (0, 0, 16.2))
    m.box("StoneTrim", (4.6, 4.6, 0.3), (0, 0, 17.6))
    m.cyl("Roof", 3.2, 4.0, (0, 0, 17.75), (0, 0, 45), r2=0.05, seg=4, smooth=False)
    m.cyl("Metal", 0.05, 1.2, (0, 0, 21.7), seg=6)
    m.box("Metal", (0.5, 0.05, 0.05), (0, 0, 22.5))


def rooftop_garden2(m):
    """A bigger roof garden, 8 x 8 m: raised beds, a pergola with a vine, two loungers, potted trees, decking."""
    m.box("Deck", (8, 8, 0.12), (0, 0, 0.06))
    for x in (-3.4, 3.4):
        m.box("Planter", (1.0, 6.0, 0.6), (x, 0, 0.42), bevel=0.03)
        for k in range(6):
            m.sphere("Leaves" if k % 2 else "LeavesLight", 0.45, (x, -2.5 + k * 1.0, 1.0), ico=1, smooth=False)
    for x in (-1.6, 1.6):                                                            # pergola
        for y in (-2.4, 0.4):
            m.box("Wood", (0.15, 0.15, 2.5), (x, y, 1.37))
    for y in (-2.4, 0.4):
        m.box("Wood", (3.6, 0.15, 0.15), (0, y, 2.65))
    for k in range(7):
        m.box("Wood", (0.08, 3.4, 0.12), (-1.5 + k * 0.5, -1.0, 2.78))
    for k in range(9):
        m.sphere("LeavesLight", 0.35, (-1.6 + k * 0.4, -1.0 + 0.6 * math.sin(k), 2.95), (1, 1.4, 0.5), ico=1, smooth=False)
    for x in (-0.7, 0.7):                                                            # loungers
        m.box("Cushion", (0.6, 1.8, 0.12), (x, 2.2, 0.38), bevel=0.03)
        m.box("Cushion", (0.6, 0.6, 0.1), (x, 3.05, 0.6), (35, 0, 0), bevel=0.03)
        m.box("Wood", (0.62, 1.9, 0.2), (x, 2.3, 0.2))
    for x, y in ((-2.2, 3.2), (2.2, 3.2), (2.2, -3.4)):
        m.cyl("Pot", 0.35, 0.6, (x, y, 0.12), r2=0.28, seg=10)
        m.cyl("Wood", 0.05, 1.0, (x, y, 0.7), seg=5)
        m.sphere("Leaves", 0.6, (x, y, 1.9), ico=1, smooth=False)


def garden_hedge(m):
    """A 4 m clipped hedge section, 1.6 m tall, 1 m thick; join end to end along X."""
    m.box("Hedge", (4.0, 1.0, 1.55), (0, 0, 0.78), bevel=0.18, segments=2)
    rnd = random.Random(4)
    for k in range(8):
        m.sphere("HedgeLight", 0.3, (rnd.uniform(-1.8, 1.8), rnd.choice((-0.45, 0.45)), rnd.uniform(0.4, 1.4)), (1, 0.5, 1), ico=1, smooth=False)


# ---------------------------------------------------------------- Dam

def dam_wall(m):
    """A 20 m section of a gravity dam, 40 m high: 14 m thick at the foot, 6 m at the crest road, with a walkway,
    parapets and lamp posts. Water side = Unity -Z, air side (front) = Unity +Z. Join sections along X."""
    L, Hh = 20.0, 40.0
    prof = [(-6.0, 0), (8.0, 0), (3.0, Hh), (-3.0, Hh)]   # (y, z): +y = water side (Unity -Z); convex outline
    m.prism("Concrete", [(y, z) for y, z in prof], L, (0, 0, 0), (0, 0, 90))
    for k in range(3):                                                               # pilasters down the air face
        x = -L / 2 + 3.3 + k * 6.7
        m.strip("ConcreteDark", (x, -6.25, 0.5), (x, -3.25, Hh - 0.5), 0.6, 0.5)
    for s in (1, -1):                                                                # parapets
        m.box("ConcreteLight", (L, 0.4, 1.1), (0, s * 2.8, Hh + 0.55))
    m.box("Road", (L, 5.2, 0.05), (0, 0, Hh + 0.025))
    for x in (-L / 2 + 2, L / 2 - 2):
        m.cyl("Metal", 0.08, 4.0, (x, 2.8, Hh + 1.1), seg=6)
        m.box("Lamp", (0.4, 0.25, 0.2), (x, 2.5, Hh + 5.0))
    m.strip("Stain", (-L / 2, 4.4, 28.5), (L / 2, 4.4, 28.5), 0.05, 3.0)           # the water line on the water face


def helipad(m):
    """A 16 m round helipad on a 1 m deck: yellow ring, white H, edge lights and a windsock."""
    R = 8.0
    m.cyl("Concrete", R, 1.0, seg=24)
    m.cyl("Pad", R - 0.4, 0.02, (0, 0, 1.0), seg=24, smooth=False)
    m.torus("Ring", R - 1.2, 0.2, (0, 0, 1.02), seg=24, tseg=4, scale=(1, 1, 0.1), smooth=False)
    m.box("Paint", (0.9, 5.0, 0.02), (-1.6, 0, 1.03))
    m.box("Paint", (0.9, 5.0, 0.02), (1.6, 0, 1.03))
    m.box("Paint", (2.3, 0.9, 0.02), (0, 0, 1.03))
    for k in range(12):
        a = 2 * math.pi * k / 12
        m.cyl("Lights", 0.12, 0.15, ((R - 0.2) * math.cos(a), (R - 0.2) * math.sin(a), 1.0), seg=6)
    m.cyl("Metal", 0.06, 4.0, (R + 1.0, 0, 0), seg=6)
    m.cyl("Windsock", 0.25, 1.4, (R + 1.0, 0, 3.8), (0, 80, 0), r2=0.12, seg=8)


def spillway_tower(m):
    """A dam intake / spillway tower: 8 m across, 30 m tall (most of it under the water), a cap house and a footbridge stub."""
    m.cyl("Concrete", 4.0, 26.0, seg=16)
    for z in (6.0, 12.0, 18.0):
        m.torus("ConcreteDark", 4.02, 0.15, (0, 0, z), seg=16, tseg=4, smooth=False)
    for k in range(4):
        a = k * 90
        r = Euler((0, 0, math.radians(a))).to_matrix().to_4x4()
        for z in (3.0, 9.0, 15.0, 21.0):
            m.box("Dark", (1.4, 0.4, 1.8), (0, -3.9, z), parent=r)
    m.cyl("ConcreteLight", 4.4, 0.6, (0, 0, 26.0), seg=16)
    m.cyl("ConcreteLight", 3.0, 3.4, (0, 0, 26.6), seg=12)
    m.cyl("Roof", 3.4, 1.4, (0, 0, 30.0), r2=0.3, seg=12, smooth=False)
    m.box("Door", (1.0, 0.1, 2.0), (0, -3.0, 27.6))
    m.box("Concrete", (2.0, 6.0, 0.5), (0, -7.0, 26.35))
    for s in (1, -1):
        m.box("Metal", (0.05, 6.0, 0.05), (s * 0.95, -7.0, 27.6))


def railing(m):
    """A 4 m steel railing section (1.1 m) with two posts; join sections along X."""
    L = 4.0
    for x in (-L / 2 + 0.05, L / 2 - 0.05):
        m.box("Metal", (0.06, 0.06, 1.1), (x, 0, 0.55))
        m.box("Metal", (0.16, 0.16, 0.02), (x, 0, 0.01))
    m.tube("Metal", [(-L / 2, 0, 1.1), (L / 2, 0, 1.1)], 0.03, seg=6)
    for z in (0.4, 0.75):
        m.box("Metal", (L, 0.03, 0.03), (0, 0, z))


PAL = {
    "Neon": {"Frame": (0.18, 0.18, 0.22), "Neon": {"rgb": (1.0, 0.45, 0.65), "emit": 4.0}, "NeonDots": {"rgb": (0.40, 0.85, 0.95), "emit": 4.0}},
    "CafeAwning": {"Awning": (0.30, 0.45, 0.42), "AwningStripe": (0.97, 0.93, 0.85), "Frame": (0.22, 0.22, 0.24), "Sign": (0.89, 0.63, 0.31)},
    "ApartmentBalcony": {"Slab": (0.86, 0.82, 0.74), "Railing": (0.25, 0.27, 0.28), "Planter": (0.78, 0.42, 0.30),
                         "Flowers": (0.94, 0.62, 0.68), "Leaves": (0.45, 0.62, 0.38), "Chair": (0.55, 0.38, 0.27)},
    "SignGantry": {"Steel": (0.62, 0.64, 0.66), "Concrete": (0.70, 0.68, 0.64), "Sign": (0.20, 0.42, 0.62), "SignText": (0.97, 0.97, 0.95)},
    "Gazebo": {"Stone": (0.86, 0.82, 0.74), "Wood": (0.97, 0.95, 0.90), "Roof": (0.45, 0.55, 0.50)},
    "BellTower": {"Stone": (0.92, 0.88, 0.80), "StoneTrim": (0.97, 0.94, 0.88), "Window": (0.30, 0.32, 0.38), "Floor": (0.66, 0.60, 0.54),
                  "Bell": {"rgb": (0.85, 0.65, 0.35), "metal": 0.7, "rough": 0.35}, "Wood": (0.45, 0.32, 0.22),
                  "Roof": (0.72, 0.42, 0.29), "Metal": (0.30, 0.30, 0.32), "Clock": (0.98, 0.96, 0.90)},
    "RooftopGarden2": {"Deck": (0.66, 0.50, 0.36), "Planter": (0.86, 0.82, 0.74), "Leaves": (0.42, 0.60, 0.36), "LeavesLight": (0.56, 0.71, 0.44),
                       "Wood": (0.55, 0.40, 0.28), "Cushion": (0.95, 0.90, 0.80), "Pot": (0.78, 0.42, 0.30)},
    "GardenHedge": {"Hedge": (0.36, 0.55, 0.34), "HedgeLight": (0.44, 0.62, 0.38)},
    "DamWall": {"Concrete": (0.78, 0.76, 0.72), "ConcreteDark": (0.68, 0.66, 0.62), "ConcreteLight": (0.86, 0.84, 0.80),
                "Road": (0.40, 0.40, 0.42), "Metal": (0.36, 0.38, 0.42), "Lamp": {"rgb": (1.0, 0.90, 0.70), "emit": 1.0}, "Stain": (0.62, 0.62, 0.58)},
    "Helipad": {"Concrete": (0.70, 0.68, 0.64), "Pad": (0.36, 0.38, 0.40), "Ring": (0.98, 0.80, 0.25), "Paint": (0.97, 0.97, 0.95),
                "Lights": {"rgb": (0.40, 0.85, 0.50), "emit": 2.0}, "Metal": (0.62, 0.64, 0.66), "Windsock": (0.98, 0.55, 0.25)},
    "SpillwayTower": {"Concrete": (0.78, 0.76, 0.72), "ConcreteDark": (0.68, 0.66, 0.62), "ConcreteLight": (0.86, 0.84, 0.80),
                      "Dark": (0.12, 0.13, 0.15), "Roof": (0.72, 0.42, 0.29), "Door": (0.36, 0.38, 0.42), "Metal": (0.36, 0.38, 0.42)},
    "Railing": {"Metal": (0.36, 0.38, 0.42)},
}
FNS = {"NeonSignCup": (wall_mount(neon_cup), "Neon"), "NeonSignArrow": (wall_mount(neon_arrow), "Neon"),
       "NeonSignOpen": (wall_mount(neon_open), "Neon"),
       "CafeAwning": (cafe_awning, "CafeAwning"), "ApartmentBalcony": (apartment_balcony, "ApartmentBalcony"),
       "SignGantry": (sign_gantry, "SignGantry"), "Gazebo": (gazebo, "Gazebo"), "BellTower": (bell_tower, "BellTower"),
       "RooftopGarden2": (rooftop_garden2, "RooftopGarden2"), "GardenHedge": (garden_hedge, "GardenHedge"),
       "DamWall": (dam_wall, "DamWall"), "Helipad": (helipad, "Helipad"), "SpillwayTower": (spillway_tower, "SpillwayTower"),
       "Railing": (railing, "Railing")}


def build(name):
    fn, pal = FNS[name]
    m = K.Model(name, PAL[pal])
    fn(m)
    t = m.tris()
    o = m.build()
    o["tris"] = t
    return [o]


def save(name):
    K.fresh(name)
    objs = build(name)
    K.save_blend(os.path.join(OUT, name + ".blend"))
    K.export_fbx(objs, os.path.join(OUT, name + ".fbx"))
    print("[TC]", name, "tris", sum(o["tris"] for o in objs), "dims", K.dims_unity(objs),
          "mats", sorted({s.material.name for o in objs for s in o.material_slots}))


def place(name, loc, rot_z=0, tag=""):
    objs = build(name)
    root = K.empty(name + tag + " root", loc, (0, 0, rot_z))
    for o in objs:
        o.parent = root
        for slot in o.material_slots:
            if "_" not in slot.material.name:
                slot.material.name = name + tag + "_" + slot.material.name
    return root


def preview(view="preview"):
    sc = K.fresh("Preview")
    # rain district: a wall with the signs, the awning and two balconies; the gantry in front
    w = K.Model("Wall", {"Wall": (0.55, 0.52, 0.58)})
    w.box("Wall", (14, 0.4, 10), (-14, 0.2, 5))
    w.box("Wall", (20, 0.4, 0.4), (16, 0.2, 40))
    w.build()
    place("NeonSignCup", (-18, 0, 5.5))
    place("NeonSignArrow", (-14, 0, 6.5))
    place("NeonSignOpen", (-10.5, 0, 5.2))
    place("CafeAwning", (-14, 0, 0))
    place("ApartmentBalcony", (-17.5, 0, 8.0), tag="1")
    place("ApartmentBalcony", (-11, 0, 8.0), tag="2")
    place("SignGantry", (-14, -10, 0))
    # embassy
    place("Gazebo", (2, -6, 0))
    place("BellTower", (6, 4, 0))
    place("RooftopGarden2", (-2, 6, 0))
    for k in range(4):
        place("GardenHedge", (-4 + k * 4, -11, 0), tag=str(k))
    # dam
    place("DamWall", (32, 45, 0), 0, tag="a")
    place("DamWall", (52, 45, 0), 0, tag="b")
    place("Helipad", (30, -14, 0))
    place("SpillwayTower", (20, 60, 0))
    for k in range(3):
        place("Railing", (24 + k * 4, -24, 0), tag=str(k))
    g = K.Model("Ground", {"Ground": (0.70, 0.70, 0.66)})
    g.box("Ground", (200, 200, 0.02), (10, 30, -0.01))
    g.build()
    views = {"preview": ((0, -78, 40), (10, 12, 10), 50)}
    eye, target, lens = views[view]
    K.preview_setup(sc, eye=eye, target=target, lens_angle=lens, size=(800, 450), sun_dir=(0.5, 0.6, -0.55))
    K.render(os.path.join(OUT, "Preview.png"))


if __name__ == "__main__":
    want = K.args()
    for n in FNS:
        if not want or n in want:
            save(n)
    if not want or "preview" in want:
        preview()
