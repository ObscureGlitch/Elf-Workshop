"""Stations kit (ART_DIRECTION v2 top-10 #6, art-staging/modeler/BRIEF-stations-coop.md): the workbench, the belt
frame pieces, the wall input hatch and the "To Santa" output hatch.

    D:\\Blender\\blender.exe -b --python Tools/modeler/stations.py -- [review.png]

Visual replacements only. Tools/blender/workshop.py keeps placing the Station_N markers (Spawn, ToySpot, PartsDrop,
OutLane, FixPanel, PaperRoll, TapeStand) and the scrolling InBelt/OutBelt surfaces, so gameplay doesn't change.
Coordinates match workshop.py's layout, origin at each piece's floor centre, Blender +Y = Unity +Z:

  Station_Bench_P1..P4   bench centred on the station's bx; top surface exactly 0.6 m (Bench collider 2.7 x 0.6 x 1.7);
                         the player stands at -Y (Spawn z -1.7). PaperRoll stand at (+1.05, +0.35), TapeStand at
                         (+1.05, -0.35), as in workshop.py. Runner strip in the player colour.
  Belt_Frame_1m          one metre of frame + rails + roller caps along +Y, belt top at 0.75 m, 0.7 m wide (tile it).
  Belt_Leg / Belt_End    a leg (place every ~2.5 m) and a rounded end cap for each belt end.
  Hatch_In_P1..P4        the north-wall input hatch (opening centre 1.05 m), number plaque in the player colour.
  Hatch_ToSanta          the output hatch: the only gold in the stations kit, a warm glow behind felt flaps.
"""
import math, os, sys
import bpy

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mk, style  # noqa: E402

OUT = os.path.join(style.PROJECT, "Assets", "Art", "Models", "Modeler")
PCOL = ["E8B23A", "C8423F", "EBCB9F", "5868C0"]           # Palette.Players
STAGE, LIP, WALNUT, DARK, SLATE = "E3B98A", "D08F4E", "86563A", "5E3A24", "3A4256"   # stage: pale honey, the calm lightest mid-tone (v2 §5)
YELLOW, TIN, IRON, CREAM, RED, GOLD, FLAME, FUR = "FFE15A", "9FB4C2", "4A5A7A", "EBCB9F", "D2393D", "F5C542", "FFD15A", "F7F2EA"


# ------------------------------------------------------------------ workbench (elf-sized, 0.6 m top)
def bench(player):
    W, D, TOP, T = 2.6, 1.6, 0.6, 0.08
    p = []
    # The "stage": the lightest mid-tone in the room, calm and flat, so the toy reads on it.
    p.append(mk.box("Bench_Top", (W, D, T), STAGE, "Wood", at=(0, 0, TOP - T)))
    # Toy feature: a raised back lip that stops parts rolling off (back = +Y, away from the player).
    p.append(mk.box("Bench_BackLip", (W - 0.1, 0.06, 0.06), LIP, "Wood", at=(0, D / 2 - 0.05, TOP), round_top=True))   # a step darker than the stage
    p.append(mk.box("Bench_Apron", (W - 0.2, D - 0.2, 0.10), WALNUT, "Wood", at=(0, 0, TOP - T - 0.10)))
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.append(mk.box(f"Bench_Leg{'R' if sx > 0 else 'L'}{'B' if sy > 0 else 'F'}", (0.12, 0.12, TOP - T - 0.06), WALNUT, "Wood",
                            at=(sx * 1.15, sy * 0.7, 0.06), taper=0.12))
            p.append(mk.ball(f"Bench_Foot{'R' if sx > 0 else 'L'}{'B' if sy > 0 else 'F'}", 0.07, DARK, "Wood",
                             at=(sx * 1.15, sy * 0.7, 0), squash=(1, 1, 0.55)))
    p.append(mk.box("Bench_Shelf", (2.4, 1.4, 0.05), WALNUT, "Wood", at=(0, 0, 0.14)))
    # Player-colour felt runner along the front edge (as before, so the station reads as yours).
    p.append(mk.box("Bench_Runner", (W, 0.16, 0.012), PCOL[player], "Felt", at=(0, -0.72, TOP)))
    # Paper roll stand (right end, back): two iron forks holding the gift-paper roll.
    rx, ry = 1.05, 0.35
    for s in (-1, 1):
        p.append(mk.box(f"Bench_RollFork{'R' if s > 0 else 'L'}", (0.05, 0.06, 0.26), IRON, "Metal", at=(rx + s * 0.31, ry, TOP)))
    roll = mk.cyl("Bench_PaperRoll", 0.09, 0.55, CREAM, "Paint", axis="X", at=(rx - 0.275, ry, TOP + 0.16), sides=24)
    roll.data.materials[0] = bpy.data.materials.get("M_GiftPaper") or bpy.data.materials.new("M_GiftPaper")   # Unity maps this name to the striped paper
    p.append(roll)
    p.append(mk.cyl("Bench_RollCore", 0.035, 0.6, LIP, "Wood", axis="X", at=(rx - 0.30, ry, TOP + 0.215), sides=12))
    # Tape stand (right end, front): a chunky red dispenser with a cream tape roll and a tin cutter lip.
    tx, ty = 1.05, -0.35
    p.append(mk.box("Bench_TapeStand", (0.24, 0.16, 0.10), RED, "Lacquer", at=(tx, ty, TOP), round_top=True))
    p.append(mk.cyl("Bench_TapeRoll", 0.06, 0.05, CREAM, "Paint", axis="X", at=(tx - 0.025, ty, TOP + 0.08), sides=18))
    p.append(mk.box("Bench_TapeCutter", (0.05, 0.16, 0.03), TIN, "Metal", at=(tx + 0.12, ty, TOP + 0.08)))
    return p


