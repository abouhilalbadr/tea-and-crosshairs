"""Tea & Crosshairs - shared helpers for the art scripts in Art/<Folder>/Source.

Everything runs in a headless Blender, one fresh empty file per model (no libraries.write, which crashed
Blender 5.2 with a Scene):
    blender -b --factory-startup --python Art/<Folder>/Source/build_<folder>.py -- [names...]

Axes. Blender is Z-up. With the FBX settings in export_fbx() (FBX Units Scale, -Z Forward, Y Up, Apply
Transform), a Blender point (x, y, z) arrives in Unity as (-x, z, -y). Models face Blender -Y, which is
Unity +Z (Unity forward). A character's left is Blender +X (Unity -X).
"""
import bpy, bmesh, math, os, sys
from mathutils import Matrix, Vector, Euler, Quaternion

ART = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def U(x, y, z):
    """Unity (x, y, z) -> Blender (x, y, z)."""
    return (-x, -z, y)


def _lin(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def material(name, rgb, rough=0.8, emit=0.0, alpha=1.0, metal=0.0):
    """A plain material with an exact name; base colour given in sRGB (the numbers a Unity Color uses)."""
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    if mat.node_tree is None:
        mat.use_nodes = True
    rgba = (*[_lin(c) for c in rgb], 1.0)
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = rgba
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metal
    if emit > 0:
        bsdf.inputs["Emission Color"].default_value = rgba
        bsdf.inputs["Emission Strength"].default_value = emit
    if alpha < 1:
        bsdf.inputs["Alpha"].default_value = alpha
        try:
            mat.surface_render_method = "BLENDED"
        except (AttributeError, TypeError):
            pass
    mat.diffuse_color = (*rgba[:3], alpha)
    mat["srgb"] = list(rgb)
    return mat


def _m(loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1), parent=None):
    m = (Matrix.Translation(loc) @ Euler([math.radians(a) for a in rot]).to_matrix().to_4x4()
         @ Matrix.Diagonal((*scale, 1.0)))
    return parent @ m if parent is not None else m


