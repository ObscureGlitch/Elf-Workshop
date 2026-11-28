"""Workshop interior from reference 16-workshop-interior / 26-screenshot-wrapping.

Run: D:\\Blender\\blender.exe -b --factory-startup --python Tools/blender/room.py -- <out_dir> [preview]
Layout is written in Unity coordinates via U(x, y, z) and matches Env_Workshop: floor 14 x 11.8 m,
back wall at z 5.25, workbench top 0.6 m at z 1.5 (4 x 1.6), player spawns near z -0.1 looking at +z.
"""
import sys, os, math, random
sys.path.append(os.path.dirname(__file__))
from kit import *  # noqa: F401,F403
import kit

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = argv[0] if argv else "."
PREVIEW = "preview" in argv


def U(x, y, z):
    """Unity position -> Blender position (FBX -Z forward / Y up, then Unity's handedness flip)."""
    return (x, z, y)   # checked in Unity: Unity (x, y, z) = Blender (x, z, y) with importer axis baking


def USize(x, y, z):
    return (x, z, y)


kit.reset()
root = empty("Env_Workshop")
X0, X1, Z0, Z1, H = -7.0, 7.0, -6.0, 5.25, 3.6

# ------------------------------------------------------------------ floor: staggered walnut planks
floor = empty("Floor", parent=root)
shades = [mat(FLOOR, tex="Wood"), mat(WOOD_MID, tex="Wood"), mat("6E4429", tex="Wood")]
w = 0.28
x = X0
col = 0
while x < X1 - 1e-3:
    z = Z0 - random.uniform(0, 1.2)
    while z < Z1:
        L = random.uniform(1.4, 2.8)
        z0, z1 = max(z, Z0), min(z + L, Z1)
        if z1 - z0 > 0.1:
            box("Plank", USize(w - 0.008, 0.05, z1 - z0 - 0.008), U(x + w / 2, -0.025 + random.uniform(-0.004, 0.004), (z0 + z1) / 2), random.choice(shades),
                rot=(random.uniform(-0.4, 0.4), random.uniform(-0.3, 0.3), random.uniform(-0.6, 0.6)), r=0.008, segs=1, parent=floor)
        z += L
    x += w
    col += 1

# ------------------------------------------------------------------ walls: wood wainscot + cream plaster
walls = empty("Walls", parent=root)
plaster, wains, trim, beam = mat(WALLS, tex="Plaster"), mat(WOOD_MID, tex="Wood"), mat(WOOD_DARK, tex="Wood"), mat(WOOD_DARK, tex="Wood")


def wall_run(name, a, b, axis, at, cut=None):
    """A wall from a to b along axis ('x' or 'z') at the other coordinate `at`, facing into the room."""
    length = b - a
    mid = (a + b) / 2
    thick = 0.25
    pos = lambda y, h, depth=thick: (U(mid, y, at) if axis == "x" else U(at, y, mid))
    size = lambda h, d: (USize(length, h, d) if axis == "x" else USize(d, h, length))
    wp = box(name + " Plaster", size(H - 1.0, thick), pos(1.0 + (H - 1.0) / 2, H - 1.0), plaster, r=0.0, parent=walls)
    wn = box(name + " Wainscot", size(1.0, thick + 0.06), pos(0.5, 1.0), wains, r=0.01, segs=1, parent=walls)
    box(name + " Rail", size(0.08, thick + 0.12), pos(1.02, 0.08), trim, r=0.02, segs=2, parent=walls)
    box(name + " Skirting", size(0.12, thick + 0.1), pos(0.06, 0.12), trim, r=0.015, segs=1, parent=walls)
    # vertical plank grooves on the wainscot
    n = int(length / 0.3)
    for i in range(1, n):
        t = a + i * length / n
        g = (U(t, 0.5, at + (0.16 if at < 0 else -0.16)) if axis == "x" else U(at + (0.16 if at < 0 else -0.16), 0.5, t))
        box("Groove", USize(0.012, 0.9, 0.012) if axis == "x" else USize(0.012, 0.9, 0.012), g, trim, r=0.0, parent=walls)
    if cut:
        for o in (wp, wn):
            md = o.modifiers.new("Cut", "BOOLEAN")
            md.object = cut
            md.operation = "DIFFERENCE"
            md.solver = "EXACT"
    return wp


