"""Tea & Crosshairs - Batch 5, Harbor Docks (Level3Builder).

Headless:  blender -b --factory-startup --python Art/Harbor/Source/build_harbor.py -- [names... preview]

Front = Blender -Y (Unity +Z). Pivot at the base centre unless noted. Unity X = Blender -X.
"""
import bpy, bmesh, math, os, sys, random
from mathutils import Vector, Matrix, Euler

sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), "_Source"))
import tc_kit as K

OUT = os.path.join(K.ART, "Harbor")


def container(m):
    """Exactly 6.1 (Unity X) x 2.6 x 2.44 m; corrugated sides, doors at the Unity +X end."""
    L, Hh, Wd = 6.1, 2.6, 2.44
    m.box("Paint", (L - 0.2, Wd - 0.12, Hh - 0.2), (0, 0, Hh / 2))
    n = 18
    for s in (1, -1):                                                                # ribs on the long sides
        for i in range(n):
            x = -L / 2 + 0.25 + i * (L - 0.5) / (n - 1)
            m.box("Paint", (0.14, 0.06, Hh - 0.24), (x, s * (Wd / 2 - 0.05), Hh / 2))
    for i in range(6):                                                               # ribs on the closed end
        y = -Wd / 2 + 0.3 + i * (Wd - 0.6) / 5
        m.box("Paint", (0.06, 0.14, Hh - 0.24), (L / 2 - 0.08, y, Hh / 2))
    for s in (1, -1):                                                                # frame: rails and corner posts
        for z in (0.06, Hh - 0.06):
            m.box("Trim", (L, 0.12, 0.12), (0, s * (Wd / 2 - 0.06), z))
        for x in (L / 2 - 0.06, -L / 2 + 0.06):
            m.box("Trim", (0.12, 0.12, Hh), (x, s * (Wd / 2 - 0.06), Hh / 2))
            for z in (0.08, Hh - 0.08):                                              # corner castings, inside the envelope
                m.box("Trim", (0.18, 0.18, 0.16), (x - math.copysign(0.03, x), s * (Wd / 2 - 0.09), z))
    for x in (L / 2 - 0.06, -L / 2 + 0.06):
        for z in (0.06, Hh - 0.06):
            m.box("Trim", (0.12, Wd, 0.12), (x, 0, z))
    dx = -L / 2 + 0.1                                                                # doors (Blender -X = Unity +X)
    m.box("Paint", (0.04, Wd / 2 - 0.1, Hh - 0.25), (dx, -Wd / 4, Hh / 2))
    m.box("Paint", (0.04, Wd / 2 - 0.1, Hh - 0.25), (dx, Wd / 4, Hh / 2))
    for y in (-0.85, -0.35, 0.35, 0.85):
        m.box("Bars", (0.04, 0.04, Hh - 0.3), (dx - 0.04, y, Hh / 2))
        for z in (0.9, 1.7):
            m.box("Bars", (0.05, 0.1, 0.05), (dx - 0.05, y, z))


