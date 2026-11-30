"""Map v3 (L2) grey-box: the five new spaces + the snowy courtyard, built with the Modeler style kit (Level design).

    D:\\Blender\\blender.exe -b --factory-startup --python Tools/level/map_v3.py -- [review_dir]

Writes Assets/Art/Models/Level/L2_<Space>.fbx, authored in world position (Unity metres; W() converts). Layout and
rules: vault/Design/Map-v3.md. Names Unity reads (AgentScripts/LevelL2.cs):
  COL_*            invisible boxes -> BoxColliders (walls, floors, shelves, stalls, the sleigh, fences)
  MAT_NN           part spawn anchors, 0.4 m above the floor, with a RING_ground / RING_up child
  WP_<room>_<n>    guide-arrow waypoints at every new doorway (doorway centre, 1 m up) and the attic stair
  POLE_Top / POLE_Bottom   the attic's one-way pole down into the belt room (Game Dev's ride)
  LIGHT_<hex>_<intensity>_<range>   unshadowed point lights
Walls that belong to the existing house (workshop.py, LVL_Grand) are NOT built here; Game art cuts their doors.
Grey-box only: Game art dresses every space to AR6 afterwards.
"""
import math, os, sys
import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(os.path.dirname(HERE), "modeler"))
import mk, style  # noqa: E402

OUT = os.path.join(style.PROJECT, "Assets", "Art", "Models", "Level")
ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
REVIEW = ARGS[0] if ARGS else None

T = 0.25                       # wall thickness
WALL, TRIM, FLOOR, LIGHTWOOD, SNOW = "Walls", "5E3A24", "7A4E32", "9A6440", "F7F2EA"
RED, GOLD, CREAM, TIN, CARAMEL, GREEN, NAVY = "Props", "Accent", "ElfSecondary", "ToyMetal", "ToyBrown", "ElfPrimary", "232B42"
DOOR_H = 2.6


def W(x, y, z):
    return (x, z, y)


def plaster(o):
    m = bpy.data.materials.get("MT_Plaster_F1E3C8") or bpy.data.materials.new("MT_Plaster_F1E3C8")
    o.data.materials.clear(); o.data.materials.append(m)
    return o


def col(parts, name, x0, x1, y0, y1, z0, z1):
    """An invisible collider box (Unity turns COL_* into a BoxCollider and drops the renderer)."""
    o = mk.box("COL_" + name, (x1 - x0, z1 - z0, y1 - y0), "Walls", "Paint", at=W((x0 + x1) / 2, y0, (z0 + z1) / 2))
    parts.append(o)


def floor(parts, name, x0, x1, z0, z1, color=FLOOR, fam="Wood", y=0.0):
    parts.append(mk.box(name + "_Floor", (x1 - x0, z1 - z0, 0.2), color, fam, at=W((x0 + x1) / 2, y - 0.2, (z0 + z1) / 2)))
    col(parts, name + "_Floor", x0, x1, y - 0.5, y, z0, z1)


def ceiling(parts, name, x0, x1, z0, z1, y):
    parts.append(mk.box(name + "_Ceiling", (x1 - x0, z1 - z0, 0.12), LIGHTWOOD, "Wood", at=W((x0 + x1) / 2, y, (z0 + z1) / 2)))


def wall(parts, name, along_x, at, lo, hi, y0, y1, doors=(), collide=True):
    """A plaster wall from y0 to y1 on the line x=at (along z) or z=at (along x), with door openings [(centre, width, height)]."""
    cuts = sorted((c - w / 2, c + w / 2, h) for c, w, h in doors)
    spans, x = [], lo
    for a, b, h in cuts:
        spans.append((x, a, y0, y1)); spans.append((a, b, max(y0, h), y1)); x = b
    spans.append((x, hi, y0, y1))
    for i, (a, b, c, d) in enumerate(spans):
        if b - a < 0.02 or d - c < 0.02:
            continue
        mid = (a + b) / 2
        size = (b - a, T, d - c) if along_x else (T, b - a, d - c)
        at3 = W(mid, c, at) if along_x else W(at, c, mid)
        parts.append(plaster(mk.box(f"{name}_{i}", size, WALL, "Paint", at=at3)))
        if collide:
            if along_x:
                col(parts, f"{name}_{i}", a, b, c, d, at - T / 2, at + T / 2)
            else:
                col(parts, f"{name}_{i}", at - T / 2, at + T / 2, c, d, a, b)
        if c <= 0.01:   # skirting, the AR6 trim
            ss = (b - a, T + 0.08, 0.14) if along_x else (T + 0.08, b - a, 0.14)
            parts.append(mk.box(f"{name}_Skirt{i}", ss, TRIM, "Wood", at=W(mid, 0, at) if along_x else W(at, 0, mid)))


