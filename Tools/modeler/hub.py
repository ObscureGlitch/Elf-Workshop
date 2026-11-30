"""Hub furniture (art-staging/modeler/BRIEF-hub-furniture.md): mesh swaps for Level design's blockout boxes in Env_Hub.

    D:\\Blender\\blender.exe -b --python Tools/modeler/hub.py -- <out_dir> [review.png]

Sizes come from AgentScripts/LevelHub.cs (the colliders stay; these only replace the visuals). Origin at the floor
centre of each blockout pivot. FRONT IS +Y (Unity +Z): the blockouts are placed with LookRotation(at the tree / fire /
into the room), so their seat / customer / door side is local +Z, not -Z like the stations.

  Hub_Sofa_3Seat    collider 2.4 x 0.8 x 0.9, seat 0.35, back at z -0.4 (top 0.8), arms at x +-1.1
  Hub_Armchair      collider 1.0 x 0.7 x 0.9, wing back
  Hub_ShopCounter   collider 3.2 x 0.75 x 0.9, top 3.4 x 1.0 at 0.75, posts at x +-1.5 z -0.35, awning ~2.55 m
  Hub_Wardrobe      collider 1.8 x 2.4 x 1.0, hat-peg rail on local +X (the hat-stand side)
  Hub_CoffeeTable   the fireside cocoa table, r 0.3 x 0.5
  Hub_Podium        HUB_Podium: elves line up along local X, -1.6..1.6, so a stadium 4.2 x 1.5, not a round stage
"""
import math, os, sys
import bpy

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mk, style  # noqa: E402

BLUE, CREAM, RED, GOLD = "2E6A8E", "Walls", "Props", "Accent"   # brief: felt 2E6A8E body, F1E3C8 piping, red/gold cushions
WALNUT, DARK, HONEY, YELLOW = "86563A", "5E3A24", "ToyBrown", "ToyYellow"


# ------------------------------------------------------------------ soft seating (shared by the sofa and the armchair)
def seat_unit(pre, W, seats, cushions, wings=False):
    """W: overall width between the arm outsides. Seat top 0.37, back top 0.8, depth 0.9 like the blockout."""
    p, AW, D = [], 0.2 if not wings else 0.16, 0.9
    inner = W - 2 * AW
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.append(mk.cyl(f"{pre}_Foot{'R' if sx > 0 else 'L'}{'B' if sy > 0 else 'F'}", 0.05, 0.08, WALNUT, "Wood",
                            at=(sx * (W / 2 - 0.12), sy * 0.32, 0), sides=10, taper=0.2))
    p.append(mk.box(f"{pre}_Base", (inner, D - 0.1, 0.2), BLUE, "Felt", at=(0, 0.0, 0.08)))
    p.append(mk.box(f"{pre}_PipingFront", (inner, 0.04, 0.04), CREAM, "Felt", at=(0, (D - 0.1) / 2, 0.24)))
    cw = inner / seats
    for k in range(seats):                     # seat cushions: one per seat, domed (the soft "toy" read)
        x = -inner / 2 + cw * (k + 0.5)
        p.append(mk.box(f"{pre}_SeatCushion{k}", (cw - 0.02, 0.72, 0.11), BLUE, "Felt", at=(x, 0.06, 0.27), round_top=True))
    p.append(mk.box(f"{pre}_Back", (inner, 0.2, 0.72), BLUE, "Felt", at=(0, -0.35, 0.08), round_top=True, taper=0.03))
    p.append(mk.box(f"{pre}_PipingBack", (inner - 0.04, 0.04, 0.04), CREAM, "Felt", at=(0, -0.26, 0.76)))
    for s in (-1, 1):
        x = s * (W / 2 - AW / 2)
        p.append(mk.box(f"{pre}_Arm{'R' if s > 0 else 'L'}", (AW, D, 0.42), BLUE, "Felt", at=(x, 0, 0.08)))
        p.append(mk.cyl(f"{pre}_ArmRoll{'R' if s > 0 else 'L'}", AW * 0.62, D, BLUE, "Felt", axis="Y", at=(x, -D / 2, 0.5), sides=12))
        p.append(mk.cyl(f"{pre}_ArmPiping{'R' if s > 0 else 'L'}", AW * 0.64, 0.03, CREAM, "Felt", axis="Y", at=(x, D / 2 - 0.01, 0.5), sides=12))
        if wings:
            w = mk.box(f"{pre}_Wing{'R' if s > 0 else 'L'}", (0.1, 0.34, 0.42), BLUE, "Felt", at=(s * (inner / 2 - 0.02), -0.3, 0.56), round_top=True)
            w.rotation_euler = (0, 0, math.radians(-s * 12)); p.append(w)
    for k, (x, col) in enumerate(cushions):    # loose throw cushions, leaning on the back
        c = mk.box(f"{pre}_Throw{k}", (0.4, 0.13, 0.38), col, "Felt", at=(x, -0.2, 0.33), round_top=True)   # boxes, not spheres: 6 sofas
        c.rotation_euler = (math.radians(-14), math.radians((-6, 8, -4)[k % 3]), 0); p.append(c)
    return p