def cargo_ship(m):
    """About 100 x 16 m. Pivot: the middle of the hull at sea level 0 (the placeholder hull spans -3..5);
    bow at Unity -X (west), deck house and funnel at the stern (+X)."""
    DECK = 5.0
    secs_x = [-50, -46, -30, 0, 30, 38, 44, 48, 50.5]   # Blender x: stern (Unity +X) at -50 ... bow at +50.5

    def half_w(x):   # x in Blender (bow at +50)
        if x <= 30:
            return 8.0
        t = (x - 30) / 20.5
        return 8.0 * math.sqrt(max(0.0, 1 - t * t))

    bm = m.bm
    secs = []
    for x in sorted(secs_x):
        w = max(half_w(x), 0.15)
        bow = max(0.0, (x - 30) / 20.5)
        keel = -3.0 + 2.0 * bow ** 2
        pts = [(-w, DECK), (-w, 1.2), (-w * 0.97, -1.0), (-w * 0.85, keel + 0.3), (0, keel), (w * 0.85, keel + 0.3), (w * 0.97, -1.0), (w, 1.2), (w, DECK)]
        secs.append([bm.verts.new((x, y, z)) for y, z in pts])
    zones = ["Hull", "Boot", "Boot", "Boot", "Boot", "Boot", "Boot", "Hull"]
    faces = {"Hull": [], "Boot": [], "Deck": []}
    for A, C in zip(secs, secs[1:]):
        for i in range(8):
            faces[zones[i]].append(bm.faces.new((A[i], A[i + 1], C[i + 1], C[i])))
    faces["Hull"].append(bm.faces.new(secs[0]))   # transom
    deck = [s[0] for s in secs[:-1]] + [secs[-1][0]] + [s[-1] for s in reversed(secs[:-1])]
    faces["Deck"].append(bm.faces.new(deck))
    allf = [f for v in faces.values() for f in v]
    bmesh.ops.recalc_face_normals(bm, faces=allf)
    for k, v in faces.items():
        m._done(v, k, False)
    for x0, x1 in ((-50, 30), ):
        for s in (1, -1):
            m.box("HullStripe", (x1 - x0, 0.1, 0.6), ((x0 + x1) / 2, s * 8.03, 3.6))
    # deck house at the stern (Unity +X = Blender -X), bridge wings, windows
    hx = -40.0
    m.box("DeckHouse", (14, 13, 9), (hx, 0, DECK + 4.5), bevel=0.1)                   # 5..14 like the placeholder
    m.box("DeckHouse", (6, 16.5, 0.4), (hx + 4, 0, 13.8))
    for z in (7.4, 10.2, 12.8):
        for s in (1, -1):
            for k in range(5):
                m.box("Window", (1.4, 0.1, 0.9), (hx - 5 + k * 2.6, s * 6.52, z))
        for k in range(5):
            m.box("Window", (0.1, 1.6, 0.9), (hx + 7.02, -5.2 + k * 2.6, z))
    m.box("Window", (0.1, 11.0, 1.1), (hx + 7.03, 0, 12.8))
    m.cyl("Funnel", 1.6, 7.0, (hx - 2, 0, 14.0), r2=1.5, seg=14)                      # 14..21, smoke at 21.3
    m.cyl("FunnelBand", 1.57, 0.9, (hx - 2, 0, 18.6), seg=14)
    m.cyl("Trim", 1.45, 0.3, (hx - 2, 0, 20.9), seg=14)
    m.cyl("Trim", 0.12, 6.0, (hx + 4, 0, 14.0), seg=6)                              # mast
    m.box("Trim", (0.15, 3.0, 0.15), (hx + 4, 0, 18.5))
    # hatches and two deck cranes; a mast at the bow
    for x in (-18, -2, 14):
        m.box("Hatch", (12, 11, 0.6), (x, 0, DECK + 0.3), bevel=0.08)
    for x in (-10, 6):
        m.cyl("Crane", 0.6, 7.0, (x, 4.0, DECK), seg=10)
        m.box("Crane", (1.6, 1.6, 1.4), (x, 4.0, DECK + 7.4), bevel=0.1)
        m.strip("Crane", (x, 4.0, DECK + 7.6), (x + 6.0, -1.0, DECK + 9.4), 0.5, 0.5)
    m.cyl("Trim", 0.15, 9.0, (40, 0, DECK), seg=6)
    for s in (1, -1):                                                                # bulwark and rail along the deck edge
        m.box("Trim", (78, 0.08, 0.08), (-1, s * 7.9, DECK + 1.0))
        m.box("Hull", (80, 0.2, 0.6), (-1, s * 7.95, DECK + 0.3))
    # gangway down to the quay (Unity (-2, 2.6, 467.5) in the level, i.e. local (-42, ~2.6, -10.5))
    gx, gy, _ = K.U(-42, 0, -10.5)
    m.box("Trim", (1.4, 7.0, 0.15), (gx, gy, 2.6), (38, 0, 0))
    for s in (1, -1):
        m.box("Trim", (0.05, 7.0, 0.05), (gx + s * 0.68, gy, 3.5), (38, 0, 0))


