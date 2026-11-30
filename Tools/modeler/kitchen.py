"""Kitchen redo (ART_DIRECTION v2 top-10 #7, art-staging/modeler/BRIEF-kitchen.md): the island and the brick ovens.

    D:\\Blender\\blender.exe -b --python Tools/modeler/kitchen.py -- [review.png]

Writes Assets/Art/Models/Modeler/Kitchen_Island.fbx and Kitchen_Oven.fbx (pivot bottom-centre, front = Blender +Y =
Unity +Z; Game art rotates them on placement). Santa-sized room (x1.6): island top at 0.9 m, ovens 1.4 m, ceiling 3.6 m.
Colours are ones the rooms already use: walnut 86563A, butcher block 9A6440, brick A8503A, copper C87533,
cream EBCB9F, iron 4A5A7A, soot door 2A1A14, fire FF8A2A / flame FFD15A, felt green 2E7D3E.
"""
import math, os, sys
import bpy

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mk, style  # noqa: E402

OUT = os.path.join(style.PROJECT, "Assets", "Art", "Models", "Modeler")
CEILING = 3.6

WALNUT, BLOCK, BRICK, COPPER = "86563A", "9A6440", "A8503A", "C87533"
CREAM, IRON, SOOT, FIRE, FLAME, GREEN, KICK = "EBCB9F", "4A5A7A", "2A1A14", "FF8A2A", "FFD15A", "2E7D3E", "6B3E26"


# ------------------------------------------------------------------ island (<= 3k tris)
def island():
    W, D, TOP = 2.0, 1.0, 0.9
    parts = []
    # Butcher-block top with a 4 cm overhang all round.
    parts.append(mk.box("Island_Top", (W + 0.08, D + 0.08, 0.06), BLOCK, "Wood", at=(0, 0, TOP - 0.06)))
    # Walnut body sitting on a recessed toe-kick (the box's "toy feature").
    parts.append(mk.box("Island_Body", (W - 0.06, D - 0.06, TOP - 0.06 - 0.10), WALNUT, "Wood", at=(0, 0, 0.10)))
    parts.append(mk.box("Island_ToeKick", (W - 0.22, D - 0.22, 0.10), KICK, "Paint", at=(0, 0, 0)))
    # Rounded corner legs, slightly proud of the body.
    for sx in (-1, 1):
        for sy in (-1, 1):
            parts.append(mk.cyl(f"Island_Leg{'R' if sx > 0 else 'L'}{'F' if sy > 0 else 'B'}", 0.055, TOP - 0.06, WALNUT, "Wood",
                                at=(sx * (W / 2 - 0.05), sy * (D / 2 - 0.05), 0), sides=14))
    # Two cream drawer fronts per long side, each with a round copper knob pull.
    for sy in (-1, 1):
        for sx in (-1, 1):
            x = sx * 0.43
            y = sy * (D / 2 - 0.03 + 0.014)
            parts.append(mk.box(f"Island_Drawer{'F' if sy > 0 else 'B'}{'R' if sx > 0 else 'L'}", (0.74, 0.028, 0.24), CREAM, "Paint",
                                at=(x, y, 0.56)))
            knob = mk.lathe(f"Island_Knob{'F' if sy > 0 else 'B'}{'R' if sx > 0 else 'L'}",
                            [(0.0, 0.0), (0.012, 0.0), (0.012, 0.012), (0.026, 0.022), (0.022, 0.034), (0.0, 0.036)], COPPER, "Metal", sides=12)
            knob.rotation_euler = (-sy * math.pi / 2, 0, 0)
            knob.location = (x, y + sy * 0.014, 0.68)
            parts.append(knob)
    # The only green: a felt tea towel draped over the east end of the top (no green box).
    e = W / 2 + 0.04
    path = [(e - 0.20, TOP + 0.004), (e - 0.05, TOP + 0.004), (e + 0.005, TOP - 0.02), (e + 0.012, TOP - 0.12),
            (e + 0.004, TOP - 0.30), (e - 0.004, TOP - 0.40)]
    towel = mk.ribbon("Island_TeaTowel", path, 0.30, 0.008, GREEN, "Felt", at=(0, 0.18, 0))
    parts.append(towel)
    return parts