def sofa():
    return seat_unit("Sofa", 2.4, 3, [(-0.66, RED), (0.62, GOLD)])


def armchair():
    return seat_unit("Armchair", 1.0, 1, [(0.0, RED)], wings=True)


# ------------------------------------------------------------------ shop counter + awning
def counter():
    p, W, D, TOP = [], 3.2, 0.9, 0.75
    p.append(mk.box("Counter_Plinth", (W - 0.1, D - 0.05, 0.08), DARK, "Wood", at=(0, 0, 0)))
    p.append(mk.box("Counter_Body", (W - 0.2, D - 0.15, TOP - 0.15), HONEY, "Wood", at=(0, -0.02, 0.08)))
    for k in range(3):                          # panel insets on the customer side (+Y), a step darker
        x = (k - 1) * 0.98
        p.append(mk.box(f"Counter_Panel{k}", (0.8, 0.04, 0.36), WALNUT, "Wood", at=(x, (D - 0.15) / 2 - 0.02, 0.18), round_top=True))
    p.append(mk.box("Counter_Top", (3.4, 1.0, 0.08), CREAM, "Paint", at=(0, 0.05, TOP - 0.08)))
    # brass bell spot on the top (a little bell, not the ReadyBell)
    p.append(mk.lathe("Counter_Bell", [(0.0, 0.0), (0.075, 0.0), (0.075, 0.012), (0.06, 0.04), (0.045, 0.08), (0.012, 0.1), (0.0, 0.1)],
                      GOLD, "Metal", at=(1.15, 0.2, TOP), sides=16))
    p.append(mk.cyl("Counter_BellButton", 0.012, 0.03, GOLD, "Metal", at=(1.15, 0.2, TOP + 0.1), sides=8, bevel=False))
    # awning: two posts, a candy-striped felt canopy sloping down toward the customer, scalloped valance
    for s in (-1, 1):
        p.append(mk.cyl(f"Counter_Post{'R' if s > 0 else 'L'}", 0.06, 2.62, WALNUT, "Wood", at=(s * 1.5, -0.35, 0), sides=12))
    n, SW = 8, 3.6 / 8
    canopy = []
    for k in range(n):
        canopy.append(mk.box(f"Counter_Stripe{k}", (SW + 0.002, 1.5, 0.06), RED if k % 2 == 0 else CREAM, "Felt", at=(-1.8 + SW * (k + 0.5), 0, 0)))
    for k in range(n):
        r = SW / 2 - 0.005                      # half-disc scallops hanging under the front edge
        half = [(r * math.cos(math.pi + math.pi * i / 8), r * 0.8 * math.sin(math.pi + math.pi * i / 8)) for i in range(9)]
        canopy.append(mk.extrude(f"Counter_Scallop{k}", half, 0.03, CREAM if k % 2 == 0 else RED, "Felt",
                                 at=(-1.8 + SW * (k + 0.5), 0.72, 0.03)))
    aw = mk.group("Counter_Awning", canopy, at=(0, 0, 0))
    aw.location = (0, 0.15, 2.5); aw.rotation_euler = (math.radians(-15), 0, 0)
    p.append(aw)
    return p


