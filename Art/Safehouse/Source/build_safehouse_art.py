"""Tea & Crosshairs - safehouse art, batch 1 (Milestone 6 prep).

Run inside Blender 5.x: open this file in the Text Editor and press Run Script (or
exec(open(path).read()) from the Python console). It builds every model in its own scene, saves
<Name>.blend and <Name>.fbx into Art/Safehouse, and renders a small Preview.png of the set.

Axes. Blender is Z-up. With the FBX settings in export_fbx() (FBX Units Scale, -Z Forward, Y Up,
Apply Transform), a Blender point (x, y, z) arrives in Unity as (-x, z, -y). So:
  - the side that faces the safehouse camera (Unity -Z) is Blender +Y,
  - Unity right (+X, as the camera sees it) is Blender -X,
  - B(x, y, z) below turns a Unity position or offset into Blender coordinates.
Sizes and positions follow the placeholders in Assets/_Game/Scripts/Editor/SafehouseBuilder.cs.
"""
import bpy, bmesh, math, os, random
from mathutils import Matrix, Vector, Euler

OUT = r"C:\Users\pc\Desktop\sniper game\Art\Safehouse"

# sRGB colours (the same numbers a Unity Color would use); materials are named TC_<key>
PALETTE = {
    "Wood": (0.66, 0.47, 0.33), "WoodDark": (0.50, 0.34, 0.25), "Trim": (0.55, 0.38, 0.27),
    "Cream": (0.97, 0.93, 0.85), "Pages": (0.95, 0.90, 0.78), "Paper": (0.90, 0.84, 0.70),
    "Honey": (0.89, 0.63, 0.31), "Terracotta": (0.78, 0.42, 0.30), "Leather": (0.58, 0.30, 0.24),
    "Sage": (0.55, 0.68, 0.48), "Leaf": (0.45, 0.62, 0.38), "LeafLight": (0.62, 0.74, 0.47),
    "Mint": (0.66, 0.82, 0.74), "Ink": (0.36, 0.30, 0.26), "Soil": (0.38, 0.27, 0.20),
    "Tea": (0.62, 0.38, 0.18), "Bulb": (1.00, 0.90, 0.66), "Cork": (0.80, 0.64, 0.45),
    "MapWater": (0.42, 0.60, 0.78), "MapRoad": (0.70, 0.57, 0.44), "MapPark": (0.55, 0.70, 0.45),
    "PinRed": (0.78, 0.27, 0.22), "String": (0.70, 0.22, 0.20), "NoteGreen": (0.80, 0.87, 0.72),
    "Pink": (0.92, 0.76, 0.74), "Butter": (0.95, 0.88, 0.66), "MintPastel": (0.74, 0.86, 0.78),
    "Sky": (0.74, 0.82, 0.90), "Stone": (0.86, 0.80, 0.70),
    "Roof": (0.72, 0.42, 0.29), "RoofLight": (0.80, 0.52, 0.36), "RoofDark": (0.64, 0.36, 0.26),
    "Window": (0.40, 0.36, 0.40), "Ground": (0.56, 0.68, 0.44), "Hill": (0.60, 0.70, 0.50),
    "HillFar": (0.72, 0.76, 0.64),
}


def B(x, y, z):
    """Unity (x, y, z) -> Blender (x, y, z) under the export settings above."""
    return (-x, -z, y)


def _lin(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def material(key):
    name = "TC_" + key
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    if mat.node_tree is None:
        mat.use_nodes = True
    rgba = (*[_lin(c) for c in PALETTE[key]], 1.0)
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = rgba
    bsdf.inputs["Roughness"].default_value = 0.8
    if key == "Bulb":
        bsdf.inputs["Emission Color"].default_value = rgba
        bsdf.inputs["Emission Strength"].default_value = 3.0
    mat.diffuse_color = rgba
    mat.roughness = 0.8
    return mat


def _m(loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1), parent=None):
    m = (Matrix.Translation(loc) @ Euler([math.radians(a) for a in rot]).to_matrix().to_4x4()
         @ Matrix.Diagonal((*scale, 1.0)))
    return parent @ m if parent is not None else m