def gantry_crane(m):
    """Legs at x +-10 / z +-7 (30 m), cross beams at 30.5, an 80 m boom at 31.5 out over the water (Unity +Z),
    and the cab hanging on an arm west of the legs (Unity -X) with an open front; its floor is at 27.2 m (eye 29)."""
    def u(x, y, z):
        return K.U(x, y, z)
    for x in (-10, 10):
        for z in (-7, 7):
            bx, by, _ = u(x, 0, z)
            m.box("Paint", (1.2, 1.2, 30.0), (bx, by, 15.0))
            m.box("Steel", (2.4, 1.6, 1.0), (bx, by, 0.5))                           # wheel bogie
            for k in (-0.6, 0.6):
                m.cyl("Steel", 0.35, 0.3, (bx + k, by - 0.15, 0.35), (90, 0, 0), seg=10)
    for z in (-7, 7):
        _, by, _ = u(0, 0, z)
        m.box("Paint", (22.0, 1.2, 1.0), (0, by, 30.5))
        m.box("Paint", (20.0, 0.9, 0.9), (0, by, 12.0))
        for s in (1, -1):                                                            # diagonal braces
            m.strip("Paint", (s * 10, by, 12.4), (s * 1.0, by, 29.8), 0.6, 0.6)
    for x in (-10, 10):
        bx, _, _ = u(x, 0, 0)
        m.box("Paint", (1.0, 14.0, 1.0), (bx, 0, 30.5))
        m.box("Paint", (0.8, 14.0, 0.8), (bx, 0, 12.0))
    _, by, _ = u(0, 0, 31)
    m.box("Paint", (2.5, 80.0, 1.2), (0, by, 31.5))                                  # boom, 80 m
    for k in range(16):
        m.box("Steel", (2.6, 0.15, 1.3), (0, by - 39 + k * 5.2, 31.5))
    m.box("Steel", (3.4, 3.0, 1.6), (0, u(0, 0, 51)[1], 30.3))                     # trolley over the hook
    m.box("Paint", (5.0, 6.0, 3.0), (0, u(0, 0, -12)[1], 33.0), bevel=0.1)          # machinery house
    # cab: arm from the west legs, cab hanging below, open on its west side (Unity -X)
    cx, cy, _ = u(-13.5, 0, 0)
    ax0, _, _ = u(-10, 0, 0)
    m.box("Paint", (abs(cx - ax0) + 2.0, 1.0, 0.8), ((cx + ax0) / 2 - 0.5, cy, 30.6))
    m.box("Cab", (3.0, 3.0, 0.1), (cx, cy, 27.15))                                   # floor (top 27.2)
    m.box("Cab", (3.0, 3.0, 0.1), (cx, cy, 30.0))                                    # roof
    m.box("Cab", (0.1, 3.0, 2.8), (cx - 1.5, cy, 28.6))                              # back wall (Unity +X side)
    for s in (1, -1):                                                                # side walls with windows
        m.box("Cab", (3.0, 0.1, 1.0), (cx, cy + s * 1.5, 27.7))
        m.box("Cab", (3.0, 0.1, 0.35), (cx, cy + s * 1.5, 29.78))
        m.box("Glass", (2.9, 0.04, 1.4), (cx, cy + s * 1.5, 28.9))
    m.box("Cab", (0.12, 3.0, 0.3), (cx + 1.5, cy, 27.35))                            # low sill on the open front
    m.box("Cab", (0.12, 0.12, 2.8), (cx + 1.5, cy + 1.45, 28.6))
    m.box("Cab", (0.12, 0.12, 2.8), (cx + 1.5, cy - 1.45, 28.6))
    m.box("Steel", (1.0, 0.8, 0.9), (cx - 0.6, cy + 0.6, 27.65))                     # controls
    m.box("Steel", (0.5, 0.5, 0.5), (cx - 0.2, cy - 0.5, 27.45))                      # seat


def crane_hook(m):
    """The hook on its 14 m cable (WindSway): pivot = the cable top, under the trolley."""
    m.tube("Cable", [(0, 0, 0), (0, 0, -14.0)], 0.03, seg=4, smooth=False)
    m.box("Hook", (0.8, 0.6, 0.6), (0, 0, -14.3), bevel=0.06)
    m.torus("Hook", 0.22, 0.07, (0, 0, -14.9), (90, 0, 0), arc=(-200, 60), seg=10, tseg=5)