# Arched window cutter on the back wall (centre x 0.8, sill 1.0, spring 2.15, radius 1.0).
WX, SILL, SPRING, WR = 0.8, 1.0, 2.15, 1.0
wall_run("Back L", X0, WX - WR, "x", Z1 + 0.125)
wall_run("Back R", WX + WR, X1, "x", Z1 + 0.125)
box("Back Below Window", USize(2 * WR, 1.0, 0.31), U(WX, 0.5, Z1 + 0.125), wains, r=0.0, parent=walls)
box("Back Above Arch", USize(2 * WR, H - SPRING - WR, 0.25), U(WX, (SPRING + WR + H) / 2, Z1 + 0.125), plaster, r=0.0, parent=walls)
spandrel = box("Back Spandrel", USize(2 * WR, WR, 0.25), U(WX, SPRING + WR / 2, Z1 + 0.125), plaster, r=0.0, parent=walls)
arc_cut = cyl("ArcCut", WR, 0.6, U(WX, SPRING, Z1 + 0.125), None, rot=(90, 0, 0), verts=48, r=0)
arc_cut.hide_render = True
md = spandrel.modifiers.new("Arch", "BOOLEAN"); md.object = arc_cut; md.operation = "DIFFERENCE"; md.solver = "EXACT"
wall_run("Front", X0, X1, "x", Z0 - 0.125)
wall_run("Left", Z0, Z1, "z", X0 - 0.125)
wall_run("Right", Z0, Z1, "z", X1 + 0.125)

# Window frame: chunky wood arch, mullions, deep sill.
win = empty("Window", parent=root)
fw = mat(WOOD_MID)
for s in (-1, 1):
    box("Jamb", USize(0.14, SPRING - SILL, 0.34), U(WX + s * (WR + 0.02), (SILL + SPRING) / 2, Z1), fw, r=0.03, parent=win)
arch = kit.keep_upper(ring("Arch", WR + 0.02, 0.08, U(WX, SPRING, Z1), fw, rot=(90, 0, 0), seg=48, parent=win))
arch.scale = (1, 1, 2.0)
box("Sill", USize(2 * WR + 0.5, 0.1, 0.5), U(WX, SILL - 0.05, Z1 - 0.12), fw, r=0.04, parent=win)
box("Mullion V", USize(0.07, SPRING - SILL + WR, 0.08), U(WX, (SILL + SPRING + WR) / 2, Z1 + 0.05), fw, r=0.02, parent=win)
box("Mullion H", USize(2 * WR, 0.07, 0.08), U(WX, SPRING, Z1 + 0.05), fw, r=0.02, parent=win)
for a in (40, 140):
    box("Spoke", USize(0.06, WR, 0.07), U(WX + math.cos(math.radians(a)) * WR / 2, SPRING + math.sin(math.radians(a)) * WR / 2, Z1 + 0.05), fw,
        rot=(0, 90 - a if a < 90 else 90 - a, 0), r=0.015, parent=win)
# Snow drifted on the sill outside, little wreath on the mullion.
kit.blob("Sill Snow", [(-x_ * 0.25, 0, 0, 0.16) for x_ in range(-3, 4)], U(WX, SILL + 0.02, Z1 + 0.2), mat(SNOW), resolution=0.04, parent=win)

# Outside: night sky, moon, snowy hills and pines, seen through the window.
out = empty("Outside", parent=root)
box("Sky", USize(9, 6, 0.1), U(WX, 2.5, Z1 + 4.0), mat(NAVY, glow=0.6), r=0, parent=out)
cyl("Moon", 0.38, 0.05, U(WX + 0.55, 2.75, Z1 + 3.8), mat(MOON, glow=4.0), rot=(90, 0, 0), verts=40, r=0.01, parent=out)
for i in range(7):
    kit.blob("Hill", [(random.uniform(-0.8, 0.8), 0, random.uniform(-0.1, 0.1), random.uniform(0.6, 0.9)) for _ in range(3)],
             U(WX - 3 + i * 1.0, 0.5 + random.uniform(-0.1, 0.2), Z1 + 3.2), mat(SNOW), resolution=0.08, parent=out)
for i in range(9):
    px = WX - 2.6 + i * 0.65 + random.uniform(-0.15, 0.15)
    pz = Z1 + random.uniform(1.3, 2.8)
    hgt = random.uniform(0.9, 1.5)
    for k in range(3):
        cyl("Pine", hgt * (0.42 - k * 0.11), hgt * 0.45, U(px, 1.0 + k * hgt * 0.28, pz), mat(PINE), r2=0.0, verts=16, r=0, parent=out)
        cyl("Pine Snow", hgt * (0.3 - k * 0.09), hgt * 0.14, U(px, 1.0 + k * hgt * 0.28 + hgt * 0.17, pz), mat(SNOW), r2=0.0, verts=16, r=0, parent=out)