class Model:
    """One mesh object built from simple parts; one material slot per palette key."""

    def __init__(self, name):
        self.name, self.bm, self.mats = name, bmesh.new(), []

    def _done(self, faces, key, smooth, recalc=False):
        if key not in self.mats:
            self.mats.append(key)
        faces = [f for f in faces if f.is_valid]
        for f in faces:
            f.material_index, f.smooth = self.mats.index(key), smooth
        if recalc:
            bmesh.ops.recalc_face_normals(self.bm, faces=faces)
        return faces

    @staticmethod
    def _faces(verts):
        return {f for v in verts for f in v.link_faces}

    def _bevel(self, verts, bevel):
        faces = self._faces(verts)
        if bevel > 0:
            edges = list({e for v in verts for e in v.link_edges})
            res = bmesh.ops.bevel(self.bm, geom=edges, offset=bevel, offset_type="OFFSET", segments=1,
                                  profile=0.5, affect="EDGES", clamp_overlap=True)
            faces |= set(res["faces"])
        return faces

    def box(self, key, size, loc=(0, 0, 0), rot=(0, 0, 0), bevel=0.0, parent=None):
        v = bmesh.ops.create_cube(self.bm, size=1.0, matrix=_m(loc, rot, size, parent))["verts"]
        return self._done(self._bevel(v, bevel), key, False)

    def cyl(self, key, r, h, loc=(0, 0, 0), rot=(0, 0, 0), r2=None, seg=16, smooth=True, bevel=0.0, parent=None):
        """Cylinder (or cone with r2) standing on loc along its local +Z."""
        m = _m(loc, rot, parent=parent) @ Matrix.Translation((0, 0, h / 2))
        v = bmesh.ops.create_cone(self.bm, cap_ends=True, cap_tris=False, segments=seg, radius1=r,
                                  radius2=r if r2 is None else r2, depth=h, matrix=m)["verts"]
        return self._done(self._bevel(v, bevel), key, smooth)

    def sphere(self, key, r, loc=(0, 0, 0), scale=(1, 1, 1), rot=(0, 0, 0), seg=12, rings=8, smooth=True,
               ico=0, parent=None):
        m = _m(loc, rot, scale, parent)
        if ico:
            v = bmesh.ops.create_icosphere(self.bm, subdivisions=ico, radius=r, matrix=m)["verts"]
        else:
            v = bmesh.ops.create_uvsphere(self.bm, u_segments=seg, v_segments=rings, radius=r, matrix=m)["verts"]
        return self._done(self._faces(v), key, smooth)

    def lathe(self, key, profile, loc=(0, 0, 0), rot=(0, 0, 0), seg=16, smooth=True, parent=None):
        """Solid of revolution around local Z; profile = [(radius, z), ...]. Open ends are capped."""
        m, bm = _m(loc, rot, parent=parent), self.bm
        rings = []
        for r, z in profile:
            if r < 1e-6:
                rings.append([bm.verts.new(m @ Vector((0, 0, z)))])
            else:
                rings.append([bm.verts.new(m @ Vector((r * math.cos(a), r * math.sin(a), z)))
                              for a in (2 * math.pi * i / seg for i in range(seg))])
        faces = []
        for A, C in zip(rings, rings[1:]):
            for i in range(seg):
                j = (i + 1) % seg
                if len(A) == 1 and len(C) > 1:
                    faces.append(bm.faces.new((A[0], C[j], C[i])))
                elif len(C) == 1 and len(A) > 1:
                    faces.append(bm.faces.new((A[i], A[j], C[0])))
                elif len(A) > 1:
                    faces.append(bm.faces.new((A[i], A[j], C[j], C[i])))
        for ring in (rings[0], rings[-1]):
            if len(ring) > 1:
                faces.append(bm.faces.new(ring))
        return self._done(faces, key, smooth, recalc=True)

    def torus(self, key, R, r, loc=(0, 0, 0), rot=(0, 0, 0), arc=(0, 360), seg=16, tseg=6, smooth=True, parent=None):
        """Ring in the local XY plane around Z, or an arc of it (degrees)."""
        m, bm = _m(loc, rot, parent=parent), self.bm
        a0, a1 = math.radians(arc[0]), math.radians(arc[1])
        full = abs(a1 - a0 - 2 * math.pi) < 1e-6
        rings = []
        for i in range(seg if full else seg + 1):
            a = a0 + (a1 - a0) * i / seg
            c, d = Vector((R * math.cos(a), R * math.sin(a), 0)), Vector((math.cos(a), math.sin(a), 0))
            rings.append([bm.verts.new(m @ (c + d * r * math.cos(b) + Vector((0, 0, r * math.sin(b)))))
                          for b in (2 * math.pi * k / tseg for k in range(tseg))])
        faces = []
        for i in range(len(rings) if full else len(rings) - 1):
            A, C = rings[i], rings[(i + 1) % len(rings)]
            for k in range(tseg):
                faces.append(bm.faces.new((A[k], A[(k + 1) % tseg], C[(k + 1) % tseg], C[k])))
        if not full:
            faces += [bm.faces.new(rings[0]), bm.faces.new(rings[-1])]
        return self._done(faces, key, smooth, recalc=True)

    def prism(self, key, pts, depth, loc=(0, 0, 0), rot=(0, 0, 0), smooth=False, parent=None):
        """A flat outline in the local XZ plane, extruded `depth` along Y (centred)."""
        m, bm = _m(loc, rot, parent=parent), self.bm
        f = [bm.verts.new(m @ Vector((x, depth / 2, z))) for x, z in pts]
        b = [bm.verts.new(m @ Vector((x, -depth / 2, z))) for x, z in pts]
        n = len(pts)
        faces = [bm.faces.new(f), bm.faces.new(b)]
        faces += [bm.faces.new((f[i], f[(i + 1) % n], b[(i + 1) % n], b[i])) for i in range(n)]
        return self._done(faces, key, smooth, recalc=True)

    def strip(self, key, p1, p2, width, th, y, parent=None):
        """A thin bar lying in the XZ plane from p1 to p2 (x, z), centred at depth y."""
        dx, dz = p2[0] - p1[0], p2[1] - p1[1]
        length = math.hypot(dx, dz)
        ang = math.degrees(math.atan2(-dz, dx))
        mid = ((p1[0] + p2[0]) / 2, y, (p1[1] + p2[1]) / 2)
        return self.box(key, (length, th, width), mid, (0, ang, 0), parent=parent)

    def build(self, collection):
        for e in self.bm.edges:
            if len(e.link_faces) == 2 and e.calc_face_angle(0.0) > math.radians(42):
                e.smooth = False
        mesh = bpy.data.meshes.new(self.name)
        self.bm.to_mesh(mesh)
        self.bm.free()
        for key in self.mats:
            mesh.materials.append(material(key))
        obj = bpy.data.objects.new(self.name, mesh)
        collection.objects.link(obj)
        return obj


