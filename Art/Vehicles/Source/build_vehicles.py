"""Tea & Crosshairs - Batch 2, Vehicles: Sedan, SUV, Taxi (VehicleBuilder), SpeedBoat (Level3Builder), Helicopter.

Headless:  blender -b --factory-startup --python Art/Vehicles/Source/build_vehicles.py -- [Sedan SUV ... preview]

Each vehicle is a few objects so the game can find them by name: Body, the glass panes (Glass material),
the tyres (pivot at the wheel centre, so they can spin), and empties for seats and doors. Front = Blender -Y
(Unity +Z); the car's left = Blender +X (Unity -X). Car positions follow VehicleBuilder exactly.
"""
import bpy, math, os, sys
from mathutils import Vector, Matrix, Euler

sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), "_Source"))
import tc_kit as K

OUT = os.path.join(K.ART, "Vehicles")

BASE = {
    "Trim": (0.18, 0.18, 0.20), "Glass": {"rgb": (0.55, 0.68, 0.78), "alpha": 0.35, "rough": 0.1},
    "Lights": {"rgb": (1.0, 0.95, 0.80), "emit": 1.0}, "TailLights": {"rgb": (0.85, 0.22, 0.18), "emit": 0.6},
    "Tyre": (0.13, 0.13, 0.14), "Rim": {"rgb": (0.78, 0.78, 0.80), "metal": 0.5, "rough": 0.4},
    "Plate": (0.95, 0.93, 0.86), "Interior": (0.33, 0.29, 0.28),
}
PAINT = {"Sedan": (0.72, 0.24, 0.22), "SUV": (0.20, 0.22, 0.27), "Taxi": (0.98, 0.80, 0.25)}
SILL = 1.15


def part(name, pal, fn, loc=(0, 0, 0)):
    m = K.Model(name, pal)
    fn(m)
    tris = m.tris()
    obj = m.build()
    obj.location = loc
    obj["tris"] = tris
    return obj


def pane(m, p_bottom, p_top, width):
    """A flat pane between a bottom and a top edge centre (y, z), across `width` in X."""
    (yb, zb), (yt, zt) = p_bottom, p_top
    ang = math.degrees(math.atan2(yt - yb, zt - zb))
    m.box("Glass", (width, 0.03, math.hypot(yt - yb, zt - zb)), (0, (yb + yt) / 2, (zb + zt) / 2), (-ang, 0, 0))


# ---------------------------------------------------------------- cars

