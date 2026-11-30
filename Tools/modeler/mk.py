"""Modeler Blender style kit (bpy helpers). Every asset script builds through these, so assets come out matching:
bevel width from style.BEVEL_RATIO + Weighted Normals, the project's material names (M_<hex>, MT_<Tex>_<hex>, which
Unity's Imports.cs / MaterialPass.cs turn into felt / painted / lacquer / metal finishes), origin at the bottom centre,
metres, -Z forward export (ART_DIRECTION v2 §3-4).

    import sys; sys.path.insert(0, "Tools/modeler"); import mk
    mk.reset()
    b = mk.box("Crate", (0.5, 0.4, 0.5), color="ToyBrown", family="Wood")
    mk.export("Hide_Crate", [b], "Assets/Art/Models/Modeler/Hide_Crate.fbx")
"""
import math, os, sys
import bpy, bmesh
from mathutils import Vector, Matrix

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import style  # noqa: E402

PAL = dict(style.palette())


# ------------------------------------------------------------------ scene / materials
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.scene.unit_settings.scale_length = 1.0


def hexof(color):
    """A Palette.cs name ("ElfPrimary", "Players0") or a hex string ("C87533") -> upper-case hex."""
    if color in PAL:
        return "%02X%02X%02X" % tuple(round(c * 255) for c in PAL[color])
    h = color.lstrip("#").upper()
    assert len(h) == 6, f"not a palette name or hex: {color}"
    return h


def material(color, family, glow=0.0):
    """The project's material name for a colour + family (see style.FAMILY_NAMES), created once per name."""
    h = hexof(color)
    name = ("M_Glow_" + h) if glow else style.FAMILY_NAMES[family].format(h)
    m = bpy.data.materials.get(name)
    if m:
        return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    lin = [((c / 255) / 12.92) if c / 255 <= 0.04045 else (((c / 255) + 0.055) / 1.055) ** 2.4 for c in bytes.fromhex(h)]
    bsdf.inputs["Base Color"].default_value = (*lin, 1.0)
    f = style.FAMILIES[family]
    bsdf.inputs["Roughness"].default_value = f["roughness"]
    bsdf.inputs["Metallic"].default_value = f["metallic"]
    if glow:
        bsdf.inputs["Emission Color"].default_value = (*lin, 1.0)
        bsdf.inputs["Emission Strength"].default_value = glow
    return m


def paint(obj, color, family, glow=0.0):
    """Assign the material and box-project UVs at 1 tile per metre (the MT_ detail textures tile in world units)."""
    me = obj.data
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active.data
    for poly in me.polygons:
        n = poly.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        for li in poly.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            uv[li].uv = (co.y, co.z) if ax == 0 else (co.x, co.z) if ax == 1 else (co.x, co.y)
    me.materials.clear()
    me.materials.append(material(color, family, glow))
    obj["mk_color"], obj["mk_family"] = hexof(color), family
    return obj


# ------------------------------------------------------------------ shapes (all bevelled by rule)
def _obj(name, mesh):
    o = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(o)
    return o


def _finish(o, dims, hero=False, ratio=style.BEVEL_RATIO, bevel=True):
    """Rule bevel + Weighted Normals, applied, shaded smooth with flat faces between bevels."""
    if bevel:
        bv = o.modifiers.new("MK_Bevel", "BEVEL")
        bv.width = style.bevel_width(dims, ratio)
        bv.segments = 1 if bevel == "thin" else style.BEVEL_SEGMENTS_HERO if hero else style.BEVEL_SEGMENTS
        bv.limit_method = "ANGLE"
        bv.angle_limit = math.radians(40)
        bv.harden_normals = True
    for p in o.data.polygons:
        p.use_smooth = True
    wn = o.modifiers.new("MK_WeightedNormals", "WEIGHTED_NORMAL")
    wn.keep_sharp = True
    wn.weight = 100
    bpy.context.view_layer.objects.active = o
    for m in list(o.modifiers):
        bpy.ops.object.modifier_apply(modifier=m.name)
    return o