def rounded_rect(w, h, rt, rb, n=3):
    """Outline (x, z) of a w x h rectangle standing on z=0, corner radius rt on top and rb at the bottom."""
    pts = []
    for cx, cz, r, a0 in ((w / 2 - rb, rb, rb, -90), (w / 2 - rt, h - rt, rt, 0),
                          (-w / 2 + rt, h - rt, rt, 90), (-w / 2 + rb, rb, rb, 180)):
        for i in range(n + 1):
            a = math.radians(a0 + 90 * i / n)
            pts.append((cx + r * math.cos(a), cz + r * math.sin(a)))
    return pts


# ---------------------------------------------------------------- desk things

def desk(m):
    """Desk: top 2.6 x 0.9 at 0.71-0.77, legs at x +-1.22 / z +-0.39 (Unity). Pivot: floor, centre."""
    m.box("Wood", (2.6, 0.9, 0.06), (0, 0, 0.74), bevel=0.012)
    for x in (-1.22, 1.22):
        for y in (-0.39, 0.39):
            m.box("WoodDark", (0.08, 0.08, 0.71), (x, y, 0.355), bevel=0.008)
    m.box("WoodDark", (2.36, 0.03, 0.10), (0, 0.39, 0.66))
    m.box("WoodDark", (2.36, 0.03, 0.10), (0, -0.39, 0.66))
    for x in (-1.22, 1.22):
        m.box("WoodDark", (0.03, 0.70, 0.10), (x, 0, 0.66))
    m.box("WoodDark", (2.36, 0.04, 0.05), (0, -0.39, 0.13))  # stretcher low at the back
    for x in (-0.55, 0.55):  # two drawers facing the room
        m.box("Wood", (0.62, 0.02, 0.085), (x, 0.405, 0.658), bevel=0.006)
        m.cyl("Honey", 0.016, 0.022, (x, 0.415, 0.658), (-90, 0, 0), seg=10)
        m.sphere("Honey", 0.02, (x, 0.44, 0.658), seg=10, rings=6)


def desk_lamp(m):
    """Mushroom lamp, shade 0.27 wide, 0.51 tall. Pivot: base centre on the desk."""
    m.cyl("Honey", 0.08, 0.025, seg=20, bevel=0.006)
    m.cyl("Honey", 0.024, 0.02, (0, 0, 0.025), seg=12)
    m.cyl("Honey", 0.011, 0.31, (0, 0, 0.04), seg=8)
    m.sphere("Bulb", 0.032, (0, 0, 0.335), seg=10, rings=6)
    m.lathe("Cream", [(0, 0.345), (0.135, 0.345), (0.088, 0.505), (0, 0.505)], seg=20)
    m.torus("Honey", 0.135, 0.006, (0, 0, 0.345), seg=20, tseg=5)
    m.torus("Honey", 0.088, 0.006, (0, 0, 0.505), seg=20, tseg=5)


def journal(m):
    """Closed book 0.36 x 0.44, 0.06 tall, spine on the camera's left, sage ribbon. Pivot: base centre."""
    W, D = 0.34, 0.44
    m.box("Leather", (W, D, 0.012), (0, 0, 0.006), bevel=0.004)
    m.box("Pages", (W - 0.03, D - 0.016, 0.036), (-0.008, 0, 0.03))
    m.box("Leather", (W, D, 0.012), (0, 0, 0.054), bevel=0.004)
    m.cyl("Leather", 0.03, D, (W / 2 - 0.012, -D / 2, 0.03), (-90, 0, 0), seg=10)
    m.box("Honey", (0.13, 0.07, 0.002), (0.02, 0.04, 0.0605))  # label on the cover
    # elastic band near the opening edge
    bx = -W / 2 + 0.045
    m.box("Honey", (0.012, D + 0.006, 0.0025), (bx, 0, 0.0612))
    m.box("Honey", (0.012, 0.0025, 0.063), (bx, D / 2 + 0.002, 0.03))
    m.box("Honey", (0.012, 0.0025, 0.063), (bx, -D / 2 - 0.002, 0.03))
    # ribbon out of the pages, over the front edge and onto the desk
    rx = -0.05
    m.box("Sage", (0.016, 0.03, 0.003), (rx, D / 2 - 0.004, 0.031))
    m.box("Sage", (0.016, 0.045, 0.003), (rx, D / 2 + 0.024, 0.0175), (-55, 0, 0))
    m.box("Sage", (0.016, 0.035, 0.003), (rx + 0.004, D / 2 + 0.058, 0.0015), (0, 0, 8))