# ------------------------------------------------------------------ belt pieces (top 0.75 m, 0.7 m wide)
def belt_frame():
    L, TOPB, W = 1.0, 0.75, 0.7
    p = [mk.box("Belt_FrameBody", (W + 0.1, L, 0.18), SLATE, "Paint", at=(0, 0, TOPB - 0.20))]
    for s in (-1, 1):
        p.append(mk.box(f"Belt_Rail{'R' if s > 0 else 'L'}", (0.06, L, 0.10), YELLOW, "Lacquer", at=(s * (W / 2 + 0.05), 0, TOPB - 0.03), hero=True, round_top=True))   # soft like the bench edge
        for yy in (-0.3, 0.3):   # roller caps every 0.6 m: tin, not gold (gold is only for the output hatch)
            p.append(mk.cyl(f"Belt_RollerCap{'R' if s > 0 else 'L'}{'+' if yy > 0 else '-'}", 0.06, 0.03, TIN, "Metal", axis="X",
                            at=(s * (W / 2 + 0.06) - (0.015 if s > 0 else -0.015) * 0, yy, TOPB - 0.10 - 0.06), sides=14))
    return p


def belt_leg():
    TOPB, W = 0.75, 0.7
    return [mk.box("Belt_Leg", (W, 0.10, TOPB - 0.20), SLATE, "Paint", at=(0, 0, 0), taper=0.08),
            mk.box("Belt_LegFoot", (W + 0.08, 0.16, 0.05), DARK, "Paint", at=(0, 0, 0))]


def belt_end():
    TOPB, W = 0.75, 0.7
    return [mk.cyl("Belt_EndRoller", 0.11, W + 0.1, SLATE, "Paint", axis="X", at=(-(W + 0.1) / 2, 0, TOPB - 0.20), sides=16),
            mk.cyl("Belt_EndCapL", 0.12, 0.04, YELLOW, "Lacquer", axis="X", at=(-(W / 2 + 0.09), 0, TOPB - 0.21), sides=16),
            mk.cyl("Belt_EndCapR", 0.12, 0.04, YELLOW, "Lacquer", axis="X", at=((W / 2 + 0.05), 0, TOPB - 0.21), sides=16)]


# ------------------------------------------------------------------ input hatch (north wall, player plaque)
def hatch_in(player):
    p = []
    cz, ow, oh = 1.05, 0.70, 0.55                     # opening centre height, size (workshop: frame 0.95 x 0.75)
    frame = mk.extrude("HatchIn_Frame", mk.arch_outline(ow + 0.24, oh + 0.22), 0.20, SLATE, "Paint", at=(0, -0.10, cz - (oh + 0.22) / 2))
    p.append(frame)
    p.append(mk.extrude("HatchIn_Mouth", mk.arch_outline(ow, oh), 0.02, "16202E", "Paint", at=(0, -0.115, cz - oh / 2)))
    for k in range(3):                               # cream rubber flaps, slightly ruffled
        f = mk.box(f"HatchIn_Flap{k}", (ow / 3 - 0.02, 0.025, oh - 0.12), CREAM, "Felt", at=(-ow / 3 + k * ow / 3, -0.13, cz - oh / 2 + 0.03))
        f.rotation_euler = (math.radians((-3, 2, -1)[k]), 0, 0)
        p.append(f)
    # Toy feature: a round number plaque in the player colour on a little bracket above the opening.
    p.append(mk.cyl("HatchIn_Plaque", 0.18, 0.05, PCOL[player], "Lacquer", axis="Y", at=(0, -0.16, cz + oh / 2 + 0.35), sides=24))
    p.append(mk.box("HatchIn_PlaqueBracket", (0.06, 0.06, 0.14), IRON, "Metal", at=(0, -0.10, cz + oh / 2 + 0.10)))
    return p