def box(name, size, color="Walls", family="Wood", at=(0, 0, 0), hero=False, taper=0.0, round_top=False, glow=0.0, bevel=True):
    """A bevelled box, origin at its bottom centre. taper: top shrink fraction (0.03 ~ a 2-5 degree lean on tall things).
    round_top: domes the top face slightly (one of the "toy features")."""
    w, d, h = size
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co = Vector((v.co.x * w, v.co.y * d, (v.co.z + 0.5) * h))
        if v.co.z > h * 0.5 and taper:
            v.co.x *= 1 - taper; v.co.y *= 1 - taper
    if round_top:
        top = [f for f in bm.faces if f.normal.z > 0.9]
        bmesh.ops.inset_region(bm, faces=top, thickness=min(w, d) * 0.12, depth=min(w, d, h) * 0.06)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    o = _obj(name, me); o.location = at
    _finish(o, size, hero, bevel=bevel)   # bevel="thin": one segment, for slivers (clock hands, ribbons) on a tight budget
    return paint(o, color, family, glow)


def cyl(name, radius, height, color="Walls", family="Wood", at=(0, 0, 0), sides=None, axis="Z", hero=False, taper=0.0, bevel=True):
    """A bevelled cylinder (sides from the detail rule: ~1 side per 2.5 cm of circumference, 8-32)."""
    sides = sides or max(8, min(32, int(2 * math.pi * radius / 0.025)))
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=sides, radius1=radius, radius2=radius * (1 - taper), depth=height)
    bmesh.ops.translate(bm, verts=bm.verts, vec=(0, 0, height / 2))
    if axis == "X":
        bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(math.pi / 2, 3, "Y"))
    elif axis == "Y":
        bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(-math.pi / 2, 3, "X"))
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    o = _obj(name, me); o.location = at
    _finish(o, (2 * radius, 2 * radius, height), hero, bevel=bevel)   # bevel=False only for thin rods (a rule bevel would just add triangles)
    return paint(o, color, family)


def lathe(name, profile, color="Walls", family="Lacquer", at=(0, 0, 0), sides=None, bevel=False, closed=False):
    """Spin a (radius, z) profile listed bottom -> top. Profiles carry their own roundness, so no extra bevel by default.
    closed: the profile is a loop (a ring, a track): join the last point back to the first instead of capping the ends."""
    rmax = max(r for r, _ in profile)
    sides = sides or max(10, min(32, int(2 * math.pi * rmax / 0.025)))
    bm = bmesh.new()
    rings = []
    for r, z in profile:
        ring = [bm.verts.new((r * math.cos(a), r * math.sin(a), z)) for a in (2 * math.pi * i / sides for i in range(sides))]
        rings.append(ring)
    for a, b in zip(rings, rings[1:] + (rings[:1] if closed else [])):
        for i in range(sides):
            j = (i + 1) % sides
            bm.faces.new((a[i], a[j], b[j], b[i]))
    for ring, flip in (() if closed else ((rings[0], True), (rings[-1], False))):
        if ring[0].co.xy.length > 1e-5:
            bm.faces.new(ring[::-1] if flip else ring)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    o = _obj(name, me); o.location = at
    zs = [z for _, z in profile]
    _finish(o, (2 * rmax, 2 * rmax, max(zs) - min(zs)), bevel=bevel)
    return paint(o, color, family)