def radio(m):
    """Retro radio 0.42 x 0.18 x 0.24 with an antenna and a carry handle. Pivot: base centre."""
    W, D, H = 0.42, 0.18, 0.24
    m.prism("Mint", rounded_rect(W, H - 0.015, 0.07, 0.02), D, (0, 0, 0.015))
    for x in (-0.16, 0.16):
        for y in (-0.06, 0.06):
            m.cyl("Ink", 0.014, 0.016, (x, y, 0), seg=8)
    face_y = D / 2
    m.prism("Cream", rounded_rect(W - 0.05, H - 0.075, 0.045, 0.02), 0.012, (0, face_y, 0.04))
    for i in range(5):  # speaker slats (camera's left = Blender +X)
        m.box("Ink", (0.15, 0.008, 0.011), (0.085, face_y + 0.009, 0.075 + i * 0.024), bevel=0.002)
    m.cyl("Honey", 0.045, 0.008, (-0.105, face_y + 0.004, 0.155), (-90, 0, 0), seg=18)
    m.box("PinRed", (0.004, 0.004, 0.07), (-0.105, face_y + 0.014, 0.155), (0, 25, 0))
    for x in (-0.145, -0.065):
        m.cyl("Ink", 0.016, 0.02, (x, face_y + 0.004, 0.075), (-90, 0, 0), seg=10, bevel=0.003)
    m.cyl("Ink", 0.005, 0.17, (-0.15, -0.04, H - 0.01), (0, -20, 0), seg=6)
    m.sphere("Ink", 0.009, (-0.15 - 0.16 * math.sin(math.radians(20)), -0.04,
                            H - 0.01 + 0.16 * math.cos(math.radians(20))), seg=8, rings=5)
    m.torus("Honey", 0.07, 0.009, (0.04, 0, H - 0.01), (90, 0, 0), arc=(0, 180), seg=12, tseg=6)


def kettle(m):
    """Enamel kettle, 0.21 wide body, spout to the camera's left (steam at Unity (-0.17, 0.17, 0)). Pivot: base."""
    m.lathe("Terracotta", [(0, 0), (0.082, 0), (0.096, 0.01), (0.105, 0.04), (0.104, 0.085), (0.095, 0.12),
                           (0.076, 0.148), (0.056, 0.163), (0, 0.163)], seg=20)
    m.lathe("Terracotta", [(0, 0.161), (0.062, 0.161), (0.06, 0.17), (0.046, 0.188), (0.022, 0.197), (0, 0.199)], seg=20)
    m.sphere("Cream", 0.018, (0, 0, 0.212), seg=10, rings=6)
    m.torus("Cream", 0.105, 0.004, (0, 0, 0.06), seg=20, tseg=4)
    m.cyl("Terracotta", 0.022, 0.125, (0.07, 0, 0.07), (0, 50, 0), r2=0.011, seg=10)
    m.torus("WoodDark", 0.05, 0.011, (-0.1, 0, 0.11), (90, 0, 0), arc=(80, 280), seg=12, tseg=6)


def teacup(m):
    """Cup and saucer, saucer 0.14 wide, cup 0.07 tall with tea in it. Pivot: base centre."""
    m.lathe("Cream", [(0, 0), (0.045, 0), (0.05, 0.004), (0.07, 0.01), (0.07, 0.013), (0.05, 0.008), (0, 0.008)], seg=20)
    m.lathe("Cream", [(0, 0.008), (0.026, 0.008), (0.03, 0.012), (0.042, 0.045), (0.046, 0.07), (0.042, 0.07),
                      (0.038, 0.048), (0.025, 0.016), (0, 0.016)], seg=20)
    m.cyl("Tea", 0.0395, 0.002, (0, 0, 0.057), seg=20)
    m.torus("Honey", 0.0455, 0.0022, (0, 0, 0.064), seg=20, tseg=4)
    m.torus("Cream", 0.016, 0.005, (-0.054, 0, 0.042), (90, 0, 0), arc=(40, 320), seg=10, tseg=5)


def plant(m):
    """Terracotta pot with a rosette of chunky leaves, about 0.3 wide and 0.33 tall. Pivot: base centre."""
    m.lathe("Terracotta", [(0, 0), (0.05, 0), (0.064, 0.11), (0.073, 0.11), (0.075, 0.14), (0.063, 0.14),
                           (0.061, 0.128), (0, 0.128)], seg=14)
    m.cyl("Soil", 0.061, 0.004, (0, 0, 0.124), seg=14)
    rnd = random.Random(3)
    keys = ("Leaf", "LeafLight", "Sage")
    for i in range(14):
        phi = i * 137.5 + rnd.uniform(-10, 10)        # golden-angle rosette
        pitch = 72 - (i / 13) * 42 + rnd.uniform(-5, 5)  # inner leaves stand up, outer ones lean out
        length = rnd.uniform(0.09, 0.11)
        d = Vector((math.cos(math.radians(phi)), math.sin(math.radians(phi)), 0))
        p = math.radians(pitch)
        centre = Vector((0, 0, 0.135)) + (d * math.cos(p) + Vector((0, 0, math.sin(p)))) * length
        m.sphere(keys[i % 3], 1.0, centre, (0.032, length, 0.009), (pitch, 0, phi - 90), ico=1, smooth=False)


# ---------------------------------------------------------------- wall things