def lighthouse(m):
    """28 m white tower with a red band, the gallery floor at 28.4 m (vantage eye 30.1), lamp room and red roof.
    Pivot: LighthouseFoot (the island top is at 0.3)."""
    m.lathe("White", [(0, 0.3), (3.7, 0.3), (3.5, 2.0), (3.2, 28.0), (0, 28.0)], seg=24)
    m.lathe("Red", [(3.43, 16.0), (3.39, 20.0), (3.30, 20.0), (3.34, 16.0)], seg=24)
    m.box("Door", (1.2, 0.3, 2.2), (0, -3.6, 1.4))                                    # door facing Unity +Z
    for k in range(5):
        a = math.radians(40 + k * 70)
        z = 5 + k * 4.5
        r = 3.6 - (z / 28) * 0.4
        m.box("Window", (0.5, 0.2, 0.9), (r * math.sin(a), -r * math.cos(a), z), (0, 0, math.degrees(a)))
    m.cyl("Red", 3.7, 0.4, (0, 0, 27.6), seg=24)                                      # corbel
    m.cyl("Steel", 5.5, 0.12, (0, 0, 28.28), seg=28)                                  # gallery floor (top 28.4)
    for k in range(28):
        a = 2 * math.pi * k / 28
        m.cyl("Steel", 0.04, 1.0, (5.35 * math.cos(a), 5.35 * math.sin(a), 28.4), seg=4)
    m.torus("Steel", 5.35, 0.05, (0, 0, 29.4), seg=28, tseg=4)
    m.torus("Steel", 5.35, 0.03, (0, 0, 28.9), seg=28, tseg=4)
    m.cyl("Red", 2.4, 0.3, (0, 0, 28.4), seg=16)
    m.cyl("Lamp", 2.25, 2.2, (0, 0, 28.7), seg=16, smooth=False)
    for k in range(8):
        a = 2 * math.pi * k / 8
        m.box("Steel", (0.1, 0.1, 2.2), (2.27 * math.cos(a), 2.27 * math.sin(a), 29.8))
    m.lathe("Red", [(0, 30.9), (2.6, 30.9), (2.4, 31.3), (1.5, 31.9), (0.5, 32.3), (0, 32.4)], seg=16)
    m.cyl("Steel", 0.08, 1.2, (0, 0, 32.4), seg=6)
    m.sphere("Steel", 0.15, (0, 0, 33.6), seg=8, rings=5)


def warehouse(m):
    """46 x 10 x 20 m shed (Warehouse West; scale X for the others: 54 x 9, 43 x 11). Doors on the Unity +Z side."""
    L, Hh, D = 46.0, 10.0, 20.0
    m.box("Paint", (L, D, Hh - 1.2), (0, 0, (Hh - 1.2) / 2))
    n = 46
    for s in (1, -1):
        for i in range(n):
            m.box("Paint", (0.18, 0.08, Hh - 1.3), (-L / 2 + 0.5 + i * (L - 1) / (n - 1), s * (D / 2 + 0.02), (Hh - 1.3) / 2))
    ang = math.degrees(math.atan2(1.4, D / 2))
    for s in (1, -1):
        m.box("Roof", (L + 0.8, D / 2 / math.cos(math.radians(ang)) + 0.6, 0.2), (0, s * D / 4, Hh - 1.2 + 0.7), (s * ang, 0, 0))
    for s in (1, -1):                                                                # gables
        m.prism("Paint", [(-D / 2, Hh - 1.2), (D / 2, Hh - 1.2), (0, Hh - 1.2 + 1.4)], 0.3, (s * L / 2, 0, 0), (0, 0, 90))
    m.box("Skylight", (L - 4, 2.0, 0.12), (0, -D / 4, Hh - 1.2 + 0.85), (ang, 0, 0))
    for x in (-11.5, 11.5):                                                          # roller doors and frames
        m.box("Door", (6.0, 0.15, 5.5), (x, -D / 2 - 0.05, 2.75))
        for k in range(10):
            m.box("Trim", (5.9, 0.05, 0.05), (x, -D / 2 - 0.14, 0.4 + k * 0.52))
        m.box("Trim", (6.6, 0.3, 0.4), (x, -D / 2 - 0.1, 5.7))
    m.box("Door", (1.0, 0.1, 2.1), (0, -D / 2 - 0.04, 1.05))
    m.box("Trim", (3.0, 1.2, 0.12), (0, -D / 2 - 0.6, 2.6))                           # little canopy
    m.box("Sign", (10, 0.15, 1.4), (0, -D / 2 - 0.08, 7.3), bevel=0.05)
    for s in (1, -1):
        m.box("Trim", (L + 0.6, 0.25, 0.25), (0, s * (D / 2 + 0.2), Hh - 1.2))         # gutters
        for x in (-L / 2 + 0.3, L / 2 - 0.3):
            m.cyl("Trim", 0.08, Hh - 1.2, (x, s * (D / 2 + 0.2), 0), seg=6)