class Model:
    """One mesh object built from simple parts. mat=(name, rgb) or a name already used in this model.
    Optional rigid/linear skin weights per part (weight=bone name or callable(co) -> {bone: w})."""

    def __init__(self, name, palette=None):
        self.name, self.bm = name, bmesh.new()
        self.palette = dict(palette or {})   # material name -> sRGB
        self.mats, self.groups = [], []
        self.deform = self.bm.verts.layers.deform.verify()

    def _mat_index(self, mat):
        if isinstance(mat, tuple):
            name, rgb = mat
            self.palette[name] = rgb
        else:
            name = mat
        if name not in self.palette:
            raise KeyError(f"{self.name}: no colour for material {name}")
        if name not in self.mats:
            self.mats.append(name)
        return self.mats.index(name)

    def _done(self, faces, mat, smooth, recalc=False, weight=None):
        faces = [f for f in faces if f.is_valid]
        idx = self._mat_index(mat)
        for f in faces:
            f.material_index, f.smooth = idx, smooth
        if recalc:
            bmesh.ops.recalc_face_normals(self.bm, faces=faces)
        if weight is not None:
            self.weight(faces, weight)
        return faces

    def weight(self, faces, weight):
        verts = {v for f in faces for v in f.verts}
        for v in verts:
            ws = weight(v.co) if callable(weight) else {weight: 1.0}
            dv = v[self.deform]
            dv.clear()
            for bone, w in ws.items():
                if w <= 0:
                    continue
                if bone not in self.groups:
                    self.groups.append(bone)
                dv[self.groups.index(bone)] = w

    @staticmethod
    def _faces(verts):
        return {f for v in verts for f in v.link_faces}

    def _bevel(self, verts, bevel, segments=1):
        # Bevel replaces the part's faces, so collect them again from the vertices it leaves
        faces = self._faces(verts)
        if bevel > 0:
            edges = list({e for v in verts for e in v.link_edges})
            res = bmesh.ops.bevel(self.bm, geom=edges, offset=bevel, offset_type="OFFSET", segments=segments,
                                  profile=0.5, affect="EDGES", clamp_overlap=True)
            faces = {f for f in faces if f.is_valid} | set(res["faces"])
            faces |= {f for v in res["verts"] for f in v.link_faces}
            faces |= {f for v in verts if v.is_valid for f in v.link_faces}
        return faces

    # ---- primitives (each returns its faces)
    def box(self, mat, size, loc=(0, 0, 0), rot=(0, 0, 0), bevel=0.0, segments=1, parent=None, weight=None, smooth=False):
        v = bmesh.ops.create_cube(self.bm, size=1.0, matrix=_m(loc, rot, size, parent))["verts"]
        return self._done(self._bevel(v, bevel, segments), mat, smooth, weight=weight)

    def cyl(self, mat, r, h, loc=(0, 0, 0), rot=(0, 0, 0), r2=None, seg=12, smooth=True, bevel=0.0, scale=(1, 1, 1),
            parent=None, weight=None):
        """Cylinder (or cone with r2) standing on loc along its local +Z."""
        m = _m(loc, rot, parent=parent) @ Matrix.Diagonal((*scale, 1.0)) @ Matrix.Translation((0, 0, h / 2))
        v = bmesh.ops.create_cone(self.bm, cap_ends=True, cap_tris=False, segments=seg, radius1=r,
                                  radius2=r if r2 is None else r2, depth=h, matrix=m)["verts"]
        return self._done(self._bevel(v, bevel), mat, smooth, weight=weight)

    def sphere(self, mat, r, loc=(0, 0, 0), scale=(1, 1, 1), rot=(0, 0, 0), seg=12, rings=8, smooth=True, ico=0,
               parent=None, weight=None):
        m = _m(loc, rot, scale, parent)
        if ico:
            v = bmesh.ops.create_icosphere(self.bm, subdivisions=ico, radius=r, matrix=m)["verts"]
        else:
            v = bmesh.ops.create_uvsphere(self.bm, u_segments=seg, v_segments=rings, radius=r, matrix=m)["verts"]
        return self._done(self._faces(v), mat, smooth, weight=weight)

    def lathe(self, mat, profile, loc=(0, 0, 0), rot=(0, 0, 0), seg=12, smooth=True, scale=(1, 1, 1), cap=True,
              parent=None, weight=None):
        """Solid of revolution around local Z; profile = [(radius, z), ...]. Open ends are capped if cap."""
        m, bm = _m(loc, rot, scale, parent), self.bm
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
        if cap:
            for ring in (rings[0], rings[-1]):
                if len(ring) > 1:
                    faces.append(bm.faces.new(ring))
        return self._done(faces, mat, smooth, recalc=cap, weight=weight)

    def torus(self, mat, R, r, loc=(0, 0, 0), rot=(0, 0, 0), arc=(0, 360), seg=16, tseg=6, smooth=True, parent=None,
              weight=None, scale=(1, 1, 1)):
        """Ring in the local XY plane around Z, or an arc of it (degrees)."""
        m, bm = _m(loc, rot, scale, parent), self.bm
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
        return self._done(faces, mat, smooth, recalc=True, weight=weight)

    def prism(self, mat, pts, depth, loc=(0, 0, 0), rot=(0, 0, 0), smooth=False, parent=None, weight=None, bevel=0.0):
        """A flat outline in the local XZ plane, extruded `depth` along Y (centred); bevel softens the outline."""
        m, bm = _m(loc, rot, parent=parent), self.bm
        f = [bm.verts.new(m @ Vector((x, depth / 2, z))) for x, z in pts]
        b = [bm.verts.new(m @ Vector((x, -depth / 2, z))) for x, z in pts]
        n = len(pts)
        faces = [bm.faces.new(f), bm.faces.new(b)]
        faces += [bm.faces.new((f[i], f[(i + 1) % n], b[(i + 1) % n], b[i])) for i in range(n)]
        bmesh.ops.recalc_face_normals(bm, faces=faces)
        if bevel > 0:
            edges = list(faces[0].edges) + list(faces[1].edges)
            res = bmesh.ops.bevel(bm, geom=edges, offset=bevel, offset_type="OFFSET", segments=1, profile=0.5,
                                  affect="EDGES", clamp_overlap=True)
            faces = faces + list(res["faces"])
        return self._done(faces, mat, smooth, weight=weight)

    def shell(self, mat, r, loc, scale, keep, seg=24, rings=14, smooth=True, parent=None):
        """The part of a (scaled) UV sphere whose vertices pass keep(co): an open curved panel, e.g. glass."""
        m = _m(loc, (0, 0, 0), scale, parent)
        v = bmesh.ops.create_uvsphere(self.bm, u_segments=seg, v_segments=rings, radius=r, matrix=m)["verts"]
        drop = [x for x in v if not keep(x.co)]
        bmesh.ops.delete(self.bm, geom=drop, context="VERTS")
        faces = {f for x in v if x.is_valid for f in x.link_faces}
        return self._done(faces, mat, smooth)

    def quad(self, mat, pts, parent=None):
        """A single one-sided polygon through the given points (for flat decals); faces its winding normal."""
        m = parent if parent is not None else Matrix.Identity(4)
        f = self.bm.faces.new([self.bm.verts.new(m @ Vector(p)) for p in pts])
        return self._done([f], mat, False)

    def strip(self, mat, p1, p2, width, th, loc=(0, 0, 0), parent=None):
        """A bar from 3D point p1 to p2 with a square-ish section (width x th)."""
        p1, p2 = Vector(p1), Vector(p2)
        d = p2 - p1
        q = Vector((1, 0, 0)).rotation_difference(d.normalized())
        m = Matrix.Translation((p1 + p2) / 2 + Vector(loc)) @ q.to_matrix().to_4x4() @ Matrix.Diagonal((d.length, width, th, 1))
        if parent is not None:
            m = parent @ m
        v = bmesh.ops.create_cube(self.bm, size=1.0, matrix=m)["verts"]
        return self._done(self._faces(v), mat, False)

    def tube(self, mat, pts, r, seg=6, smooth=True, parent=None, weight=None):
        """A capped round tube along a 3D polyline."""
        bm = self.bm
        m = parent if parent is not None else Matrix.Identity(4)
        pts = [Vector(p) for p in pts]
        rings = []
        for i, p in enumerate(pts):
            d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
            q = Vector((0, 0, 1)).rotation_difference(d)
            rings.append([bm.verts.new(m @ (p + q @ Vector((r * math.cos(a), r * math.sin(a), 0))))
                          for a in (2 * math.pi * k / seg for k in range(seg))])
        faces = []
        for A, C in zip(rings, rings[1:]):
            for k in range(seg):
                faces.append(bm.faces.new((A[k], A[(k + 1) % seg], C[(k + 1) % seg], C[k])))
        faces += [bm.faces.new(rings[0]), bm.faces.new(rings[-1])]
        return self._done(faces, mat, smooth, recalc=True, weight=weight)

    def transform(self, matrix):
        bmesh.ops.transform(self.bm, matrix=matrix, verts=self.bm.verts[:])

    def build(self, collection=None, name=None, sharp_angle=42):
        for e in self.bm.edges:
            if len(e.link_faces) == 2 and e.calc_face_angle(0.0) > math.radians(sharp_angle):
                e.smooth = False
        mesh = bpy.data.meshes.new(name or self.name)
        self.bm.to_mesh(mesh)
        self.bm.free()
        for key in self.mats:
            spec = self.palette[key]  # sRGB tuple, or dict(rgb=..., emit=..., alpha=..., rough=..., metal=...)
            mesh.materials.append(material(key, **spec) if isinstance(spec, dict) else material(key, spec))
        obj = bpy.data.objects.new(name or self.name, mesh)
        for g in self.groups:
            obj.vertex_groups.new(name=g)
        (collection or bpy.context.scene.collection).objects.link(obj)
        return obj

    def tris(self):
        return sum(len(f.verts) - 2 for f in self.bm.faces)


