"""Builds the Modeler style kit: an elf base mesh, a toy-part kit and a prop kit, all made through mk.py so they
follow the rules in style.py. Saves Tools/modeler/kit/StyleKit.blend (one collection per kit) and a review render.

    D:\\Blender\\blender.exe -b --python Tools/modeler/build_kit.py -- [render.png]
"""
import math, os, sys
import bpy
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mk, style  # noqa: E402

OUT_BLEND = os.path.join(os.path.dirname(os.path.abspath(__file__)), "kit", "StyleKit.blend")


def collect(name, objs):
    col = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(col)
    for o in objs:
        for c in [o] + list(o.children_recursive):
            for uc in list(c.users_collection):
                uc.objects.unlink(c)
            col.objects.link(c)
    return col


# ------------------------------------------------------------------ elf base (proportions + scale reference)
def elf_base():
    """1.30 m with the hat. Head 42% of height, bean body, no visible neck, oversized mittens. Matte felt.
    A blockout to start every elf from (and the scale figure in every review render), not a finished elf."""
    H = style.SCALE["elf"]
    parts = []
    for s in (-1, 1):
        parts.append(mk.box(f"Boot{'L' if s > 0 else 'R'}", (0.15, 0.22, 0.12), "ElfLeather", "Felt", at=(0.085 * s, 0.02, 0)))
    body = mk.lathe("Body", [(0.0, 0.10), (0.17, 0.11), (0.21, 0.20), (0.205, 0.36), (0.17, 0.50), (0.10, 0.58), (0.0, 0.60)],
                    "ElfPrimary", "Felt")
    parts.append(body)
    head_r = H * 0.42 / 2                       # 0.273 m: head is 42% of total height
    parts.append(mk.ball("Head", head_r, "Skin0", "Felt", at=(0, 0, 0.55), squash=(1.05, 0.97, 1.0)))
    hat = mk.lathe("Hat", [(0.30, 0.0), (0.31, 0.03), (0.27, 0.06), (0.16, 0.15), (0.07, 0.26), (0.0, 0.345)], "ElfPrimary", "Felt",
                   at=(0, 0, 0.55 + 2 * head_r - 0.14))
    band = mk.lathe("HatBand", [(0.285, 0.0), (0.31, 0.02), (0.31, 0.07), (0.285, 0.09), (0.24, 0.09), (0.24, 0.0)], "Players0", "Felt",
                    at=(0, 0, 0.55 + 2 * head_r - 0.15))
    parts += [hat, band]
    for s in (-1, 1):
        arm = mk.cyl(f"Arm{'L' if s > 0 else 'R'}", 0.055, 0.26, "ElfPrimary", "Felt", at=(0.20 * s, 0, 0.30), taper=0.15)
        arm.rotation_euler = (0, math.radians(-25 * s), 0)
        mitten = mk.ball(f"Mitten{'L' if s > 0 else 'R'}", 0.085, "ElfLeather", "Felt", at=(0.29 * s, 0, 0.20))
        parts += [arm, mitten]
    return mk.group("KIT_ElfBase", parts)


# ------------------------------------------------------------------ toy-part kit (6-30 cm, lacquer / tin)
def toy_kit():
    items = []
    items.append(mk.box("Toy_Block", (0.12, 0.12, 0.12), "ToyYellow", "Lacquer", round_top=True))
    items.append(mk.box("Toy_BlockLong", (0.24, 0.12, 0.12), "Props", "Lacquer"))
    items.append(mk.cyl("Toy_Wheel", 0.07, 0.045, "ToyYellow", "Lacquer", axis="X"))
    items.append(mk.cyl("Toy_Peg", 0.014, 0.07, "Floor", "Wood"))
    items.append(mk.lathe("Toy_Knob", [(0.0, 0.0), (0.02, 0.0), (0.024, 0.01), (0.03, 0.03), (0.026, 0.045), (0.012, 0.055), (0.0, 0.057)], "Props", "Lacquer"))
    items.append(mk.lathe("Toy_Cone", [(0.0, 0.0), (0.09, 0.0), (0.095, 0.01), (0.06, 0.09), (0.02, 0.15), (0.0, 0.16)], "Props", "Lacquer"))
    items.append(mk.box("Toy_Fin", (0.03, 0.14, 0.16), "Props", "Lacquer", taper=0.4))
    items.append(mk.lathe("Toy_Button", [(0.0, 0.0), (0.035, 0.0), (0.04, 0.008), (0.036, 0.018), (0.02, 0.026), (0.0, 0.028)], "ToyYellow", "Lacquer"))
    items.append(mk.cyl("Toy_Can", 0.09, 0.22, "ToyMetal", "Metal"))
    items.append(mk.lathe("Toy_Bulb", [(0.0, 0.0), (0.018, 0.0), (0.02, 0.02), (0.04, 0.05), (0.036, 0.08), (0.018, 0.095), (0.0, 0.1)], "Accent", "Metal"))
    return items


