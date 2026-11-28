"""Tea & Crosshairs - Batch 6, Grand Hotel (Level4Builder).

Headless:  blender -b --factory-startup --python Art/Hotel/Source/build_hotel.py -- [names... preview]

Front = Blender -Y (Unity +Z), as everywhere. The hotel front faces the avenue (Unity -Z) in Level 4, so the
facade goes in with a 180 degree turn; the README gives each item's position and turn.
"""
import bpy, math, os, sys, random
from mathutils import Vector, Matrix, Euler

sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), "_Source"))
import tc_kit as K

OUT = os.path.join(K.ART, "Hotel")
DOOR_X = 12.0  # the entrance bay (Level 4 world x). With the facade turned 180 degrees in the level,
               # Blender x in this file equals the level's world x, so the bays keep their numbers.


# ---------------------------------------------------------------- the hotel front

def facade(m):
    """60 m front: ground floor of fifteen 4 m bays between stone posts (glass panes are separate objects),
    the entrance bay with a canopy, and the upper floors (5-25.5 m, 35 m deep) with window rows."""
    for i in range(16):
        x = -30 + i * 4                                                              # Blender x = -(local Unity x)
        m.box("Stone", (0.3, 0.4, 5.0), (x, 0, 2.5))
        m.box("StoneTrim", (0.42, 0.52, 0.3), (x, 0, 0.15))
        m.box("StoneTrim", (0.42, 0.52, 0.2), (x, 0, 4.4))
    m.box("Trim", (60.0, 0.45, 0.5), (0, 0, 4.75))
    m.box("Stone", (60.4, 0.3, 0.25), (0, 0.15, 0.05))                                # plinth
    for i in range(15):
        x = 28 - i * 4
        if abs(x - DOOR_X) < 0.1:
            continue
        m.box("Trim", (3.7, 0.08, 0.06), (x, 0.05, 0.06))                             # bottom rail of each pane
    # entrance: double doors with a fanlight, canopy out over the steps (Unity +Z)
    ex = DOOR_X
    m.box("Door", (1.0, 0.08, 3.0), (ex - 0.55, 0.1, 1.5))
    m.box("Door", (1.0, 0.08, 3.0), (ex + 0.55, 0.1, 1.5))
    m.box("Trim", (3.7, 0.2, 0.2), (ex, 0.05, 3.1))
    m.box("Glass", (3.6, 0.04, 1.2), (ex, 0.1, 3.8))
    m.box("Brass", (0.05, 0.05, 0.5), (ex - 0.1, 0.03, 1.3))
    m.box("Brass", (0.05, 0.05, 0.5), (ex + 0.1, 0.03, 1.3))
    m.box("Canopy", (6.0, 8.0, 0.25), (ex, -4.0, 4.4), bevel=0.05)
    m.box("Trim", (6.1, 8.1, 0.12), (ex, -4.0, 4.24))
    for s in (1, -1):
        m.cyl("Brass", 0.08, 4.3, (ex + s * 2.8, -7.8, 0), seg=8)
    for k in range(3):                                                               # steps
        m.box("StoneTrim", (5.0, 0.4, 0.15), (ex, -0.3 - k * 0.4, 0.45 - k * 0.15))
    m.box("Carpet", (1.6, 6.0, 0.02), (ex, -3.0, 0.01))
    # upper floors: the body behind, a cornice, rows of windows with sills, a few balconies
    D = 35.0
    m.box("Stone", (60.0, D, 20.5), (0, D / 2, 5.0 + 10.25))
    m.box("StoneTrim", (60.6, 0.6, 0.4), (0, 0, 5.2))
    m.box("StoneTrim", (61.0, 1.0, 0.8), (0, 0.2, 25.3), bevel=0.05)
    m.box("Roof", (59.0, D - 1.0, 0.3), (0, D / 2, 25.6))
    for row, y in enumerate((8.0, 12.0, 16.0, 20.0, 24.0)):
        for i in range(14):
            x = -26 + i * 4
            m.box("WindowBand", (2.0, 0.1, 1.8), (x, -0.04, y))
            m.box("StoneTrim", (2.3, 0.25, 0.14), (x, -0.08, y - 0.95))
            if row in (0, 2) and i % 3 == 1:
                m.box("StoneTrim", (2.6, 0.9, 0.12), (x, -0.45, y - 1.0))
                m.box("Railing", (2.6, 0.05, 0.9), (x, -0.88, y - 0.5))
    m.box("Sign", (16.0, 0.3, 1.4), (0, -0.3, 6.4), bevel=0.05)                     # name board over the ground floor
    for k in range(10):
        m.box("SignLetter", (0.7, 0.05, 0.8), (-6.3 + k * 1.4, -0.47, 6.4))