# ------------------------------------------------------------------ timber frame: posts, braces, ceiling beams
frame = empty("Timber", parent=root)
for z in (Z0 + 0.1, -2.0, 1.75, Z1 - 0.1):
    for x_ in (X0 + 0.12, X1 - 0.12):
        box("Post", USize(0.24, H, 0.24), U(x_, H / 2, z), beam, r=0.03, parent=frame)
    box("Beam", USize(X1 - X0, 0.28, 0.26), U(0, H - 0.14, z), beam, r=0.03, parent=frame)
box("Ridge", USize(0.26, 0.28, Z1 - Z0), U(0, H - 0.1, (Z0 + Z1) / 2), beam, r=0.03, parent=frame)
box("Ceiling", USize(X1 - X0, 0.1, Z1 - Z0), U(0, H + 0.05, (Z0 + Z1) / 2), mat("4E3020"), r=0, parent=frame)

# ------------------------------------------------------------------ fireplace (left part of the back wall)
fp = empty("Fireplace", parent=root)
FX, FW, FH = -4.3, 2.4, 1.5
stones = [mat(STONE, tex="Stone"), mat(STONE_DARK, tex="Stone"), mat("BFAE95", tex="Stone")]
box("Hearth", USize(FW + 0.4, 0.14, 0.9), U(FX, 0.07, Z1 - 0.45), mat(STONE_DARK), r=0.05, parent=fp)
box("Firebox", USize(1.3, 1.0, 0.1), U(FX, 0.55, Z1 + 0.02), mat("2A1A14"), r=0.02, parent=fp)  # dark back panel; the fire sits in front of it
# Stone surround built from rounded stones in courses, leaving the firebox opening.
for row in range(9):
    y = 0.2 + row * 0.19
    off = (row % 2) * 0.17
    xx = FX - FW / 2 + off
    while xx < FX + FW / 2 - 0.1:
        sw = random.uniform(0.24, 0.36)
        cx = xx + sw / 2
        in_opening = abs(cx - FX) < 0.62 and y < 1.05
        if not in_opening:
            box("Stone", USize(sw - 0.02, 0.17 + random.uniform(-0.02, 0.02), 0.3 + random.uniform(-0.05, 0.05)), U(cx, y, Z1 - 0.15 - random.uniform(0, 0.04)), random.choice(stones),
                rot=(random.uniform(-3, 3), random.uniform(-3, 3), random.uniform(-4, 4)), r=0.05, segs=2, parent=fp)
        xx += sw
kit.keep_upper(ring("Arch Stones", 0.62, 0.11, U(FX, 1.0, Z1 - 0.2), mat(STONE), rot=(90, 0, 0), seg=24, parent=fp)).scale = (1, 1, 1.6)
box("Chimney", USize(1.9, H - 1.9, 0.5), U(FX, 1.9 + (H - 1.9) / 2, Z1 - 0.1), mat(STONE), r=0.04, parent=fp)
box("Mantel", USize(FW + 0.5, 0.16, 0.42), U(FX, 1.88, Z1 - 0.28), mat(WOOD_MID), r=0.04, parent=fp)
# Garland along the mantel with red baubles and a big red bow.
kit.blob("Garland", [(i * 0.22 - 1.3, 0, 0.04 * math.sin(i), 0.13) for i in range(13)], U(FX, 2.0, Z1 - 0.42), mat(PINE), resolution=0.035, parent=fp)
for i in range(6):
    ball("Bauble", 0.05, U(FX - 1.1 + i * 0.44, 1.96, Z1 - 0.52), mat(RED, gloss=True) if i % 2 else mat(GOLD, gloss=True), parent=fp)
for s in (-1, 1):
    ball("Bow Loop", 0.11, U(FX + s * 0.13, 2.08, Z1 - 0.52), mat(RED), scale=(1.3, 0.6, 0.8), parent=fp)
    box("Bow Tail", USize(0.06, 0.25, 0.03), U(FX + s * 0.08, 1.92, Z1 - 0.53), mat(RED), rot=(0, 0, s * 20), r=0.015, parent=fp)
ball("Bow Knot", 0.06, U(FX, 2.08, Z1 - 0.55), mat(RED), parent=fp)
# Fire: logs + glowing flames.
for i, a in enumerate((-12, 14, 0)):
    cyl("Log", 0.08, 0.8, U(FX, 0.27 + (0.1 if i == 2 else 0), Z1 - 0.22), mat(WOOD_DARK), rot=(0, 90, a), verts=12, r=0.02, parent=fp)