def car(kind):
    suv = kind == "SUV"
    roof = 2.0 if suv else 1.6
    pal = dict(BASE, Paint=PAINT[kind])
    if kind == "Taxi":
        pal.update(TaxiSign={"rgb": (1.0, 0.93, 0.70), "emit": 0.8}, Checker=(0.15, 0.15, 0.16))
    a_bot, a_top = ((-1.18, SILL), (-0.95, roof - 0.04)) if suv else ((-1.17, SILL), (-0.98, roof - 0.03))
    c_bot, c_top = ((1.5, SILL), (1.45, roof - 0.04)) if suv else ((1.56, SILL), (1.42, roof - 0.03))

    def body(m):
        prof = [(-2.2, 0.25), (-2.3, 0.36), (-2.32, 0.72), (-2.24, 0.96), (-1.95, 1.05), (-1.2, SILL), (1.6, SILL),
                (2.18, 1.09), (2.3, 0.96), (2.32, 0.62), (2.26, 0.32), (2.15, 0.25)]
        if suv:
            prof = [(-2.2, 0.28), (-2.31, 0.4), (-2.32, 0.8), (-2.26, 1.04), (-1.95, 1.1), (-1.25, SILL), (1.95, SILL),
                    (2.28, 1.12), (2.32, 0.9), (2.32, 0.5), (2.24, 0.3), (2.12, 0.28)]
        m.prism("Paint", prof, 1.96, rot=(0, 0, 90), bevel=0.05)
        for x in (0.982, -0.982):
            for y in (-1.45, 1.45):
                arch = [(y + 0.47 * math.cos(math.radians(a)), 0.38 + 0.47 * math.sin(math.radians(a))) for a in range(0, 181, 20)]
                m.prism("Trim", arch, 0.025, (x, 0, 0), (0, 0, 90))
        for s in (1, -1):
            m.box("Lights", (0.32, 0.04, 0.15), (s * 0.68, -2.31, 0.86), bevel=0.02)
            m.box("TailLights", (0.3, 0.04, 0.13), (s * 0.72, 2.315, 0.88), bevel=0.02)
            m.box("Paint", (0.07, 0.12, 0.09), (s * 1.06, -1.0, 1.24), bevel=0.02)  # mirror
            m.box("Trim", (0.1, 0.04, 0.03), (s * 1.0, -1.0, 1.2))
            for y in (-1.07, 0.2, 1.32) if not suv else (-1.1, 0.2, 1.4):
                m.box("Trim", (0.008, 0.014, 0.74), (s * 0.981, y, 0.74))
            for y in (-0.45, 0.78):
                m.box("Trim", (0.012, 0.13, 0.03), (s * 0.985, y, 0.98), bevel=0.004)
        m.box("Trim", (0.8, 0.04, 0.17), (0, -2.316, 0.68), bevel=0.01)
        for y in (-2.29, 2.29):
            m.box("Trim", (2.0, 0.16, 0.18), (0, y, 0.42), bevel=0.05)
            m.box("Plate", (0.42, 0.02, 0.12), (0, y * 1.033, 0.44))
        # cabin: roof and pillars round the glass
        m.box("Paint", (1.84, 2.6 if not suv else 2.66, 0.1), (0, 0.2 if not suv else 0.24, roof), bevel=0.035)
        for s in (1, -1):
            m.strip("Trim", (s * 0.89, a_bot[0], a_bot[1]), (s * 0.87, a_top[0], a_top[1]), 0.08, 0.08)
            m.strip("Trim", (s * 0.89, c_bot[0], c_bot[1]), (s * 0.87, c_top[0], c_top[1]), 0.08, 0.08)
            m.strip("Trim", (s * 0.91, 0.2, SILL), (s * 0.9, 0.2, roof - 0.04), 0.07, 0.06)
        # what you see through the glass
        for s in (1, -1):
            m.box("Interior", (0.5, 0.13, 0.22), (s * 0.45, -0.2, SILL + 0.11), bevel=0.03)
            m.box("Interior", (0.26, 0.09, 0.13), (s * 0.45, -0.19, SILL + 0.32), bevel=0.03)
        m.box("Interior", (1.56, 0.13, 0.24), (0, 0.98, SILL + 0.12), bevel=0.03)
        m.box("Interior", (1.76, 0.36, 0.1), (0, -0.98, SILL + 0.05), bevel=0.02)
        m.torus("Interior", 0.16, 0.018, (0.45, -0.74, SILL + 0.17), (-62, 0, 0), seg=12, tseg=5)
        if suv:
            for s in (1, -1):
                m.tube("Trim", [(s * 0.75, -0.95, roof + 0.05), (s * 0.75, -0.9, roof + 0.12), (s * 0.75, 1.4, roof + 0.12),
                                (s * 0.75, 1.45, roof + 0.05)], 0.025, seg=6)
            m.cyl("Tyre", 0.33, 0.2, (0, 2.32, 0.86), (-90, 0, 0), seg=14, bevel=0.03)
            m.cyl("Paint", 0.2, 0.21, (0, 2.32, 0.86), (-90, 0, 0), seg=10)
        if kind == "Taxi":
            m.box("Trim", (0.6, 0.26, 0.04), (0, 0.2, roof + 0.07))
            m.box("TaxiSign", (0.54, 0.22, 0.16), (0, 0.2, roof + 0.17), bevel=0.03)
            for s in (1, -1):
                for i in range(22):
                    y = -1.47 + i * 0.14
                    for row, z in enumerate((0.97, 0.83)):
                        if (i + row) % 2 == 0:
                            m.box("Checker", (0.01, 0.14, 0.14), (s * 0.983, y, z))

    objs = [part("Body", pal, body)]
    for name, s in (("Window Left", 1), ("Window Right", -1)):
        pts = [(a_bot[0] + 0.05, SILL), (c_bot[0] - 0.05, SILL), (c_top[0] - 0.04, roof - 0.04), (a_top[0] + 0.04, roof - 0.04)]
        objs.append(part(name, pal, lambda m, pts=pts, s=s: m.prism("Glass", pts, 0.03, (s * 0.915, 0, 0), (0, 0, 90))))
    objs.append(part("Windscreen", pal, lambda m: pane(m, (a_bot[0] + 0.02, SILL), (a_top[0] + 0.02, roof - 0.04), 1.74)))
    objs.append(part("Rear Window", pal, lambda m: pane(m, (c_bot[0] - 0.02, SILL), (c_top[0] - 0.02, roof - 0.04), 1.74)))
    objs += tyres(pal, 0.95, 1.45, 0.38)
    seat_y = SILL + 0.3 - 1.62
    for name, u in (("Seat Driver", (-0.45, seat_y, 0.45)), ("Seat Front Right", (0.45, seat_y, 0.45)),
                    ("Seat Rear Left", (-0.45, seat_y, -0.7)), ("Seat Rear Right", (0.45, seat_y, -0.7))):
        objs.append(K.empty(name, K.U(*u), size=0.3))
    objs.append(K.empty("Door Left", K.U(-1.7, 0, -0.7), (0, 0, -90), size=0.4))
    objs.append(K.empty("Door Right", K.U(1.7, 0, -0.7), (0, 0, 90), size=0.4))
    return objs