def anchor(parts, name, x, y, z, ring=None):
    e = mk.empty(name, at=W(x, y, z)); parts.append(e)
    if ring:
        r = mk.empty("RING_" + ring, at=W(x, y, z)); r.parent = e; r.matrix_parent_inverse = e.matrix_world.inverted()
        parts.append(r)


def save(name, parts):
    print(mk.export(name, parts, os.path.join(OUT, name + ".fbx"), cls="landmark", recenter=False))
    if REVIEW:
        mk.review_render(os.path.join(REVIEW, name + ".png"), elf_ref=True)
    mk.reset()


# ------------------------------------------------------------------ Toy Warehouse (x 12.13..28, z -5..13, 8 m)
def warehouse():
    p, X0, X1, Z0, Z1, HT = [], 12.13, 28.0, -5.0, 13.13, 8.0
    floor(p, "Warehouse", X0, X1, Z0, Z1)
    ceiling(p, "Warehouse", X0, X1, Z0, Z1, HT)
    wall(p, "WH_East", False, X1, Z0 - T / 2, Z1 + T / 2, 0, HT)
    wall(p, "WH_North", True, Z1, X0, X1 + T / 2, 0, HT)
    wall(p, "WH_SouthShop", True, Z0, 20.0, X1 + T / 2, 0, HT, doors=[(25.0, 2.2, DOOR_H)])      # shared with the paint shop
    wall(p, "WH_SouthOverPostal", True, Z0, X0, 20.0, 3.6, HT, collide=False)                   # above the postal office's wall
    wall(p, "WH_WestTop", False, X0, Z0, Z1, 7.2, HT, collide=False)                             # above LVL_Grand's 7.2 m wall
    for i, ax in enumerate((15.5, 19.0, 22.5, 26.0)):   # tall shelf aisles with crates, 2.5 m apart
        z0, z1 = -2.0, 10.5
        for y in (0.0, 1.1, 2.2, 3.3, 4.4):
            p.append(mk.box(f"Shelf{i}_Board{y:.0f}", (1.0, z1 - z0, 0.08), LIGHTWOOD, "Wood", at=W(ax, y, (z0 + z1) / 2)))
        for zz in (z0, (z0 + z1) / 2, z1):
            p.append(mk.box(f"Shelf{i}_Post{zz:.0f}", (1.0, 0.12, 4.5), TRIM, "Wood", at=W(ax, 0, zz)))
        for k in range(5):
            zz = z0 + 1.2 + k * 2.3
            col_ = (RED, "ToyYellow", "Players3", GREEN, CARAMEL)[(i + k) % 5]
            p.append(mk.box(f"Shelf{i}_Crate{k}", (0.7, 0.8, 0.6), col_, "Wood", at=W(ax, 1.18 + (k % 3) * 1.1, zz), round_top=True))
        col(p, f"Shelf{i}", ax - 0.5, ax + 0.5, 0, 4.6, z0, z1)
        lad = mk.box(f"Ladder{i}", (0.5, 0.08, 4.8), CARAMEL, "Wood", at=W(ax - 0.62, 0, 3.0 + i * 1.5))   # rolling ladders, leaning
        lad.rotation_euler = (math.radians(12), 0, 0); p.append(lad)
    p.append(mk.empty("LIGHT_FFE3B0_2.2_12", at=W(20.0, 6.5, 4.0)))
    for n, (x, z) in {"MAT_23": (14.0, 0.0), "MAT_24": (20.8, 8.0), "MAT_25": (24.2, -2.0), "MAT_26": (27.0, 11.5)}.items():
        anchor(p, n, x, 0.4, z, "ground")
    for n, (x, z) in {"WP_Warehouse_1": (12.13, -2.5), "WP_Warehouse_2": (12.13, 10.0), "WP_Warehouse_3": (16.0, -5.0), "WP_Warehouse_4": (25.0, -5.0)}.items():
        anchor(p, n, x, 1.0, z)
    save("L2_Warehouse", p)