kit.blob("Flames", [(0, 0, 0.1, 0.22), (0.15, 0.05, 0.25, 0.16), (-0.17, 0, 0.2, 0.17), (0.02, 0, 0.42, 0.11)], U(FX, 0.32, Z1 - 0.2), mat(FIRE, glow=6.0), resolution=0.03, parent=fp)
kit.blob("Flame Core", [(0, 0, 0.08, 0.13), (0.06, 0, 0.2, 0.09)], U(FX, 0.32, Z1 - 0.28), mat(FLAME, glow=9.0), resolution=0.025, parent=fp)

# ------------------------------------------------------------------ Christmas tree with lights and star
tree = empty("Tree", parent=root)
TX, TZ = -1.6, 4.3
cyl("Pot", 0.32, 0.36, U(TX, 0.18, TZ), mat(RED), r2=0.27, r=0.03, parent=tree)
cyl("Trunk", 0.09, 0.3, U(TX, 0.45, TZ), mat(WOOD_DARK), parent=tree)
for k in range(4):
    rad = 0.95 - k * 0.2
    t = cyl("Tier", rad, 0.75, U(TX, 0.85 + k * 0.42, TZ), mat(GREEN), r2=rad * 0.25, verts=28, r=0.06, parent=tree)
    subsurf(t, 1)
    for j in range(9):
        a = j / 9 * math.tau + k
        ball("Bulb", 0.045, U(TX + math.cos(a) * rad * 0.8, 0.62 + k * 0.42, TZ + math.sin(a) * rad * 0.8),
             mat(random.choice([RED, GOLD, "3A86FF", "FFFFFF"]), glow=5.0), parent=tree)
    for j in range(4):
        a = j / 4 * math.tau + k * 0.7 + 0.4
        ball("Bauble", 0.075, U(TX + math.cos(a) * rad * 0.72, 0.7 + k * 0.42, TZ + math.sin(a) * rad * 0.72), mat(RED if j % 2 else GOLD, gloss=True), parent=tree)
kit.star("Star", 0.2, 0.09, 0.06, U(TX, 2.6, TZ), mat(GOLD, glow=2.0), parent=tree)


def gift(loc, size, body, ribbon, parent):
    g = empty("Gift", loc, parent)
    g.rotation_euler = Euler((0, 0, math.radians(random.uniform(-25, 25))))
    box("Box", size, (0, 0, size[2] / 2), body, r=0.03, parent=g)
    box("Ribbon A", (size[0] + 0.01, 0.06, size[2] + 0.01), (0, 0, size[2] / 2), ribbon, r=0.01, parent=g)
    box("Ribbon B", (0.06, size[1] + 0.01, size[2] + 0.01), (0, 0, size[2] / 2), ribbon, r=0.01, parent=g)
    for s in (-1, 1):
        ring("Bow", 0.06, 0.022, (s * 0.06, 0, size[2] + 0.04), ribbon, rot=(90, 0, 90 + s * 25), seg=16, parent=g)
    return g


for i, (dx, dz, sz, c, rb) in enumerate([(-0.7, -0.5, 0.42, RED, GOLD), (0.5, -0.6, 0.34, GREEN, RED), (0.0, -0.95, 0.3, GOLD, RED), (0.9, 0.1, 0.38, "3A86FF", WALLS)]):
    gift(U(TX + dx, 0, TZ + dz), (sz, sz * 0.9, sz * 0.8), mat(c), mat(rb), tree)

# ------------------------------------------------------------------ hanging lanterns (glow; Unity adds point lights)
lan = empty("Lanterns", parent=root)
iron = mat(SHADOW)
for (lx, lz) in [(-2.6, 0.2), (2.6, 0.2), (-2.6, 3.4), (2.6, 3.4)]:
    y = 2.55
    cyl("Chain", 0.012, H - 0.3 - y - 0.25, U(lx, (H - 0.3 + y + 0.25) / 2, lz), iron, verts=6, r=0, parent=lan)
    cyl("Cap", 0.16, 0.12, U(lx, y + 0.25, lz), iron, r2=0.05, verts=8, r=0.01, parent=lan)
    box("Glass", USize(0.22, 0.3, 0.22), U(lx, y + 0.05, lz), mat(LANTERN, glow=8.0), r=0.02, parent=lan)
    for sx in (-1, 1):
        for sz in (-1, 1):
            box("Bar", USize(0.03, 0.34, 0.03), U(lx + sx * 0.11, y + 0.05, lz + sz * 0.11), iron, r=0.008, segs=1, parent=lan)
    box("Base", USize(0.27, 0.05, 0.27), U(lx, y - 0.13, lz), iron, r=0.015, parent=lan)

