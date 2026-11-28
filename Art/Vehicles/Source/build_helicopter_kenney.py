"""Tea & Crosshairs - the Dam helicopter remade in the style of Kenney's Car Kit (chunky toy shapes, soft
bevels, one "colormap" material sampling Kenney's colour sheet). Same parts, pivots and empties as
Art/Vehicles/Helicopter, so Level 8's code keeps working.

Headless:  blender -b --factory-startup --python Art/Vehicles/Source/build_helicopter_kenney.py -- [save preview]

Writes Art/Vehicles/HelicopterKenney.blend/.fbx and a copy in Assets/_Game/Models/Vehicles/Kenney/, next to the
Car Kit, so the FBX finds Textures/colormap.png there.
"""
import bpy, math, os, sys, shutil
from mathutils import Vector, Matrix

sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), "_Source"))
import tc_kit as K

OUT = os.path.join(K.ART, "Vehicles")
PROJECT = os.path.dirname(K.ART)
KENNEY_DIR = os.path.join(PROJECT, "Assets", "_Game", "Models", "Vehicles", "Kenney")
COLORMAP = os.path.join(KENNEY_DIR, "Textures", "colormap.png")
CARKIT = os.path.join(K.ART, "Downloads", "KenneyCarKit", "unpacked", "Models", "FBX format")

# Kenney's colour sheet: 16 columns x 4 rows (rows counted from the bottom); the cells used here
# (glass: the light-blue cell (1, 3); the near-white (1, 0) vanished against the white body)
CELL = {"White": (12, 1), "Stripe": (7, 0), "Trim": (5, 1), "Grey": (7, 1), "Glass": (1, 3),
        "Light": (3, 0), "Red": (5, 0)}
PAL = {"White": (1.0, 1.0, 1.0), "Stripe": (0.31, 0.43, 0.80), "Trim": (0.24, 0.24, 0.27), "Grey": (0.45, 0.46, 0.55),
       "Glass": (0.91, 0.96, 1.0), "Light": (1.0, 0.84, 0.20), "Red": (0.91, 0.31, 0.24)}


def colormap_material():
    mat = bpy.data.materials.get("colormap") or bpy.data.materials.new("colormap")
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Roughness"].default_value = 0.6
    tex = next((n for n in nt.nodes if n.type == "TEX_IMAGE"), None) or nt.nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(COLORMAP, check_existing=True)
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    return mat


def to_colormap(obj):
    """Point every face at its colour cell (a short vertical span, lighter higher up) and use one material."""
    me = obj.data
    uv = me.uv_layers.new(name="UVMap")
    names = [s.material.name for s in obj.material_slots]
    zs = [v.co.z for v in me.vertices]
    zmin, zmax = min(zs), max(zs)
    for poly in me.polygons:
        col, row = CELL[names[poly.material_index]]
        for li in poly.loop_indices:
            t = (me.vertices[me.loops[li].vertex_index].co.z - zmin) / max(zmax - zmin, 1e-6)
            uv.data[li].uv = ((col + 0.5) / 16, (row + 0.2 + 0.6 * t) / 4)
        poly.material_index = 0
    me.materials.clear()
    me.materials.append(colormap_material())


def part(name, fn, loc=(0, 0, 0)):
    m = K.Model(name, PAL)
    fn(m)
    tris = m.tris()
    obj = m.build()
    obj.location, obj["tris"] = loc, tris
    to_colormap(obj)
    return obj


# ---------------------------------------------------------------- the parts (Blender axes: front = -Y)