def pane(i):
    """Window i (1..15, the level's numbering), 3.7 x 4.5 x 0.06; its pivot at its own centre."""
    def fn(m):
        m.box("Glass", (3.7, 0.06, 4.5), (0, 0, 0))
    x = -28 + (i - 1) * 4   # with the 180 degree turn, Blender x here = the level's world x of bay i
    return fn, (x, 0, 2.25)


# ---------------------------------------------------------------- inside and the terrace

def chair(m, at, face_deg, mat="Chair", cushion="Cushion"):
    r = Matrix.Translation(at) @ Euler((0, 0, math.radians(face_deg))).to_matrix().to_4x4()
    m.box(cushion, (0.44, 0.44, 0.06), (0, 0, 0.46), parent=r, bevel=0.015)
    m.box(mat, (0.42, 0.05, 0.5), (0, 0.2, 0.74), (-6, 0, 0), parent=r, bevel=0.01)
    for dx in (-0.18, 0.18):
        for dy in (-0.18, 0.18):
            m.box(mat, (0.035, 0.035, 0.45), (dx, dy, 0.22), parent=r)


def round_table(m):
    """1.8 m round table (0.76 high) with a long white cloth, flowers and six chairs."""
    m.lathe("Linen", [(0, 0.76), (0.9, 0.76), (0.95, 0.74), (0.97, 0.45), (1.02, 0.05), (0, 0.05)], seg=24)
    m.cyl("TableLeg", 0.3, 0.05, seg=10)
    m.cyl("Vase", 0.06, 0.18, (0, 0, 0.76), r2=0.04, seg=8)
    for k in range(7):
        a = k * 2 * math.pi / 7
        m.sphere("Flowers" if k % 2 else "FlowersPink", 0.06, (0.07 * math.cos(a), 0.07 * math.sin(a), 0.98), seg=6, rings=4)
    for k in range(6):
        a = k * 60
        d = Vector((math.cos(math.radians(a)), math.sin(math.radians(a)), 0))
        m.cyl("Plate", 0.13, 0.015, tuple(d * 0.65 + Vector((0, 0, 0.76))), seg=12)
        chair(m, tuple(d * 1.25), a + 90)


def head_table(m):
    """8 x 0.76 x 1.1 head table with a cloth to the floor, flowers and champagne; no chairs (the toast spot is behind)."""
    m.box("Linen", (8.0, 1.1, 0.06), (0, 0, 0.73), bevel=0.02)
    m.box("Linen", (8.04, 1.14, 0.7), (0, 0, 0.35))
    m.box("Ribbon", (8.06, 0.02, 0.18), (0, -0.575, 0.6))
    for x in (-3.0, 0.0, 3.0):
        m.cyl("Vase", 0.08, 0.2, (x, 0.1, 0.76), r2=0.05, seg=8)
        for k in range(8):
            a = k * 2 * math.pi / 8
            m.sphere("Flowers" if k % 2 else "FlowersPink", 0.07, (x + 0.1 * math.cos(a), 0.1 + 0.1 * math.sin(a), 1.02), seg=6, rings=4)
    for x in (-1.5, 1.5):
        m.cyl("Bottle", 0.04, 0.24, (x, 0.2, 0.76), seg=8)
        m.cyl("Bottle", 0.015, 0.1, (x, 0.2, 1.0), seg=6)
        m.cyl("Foil", 0.017, 0.04, (x, 0.2, 1.08), seg=6)
    for k in range(10):
        m.cyl("Plate", 0.13, 0.015, (-3.6 + k * 0.8, -0.25, 0.76), seg=12)