# ------------------------------------------------------------------ main workbench (keeps Game Dev's collider: 4 x 0.6 x 1.6 at z 1.5)
bench = empty("Bench", parent=root)
top = mat(WOOD_LIGHT, tex="Wood")
box("Top", USize(4.0, 0.08, 1.6), U(0, 0.56, 1.5), top, r=0.03, parent=bench)
for i in range(1, 6):
    box("Top Seam", USize(0.012, 0.01, 1.58), U(-2 + i * 0.66, 0.6, 1.5), mat(WOOD_MID), r=0, parent=bench)
for sx in (-1, 1):
    for sz in (-1, 1):
        box("Leg", USize(0.14, 0.52, 0.14), U(sx * 1.82, 0.26, 1.5 + sz * 0.68), mat(WOOD_MID), r=0.03, parent=bench)
    box("Stretcher", USize(0.08, 0.08, 1.3), U(sx * 1.82, 0.12, 1.5), mat(WOOD_MID), r=0.02, parent=bench)
box("Apron Front", USize(3.6, 0.12, 0.05), U(0, 0.46, 0.75), mat(WOOD_MID), r=0.02, parent=bench)
box("Shelf", USize(3.6, 0.05, 1.3), U(0, 0.14, 1.5), mat(WOOD_MID), r=0.015, parent=bench)
for i, c in enumerate([RED, GREEN, YELLOW]):
    box("Crate", USize(0.45, 0.22, 0.4), U(-1.2 + i * 1.1, 0.28, 1.6), mat(c), r=0.04, parent=bench)

# ------------------------------------------------------------------ shelves with toys and presents (left wall)
sh = empty("Shelves", parent=root)
for k in range(3):
    y = 0.9 + k * 0.55
    box("Board", USize(0.4, 0.05, 3.2), U(X0 + 0.25, y, -1.0), mat(WOOD_MID), r=0.015, parent=sh)
    for j in range(5):
        z = -2.4 + j * 0.65 + random.uniform(-0.1, 0.1)
        c = random.choice([RED, GREEN, GOLD, "3A86FF", YELLOW])
        if (j + k) % 3 == 0:
            gift(U(X0 + 0.25, y + 0.025, z), (0.22, 0.22, 0.2), mat(c), mat(random.choice([GOLD, WALLS, RED])), sh)
        elif (j + k) % 3 == 1:
            box("Toy Block", USize(0.16, 0.16, 0.16), U(X0 + 0.25, y + 0.11, z), mat(c), r=0.035, parent=sh)
            box("Toy Block", USize(0.14, 0.14, 0.14), U(X0 + 0.25, y + 0.26, z + 0.02), mat(random.choice([RED, YELLOW, "3A86FF"])), r=0.03, rot=(0, 0, 15), parent=sh)
        else:
            cyl("Jar", 0.08, 0.2, U(X0 + 0.25, y + 0.125, z), mat("BFD8E0"), r=0.02, parent=sh)
            cyl("Jar Lid", 0.085, 0.04, U(X0 + 0.25, y + 0.245, z), mat(RED), r=0.012, parent=sh)
for z in (-2.6, 0.6):
    box("Bracket", USize(0.35, 1.3, 0.05), U(X0 + 0.22, 1.5, z), mat(WOOD_DARK), r=0.015, parent=sh)

# ------------------------------------------------------------------ conveyor belt + toy machine (right side)
cv = empty("Conveyor", parent=root)
CX = 5.6
box("Frame", USize(0.9, 0.5, 6.0), U(CX, 0.45, 0.4), mat("3A4256"), r=0.06, parent=cv)
box("Belt", USize(0.78, 0.06, 6.1), U(CX, 0.72, 0.4), mat("2C3242"), r=0.03, parent=cv)
for i in range(13):
    for s in (-1, 1):
        cyl("Roller Cap", 0.1, 0.05, U(CX + s * 0.47, 0.5, -2.4 + i * 0.46), mat(YELLOW), rot=(0, 90, 0), verts=20, r=0.015, parent=cv)
for i in range(4):
    box("Leg", USize(0.12, 0.3, 0.12), U(CX, 0.15, -2.2 + i * 1.75), mat("3A4256"), r=0.02, parent=cv)
# Toys riding the belt.
for i, c in enumerate([RED, YELLOW, GREEN, "3A86FF"]):
    gift(U(CX, 0.75, -1.8 + i * 1.3), (0.3, 0.3, 0.26), mat(c), mat(GOLD if c != YELLOW else RED), cv)