def office_cabin(m):
    """8 x 3 x 3.5 site office; door on the Unity +Z side (like the placeholder)."""
    m.box("Paint", (8.0, 3.5, 2.8), (0, 0, 1.6), bevel=0.04)
    m.box("Trim", (8.2, 3.7, 0.2), (0, 0, 3.1))
    m.box("Trim", (8.0, 3.5, 0.2), (0, 0, 0.1))
    for k in range(9):
        m.box("Paint", (0.06, 0.04, 2.6), (-3.8 + k * 0.95, -1.77, 1.6))
    m.box("Door", (1.0, 0.06, 2.1), (0, -1.77, 1.15))
    for x in (-2.6, 2.6):
        m.box("Trim", (1.6, 0.08, 1.1), (x, -1.77, 1.85))
        m.box("Glass", (1.4, 0.04, 0.9), (x, -1.8, 1.85))
    m.box("Trim", (1.6, 0.9, 0.2), (0, -2.2, 0.1))                                    # step
    m.box("Steel", (0.8, 0.5, 0.6), (3.0, 1.95, 2.4))                                 # AC unit
    m.box("Sign", (1.8, 0.05, 0.4), (0, -1.79, 2.7))


def bollard(m):
    """0.5 across, 0.6 high mooring bollard."""
    m.lathe("Steel", [(0, 0), (0.3, 0), (0.3, 0.06), (0.22, 0.1), (0.2, 0.45), (0.27, 0.52), (0.28, 0.6), (0, 0.62)], seg=12)
    m.cyl("Paint", 0.205, 0.08, (0, 0, 0.3), seg=12)


def crate(m):
    """1.2 x 0.8 x 1.2 wooden crate (Brandt's)."""
    m.box("Wood", (1.16, 1.16, 0.76), (0, 0, 0.4))
    for s in (1, -1):
        for axis in ("x", "y"):
            for z in (0.06, 0.74):
                if axis == "x":
                    m.box("WoodDark", (1.2, 0.06, 0.12), (0, s * 0.59, z))
                else:
                    m.box("WoodDark", (0.06, 1.2, 0.12), (s * 0.59, 0, z))
            for k in (-1, 1):
                if axis == "x":
                    m.box("WoodDark", (0.12, 0.06, 0.8), (k * 0.54, s * 0.59, 0.4))
                    m.strip("WoodDark", (-0.5, s * 0.6, 0.12), (0.5, s * 0.6, 0.68), 0.1, 0.04) if k > 0 else None
                else:
                    m.box("WoodDark", (0.06, 0.12, 0.8), (s * 0.59, k * 0.54, 0.4))
    m.box("Stencil", (0.4, 0.01, 0.15), (0.0, -0.625, 0.45))


def jetty(m):
    """3 x 14 m wooden jetty out over the water (Unity +Z); deck top at 0 (pivot: the deck's centre), piles to -3 m."""
    for k in range(28):
        m.box("Wood", (3.0, 0.46, 0.12), (0, -6.75 + k * 0.5, -0.06))
    for s in (1, -1):
        m.box("WoodDark", (0.2, 14.0, 0.3), (s * 1.4, 0, -0.27))
        for k in range(5):
            m.cyl("WoodDark", 0.16, 3.6, (s * 1.45, -6.6 + k * 3.3, -3.0), seg=8)
    for y in (-3.0, 3.0):
        m.lathe("Steel", [(0, 0), (0.18, 0), (0.14, 0.3), (0.2, 0.36), (0, 0.4)], (1.2, y, 0), seg=8)
    for s in (1, -1):
        m.tube("Steel", [(s * 0.4, -7.0, 0.0), (s * 0.4, -7.15, -2.5)], 0.03, seg=4)
    for k in range(6):
        m.box("Steel", (0.8, 0.04, 0.04), (0, -7.0 - 0.025 * k, -0.4 - k * 0.4))
    m.tube("Rope", [(1.2, -3.0, 0.2), (1.6, -3.4, -0.3), (2.1, -3.8, -1.0)], 0.03, seg=4)