def map_board(m):
    """Cork board 1.42 x 0.96 with a town map, pins, red string and notes.
    Pivot: the board's centre, 3 cm in front of the wall (the placeholder's Map root at Unity (-0.6, 1.72, 1.97));
    the back of the board is at Blender y = -0.03 (against the wall)."""
    W, H = 1.42, 0.96
    m.box("Cork", (W - 0.08, 0.02, H - 0.08), (0, -0.02, 0))
    for z in (H / 2 - 0.03, -H / 2 + 0.03):
        m.box("Trim", (W, 0.04, 0.06), (0, -0.01, z), bevel=0.006)
    for x in (W / 2 - 0.03, -W / 2 + 0.03):
        m.box("Trim", (0.06, 0.04, H - 0.12), (x, -0.01, 0), bevel=0.006)

    # The paper map, a little crooked. Map coords (u right, v up as the camera sees them) -> Blender x = -u
    paper = Matrix.Translation((0, -0.008, 0.01)) @ Euler((0, math.radians(1.5), 0)).to_matrix().to_4x4()
    m.box("Paper", (1.1, 0.004, 0.72), parent=paper)
    top = 0.002

    def flat(key, u, v, w, h, ang=0.0, layer=0):
        th = 0.0012
        m.box(key, (w, th, h), (-u, top + th / 2 + layer * 0.0006, v), (0, ang, 0), parent=paper)

    def line(key, pts, width, layer=0, joints=True):
        th = 0.0012
        y = top + th / 2 + layer * 0.0006
        for a, b in zip(pts, pts[1:]):
            m.strip(key, (-a[0], a[1]), (-b[0], b[1]), width, th, y, parent=paper)
        if joints:
            for a in pts[1:-1]:
                m.cyl(key, width / 2, th, (-a[0], y - th / 2, a[1]), (-90, 0, 0), seg=10, smooth=False, parent=paper)

    def disc(key, u, v, r, layer=0, seg=12):
        th = 0.0012
        m.cyl(key, r, th, (-u, top + layer * 0.0006, v), (-90, 0, 0), seg=seg, smooth=False, parent=paper)

    flat("MapPark", -0.36, 0.2, 0.28, 0.2, 3)
    for u, v in ((-0.43, 0.24), (-0.33, 0.15), (-0.29, 0.26), (-0.41, 0.13)):
        disc("Leaf", u, v, 0.018, layer=1, seg=8)
    line("MapWater", [(-0.05, 0.36), (-0.02, 0.2), (-0.09, 0.05), (0.0, -0.1), (-0.06, -0.24), (-0.02, -0.36)], 0.055, 2)
    line("MapRoad", [(-0.53, -0.08), (0.53, -0.08)], 0.026, 3, joints=False)                # main street
    line("MapRoad", [(0.3, -0.34), (0.3, 0.34)], 0.026, 3, joints=False)                    # high street
    line("MapRoad", [(-0.3, -0.08), (-0.3, -0.34)], 0.02, 3, joints=False)                  # lane
    line("MapRoad", [(0.3, 0.1), (0.42, 0.2), (0.53, 0.24)], 0.02, 3)                       # hill road
    line("MapRoad", [(-0.53, 0.06), (-0.2, 0.06), (-0.12, 0.0)], 0.018, 3)                  # river path
    blocks = ((0.2, 0.15), (0.2, 0.26), (0.41, 0.06), (0.44, 0.3), (0.2, -0.22), (0.41, -0.2), (0.41, -0.3),
              (-0.46, -0.22), (-0.2, -0.2), (0.53, -0.02), (0.13, 0.03), (-0.2, -0.3), (0.2, -0.3), (-0.43, -0.3))
    pastels = ("Pink", "Butter", "MintPastel", "Sky", "RoofLight")
    for i, (u, v) in enumerate(blocks):
        flat(pastels[i % 5], u, v, 0.09, 0.08, (i * 7) % 11 - 5, 4)
    disc("Honey", 0.3, -0.08, 0.045, layer=5, seg=14)  # the town square
    flat("Ink", 0.1, 0.29, 0.004, 0.06, 0, 6)          # compass, top middle
    flat("Ink", 0.1, 0.29, 0.04, 0.004, 0, 6)
    flat("PinRed", 0.1, 0.325, 0.012, 0.012, 45, 6)

    def pin(u, v, key, parent=paper):
        m.cyl("Ink", 0.002, 0.016, (-u, top, v), (-90, 0, 0), seg=6, parent=parent)
        m.sphere(key, 0.016, (-u, top + 0.018, v), seg=10, rings=6, parent=parent)

    pins = [(-0.37, 0.22), (0.3, -0.08), (0.44, 0.27), (-0.2, -0.24)]  # (0.3, -0.08): Level 1
    for u, v in pins:
        pin(u, v, "PinRed")
    order = [pins[0], pins[1], pins[2], pins[1], pins[3]]
    for a, b in zip(order, order[1:]):
        m.strip("String", (-a[0], a[1]), (-b[0], b[1]), 0.004, 0.003, top + 0.012, parent=paper)

    # Paper notes pinned around the map (on the board, so their own little frames)
    notes = [("Cream", 0.57, 0.27, 0.18, 0.14, 6), ("Butter", -0.58, -0.27, 0.14, 0.14, -8),
             ("NoteGreen", 0.56, -0.3, 0.16, 0.12, 4)]
    for key, u, v, w, h, ang in notes:
        nm = Matrix.Translation((-u, -0.0035, v)) @ Euler((0, math.radians(ang), 0)).to_matrix().to_4x4()
        m.box(key, (w, 0.0015, h), parent=nm)
        for k in range(3):
            lw = w * (0.7 - 0.15 * (k == 2))
            m.box("Ink", (lw, 0.0008, 0.006), (0.01 * (k == 2), 0.001, h / 2 - 0.045 - k * 0.026), parent=nm)
        m.cyl("Ink", 0.002, 0.016, (0, 0.0008, h / 2 - 0.018), (-90, 0, 0), seg=6, parent=nm)
        m.sphere("Honey", 0.014, (0, 0.019, h / 2 - 0.018), seg=10, rings=6, parent=nm)