# Machine at the back end: rounded tin box, arched mouth with cream flaps, big gear, chimney pipe.
mc = empty("Machine", parent=root)
box("Body", USize(1.6, 1.6, 1.5), U(CX + 0.1, 0.8, 4.2), mat(TIN), r=0.25, segs=4, parent=mc)
box("Roof", USize(1.7, 0.25, 1.6), U(CX + 0.1, 1.72, 4.2), mat(SHADOW), r=0.1, parent=mc)
box("Mouth", USize(0.9, 0.8, 0.1), U(CX, 0.85, 3.43), mat("2A1A14"), r=0.05, parent=mc)
for i in range(5):
    box("Flap", USize(0.16, 0.6, 0.03), U(CX - 0.34 + i * 0.17, 0.92, 3.38), mat(WALLS), r=0.02, parent=mc)
cyl("Gear", 0.42, 0.12, U(CX - 0.75, 1.15, 4.0), mat(YELLOW), rot=(0, 90, 0), verts=12, r=0.03, parent=mc)
cyl("Gear Hub", 0.14, 0.18, U(CX - 0.75, 1.15, 4.0), mat(SHADOW), rot=(0, 90, 0), verts=20, r=0.02, parent=mc)
for i in range(3):
    ball("Light", 0.07, U(CX - 0.3 + i * 0.3, 1.5, 3.42), mat([RED, GOLD, GREEN][i], glow=4.0), parent=mc)
cyl("Pipe", 0.14, 1.6, U(CX + 0.4, 2.6, 4.5), mat(SHADOW), verts=20, r=0.03, parent=mc)

# ------------------------------------------------------------------ rug, side table with wrapping supplies, door
box("Rug", USize(2.6, 0.02, 1.6), U(0.2, 0.01, -1.6), mat(GREEN, tex="Rug"), r=0.01, parent=root)
box("Rug Border", USize(2.8, 0.015, 1.8), U(0.2, 0.006, -1.6), mat(CREAM), r=0.01, parent=root)
side = empty("Side Table", parent=root)
box("Top", USize(1.6, 0.07, 0.8), U(-4.6, 0.6, 0.8), top, r=0.025, parent=side)
for sx in (-1, 1):
    for sz in (-1, 1):
        box("Leg", USize(0.1, 0.56, 0.1), U(-4.6 + sx * 0.7, 0.28, 0.8 + sz * 0.32), mat(WOOD_MID), r=0.02, parent=side)
for i in range(3):
    cyl("Paper Roll", 0.07, 0.7, U(-4.9 + i * 0.05, 0.71 + i * 0.0, 0.6 + i * 0.16), mat(RED if i != 1 else GREEN), rot=(0, 90, 8 * i), verts=24, r=0.015, parent=side)
cyl("Tape Base", 0.13, 0.12, U(-4.1, 0.7, 0.9), mat(SHADOW), rot=(0, 90, 0), verts=24, r=0.03, parent=side)
ring("Tape", 0.08, 0.035, U(-4.1, 0.8, 0.9), mat(WALLS), rot=(0, 90, 0), parent=side)
door = empty("Door", parent=root)
box("Door", USize(1.2, 2.2, 0.08), U(-2.5, 1.1, Z0 + 0.05), mat(WOOD_MID), r=0.03, parent=door)
for i in range(4):
    box("Door Plank", USize(0.012, 2.1, 0.01), U(-2.95 + i * 0.3, 1.1, Z0 + 0.1), mat(WOOD_DARK), r=0, parent=door)
ball("Knob", 0.05, U(-2.05, 1.05, Z0 + 0.12), mat(GOLD, gloss=True), parent=door)
kit.blob("Wreath", [(math.cos(a / 10 * math.tau) * 0.25, 0, math.sin(a / 10 * math.tau) * 0.25, 0.09) for a in range(10)], U(-2.5, 1.75, Z0 + 0.12), mat(PINE), resolution=0.03, parent=door)


# ------------------------------------------------------------------ story props: the workshop is mid-shift, not a showroom
story = empty("Story", parent=root)
paper_red, paper_cream = mat(RED), mat(WALLS)


def crumple(name, at, size):
    pts = [(random.uniform(-size, size) * 0.6, random.uniform(-size, size) * 0.6, random.uniform(-size, size) * 0.6, size * random.uniform(0.55, 0.8)) for _ in range(6)]
    return kit.blob(name, pts, at, random.choice([paper_red, paper_red, paper_cream]), resolution=size * 0.35, parent=story)


# Crumpled failed wraps around the bench and by the bin.
for i in range(14):
    a = random.uniform(0, math.tau)
    d = random.uniform(2.3, 3.4)
    crumple("Paper Ball", U(math.cos(a) * d, 0.06, 1.5 + math.sin(a) * d * 0.6), random.uniform(0.05, 0.08))