def ball(name, radius, color="Walls", family="Felt", at=(0, 0, 0), squash=(1, 1, 1)):
    seg = max(10, min(28, int(2 * math.pi * radius / 0.025)))
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=max(6, seg // 2), radius=radius)
    for v in bm.verts:
        v.co = Vector((v.co.x * squash[0], v.co.y * squash[1], v.co.z * squash[2] + radius * squash[2]))
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    o = _obj(name, me); o.location = at
    _finish(o, (radius,) * 3, bevel=False)
    return paint(o, color, family)


def extrude(name, outline, depth, color="Walls", family="Paint", at=(0, 0, 0), hero=False, bevel=True, glow=0.0):
    """Extrude a closed 2D outline [(x, z), ...] (counter-clockwise, seen from the front) back along +Y by depth.
    The front face sits at y = 0 and faces -Y... rotate or place as needed. Bevelled by rule like box()."""
    bm = bmesh.new()
    front = [bm.verts.new((x, 0.0, z)) for x, z in outline]
    face = bm.faces.new(front)
    ext = bmesh.ops.extrude_face_region(bm, geom=[face])
    bmesh.ops.translate(bm, verts=[e for e in ext["geom"] if isinstance(e, bmesh.types.BMVert)], vec=(0, depth, 0))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    o = _obj(name, me); o.location = at
    xs = [x for x, _ in outline]; zs = [z for _, z in outline]
    _finish(o, (max(xs) - min(xs), depth, max(zs) - min(zs)), hero, bevel=bevel)
    return paint(o, color, family, glow)


def arch_outline(w, h, segs=10):
    """A door/oven-mouth outline: straight sides up to h - w/2, then a half-circle top. Width w, total height h."""
    r = w / 2; hs = h - r
    pts = [(-r, 0.0), (r, 0.0), (r, hs)]
    pts += [(r * math.cos(math.pi * i / segs), hs + r * math.sin(math.pi * i / segs)) for i in range(1, segs)]
    pts += [(-r, hs)]
    return pts


def ribbon(name, path_xz, width, thickness, color="ElfPrimary", family="Felt", at=(0, 0, 0)):
    """A soft strip (a tea towel, a cloth, a strap) following a path in the XZ plane, width along Y, given thickness."""
    bm = bmesh.new()
    rows = []
    for x, z in path_xz:
        rows.append([bm.verts.new((x, -width / 2, z)), bm.verts.new((x, width / 2, z))])
    for a, b in zip(rows, rows[1:]):
        bm.faces.new((a[0], b[0], b[1], a[1]))
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    o = _obj(name, me); o.location = at
    so = o.modifiers.new("MK_Thick", "SOLIDIFY"); so.thickness = thickness; so.offset = 1.0
    _finish(o, (width, width, thickness * 4), bevel=False)
    return paint(o, color, family)


def tube(name, pts, radius, color="Walls", family="Paint", at=(0, 0, 0), res=8, cyclic=False):
    """A round tube along a smooth path [(x, y, z), ...] (handles, pipes, springs), capped, ~res sides per quarter."""
    cu = bpy.data.curves.new(name, "CURVE")
    cu.dimensions = "3D"; cu.bevel_depth = radius; cu.bevel_resolution = max(1, res // 4); cu.use_fill_caps = True
    sp = cu.splines.new("NURBS"); sp.points.add(len(pts) - 1)
    for p, c in zip(sp.points, pts):
        p.co = (*c, 1.0)
    sp.use_endpoint_u = not cyclic; sp.use_cyclic_u = cyclic; sp.order_u = min(4, len(pts)); sp.resolution_u = 6
    co = bpy.data.objects.new(name + "_curve", cu)
    bpy.context.scene.collection.objects.link(co)
    me = bpy.data.meshes.new_from_object(co.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bpy.data.objects.remove(co); bpy.data.curves.remove(cu)
    o = _obj(name, me); o.location = at
    _finish(o, (radius * 2,) * 3, bevel=False)
    return paint(o, color, family)


def empty(name, at=(0, 0, 0)):
    """A named empty: LIGHT_<hex>_<intensity>_<range> becomes a real light in Unity (Imports.cs), others are anchors."""
    e = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(e)
    e.location = at
    e.empty_display_size = 0.1
    return e


def group(name, children, at=(0, 0, 0)):
    """An empty parent (a named pivot), e.g. a lid hinge or an arm at the shoulder."""
    e = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(e)
    e.location = at
    bpy.context.view_layer.update()
    for c in children:
        mw = c.matrix_world.copy(); c.parent = e; c.matrix_world = mw
    return e


# ------------------------------------------------------------------ measure / export
def tris(objs):
    dg = bpy.context.evaluated_depsgraph_get(); n = 0
    for o in objs:
        if o.type == "MESH":
            n += sum(len(p.vertices) - 2 for p in o.evaluated_get(dg).data.polygons)
    return n


def bounds(objs):
    lo, hi = Vector((1e9,) * 3), Vector((-1e9,) * 3)
    for o in objs:
        if o.type != "MESH":
            continue
        for c in o.bound_box:
            w = o.matrix_world @ Vector(c)
            lo = Vector(map(min, lo, w)); hi = Vector(map(max, hi, w))
    return lo, hi


def export(root_name, objs, fbx_path, cls=None, recenter=True):
    """Parent everything under one identity root at the bottom centre, check the rules, write the FBX
    (same axis/scale convention as Tools/blender/kit.py: -Z forward, Y up, FBX_SCALE_ALL, no baked space transform).
    Returns the check report line; raises if the model breaks a hard rule."""
    bpy.context.view_layer.update()   # world matrices must be current before re-parenting (stale = snaps to origin)
    root = bpy.data.objects.new(root_name, None)
    bpy.context.scene.collection.objects.link(root)
    for o in objs:
        if o.parent is None:
            mw = o.matrix_world.copy(); o.parent = root; o.matrix_world = mw
    allo = [root] + list(root.children_recursive)
    lo, hi = bounds(allo)
    if recenter:   # off for pieces authored at a fixed origin (a station bench, a wall hatch, a belt segment)
        shift = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
        for o in root.children:
            o.location -= shift
    bpy.context.view_layer.update()
    cls = cls or style.asset_class(root_name)
    n = tris(allo)
    lo_b, hi_b = style.BUDGETS[cls]
    bad = [o.name for o in allo if o.type == "MESH" and not any(m and m.name.startswith(("M_", "MT_")) for m in o.data.materials)]
    note = f"{root_name}: {cls} {n} tris (budget {lo_b}-{hi_b}){' OVER' if n > hi_b else ''}, size {tuple(round(v, 2) for v in (hi - lo))} m"
    if bad:
        raise ValueError(f"{root_name}: meshes without a palette material (M_/MT_): {bad}")
    if n > hi_b * 10:
        raise ValueError(note + " (10x over budget)")
    os.makedirs(os.path.dirname(fbx_path), exist_ok=True)
    for o in bpy.context.selected_objects:
        o.select_set(False)
    for o in allo:
        o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=fbx_path, use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", use_mesh_modifiers=True, mesh_smooth_type="OFF",
                             use_custom_props=False, bake_space_transform=False, object_types={"EMPTY", "MESH"},
                             add_leaf_bones=False, path_mode="STRIP")
    return note


def review_render(path, elf_ref=True, size=(1920, 820), back=6.0, front=1):
    """Orthographic review shot of everything in the scene on a warm ground, optionally beside the 1.30 m elf base
    (ART_DIRECTION v2 §11: every asset is screenshotted beside the elf before import)."""
    sc = bpy.context.scene
    if elf_ref and not bpy.data.objects.get("KIT_ElfBase"):
        kit = os.path.join(os.path.dirname(os.path.abspath(__file__)), "kit", "StyleKit.blend")
        with bpy.data.libraries.load(kit, link=False) as (src, dst):
            dst.collections = [c for c in src.collections if c == "ElfBase"]
        for c in dst.collections:
            sc.collection.children.link(c)
        lo, hi = bounds([o for o in sc.objects if o.type == "MESH" and not o.users_collection[0].name.startswith("ElfBase")])
        ref = bpy.data.objects["KIT_ElfBase"]
        ref.location = (lo.x - 0.6, 0, 0)
        bpy.context.view_layer.update()
    engines = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]
    sc.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in engines else "BLENDER_EEVEE"
    sc.render.resolution_x, sc.render.resolution_y = size
    sc.view_settings.view_transform = "Standard"
    world = bpy.data.worlds.new("W"); sc.world = world; world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.94, 0.89, 0.78, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.9
    fl = bpy.data.meshes.new("Floor"); fl.from_pydata([(-30, -30, 0), (30, -30, 0), (30, 30, 0), (-30, 30, 0)], [], [(0, 1, 2, 3)])
    fo = bpy.data.objects.new("ReviewFloor", fl); sc.collection.objects.link(fo)
    fm = bpy.data.materials.new("ReviewFloor"); fm.diffuse_color = (0.47, 0.30, 0.20, 1); fo.data.materials.append(fm)
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); sc.collection.objects.link(sun)
    sun.data.energy = 3.0; sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(35))
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); sc.collection.objects.link(cam); sc.camera = cam
    every = [o for o in sc.objects if o.type == "MESH" and o is not fo]
    lo, hi = bounds(every)
    c = (lo + hi) / 2
    cam.data.type = "ORTHO"; cam.data.ortho_scale = max(hi.x - lo.x, (hi.z - lo.z) * size[0] / size[1]) * 1.1
    cam.location = (c.x + back * 0.35, (hi.y + back) if front > 0 else (lo.y - back), c.z + back * 0.3)   # front=+1: faces Blender +Y (= Unity +Z)
    cam.rotation_euler = (Vector((c.x, c.y, c.z)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