def tyres(pal, x, y, r, width=0.26):
    out = []
    for name, sx, sy in (("Tyre FL", 1, -1), ("Tyre FR", -1, -1), ("Tyre RL", 1, 1), ("Tyre RR", -1, 1)):
        def wheel(m):
            m.cyl("Tyre", r, width, (-width / 2, 0, 0), (0, 90, 0), seg=16, bevel=0.05)
            m.cyl("Rim", r * 0.55, width + 0.01, (-width / 2 - 0.005, 0, 0), (0, 90, 0), seg=10)
            m.cyl("Trim", r * 0.16, width + 0.03, (-width / 2 - 0.015, 0, 0), (0, 90, 0), seg=8)
        out.append(part(name, pal, wheel, (sx * x, sy * y, r)))
    return out


# ---------------------------------------------------------------- speedboat (Level3Builder: hull 2.4 x 0.8 x 7)

def speedboat():
    pal = dict(BASE, Paint=(0.96, 0.95, 0.92), Stripe=(0.86, 0.36, 0.30), Deck=(0.72, 0.52, 0.34),
               Upholstery=(0.95, 0.90, 0.80), Engine=(0.36, 0.38, 0.42), Rail={"rgb": (0.80, 0.81, 0.83), "metal": 0.6, "rough": 0.3})

    def width(y):  # half-width along the hull (stern at +3.5, bow tip at -3.7)
        return 1.2 if y >= -0.8 else 1.2 * math.sqrt(max(0.0, 1 - ((-0.8 - y) / 2.9) ** 2))

    def hull(m):
        import bmesh
        bm = m.bm
        ys = [3.5, 2.0, 0.5, -0.8, -1.6, -2.3, -2.9, -3.35, -3.7]
        secs = []
        for y in ys:
            w = width(y)
            rise = max(0.0, (-0.8 - y) / 2.9) ** 1.6
            keel, chine = -0.45 + 0.6 * rise, -0.15 + 0.35 * rise
            if w < 1e-3:
                secs.append([bm.verts.new((0, y, 0.42))])
                continue
            pts = [(-w, 0.4), (-w * 0.99, 0.18), (-w * 0.93, chine), (0, keel), (w * 0.93, chine), (w * 0.99, 0.18), (w, 0.4)]
            secs.append([bm.verts.new((x, y, z)) for x, z in pts])
        faces = {"Stripe": [], "Paint": [], "Deck": []}
        zones = ["Stripe", "Paint", "Paint", "Paint", "Paint", "Stripe"]
        for A, C in zip(secs, secs[1:]):
            for i in range(6):
                if len(C) == 1:
                    faces[zones[i]].append(bm.faces.new((A[i], A[i + 1], C[0])))
                else:
                    faces[zones[i]].append(bm.faces.new((A[i], A[i + 1], C[i + 1], C[i])))
        faces["Paint"].append(bm.faces.new(secs[0]))  # transom
        deck = [s[0] for s in secs[:-1]] + [secs[-1][0]] + [s[-1] for s in reversed(secs[:-1])]
        faces["Deck"].append(bm.faces.new(deck))
        allf = [f for v in faces.values() for f in v]
        bmesh.ops.recalc_face_normals(bm, faces=allf)
        for k, v in faces.items():
            m._done(v, k, False)
        # on deck
        m.box("Paint", (0.75, 0.55, 0.62), (-0.45, -0.25, 0.71), bevel=0.06)          # helm console
        m.torus("Trim", 0.14, 0.015, (-0.45, -0.1, 1.06), (-50, 0, 0), seg=12, tseg=5)
        m.box("Paint", (0.75, 0.55, 0.62), (0.45, -0.25, 0.71), bevel=0.06)
        m.box("Upholstery", (0.55, 0.5, 0.36), (-0.45, 0.45, 0.6), bevel=0.06)          # helm seat
        m.box("Upholstery", (0.55, 0.14, 0.42), (-0.45, 0.72, 0.95), bevel=0.05)
        m.box("Upholstery", (2.0, 0.6, 0.36), (0, 2.6, 0.6), bevel=0.07)                 # stern bench
        m.box("Upholstery", (2.0, 0.16, 0.42), (0, 2.95, 0.95), bevel=0.06)
        m.box("Upholstery", (1.4, 1.2, 0.08), (0, -1.9, 0.44), bevel=0.03)               # bow sun pad
        for s in (1, -1):
            pts = [(s * width(y) * 0.97, y, 0.68) for y in (0.6, -0.8, -1.8, -2.6, -3.2)]
            m.tube("Rail", pts, 0.02, seg=5)
            for p in pts:
                m.tube("Rail", [(p[0], p[1], 0.4), p], 0.015, seg=4)
            m.cyl("Lights", 0.04, 0.05, (s * 0.9, -2.0, 0.4), seg=8)
        m.box("Engine", (0.55, 0.62, 0.72), (0, 3.78, 0.86), bevel=0.1, segments=2)      # outboard
        m.box("Engine", (0.18, 0.26, 1.0), (0, 3.8, 0.0), bevel=0.04)
        m.cyl("Trim", 0.06, 0.25, (0, 3.68, -0.4), (-90, 0, 0), seg=8)
        for a in (0, 120, 240):
            m.box("Trim", (0.05, 0.03, 0.2), (0, 3.86, -0.4), (0, a, 0))

    objs = [part("Body", pal, hull)]
    objs.append(part("Windscreen", pal, lambda m: pane(m, (-0.55, 1.0), (-0.32, 1.42), 1.9)))
    objs.append(K.empty("Seat Driver", (-0.45, 0.45, 0.78 + 0.1 - 0.88), size=0.3))
    return objs


