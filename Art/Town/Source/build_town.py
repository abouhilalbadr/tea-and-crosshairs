"""Tea & Crosshairs - Batch 3, Town kit and the old street (Level 1, the daily street, the curiosities).

Headless:  blender -b --factory-startup --python Art/Town/Source/build_town.py -- [names... preview]

Front = Blender -Y (Unity +Z). Kit walls: 3 m wide, 3 m storeys, 0.3 m thick; pivot at the bottom centre of
the OUTSIDE face, the wall going 0.3 m inwards (Unity -Z) and details sticking out (Unity +Z).
Props with a placeholder root in the builders use that root as pivot, so they drop in at local (0, 0, 0).
"""
import bpy, math, os, sys, random
from mathutils import Vector, Matrix, Euler

sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), "_Source"))
import tc_kit as K

OUT = os.path.join(K.ART, "Town")

KIT = {"Facade": (0.92, 0.76, 0.74), "Trim": (0.96, 0.92, 0.84), "Roof": (0.72, 0.42, 0.29),
       "Glass": {"rgb": (0.42, 0.52, 0.60), "rough": 0.15}, "Shutter": (0.55, 0.68, 0.48), "Door": (0.42, 0.55, 0.62),
       "Awning": (0.86, 0.36, 0.30), "AwningStripe": (0.97, 0.93, 0.85)}
W, H, T = 3.0, 3.0, 0.3


# ---------------------------------------------------------------- kit helpers

def facade_with_hole(m, x0, x1, z0, z1, mat="Facade"):
    """The 3 x 3 wall slab with a rectangular opening (x0..x1, z0..z1)."""
    parts = [(-W / 2, x0, 0, H), (x1, W / 2, 0, H), (x0, x1, 0, z0), (x0, x1, z1, H)]
    for a, b, c, d in parts:
        if b - a > 1e-3 and d - c > 1e-3:
            m.box(mat, (b - a, T, d - c), ((a + b) / 2, T / 2, (c + d) / 2))


def band(m):
    m.box("Trim", (W, 0.06, 0.16), (0, -0.03, H - 0.08))  # string course along the floor line


def frame(m, x0, x1, z0, z1, w=0.1, out=0.04):
    m.box("Trim", (w, out + 0.06, z1 - z0 + w), (x0 - w / 2, -out / 2 + 0.03, (z0 + z1) / 2))
    m.box("Trim", (w, out + 0.06, z1 - z0 + w), (x1 + w / 2, -out / 2 + 0.03, (z0 + z1) / 2))
    m.box("Trim", (x1 - x0 + 2 * w, out + 0.06, w), ((x0 + x1) / 2, -out / 2 + 0.03, z1 + w / 2))


def wall(m):
    m.box("Facade", (W, T, H), (0, T / 2, H / 2))
    band(m)


def window_wall(m):
    x0, x1, z0, z1 = -0.55, 0.55, 0.9, 2.4
    facade_with_hole(m, x0, x1, z0, z1)
    frame(m, x0, x1, z0, z1)
    m.box("Trim", (1.34, 0.16, 0.08), (0, -0.06, z0 - 0.02))                     # sill
    m.box("Trim", (1.4, 0.1, 0.12), (0, -0.04, z1 + 0.16))                       # lintel
    m.box("Glass", (x1 - x0, 0.03, z1 - z0), (0, 0.12, (z0 + z1) / 2))
    m.box("Trim", (0.05, 0.05, z1 - z0), (0, 0.1, (z0 + z1) / 2))
    m.box("Trim", (x1 - x0, 0.05, 0.05), (0, 0.1, z0 + 0.95))
    for s in (1, -1):
        m.box("Shutter", (0.48, 0.05, z1 - z0), (s * 0.86, -0.04, (z0 + z1) / 2), bevel=0.01)
        for k in range(4):
            m.box("Trim", (0.4, 0.012, 0.02), (s * 0.86, -0.07, z0 + 0.2 + k * 0.36))
    band(m)


def door_wall(m):
    x0, x1, z0, z1 = -0.6, 0.6, 0.0, 2.4
    facade_with_hole(m, x0, x1, 0.0, z1 + 0.5)
    m.box("Glass", (x1 - x0, 0.03, 0.4), (0, 0.12, z1 + 0.27))                   # transom
    m.box("Trim", (x1 - x0, 0.06, 0.06), (0, 0.1, z1 + 0.04))
    frame(m, x0, x1, z0, z1 + 0.5)
    m.box("Door", (x1 - x0, 0.06, z1), (0, 0.16, z1 / 2))
    for zc in (0.6, 1.65):
        m.box("Door", (0.4, 0.03, 0.7), (-0.26, 0.12, zc), bevel=0.02)
        m.box("Door", (0.4, 0.03, 0.7), (0.26, 0.12, zc), bevel=0.02)
    m.sphere("Trim", 0.04, (0.42, 0.1, 1.05), seg=8, rings=5)
    m.box("Trim", (1.5, 0.35, 0.12), (0, -0.12, 0.06), bevel=0.02)                # step
    band(m)


def shop_front(m):
    x0, x1, z0, z1 = -1.3, 1.3, 0.5, 2.5
    facade_with_hole(m, x0, x1, 0.0, z1)
    m.box("Trim", (x1 - x0, 0.1, z0), (0, 0.08, z0 / 2))                           # stall riser
    m.box("Glass", (x1 - x0, 0.03, z1 - z0), (0, 0.14, (z0 + z1) / 2))
    for x in (-0.43, 0.43):
        m.box("Trim", (0.06, 0.06, z1 - z0), (x, 0.11, (z0 + z1) / 2))
    frame(m, x0, x1, 0.0, z1, w=0.12)
    m.box("Trim", (2.9, 0.1, 0.38), (0, -0.05, z1 + 0.27), bevel=0.02)            # sign board
    # awning, striped
    n = 8
    for i in range(n):
        x = -1.4 + (i + 0.5) * 2.8 / n
        m.box("Awning" if i % 2 == 0 else "AwningStripe", (2.8 / n, 1.05, 0.04), (x, -0.5, z1 - 0.2), (24, 0, 0))
        m.box("Awning" if i % 2 == 0 else "AwningStripe", (2.8 / n, 0.03, 0.2), (x, -0.98, z1 - 0.5))
    band(m)


