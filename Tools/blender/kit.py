"""Shared Blender helpers for Elf Workshop models (Blender 5.x, run headless).

Units are meters, Blender Z-up; the FBX export converts to Unity Y-up (-Z forward).
Materials are named M_<HEX> (or M_Glow_<HEX> for emissive) so the Unity import builder
maps them onto Assets/Art/Materials by name. Colors mirror Assets/Scripts/Palette.cs.
"""
import math, os, random
import bpy, bmesh
from mathutils import Vector, Euler

# Palette.cs (plus room-only wood/stone shades that live in Palette.Room* once staged).
FLOOR, WALLS, GREEN, CREAM, LEATHER = "7A4E32", "F1E3C8", "2E7D3E", "EBCB9F", "6B3E26"
RED, SHADOW, GOLD, NAVY = "D2393D", "4A5A7A", "F5C542", "232B42"
YELLOW, CARAMEL, TIN = "FFE15A", "D08F4E", "9FB4C2"
WOOD_LIGHT, WOOD_DARK, WOOD_MID = "9A6440", "5E3A24", "86563A"
STONE, STONE_DARK, PINE, SNOW = "CDBBA2", "A8957E", "1F4A3A", "F4F1EA"
FIRE, FLAME, LANTERN, MOON = "FF8A2A", "FFD15A", "FFD27A", "FFF4D0"
WHITE_FUR, SKIN, NOSE, COAL = "F7F2EA", "F4C8A4", "E8907A", "2A3048"


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    random.seed(7)


def hexrgb(h):
    h = h.lstrip("#")
    srgb = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    lin = [c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in srgb]
    return (*lin, 1.0)


_mats = {}