# ------------------------------------------------------------------ wardrobe (doors on +Y, hat pegs on +X)
def wardrobe():
    p = [mk.box("Wardrobe_Plinth", (1.8, 1.0, 0.12), DARK, "Wood", at=(0, 0, 0)),
         mk.box("Wardrobe_Body", (1.7, 0.86, 1.95), WALNUT, "Wood", at=(0, -0.04, 0.1)),
         mk.box("Wardrobe_Crown", (1.86, 1.0, 0.14), WALNUT, "Wood", at=(0, 0, 2.05), round_top=True)]
    fy = 0.39
    for s in (-1, 1):
        x = s * 0.415
        p.append(mk.box(f"Wardrobe_Door{'R' if s > 0 else 'L'}", (0.8, 0.05, 1.8), RED, "Paint", at=(x, fy, 0.18)))
        for z in (0.32, 1.1):
            p.append(mk.box(f"Wardrobe_Panel{'R' if s > 0 else 'L'}{'U' if z > 1 else 'D'}", (0.56, 0.025, 0.6), CREAM, "Paint",
                            at=(x, fy + 0.04, z), round_top=True))
        p.append(mk.ball(f"Wardrobe_Knob{'R' if s > 0 else 'L'}", 0.055, YELLOW, "Lacquer", at=(s * 0.08, fy + 0.09, 1.1)))
    # a red felt hat on the crown: what's inside (one toy feature)
    hat = mk.lathe("Wardrobe_CrownHat", [(0.0, 0.0), (0.17, 0.0), (0.14, 0.06), (0.08, 0.15), (0.025, 0.22), (0.0, 0.23)], RED, "Felt", sides=16)
    hat.location = (0.45, -0.05, 2.19); hat.rotation_euler = (0, math.radians(-18), 0); p.append(hat)
    p.append(mk.cyl("Wardrobe_CrownHatBrim", 0.18, 0.05, "F7F2EA", "Felt", at=(0.45, -0.05, 2.18), sides=16))
    p.append(mk.ball("Wardrobe_CrownHatPom", 0.045, "F7F2EA", "Felt", at=(0.52, -0.05, 2.36)))
    # hat-peg rail on the +X side
    p.append(mk.box("Wardrobe_PegRail", (0.04, 0.64, 0.12), HONEY, "Wood", at=(0.87, -0.04, 1.5)))
    for k, y in enumerate((-0.26, -0.04, 0.18)):
        p.append(mk.cyl(f"Wardrobe_Peg{k}", 0.025, 0.14, WALNUT, "Wood", axis="X", at=(0.89, y, 1.56), sides=10, bevel=False))
        p.append(mk.ball(f"Wardrobe_PegTip{k}", 0.04, RED, "Lacquer", at=(1.03, y, 1.52)))
    return p


# ------------------------------------------------------------------ coffee (cocoa) table
def coffee_table():
    return [mk.cyl("Table_Foot", 0.2, 0.05, DARK, "Wood", at=(0, 0, 0), sides=20),
            mk.cyl("Table_Stem", 0.06, 0.39, WALNUT, "Wood", at=(0, 0, 0.04), sides=12, taper=0.15),
            mk.cyl("Table_Top", 0.32, 0.07, CREAM, "Paint", at=(0, 0, 0.42), sides=20)]


# ------------------------------------------------------------------ podium: a stadium stage the 4 elves line up on
def podium():
    p, H = [], 0.15
    for nm, extra, z, h, col, fam in (("Base", 0.0, 0.0, H - 0.05, WALNUT, "Wood"),
                                      ("Trim", 0.03, H - 0.07, 0.04, GOLD, "Metal"),
                                      ("Top", -0.05, H - 0.05, 0.05, RED, "Felt")):
        r = 0.75 + extra
        p.append(mk.box(f"Podium_{nm}Mid", (2.8, 2 * r, h), col, fam, at=(0, 0, z)))
        for s in (-1, 1):
            p.append(mk.cyl(f"Podium_{nm}End{'R' if s > 0 else 'L'}", r, h, col, fam, at=(s * 1.4, 0, z), sides=28))
    return p


# ------------------------------------------------------------------ AR6 "alive" props (brief addendum; VFX AmbientLife drives them by name)
GREEN, GINGER, PINK, BROWN = "ElfPrimary", "Hair0", "ElfNose", "Hair1"


def wheels(pre, xs, ys, z, r, col):
    return [mk.cyl(f"{pre}_Wheel{i}{j}", r, 0.03, col, "Lacquer", axis="X", at=(x - 0.015, y, z), sides=8, bevel=False)
            for i, x in enumerate(xs) for j, y in enumerate(ys)]