def corner(m):
    m.box("Facade", (0.4, 0.4, H), (0, 0, H / 2))
    for k in range(5):
        z = 0.15 + k * 0.6
        wide = k % 2 == 0
        m.box("Trim", (0.46 if wide else 0.44, 0.46 if not wide else 0.44, 0.26), (0, 0, z + 0.13), bevel=0.015)
    m.box("Trim", (0.46, 0.46, 0.16), (0, 0, H - 0.08))


def roof(m):
    """One slope of a pitched roof: 3 m along the wall, 3 m deep, 30 degrees, 0.35 m eaves overhang."""
    ang = 30
    run = 3.0 + 0.35
    slope = run / math.cos(math.radians(ang))
    rot = Euler((math.radians(ang), 0, 0)).to_matrix().to_4x4()
    base = Matrix.Translation((0, -0.35, 0)) @ rot
    m.box("Roof", (W, slope, 0.1), (0, slope / 2, 0.05), parent=base)
    rows = 7
    for i in range(rows):
        y = (i + 0.5) * slope / rows
        m.box("Roof", (W, slope / rows + 0.04, 0.07), (0, y, 0.12), (-5, 0, 0), parent=base)
    m.box("Trim", (W, 0.05, 0.16), (0, -0.36, 0.0))                                # fascia
    top = base @ Vector((0, slope, 0.1))
    m.cyl("Roof", 0.12, W, (W / 2, top.y, top.z + 0.02), (0, -90, 0), seg=8)    # ridge tiles


def flat_roof(m):
    m.box("Roof", (W, 3.0, 0.15), (0, 1.5, 0.075))
    m.box("Facade", (W, T, 0.9), (0, T / 2, 0.45))
    m.box("Trim", (W, 0.42, 0.08), (0, T / 2 - 0.03, 0.94))


# ---------------------------------------------------------------- street props

def water_tower(m):
    """Tank on legs; the top platform (where the player stands, eye 27.7 m) is at 26 m."""
    for sx in (1, -1):
        for sy in (1, -1):
            m.tube("Metal", [(sx * 2.7, sy * 2.7, 0), (sx * 1.9, sy * 1.9, 18.2)], 0.18, seg=6, smooth=False)
            m.box("Metal", (0.8, 0.8, 0.3), (sx * 2.7, sy * 2.7, 0.15))
    for z0, z1 in ((0.5, 6.5), (6.5, 12.5), (12.5, 18.0)):
        r0, r1 = 2.7 - 0.8 * z0 / 18.2, 2.7 - 0.8 * z1 / 18.2
        for (ax, ay), (bx, by) in (((1, 1), (1, -1)), ((1, -1), (-1, -1)), ((-1, -1), (-1, 1)), ((-1, 1), (1, 1))):
            m.tube("Metal", [(ax * r0, ay * r0, z0), (bx * r1, by * r1, z1)], 0.06, seg=4, smooth=False)
            m.tube("Metal", [(ax * r1, ay * r1, z1), (bx * r1, by * r1, z1)], 0.08, seg=4, smooth=False)
    m.cyl("Metal", 2.75, 0.4, (0, 0, 18.0), seg=16)
    m.cyl("Tank", 3.0, 7.0, (0, 0, 18.4), seg=20)
    for z in (20.4, 22.9):
        m.torus("Metal", 3.02, 0.06, (0, 0, z), seg=20, tseg=4)
    m.cyl("Roof", 3.15, 0.6, (0, 0, 25.4), r2=2.6, seg=20, smooth=False)
    m.box("Metal", (3.6, 3.6, 0.06), (0, 0, 25.97))                                # deck you stand on (26 m)
    for p in [((-1.8, -1.8), (1.8, -1.8)), ((1.8, -1.8), (1.8, 1.8)), ((1.8, 1.8), (-1.8, 1.8)), ((-1.8, 1.8), (-1.8, -1.8))]:
        (ax, ay), (bx, by) = p
        m.tube("Metal", [(ax, ay, 27.0), (bx, by, 27.0)], 0.04, seg=4, smooth=False)
        m.tube("Metal", [(ax, ay, 26.0), (ax, ay, 27.0)], 0.04, seg=4, smooth=False)
    # ladder up one leg
    for s in (1, -1):
        m.tube("Metal", [(s * 0.22 - 2.3, -2.6, 0.0), (s * 0.22 - 1.6, -2.3, 18.0)], 0.03, seg=4, smooth=False)
    for k in range(30):
        t = k / 30
        x, y, z = -2.3 + 0.7 * t, -2.6 + 0.3 * t, 0.5 + 17.4 * t
        m.box("Metal", (0.44, 0.03, 0.03), (x, y, z))