# ------------------------------------------------------------------ oven (<= 4k tris)
def oven():
    W, D, H = 1.5, 1.0, 1.4
    fy = D / 2                                    # front face (Blender +Y = Unity +Z)
    parts = []
    parts.append(mk.box("Oven_Body", (W, D, H), BRICK, "Stone", at=(0, 0, 0)))
    parts.append(mk.box("Oven_Plinth", (W + 0.06, D + 0.06, 0.08), IRON, "Paint", at=(0, 0, 0)))
    parts.append(mk.box("Oven_Top", (W + 0.08, D + 0.08, 0.07), CREAM, "Stone", at=(0, 0, H)))
    # Arched mouth: a ring of chunky bevelled voussoir bricks around a sooty recess, fire inside.
    mw, mh, mz = 0.70, 0.62, 0.30
    r_out, r_in = mw / 2 + 0.10, mw / 2
    hs = mz + mh - mw / 2                           # spring line of the arch
    n = 7
    for i in range(n):
        a0, a1 = math.pi * i / n, math.pi * (i + 1) / n
        am = (a0 + a1) / 2
        rm = (r_out + r_in) / 2
        L = rm * (a1 - a0) - 0.012                  # tangential length, leaving a mortar gap
        brick = mk.box(f"Oven_ArchBrick{i}", (r_out - r_in - 0.01, 0.10, L), CREAM, "Stone")
        brick.rotation_euler = (0, -am, 0)          # local X radial, local Z along the arch
        cx, cz = rm * math.cos(am), hs + rm * math.sin(am)
        tz = (-math.sin(am), math.cos(am))          # the brick's local Z in world XZ
        brick.location = (cx - tz[0] * L / 2, fy + 0.03, cz - tz[1] * L / 2)   # pivot is the bottom centre
        parts.append(brick)
    for sx in (-1, 1):   # jamb bricks down to the sill
        parts.append(mk.box(f"Oven_Jamb{'R' if sx > 0 else 'L'}", (0.10, 0.10, hs - mz), CREAM, "Stone",
                            at=(sx * (r_in + 0.05), fy + 0.03, mz)))
    parts.append(mk.box("Oven_Sill", (mw + 0.30, 0.16, 0.06), CREAM, "Stone", at=(0, fy + 0.04, mz - 0.06)))
    recess = mk.extrude("Oven_Mouth", mk.arch_outline(mw, mh), 0.03, SOOT, "Paint", at=(0, fy - 0.025, mz))   # sooty back of the niche
    parts.append(recess)
    # Fire: two logs and a soft two-tone flame, glowing.
    for sx in (-1, 1):
        log = mk.cyl(f"Oven_Log{'R' if sx > 0 else 'L'}", 0.045, 0.42, KICK, "Wood", axis="X", sides=10)
        log.location = (0, fy + 0.035, mz + 0.01 + (0.05 if sx > 0 else 0))
        log.rotation_euler = (0, sx * 0.25, 0)   # crossed logs, visible in the arch
        parts.append(log)
    parts.append(mk.lathe("Oven_Flame", [(0.0, 0.0), (0.16, 0.03), (0.15, 0.12), (0.09, 0.24), (0.03, 0.33), (0.0, 0.36)],
                          FIRE, "Paint", at=(0, fy + 0.03, mz + 0.06), sides=12))
    parts[-1].scale = (1, 0.35, 1)   # flattened into the niche
    parts[-1].data.materials[0] = mk.material(FIRE, "Paint", glow=4.0)
    parts.append(mk.lathe("Oven_FlameCore", [(0.0, 0.0), (0.09, 0.02), (0.08, 0.09), (0.04, 0.17), (0.0, 0.21)],
                          FLAME, "Paint", at=(0, fy + 0.05, mz + 0.06), sides=10))
    parts[-1].scale = (1, 0.35, 1)
    parts[-1].data.materials[0] = mk.material(FLAME, "Paint", glow=6.0)
    light = mk.empty("LIGHT_FFC27A_2.5_5", at=(0, fy + 0.15, mz + 0.30))   # just in front of the fire, inside the arch
    # Iron door, swung open on its left hinge, with a chunky handle bar.
    door = mk.extrude("Oven_Door", mk.arch_outline(mw - 0.04, mh - 0.02), 0.035, IRON, "Paint", at=(0, 0, 0))
    handle = mk.cyl("Oven_DoorHandle", 0.018, 0.16, "6B3E26", "Wood", axis="Z", sides=10)
    handle.location = ((mw - 0.04) / 2 - 0.07, -0.05, (mh - 0.02) * 0.45)
    post = [mk.cyl(f"Oven_DoorHandlePost{i}", 0.012, 0.05, IRON, "Paint", axis="Y", sides=8) for i in (0, 1)]
    for i, p in enumerate(post):
        p.location = ((mw - 0.04) / 2 - 0.07, -0.05, (mh - 0.02) * 0.45 + 0.02 + i * 0.12)
    hinge = mk.group("Oven_DoorHinge", [door, handle] + post, at=(0, 0, 0))
    for c in hinge.children:
        c.location.x += (mw - 0.04) / 2          # pivot on the door's left edge
    hinge.location = (-(mw - 0.04) / 2, fy + 0.07, mz)
    hinge.rotation_euler = (0, 0, math.radians(105))   # swung open outward, toward the room
    parts += [hinge, light]
    # Copper hood: the room's one big accent shape, with a rolled lip, then the stovepipe to the ceiling.
    hz = H + 0.07 + 0.25
    parts.append(mk.box("Oven_HoodLip", (W + 0.14, D + 0.14, 0.08), COPPER, "Metal", at=(0, 0, hz)))
    parts.append(mk.box("Oven_Hood", (W + 0.06, D + 0.06, 0.70), COPPER, "Metal", at=(0, 0, hz + 0.08), taper=0.72, hero=True))
    pz = hz + 0.08 + 0.70
    parts.append(mk.cyl("Oven_PipeCollar", 0.17, 0.08, COPPER, "Metal", at=(0, 0, pz - 0.02), sides=16))
    parts.append(mk.cyl("Oven_Pipe", 0.12, CEILING - pz, IRON, "Paint", at=(0, 0, pz), sides=14))
    # Hood brackets down to the oven top (so the hood doesn't float).
    for sx in (-1, 1):
        parts.append(mk.box(f"Oven_HoodBracket{'R' if sx > 0 else 'L'}", (0.05, 0.05, 0.25), IRON, "Paint",
                            at=(sx * (W / 2 - 0.08), -D / 2 + 0.12, H + 0.07)))
    return parts


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    report = []
    mk.reset()
    report.append(mk.export("Kitchen_Island", island(), os.path.join(OUT, "Kitchen_Island.fbx"), cls="furniture"))
    if args:
        mk.review_render(args[0].replace(".png", "_island.png"))
    mk.reset()
    report.append(mk.export("Kitchen_Oven", oven(), os.path.join(OUT, "Kitchen_Oven.fbx"), cls="furniture"))
    if args:
        mk.review_render(args[0].replace(".png", "_oven.png"))
    print("KITCHEN\n" + "\n".join(report))


main()