# ------------------------------------------------------------------ "To Santa" output hatch (the only gold)
def hatch_santa():
    p = []
    cz, ow, oh = 0.95, 0.85, 0.75
    p.append(mk.extrude("HatchSanta_Frame", mk.arch_outline(ow + 0.25, oh + 0.30), 0.30, DARK, "Wood", at=(0, -0.15, cz - (oh + 0.30) / 2 - 0.05)))
    p.append(mk.extrude("HatchSanta_GoldTrim", mk.arch_outline(ow + 0.10, oh + 0.12), 0.04, GOLD, "Metal",
                        at=(0, -0.17, cz - (oh + 0.12) / 2), hero=True))
    p.append(mk.extrude("HatchSanta_Glow", mk.arch_outline(ow, oh), 0.02, FLAME, "Paint", at=(0, -0.05, cz - oh / 2), glow=3.5))
    for k in range(4):
        f = mk.box(f"HatchSanta_Flap{k}", (ow / 4 - 0.02, 0.03, oh - 0.18), CREAM, "Felt", at=(-ow * 3 / 8 + k * ow / 4, -0.19, cz - oh / 2 + 0.02))
        f.rotation_euler = (math.radians((-3, 2, -2, 1)[k]), 0, 0)
        p.append(f)
    # Cream plaque with a red Santa-hat silhouette and a fur brim: says where the gifts go. Gold star on top.
    pz = cz + oh / 2 + 0.42
    p.append(mk.box("HatchSanta_Plaque", (0.62, 0.05, 0.34), CREAM, "Paint", at=(0, -0.20, pz - 0.17), round_top=True))
    hat = mk.lathe("HatchSanta_PlaqueHat", [(0.0, 0.0), (0.10, 0.0), (0.09, 0.05), (0.05, 0.13), (0.015, 0.2), (0.0, 0.21)], RED, "Felt", sides=14)
    hat.rotation_euler = (0, math.radians(-15), 0); hat.scale = (1, 0.3, 1); hat.location = (-0.02, -0.235, pz - 0.10)
    p.append(hat)
    p.append(mk.box("HatchSanta_PlaqueBrim", (0.26, 0.04, 0.05), FUR, "Felt", at=(0, -0.24, pz - 0.14)))
    star = mk.lathe("HatchSanta_Star", [(0.0, 0.0), (0.07, 0.02), (0.07, 0.04), (0.0, 0.06)], GOLD, "Metal", sides=5)
    star.rotation_euler = (math.pi / 2, 0, 0); star.location = (0, -0.20, pz + 0.27)   # above the plaque
    p.append(star)
    return p


def build(name, parts, path, review, cls="furniture"):
    line = mk.export(name, parts, os.path.join(OUT, path), cls=cls, recenter=False)   # layout origins, see the docstring
    if review:
        mk.review_render(review.replace(".png", f"_{name}.png"), front=-1)   # stations face the player at Unity -Z (Blender -Y)
    return line


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    review = args[0] if args else None
    out = []
    for i in range(4):
        mk.reset(); out.append(build(f"Station_Bench_P{i + 1}", bench(i), f"Station_Bench_P{i + 1}.fbx", review if i == 0 else None))
    mk.reset(); out.append(build("Belt_Frame_1m", belt_frame(), "Belt_Frame_1m.fbx", review, cls="modular"))
    mk.reset(); out.append(build("Belt_Leg", belt_leg(), "Belt_Leg.fbx", None, cls="modular"))
    mk.reset(); out.append(build("Belt_End", belt_end(), "Belt_End.fbx", None, cls="modular"))
    for i in range(4):
        mk.reset(); out.append(build(f"Hatch_In_P{i + 1}", hatch_in(i), f"Hatch_In_P{i + 1}.fbx", review if i == 0 else None))
    mk.reset(); out.append(build("Hatch_ToSanta", hatch_santa(), "Hatch_ToSanta.fbx", review))
    print("STATIONS\n" + "\n".join(out))


main()