def bus_shelter(m):
    """Faces Unity +Z; Level 1 puts its back at x 7 facing the street (yaw -90). Roof top 2.475 m (the cat)."""
    m.box("Roof", (4.2, 1.7, 0.15), (0, 0, 2.4), bevel=0.03)
    for x in (-1.95, 1.95):
        for y in (0.7, -0.7):
            m.box("Frame", (0.08, 0.08, 2.33), (x, y, 1.165))
    m.box("Frame", (4.0, 0.06, 0.08), (0, 0.72, 2.28))
    m.box("Glass", (3.84, 0.03, 1.9), (0, 0.72, 1.25))
    for x in (-1.95, 1.95):
        m.box("Glass", (0.03, 1.32, 1.9), (x, 0.0, 1.25))
    m.box("Frame", (3.9, 0.06, 0.08), (0, 0.72, 0.28))
    m.box("Bench", (2.6, 0.38, 0.06), (0, 0.45, 0.48), bevel=0.01)
    for x in (-1.1, 1.1):
        m.box("Frame", (0.06, 0.3, 0.45), (x, 0.5, 0.23))
    m.box("Sign", (0.9, 0.04, 1.2), (1.4, 0.66, 1.35))                              # timetable / poster
    m.cyl("Frame", 0.04, 2.9, (-2.3, -0.75, 0), seg=6)                               # bus stop sign
    m.cyl("Sign", 0.24, 0.05, (-2.3, -0.75, 2.9), (90, 0, 0), seg=14)
    m.cyl("Frame", 0.26, 0.04, (-2.3, -0.74, 2.9), (90, 0, 0), seg=14)


def kiosk(m):
    """2.5 wide x 2 deep x 2.4 high booth (Level 1: 2 x 2.4 x 2.5, front towards the street)."""
    m.box("Paint", (2.5, 2.0, 2.4), (0, 0, 1.2), bevel=0.04)
    m.box("Trim", (2.7, 2.2, 0.14), (0, 0, 2.47), bevel=0.03)                      # roof cap (top 2.54)
    m.box("Trim", (1.8, 0.1, 1.0), (0, -1.0, 1.55))
    m.box("Glass", (1.7, 0.04, 0.9), (0, -1.03, 1.55))
    m.box("Trim", (2.0, 0.4, 0.08), (0, -1.15, 1.02), bevel=0.01)                  # counter
    for i, c in enumerate(("Magazine1", "Magazine2", "Magazine3", "Magazine1")):
        m.box(c, (0.32, 0.05, 0.42), (-0.6 + i * 0.4, -1.08, 0.6), (8, 0, 0))
    n = 6
    for i in range(n):
        x = -1.25 + (i + 0.5) * 2.5 / n
        m.box("Awning" if i % 2 == 0 else "AwningStripe", (2.5 / n, 0.75, 0.04), (x, -1.32, 2.2), (25, 0, 0))
    m.box("Sign", (1.6, 0.08, 0.32), (0, -0.9, 2.7), bevel=0.02)                     # name board on the roof


def bench(m):
    """2 m long, seat 0.5 m (the pigeons sit on it)."""
    for k in range(3):
        m.box("Wood", (2.0, 0.17, 0.05), (0, -0.2 + k * 0.19, 0.475), bevel=0.01)
    for k in range(2):
        m.box("Wood", (2.0, 0.05, 0.14), (0, 0.27, 0.66 + k * 0.17), (-12, 0, 0), bevel=0.01)
    for x in (-0.85, 0.85):
        m.box("Metal", (0.06, 0.55, 0.05), (x, 0.0, 0.43))
        m.box("Metal", (0.06, 0.05, 0.45), (x, -0.22, 0.22))
        m.box("Metal", (0.06, 0.05, 0.9), (x, 0.24, 0.45), (-12, 0, 0))
        m.box("Metal", (0.06, 0.5, 0.05), (x, 0.0, 0.62))


def bakery_front(m):
    """A 6 m wide, 4 m tall shop front for the bakery door (pivot: bottom centre of the outside face)."""
    w, h = 6.0, 4.0
    m.box("Facade", (0.9, T, h), (-w / 2 + 0.45, T / 2, h / 2))
    m.box("Facade", (0.9, T, h), (w / 2 - 0.45, T / 2, h / 2))
    m.box("Facade", (w - 1.8, T, 0.9), (0, T / 2, h - 0.45))
    # display window (left) and door (right)
    m.box("Trim", (2.6, 0.12, 0.6), (-0.8, 0.08, 0.3))
    m.box("Glass", (2.6, 0.03, 2.4), (-0.8, 0.14, 1.8))
    m.box("Trim", (0.08, 0.08, 2.4), (-0.8, 0.12, 1.8))
    m.box("Trim", (0.12, 0.2, 3.1), (0.55, 0.05, 1.55))
    m.box("Door", (1.4, 0.06, 2.6), (1.35, 0.16, 1.3))
    m.box("Glass", (0.9, 0.03, 1.2), (1.35, 0.12, 1.75))
    m.box("Trim", (1.6, 0.06, 0.4), (1.35, 0.1, 2.85))
    m.sphere("Trim", 0.045, (0.8, 0.1, 1.2), seg=8, rings=5)
    # bread in the window: loaves and a round one on shelves
    for k, z in enumerate((0.75, 1.35)):
        m.box("Trim", (2.4, 0.4, 0.04), (-0.8, 0.35, z))
        for i in range(5):
            m.sphere("Bread", 0.13, (-1.8 + i * 0.5, 0.33, z + 0.09), (1.4, 0.8, 0.6), seg=10, rings=6)
    m.sphere("Bread", 0.2, (-0.8, 0.33, 2.15), (1, 0.6, 1), seg=12, rings=6)
    # sign board with a loaf on it, awning
    m.box("Sign", (4.6, 0.12, 0.6), (0, -0.06, 3.45), bevel=0.04)
    m.sphere("Bread", 0.22, (0, -0.15, 3.45), (1.6, 0.4, 0.7), seg=12, rings=6)
    n = 10
    for i in range(n):
        x = -2.9 + (i + 0.5) * 5.8 / n
        m.box("Awning" if i % 2 == 0 else "AwningStripe", (5.8 / n, 1.2, 0.04), (x, -0.55, 2.95), (25, 0, 0))
        m.box("Awning" if i % 2 == 0 else "AwningStripe", (5.8 / n, 0.03, 0.22), (x, -1.1, 2.6))
    m.box("Trim", (w, 0.08, 0.2), (0, -0.04, 0.1))


