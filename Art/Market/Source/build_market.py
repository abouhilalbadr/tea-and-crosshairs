"""Tea & Crosshairs - Batch 4, Market Square (Level2Builder, WindPropsBuilder).

Headless:  blender -b --factory-startup --python Art/Market/Source/build_market.py -- [names... preview]

Front = Blender -Y (Unity +Z). Pivot at the base centre unless noted (then it is the placeholder's root).
"""
import bpy, math, os, sys, random
from mathutils import Vector, Matrix, Euler

sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), "_Source"))
import tc_kit as K

OUT = os.path.join(K.ART, "Market")


def market_stall(m):
    """Counter 3.2 x 1 x 1.4, four posts 2.5 m, striped canopy (3.6 x 2.2) leaning out over the front (+Z)."""
    m.box("Wood", (3.2, 1.4, 0.08), (0, 0, 0.96), bevel=0.02)                       # counter top (1.0 m)
    m.box("WoodDark", (3.1, 1.3, 0.92), (0, 0, 0.46))
    for k in range(6):                                                               # plank lines on the front
        m.box("Wood", (0.02, 0.02, 0.86), (-1.3 + k * 0.52, -0.66, 0.46))
    m.box("Wood", (3.15, 0.04, 0.1), (0, -0.66, 0.85))
    for x in (-1.5, 1.5):
        for y in (-0.6, 0.6):
            m.box("Wood", (0.08, 0.08, 2.62), (x, y, 1.31))
    # canopy: a shallow ridge, stripes in Canopy / CanopyStripe, scalloped valance at the front
    cy = -0.2
    n = 8
    for i in range(n):
        x = -1.8 + (i + 0.5) * 3.6 / n
        mat = "Canopy" if i % 2 == 0 else "CanopyStripe"
        m.box(mat, (3.6 / n, 1.2, 0.04), (x, cy - 0.55, 2.55), (-10, 0, 0))
        m.box(mat, (3.6 / n, 1.2, 0.04), (x, cy + 0.55, 2.55), (10, 0, 0))
        m.cyl(mat, 3.6 / n / 2, 0.03, (x, cy - 1.12, 2.35), (90, 0, 0), seg=8, smooth=False)
        m.box(mat, (3.6 / n, 0.03, 0.12), (x, cy - 1.12, 2.43))
    m.box("Wood", (3.7, 0.06, 0.06), (0, cy, 2.66))
    for s in (1, -1):                                                                # lantern hooks
        m.tube("Wood", [(s * 1.2, -0.6, 2.5), (s * 1.2, -1.2, 2.5)], 0.015, seg=4)
    for i, (x, c) in enumerate(((-1.0, "Crate"), (0.1, "Crate"))):                  # crates under the counter at the back
        m.box(c, (0.6, 0.4, 0.3), (x, 0.9, 0.15), bevel=0.01)