# ---------------------------------------------------------------- helicopter (The Dam), about 12 m long

def helicopter():
    pal = dict(BASE, Paint=(0.95, 0.93, 0.88), Stripe=(0.30, 0.46, 0.62), Rotor=(0.22, 0.22, 0.24),
               NavRed={"rgb": (0.9, 0.2, 0.2), "emit": 1.0}, NavGreen={"rgb": (0.3, 0.85, 0.4), "emit": 1.0})
    c = Vector((0, -0.7, 1.55))
    sc = (1.05, 2.25, 1.0)

    def in_glass(co):  # windscreen: the front-upper part of the cabin
        d = co - c
        return d.y < -0.85 and d.z > -0.35

    def side_glass(co, s):
        d = co - c
        return s * d.x > 0.55 and -0.8 < d.y < 0.9 and d.z > -0.05

    def body(m):
        m.sphere("Paint", 1.0, c, sc, seg=20, rings=12)
        m.box("Paint", (1.5, 2.0, 1.4), (0, 0.6, 1.55), bevel=0.35, segments=2)       # cabin rear
        m.box("Paint", (1.1, 2.4, 0.55), (0, 0.4, 2.55), bevel=0.15, segments=2)      # engine housing
        m.cyl("Trim", 0.12, 0.6, (0, 1.2, 2.5), (-90, 0, 0), seg=8)                    # exhaust
        m.cyl("Trim", 0.09, 0.55, (0, -0.4, 2.7), seg=8)                               # mast
        m.cyl("Paint", 0.38, 7.0, (0, 1.4, 1.75), (-87, 0, 0), r2=0.16, seg=10)        # tail boom
        m.prism("Paint", [(7.6, 1.9), (8.7, 1.9), (8.8, 3.4), (8.4, 3.45)], 0.12, (0, 0, 0), (0, 0, 90))  # fin
        m.box("Paint", (1.8, 0.45, 0.07), (0, 7.0, 2.05), bevel=0.02)                  # stabiliser
        m.box("Stripe", (2.12, 3.0, 0.16), (0, -0.2, 1.05), bevel=0.05)                # stripe round the cabin
        m.box("Stripe", (0.26, 4.0, 0.12), (0, 4.0, 1.95), (3, 0, 0))
        for s in (1, -1):
            m.tube("Trim", [(s * 1.15, -2.2, 0.32), (s * 1.15, -1.9, 0.08), (s * 1.15, 1.6, 0.08)], 0.06, seg=6)  # skids
            for y in (-1.2, 0.8):
                m.tube("Trim", [(s * 1.15, y, 0.08), (s * 0.95, y, 0.55), (s * 0.6, y, 0.75)], 0.045, seg=5)
            m.sphere("NavRed" if s > 0 else "NavGreen", 0.06, (s * 0.95, 0.9, 2.2), seg=8, rings=5)
        m.box("Trim", (0.04, 0.8, 0.02), (1.06, -0.1, 1.2))                             # door lines
        m.box("Trim", (0.04, 0.8, 0.02), (-1.06, -0.1, 1.2))
        m.cyl("Trim", 0.08, 0.3, (0.1, 8.15, 2.6), (0, 90, 0), seg=8)                  # tail rotor shaft
        # inside, seen through the glass
        for s in (1, -1):
            m.box("Trim", (0.55, 0.5, 0.5), (s * 0.45, -0.35, 1.05), bevel=0.06)
            m.box("Trim", (0.55, 0.15, 0.7), (s * 0.45, -0.05, 1.5), bevel=0.06)
        m.box("Trim", (1.6, 0.4, 0.25), (0, -1.75, 1.35), (20, 0, 0), bevel=0.05)    # instrument panel

    def main_rotor(m):
        m.cyl("Rotor", 0.22, 0.18, (0, 0, -0.09), seg=10)
        for a in (0, 90, 180, 270):
            r = Euler((0, 0, math.radians(a))).to_matrix().to_4x4()
            m.box("Rotor", (5.0, 0.3, 0.05), (2.7, 0, 0), (2.5, 0, 0), parent=r)

    def tail_rotor(m):
        m.cyl("Rotor", 0.08, 0.1, (0, 0, 0), (0, 90, 0), seg=8)
        for a in (0, 90):
            m.box("Rotor", (0.05, 0.14, 1.5), (0.05, 0, 0), (a, 0, 0))

    objs = [part("Body", pal, body)]
    objs.append(part("Windscreen", pal, lambda m: m.shell("Glass", 1.0, c, (1.065, 2.27, 1.02), in_glass)))
    objs.append(part("Window Left", pal, lambda m: m.shell("Glass", 1.0, c, (1.065, 2.27, 1.02), lambda co: side_glass(co, 1))))
    objs.append(part("Window Right", pal, lambda m: m.shell("Glass", 1.0, c, (1.065, 2.27, 1.02), lambda co: side_glass(co, -1))))
    objs.append(part("Main Rotor", pal, main_rotor, (0, -0.4, 3.3)))
    objs.append(part("Tail Rotor", pal, tail_rotor, (0.28, 8.15, 2.6)))
    cushion = 1.3
    objs.append(K.empty("Seat Pilot", (-0.45, -0.35, cushion + 0.1 - 0.88), size=0.3))
    objs.append(K.empty("Seat Passenger", (0.45, -0.35, cushion + 0.1 - 0.88), size=0.3))
    objs.append(K.empty("Door Left", (1.9, -0.2, 0), (0, 0, -90), size=0.4))
    objs.append(K.empty("Door Right", (-1.9, -0.2, 0), (0, 0, 90), size=0.4))
    return objs