def courtyard_gate(m):
    """4 m wide, 4.5 m tall wall piece with an arched gateway 2.6 x 3.2 and a half-open wooden gate."""
    w, h = 4.0, 4.5
    ow, oh = 2.6, 3.2
    m.box("Facade", ((w - ow) / 2, 0.4, h), (-(w + ow) / 4, 0.2, h / 2))
    m.box("Facade", ((w - ow) / 2, 0.4, h), ((w + ow) / 4, 0.2, h / 2))
    m.box("Facade", (ow, 0.4, h - oh), (0, 0.2, oh + (h - oh) / 2))
    arch = [(ow / 2 * math.cos(math.radians(a)), oh - 0.65 + 0.65 * math.sin(math.radians(a))) for a in range(0, 181, 15)]
    for (x0, z0), (x1, z1) in zip(arch, arch[1:]):                                   # the wall above the arch, strip by strip
        m.prism("Facade", [(x0, z0), (x1, z1), (x1, oh), (x0, oh)], 0.4, (0, 0.2, 0))
    for a in range(0, 181, 30):                                                      # arch stones
        x, z = (ow / 2 + 0.12) * math.cos(math.radians(a)), oh - 0.65 + (0.65 + 0.12) * math.sin(math.radians(a))
        m.box("Trim", (0.3, 0.1, 0.26), (x, -0.04, z), (0, -(a - 90), 0), bevel=0.02)
    m.box("Trim", (w + 0.1, 0.12, 0.2), (0, -0.04, h - 0.1))
    # gate leaves: left closed, right swung open inwards
    m.box("Wood", (ow / 2, 0.08, 2.5), (-ow / 4, 0.3, 1.25), bevel=0.01)
    hinge = Matrix.Translation((ow / 2, 0.3, 0)) @ Euler((0, 0, math.radians(-70))).to_matrix().to_4x4()
    m.box("Wood", (ow / 2, 0.08, 2.5), (-ow / 4, 0, 1.25), parent=hinge, bevel=0.01)
    for z in (0.4, 2.1):
        m.box("Iron", (ow / 2 - 0.1, 0.03, 0.08), (-ow / 4, 0.25, z))
        m.box("Iron", (ow / 2 - 0.1, 0.03, 0.08), (-ow / 4, -0.05, z), parent=hinge)
    m.box("Sign", (0.5, 0.04, 0.32), (w / 2 - 0.3, -0.02, 2.4), bevel=0.01)


def street_lamp(m):
    m.cyl("Metal", 0.18, 0.3, seg=10, bevel=0.03)
    m.cyl("Metal", 0.07, 4.0, (0, 0, 0.3), r2=0.05, seg=8)
    m.torus("Metal", 0.3, 0.03, (0, -0.3, 4.3), (90, 0, 90), arc=(180, 270), seg=6, tseg=4)
    m.tube("Metal", [(0, 0, 4.3), (0, -0.3, 4.6), (0, -0.55, 4.6)], 0.035, seg=5)
    m.cyl("Metal", 0.18, 0.08, (0, -0.6, 4.58), r2=0.06, seg=8)
    m.cyl("Lamp", 0.14, 0.3, (0, -0.6, 4.28), r2=0.17, seg=8, smooth=False)
    m.cyl("Metal", 0.17, 0.04, (0, -0.6, 4.24), seg=8)


def tree(m, h):
    rnd = random.Random(int(h * 10))
    m.cyl("Bark", 0.12 * h / 4, h * 0.45, seg=7, r2=0.08 * h / 4, smooth=False)
    for i in range(7):
        a = i * 2 * math.pi / 7 + rnd.uniform(-0.3, 0.3)
        r = rnd.uniform(0.25, 0.4) * h
        c = (math.cos(a) * r * 0.55, math.sin(a) * r * 0.55, h * rnd.uniform(0.55, 0.72))
        m.sphere("Leaves" if i % 2 else "LeavesLight", r * 0.75, c, ico=1, smooth=False)
    m.sphere("Leaves", h * 0.3, (0, 0, h * 0.78), ico=1, smooth=False)


def rooftop_ledge(m):
    """The parapet in front of the player on the rooftop: 4 m long, top at 1.0 m, with a teacup and a plant."""
    m.box("Facade", (4.0, 0.35, 0.92), (0, 0, 0.46))
    m.box("Trim", (4.1, 0.48, 0.08), (0, 0, 0.96), bevel=0.015)
    # teacup on its saucer (right)
    cx = 0.9
    m.lathe("Cup", [(0, 1.0), (0.07, 1.0), (0.075, 1.006), (0, 1.008)], (cx, 0, 0), seg=14)
    m.lathe("Cup", [(0, 1.008), (0.027, 1.008), (0.042, 1.04), (0.046, 1.07), (0.042, 1.07), (0.038, 1.048), (0, 1.016)],
            (cx, 0, 0), seg=14)
    m.cyl("Tea", 0.039, 0.002, (cx, 0, 1.058), seg=14)
    m.torus("Cup", 0.016, 0.005, (cx - 0.055, 0, 1.04), (90, 0, 0), arc=(40, 320), seg=8, tseg=5)
    # potted plant (left)
    px = -1.3
    m.lathe("Pot", [(0, 1.0), (0.09, 1.0), (0.11, 1.16), (0.12, 1.16), (0.12, 1.2), (0, 1.2)], (px, 0, 0), seg=12)
    m.cyl("Soil", 0.105, 0.01, (px, 0, 1.185), seg=12)
    rnd = random.Random(5)
    for i in range(12):
        phi = i * 137.5
        pitch = 70 - i * 3.5
        d = Vector((math.cos(math.radians(phi)), math.sin(math.radians(phi)), 0))
        p = math.radians(pitch)
        L = rnd.uniform(0.11, 0.15)
        c = Vector((px, 0, 1.2)) + (d * math.cos(p) + Vector((0, 0, math.sin(p)))) * L
        m.sphere("Leaf", 1.0, c, (0.04, L, 0.012), (pitch, 0, phi - 90), ico=1, smooth=False)