cyl("Bin", 0.22, 0.45, U(2.6, 0.225, -0.6), mat(WOOD_MID, tex="Wood"), r2=0.26, verts=20, r=0.02, parent=story)
for i in range(6):
    crumple("Bin Paper", U(2.6 + random.uniform(-0.12, 0.12), 0.45 + random.uniform(0, 0.15), -0.6 + random.uniform(-0.12, 0.12)), 0.08)
# Stockings on the mantel, one per player color (gold, red, cream, blue), cream fur cuffs.
for i, c in enumerate(["E8B23A", "C8423F", "EBCB9F", "5868C0"]):
    sx = -4.95 + i * 0.42
    kit.tube("Stocking", [U(sx, 1.83, Z1 - 0.48), U(sx, 1.6, Z1 - 0.5), U(sx, 1.45, Z1 - 0.5), U(sx + 0.1, 1.38, Z1 - 0.5)], [0.07, 0.075, 0.075, 0.06], mat(c), parent=story)
    ring("Stocking Cuff", 0.07, 0.03, U(sx, 1.83, Z1 - 0.48), mat(CREAM), parent=story)
# Cookies and milk for Santa on the side table, one cookie half eaten.
cyl("Plate", 0.14, 0.02, U(-4.2, 0.645, 1.0), mat("F4F1EA"), r=0.008, parent=story)
for i in range(3):
    cyl("Cookie", 0.045, 0.015, U(-4.25 + i * 0.05, 0.665 + i * 0.012, 0.98 + i * 0.02), mat(CARAMEL), rot=(random.uniform(-8, 8), 0, 0), verts=14, r=0.005, parent=story)
cyl("Milk", 0.04, 0.12, U(-4.05, 0.7, 1.08), mat("F4F1EA"), r=0.01, verts=16, parent=story)
# Naughty-or-nice scroll and toy blueprints pinned to the wall by the window.
box("Scroll", USize(0.42, 0.75, 0.01), U(-0.7, 1.75, Z1 - 0.02), mat(CREAM, tex="Plaster"), rot=(0, 0, random.uniform(-3, 3)), r=0.004, parent=story)
for yy in (2.12, 1.38):
    cyl("Scroll Roll", 0.025, 0.46, U(-0.7, yy, Z1 - 0.03), mat(CARAMEL), rot=(0, 90, 0), verts=10, r=0.005, parent=story)
for k in range(8):
    box("Scroll Line", USize(random.uniform(0.18, 0.3), 0.012, 0.004), U(-0.74, 2.0 - k * 0.075, Z1 - 0.03), mat(RED if k % 3 == 2 else LEATHER), r=0, parent=story)
for bx, by, ang in [(4.25, 1.55, -4)]:
    box("Blueprint", USize(0.5, 0.36, 0.01), U(bx, by, Z1 - 0.02), mat("3D6FA8"), rot=(0, 0, ang), r=0.004, parent=story)
    for j in range(4):
        box("Blueprint Line", USize(random.uniform(0.15, 0.35), 0.01, 0.004), U(bx, by + 0.1 - j * 0.07, Z1 - 0.03), mat("E8F0FA"), rot=(0, 0, ang), r=0, parent=story)
    ball("Pin", 0.015, U(bx, by + 0.16, Z1 - 0.035), mat(RED, gloss=True), parent=story)
# Sack of toys in the corner with a teddy ear and a block poking out, plus a step stool.
kit.blob("Sack", [(0, 0, 0.0, 0.32), (0.05, 0.05, 0.25, 0.26), (-0.05, 0, 0.4, 0.18)], U(-6.2, 0.3, 3.9), mat("B5865A", tex="Felt"), resolution=0.04, parent=story)
ball("Sack Teddy Ear", 0.06, U(-6.1, 0.92, 3.85), mat(CARAMEL), parent=story)
box("Sack Block", USize(0.14, 0.14, 0.14), U(-6.3, 0.88, 3.95), mat(YELLOW), rot=(20, 10, 30), r=0.03, parent=story)
box("Stool Top", USize(0.45, 0.06, 0.3), U(3.4, 0.3, 4.6), mat(WOOD_MID, tex="Wood"), rot=(0, 0, 6), r=0.02, parent=story)
for sx in (-1, 1):
    box("Stool Leg", USize(0.05, 0.28, 0.26), U(3.4 + sx * 0.17, 0.14, 4.6), mat(WOOD_DARK, tex="Wood"), rot=(0, 0, 6), r=0.012, parent=story)