def train():
    """A wind-up toy train on a loop track. AmbientLife spins the "HUB_TrainLoop" empty about world up, counter-clockwise
    from above, so at +X the cars head +Y. The engine is the first mesh, so the run radius comes from its bounds."""
    R, a0, H = 1.9, 0.0, 0.04                    # loop radius; rail top height

    def place(objs, ang):                        # objs authored at the origin heading +Y -> onto the loop, tangent CCW
        g = mk.group(f"{objs[0].name}_Pose", objs)
        g.rotation_euler = (0, 0, ang); g.location = (R * math.cos(ang), R * math.sin(ang), H)
        return g
    eng = [mk.box("Engine", (0.24, 0.48, 0.06), RED, "Lacquer", at=(0, 0, 0.03)),
           mk.cyl("Engine_Boiler", 0.1, 0.3, GREEN, "Lacquer", axis="Y", at=(0, -0.06, 0.19), sides=14),
           mk.box("Engine_Cab", (0.24, 0.16, 0.2), RED, "Lacquer", at=(0, -0.15, 0.09)),
           mk.box("Engine_Roof", (0.28, 0.2, 0.035), DARK, "Wood", at=(0, -0.15, 0.29), round_top=True),
           mk.cyl("Engine_Chimney", 0.04, 0.1, DARK, "Paint", at=(0, 0.17, 0.27), sides=10, taper=-0.35),
           mk.cyl("Engine_Lamp", 0.035, 0.02, YELLOW, "Lacquer", axis="Y", at=(0, 0.24, 0.19), sides=10, bevel=False)]
    eng += wheels("Engine", (-0.13, 0.13), (-0.14, 0.14), 0.05, 0.055, YELLOW)
    parts = [place(eng, a0)]
    for k, (body, gift) in enumerate(((BLUE, RED), (CREAM, GREEN))):
        car = [mk.box(f"Car{k}_Body", (0.24, 0.32, 0.12), body, "Lacquer", at=(0, 0, 0.03), round_top=True),
               mk.box(f"Car{k}_Gift", (0.15, 0.15, 0.13), gift, "Paint", at=(0, 0, 0.14)),
               mk.box(f"Car{k}_Ribbon", (0.16, 0.035, 0.135), YELLOW, "Felt", at=(0, 0, 0.14), bevel="thin")]
        car += wheels(f"Car{k}", (-0.13, 0.13), (-0.09, 0.09), 0.05, 0.045, DARK)
        parts.append(place(car, a0 - (0.30 + k * 0.215)))      # trailing clockwise behind the engine
    w = 0.13                                     # the track: one lathe ring (bed + two raised rails), 40 sides
    prof = [(R - w, 0.0), (R - w, 0.02), (R - 0.06, H), (R + 0.06, H), (R + w, 0.02), (R + w, 0.0)]   # sloped bed, rails read from the top tone
    parts.append(mk.lathe("Track", prof, WALNUT, "Wood", sides=36, closed=True))
    return [mk.group("HUB_TrainLoop", parts)]


def wall_clock():
    """Wall-hung: origin on the wall at the bottom of the case. The face looks along +Y (Unity +Z): AmbientLife swings
    "Pendulum" about its parent's forward, pivoting at the top of the pendulum's mesh."""
    p = [mk.box("Clock_Back", (0.36, 0.03, 0.95), DARK, "Wood", at=(0, 0.015, 0.0), bevel="thin"),
         mk.box("Clock_Bottom", (0.42, 0.14, 0.06), WALNUT, "Wood", at=(0, 0.07, 0.0)),
         mk.box("Clock_Head", (0.42, 0.14, 0.42), WALNUT, "Wood", at=(0, 0.07, 0.56))]
    for s in (-1, 1):
        p.append(mk.box(f"Clock_Side{'R' if s > 0 else 'L'}", (0.05, 0.14, 0.5), WALNUT, "Wood", at=(s * 0.185, 0.07, 0.06)))
    p.append(mk.extrude("Clock_Crest", mk.arch_outline(0.3, 0.16, segs=5), 0.1, RED, "Lacquer", at=(0, 0.02, 0.98), bevel=False))
    p.append(mk.cyl("Clock_Face", 0.16, 0.02, CREAM, "Paint", axis="Y", at=(0, 0.14, 0.77), sides=16, bevel=False))
    for nm, sz, ang in (("Clock_HandH", (0.022, 0.012, 0.09), -60), ("Clock_HandM", (0.016, 0.012, 0.13), 20)):
        h = mk.box(nm, sz, DARK, "Paint", at=(0, 0.165, 0.77), bevel="thin"); h.rotation_euler = (0, math.radians(ang), 0); p.append(h)
    rod = mk.box("Pendulum", (0.02, 0.012, 0.36), YELLOW, "Lacquer", at=(0, 0.08, 0.17), bevel="thin")
    bob = mk.cyl("Pendulum_Bob", 0.06, 0.025, YELLOW, "Lacquer", axis="Y", at=(0, 0.07, 0.17), sides=12, bevel=False)
    bpy.ops.object.select_all(action="DESELECT")
    rod.select_set(True); bob.select_set(True); bpy.context.view_layer.objects.active = rod
    bpy.ops.object.join()                        # one mesh named "Pendulum": AmbientLife pivots on its bounds top
    p.append(rod)
    return p