def fruit_crates(m):
    """Three crates of oranges, apples and pears on the fruit stall's counter; pivot = the stall root."""
    rnd = random.Random(3)
    for i, fruit in enumerate(("Orange", "Apple", "Pear")):
        x, y, _ = K.U(-1.0 + i, 0, 0.2)
        m.box("Crate", (0.8, 0.6, 0.04), (x, y, 1.02))
        for sy in (1, -1):
            m.box("Crate", (0.8, 0.03, 0.22), (x, y + sy * 0.285, 1.11))
        for sx in (1, -1):
            m.box("Crate", (0.03, 0.6, 0.22), (x + sx * 0.385, y, 1.11))
        for k in range(12):
            fx, fy = (k % 4 - 1.5) * 0.17 + rnd.uniform(-0.03, 0.03), (k // 4 - 1) * 0.16 + rnd.uniform(-0.03, 0.03)
            m.sphere(fruit, 0.065 if fruit != "Pear" else 0.058, (x + fx, y + fy, 1.2 + rnd.uniform(0, 0.04)),
                     (1, 1, 1.25 if fruit == "Pear" else 1), seg=6, rings=4)
        m.box("Sign", (0.2, 0.01, 0.12), (x, y - 0.31, 1.18), (10, 0, 0))


def fountain(m):
    """Basin 8 m across, 0.9 m high, water at 0.86, a column with a bowl at 1.95 m (Level2Builder)."""
    prof = [(3.55, 0.0), (4.0, 0.0), (4.05, 0.08), (4.0, 0.15), (3.95, 0.75), (4.05, 0.8), (4.05, 0.92), (3.75, 0.92), (3.7, 0.3), (0, 0.3)]
    m.lathe("Stone", [(0, 0.0)] + prof[:-1] + [(0, 0.3)], seg=32)
    m.cyl("Water", 3.72, 0.02, (0, 0, 0.84), seg=32, smooth=False)
    m.lathe("Stone", [(0, 0.3), (0.5, 0.3), (0.5, 0.45), (0.35, 0.55), (0.35, 1.7), (0.45, 1.78), (0.25, 1.85), (0, 1.85)], seg=14)
    m.lathe("Stone", [(0, 1.82), (0.3, 1.82), (0.85, 1.9), (1.0, 2.04), (1.0, 2.08), (0.9, 2.08), (0, 2.0)], seg=24)
    m.cyl("Water", 0.92, 0.02, (0, 0, 2.03), seg=24, smooth=False)
    m.lathe("Stone", [(0, 2.0), (0.12, 2.0), (0.1, 2.3), (0.15, 2.4), (0.0, 2.55)], seg=10)
    for a in range(0, 360, 45):                                                     # little streams falling from the bowl
        d = Vector((math.cos(math.radians(a)), math.sin(math.radians(a)), 0))
        p0 = d * 1.0 + Vector((0, 0, 2.05))
        m.tube("Spray", [tuple(p0), tuple(d * 1.25 + Vector((0, 0, 1.6))), tuple(d * 1.4 + Vector((0, 0, 0.86)))], 0.03, seg=4)


def clock_tower(m):
    """8 x 24 x 8 stone tower; the open top where the player stands is at 24.0 m (eye 25.7). Clock faces +Z at 20 m."""
    m.box("Stone", (8, 8, 24), (0, 0, 12))
    m.box("StoneTrim", (8.6, 8.6, 1.2), (0, 0, 0.6), bevel=0.05)
    for z in (8.0, 16.0):
        m.box("StoneTrim", (8.3, 8.3, 0.3), (0, 0, z))
    for sx in (1, -1):
        for sy in (1, -1):
            m.box("StoneTrim", (0.7, 0.7, 23.0), (sx * 3.75, sy * 3.75, 12.0))
    for face in range(4):                                                           # tall windows, two rows
        r = Euler((0, 0, math.radians(face * 90))).to_matrix().to_4x4()
        for z in (5.0, 12.0):
            m.box("Window", (0.9, 0.1, 2.4), (0, -4.0, z), parent=r)
            m.cyl("Window", 0.45, 0.1, (0, -3.95, z + 1.2), (90, 0, 0), seg=10, parent=r)
        m.cyl("ClockFace", 1.5, 0.12, (0, -4.0, 20.0), (90, 0, 0), seg=24, parent=r)
        m.torus("StoneTrim", 1.55, 0.1, (0, -4.08, 20.0), (90, 0, 0), seg=24, tseg=5, parent=r)
        for k in range(12):
            a = math.radians(k * 30)
            m.box("ClockHands", (0.08, 0.03, 0.22), (1.25 * math.sin(a), -4.13, 20.0 + 1.25 * math.cos(a)), (0, -k * 30, 0), parent=r)
        m.box("ClockHands", (0.1, 0.04, 1.0), (0.2, -4.15, 20.35), (0, -40, 0), parent=r)      # ten past ten
        m.box("ClockHands", (0.08, 0.04, 1.3), (-0.4, -4.17, 20.45), (0, 60, 0), parent=r)
    m.box("StoneTrim", (8.6, 8.6, 0.4), (0, 0, 23.0))                                # cornice
    m.box("Floor", (7.6, 7.6, 0.1), (0, 0, 23.95))                                   # where you stand
    for face in range(4):                                                           # parapet with merlons
        r = Euler((0, 0, math.radians(face * 90))).to_matrix().to_4x4()
        m.box("Stone", (8.4, 0.4, 0.9), (0, -4.0, 24.45), parent=r)
        for k in range(5):
            m.box("Stone", (0.8, 0.44, 0.4), (-3.2 + k * 1.6, -4.0, 25.1), parent=r)
        m.box("StoneTrim", (8.5, 0.5, 0.08), (0, -4.0, 24.92), parent=r)
    m.box("Roof", (1.6, 1.6, 0.3), (2.6, 2.6, 24.15))                                # hatch to the stairs


def parking_garage(m):
    """30 x 12 x 40 m, four open decks; the roof (12 m) has a 1 m parapet. Vantage: eye 13.7 at local (-10, 18) Unity."""
    Wd, D = 30.0, 40.0
    for lvl in range(5):
        z = lvl * 3.0
        th = 0.35 if lvl else 0.15
        m.box("Concrete", (Wd, D, th), (0, 0, z - th / 2))                           # deck top exactly at 3 m steps
        if lvl:
            hp = 0.9 if lvl < 4 else 1.0
            for s in (1, -1):
                m.box("ConcreteDark", (Wd + 0.1, 0.25, hp), (0, s * (D / 2 - 0.1), z + hp / 2))
                m.box("ConcreteDark", (0.25, D, hp), (s * (Wd / 2 - 0.1), 0, z + hp / 2))
            if lvl < 4:
                m.box("Railing", (Wd, 0.06, 0.06), (0, -D / 2 + 0.1, z + 1.2))
                m.box("Railing", (0.06, D, 0.06), (Wd / 2 - 0.1, 0, z + 1.2))
        for k in range(6):                                                           # parking lines
            m.box("Paint", (0.12, 5.0, 0.01), (-10 + k * 2.6, -12, z + 0.005))
            m.box("Paint", (0.12, 5.0, 0.01), (-10 + k * 2.6, 12, z + 0.005))
    for x in (-14.6, -7.3, 0.0, 7.3, 14.6):
        for y in (-19.6, -9.8, 0.0, 9.8, 19.6):
            m.box("ConcreteDark", (0.5, 0.5, 12.0), (x, y, 6.0))
    for lvl in range(4):                                                             # ramps (inside, along one side)
        z = lvl * 3.0
        m.box("Concrete", (5.0, 14.0, 0.3), (10.5, 2.0 * (1 if lvl % 2 else -1), z + 1.6), (math.degrees(math.atan2(3, 14)) * (1 if lvl % 2 else -1), 0, 0))
    m.box("ConcreteDark", (4.0, 4.0, 14.5), (-13.0, 18.0, 7.25))                    # stair tower
    m.box("Sign", (3.5, 0.2, 3.5), (-13.0, 15.95, 11.5))
    m.box("SignLetter", (0.5, 0.1, 2.4), (-13.6, 15.85, 11.5))
    m.box("SignLetter", (1.2, 0.1, 0.5), (-13.15, 15.85, 12.45))
    m.box("SignLetter", (1.2, 0.1, 0.5), (-13.15, 15.85, 11.45))
    m.box("SignLetter", (0.45, 0.1, 1.0), (-12.55, 15.85, 11.95))


def metro_entrance(m):
    """Low walls round a stairwell going down 3 m, a sign on posts. Pivot = the metro spot (where people vanish).
    The ground needs a 2.6 x 4 m hole between the walls for the stairs to show."""
    for x in (2.5, -2.5):
        bx = K.U(x, 0, 0)[0]
        m.box("Concrete", (0.3, 4.3, 1.0), (bx, 0, 0.5), bevel=0.02)
        m.box("Trim", (0.4, 4.4, 0.08), (bx, 0, 1.04))
    by = K.U(0, 0, 2.0)[1]
    m.box("Concrete", (5.3, 0.3, 1.0), (0, by, 0.5), bevel=0.02)
    m.box("Trim", (5.4, 0.4, 0.08), (0, by, 1.04))
    for k in range(12):                                                              # steps down towards +Z (Unity)
        z = -0.25 * (k + 1)
        y = 1.6 - k * 0.3
        m.box("Step", (4.6, 0.3, 0.25), (0, y, z + 0.125))
    m.box("Shadow", (4.6, 1.5, 0.05), (0, -2.15, -3.0))
    for x in (2.25, -2.25):
        m.box("Concrete", (0.2, 4.3, 3.2), (x, -0.1, -1.6))
    for x in (0.75, -0.75):                                                           # sign on two posts over the back wall
        m.cyl("Trim", 0.05, 2.9, (x, by, 0), seg=6)
    m.box("Sign", (1.6, 0.15, 0.6), (0, by, 2.6), bevel=0.03)
    for (x0, z0), (x1, z1) in (((-0.35, 2.4), (-0.35, 2.8)), ((-0.35, 2.8), (0, 2.6)), ((0, 2.6), (0.35, 2.8)), ((0.35, 2.8), (0.35, 2.4))):
        m.strip("SignLetter", (x0, by - 0.09, z0), (x1, by - 0.09, z1), 0.07, 0.03)
    m.tube("Trim", [(1.9, 1.6, 0.9), (1.9, -0.4, -1.4), (1.9, -2.0, -2.4)], 0.03, seg=5)   # handrail


def lantern(m):
    """Hanging lantern (WindSway): pivot = the hook; 0.5 m string, lantern 0.22 x 0.3 centred 0.65 below."""
    m.tube("Metal", [(0, 0, 0), (0, 0, -0.5)], 0.008, seg=4)
    m.cyl("Metal", 0.06, 0.04, (0, 0, -0.52), r2=0.03, seg=8)
    m.lathe("LanternGlass", [(0, -0.8), (0.07, -0.8), (0.11, -0.72), (0.12, -0.65), (0.11, -0.58), (0.07, -0.5), (0, -0.5)], seg=10)
    for z in (-0.5, -0.8):
        m.torus("Metal", 0.075, 0.008, (0, 0, z), seg=10, tseg=4)
    m.cyl("Metal", 0.02, 0.04, (0, 0, -0.84), seg=6)


def soup_pot(m):
    """Pot 0.5 across, 0.36 tall, on the soup stall's counter (Level 2: centre at 1.18 -> pivot at 1.0)."""
    m.lathe("Pot", [(0, 0), (0.22, 0), (0.25, 0.02), (0.25, 0.34), (0.26, 0.36), (0.235, 0.36), (0.235, 0.03), (0, 0.03)], seg=18)
    m.cyl("Soup", 0.234, 0.01, (0, 0, 0.3), seg=18)
    for s in (1, -1):
        m.torus("Pot", 0.05, 0.012, (s * 0.27, 0, 0.3), (90, 0, 90), arc=(-90, 90), seg=8, tseg=4)
    m.cyl("Pot", 0.24, 0.025, (0.06, 0.06, 0.37), (8, -10, 0), seg=18)              # lid, pushed aside
    m.sphere("Ladle", 0.025, (0.06, 0.06, 0.41), seg=8, rings=5)
    m.tube("Ladle", [(-0.12, -0.05, 0.28), (-0.2, -0.1, 0.65)], 0.012, seg=5)
    m.sphere("Ladle", 0.05, (-0.12, -0.05, 0.27), (1, 1, 0.5), seg=8, rings=5)
    for k in range(5):
        m.sphere("Veg", 0.03, (-0.1 + k * 0.05, 0.05 - (k % 2) * 0.1, 0.305), (1, 1, 0.5), seg=6, rings=4)


def flag_pole(height):
    """Pole with a Cloth object hinged at the pole top (WindFlag turns the Cloth around its pivot)."""
    def pole(m):
        m.cyl("Pole", 0.12, 0.25, seg=10, bevel=0.03)
        m.cyl("Pole", 0.045, height - 0.25, (0, 0, 0.25), r2=0.03, seg=8)
        m.sphere("Finial", 0.07, (0, 0, height + 0.05), seg=10, rings=6)
        m.cyl("Pole", 0.04, 0.06, (0, 0, height - 0.08), seg=8)

    def cloth(m):
        L, Hc = 1.4, 0.84
        nx, nz = 6, 3
        import bmesh
        bm = m.bm
        grid = [[bm.verts.new((-L * i / nx, 0.06 * math.sin(i / nx * math.pi * 1.5), -Hc * j / nz)) for j in range(nz + 1)] for i in range(nx + 1)]
        faces = []
        for i in range(nx):
            for j in range(nz):
                faces.append(bm.faces.new((grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1])))
        thick = bmesh.ops.solidify(bm, geom=faces, thickness=0.02)
        allf = list({f for v in bm.verts for f in v.link_faces})
        bmesh.ops.recalc_face_normals(bm, faces=allf)
        m._done(allf, "Cloth", True)
    return pole, cloth