# ------------------------------------------------------------------ prop kit (sized to the elf)
def prop_kit():
    items = []
    items.append(mk.box("Prop_Plank", (1.0, 0.18, 0.025), "Floor", "Wood"))            # planks 15-20 cm wide
    items.append(mk.box("Prop_Tile", (0.30, 0.30, 0.02), "Walls", "Wood"))              # tiles 30 cm
    items.append(mk.box("Prop_Shelf", (0.80, 0.30, 0.03), "Floor", "Wood"))
    items.append(mk.box("Prop_Leg", (0.06, 0.06, 0.56), "Floor", "Wood", taper=0.15))    # bench height 0.6 with a 4 cm top
    items.append(mk.box("Prop_BenchTop", (1.2, 0.6, 0.04), "ToyBrown", "Wood"))
    items.append(mk.ball("Prop_BunFoot", 0.04, "Floor", "Wood", squash=(1, 1, 0.8)))
    items.append(mk.box("Prop_Lip", (0.80, 0.03, 0.04), "Props", "Wood"))
    items.append(mk.cyl("Prop_Handle", 0.014, 0.14, "Accent", "Metal", axis="X"))               # door/drawer handle, mount at 0.6 m
    items.append(mk.box("Prop_Crate", (0.50, 0.45, 0.42), "ToyBrown", "Wood", round_top=True))
    items.append(mk.box("Prop_Seat", (0.40, 0.40, 0.35), "Props", "Felt", round_top=True))      # seat height 0.35
    return items


def lay_out(items, x0, z_step=0.0, gap=0.06, y=0.0):
    x = x0
    for o in items:
        lo, hi = mk.bounds([o] + list(o.children_recursive))
        w = hi.x - lo.x
        o.location.x += x - lo.x
        o.location.y = y
        x += w + gap
    return x


def render(path):
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items] else "BLENDER_EEVEE"
    sc.render.resolution_x, sc.render.resolution_y = 1920, 820
    sc.view_settings.view_transform = "Standard"
    world = bpy.data.worlds.new("W"); sc.world = world; world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.94, 0.89, 0.78, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.9
    floor = bpy.data.meshes.new("Floor"); floor.from_pydata([(-20, -20, 0), (20, -20, 0), (20, 20, 0), (-20, 20, 0)], [], [(0, 1, 2, 3)])
    fo = bpy.data.objects.new("Floor", floor); sc.collection.objects.link(fo)
    fm = bpy.data.materials.new("FloorShade"); fm.diffuse_color = (0.47, 0.30, 0.20, 1); fo.data.materials.append(fm)
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); sc.collection.objects.link(sun)
    sun.data.energy = 3.0; sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(35))
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); sc.collection.objects.link(cam); sc.camera = cam
    every = [o for o in sc.objects if o.type == "MESH" and o is not fo]
    lo, hi = mk.bounds(every)
    c = (lo + hi) / 2
    cam.data.type = "ORTHO"; cam.data.ortho_scale = max(hi.x - lo.x, (hi.z - lo.z) * 2.4) * 1.08
    cam.location = (c.x, lo.y - 6.0, c.z + 2.0)
    d = Vector((c.x, c.y, c.z)) - cam.location
    cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    mk.reset()
    elf = elf_base()
    toys = toy_kit()
    props = prop_kit()
    # Review layout: elf for scale, then toys (front row), props (back row).
    elf.location = (-0.6, 0, 0)
    lay_out(toys, 0.0, y=-0.45)
    lay_out(props, 0.0, y=0.55)
    collect("ElfBase", [elf]); collect("ToyKit", toys); collect("PropKit", props)
    report = [f"KIT_ElfBase: {mk.tris([elf] + list(elf.children_recursive))} tris, height {mk.bounds(list(elf.children_recursive))[1].z:.2f} m"]
    for o in toys + props:
        report.append(f"{o.name}: {mk.tris([o])} tris, {tuple(round(v, 3) for v in o.dimensions)} m, {o['mk_family']}/{o['mk_color']}")
    os.makedirs(os.path.dirname(OUT_BLEND), exist_ok=True)
    bpy.context.preferences.filepaths.save_version = 0   # no StyleKit.blend1 backup copies
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND, compress=True)
    if args:
        render(args[0])
    print("KIT_REPORT\n" + "\n".join(report))


main()