def mat(h, glow=0.0, gloss=False, tex=None):
    """tex: 'Wood' | 'Plaster' | 'Stone' | 'Felt' | 'Rug' -> material MT_<tex>_<HEX>, tinted detail texture in Unity."""
    name = f"MT_{tex}_{h}" if tex else ("M_Glow_" if glow else "M_") + h + ("_Gloss" if gloss else "")
    if name in _mats:
        return _mats[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = hexrgb(h)
    bsdf.inputs["Roughness"].default_value = 0.25 if gloss else 0.75
    if glow:
        bsdf.inputs["Emission Color"].default_value = hexrgb(h)
        bsdf.inputs["Emission Strength"].default_value = glow
    _mats[name] = m
    return m


def _finish(obj, name, m, loc, rot, parent):
    obj.name = name
    if m is not None:
        obj.data.materials.clear()
        obj.data.materials.append(m)
    obj.location = loc
    obj.rotation_euler = Euler([math.radians(a) for a in rot])
    if parent:
        obj.parent = parent
    for p in obj.data.polygons:
        p.use_smooth = True
    return obj


def bevel(obj, width, segs=3):
    md = obj.modifiers.new("Bevel", "BEVEL")
    md.width = width
    md.segments = segs
    md.limit_method = "ANGLE"
    md.harden_normals = False
    return obj


def subsurf(obj, levels=1):
    md = obj.modifiers.new("Subsurf", "SUBSURF")
    md.levels = levels
    md.render_levels = levels
    return obj


def _obj(name, bm):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    return o


def box(name, size, loc=(0, 0, 0), m=None, rot=(0, 0, 0), r=0.02, segs=3, parent=None):
    """Rounded box: size (x, y, z) in meters, bevel radius r."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= size[0]; v.co.y *= size[1]; v.co.z *= size[2]
    o = _obj(name, bm)
    if r > 0:
        bevel(o, min(r, min(size) * 0.49), segs)
    return _finish(o, name, m, loc, rot, parent)


def cyl(name, radius, depth, loc=(0, 0, 0), m=None, rot=(0, 0, 0), verts=32, r=0.01, parent=None, r2=None):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=verts, radius1=radius, radius2=radius if r2 is None else r2, depth=depth)
    o = _obj(name, bm)
    if r > 0:
        bevel(o, r, 3)
    return _finish(o, name, m, loc, rot, parent)


def ball(name, radius, loc=(0, 0, 0), m=None, scale=(1, 1, 1), rot=(0, 0, 0), seg=14, parent=None):   # 14 segs: smooth enough with smooth shading, a quarter of the triangles
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=seg // 2, radius=radius)
    for v in bm.verts:
        v.co.x *= scale[0]; v.co.y *= scale[1]; v.co.z *= scale[2]
    o = _obj(name, bm)
    return _finish(o, name, m, loc, rot, parent)


def ring(name, major, minor, loc=(0, 0, 0), m=None, rot=(0, 0, 0), seg=32, parent=None):
    """Torus built straight from mesh data (no operator, so no scene re-evaluation per call)."""
    bm = bmesh.new()
    mn = 10
    rows = []
    for i in range(seg):
        a = i / seg * math.tau
        row = []
        for j in range(mn):
            b = j / mn * math.tau
            r = major + minor * math.cos(b)
            row.append(bm.verts.new((r * math.cos(a), r * math.sin(a), minor * math.sin(b))))
        rows.append(row)
    for i in range(seg):
        for j in range(mn):
            a, b_, c, d = rows[i][j], rows[(i + 1) % seg][j], rows[(i + 1) % seg][(j + 1) % mn], rows[i][(j + 1) % mn]
            bm.faces.new((a, b_, c, d))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = _obj(name, bm)
    return _finish(o, name, m, loc, rot, parent)


def blob(name, points, loc=(0, 0, 0), m=None, resolution=0.03, threshold=0.6, parent=None):
    """Metaball cluster -> mesh. points: [(x, y, z, radius)]. Great for beards, clouds, smoke, coal."""
    mb = bpy.data.metaballs.new(name)
    mb.resolution = resolution
    mb.render_resolution = resolution
    mb.threshold = threshold
    o = bpy.data.objects.new(name, mb)
    bpy.context.collection.objects.link(o)
    for x, y, z, rad in points:
        e = mb.elements.new()
        e.co = (x, y, z)
        e.radius = rad
    bpy.context.view_layer.objects.active = o
    for ob in bpy.context.selected_objects:
        ob.select_set(False)
    o.select_set(True)
    bpy.ops.object.convert(target="MESH")
    o = bpy.context.active_object
    return _finish(o, name, m, loc, (0, 0, 0), parent)


def empty(name, loc=(0, 0, 0), parent=None):
    o = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(o)
    o.location = loc
    if parent:
        o.parent = parent
    return o


def apply_all():
    """Apply modifiers so exports and joins see the final shape (one depsgraph pass for the whole scene)."""
    dg = bpy.context.evaluated_depsgraph_get()
    for o in list(bpy.context.scene.objects):
        if o.type != "MESH" or not o.modifiers:
            continue
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
        old = o.data
        o.modifiers.clear()
        o.data = me
        if old.users == 0:
            bpy.data.meshes.remove(old)


def join_by_material(group_parent, prefix):
    """Merge every mesh under group_parent that shares a material into one object: few draw calls in WebGL."""
    apply_all()
    by_mat = {}
    for o in group_parent.children_recursive:
        if o.type == "MESH" and o.data.materials:
            by_mat.setdefault(o.data.materials[0].name, []).append(o)
    for name, objs in by_mat.items():
        for ob in bpy.context.selected_objects:
            ob.select_set(False)
        for o in objs:
            mw = o.matrix_world.copy()
            o.parent = None
            o.matrix_world = mw
            o.select_set(True)
        bpy.context.view_layer.objects.active = objs[0]
        if len(objs) > 1:
            bpy.ops.object.join()
        j = bpy.context.active_object
        j.name = f"{prefix}_{name}"
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
        if name.startswith("MT_"):   # textured: box-project UVs at 1 tile per metre so every surface gets the same grain size
            bpy.ops.object.mode_set(mode="EDIT")
            bpy.ops.mesh.select_all(action="SELECT")
            bpy.ops.uv.cube_project(cube_size=1.0)
            bpy.ops.object.mode_set(mode="OBJECT")
        j.parent = group_parent


def export_fbx(path, root=None):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    for ob in bpy.context.selected_objects:
        ob.select_set(False)
    objs = [root] + list(root.children_recursive) if root else list(bpy.context.scene.objects)
    for o in objs:
        o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", use_mesh_modifiers=True, mesh_smooth_type="FACE",
                             bake_space_transform=False, object_types={"EMPTY", "MESH"}, add_leaf_bones=False)


def tris(root=None):
    objs = [root] + list(root.children_recursive) if root else bpy.context.scene.objects
    dg = bpy.context.evaluated_depsgraph_get()
    n = 0
    for o in objs:
        if o.type == "MESH":
            e = o.evaluated_get(dg)
            n += sum(len(p.vertices) - 2 for p in e.data.polygons)
    return n


def render(path, cam_loc, look_at, lens=28, size=(1280, 720), sun=True, world=(0.55, 0.45, 0.4), lights=()):
    """Eevee preview render for review (not used by the game)."""
    sc = bpy.context.scene
    engines = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]
    sc.render.engine = "BLENDER_EEVEE" if "BLENDER_EEVEE" in engines else engines[0]
    sc.render.resolution_x, sc.render.resolution_y = size
    sc.render.filepath = path
    if sc.world is None:
        sc.world = bpy.data.worlds.new("World")
    sc.world.use_nodes = True
    bg = sc.world.node_tree.nodes.get("Background")
    bg.inputs["Color"].default_value = (*world, 1)
    bg.inputs["Strength"].default_value = 0.6
    cam_data = bpy.data.cameras.new("PreviewCam")
    cam_data.lens = lens
    cam = bpy.data.objects.new("PreviewCam", cam_data)
    sc.collection.objects.link(cam)
    cam.location = cam_loc
    d = Vector(look_at) - Vector(cam_loc)
    cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
    sc.camera = cam
    made = [cam]
    if sun:
        ld = bpy.data.lights.new("Sun", "SUN")
        ld.energy = 2.5
        ld.color = hexrgb("FFE8C8")[:3]
        s = bpy.data.objects.new("Sun", ld)
        sc.collection.objects.link(s)
        s.rotation_euler = Euler((math.radians(50), 0, math.radians(30)))
        made.append(s)
    for loc, color, energy in lights:
        ld = bpy.data.lights.new("Pt", "POINT")
        ld.energy = energy
        ld.color = hexrgb(color)[:3]
        ld.shadow_soft_size = 0.3
        p = bpy.data.objects.new("Pt", ld)
        sc.collection.objects.link(p)
        p.location = loc
        made.append(p)
    try:
        sc.eevee.use_bloom = True
    except AttributeError:
        pass
    sc.view_settings.view_transform = "Standard"
    bpy.ops.render.render(write_still=True)
    for o in made:
        bpy.data.objects.remove(o, do_unlink=True)


def keep_upper(obj, axis=1):
    """Delete the mesh half below the local origin on `axis` (0 x, 1 y, 2 z): full torus -> arch."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co[axis] < -1e-4], context="VERTS")
    bm.to_mesh(obj.data)
    bm.free()
    return obj


def star(name, r_out, r_in, depth, loc=(0, 0, 0), m=None, rot=(0, 0, 0), parent=None):
    """Five-point star prism in the local XZ plane (faces -Y = toward the room in Unity)."""
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    ring_ = []
    for i in range(10):
        a = math.pi / 2 + i * math.pi / 5
        r = r_out if i % 2 == 0 else r_in
        ring_.append(bm.verts.new((r * math.cos(a), 0, r * math.sin(a))))
    f = bm.faces.new(ring_)
    ext = bmesh.ops.extrude_face_region(bm, geom=[f])
    for v in [e for e in ext["geom"] if isinstance(e, bmesh.types.BMVert)]:
        v.co.y += depth
    bmesh.ops.translate(bm, verts=bm.verts, vec=(0, -depth / 2, 0))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    bevel(o, depth * 0.3, 2)
    _finish(o, name, m, loc, rot, parent)
    for p in o.data.polygons:
        p.use_smooth = False
    return o


def tube(name, pts, radii, m=None, parent=None, res=24, loc=(0, 0, 0), sides=8):
    """Smooth tapered tube through points (Catmull-Rom), straight from mesh data. Rounded-ish closed ends."""
    from mathutils import Vector as V
    P = [V(p) for p in pts]
    R = list(radii)
    if len(P) == 2:
        P = [P[0], P[0].lerp(P[1], 0.5), P[1]]
        R = [R[0], (R[0] + R[-1]) / 2, R[-1]]
    sub = max(2, res // 6)
    path, rad = [], []
    for i in range(len(P) - 1):
        p0, p1, p2, p3 = P[max(i - 1, 0)], P[i], P[i + 1], P[min(i + 2, len(P) - 1)]
        for k in range(sub):
            t = k / sub
            t2, t3 = t * t, t * t * t
            path.append(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3))
            rad.append(R[i] + (R[i + 1] - R[i]) * t)
    path.append(P[-1]); rad.append(R[-1])
    n = sides
    bm = bmesh.new()
    rings_ = []
    up = V((0, 0, 1))
    prev_n = None
    for i, c in enumerate(path):
        tan = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)])
        tan = tan.normalized() if tan.length > 1e-6 else V((0, 0, 1))
        nrm = prev_n if prev_n is not None else (tan.cross(up) if abs(tan.dot(up)) < 0.95 else tan.cross(V((1, 0, 0))))
        nrm = (nrm - tan * nrm.dot(tan)).normalized()
        prev_n = nrm
        bi = tan.cross(nrm)
        rings_.append([bm.verts.new(c + (nrm * math.cos(a) + bi * math.sin(a)) * rad[i]) for a in [j / n * math.tau for j in range(n)]])
    for i in range(len(rings_) - 1):
        for j in range(n):
            bm.faces.new((rings_[i][j], rings_[i + 1][j], rings_[i + 1][(j + 1) % n], rings_[i][(j + 1) % n]))
    bm.faces.new(list(reversed(rings_[0])))
    bm.faces.new(rings_[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = _obj(name, bm)
    return _finish(o, name, m, loc, (0, 0, 0), parent)