PAL = {
    "MarketStall": {"Wood": (0.66, 0.47, 0.33), "WoodDark": (0.55, 0.38, 0.27), "Canopy": (0.86, 0.36, 0.32),
                    "CanopyStripe": (0.97, 0.93, 0.85), "Crate": (0.78, 0.62, 0.42)},
    "FruitCrates": {"Crate": (0.78, 0.62, 0.42), "Orange": (0.98, 0.58, 0.15), "Apple": (0.80, 0.20, 0.18),
                    "Pear": (0.68, 0.80, 0.30), "Sign": (0.97, 0.95, 0.90)},
    "Fountain": {"Stone": (0.86, 0.82, 0.74), "Water": {"rgb": (0.45, 0.66, 0.78), "rough": 0.1},
                 "Spray": {"rgb": (0.78, 0.88, 0.94), "alpha": 0.6, "rough": 0.1}},
    "ClockTower": {"Stone": (0.86, 0.78, 0.64), "StoneTrim": (0.95, 0.90, 0.80), "Window": (0.36, 0.33, 0.36),
                   "ClockFace": (0.98, 0.96, 0.90), "ClockHands": (0.20, 0.20, 0.22), "Floor": (0.66, 0.60, 0.54),
                   "Roof": (0.72, 0.42, 0.29)},
    "ParkingGarage": {"Concrete": (0.80, 0.78, 0.74), "ConcreteDark": (0.68, 0.66, 0.62), "Railing": (0.40, 0.45, 0.50),
                      "Paint": (0.97, 0.90, 0.55), "Sign": (0.30, 0.45, 0.72), "SignLetter": (0.97, 0.96, 0.92)},
    "MetroEntrance": {"Concrete": (0.80, 0.78, 0.74), "Trim": (0.36, 0.38, 0.42), "Step": (0.70, 0.68, 0.64),
                      "Shadow": (0.10, 0.10, 0.12), "Sign": (0.25, 0.40, 0.70), "SignLetter": (0.97, 0.96, 0.92)},
    "Lantern": {"Metal": (0.30, 0.28, 0.27), "LanternGlass": {"rgb": (0.98, 0.84, 0.45), "emit": 1.5}},
    "SoupPot": {"Pot": (0.30, 0.30, 0.32), "Soup": (0.90, 0.62, 0.30), "Ladle": (0.66, 0.47, 0.33), "Veg": (0.55, 0.70, 0.40)},
    "FlagPole": {"Pole": (0.55, 0.52, 0.48), "Finial": (0.89, 0.63, 0.31), "Cloth": (0.40, 0.60, 0.82)},
}
SINGLE = {"MarketStall": market_stall, "FruitCrates": fruit_crates, "Fountain": fountain, "ClockTower": clock_tower,
          "ParkingGarage": parking_garage, "MetroEntrance": metro_entrance, "Lantern": lantern, "SoupPot": soup_pot}
