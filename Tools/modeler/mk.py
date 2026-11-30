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
        bv.segments = style.BEVEL_SEGMENTS_HERO if hero else style.BEVEL_SEGMENTS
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


def box(name, size, color="Walls", family="Wood", at=(0, 0, 0), hero=False, taper=0.0, round_top=False):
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
    _finish(o, size, hero)
    return paint(o, color, family)


def cyl(name, radius, height, color="Walls", family="Wood", at=(0, 0, 0), sides=None, axis="Z", hero=False, taper=0.0):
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
    _finish(o, (2 * radius, 2 * radius, height), hero)
    return paint(o, color, family)


def lathe(name, profile, color="Walls", family="Lacquer", at=(0, 0, 0), sides=None, bevel=False):
    """Spin a (radius, z) profile listed bottom -> top. Profiles carry their own roundness, so no extra bevel by default."""
    rmax = max(r for r, _ in profile)
    sides = sides or max(10, min(32, int(2 * math.pi * rmax / 0.025)))
    bm = bmesh.new()
    rings = []
    for r, z in profile:
        ring = [bm.verts.new((r * math.cos(a), r * math.sin(a), z)) for a in (2 * math.pi * i / sides for i in range(sides))]
        rings.append(ring)
    for a, b in zip(rings, rings[1:]):
        for i in range(sides):
            j = (i + 1) % sides
            bm.faces.new((a[i], a[j], b[j], b[i]))
    for ring, flip in ((rings[0], True), (rings[-1], False)):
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


def group(name, children, at=(0, 0, 0)):
    """An empty parent (a named pivot), e.g. a lid hinge or an arm at the shoulder."""
    e = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(e)
    e.location = at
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


def export(root_name, objs, fbx_path, cls=None):
    """Parent everything under one identity root at the bottom centre, check the rules, write the FBX
    (same axis/scale convention as Tools/blender/kit.py: -Z forward, Y up, FBX_SCALE_ALL, no baked space transform).
    Returns the check report line; raises if the model breaks a hard rule."""
    root = bpy.data.objects.new(root_name, None)
    bpy.context.scene.collection.objects.link(root)
    for o in objs:
        if o.parent is None:
            mw = o.matrix_world.copy(); o.parent = root; o.matrix_world = mw
    allo = [root] + list(root.children_recursive)
    lo, hi = bounds(allo)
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