def dummy(m, base=False):
    """The 1.8 m wooden training figure, proportions from RangePrefabBuilder (hitboxes)."""
    for s in (1, -1):
        m.box("Wood", (0.18, 0.18, 0.85), (s * 0.12, 0, 0.425), bevel=0.03)
        m.box("Wood", (0.12, 0.12, 0.62), (s * 0.31, 0, 1.12), bevel=0.025)
        m.sphere("WoodLight", 0.07, (s * 0.31, 0, 1.45), seg=8, rings=5)
        m.sphere("WoodLight", 0.07, (s * 0.31, 0, 0.78), seg=8, rings=5)
        m.sphere("WoodLight", 0.08, (s * 0.12, 0, 0.87), seg=8, rings=5)
    m.box("Wood", (0.46, 0.26, 0.6), (0, 0, 1.15), bevel=0.05)
    m.cyl("WoodLight", 0.05, 0.1, (0, 0, 1.45), seg=8)
    m.sphere("WoodLight", 0.13, (0, 0, 1.6), seg=12, rings=8)
    m.cyl("Target", 0.15, 0.01, (0, -0.13, 1.15), (90, 0, 0), seg=16, smooth=False)
    m.cyl("TargetRing", 0.1, 0.012, (0, -0.131, 1.15), (90, 0, 0), seg=16, smooth=False)
    m.cyl("Target", 0.045, 0.014, (0, -0.132, 1.15), (90, 0, 0), seg=12, smooth=False)
    if base:  # a little trolley under the feet, its wheels on the rail
        m.box("Metal", (0.6, 0.4, 0.04), (0, 0, -0.02))
        for x in (-0.22, 0.22):
            m.cyl("Metal", 0.05, 0.04, (x, 0.12, -0.02), (90, 0, 0), seg=8)
            m.cyl("Metal", 0.05, 0.04, (x, -0.08, -0.02), (90, 0, 0), seg=8)


def rail_track(m):
    """11 m of track like the RailDummy rail: from 0.5 m behind the start to 10.5 m along Unity +X."""
    L, x0 = 11.0, 0.5   # Blender x runs from +0.5 to -10.5 (Unity -0.5 to +10.5)
    for y in (-0.09, 0.09):
        m.box("Metal", (L, 0.04, 0.07), (x0 - L / 2, y, 0.065))
    for k in range(23):
        m.box("Sleeper", (0.12, 0.42, 0.04), (x0 - 0.25 - k * 0.48, 0, 0.02))
    for x in (x0, x0 - L):
        m.box("Metal", (0.08, 0.3, 0.16), (x, 0, 0.08))


# ---------------------------------------------------------------- curiosities

def cat(m):
    """Curled up asleep; pivot = the placeholder root (body centre, 0.145 above the roof)."""
    b = -0.145
    m.sphere("Fur", 0.2, (0, 0.02, b + 0.11), (1.0, 1.25, 0.6), seg=14, rings=8)
    m.sphere("Fur", 0.1, (0.02, -0.24, b + 0.1), (1.05, 1.0, 0.85), seg=12, rings=8)        # head, tucked in
    m.sphere("FurLight", 0.055, (0.03, -0.31, b + 0.07), (1.0, 0.8, 0.7), seg=8, rings=5)
    m.sphere("Nose", 0.012, (0.04, -0.335, b + 0.09), seg=6, rings=4)
    for s in (1, -1):
        m.cyl("Fur", 0.035, 0.07, (0.02 + s * 0.055, -0.24, b + 0.17), (0, s * 20, 0), r2=0.0, seg=4, smooth=False)
        m.box("Eye", (0.03, 0.006, 0.005), (0.02 + s * 0.04, -0.33, b + 0.12), (0, s * -15, 0))
    m.tube("Fur", [(0.15, 0.2, b + 0.05), (0.2, 0.0, b + 0.04), (0.17, -0.18, b + 0.04), (0.08, -0.3, b + 0.05)], 0.035, seg=6)
    for i in range(3):  # ginger stripes over the back
        m.torus("FurDark", 0.17, 0.012, (0, -0.06 + i * 0.1, b + 0.12), (90, 0, 0), arc=(20, 160), seg=8, tseg=4, scale=(1, 1, 0.6))