FLAGS = {"FlagPole": 9.0, "FlagPoleShort": 4.0}


def build(name):
    """Returns the objects of an item (the flag poles are two objects: Pole and Cloth)."""
    if name in FLAGS:
        h = FLAGS[name]
        pole_fn, cloth_fn = flag_pole(h)
        objs = []
        for oname, fn, loc in (("Pole", pole_fn, (0, 0, 0)), ("Cloth", cloth_fn, (0, 0, h - 0.05))):
            m = K.Model(oname, PAL["FlagPole"])
            fn(m)
            t = m.tris()
            o = m.build()
            o.location, o["tris"] = loc, t
            objs.append(o)
        return objs
    m = K.Model(name, PAL[name])
    SINGLE[name](m)
    t = m.tris()
    o = m.build()
    o["tris"] = t
    return [o]


NAMES = list(SINGLE) + list(FLAGS)


def save(name):
    K.fresh(name)
    objs = build(name)
    K.save_blend(os.path.join(OUT, name + ".blend"))
    K.export_fbx(objs, os.path.join(OUT, name + ".fbx"))
    print("[TC]", name, "tris", sum(o["tris"] for o in objs), "dims", K.dims_unity(objs), "objects", [o.name for o in objs],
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
    canopies = [(0.86, 0.36, 0.32), (0.95, 0.62, 0.25), (0.40, 0.60, 0.82), (0.96, 0.92, 0.80), (0.86, 0.36, 0.32)]
    for i, x in enumerate((-12, -8, -4, 0, 4)):
        place("MarketStall", (x, 0, 0), tag=str(i))
        mat = bpy.data.materials.get(f"MarketStall{i}_Canopy")
        if mat:
            K.material(mat.name, canopies[i])
        place("Lantern", (x - 1.2, -1.2, 2.45), tag=str(i))
    place("FruitCrates", (-8, 0, 0))
    place("SoupPot", (0 - 0.6, 0, 1.0))
    place("Fountain", (-4, -12, 0))
    place("MetroEntrance", (10, -12, 0))
    place("FlagPole", (-14, -18, 0))
    place("FlagPoleShort", (14, -16, 0), tag="s")
    place("ClockTower", (-24, 10, 0))
    place("ParkingGarage", (36, 22, 0))
    g = K.Model("Ground", {"Ground": (0.82, 0.76, 0.66)})
    g.box("Ground", (140, 120, 0.02), (6, 0, -0.01))
    g.build()
    views = {"preview": ((24, -52, 26), (2, 0, 6), 46), "close": ((6, -26, 6), (-4, -6, 1.5), 42)}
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