# ------------------------------------------------------------------ Paint & Candy Shop (x 20.13..30, z -17..-5, 4.5 m)
def paint_shop():
    p, X0, X1, Z0, Z1, HT = [], 20.13, 30.0, -17.0, -5.0, 4.5
    floor(p, "Shop", X0, X1, Z0, Z1, color="CDBBA2", fam="Stone")
    ceiling(p, "Shop", X0, X1, Z0, Z1, HT)
    wall(p, "Shop_East", False, X1, Z0 - T / 2, Z1 + T / 2, 0, HT)
    wall(p, "Shop_South", True, Z0, X0 - T / 2, X1 + T / 2, 0, HT)
    wall(p, "Shop_WestLow", False, X0, Z0 - T / 2, -13.0, 0, HT)                  # south of the postal office
    wall(p, "Shop_WestOverPostal", False, X0, -13.0, Z1, 3.6, HT, collide=False)   # above the postal office's east wall
    # striped counter facing the door from the postal office, candy jars and paint pots on stepped shelves
    p.append(mk.box("Counter", (3.0, 0.9, 0.75), RED, "Lacquer", at=W(25.0, 0, -13.2), round_top=True))
    for k in range(5):
        p.append(mk.box(f"CounterStripe{k}", (0.22, 0.92, 0.6), CREAM, "Paint", at=W(23.9 + k * 0.55, 0.08, -13.2)))
    col(p, "Counter", 23.5, 26.5, 0, 0.8, -13.65, -12.75)
    for y in (0.0, 0.7, 1.4):
        p.append(mk.box(f"Steps{y:.1f}", (0.6 + y * 0.4, 8.0, 0.08), LIGHTWOOD, "Wood", at=W(29.4 - y * 0.2, 0.6 + y, -11.0)))
    for k in range(9):
        jar_col = ("Players1", "ToyYellow", "Moods1", GREEN, "Moods3")[k % 5]
        p.append(mk.cyl(f"CandyJar{k}", 0.14, 0.32, jar_col, "Lacquer", at=W(29.5 - (k % 3) * 0.25, 0.68 + (k % 3) * 0.7, -14.5 + k * 0.85), sides=14))
    for k in range(7):   # paint pots in a stack on the floor by the south wall
        pot_col = (RED, "ToyYellow", "Players3", GREEN, CREAM, "Moods1", CARAMEL)[k]
        p.append(mk.cyl(f"PaintPot{k}", 0.2, 0.32, pot_col, "Lacquer", at=W(21.0 + (k % 4) * 0.5, 0.32 * (k // 4), -16.4), sides=16))
    col(p, "Steps", 28.8, 30.0, 0, 2.2, -15.0, -7.0)
    p.append(mk.empty("LIGHT_FFD9A0_1.6_8", at=W(25.0, 3.6, -11.0)))
    for n, (x, z) in {"MAT_27": (22.0, -8.0), "MAT_28": (28.5, -16.0), "MAT_29": (24.0, -15.6)}.items():
        anchor(p, n, x, 0.4, z, "ground")
    anchor(p, "WP_Shop_1", 20.13, 1.0, -9.0)
    save("L2_PaintShop", p)


# ------------------------------------------------------------------ Sleigh Loading Dock (x -12..12, z 13.13..27, 9 m)
def dock():
    p, X0, X1, Z0, Z1, HT = [], -12.13, 12.13, 13.13, 27.0, 9.0
    floor(p, "Dock", X0, X1, Z0, Z1, color="86563A")
    ceiling(p, "Dock", X0, X1, Z0, Z1, HT)
    wall(p, "Dock_North", True, Z1, X0 - T / 2, X1 + T / 2, 0, HT, doors=[(0.0, 10.0, 6.0)])   # open barn doors onto the snow
    wall(p, "Dock_East", False, X1, Z0, Z1 + T / 2, 0, HT)
    wall(p, "Dock_West", False, X0, Z0, Z1 + T / 2, 0, HT, doors=[(20.0, 8.0, 4.2)])          # the gate into the courtyard
    wall(p, "Dock_SouthOverRepair", True, Z0, X0, 0.0, 3.6, HT, collide=False)
    wall(p, "Dock_SouthOverBelt", True, Z0, 0.0, X1, 7.2, HT, collide=False)
    col(p, "Dock_BarnFence", -5.0, 5.0, 0, 3.0, Z1 - 0.2, Z1 + 0.2)                             # a look-out, not an exit
    for k in range(9):
        p.append(mk.box(f"Fence{k}", (0.12, 0.12, 1.1), CREAM, "Wood", at=W(-4.5 + k * 1.125, 0, Z1 - 0.1)))
    p.append(mk.box("FenceRail", (10.0, 0.1, 0.1), CREAM, "Wood", at=W(0, 0.9, Z1 - 0.1)))
    p.append(mk.box("SnowOutside", (14.0, 6.0, 0.3), SNOW, "Paint", at=W(0, -0.25, Z1 + 3.0)))
    sky = mk.box("NightOutside", (14.0, 0.1, 7.0), NAVY, "Paint", at=W(0, 0, Z1 + 6.0)); sky.data.materials[0] = mk.material(NAVY, "Paint", glow=0.6); p.append(sky)
    # the sleigh: the dock's one big landmark (red lacquer body, gold runners: gold = the good stuff)
    sx, sz = 0.0, 20.5
    p.append(mk.box("Sleigh_Body", (2.4, 4.4, 1.5), RED, "Lacquer", at=W(sx, 0.45, sz), hero=True, round_top=True))
    p.append(mk.box("Sleigh_Seat", (2.2, 1.0, 0.9), RED, "Lacquer", at=W(sx, 1.95, sz - 1.3), hero=True))
    for s in (-1, 1):
        p.append(mk.cyl(f"Sleigh_Runner{s}", 0.09, 5.0, GOLD, "Metal", axis="Y", at=W(sx + s * 1.0, 0.12, sz - 2.5), sides=12))
    for k in range(5):   # a sack mountain in the back of the sleigh
        p.append(mk.ball(f"Sleigh_Sack{k}", 0.55 - k * 0.05, CARAMEL, "Felt", at=W(sx - 0.5 + (k % 3) * 0.5, 1.95 + (k // 3) * 0.6, sz + 0.6 + (k % 2) * 0.6), squash=(1, 1, 0.9)))
    col(p, "Sleigh", sx - 1.3, sx + 1.3, 0, 2.6, sz - 2.6, sz + 2.4)
    for k in range(7):   # sacks along the east wall, odd count
        p.append(mk.ball(f"Sack{k}", 0.4 + (k % 3) * 0.08, CARAMEL, "Felt", at=W(10.8, 0, 15.5 + k * 1.5), squash=(1, 1, 1.1)))
    col(p, "Sacks", 10.2, 12.0, 0, 1.0, 15.0, 25.5)
    for x in (1.5, 3.3, 6.7, 8.5):   # the To Santa chutes coming through from the belt room's hatches
        ch = mk.box(f"Chute{x:.1f}", (0.8, 3.0, 0.08), TIN, "Metal", at=W(x, 0.2, 14.6)); ch.rotation_euler = (math.radians(-18), 0, 0); p.append(ch)
    p.append(mk.empty("LIGHT_FFE3B0_2.0_12", at=W(0.0, 6.0, 18.0)))
    for n, (x, z) in {"MAT_30": (-8.0, 22.0), "MAT_31": (4.0, 24.5), "MAT_32": (10.0, 17.0)}.items():
        anchor(p, n, x, 0.4, z, "ground")
    for n, (x, z) in {"WP_Dock_1": (10.6, 13.13), "WP_Dock_2": (-1.0, 13.13), "WP_Dock_3": (-12.13, 20.0)}.items():
        anchor(p, n, x, 1.0, z)
    save("L2_Dock", p)


# ------------------------------------------------------------------ Snowy courtyard (x -30..-12, z 5..27, plus x -38..-30, z 23..27)
def courtyard():
    p = []
    p.append(mk.box("Courtyard_Snow", (18.0, 22.0, 0.25), SNOW, "Paint", at=W(-21.0, -0.25, 16.0)))
    p.append(mk.box("Courtyard_SnowNW", (8.0, 4.0, 0.25), SNOW, "Paint", at=W(-34.0, -0.25, 25.0)))
    col(p, "Courtyard_Floor", -30.0, -12.0, -0.5, 0.0, 5.0, 27.0)
    col(p, "Courtyard_FloorNW", -38.0, -30.0, -0.5, 0.0, 23.0, 27.0)
    fences = [(True, 27.0, -38.0, -12.0), (True, 5.0, -30.0, -20.0), (False, -38.0, 23.0, 27.0)]
    for i, (ax, at, lo, hi) in enumerate(fences):   # a low picket fence, with a tall invisible collider so nobody leaves
        n = int((hi - lo) / 1.0)
        for k in range(n + 1):
            v = lo + k * (hi - lo) / n
            p.append(mk.box(f"Picket{i}_{k}", (0.1, 0.1, 1.1), CREAM, "Wood", at=W(v, 0, at) if ax else W(at, 0, v), taper=0.1))
        if ax:
            col(p, f"Fence{i}", lo, hi, 0, 3.0, at - 0.15, at + 0.15)
        else:
            col(p, f"Fence{i}", at - 0.15, at + 0.15, 0, 3.0, lo, hi)
    for k, (x, z) in enumerate(((-27.0, 8.0), (-15.0, 25.0), (-27.5, 20.0), (-14.5, 9.0))):   # lamp posts, two lit
        p.append(mk.cyl(f"LampPost{k}", 0.08, 2.6, TRIM, "Paint", at=W(x, 0, z), sides=10))
        lamp = mk.box(f"LampHead{k}", (0.3, 0.3, 0.36), "FFE3B0", "Paint", at=W(x, 2.6, z), round_top=True)
        lamp.data.materials[0] = mk.material("FFE3B0", "Paint", glow=4.0); p.append(lamp)
        if k < 2:
            p.append(mk.empty("LIGHT_FFD9A0_1.4_8", at=W(x, 2.7, z)))
    for k, (x, z, h) in enumerate(((-28.5, 14.0, 2.6), (-24.0, 25.5, 3.2), (-17.0, 21.0, 2.2))):   # fir trees (cones)
        for t in range(3):
            p.append(mk.cyl(f"Fir{k}_{t}", h * (0.42 - t * 0.11), h * 0.45, GREEN, "Felt", at=W(x, 0.3 + t * h * 0.28, z), taper=0.95, sides=12))
        col(p, f"Fir{k}", x - 0.5, x + 0.5, 0, 2.0, z - 0.5, z + 0.5)
    p.append(mk.box("Sled", (0.7, 1.4, 0.3), RED, "Lacquer", at=W(-20.5, 0.05, 12.0), round_top=True))
    p.append(mk.empty("MARK_SnowCourtyard", at=W(-21.0, 4.5, 16.0)))
    for n, (x, z) in {"MAT_33": (-22.0, 10.0), "MAT_34": (-27.0, 25.0)}.items():
        anchor(p, n, x, 0.4, z, "ground")
    anchor(p, "WP_Courtyard_1", -16.0, 1.0, 5.0)
    save("L2_Courtyard", p)


# ------------------------------------------------------------------ Reindeer Stables (x -38..-30, z 3..23, 6 m)
def stables():
    p, X0, X1, Z0, Z1, HT = [], -38.0, -30.0, 3.0, 23.0, 6.0
    floor(p, "Stables", X0, X1, Z0, Z1, color="A8957E", fam="Stone")
    ceiling(p, "Stables", X0, X1, Z0, Z1, HT)
    wall(p, "Stables_West", False, X0, Z0 - T / 2, Z1 + T / 2, 0, HT)
    wall(p, "Stables_South", True, Z0, X0, X1, 0, HT)
    wall(p, "Stables_North", True, Z1, X0, X1, 0, HT, doors=[(-34.0, 2.2, DOOR_H)])
    wall(p, "Stables_East", False, X1, Z0 - T / 2, Z1 + T / 2, 0, HT, doors=[(13.0, 3.2, 3.6)])   # barn door into the courtyard
    for k, z in enumerate((7.0, 11.0, 15.0, 19.0)):   # stall dividers along the west wall, 4 stalls
        p.append(mk.box(f"Stall{k}", (3.0, 0.15, 1.6), LIGHTWOOD, "Wood", at=W(-36.5, 0, z)))
        col(p, f"Stall{k}", -38.0, -35.0, 0, 1.6, z - 0.1, z + 0.1)
    for k, z in enumerate((5.0, 9.0, 17.0)):   # feed troughs and hay bales
        p.append(mk.box(f"Trough{k}", (0.6, 1.6, 0.5), TRIM, "Wood", at=W(-37.4, 0, z)))
        p.append(mk.box(f"Hay{k}", (0.9, 0.6, 0.5), "ToyYellow", "Felt", at=W(-31.0, 0, z + 1.5), round_top=True))
    for k, z in enumerate((9.0, 17.0)):   # two sleepy reindeer placeholders (felt), the AR6 "alive" moment
        body = mk.ball(f"Reindeer{k}_Body", 0.55, CARAMEL, "Felt", at=W(-36.5, 0.2, z), squash=(0.8, 1.4, 0.8)); p.append(body)
        p.append(mk.ball(f"Reindeer{k}_Head", 0.25, CARAMEL, "Felt", at=W(-36.5, 0.95, z - 0.75)))
        p.append(mk.ball(f"Reindeer{k}_Nose", 0.07, RED, "Lacquer", at=W(-36.5, 1.05, z - 1.0)))
        col(p, f"Reindeer{k}", -37.3, -35.7, 0, 1.3, z - 1.1, z + 0.9)
    p.append(mk.box("HayLoft", (2.5, 19.0, 0.2), LIGHTWOOD, "Wood", at=W(-36.75, 3.2, 13.0)))
    p.append(mk.empty("LIGHT_FFD9A0_1.4_8", at=W(-34.0, 4.6, 13.0)))
    for n, (x, z) in {"MAT_35": (-36.5, 5.8), "MAT_36": (-32.0, 15.0), "MAT_37": (-36.5, 21.5)}.items():
        anchor(p, n, x, 0.4, z, "ground")
    for n, (x, z) in {"WP_Stables_1": (-30.0, 13.0), "WP_Stables_2": (-34.0, 23.0)}.items():
        anchor(p, n, x, 1.0, z)
    save("L2_Stables", p)


# ------------------------------------------------------------------ Attic (x -12..12, z -5..13, floor 7.5 m, gable roof to 11.5 m)
def attic():
    p, X0, X1, Z0, Z1, FY, KNEE, RIDGE, RZ = [], -12.13, 12.13, -5.0, 13.13, 7.5, 8.3, 11.5, 4.0
    floor(p, "Attic", X0, X1, Z0, Z1, color=LIGHTWOOD, y=FY)
    wall(p, "Attic_South", True, Z0, X0, X1, FY, KNEE, doors=[(-11.0, 1.4, FY + 2.2)])
    wall(p, "Attic_North", True, Z1, X0, X1, FY, KNEE)
    for s, x in (("W", X0), ("E", X1)):   # gable ends
        g = mk.extrude(f"Attic_Gable{s}", [(Z0, 0.0), (Z1, 0.0), (Z1, KNEE - FY), (RZ, RIDGE - FY), (Z0, KNEE - FY)], T, WALL, "Paint")
        g.rotation_euler = (0, 0, math.pi / 2); g.location = W(x + T / 2, FY, 0); p.append(plaster(g))
        col(p, f"Attic_Gable{s}", x - T / 2, x + T / 2, FY, RIDGE, Z0, Z1)
    for s, (za, zb) in (("S", (Z0, RZ)), ("N", (Z1, RZ))):   # roof planes, with rafters every 2 m (the attic's motif)
        a, b = Vector(W(0, KNEE, za)), Vector(W(0, RIDGE, zb))
        d = b - a
        roof = mk.box(f"Roof{s}", (X1 - X0, d.length, 0.14), LIGHTWOOD, "Wood", at=(0, 0, 0))
        roof.rotation_mode = "QUATERNION"; roof.rotation_quaternion = Vector((0, 1, 0)).rotation_difference(d.normalized())
        roof.location = (a + b) / 2; p.append(roof)
        for k in range(13):
            x = X0 + 0.3 + k * 2.0
            r = mk.box(f"Rafter{s}{k}", (0.18, d.length, 0.22), TRIM, "Wood", at=(0, 0, 0))
            r.rotation_mode = "QUATERNION"; r.rotation_quaternion = roof.rotation_quaternion
            r.location = (Vector(W(x, KNEE, za)) + Vector(W(x, RIDGE, zb))) / 2 + Vector((0, 0, -0.18)); p.append(r)
    col(p, "Attic_RoofS", X0, X1, KNEE, RIDGE, Z0 - 0.2, Z0 + 0.2)
    col(p, "Attic_RoofN", X0, X1, KNEE, RIDGE, Z1 - 0.2, Z1 + 0.2)
    for k, (x, z, c) in enumerate(((-6.0, 8.0, "Moods1"), (2.0, 10.0, RED), (7.5, 0.5, GREEN), (-2.0, -2.5, "Players3"), (9.5, 9.0, CARAMEL))):   # old trunks
        p.append(mk.box(f"Trunk{k}", (1.0, 0.6, 0.6), c, "Wood", at=W(x, FY, z), round_top=True))
        col(p, f"Trunk{k}", x - 0.5, x + 0.5, FY, FY + 0.6, z - 0.3, z + 0.3)
    horse = mk.box("RockingHorse", (0.3, 1.1, 0.7), CARAMEL, "Lacquer", at=W(-8.0, FY + 0.15, 2.0), round_top=True); p.append(horse)
    for s in (-1, 1):
        rk = mk.box(f"Rocker{s}", (0.06, 1.3, 0.08), RED, "Lacquer", at=W(-8.0 + s * 0.12, FY, 2.0)); p.append(rk)
    # the pole: a hole in the attic floor over the belt room's east strip, down to the belt room floor (Game Dev's ride)
    px, pz = 11.0, 6.2
    p.append(mk.cyl("Pole", 0.06, FY + 1.2, TIN, "Metal", at=W(px, 0, pz), sides=12))
    p.append(mk.box("PoleRail", (1.4, 0.08, 0.9), TRIM, "Wood", at=W(px - 0.7, FY, pz)))
    anchor(p, "POLE_Top", px - 0.7, FY, pz)
    anchor(p, "POLE_Bottom", px, 0.0, pz + 0.8)
    p.append(mk.empty("LIGHT_FFD9A0_1.2_9", at=W(0.0, 10.0, 4.0)))
    for n, (x, z) in {"MAT_38": (-9.0, 1.0), "MAT_39": (8.0, 9.0), "MAT_40": (10.5, -3.5)}.items():
        anchor(p, n, x, FY + 0.4, z, "up")
    for n, (x, y, z) in {"WP_Attic_1": (-11.0, FY + 1.0, -5.0), "WP_Attic_2": (-11.0, 6.0, -12.9), "WP_Attic_3": (-11.0, 6.0, -14.87)}.items():
        anchor(p, n, x, y, z)
    save("L2_Attic", p)


def main():
    os.makedirs(OUT, exist_ok=True)
    if REVIEW:
        os.makedirs(REVIEW, exist_ok=True)
    mk.reset()
    warehouse(); paint_shop(); dock(); courtyard(); stables(); attic()


main()