VEHICLES = [("Sedan", lambda: car("Sedan")), ("SUV", lambda: car("SUV")), ("Taxi", lambda: car("Taxi")),
            ("SpeedBoat", speedboat), ("Helicopter", helicopter)]


def save(name, fn):
    K.fresh(name)
    objs = fn()
    K.save_blend(os.path.join(OUT, name + ".blend"))
    K.export_fbx(objs, os.path.join(OUT, name + ".fbx"))
    tris = sum(o.get("tris", 0) for o in objs)
    print("[TC]", name, "tris", tris, "dims", K.dims_unity(objs), "objects", [o.name for o in objs])


def preview(view="preview"):
    sc = K.fresh("Preview")
    spots = {"Sedan": (-3.2, 0, 0), "SUV": (0, 0, 0), "Taxi": (3.2, 0, 0), "SpeedBoat": (-5, 9, 0.45), "Helicopter": (5, 10, 0)}
    for name, fn in VEHICLES:
        root = K.empty(name + " root", spots[name])
        for o in fn():
            o.parent = root
            o.name = name + " " + o.name
        for mat in list(bpy.data.materials):  # the next vehicle makes its own Paint, Stripe...
            if "_" not in mat.name:
                mat.name = name + "_" + mat.name
    g = K.Model("Ground", {"Ground": (0.80, 0.74, 0.62)})
    g.box("Ground", (40, 40, 0.02), (0, 6, -0.01))
    g.build()
    views = {"preview": ((13, -15, 7.5), (0, 4, 1.0), 34), "back": ((-11, 18, 6), (0, 4, 1.0), 38)}
    eye, target, lens = views[view]
    K.preview_setup(sc, eye=eye, target=target, lens_angle=lens, size=(800, 400), sun_dir=(0.5, 0.6, -0.6))
    K.render(os.path.join(OUT if view == "preview" else os.environ.get("TC_SCRATCH", OUT), view + ".png" if view != "preview" else "Preview.png"))


if __name__ == "__main__":
    want = K.args()
    for name, fn in VEHICLES:
        if not want or name in want:
            save(name, fn)
    for v in ("preview", "back"):
        if (not want and v == "preview") or v in want:
            preview(v)