def door(m):
    """Panelled door 0.9 x 2.05 in a trim casing (1.06 x 2.13). Knob on the camera's right.
    Pivot: floor, centre of the door slab (the placeholder's Door root at Unity (-2.05, 0, 1.98))."""
    m.box("WoodDark", (0.9, 0.06, 2.05), (0, 0, 1.025), bevel=0.008)
    for zc in (1.5, 0.55):
        m.box("Trim", (0.62, 0.012, 0.7), (0, 0.033, zc), bevel=0.005)
        m.box("WoodDark", (0.5, 0.012, 0.58), (0, 0.042, zc), bevel=0.012)
    kx = -0.33
    m.cyl("Honey", 0.032, 0.008, (kx, 0.03, 1.0), (-90, 0, 0), seg=14, bevel=0.002)
    m.cyl("Honey", 0.01, 0.035, (kx, 0.035, 1.0), (-90, 0, 0), seg=8)
    m.sphere("Honey", 0.032, (kx, 0.08, 1.0), scale=(1, 0.8, 1), seg=14, rings=8)
    m.box("Honey", (0.03, 0.006, 0.075), (kx, 0.033, 0.88), bevel=0.002)
    m.box("Ink", (0.007, 0.004, 0.022), (kx, 0.036, 0.875))
    for z in (0.28, 1.77):
        m.box("Ink", (0.03, 0.012, 0.11), (0.44, 0.03, z), bevel=0.002)
    # casing on the wall (wall face at y = -0.02)
    for x in (0.49, -0.49):
        m.box("Trim", (0.08, 0.07, 2.13), (x, 0.015, 1.065), bevel=0.008)
    m.box("Trim", (1.08, 0.075, 0.1), (0, 0.0175, 2.09), bevel=0.008)


def window_view(m):
    """The town seen through the window: rows of pastel houses with terracotta roofs below the window,
    a bell tower, cypresses and hills, on a 500 m ground at Unity y = -12.
    Pivot: the room's origin (Unity 0, 0, 0), like the placeholder's 'View From The Window' group."""
    rnd = random.Random(11)
    m.box("Ground", (500, 500, 0.2), (B(20, -12.1, 200)))
    roofs = ("Roof", "RoofLight", "RoofDark")
    walls = ("Pink", "Butter", "MintPastel", "Sky", "Cream", "Stone")
    tower = (30.0, 95.0)
    for zu in range(40, 151, 9):
        eave = -6.5 + 0.055 * (zu - 40)
        dz = zu + 1.7
        x = 0.135 * dz - 6
        while x < 0.51 * dz + 6:
            w, d = rnd.uniform(5, 9), rnd.uniform(6, 8)
            cx, cz = x + w / 2, zu + rnd.uniform(-2, 2)
            x += w + rnd.uniform(0.3, 1.8)
            if abs(cx - tower[0]) < 6 and abs(cz - tower[1]) < 6:
                continue
            e = eave + rnd.uniform(-1.2, 1.2)
            h = e + 12
            bx, by, _ = B(cx, 0, cz)
            m.box(walls[rnd.randrange(len(walls))], (w, d, h), (bx, by, -12 + h / 2))
            ridge_x = rnd.random() < 0.55  # ridge across the view: the long roof slope faces the window
            span, length = (d, w) if ridge_x else (w, d)
            rh, o = span * rnd.uniform(0.32, 0.45), 0.4
            m.prism(roofs[rnd.randrange(3)], [(-span / 2 - o, 0), (span / 2 + o, 0), (0, rh)], length + 2 * o,
                    (bx, by, e), (0, 0, 90 if ridge_x else 0))
            if rnd.random() < 0.45:
                m.box("Stone", (0.8, 0.8, rh + 1.2), (bx + rnd.uniform(-w / 3, w / 3), by + rnd.uniform(-0.5, 0.5),
                                                      e + (rh + 1.2) / 2))
            n = max(1, int(w / 2.4))
            shutters = rnd.random() < 0.5
            for k in range(n):
                wx = bx - w / 2 + (k + 0.5) * w / n
                m.box("Window", (0.9, 0.12, 1.3), (wx, by + d / 2, e - 1.4))
                if shutters:
                    for sx in (-0.65, 0.65):
                        m.box("Sage", (0.4, 0.14, 1.3), (wx + sx, by + d / 2, e - 1.4))
    # bell tower
    tx, ty, _ = B(tower[0], 0, tower[1])
    m.box("Stone", (5, 5, 16), (tx, ty, -12 + 8))
    m.box("Cream", (5.6, 5.6, 0.5), (tx, ty, 4.25))
    for side in ((0, 2.55, 0), (0, -2.55, 0), (2.55, 0, 90), (-2.55, 0, 90)):
        m.box("Window", (1.4, 0.2, 2.2), (tx + side[0], ty + side[1], 1.6), (0, 0, side[2]))
    m.cyl("Roof", 3.9, 5.0, (tx, ty, 4.5), (0, 0, 45), r2=0.0, seg=4, smooth=False)
    # cypresses and round trees between the rows
    for i in range(26):
        zu = rnd.uniform(48, 145)
        dz = zu + 1.7
        xu = rnd.uniform(0.135 * dz - 3, 0.51 * dz + 3)
        bx, by, _ = B(xu, 0, zu)
        top = -6 + 0.055 * (zu - 40) + rnd.uniform(1.5, 4)
        if rnd.random() < 0.6:
            m.cyl("Leaf", rnd.uniform(1.0, 1.4), top + 12, (bx, by, -12), r2=0.15, seg=7, smooth=False)
        else:
            r = rnd.uniform(2.2, 3.2)
            m.cyl("WoodDark", 0.35, top + 12 - r, (bx, by, -12), seg=5, smooth=False)
            m.sphere("LeafLight", r, (bx, by, top - r * 0.8), scale=(1, 1, 0.85), ico=1, smooth=False)
    # hills on the horizon
    for xu, zu, rx, rz, h, key in ((60, 230, 90, 50, 26, "Hill"), (150, 250, 80, 60, 30, "Hill"),
                                   (-10, 260, 70, 50, 20, "Hill"), (100, 330, 120, 70, 44, "HillFar"),
                                   (220, 320, 110, 70, 36, "HillFar"), (20, 360, 110, 70, 38, "HillFar")):
        bx, by, _ = B(xu, 0, zu)
        m.sphere(key, 1.0, (bx, by, -12), scale=(rx, rz, h), ico=2, smooth=False)