def washing_line(m):
    """Strung across the street, 9 m long; pivot = the placeholder root (one end, 0.6 m below the line)."""
    L = 9.0
    sag = lambda t: 0.6 - 0.25 * math.sin(math.pi * t)
    pts = [(-L * t, 0, sag(t)) for t in [i / 12 for i in range(13)]]
    m.tube("Rope", pts, 0.015, seg=4, smooth=False)
    for x in (0.0, -L):
        m.box("Peg", (0.12, 0.12, 0.12), (x, 0.05, 0.6))
    items = [("ShirtPink", -1.8, 1.0, 0.9), ("TowelBlue", -0.4, 1.1, 1.3), ("SockYellow", 0.7, 0.35, 0.6), ("SheetWhite", 2.0, 1.2, 1.2)]
    for mat, ux, w, h in items:
        x = -(4.5 + ux)        # Unity local x (centre of the line is 4.5) -> Blender
        top = sag((4.5 + ux) / L)
        if mat == "ShirtPink":
            m.box(mat, (w * 0.6, 0.03, h), (x, 0, top - h / 2), bevel=0.01)
            for s in (1, -1):
                m.box(mat, (0.3, 0.03, 0.35), (x + s * (w * 0.3 + 0.12), 0, top - 0.2), (0, s * 35, 0))
        elif mat == "SockYellow":
            m.box(mat, (0.12, 0.03, h * 0.8), (x, 0, top - h * 0.4))
            m.box(mat, (0.22, 0.03, 0.12), (x + 0.06, 0, top - h * 0.8), bevel=0.02)
        else:
            m.box(mat, (w, 0.03, h), (x, 0, top - h / 2), bevel=0.01)
        for dx in (-w * 0.3, w * 0.3):
            m.box("Peg", (0.03, 0.05, 0.09), (x + dx, 0, top))


def rooftop_garden(m):
    """Three planters with tomatoes, a sunflower and a small chair; pivot = the placeholder root (0.6 m above the roof)."""
    floor = -0.6
    for i in range(3):
        uz = -1.4 + i * 1.4
        x, y = K.U(-1.0, 0, uz)[0], K.U(-1.0, 0, uz)[1]
        m.box("Planter", (0.8, 1.0, 0.4), (x, y, floor + 0.2), bevel=0.02)
        m.box("Soil", (0.7, 0.9, 0.02), (x, y, floor + 0.39))
        for k in range(3):
            m.sphere("Leaf", 0.22, (x + (k - 1) * 0.12, y + (k - 1) * 0.25, floor + 0.62 + 0.06 * (k % 2)), ico=1, smooth=False)
        for k in range(3):
            m.sphere("Tomato", 0.06, (x - 0.25 + k * 0.08, y - 0.2 + k * 0.15, floor + 0.65 + 0.08 * (k % 2)), seg=8, rings=5)
        for s in (-0.25, 0.25):
            m.tube("Cane", [(x + s, y, floor + 0.4), (x + s, y, floor + 1.15)], 0.012, seg=4)
    sx, sy, _ = K.U(0.4, 0, -1.2)
    m.cyl("Planter", 0.18, 0.35, (sx, sy, floor), seg=10)
    m.tube("Leaf", [(sx, sy, floor + 0.3), (sx, sy, floor + 1.4)], 0.025, seg=5)
    m.cyl("Sunflower", 0.24, 0.05, (sx, sy - 0.02, floor + 1.45), (75, 0, 0), seg=14, smooth=False)
    m.cyl("SunflowerMiddle", 0.11, 0.06, (sx, sy - 0.025, floor + 1.45), (75, 0, 0), seg=12)
    cx, cy, _ = K.U(0.6, 0, 0.8)
    m.box("Chair", (0.45, 0.45, 0.04), (cx, cy, floor + 0.42))
    m.box("Chair", (0.45, 0.04, 0.45), (cx, cy + 0.0, floor + 0.65), (0, 0, 90))
    for dx in (-0.2, 0.2):
        for dy in (-0.2, 0.2):
            m.box("Chair", (0.03, 0.03, 0.42), (cx + dx, cy + dy, floor + 0.21))


def balloon(m):
    """Pivot = the placeholder root, the balloon's centre; the string hangs 1.7 m down to the kiosk roof (2.4 m)."""
    m.sphere("Balloon", 1.0, (0, 0, 0.02), (0.28, 0.28, 0.33), seg=14, rings=10)
    m.cyl("Balloon", 0.03, 0.05, (0, 0, -0.33), r2=0.01, seg=6)
    m.tube("String", [(0, 0, -0.33), (0.04, 0.02, -0.75), (-0.03, 0.0, -1.2), (0.0, 0.0, -1.7)], 0.006, seg=4)
    m.sphere("BalloonShine", 0.05, (-0.12, -0.14, 0.14), seg=6, rings=4)


def pigeons(m):
    """Three pigeons in a row along Unity Z, facing Unity -Z; pivot = the placeholder root (feet 0.15 below)."""
    for i in range(3):
        uz = -0.6 + i * 0.6
        _, y, _ = K.U(0, 0, uz)
        rot = (0, 0, (-15, 10, -5)[i])
        mat = Matrix.Translation((0, y, 0)) @ Euler([math.radians(a) for a in rot]).to_matrix().to_4x4()
        m.sphere("Feathers", 1.0, (0, 0, -0.03), (0.09, 0.15, 0.085), parent=mat, seg=8, rings=6)
        m.sphere("Feathers", 1.0, (0, 0.13, -0.02), (0.05, 0.08, 0.02), (-25, 0, 0), parent=mat, seg=8, rings=5)   # tail
        m.sphere("Head", 0.05, (0, -0.1, 0.07), parent=mat, seg=10, rings=6)
        m.sphere("Neck", 0.055, (0, -0.07, 0.02), (1, 1, 1.2), parent=mat, seg=8, rings=5)
        m.cyl("Beak", 0.012, 0.035, (0, -0.145, 0.065), (90, 0, 0), r2=0.004, parent=mat, seg=5)
        for s in (1, -1):
            m.tube("Feet", [(s * 0.03, 0.0, -0.1), (s * 0.03, -0.01, -0.15)], 0.008, seg=4, parent=mat)
            m.sphere("Wing", 1.0, (s * 0.07, 0.03, -0.01), (0.03, 0.12, 0.06), parent=mat, seg=8, rings=5)