def breakwater_rock(m):
    """A 10 m piece of rocky breakwater, 6 m wide; top about +0.6, bottom -1.5 (sea at -1.2). Repeat along Unity Z."""
    rnd = random.Random(21)
    for i in range(14):
        x, y = rnd.uniform(-2.4, 2.4), -4.4 + i * 0.68 + rnd.uniform(-0.3, 0.3)
        r = rnd.uniform(1.0, 1.6)
        m.sphere("Rock" if i % 3 else "RockLight", r, (x, y, rnd.uniform(-0.9, -0.3)),
                 (1.0, rnd.uniform(0.8, 1.2), rnd.uniform(0.55, 0.8)), (rnd.uniform(0, 30), rnd.uniform(0, 30), rnd.uniform(0, 90)),
                 ico=1, smooth=False)
    m.box("Rock", (5.6, 10.0, 1.2), (0, 0, -1.0))


PAL = {
    "ShippingContainer": {"Paint": (0.72, 0.28, 0.24), "Trim": (0.30, 0.30, 0.32), "Bars": (0.60, 0.60, 0.62)},
    "CargoShip": {"Hull": (0.26, 0.36, 0.48), "Boot": (0.62, 0.26, 0.22), "HullStripe": (0.86, 0.36, 0.30), "Deck": (0.45, 0.55, 0.48),
                  "DeckHouse": (0.94, 0.92, 0.86), "Window": (0.25, 0.30, 0.36), "Funnel": (0.86, 0.36, 0.30),
                  "FunnelBand": (0.97, 0.93, 0.85), "Trim": (0.30, 0.30, 0.32), "Hatch": (0.55, 0.40, 0.30), "Crane": (0.93, 0.72, 0.22)},
    "GantryCrane": {"Paint": (0.93, 0.72, 0.22), "Steel": (0.36, 0.38, 0.42), "Cab": (0.92, 0.88, 0.78),
                    "Glass": {"rgb": (0.62, 0.78, 0.86), "alpha": 0.35, "rough": 0.1}},
    "CraneHook": {"Cable": (0.20, 0.20, 0.22), "Hook": (0.30, 0.30, 0.32)},
    "Lighthouse": {"White": (0.96, 0.95, 0.92), "Red": (0.86, 0.36, 0.30), "Steel": (0.36, 0.38, 0.42),
                   "Lamp": {"rgb": (0.98, 0.90, 0.60), "emit": 1.5}, "Door": (0.30, 0.42, 0.40), "Window": (0.25, 0.30, 0.36)},
    "Warehouse": {"Paint": (0.55, 0.66, 0.76), "Roof": (0.60, 0.60, 0.60), "Door": (0.75, 0.72, 0.66), "Trim": (0.36, 0.38, 0.42),
                  "Skylight": (0.70, 0.80, 0.86), "Sign": (0.97, 0.93, 0.85)},
    "OfficeCabin": {"Paint": (0.92, 0.88, 0.78), "Trim": (0.36, 0.38, 0.42), "Door": (0.36, 0.38, 0.42),
                    "Glass": (0.45, 0.55, 0.62), "Steel": (0.70, 0.71, 0.72), "Sign": (0.40, 0.60, 0.82)},
    "Bollard": {"Steel": (0.30, 0.32, 0.36), "Paint": (0.95, 0.80, 0.30)},
    "Crate": {"Wood": (0.78, 0.62, 0.42), "WoodDark": (0.62, 0.46, 0.30), "Stencil": (0.30, 0.25, 0.22)},
    "Jetty": {"Wood": (0.60, 0.44, 0.30), "WoodDark": (0.42, 0.31, 0.22), "Steel": (0.30, 0.32, 0.36), "Rope": (0.85, 0.80, 0.66)},
    "BreakwaterRock": {"Rock": (0.55, 0.52, 0.48), "RockLight": (0.66, 0.63, 0.58)},
}
FNS = {"ShippingContainer": container, "CargoShip": cargo_ship, "GantryCrane": gantry_crane, "Lighthouse": lighthouse,
       "Warehouse": warehouse, "OfficeCabin": office_cabin, "Bollard": bollard, "Crate": crate, "Jetty": jetty,
       "BreakwaterRock": breakwater_rock}