def build_model(name, fn, palette, collection=None):
    m = Model(name, palette)
    fn(m)
    return m.build(collection)


def rounded_rect(w, h, rt, rb, n=3):
    """Outline (x, z) of a w x h rectangle standing on z=0, corner radius rt on top and rb at the bottom."""
    pts = []
    for cx, cz, r, a0 in ((w / 2 - rb, rb, rb, -90), (w / 2 - rt, h - rt, rt, 0),
                          (-w / 2 + rt, h - rt, rt, 90), (-w / 2 + rb, rb, rb, 180)):
        if r <= 0:
            pts.append((cx, cz))
            continue
        for i in range(n + 1):
            a = math.radians(a0 + 90 * i / n)
            pts.append((cx + r * math.cos(a), cz + r * math.sin(a)))
    return pts


# ---------------------------------------------------------------- files

def fresh(scene_name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.name = scene_name
    sc.unit_settings.system, sc.unit_settings.scale_length = "METRIC", 1.0
    return sc


def empty(name, loc=(0, 0, 0), rot=(0, 0, 0), size=0.1, parent=None, collection=None):
    e = bpy.data.objects.new(name, None)
    e.empty_display_type, e.empty_display_size = "ARROWS", size
    e.location, e.rotation_euler = loc, [math.radians(a) for a in rot]
    if parent is not None:
        e.parent = parent
    (collection or bpy.context.scene.collection).objects.link(e)
    return e


def save_blend(path):
    bpy.ops.wm.save_as_mainfile(filepath=path, compress=True)
    b1 = path + "1"
    if os.path.exists(b1):
        os.remove(b1)


def export_fbx(objs, path, apply_transform=True, anim=False, types=("MESH", "EMPTY")):
    """Export the given objects alone (selection only)."""
    vl = bpy.context.view_layer
    for o in bpy.context.scene.objects:
        o.select_set(False)
    for o in objs:
        o.select_set(True)
    vl.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types=set(types),
                             apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=apply_transform,
                             use_mesh_modifiers=True, mesh_smooth_type="FACE", add_leaf_bones=False,
                             use_armature_deform_only=False, armature_nodetype="NULL",
                             bake_anim=anim, bake_anim_use_all_actions=anim, bake_anim_use_nla_strips=False,
                             bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
                             path_mode="AUTO")