def terrace_planter(m):
    """14 x 0.8 x 0.8 planter box with a clipped hedge and a few flowers (the terrace's south / east edges)."""
    L = 14.0
    m.box("Planter", (L, 0.8, 0.55), (0, 0, 0.275), bevel=0.03)
    m.box("PlanterTrim", (L + 0.06, 0.86, 0.06), (0, 0, 0.56))
    m.box("Hedge", (L - 0.2, 0.62, 0.45), (0, 0, 0.78), bevel=0.12, segments=2)
    rnd = random.Random(8)
    for k in range(18):
        m.sphere("Flowers" if k % 2 else "FlowersPink", 0.06, (-L / 2 + 0.5 + k * (L - 1) / 17, rnd.uniform(-0.3, 0.3), 1.03), seg=6, rings=4)


def bistro_table(m):
    """0.9 m bistro table (0.76 high) with two chairs."""
    m.cyl("Linen", 0.45, 0.04, (0, 0, 0.72), seg=16, bevel=0.01)
    m.cyl("Metal", 0.03, 0.72, seg=6)
    m.cyl("Metal", 0.25, 0.03, seg=12)
    m.cyl("Vase", 0.03, 0.12, (0, 0, 0.76), seg=6)
    m.sphere("FlowersPink", 0.05, (0, 0, 0.92), seg=6, rings=4)
    for a in (0, 180):
        d = Vector((math.cos(math.radians(a)), math.sin(math.radians(a)), 0))
        chair(m, tuple(d * 0.7), a + 90, mat="Metal", cushion="Cushion")


def string_lights(m):
    """Two 3.6 m posts 16 m apart with a sagging wire of 16 warm bulbs (the terrace; the sway lanterns can hang from it)."""
    L = 16.0
    for x in (-L / 2, L / 2):
        m.cyl("Post", 0.07, 3.6, (x, 0, 0), seg=8)
        m.cyl("Post", 0.18, 0.1, (x, 0, 0), seg=8)
    pts = [(-L / 2 + L * t, 0, 3.5 - 0.6 * math.sin(math.pi * t)) for t in [k / 16 for k in range(17)]]
    m.tube("Wire", pts, 0.012, seg=4, smooth=False)
    for t in [(k + 0.5) / 16 for k in range(16)]:
        x, z = -L / 2 + L * t, 3.5 - 0.6 * math.sin(math.pi * t)
        m.sphere("Bulb", 0.06, (x, 0, z - 0.1), (1, 1, 1.3), seg=6, rings=4)


# ---------------------------------------------------------------- vantage points