def body(m):
    # cabin: a chunky lower tub and a canopy with a sloped nose; the collider box is y -2.5..1.7, z 0.6..2.6
    m.box("White", (2.2, 4.0, 1.05), (0, -0.4, 1.12), bevel=0.32, segments=2)
    m.prism("White", [(-2.35, 1.5), (1.45, 1.5), (1.25, 2.6), (-1.55, 2.6)], 2.0, (0, 0, 0), (0, 0, 90), bevel=0.22)
    for s in (1, -1):
        m.box("Stripe", (0.06, 3.7, 0.24), (s * 1.08, -0.35, 1.22), bevel=0.03)               # stripe down each side
    m.box("Trim", (2.0, 3.6, 0.12), (0, -0.4, 0.62), bevel=0.05)                               # belly
    m.box("Light", (0.5, 0.08, 0.16), (0, -2.43, 1.0), bevel=0.04)                              # landing light
    # engine housing, mast
    m.box("White", (1.25, 1.9, 0.55), (0, 0.2, 2.8), bevel=0.18, segments=2)
    m.box("Grey", (0.5, 0.35, 0.3), (0, 1.15, 2.75), bevel=0.08)                                # exhaust
    m.cyl("Trim", 0.16, 0.32, (0, -0.4, 3.0), seg=10, bevel=0.03)
    # tail boom rising slightly, fin, stabiliser, a stripe at the tip
    m.cyl("White", 0.42, 6.9, (0, 1.2, 1.95), (-86.5, 0, 0), r2=0.2, seg=10, bevel=0.04)
    m.cyl("Stripe", 0.23, 0.5, (0, 7.6, 2.37), (-86.5, 0, 0), r2=0.2, seg=10)
    m.prism("Stripe", [(7.55, 2.1), (8.75, 2.1), (8.85, 3.65), (8.35, 3.7)], 0.2, (0, 0, 0), (0, 0, 90), bevel=0.06)
    m.box("Stripe", (2.1, 0.55, 0.12), (0, 6.9, 2.25), bevel=0.05)
    m.sphere("Red", 0.09, (0, 8.6, 3.72), seg=8, rings=5)
    for s, mat in ((1, "Red"), (-1, "Light")):
        m.sphere(mat, 0.08, (s * 1.08, 0.9, 2.2), seg=8, rings=5)                              # nav lights
    # chunky skids on struts
    for s in (1, -1):
        m.tube("Trim", [(s * 1.3, -2.25, 0.32), (s * 1.3, -2.05, 0.12), (s * 1.3, -1.7, 0.1), (s * 1.3, 1.5, 0.1)], 0.1, seg=8)
        for y in (-1.3, 0.8):
            m.tube("Trim", [(s * 1.3, y, 0.12), (s * 1.12, y, 0.45), (s * 0.85, y, 0.7)], 0.075, seg=6)
    # seats and a dashboard seen through the glass
    for s in (1, -1):
        m.box("Trim", (0.6, 0.55, 0.45), (s * 0.45, -0.35, 1.05), bevel=0.08)
        m.box("Trim", (0.6, 0.18, 0.75), (s * 0.45, -0.05, 1.5), bevel=0.08)
    m.box("Grey", (1.7, 0.45, 0.3), (0, -1.75, 1.75), (25, 0, 0), bevel=0.06)


def windscreen(m):
    a, b = Vector((0, -2.37, 1.62)), Vector((0, -1.58, 2.52))
    d = b - a
    ang = math.degrees(math.atan2(d.y, d.z))
    m.box("Glass", (1.72, 0.05, d.length * 0.92), tuple((a + b) / 2 + Vector((0, -0.03, 0))), (-ang, 0, 0), bevel=0.02)


def side_window(s):
    def fn(m):
        m.prism("Glass", [(-1.6, 1.68), (0.75, 1.68), (0.65, 2.42), (-1.3, 2.42)], 0.05, (s * 1.0, 0, 0), (0, 0, 90), bevel=0.015)
    return fn


def main_rotor(m):
    m.cyl("Trim", 0.26, 0.26, (0, 0, -0.13), seg=10, bevel=0.04)
    m.sphere("Grey", 0.14, (0, 0, 0.16), seg=8, rings=5)
    for a in (0, 90, 180, 270):
        r = Matrix.Rotation(math.radians(a), 4, "Z")
        m.box("Grey", (5.0, 0.38, 0.09), (2.7, 0, 0), (1.5, 0, 0), bevel=0.035, parent=r)
        m.box("Stripe", (0.35, 0.39, 0.1), (4.95, 0, 0), (1.5, 0, 0), bevel=0.03, parent=r)   # blade tips