def low_ball(name, r, col, at, scale=(1, 1, 1)):
    """A cheap sphere: mk.ball picks segments from the radius, so build it small and scale the object."""
    b = mk.ball(name, 0.05, col, "Felt", at=at)
    b.scale = tuple(s * r / 0.05 for s in scale)
    return b


def cat():
    """A sleepy cat curled on a felt cushion. "Cat Head" is its own pivot (at the neck) for the ear-flick idle."""
    p = [mk.box("Cat_Cushion", (0.56, 0.5, 0.1), RED, "Felt", at=(0, 0, 0), round_top=True),
         low_ball("Cat_Body", 0.17, GINGER, (0.03, -0.02, 0.09), (1.25, 1.0, 0.62)),
         mk.tube("Cat_Tail", [(0.22, -0.02, 0.12), (0.2, 0.14, 0.12), (0.04, 0.22, 0.11), (-0.08, 0.2, 0.11)], 0.035, GINGER, "Felt", res=6),
         low_ball("Cat_TailTip", 0.04, CREAM, (-0.11, 0.2, 0.08))]
    hx, hy, hz = -0.15, 0.08, 0.2                # head resting forward on the paws, facing +Y
    head = [low_ball("Cat_Skull", 0.1, GINGER, (hx, hy, hz - 0.085), (1.05, 0.95, 0.85)),
            low_ball("Cat_Muzzle", 0.04, CREAM, (hx, hy + 0.07, hz - 0.06), (1.2, 0.8, 0.75)),
            low_ball("Cat_Nose", 0.014, PINK, (hx, hy + 0.1, hz - 0.01), (1.2, 0.8, 0.8))]
    for s in (-1, 1):
        e = mk.lathe(f"Cat_Ear{'R' if s > 0 else 'L'}", [(0.0, 0.0), (0.045, 0.0), (0.0, 0.07)], GINGER, "Felt", sides=4)
        e.location = (hx + s * 0.055, hy - 0.01, hz + 0.05); e.rotation_euler = (0, math.radians(s * 22), math.radians(45))
        head.append(e)
        eye = mk.box(f"Cat_Eye{'R' if s > 0 else 'L'}", (0.035, 0.01, 0.008), BROWN, "Paint", at=(hx + s * 0.035, hy + 0.088, hz + 0.01))
        eye.rotation_euler = (0, math.radians(-s * 12), 0); head.append(eye)
    p.append(mk.group("Cat Head", head, at=(hx, hy - 0.05, hz - 0.08)))
    for s in (-1, 1):
        p.append(low_ball(f"Cat_Paw{'R' if s > 0 else 'L'}", 0.035, CREAM, (hx + s * 0.06, hy + 0.11, 0.09), (1.0, 1.4, 0.7)))
    return p


def build(name, parts, out, review):
    line = mk.export(name, parts, os.path.join(out, name + ".fbx"), recenter=False)
    if review:
        mk.review_render(review.replace(".png", f"_{name}.png"), front=1)   # hub furniture faces +Y (see docstring)
    return line


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    out = args[0] if args else os.path.join(style.PROJECT, "Assets", "Art", "Models", "Modeler")
    review = args[1] if len(args) > 1 else None
    only = os.environ.get("HUB_ONLY")          # e.g. HUB_ONLY=Hub_SleepyCat rebuilds one model
    lines = []
    for name, fn in (("Hub_Sofa_3Seat", sofa), ("Hub_Armchair", armchair), ("Hub_ShopCounter", counter),
                     ("Hub_Wardrobe", wardrobe), ("Hub_CoffeeTable", coffee_table), ("Hub_Podium", podium),
                     ("Hub_TrainLoop", train), ("Hub_WallClock", wall_clock), ("Hub_SleepyCat", cat)):
        if only and name not in only.split(","):
            continue
        mk.reset(); lines.append(build(name, fn(), out, review))
    print("HUB\n" + "\n".join(lines))


main()