MODELS = [  # (file / object name, builder, Unity position of the placeholder root, Unity Y rotation)
    ("Desk", desk, (0.0, 0.0, 1.25), 0),
    ("DeskLamp", desk_lamp, (-1.05, 0.77, 1.5), 0),
    ("Journal", journal, (-0.55, 0.77, 1.1), 12),
    ("Radio", radio, (0.1, 0.77, 1.45), 0),
    ("Kettle", kettle, (0.68, 0.77, 1.18), 0),
    ("Teacup", teacup, (0.98, 0.77, 0.98), 0),
    ("Plant", plant, (1.12, 0.77, 1.52), 0),
    ("MapBoard", map_board, (-0.6, 1.72, 1.97), 0),
    ("Door", door, (-2.05, 0.0, 1.98), 0),
    ("WindowView", window_view, (0.0, 0.0, 0.0), 0),
]


def _remove_objects(objects):
    stores = {"MESH": bpy.data.meshes, "CAMERA": bpy.data.cameras, "LIGHT": bpy.data.lights}
    for o in list(objects):
        data, store = o.data, stores.get(o.type)
        bpy.data.objects.remove(o)
        if data is not None and store is not None and data.users == 0:
            store.remove(data)


def _remove_scene(name):
    sc = bpy.data.scenes.get(name)
    if sc:
        win = bpy.context.window
        if win and win.scene == sc:
            win.scene = next(s for s in bpy.data.scenes if s != sc)
        _remove_objects(sc.collection.all_objects)
        bpy.data.scenes.remove(sc)
    coll = bpy.data.collections.get(name)
    if coll:
        _remove_objects(coll.objects)
        bpy.data.collections.remove(coll)


def build(name, fn, sc=None):
    """Build a model into a collection of its name: inside `sc`, or in a new scene of that name
    (replacing an older one)."""
    if sc is None:
        if name != PREVIEW:
            _remove_scene(PREVIEW)  # its instances point at the model collections
        _remove_scene(name)
        sc = bpy.data.scenes.new(name)
    sc.unit_settings.system, sc.unit_settings.scale_length = "METRIC", 1.0
    coll = bpy.data.collections.new(name)
    sc.collection.children.link(coll)
    m = Model(name)
    fn(m)
    return sc, m.build(coll)


def build_all(names=None):
    for name, fn, _, _ in MODELS:
        if names is None or name in names:
            build(name, fn)


# ---------------------------------------------------------------- saving (background Blender only)
# Blender 5.2 crashed when saving from the live session: bpy.data.libraries.write with a Scene
# (BKE_view_layer_copy_data), and an FBX export from a scene that wasn't shown. So saving runs in a
# separate headless Blender, one fresh empty file per model, with save_as_mainfile and a selection-only
# FBX export, and never touches a Blender the user has open:
#   blender -b --factory-startup --python build_safehouse_art.py

def export_fbx(obj, path):
    """Export `obj` alone from the current scene."""
    vl = bpy.context.view_layer
    for o in bpy.context.scene.objects:
        o.select_set(False)
    obj.select_set(True)
    vl.objects.active = obj
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"},
                             apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             use_mesh_modifiers=True, mesh_smooth_type="FACE", add_leaf_bones=False,
                             bake_anim=False, path_mode="AUTO")


def save_all(names=None):
    """Write <Name>.blend (the model alone in one scene) and <Name>.fbx for each model."""
    assert bpy.app.background, "save from a headless Blender: blender -b --factory-startup --python build_safehouse_art.py"
    for name, fn, _, _ in MODELS:
        if names is not None and name not in names:
            continue
        bpy.ops.wm.read_factory_settings(use_empty=True)
        sc = bpy.context.scene
        sc.name = name
        _, obj = build(name, fn, sc)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, name + ".blend"), compress=True)
        export_fbx(obj, os.path.join(OUT, name + ".fbx"))
        print("[TC] saved", name)


# ---------------------------------------------------------------- preview of the set

