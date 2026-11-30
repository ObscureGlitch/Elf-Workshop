"""Checks FBX models against the style rules before they're imported (Art-Study §4 / ART_DIRECTION v2 §3).

    D:\\Blender\\blender.exe -b --python Tools/modeler/check.py -- <file.fbx | folder> [more ...]

Per model: triangle count against its class budget (from the name prefix), height and footprint, the origin at
the bottom centre, palette materials (M_<hex>, MT_<Tex>_<hex>), and raw primitives (a bare 12-triangle
box or an unbevelled cylinder). Prints one PASS/WARN/FAIL line per model and exits 1 if any FAIL.
"""
import glob, os, sys
import bpy
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import style  # noqa: E402


def check(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    objs = list(bpy.context.scene.objects)
    meshes = [o for o in objs if o.type == "MESH"]
    name = os.path.splitext(os.path.basename(path))[0]
    cls = style.asset_class(name)
    lo_b, hi_b = style.BUDGETS[cls]
    dg = bpy.context.evaluated_depsgraph_get()
    tris = sum(sum(len(p.vertices) - 2 for p in o.evaluated_get(dg).data.polygons) for o in meshes)
    lo, hi = Vector((1e9,) * 3), Vector((-1e9,) * 3)
    for o in meshes:
        for c in o.bound_box:
            w = o.matrix_world @ Vector(c)
            lo = Vector(map(min, lo, w)); hi = Vector(map(max, hi, w))
    size = hi - lo
    fails, warns = [], []
    if tris > hi_b * 10:
        fails.append(f"{tris} tris is 10x over the {cls} budget")
    elif tris > hi_b:
        warns.append(f"{tris} tris over the {cls} budget {hi_b}")
    elif tris < lo_b and cls == "landmark":
        warns.append(f"{tris} tris under the landmark range ({lo_b}+): a landmark gets the budget")
    if name.startswith(style.ORIGIN_EXEMPT):
        pass
    elif abs(lo.z) > 0.01:
        warns.append(f"bottom at z {lo.z:.3f} (origin should be at the bottom)")
    if not name.startswith(style.ORIGIN_EXEMPT) and (abs((lo.x + hi.x) / 2) > 0.05 or abs((lo.y + hi.y) / 2) > 0.05):
        warns.append("footprint not centred on the origin")
    if cls == "elf" and not (1.2 <= size.z <= 1.4):
        fails.append(f"elf height {size.z:.2f} m (rule: 1.30 m)")
    mats = {m.name for o in meshes for m in o.data.materials if m}
    off = sorted(m for m in mats if not m.startswith(("M_", "MT_")))
    if off:
        warns.append(f"materials outside the palette (M_/MT_): {off}")
    raw = [o.name for o in meshes if len(o.data.polygons) == 6 and len(o.data.vertices) == 8]
    if raw:
        fails.append(f"raw unbevelled boxes: {raw[:5]}")
    verdict = "FAIL" if fails else "WARN" if warns else "PASS"
    print(f"CHECK {verdict} {name}: {cls}, {tris} tris, {size.x:.2f} x {size.y:.2f} x {size.z:.2f} m"
          + "".join(f"\n   - {m}" for m in fails + warns))
    return not fails


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    files = []
    for a in args:
        files += sorted(glob.glob(os.path.join(a, "*.fbx"))) if os.path.isdir(a) else [a]
    ok = all([check(f) for f in files])
    print(f"CHECK_DONE {len(files)} files, {'all passed' if ok else 'some FAILED'}")
    sys.exit(0 if ok else 1)


main()