def build(name):
    m = K.Model(name if name != "GantryCrane" else "Crane", PAL[name])
    FNS[name](m)
    t = m.tris()
    o = m.build()
    o["tris"] = t
    objs = [o]
    if name == "GantryCrane":   # the hook hangs on its own object (WindSway swings it)
        h = K.Model("Hook", PAL["CraneHook"])
        crane_hook(h)
        t2 = h.tris()
        ho = h.build()
        ho.location, ho["tris"] = K.U(0, 30.9, 51), t2
        objs.append(ho)
    return objs


def save(name):
    K.fresh(name)
    objs = build(name)
    K.save_blend(os.path.join(OUT, name + ".blend"))
    K.export_fbx(objs, os.path.join(OUT, name + ".fbx"))
    print("[TC]", name, "tris", sum(o["tris"] for o in objs), "dims", K.dims_unity(objs), "objects", [o.name for o in objs],
          "mats", sorted({s.material.name for o in objs for s in o.material_slots}))


def place(name, loc, rot_z=0, tag="", colour=None):
    objs = build(name)
    root = K.empty(name + tag + " root", loc, (0, 0, rot_z))
    for o in objs:
        o.parent = root
        for slot in o.material_slots:
            if "_" not in slot.material.name:
                slot.material.name = name + tag + "_" + slot.material.name
    if colour:
        K.material(name + tag + "_Paint", colour)
    return root


def preview(view="preview"):
    sc = K.fresh("Preview")
    place("CargoShip", K.U(40, 0, 478))
    place("GantryCrane", K.U(150, 0, 454))
    place("Lighthouse", K.U(250, 0, 600))
    for i, (x, z) in enumerate(((180, 600), (190, 597), (200, 594))):
        place("BreakwaterRock", K.U(x, 0, z), 70, tag=str(i))
    place("Warehouse", K.U(-20, 0, 371))
    place("OfficeCabin", K.U(30, 0, 400))
    cols = [(0.72, 0.28, 0.24), (0.28, 0.45, 0.65), (0.35, 0.55, 0.40), (0.30, 0.58, 0.60), (0.70, 0.45, 0.25)]
    n = 0
    for c in range(5):
        for lvl in range((2, 1, 3, 2, 1)[c]):
            place("ShippingContainer", K.U(60, lvl * 2.6, 405 + c * 2.6), tag=str(n), colour=cols[n % 5]); n += 1
    for i, x in enumerate((0, 15, 45, 60, 75, 90)):
        place("Bollard", K.U(x, 0, 463.5), tag=str(i))
    place("Crate", K.U(29, 0, 437))
    place("Crate", K.U(31.4, 0, 437.2), 8, tag="2")
    place("Jetty", K.U(-10, 0, 472))
    g = K.Model("Ground", {"Ground": (0.72, 0.70, 0.66), "Sea": (0.33, 0.52, 0.66)})
    g.box("Ground", (260, 120, 1.5), (K.U(80, 0, 405)[0], K.U(80, 0, 405)[1], -0.75))
    g.box("Sea", (700, 500, 0.02), (K.U(80, 0, 700)[0], K.U(80, 0, 700)[1], -1.2))
    g.build()
    views = {"preview": (K.U(-60, 60, 330), K.U(110, 8, 500), 50), "close": (K.U(10, 8, 420), K.U(45, 3, 450), 50)}
    eye, target, lens = views[view]
    K.preview_setup(sc, eye=eye, target=target, lens_angle=lens, size=(800, 450), sun_dir=(0.5, 0.6, -0.55))
    K.render(os.path.join(OUT, "Preview.png") if view == "preview" else os.path.join(os.environ.get("TC_SCRATCH", OUT), view + ".png"))


if __name__ == "__main__":
    want = K.args()
    for n in FNS:
        if not want or n in want:
            save(n)
    for v in ("preview", "close"):
        if (not want and v == "preview") or v in want:
            preview(v)