def chalk_sun(m):
    """A 3.2 m chalk sun with 8 rays and a smile; flat on the ground. Pivot = the placeholder root (3 cm up)."""
    z = -0.025
    n = 24
    m.quad("Chalk", [(1.6 * math.cos(2 * math.pi * k / n), 1.6 * math.sin(2 * math.pi * k / n), z) for k in range(n)])
    for i in range(8):
        a = math.radians(i * 45)
        d, p = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0))
        c0, c1 = d * 1.75, d * 2.85
        up = Vector((0, 0, z))
        m.quad("Chalk", [tuple(c0 - p * 0.14 + up), tuple(c1 + up), tuple(c0 + p * 0.14 + up)])
    zf = z + 0.002
    for s in (1, -1):
        m.quad("ChalkWhite", [(s * 0.5 + 0.12 * math.cos(2 * math.pi * k / 8), -0.4 + 0.12 * math.sin(2 * math.pi * k / 8), zf) for k in range(8)])
    pts = [(0.75 * math.cos(math.radians(a)), 0.2 + 0.75 * math.sin(math.radians(a)), zf) for a in range(200, 341, 20)]
    for a, b in zip(pts, pts[1:]):
        m.strip("ChalkWhite", a, b, 0.1, 0.002)


# ---------------------------------------------------------------- catalogue

CHALK = {"Chalk": (1.0, 0.84, 0.18), "ChalkWhite": (0.98, 0.96, 0.90)}
ITEMS = [  # name, builder, palette, pivot note
    ("Wall", wall, KIT, "kit"), ("WindowWall", window_wall, KIT, "kit"), ("DoorWall", door_wall, KIT, "kit"),
    ("ShopFront", shop_front, KIT, "kit"), ("Corner", corner, KIT, "corner"),
    ("Roof", roof, KIT, "eaves"), ("FlatRoof", flat_roof, dict(KIT, Roof=(0.62, 0.60, 0.58)), "eaves"),
    ("WaterTower", water_tower, {"Metal": (0.40, 0.40, 0.44), "Tank": (0.74, 0.86, 0.78), "Roof": (0.72, 0.42, 0.29)}, "base"),
    ("BusShelter", bus_shelter, {"Roof": (0.72, 0.42, 0.29), "Frame": (0.30, 0.42, 0.40), "Glass": {"rgb": (0.70, 0.82, 0.86), "alpha": 0.35, "rough": 0.1},
                                 "Bench": (0.66, 0.47, 0.33), "Sign": (0.95, 0.88, 0.66)}, "base"),
    ("Kiosk", kiosk, {"Paint": (0.95, 0.88, 0.66), "Trim": (0.96, 0.92, 0.84), "Glass": {"rgb": (0.70, 0.82, 0.86), "alpha": 0.4, "rough": 0.1},
                      "Awning": (0.45, 0.62, 0.38), "AwningStripe": (0.97, 0.93, 0.85), "Sign": (0.86, 0.36, 0.30),
                      "Magazine1": (0.74, 0.82, 0.90), "Magazine2": (0.92, 0.62, 0.68), "Magazine3": (0.95, 0.80, 0.40)}, "base"),
    ("Bench", bench, {"Wood": (0.72, 0.42, 0.29), "Metal": (0.25, 0.27, 0.28)}, "base"),
    ("BakeryFront", bakery_front, dict(KIT, Facade=(0.95, 0.88, 0.66), Door=(0.55, 0.38, 0.27), Bread=(0.85, 0.58, 0.30),
                                       Sign=(0.55, 0.38, 0.27), Awning=(0.89, 0.63, 0.31)), "kit"),
    ("CourtyardGate", courtyard_gate, dict(KIT, Facade=(0.86, 0.78, 0.64), Wood=(0.55, 0.38, 0.27), Iron=(0.22, 0.22, 0.24),
                                           Sign=(0.74, 0.82, 0.90)), "kit"),
    ("StreetLamp", street_lamp, {"Metal": (0.22, 0.30, 0.30), "Lamp": {"rgb": (1.0, 0.88, 0.62), "emit": 1.5}}, "base"),
    ("TreeSmall", lambda m: tree(m, 4.0), {"Bark": (0.48, 0.34, 0.25), "Leaves": (0.45, 0.62, 0.38), "LeavesLight": (0.58, 0.72, 0.44)}, "base"),
    ("TreeLarge", lambda m: tree(m, 7.0), {"Bark": (0.48, 0.34, 0.25), "Leaves": (0.45, 0.62, 0.38), "LeavesLight": (0.58, 0.72, 0.44)}, "base"),
    ("RooftopLedge", rooftop_ledge, {"Facade": (0.86, 0.78, 0.64), "Trim": (0.96, 0.92, 0.84), "Cup": (0.97, 0.93, 0.85), "Tea": (0.62, 0.38, 0.18),
                                     "Pot": (0.78, 0.42, 0.30), "Soil": (0.38, 0.27, 0.20), "Leaf": (0.45, 0.62, 0.38)}, "base"),
    ("Dummy", dummy, {"Wood": (0.88, 0.48, 0.22), "WoodLight": (0.96, 0.80, 0.62), "Target": (0.86, 0.30, 0.25), "TargetRing": (0.97, 0.93, 0.85)}, "base"),
    ("RailDummy", lambda m: dummy(m, base=True), {"Wood": (0.88, 0.48, 0.22), "WoodLight": (0.96, 0.80, 0.62), "Target": (0.86, 0.30, 0.25),
                                                  "TargetRing": (0.97, 0.93, 0.85), "Metal": (0.40, 0.40, 0.44)}, "base"),
    ("RailTrack", rail_track, {"Metal": (0.45, 0.40, 0.36), "Sleeper": (0.55, 0.40, 0.30)}, "rail"),
    ("Cat", cat, {"Fur": (0.92, 0.55, 0.22), "FurDark": (0.78, 0.40, 0.15), "FurLight": (0.98, 0.88, 0.72), "Nose": (0.90, 0.55, 0.55), "Eye": (0.25, 0.20, 0.18)}, "root"),
    ("WashingLine", washing_line, {"Rope": (0.85, 0.82, 0.76), "Peg": (0.66, 0.47, 0.33), "ShirtPink": (0.94, 0.62, 0.68), "TowelBlue": (0.42, 0.62, 0.86),
                                   "SockYellow": (0.96, 0.84, 0.30), "SheetWhite": (0.97, 0.96, 0.93)}, "root"),
    ("RooftopGarden", rooftop_garden, {"Planter": (0.62, 0.42, 0.30), "Soil": (0.38, 0.27, 0.20), "Leaf": (0.38, 0.60, 0.32), "Tomato": (0.86, 0.24, 0.18),
                                       "Cane": (0.75, 0.65, 0.45), "Sunflower": (0.98, 0.80, 0.16), "SunflowerMiddle": (0.45, 0.30, 0.18),
                                       "Chair": (0.66, 0.47, 0.33)}, "root"),
    ("Balloon", balloon, {"Balloon": (0.88, 0.18, 0.20), "BalloonShine": (1.0, 0.75, 0.75), "String": (0.85, 0.82, 0.76)}, "root"),
    ("Pigeons", pigeons, {"Feathers": (0.55, 0.57, 0.62), "Wing": (0.48, 0.50, 0.56), "Head": (0.35, 0.37, 0.42), "Neck": (0.42, 0.55, 0.52),
                          "Beak": (0.30, 0.28, 0.28), "Feet": (0.86, 0.50, 0.50)}, "root"),
    ("ChalkSun", chalk_sun, CHALK, "root"),
]