# Half-wrapped gift on the side table: paper partly on, tape hanging.
box("Half Gift", USize(0.3, 0.24, 0.26), U(-5.0, 0.76, 0.75), mat(GREEN), rot=(0, 0, 12), r=0.03, parent=story)
box("Half Paper", USize(0.32, 0.26, 0.15), U(-5.0, 0.69, 0.75), paper_red, rot=(0, 0, 12), r=0.02, parent=story)
box("Tape Tail", USize(0.04, 0.12, 0.004), U(-4.88, 0.62, 0.62), mat("F3E9C8"), rot=(25, 0, 12), r=0, parent=story)


# ------------------------------------------------------------------ the order TV: chunky retro set on a wall shelf, right of the window
tv = empty("TV", parent=root)
TVX, TVY = 3.05, 1.95   # screen centre (Unity); Imports.cs puts the order screen canvas here
cab = mat(WOOD_MID, tex="Wood")
box("Shelf", USize(1.7, 0.08, 0.55), U(TVX, TVY - 0.62, Z1 - 0.3), mat(WOOD_DARK, tex="Wood"), r=0.02, parent=tv)
for sx in (-1, 1):
    box("Shelf Bracket", USize(0.06, 0.3, 0.4), U(TVX + sx * 0.65, TVY - 0.8, Z1 - 0.22), mat(WOOD_DARK, tex="Wood"), r=0.015, parent=tv)
box("Cabinet", USize(1.55, 1.12, 0.5), U(TVX, TVY, Z1 - 0.3), cab, r=0.14, segs=4, parent=tv)
box("Bezel", USize(1.3, 0.86, 0.06), U(TVX - 0.04, TVY + 0.03, Z1 - 0.56), mat(CREAM), r=0.12, segs=4, parent=tv)
box("Screen", USize(1.16, 0.74, 0.04), U(TVX - 0.04, TVY + 0.03, Z1 - 0.585), mat("16202E"), r=0.1, segs=4, parent=tv)
for i, c in enumerate([RED, GOLD]):
    cyl("Knob", 0.05, 0.05, U(TVX + 0.66, TVY + 0.12 - i * 0.2, Z1 - 0.56), mat(c, gloss=True), rot=(90, 0, 0), verts=16, r=0.012, parent=tv)
for i in range(4):
    box("Speaker Slot", USize(0.1, 0.012, 0.01), U(TVX + 0.66, TVY - 0.18 - i * 0.04, Z1 - 0.555), mat(WOOD_DARK), r=0, parent=tv)
for sx in (-1, 1):  # bunny-ear antenna with ball tips
    kit.tube("Antenna", [U(TVX + sx * 0.12, TVY + 0.56, Z1 - 0.3), U(TVX + sx * 0.35, TVY + 0.95, Z1 - 0.3)], [0.012, 0.01], mat(SHADOW), parent=tv)
    ball("Antenna Tip", 0.03, U(TVX + sx * 0.35, TVY + 0.95, Z1 - 0.3), mat(RED, gloss=True), parent=tv)
ball("Antenna Base", 0.07, U(TVX, TVY + 0.57, Z1 - 0.3), mat(SHADOW), scale=(1.4, 1, 0.6), parent=tv)
# A garland draped over the set and a little bow, so it belongs to the room.
kit.blob("TV Garland", [(i * 0.17 - 0.75, 0, 0.03 * math.sin(i * 1.7), 0.07) for i in range(10)], U(TVX, TVY + 0.6, Z1 - 0.52), mat(PINE), resolution=0.03, parent=tv)

# Cutter is only for the boolean; drop it before joining.
kit.apply_all()
bpy.data.objects.remove(arc_cut, do_unlink=True)
for group in list(root.children):
    if group.type == "EMPTY":
        join_by_material(group, group.name)

print("ROOM_TRIS", tris(root))
export_fbx(os.path.join(OUT, "Env_Workshop.fbx"), root)

if PREVIEW:
    lights = [(U(-4.3, 0.6, 4.6), FIRE, 300), (U(-2.6, 2.5, 0.2), LANTERN, 120), (U(2.6, 2.5, 0.2), LANTERN, 120),
              (U(-2.6, 2.5, 3.4), LANTERN, 120), (U(2.6, 2.5, 3.4), LANTERN, 120), (U(0.8, 2.0, 4.5), "8FA8FF", 60)]
    # First-person view from the player spawn, like 26-screenshot-wrapping.
    render(os.path.join(OUT, "room_fp.png"), U(0.2, 1.0, -0.3), U(0.0, 0.9, 4.0), lens=20, sun=False, world=(0.05, 0.05, 0.08), lights=lights)
    # Wide view like 16-workshop-interior.
    render(os.path.join(OUT, "room_wide.png"), U(1.5, 1.7, -5.3), U(-0.5, 1.1, 4.0), lens=16, sun=False, world=(0.05, 0.05, 0.08), lights=lights)