def office_floor(m):
    """The open office on the 10th floor of the tower (30 x 34 m, floor at 36 m, 4 m high). The north face
    (Unity +Z) has tinted panels either side of one open 6 m window with a sill and header.
    Pivot: the middle of the floor at floor level = the level's (OfficeEye.x -70, 36, 37)."""
    W, D, Hh = 30.0, 34.0, 4.0
    m.box("Floor", (W, D, 0.3), (0, 0, -0.15))
    m.box("Ceiling", (W, D, 0.3), (0, 0, Hh + 0.15))
    m.box("Concrete", (W, 1.0, Hh), (0, D / 2 - 0.5, Hh / 2))                          # back (south)
    for s in (1, -1):
        m.box("Concrete", (1.0, D, Hh), (s * (W / 2 - 0.5), 0, Hh / 2))
    fy = -16.8                                                                       # the face, Unity z 53.8
    for s in (1, -1):
        m.box("TowerGlass", (12.0, 0.2, Hh), (s * 9.0, fy, Hh / 2))
        for k in range(4):
            m.box("Concrete", (0.15, 0.3, Hh), (s * (3.15 + k * 3.9), fy, Hh / 2))
    m.box("Concrete", (6.0, 0.3, 0.9), (0, fy, 0.45))                                  # sill
    m.box("Concrete", (6.0, 0.3, 0.6), (0, fy, 3.7))                                   # header
    # the office: desks in rows, chairs, a plant, filing cabinets, ceiling lights
    for row in range(3):
        for col in range(4):
            x, y = -9 + col * 6, -6 + row * 6
            m.box("Desk", (1.6, 0.8, 0.05), (x, y, 0.74))
            for dx in (-0.75, 0.75):
                m.box("Desk", (0.05, 0.75, 0.72), (x + dx, y, 0.36))
            m.box("Screen", (0.55, 0.05, 0.35), (x, y + 0.2, 0.98))
            m.box("Chair", (0.5, 0.5, 0.08), (x, y - 0.6, 0.48), bevel=0.02)
            m.box("Chair", (0.5, 0.08, 0.5), (x, y - 0.85, 0.75), bevel=0.02)
            m.cyl("Chair", 0.04, 0.44, (x, y - 0.6, 0), seg=6)
    # the level's desk by the window (OfficeEye.x + 3, z 49)
    dx, dy, _ = K.U(3, 0, 12)
    m.box("Desk", (1.6, 0.8, 0.76), (dx, dy, 0.38), bevel=0.02)
    for k in range(4):
        m.box("Cabinet", (0.5, 0.6, 1.3), (-12 + k * 0.55, 15.5, 0.65), bevel=0.01)
    m.cyl("Pot", 0.25, 0.4, (11.5, -14.5, 0), seg=10)
    m.sphere("Plant", 0.5, (11.5, -14.5, 0.9), ico=1, smooth=False)
    for x in (-9, 0, 9):
        for y in (-8, 0, 8):
            m.box("Lamp", (1.2, 0.3, 0.05), (x, y, Hh - 0.03))


def billboard(m):
    """The billboard on the roof down the avenue: two 8 m posts, a 15 x 5 board (3-8 m above the roof) with a
    picture on its front (Unity +Z), and the 3 m catwalk in front of it where you lie.
    Pivot: the roof under the post line (the level's (BillboardEye.x + 3, 16, BillboardEye.z)); turn it -90
    degrees so the picture faces west like the placeholder."""
    for x in (6, -6):
        m.box("Steel", (0.4, 0.4, 8.0), (x, 0, 4.0))
        m.strip("Steel", (x, 0.3, 0.2), (x, 2.2, 0.2), 0.2, 0.2)
        m.strip("Steel", (x, 0.3, 4.0), (x, 2.2, 0.3), 0.15, 0.15)
    m.box("Board", (15.0, 0.3, 5.0), (0, 0.3, 5.5))
    m.box("Picture", (14.4, 0.06, 4.4), (0, 0.13, 5.5))
    # the picture: a teacup with steam on a blue sky, a sun
    m.cyl("ArtSun", 1.0, 0.04, (5.0, 0.09, 6.6), (90, 0, 0), seg=16, smooth=False)
    m.box("ArtCup", (3.0, 0.04, 1.8), (-1.0, 0.08, 4.6), bevel=0.3)
    m.torus("ArtCup", 0.55, 0.15, (-2.75, 0.08, 4.8), (90, 0, 0), seg=10, tseg=4)
    m.box("ArtCup", (4.4, 0.04, 0.25), (-1.0, 0.08, 3.6), bevel=0.1)
    for k in range(3):
        m.tube("ArtSteam", [(-1.8 + k * 0.8, 0.07, 5.7), (-1.6 + k * 0.8, 0.07, 6.3), (-1.9 + k * 0.8, 0.07, 6.9), (-1.7 + k * 0.8, 0.07, 7.4)], 0.09, seg=4)
    m.box("ArtText", (4.0, 0.04, 0.5), (4.0, 0.09, 4.3))
    m.box("ArtText", (3.0, 0.04, 0.3), (3.5, 0.09, 3.7))
    # catwalk: 3 m wide plate in front (Unity +Z = Blender -Y), railing, floodlights on arms
    m.box("Steel", (15.0, 3.0, 0.2), (0, -1.5 + 0.3, 0.1))
    for x in (-7.5, 7.5):
        m.box("Steel", (0.06, 3.0, 0.06), (x, -1.2, 1.1))
        m.cyl("Steel", 0.03, 1.0, (x, -2.6, 0.2), seg=4)
    for x in (-4.5, 0.0, 4.5):
        m.tube("Steel", [(x, 0.05, 8.1), (x, -1.0, 8.6)], 0.04, seg=4)
        m.cyl("Lamp", 0.18, 0.3, (x, -1.0, 8.4), (-120, 0, 0), seg=8)