def preview_room(m):
    """Greybox walls and window frame from SafehouseBuilder.BuildRoom (preview only, not exported)."""
    def ub(key, pos, size, bevel=0.0):
        m.box(key, (size[0], size[2], size[1]), B(*pos), bevel=bevel)
    ub("Wood", (0, -0.05, -0.3), (5.4, 0.1, 4.8))
    ub("Cream", (-2.65, 1.35, -0.3), (0.1, 2.8, 4.8))
    ub("Cream", (2.65, 1.35, -0.3), (0.1, 2.8, 4.8))
    ub("Cream", (-1.05, 1.35, 2.05), (3.1, 2.8, 0.1))
    ub("Cream", (2.25, 1.35, 2.05), (0.7, 2.8, 0.1))
    ub("Cream", (1.2, 0.5, 2.05), (1.4, 1.0, 0.1))
    ub("Cream", (1.2, 2.475, 2.05), (1.4, 0.55, 0.1))
    ub("Cream", (0, 2.75, -0.3), (5.4, 0.1, 4.8))
    ub("Trim", (0, 0.06, 1.99), (5.3, 0.12, 0.02))
    ub("Trim", (1.2, 1.0, 1.97), (1.6, 0.06, 0.2))
    ub("Trim", (1.2, 1.6, 2.05), (0.05, 1.2, 0.1))
    ub("Trim", (1.2, 1.62, 2.05), (1.4, 0.05, 0.1))
    ub("Trim", (1.2, 2.2, 2.03), (1.5, 0.06, 0.12))
    ub("Trim", (0.5, 1.6, 2.03), (0.06, 1.26, 0.12))
    ub("Trim", (1.9, 1.6, 2.03), (0.06, 1.26, 0.12))
    ub("Honey", (0, 0.005, 0.4), (2.6, 0.01, 1.8))  # rug


PREVIEW = "SafehousePreview"


def preview(path=None, size=(640, 360), sc=None):
    """Lay the models out like the safehouse, in `sc` or a new scene, and render to `path` if given.
    Needs the model collections (build_all) first."""
    name = PREVIEW
    sc, _ = build(name, preview_room, sc)
    for model, _, pos, yrot in MODELS:
        inst = bpy.data.objects.new(model + " (instance)", None)
        inst.instance_type, inst.instance_collection = "COLLECTION", bpy.data.collections[model]
        inst.location, inst.rotation_euler = B(*pos), (0, 0, math.radians(-yrot))
        sc.collection.objects.link(inst)
    cam_data = bpy.data.cameras.new(name)
    cam_data.sensor_fit, cam_data.angle_y, cam_data.clip_start, cam_data.clip_end = "VERTICAL", math.radians(50), 0.05, 800
    cam = bpy.data.objects.new(name + " Camera", cam_data)
    eye, target = Vector(B(0, 1.5, -1.7)), Vector(B(0, 1.12, 1.6))
    cam.location, cam.rotation_euler = eye, (target - eye).to_track_quat("-Z", "Y").to_euler()
    sc.collection.objects.link(cam)
    sc.camera = cam
    sun_data = bpy.data.lights.new(name + " Sun", "SUN")
    sun_data.energy, sun_data.color, sun_data.angle = 3.5, (1.0, 0.82, 0.6), math.radians(3)
    sun = bpy.data.objects.new(name + " Sun", sun_data)
    sun.rotation_euler = Vector((0.332, 0.912, -0.242)).to_track_quat("-Z", "Y").to_euler()
    sc.collection.objects.link(sun)
    for lname, pos, energy, color in (("Lamp", (-1.05, 1.05, 1.35), 25, (1.0, 0.78, 0.52)),
                                      ("Fill", (0, 2.3, -0.6), 120, (1.0, 0.9, 0.78))):
        ld = bpy.data.lights.new(name + " " + lname, "POINT")
        ld.energy, ld.color, ld.shadow_soft_size = energy, color, 0.3
        lo = bpy.data.objects.new(ld.name, ld)
        lo.location = B(*pos)
        sc.collection.objects.link(lo)
    world = bpy.data.worlds.get(name) or bpy.data.worlds.new(name)
    if world.node_tree is None:
        world.use_nodes = True
    bg =next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs[0].default_value, bg.inputs[1].default_value = (0.95, 0.72, 0.48, 1), 0.6
    sc.world = world
    r = sc.render
    try:
        r.engine = "BLENDER_EEVEE"
        sc.eevee.taa_render_samples = 16
    except TypeError:
        r.engine = "BLENDER_WORKBENCH"
    r.resolution_x, r.resolution_y, r.resolution_percentage = size[0], size[1], 100
    r.image_settings.file_format = "PNG"
    sc.view_settings.view_transform = "AgX" if "AgX" in [i.identifier for i in
                                                        sc.view_settings.bl_rna.properties["view_transform"].enum_items] else sc.view_settings.view_transform
    if bpy.context.window:
        bpy.context.window.scene = sc  # render only the shown scene (see the note above export_fbx)
    if path:
        r.filepath = path
        bpy.ops.render.render(write_still=True)
    return sc


def render_preview(path):
    """Background Blender: every model in its own scene, the preview in the file's own scene."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    build_all()
    preview(path, sc=bpy.context.scene)


if __name__ == "__main__":
    if bpy.app.background:  # blender -b --factory-startup --python build_safehouse_art.py
        save_all()
        render_preview(os.path.join(OUT, "Preview.png"))
    else:                   # Text Editor > Run Script: build every model in its own scene, to look at
        build_all()