def tail_rotor(m):
    m.cyl("Trim", 0.12, 0.16, (-0.02, 0, 0), (0, 90, 0), seg=8)
    for a in (0, 90):
        m.box("Grey", (0.08, 0.2, 1.55), (0.06, 0, 0), (a, 0, 0), bevel=0.03)


def build():
    objs = [part("Body", body), part("Windscreen", windscreen),
            part("Window Left", side_window(1)), part("Window Right", side_window(-1)),
            part("Main Rotor", main_rotor, (0, -0.4, 3.3)), part("Tail Rotor", tail_rotor, (0.28, 8.15, 2.6))]
    cushion = 1.3   # same seat and door empties as Art/Vehicles/Helicopter
    objs.append(K.empty("Seat Pilot", (-0.45, -0.35, cushion + 0.1 - 0.88), size=0.3))
    objs.append(K.empty("Seat Passenger", (0.45, -0.35, cushion + 0.1 - 0.88), size=0.3))
    objs.append(K.empty("Door Left", (1.9, -0.2, 0), (0, 0, -90), size=0.4))
    objs.append(K.empty("Door Right", (-1.9, -0.2, 0), (0, 0, 90), size=0.4))
    return objs


def save():
    K.fresh("HelicopterKenney")
    objs = build()
    K.save_blend(os.path.join(OUT, "HelicopterKenney.blend"))
    for path, mode in ((os.path.join(OUT, "HelicopterKenney.fbx"), "ABSOLUTE"),
                       (os.path.join(KENNEY_DIR, "HelicopterKenney.fbx"), "RELATIVE")):
        vl = bpy.context.view_layer
        for o in bpy.context.scene.objects:
            o.select_set(o in objs)
        vl.objects.active = objs[0]
        bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH", "EMPTY"},
                                 apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                                 axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                                 use_mesh_modifiers=True, mesh_smooth_type="FACE", add_leaf_bones=False,
                                 bake_anim=False, path_mode=mode)
    print("[TC] HelicopterKenney tris", sum(o.get("tris", 0) for o in objs), "dims", K.dims_unity(objs),
          "objects", [o.name for o in objs])


def preview():
    sc = K.fresh("Preview")
    root = K.empty("Heli", (0, 0, 0))
    for o in build():
        o.parent = root
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(CARKIT, "police.fbx"))
    car = [o for o in bpy.data.objects if o not in before]
    meshes = [o for o in car if o.type == "MESH"]
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in meshes for c in o.bound_box]
    length = max(max(p.y for p in pts) - min(p.y for p in pts), max(p.x for p in pts) - min(p.x for p in pts))
    croot = K.empty("Police", (4.2, -1.2, 0), (0, 0, 0))
    for o in car:
        if o.parent is None:
            o.parent = croot
    croot.scale = (4.6 / length,) * 3   # the game fits the Car Kit cars to 4.6 m long
    g = K.Model("Ground", {"Ground": (0.30, 0.31, 0.36)})
    g.box("Ground", (60, 60, 0.02), (0, 0, -0.01))
    g.build()
    K.preview_setup(sc, eye=(15.0, -16.0, 9.5), target=(1.6, 1.2, 1.4), lens_angle=34, size=(900, 520),
                    sun_dir=(0.4, 0.7, -0.6), world=(0.55, 0.56, 0.62), world_strength=1.0, sun=3.0)
    sc.view_settings.view_transform = "Standard"
    K.render(os.path.join(OUT, "HelicopterKenney_Preview.png"))
    print("[TC] police.fbx raw length", round(length, 3), "scaled by", round(4.6 / length, 3))


if __name__ == "__main__":
    want = K.args()
    if not want or "save" in want:
        save()
    if not want or "preview" in want:
        preview()