def build_item(name):
    fn, pal = next((i[1], i[2]) for i in ITEMS if i[0] == name)
    m = K.Model(name, pal)
    fn(m)
    tris = m.tris()
    obj = m.build()
    obj["tris"] = tris
    return obj


def save(name):
    K.fresh(name)
    obj = build_item(name)
    K.save_blend(os.path.join(OUT, name + ".blend"))
    K.export_fbx([obj], os.path.join(OUT, name + ".fbx"))
    print("[TC]", name, "tris", obj["tris"], "dims", K.dims_unity(obj), "mats", [s.material.name for s in obj.material_slots])


def place(name, loc, rot_z=0, tag=""):
    obj = build_item(name)
    obj.location, obj.rotation_euler = loc, (0, 0, math.radians(rot_z))
    for slot in obj.material_slots:  # keep each item's own colours in the shared preview file
        mat = slot.material
        if not mat.name.startswith(name):
            mat.name = name + tag + "_" + mat.name
    return obj


def preview(view="preview"):
    sc = K.fresh("Preview")
    # a kit house, 4 bays x 3 storeys, front along y = 0, left side at x = 6
    fronts = [["ShopFront", "DoorWall", "ShopFront", "WindowWall"], ["WindowWall", "Wall", "WindowWall", "WindowWall"],
              ["WindowWall", "WindowWall", "Wall", "WindowWall"]]
    n = 0
    for f, row in enumerate(fronts):
        for b, piece in enumerate(row):
            place(piece, (4.5 - b * 3, 0, f * 3), tag=str(n)); n += 1
        place("WindowWall" if f else "DoorWall", (6, 1.5, f * 3), 90, tag=str(n)); n += 1
        place("Corner", (6.0, 0.0, f * 3), tag=str(n)); n += 1
    for b in range(4):
        place("Roof", (4.5 - b * 3, 0, 9), tag=str(n)); n += 1
    place("BakeryFront", (-9, 0, 0), tag="b")
    place("CourtyardGate", (-14.5, 0, 0), tag="g")
    place("FlatRoof", (-10.5, 0, 4.0), tag="f1")
    place("FlatRoof", (-7.5, 0, 4.0), tag="f2")
    place("BusShelter", (11, -3.5, 0))
    place("Cat", (11, -3.5, 2.62))
    place("Kiosk", (-3.5, -6, 0))
    place("Balloon", (-3.5, -6, 4.1))
    place("Bench", (3.0, -5.5, 0))
    place("Pigeons", (3.0, -5.6, 0.65), 90)
    place("ChalkSun", (-1.0, -12, 0.03))
    for i, x in enumerate((-6.5, 8.5)):
        place("StreetLamp", (x, -3.5, 0), tag=str(i))
    place("TreeLarge", (-17, -4, 0))
    place("TreeSmall", (16, -5, 0))
    place("Dummy", (5.5, -10, 0))
    place("RailTrack", (14, -12, 0), 0)
    place("RailDummy", (12, -12, 0.1), 180)
    place("WashingLine", (0.5, -1, 6.6))
    place("RooftopGarden", (-9, 1.6, 4.75))
    place("RooftopLedge", (2, -16, 0), 180)
    place("WaterTower", (24, 14, 0))
    g = K.Model("Ground", {"Ground": (0.78, 0.74, 0.66)})
    g.box("Ground", (90, 70, 0.02), (0, 0, -0.01))
    g.build()
    views = {"preview": ((16, -42, 17), (2, 3, 7), 42), "close": ((4, -20, 4), (1, -4, 2), 40)}
    eye, target, lens = views[view]
    K.preview_setup(sc, eye=eye, target=target, lens_angle=lens, size=(800, 450), sun_dir=(0.5, 0.6, -0.55))
    K.render(os.path.join(OUT, "Preview.png") if view == "preview" else os.path.join(os.environ.get("TC_SCRATCH", OUT), view + ".png"))


if __name__ == "__main__":
    want = K.args()
    for item in ITEMS:
        if not want or item[0] in want:
            save(item[0])
    for v in ("preview", "close"):
        if (not want and v == "preview") or v in want:
            preview(v)