def park_tree(m, h):
    """A park tree: trunk h tall, a round, faceted crown (like the placeholder's 3-4.5 m sphere at h + 1.2)."""
    m.cyl("Trunk", 0.22, h + 0.5, seg=7, r2=0.14, smooth=False)
    for k, (dx, dy, dz, r) in enumerate(((0, 0, 1.2, 1.9), (0.9, 0.4, 0.6, 1.3), (-0.8, -0.5, 0.8, 1.3), (0.2, -0.9, 1.9, 1.1), (-0.3, 0.8, 1.9, 1.1))):
        m.sphere("Leaves" if k % 2 == 0 else "LeavesLight", r, (dx, dy, h + dz), ico=1, smooth=False)


PAL = {
    "HotelFacade": {"Stone": (0.92, 0.88, 0.80), "StoneTrim": (0.97, 0.94, 0.88), "Trim": (0.62, 0.50, 0.38),
                    "Door": (0.45, 0.30, 0.25), "Brass": {"rgb": (0.89, 0.70, 0.35), "metal": 0.6, "rough": 0.35},
                    "Canopy": (0.62, 0.30, 0.30), "Carpet": (0.62, 0.30, 0.30), "WindowBand": (0.36, 0.46, 0.56),
                    "Railing": (0.30, 0.30, 0.32), "Roof": (0.55, 0.55, 0.56), "Sign": (0.30, 0.30, 0.32),
                    "SignLetter": {"rgb": (0.95, 0.82, 0.45), "emit": 0.5}, "Glass": {"rgb": (0.70, 0.84, 0.92), "alpha": 0.22, "rough": 0.05}},
    "Window": {"Glass": {"rgb": (0.70, 0.84, 0.92), "alpha": 0.22, "rough": 0.05}},
    "RoundTable": {"Linen": (0.97, 0.96, 0.93), "TableLeg": (0.40, 0.30, 0.22), "Vase": (0.85, 0.92, 0.95),
                   "Flowers": (0.98, 0.84, 0.40), "FlowersPink": (0.94, 0.62, 0.68), "Plate": (0.99, 0.98, 0.96),
                   "Chair": (0.55, 0.38, 0.27), "Cushion": (0.62, 0.30, 0.30)},
    "HeadTable": {"Linen": (0.97, 0.96, 0.93), "Ribbon": (0.20, 0.35, 0.70), "Vase": (0.85, 0.92, 0.95),
                  "Flowers": (0.98, 0.84, 0.40), "FlowersPink": (0.94, 0.62, 0.68), "Bottle": (0.25, 0.40, 0.28),
                  "Foil": (0.89, 0.70, 0.35), "Plate": (0.99, 0.98, 0.96)},
    "TerracePlanter": {"Planter": (0.92, 0.88, 0.80), "PlanterTrim": (0.97, 0.94, 0.88), "Hedge": (0.36, 0.55, 0.34),
                       "Flowers": (0.98, 0.84, 0.40), "FlowersPink": (0.94, 0.62, 0.68)},
    "BistroTable": {"Linen": (0.97, 0.96, 0.93), "Metal": (0.25, 0.30, 0.30), "Vase": (0.85, 0.92, 0.95),
                    "FlowersPink": (0.94, 0.62, 0.68), "Cushion": (0.86, 0.36, 0.30)},
    "StringLights": {"Post": (0.25, 0.30, 0.30), "Wire": (0.20, 0.20, 0.22), "Bulb": {"rgb": (0.98, 0.86, 0.50), "emit": 2.0}},
    "OfficeTowerFloor": {"Floor": (0.62, 0.60, 0.58), "Ceiling": (0.90, 0.90, 0.88), "Concrete": (0.80, 0.78, 0.74),
                         "TowerGlass": (0.50, 0.62, 0.72), "Desk": (0.60, 0.44, 0.30), "Screen": (0.20, 0.22, 0.26),
                         "Chair": (0.30, 0.32, 0.36), "Cabinet": (0.70, 0.71, 0.72), "Pot": (0.78, 0.42, 0.30),
                         "Plant": (0.45, 0.62, 0.38), "Lamp": {"rgb": (0.98, 0.96, 0.90), "emit": 1.0}},
    "Billboard": {"Steel": (0.36, 0.38, 0.42), "Board": (0.96, 0.80, 0.36), "Picture": (0.30, 0.55, 0.75), "ArtSun": (0.98, 0.84, 0.40),
                  "ArtCup": (0.97, 0.93, 0.85), "ArtSteam": (0.97, 0.96, 0.94), "ArtText": (0.97, 0.93, 0.85),
                  "Lamp": {"rgb": (0.98, 0.94, 0.80), "emit": 1.0}},
    "ParkTree": {"Trunk": (0.45, 0.34, 0.26), "Leaves": (0.44, 0.62, 0.38), "LeavesLight": (0.56, 0.71, 0.44)},
}
FNS = {"RoundTable": round_table, "HeadTable": head_table, "TerracePlanter": terrace_planter, "BistroTable": bistro_table,
       "StringLights": string_lights, "OfficeTowerFloor": office_floor, "Billboard": billboard,
       "ParkTree": lambda m: park_tree(m, 5.0), "ParkTreeTall": lambda m: park_tree(m, 7.0)}