def tri_count(obj):
    return sum(len(p.vertices) - 2 for p in obj.data.polygons)


def dims_unity(obj_or_objs):
    """World bounding box size of the objects, as Unity (W, H, D)."""
    objs = obj_or_objs if isinstance(obj_or_objs, (list, tuple)) else [obj_or_objs]
    pts = [o.matrix_world @ Vector(c) for o in objs if o.type == "MESH" for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    s = hi - lo
    return (round(s.x, 3), round(s.z, 3), round(s.y, 3))


def args():
    """Names after '--' on the command line (empty = all)."""
    return sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []


# ---------------------------------------------------------------- preview render

def preview_setup(sc, eye, target, lens_angle=40, size=(640, 360), sun_dir=(0.45, 0.6, -0.55), world=(0.95, 0.80, 0.62),
                  world_strength=0.7, sun=3.2, ortho=None):
    cam_data = bpy.data.cameras.new("Preview")
    cam_data.sensor_fit, cam_data.angle_y = "VERTICAL", math.radians(lens_angle)
    cam_data.clip_start, cam_data.clip_end = 0.05, 3000
    if ortho:
        cam_data.type, cam_data.ortho_scale = "ORTHO", ortho
    cam = bpy.data.objects.new("Preview Camera", cam_data)
    eye, target = Vector(eye), Vector(target)
    cam.location, cam.rotation_euler = eye, (target - eye).to_track_quat("-Z", "Y").to_euler()
    sc.collection.objects.link(cam)
    sc.camera = cam
    sd = bpy.data.lights.new("Preview Sun", "SUN")
    sd.energy, sd.color, sd.angle = sun, (1.0, 0.85, 0.66), math.radians(4)
    so = bpy.data.objects.new("Preview Sun", sd)
    so.rotation_euler = Vector(sun_dir).to_track_quat("-Z", "Y").to_euler()
    sc.collection.objects.link(so)
    w = bpy.data.worlds.new("Preview")
    if w.node_tree is None:
        w.use_nodes = True
    bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs[0].default_value, bg.inputs[1].default_value = (*[_lin(c) for c in world], 1), world_strength
    sc.world = w
    r = sc.render
    try:
        r.engine = "BLENDER_EEVEE"
        sc.eevee.taa_render_samples = 16
    except TypeError:
        r.engine = "BLENDER_WORKBENCH"
    r.resolution_x, r.resolution_y, r.resolution_percentage = size[0], size[1], 100
    r.image_settings.file_format = "PNG"
    return cam


def render(path):
    bpy.context.scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