NAMES = ["HotelFacade"] + list(FNS)


def one(name, fn, pal, loc=(0, 0, 0)):
    m = K.Model(name, pal)
    fn(m)
    t = m.tris()
    o = m.build()
    o.location, o["tris"] = loc, t
    return o


def build(name):
    if name == "HotelFacade":
        objs = [one("Facade", facade, PAL["HotelFacade"])]
        for i in range(1, 16):
            fn, loc = pane(i)
            if abs(loc[0] - DOOR_X) < 0.1:
                continue
            objs.append(one(f"Window {i}", fn, PAL["Window"], loc))
        return objs
    return [one(name, FNS[name], PAL.get(name, PAL["ParkTree"]))]


def save(name):
    K.fresh(name)
    objs = build(name)
    K.save_blend(os.path.join(OUT, name + ".blend"))
    K.export_fbx(objs, os.path.join(OUT, name + ".fbx"))
    print("[TC]", name, "tris", sum(o["tris"] for o in objs), "dims", K.dims_unity(objs), "objects", len(objs),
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
    place("HotelFacade", (0, 0, 0))
    for i, x in enumerate((-20, -10, 10)):
        place("RoundTable", (x, 10, 0), tag=str(i))
    place("HeadTable", (0, 4.4, 0))
    place("TerracePlanter", (-37, -1.3, 0))
    place("BistroTable", (-36, 6, 0))
    place("StringLights", (-40, 8, 0))
    place("Billboard", (28, -18, 0), tag="b")
    place("OfficeTowerFloor", (-6, -45, 0), 180)
    for i, (x, y) in enumerate(((-24, -14), (-15, -20), (14, -26))):
        place("ParkTree" if i % 2 else "ParkTreeTall", (x, y, 0), tag=str(i))
    g = K.Model("Ground", {"Ground": (0.80, 0.76, 0.68)})
    g.box("Ground", (140, 110, 0.02), (0, -10, -0.01))
    g.build()
    views = {"preview": ((-30, -78, 30), (-6, -6, 8), 42), "close": ((-12, -16, 4), (-6, 4, 1.5), 50)}
    eye, target, lens = views[view]
    K.preview_setup(sc, eye=eye, target=target, lens_angle=lens, size=(800, 450), sun_dir=(0.5, 0.6, -0.55))
    K.render(os.path.join(OUT, "Preview.png") if view == "preview" else os.path.join(os.environ.get("TC_SCRATCH", OUT), view + ".png"))


if __name__ == "__main__":
    want = K.args()
    for n in NAMES:
        if not want or n in want:
            save(n)
    for v in ("preview", "close"):
        if (not want and v == "preview") or v in want:
            preview(v)
