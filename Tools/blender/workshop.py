"""The big cozy workshop, built to vault/Design/Map.md and the Manager's station naming contract.

Run: D:\\Blender\\blender.exe -b --factory-startup --python Tools/blender/workshop.py -- <out_dir>
Layout in Unity coordinates (U converts; checked in Unity: Unity = Blender (x, z, y)). Ceilings 3.6 m.

          x -12 ............ 0 ............ 12
  z 13  +------------------+------------------+
        | REPAIR CORNER    | BELT ROOM        |   4 colour-coded fix panels on the north wall | 4 OUT lanes -> collector
  z 5   +--door x-5--------+--------door x5---+
        |  WRAPPING HALL: Station_1..4 in a row at z 0, TV centre north wall,  |
        |  each station's InBelt drops parts from a wall hatch onto its bench  |
  z -5  +----------------door x0 (arch)-------+
        | COZY LOUNGE: fireplace, tree, sofa, big 2D-snow window (south)       |
  z -13 +--------------------------------------+

Named helpers for AgentScripts/Imports.cs:
  COL_*                          invisible boxes -> BoxColliders
  LIGHT_<hex>_<intensity>_<range>[_F]   empties -> point lights (_F flickers)
  MARK_<name>@<yaw>              empties -> anchors (TV screen, snow, Santa, podium, candy canes)
  Station_N / SN_<child>@<yaw>   per-player station; Unity renames children to Spawn, ToySpot, PartsDrop, OutLane,
                                 FixPanel, PaperRoll, TapeStand, InBelt, OutBelt (belts get colliders + BeltScroll)
"""
import sys, os, math, random
sys.path.append(os.path.dirname(__file__))
from kit import *  # noqa: F401,F403
import kit

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = argv[0] if argv else "."
H = 3.6


def U(x, y, z):
    return (x, z, y)


def US(x, y, z):
    return (x, z, y)


kit.reset()
root = empty("Env_Workshop")
groups = {}
cutters = []


def G(name):
    if name not in groups:
        groups[name] = empty(name, parent=root)
    return groups[name]


def col(name, center, size):
    o = box("COL_" + name, US(*size), U(*center), None, r=0)
    o.parent = G("Colliders")
    return o


def mark(name, at, yaw=0.0, parent=None):
    """Anchor empty; the yaw travels in the name so Unity sets it exactly."""
    return empty(f"{name}@{yaw:g}", U(*at), parent or G("Markers"))


def light(hexc, intensity, rng, at, flicker=False):
    empty(f"LIGHT_{hexc}_{intensity}_{rng}" + ("_F" if flicker else ""), U(*at), G("Lights"))


WOOD = [mat(FLOOR, tex="Wood"), mat(WOOD_MID, tex="Wood"), mat("6E4429", tex="Wood")]
PLASTER, WAINS, TRIM = mat(WALLS, tex="Plaster"), mat(WOOD_MID, tex="Wood"), mat(WOOD_DARK, tex="Wood")
STONES = [mat(STONE, tex="Stone"), mat(STONE_DARK, tex="Stone"), mat("BFAE95", tex="Stone")]
TOP = mat(WOOD_LIGHT, tex="Wood")
IRON = mat(SHADOW)
PCOL = ["E8B23A", "C8423F", "EBCB9F", "5868C0"]   # Palette.Players: gold, red, cream, blue
PAPER = bpy.data.materials.new("M_GiftPaper")      # Unity maps this name onto the existing striped paper material


# ============================================================================ shell
MERGE_FLOORS = os.environ.get("ELF_MERGE_FLOORS") == "1"   # WebGL fallback: one textured slab per room instead of ~250 planks


def floor(name, x0, x1, z0, z1, shades=WOOD, plank=0.36):
    g = G(name)
    if MERGE_FLOORS:
        box("Floor Slab", US(x1 - x0, 0.05, z1 - z0), U((x0 + x1) / 2, -0.025, (z0 + z1) / 2), mat(FLOOR, tex="Planks"), r=0, parent=g)
        col(name, ((x0 + x1) / 2, -0.25, (z0 + z1) / 2), (x1 - x0, 0.5, z1 - z0))
        return
    x = x0
    while x < x1 - 1e-3:
        z = z0 - random.uniform(0, 1.4)
        while z < z1:
            L = random.uniform(1.8, 3.2)
            a, b = max(z, z0), min(z + L, z1)
            if b - a > 0.12:
                box("Plank", US(plank - 0.01, 0.05, b - a - 0.01), U(x + plank / 2, -0.025 + random.uniform(-0.004, 0.004), (a + b) / 2),
                    random.choice(shades), rot=(random.uniform(-0.3, 0.3), random.uniform(-0.3, 0.3), random.uniform(-0.5, 0.5)), r=0.01, segs=1, parent=g)
            z += L
        x += plank
    col(name, ((x0 + x1) / 2, -0.25, (z0 + z1) / 2), (x1 - x0, 0.5, z1 - z0))


def stone_floor(name, x0, x1, z0, z1):
    g = G(name)
    t = 0.75
    for i in range(int((x1 - x0) / t)):
        for j in range(int((z1 - z0) / t)):
            box("Tile", US(t - 0.03, 0.06, t - 0.03), U(x0 + t / 2 + i * t, -0.03 + random.uniform(-0.005, 0.005), z0 + t / 2 + j * t),
                random.choice(STONES), rot=(random.uniform(-0.4, 0.4), random.uniform(-0.4, 0.4), random.uniform(-2, 2)), r=0.015, segs=1, parent=g)
    col(name, ((x0 + x1) / 2, -0.25, (z0 + z1) / 2), (x1 - x0, 0.5, z1 - z0))


def wall(name, a, b, axis, at, inward=0, doors=(), windows=()):
    """axis 'x' = wall along x at z=at; 'z' = along z at x=at. inward: +1/-1 toward the room for window sills.
    doors: [(centre, width, height)]; windows: [(centre, radius, sill, spring)]."""
    g = G("Walls")
    T = 0.25

    def P(along, y, perp=0.0):
        return U(along, y, at + perp) if axis == "x" else U(at + perp, y, along)

    def Sz(len_, h, thick):
        return US(len_, h, thick) if axis == "x" else US(thick, h, len_)

    def piece(lo, hi, y0, y1, m, thick=T, nm="Wall"):
        if hi - lo > 0.02 and y1 - y0 > 0.02:
            box(nm, Sz(hi - lo, y1 - y0, thick), P((lo + hi) / 2, (y0 + y1) / 2), m, r=0.0, parent=g)

    def solid(lo, hi, y0, y1):
        piece(lo, hi, y0, min(y1, 1.0), WAINS, T + 0.06, "Wainscot")
        piece(lo, hi, max(y0, 1.0), y1, PLASTER, T, "Plaster")
        if y0 < 1.0 < y1:
            piece(lo, hi, 0.98, 1.06, TRIM, T + 0.12, "Rail")
        if y0 <= 0.0:
            piece(lo, hi, 0.0, 0.12, TRIM, T + 0.1, "Skirting")

    def colbox(lo, hi, y0, y1):
        c = (lo + hi) / 2
        col(name, (c, (y0 + y1) / 2, at) if axis == "x" else (at, (y0 + y1) / 2, c), (hi - lo, y1 - y0, T) if axis == "x" else (T, y1 - y0, hi - lo))

    def corners(lo, hi, spring, r):
        c = (lo + hi) / 2
        sp = box("Spandrel", Sz(hi - lo, r, T), P(c, spring + r / 2), PLASTER, r=0, parent=g)
        cut = cyl("ArcCut", r, 0.6, P(c, spring), None, rot=(90, 0, 0) if axis == "x" else (0, 90, 0), verts=40, r=0)
        md = sp.modifiers.new("Arch", "BOOLEAN"); md.object = cut; md.operation = "DIFFERENCE"; md.solver = "EXACT"
        cut.hide_render = True
        cutters.append(cut)

    def arch_ring(nm, c, spring, r, m, thick, deep):
        rr = kit.keep_upper(ring(nm, r, thick, P(c, spring), m, rot=(90, 0, 0) if axis == "x" else (90, 0, 90), seg=36, parent=g))
        rr.scale = (1, 1, deep)

    cuts = sorted([(c - w / 2, c + w / 2, "door", (h,)) for c, w, h in doors] + [(c - r, c + r, "win", (r, s, sp)) for c, r, s, sp in windows])
    x = a
    for lo, hi, kind, p in cuts:
        solid(x, lo, 0, H); colbox(x, lo, 0, H)
        if kind == "door":
            h = p[0]
            r = (hi - lo) / 2
            spring = h - r
            solid(lo, hi, h, H); colbox(lo, hi, h, H)
            corners(lo, hi, spring, r)
            for s in (lo, hi):
                box("Door Jamb", Sz(0.12, spring, 0.34), P(s, spring / 2), TRIM, r=0.03, parent=g)
            arch_ring("Door Arch", (lo + hi) / 2, spring, r, TRIM, 0.07, 2.2)
            n = 10   # a pine garland swag over each doorway
            for i in range(n + 1):
                t = i / n * math.pi
                ball("Swag", 0.09 + 0.02 * (i % 2), P((lo + hi) / 2 + math.cos(t) * r, spring + math.sin(t) * r + 0.05, -inward * 0.0 + (0.18 if inward == 0 else -0.18 * inward * -1)),
                     mat(PINE), parent=G("Decor"))
        else:
            r, sill, spring = p
            solid(lo, hi, 0, sill); colbox(lo, hi, 0, sill)
            solid(lo, hi, spring + r, H); colbox(lo, hi, spring, H)
            corners(lo, hi, spring, r)
            c = (lo + hi) / 2
            fw = mat(WOOD_MID, tex="Wood")
            for s in (-1, 1):
                box("Jamb", Sz(0.14, spring - sill, 0.34), P(c + s * (r + 0.02), (sill + spring) / 2), fw, r=0.03, parent=g)
            arch_ring("Win Arch", c, spring, r + 0.02, fw, 0.08, 2.0)
            box("Sill", Sz(2 * r + 0.5, 0.1, 0.5), P(c, sill - 0.05, inward * 0.12), fw, r=0.04, parent=g)
            box("Mullion V", Sz(0.07, spring - sill + r, 0.08), P(c, (sill + spring + r) / 2), fw, r=0.02, parent=g)
            box("Mullion H", Sz(2 * r, 0.07, 0.08), P(c, spring), fw, r=0.02, parent=g)
            for k in range(-3, 4):   # snow bank outside on the sill
                ball("Sill Snow", 0.13 + random.uniform(-0.02, 0.03), P(c + k * r * 0.28, sill + 0.03, -inward * 0.2), mat(SNOW), scale=(1, 1, 0.6), parent=g)
            for s in (-1, 1):   # candles inside
                cyl("Candle", 0.03, 0.18, P(c + s * (r - 0.15), sill + 0.09, inward * 0.25), mat(CREAM), verts=12, r=0.006, parent=G("Decor"))
                ball("Flame", 0.022, P(c + s * (r - 0.15), sill + 0.21, inward * 0.25), mat(FLAME, glow=8.0), scale=(1, 1, 1.6), parent=G("Decor"))
        x = hi
    solid(x, b, 0, H); colbox(x, b, 0, H)


def ceiling(name, x0, x1, z0, z1):
    g = G("Timber")
    box(name + " Ceiling", US(x1 - x0, 0.1, z1 - z0), U((x0 + x1) / 2, H + 0.05, (z0 + z1) / 2), mat("4E3020"), r=0, parent=g)
    n = max(2, int((x1 - x0) / 3.4))
    for i in range(n + 1):
        x = x0 + 0.13 + i * (x1 - x0 - 0.26) / n
        box("Beam", US(0.26, 0.28, z1 - z0), U(x, H - 0.14, (z0 + z1) / 2), TRIM, rot=(0, 0, random.uniform(-0.3, 0.3)), r=0.03, parent=g)


# ============================================================================ props
def gift(at, size, body, ribbon, grp="Decor"):
    g = empty("Gift", U(*at), G(grp))
    g.rotation_euler = Euler((0, 0, math.radians(random.uniform(-25, 25))))
    sx, sy, sz = size
    box("Box", (sx, sz, sy), (0, 0, sy / 2), mat(body), r=0.03, segs=2, parent=g)
    box("Ribbon A", (sx + 0.01, 0.06, sy + 0.01), (0, 0, sy / 2), mat(ribbon), r=0.01, parent=g)
    box("Ribbon B", (0.06, sz + 0.01, sy + 0.01), (0, 0, sy / 2), mat(ribbon), r=0.01, parent=g)
    for s in (-1, 1):
        ring("Bow", 0.06, 0.022, (s * 0.06, 0, sy + 0.04), mat(ribbon), rot=(90, 0, 90 + s * 25), seg=8, parent=g)


GIFTS = [(RED, GOLD), (GREEN, RED), (GOLD, RED), ("3A86FF", WALLS), (WALLS, RED), ("8E5CC7", GOLD)]


def gift_pile(cx, cz, n=6, scale=1.0):
    for i in range(n):
        s = random.uniform(0.26, 0.42) * scale
        c, rb = random.choice(GIFTS)
        gift((cx + random.uniform(-0.35, 0.35) * scale, (i // 3) * 0.3 * scale, cz + random.uniform(-0.35, 0.35) * scale), (s, s * random.uniform(0.7, 1.0), s * 0.9), c, rb)
    col("Gift Pile", (cx, 0.3 * scale, cz), (1.0 * scale, 0.6 * scale, 1.0 * scale))


def crumple(at, size):
    pts = [(random.uniform(-size, size) * 0.6, random.uniform(-size, size) * 0.6, random.uniform(-size, size) * 0.6, size * random.uniform(0.55, 0.8)) for _ in range(6)]
    blob("Paper Ball", pts, U(*at), random.choice([mat(RED), mat(RED), mat(WALLS)]), resolution=size * 0.35, parent=G("Decor"))


def lantern(x, z, y=2.55, power=1.1):
    g = G("Lanterns")
    cyl("Chain", 0.012, H - 0.3 - y - 0.25, U(x, (H - 0.3 + y + 0.25) / 2, z), IRON, verts=6, r=0, parent=g)
    cyl("Cap", 0.16, 0.12, U(x, y + 0.25, z), IRON, r2=0.05, verts=8, r=0.01, parent=g)
    box("Glass", US(0.22, 0.3, 0.22), U(x, y + 0.05, z), mat(LANTERN, glow=8.0), r=0.02, parent=g)
    for sx in (-1, 1):
        for sz in (-1, 1):
            box("Bar", US(0.03, 0.34, 0.03), U(x + sx * 0.11, y + 0.05, z + sz * 0.11), IRON, r=0.008, segs=1, parent=g)
    box("Base", US(0.27, 0.05, 0.27), U(x, y - 0.13, z), IRON, r=0.015, parent=g)
    light(LANTERN, power, 6, (x, y - 0.1, z))


def bunting(x0, x1, z, y=3.1, sag=0.35):
    g = G("Decor")
    n = int(abs(x1 - x0) / 0.34)
    cols = [RED, GOLD, GREEN, WALLS, "3A86FF"]
    for i in range(n):
        t = (i + 0.5) / n
        cyl("Flag", 0.12, 0.01, U(x0 + (x1 - x0) * t, y - sag * math.sin(t * math.pi) - 0.08, z), mat(cols[i % len(cols)]), rot=(90, 0, 30), verts=3, r=0, parent=g)
    kit.tube("String", [U(x0, y, z), U((x0 + x1) / 2, y - sag, z), U(x1, y, z)], [0.008, 0.008, 0.008], mat(CREAM), parent=g)


def garland(x0, x1, z, y=3.25, along="x"):
    """Cheap pine garland: a fat tapered tube with clumps and baubles (metaballs this long are too slow)."""
    g = G("Decor")
    n = int(abs(x1 - x0) / 0.5) + 1
    pts = []
    for i in range(n):
        t = i / (n - 1)
        a = x0 + (x1 - x0) * t
        yy = y - 0.18 * abs(math.sin(t * math.pi * max(1, n // 6)))
        pts.append(U(a, yy, z) if along == "x" else U(z, yy, a))
    kit.tube("Garland", pts, [0.09] * n, mat(PINE), parent=g)
    for i in range(0, n, 2):
        p = pts[i]
        ball("Bauble", 0.05, (p[0], p[1], p[2] - 0.12), mat([RED, GOLD, "3A86FF"][(i // 2) % 3], gloss=True), parent=g)


def rug(cx, cz, w, d, color, border=CREAM):
    box("Rug", US(w, 0.02, d), U(cx, 0.012, cz), mat(color, tex="Rug"), r=0.01, parent=G("Decor"))
    box("Rug Border", US(w + 0.2, 0.015, d + 0.2), U(cx, 0.007, cz), mat(border), r=0.01, parent=G("Decor"))


def belt(name, parent, x, z0, z1, top=0.75, width=0.7, legs=True):
    """Conveyor along z from z0 to z1: slate frame + yellow rails (joined into 'Belts'), scrolling surface named
    `name` under `parent` (kept separate: Unity gives it a collider and BeltScroll)."""
    g = G("Belts")
    L = abs(z1 - z0)
    zc = (z0 + z1) / 2
    box("Belt Frame", US(width + 0.1, 0.18, L), U(x, top - 0.11, zc), mat("3A4256"), r=0.04, parent=g)
    for s in (-1, 1):
        box("Belt Rail", US(0.06, 0.1, L + 0.04), U(x + s * (width / 2 + 0.05), top + 0.02, zc), mat(YELLOW), r=0.025, parent=g)
        for i in range(int(L / 0.6) + 1):
            cyl("Roller Cap", 0.07, 0.03, U(x + s * (width / 2 + 0.06), top - 0.1, min(z0, z1) + 0.3 + i * 0.6), mat(GOLD, gloss=True), rot=(0, 90, 0), verts=16, r=0.01, parent=g)
    if legs:
        for zz in (min(z0, z1) + 0.3, max(z0, z1) - 0.3):
            box("Belt Leg", US(width, top - 0.2, 0.1), U(x, (top - 0.2) / 2, zz), mat("3A4256"), r=0.02, parent=g)
    if legs:
        col(name + " Frame", (x, (top - 0.02) / 2, zc), (width + 0.2, top - 0.02, L))
    else:   # wall-mounted: only the frame itself, the floor below stays walkable
        col(name + " Frame", (x, top - 0.11, zc), (width + 0.2, 0.2, L))
    bpy.ops.mesh.primitive_plane_add(size=1)
    s = bpy.context.active_object
    s.scale = (width, L, 1)
    bpy.ops.object.transform_apply(scale=True)
    s.name = name
    s.data.materials.append(mat("FFFFFF", tex="Belt"))
    s.location = U(x, top + 0.003, zc)
    s.parent = parent
    uv = s.data.uv_layers.active.data
    flip = 1   # V runs along the object's +Z; Unity yaws InBelt 180 so +Z is the travel direction
    for loop in s.data.loops:
        co = s.data.vertices[loop.vertex_index].co
        uv[loop.index].uv = (co.x / width + 0.5, (flip * co.y / L + 0.5) * L)
    return s


def candy_cane(at, yaw=0):
    g = empty("Candy Cane", U(*at), G("Decor"))
    g.rotation_euler = Euler((0, 0, math.radians(yaw)))
    kit.tube("Cane", [(0, 0, 0.02), (0, 0, 0.22), (0.02, 0, 0.3), (0.08, 0, 0.3), (0.1, 0, 0.24)], [0.022] * 5, mat(WALLS), parent=g)
    for k in range(5):
        ring("Stripe", 0.024, 0.008, (0, 0, 0.04 + k * 0.045), mat(RED), rot=(0, 0, 0), seg=12, parent=g)


# ============================================================================ WRAPPING HALL  x -12..12, z -5..5
floor("Hall Floor", -12, 12, -5, 5)
ceiling("Hall", -12, 12, -5, 5)
BX = [-7.5, -2.5, 2.5, 7.5]
LANE_X = [1.5, 3.3, 6.7, 8.5]
PANEL_X = [-10.0, -7.5, -5.0, -2.5]
for i, bx in enumerate(BX):
    n = i + 1
    st = empty(f"Station_{n}", (0, 0, 0), root)   # at the origin: its children carry world positions
    g = G("Benches")
    box("Bench Top", US(2.6, 0.08, 1.6), U(bx, 0.56, 0), TOP, r=0.03, parent=g)   # 1.6 deep: room for 0.5 m paper flaps
    for lx in (-1.15, 1.15):
        for lz in (-0.7, 0.7):
            box("Bench Leg", US(0.12, 0.52, 0.12), U(bx + lx, 0.26, lz), mat(WOOD_MID, tex="Wood"), r=0.03, parent=g)
    box("Bench Shelf", US(2.4, 0.05, 1.4), U(bx, 0.14, 0), mat(WOOD_MID, tex="Wood"), r=0.015, parent=g)
    box("Runner", US(2.6, 0.012, 0.16), U(bx, 0.606, -0.72), mat(PCOL[i], tex="Felt"), r=0.004, parent=g)      # player colour strip
    box("Crate", US(0.6, 0.26, 0.5), U(bx + 0.6, 0.3, 0), mat(PCOL[i]), r=0.04, parent=g)
    col(f"Bench {n}", (bx, 0.3, 0), (2.7, 0.6, 1.7))   # top exactly at 0.6, a little bigger than the top
    # paper roll stand (right end) and tape stand
    cyl("Roll Stand", 0.03, 0.5, U(bx + 1.05, 0.85, 0.35), IRON, verts=10, r=0, parent=g)
    roll = cyl("Paper Roll", 0.09, 0.55, U(bx + 1.05, 0.85, 0.35), PAPER, rot=(0, 90, 0), verts=24, r=0.012, parent=g)
    box("Tape Stand", US(0.22, 0.12, 0.14), U(bx + 1.05, 0.66, -0.35), mat(RED), r=0.03, parent=g)
    cyl("Tape On Stand", 0.06, 0.05, U(bx + 1.05, 0.76, -0.35), mat("F3E9C8"), rot=(0, 90, 0), verts=20, r=0.01, parent=g)
    # wall hatch + this station's incoming belt from the north wall down to the bench's back-left
    hx = bx - 0.8
    box("Hatch", US(0.95, 0.75, 0.2), U(hx, 1.05, 4.85), mat("3A4256"), r=0.06, parent=g)
    box("Hatch Flaps", US(0.7, 0.5, 0.05), U(hx, 1.05, 4.74), mat(WALLS), r=0.02, parent=g)
    box("Hatch Number", US(0.36, 0.36, 0.04), U(hx, 1.65, 4.73), mat(PCOL[i]), r=0.08, parent=g)
    belt(f"S{n}_InBelt@180", st, hx, 4.7, 0.85)
    mark(f"S{n}_PartsDrop", (hx, 0.78, 1.0), 180, st)
    mark(f"S{n}_ToySpot", (bx, 0.6, 0.0), 0, st)
    mark(f"S{n}_Spawn", (bx, 0.05, -1.7), 0, st)
    mark(f"S{n}_PaperRoll", (bx + 1.05, 0.85, 0.35), 0, st)
    mark(f"S{n}_TapeStand", (bx + 1.05, 0.7, -0.35), 0, st)
    mark(f"S{n}_OutLane", (LANE_X[i], 0.78, 6.2), 0, st)
    mark(f"S{n}_FixPanel", (PANEL_X[i], 0, 12.85), 180, st)
    lantern(bx, -0.9)
# the order TV, centred on the north wall between station 2 and 3 belts
TVX, TVY, TVZ = 0.0, 2.25, 5.0
tv = G("TV")
box("TV Shelf", US(2.3, 0.1, 0.6), U(TVX, TVY - 0.85, TVZ - 0.35), TRIM, r=0.03, parent=tv)
box("TV Cabinet", US(2.1, 1.5, 0.6), U(TVX, TVY, TVZ - 0.35), mat(WOOD_MID, tex="Wood"), r=0.18, segs=4, parent=tv)
box("TV Bezel", US(1.78, 1.18, 0.06), U(TVX - 0.05, TVY + 0.04, TVZ - 0.66), mat(CREAM), r=0.15, segs=4, parent=tv)
box("TV Screen", US(1.6, 1.02, 0.04), U(TVX - 0.05, TVY + 0.04, TVZ - 0.69), mat("16202E"), r=0.12, segs=4, parent=tv)
mark("MARK_TVScreen", (TVX - 0.05, TVY + 0.04, TVZ - 0.715))
for k, c in enumerate([RED, GOLD]):
    cyl("Knob", 0.07, 0.06, U(TVX + 0.92, TVY + 0.2 - k * 0.28, TVZ - 0.66), mat(c, gloss=True), rot=(90, 0, 0), verts=16, r=0.015, parent=tv)
for s in (-1, 1):
    kit.tube("Antenna", [U(TVX + s * 0.15, TVY + 0.74, TVZ - 0.35), U(TVX + s * 0.42, TVY + 1.08, TVZ - 0.35)], [0.015, 0.012], IRON, parent=tv)
    ball("Antenna Tip", 0.035, U(TVX + s * 0.42, TVY + 1.08, TVZ - 0.35), mat(RED, gloss=True), parent=tv)
col("TV", (TVX, TVY - 0.2, TVZ - 0.35), (2.3, 2.0, 0.7))
rug(0, -2.6, 16.0, 1.6, "C8423F")
bunting(-11.8, 11.8, -2.6)
garland(-11.8, 11.8, 4.75)
gift_pile(-11.0, -4.0, 6)
gift_pile(11.0, -4.0, 5)
for _ in range(10):
    crumple((random.uniform(-11, 11), 0.06, random.uniform(-4.5, -1.2)), random.uniform(0.05, 0.08))

# ============================================================================ BELT ROOM  x 0..12, z 5..13
floor("Belt Floor", 0, 12, 5, 13, shades=[mat("6E4429", tex="Wood"), mat(WOOD_DARK, tex="Wood")])
ceiling("Belt", 0, 12, 5, 13)
for i, lx in enumerate(LANE_X):
    st = [o for o in root.children if o.name == f"Station_{i + 1}"][0]
    belt(f"S{i + 1}_OutBelt@0", st, lx, 6.0, 12.5)   # into the "To Santa" hatch
    box("Lane Stripe", US(0.9, 0.006, 1.0), U(lx, 0.003, 5.6), mat(PCOL[i]), r=0, parent=G("Decor"))
    box("Lane Sign", US(0.38, 0.38, 0.05), U(lx, 2.95, 6.0), mat(PCOL[i]), r=0.08, parent=G("Decor"))   # above head height
    cyl("Sign Wire", 0.008, H - 3.15, U(lx, (H + 3.15) / 2, 6.0), IRON, verts=6, r=0, parent=G("Decor"))
# "To Santa" hatches: each OUT lane runs into a flap door in the north wall with a warm glow behind it.
# Santa is never seen; a red hat silhouette on a cream plaque says where the gifts go.
hs = G("Hatches")
for i, lx in enumerate(LANE_X):
    box("Hatch Frame", US(1.1, 1.05, 0.3), U(lx, 0.95, 12.78), TRIM, r=0.06, parent=hs)
    box("Hatch Glow", US(0.85, 0.75, 0.05), U(lx, 0.92, 12.9), mat(FLAME, glow=3.5), r=0.03, parent=hs)
    for k in range(4):
        box("Hatch Flap", US(0.2, 0.68, 0.03), U(lx - 0.3 + k * 0.2, 0.96, 12.62), mat(WALLS), rot=(random.uniform(-3, 3), 0, 0), r=0.02, parent=hs)
    box("Plaque", US(0.62, 0.34, 0.05), U(lx, 1.75, 12.83), mat(CREAM), r=0.06, parent=hs)
    cyl("Plaque Hat", 0.1, 0.2, U(lx - 0.02, 1.79, 12.79), mat(RED), r2=0.02, rot=(0, 0, -15), verts=16, r=0.01, parent=hs)
    box("Plaque Hat Brim", US(0.26, 0.05, 0.03), U(lx, 1.68, 12.79), mat(WHITE_FUR), r=0.02, parent=hs)
    ball("Plaque Hat Pom", 0.035, U(lx + 0.07, 1.89, 12.79), mat(WHITE_FUR), parent=hs)
    box("Lane Number", US(0.22, 0.22, 0.04), U(lx, 2.2, 12.83), mat(PCOL[i]), r=0.05, parent=hs)
    col(f"Hatch {i + 1}", (lx, 1.4, 12.8), (1.1, 2.0, 0.3))
for x_ in (2.4, 7.6):
    light("FFC870", 0.9, 3.5, (x_, 1.0, 12.3))
mark("MARK_PileUp", (5.0, 0, 7.0))
for x_ in (3.0, 9.0):
    lantern(x_, 8.5)
gift_pile(11.0, 6.0, 5)
candy_cane((11.6, 0, 12.4), 40)
mark("MARK_Cane1", (11.6, 0.15, 12.4))

# ============================================================================ REPAIR CORNER  x -12..0, z 5..13
stone_floor("Repair Floor", -12, 0, 5, 13)
ceiling("Repair", -12, 0, 5, 13)
rp = G("Repair")
for i, px in enumerate(PANEL_X):   # four colour-coded fix panels on the north wall, facing south
    box("Panel Cabinet", US(0.9, 1.1, 0.3), U(px, 1.2, 12.7), mat(TIN), r=0.08, segs=3, parent=rp)
    box("Panel Band", US(0.92, 0.16, 0.32), U(px, 1.72, 12.7), mat(PCOL[i]), r=0.04, parent=rp)
    box("Panel Number", US(0.3, 0.3, 0.04), U(px, 2.1, 12.55), mat(PCOL[i]), r=0.08, parent=rp)
    box("Panel Screen", US(0.62, 0.42, 0.04), U(px, 1.25, 12.54), mat("2C3242", glow=0.4), r=0.05, parent=rp)
    for k, c in enumerate([RED, GOLD, GREEN]):
        cyl("Button", 0.04, 0.04, U(px - 0.2 + k * 0.2, 0.85, 12.54), mat(c, gloss=True), rot=(90, 0, 0), verts=16, r=0.01, parent=rp)
    kit.tube("Lever", [U(px + 0.36, 0.95, 12.52), U(px + 0.42, 1.12, 12.46), U(px + 0.44, 1.25, 12.44)], [0.022, 0.02, 0.018], IRON, parent=rp)
    ball("Lever Knob", 0.05, U(px + 0.44, 1.27, 12.44), mat(RED, gloss=True), parent=rp)
    col(f"Panel {i + 1}", (px, 1.2, 12.7), (0.9, 1.1, 0.3))
    empty(f"MARK_Siren{i + 1}@180", U(px, 2.5, 12.6), G("Markers"))
# copper boiler, pipes, returns bin, tool shelf
copper = mat("C87533", gloss=True)
cyl("Boiler Tank", 0.75, 2.0, U(-10.6, 1.2, 7.2), copper, verts=36, r=0.08, parent=rp)
for y in (0.5, 1.2, 1.9):
    ring("Boiler Band", 0.77, 0.045, U(-10.6, y, 7.2), IRON, parent=rp)
ball("Boiler Dome", 0.75, U(-10.6, 2.2, 7.2), copper, scale=(1, 1, 0.5), parent=rp)
box("Boiler Door", US(0.55, 0.42, 0.08), U(-10.6, 0.5, 7.95), IRON, r=0.04, parent=rp)
box("Grate Glow", US(0.4, 0.2, 0.05), U(-10.6, 0.5, 8.0), mat(FIRE, glow=7.0), r=0.03, parent=rp)
light(FIRE, 1.8, 6, (-10.6, 0.7, 8.4), flicker=True)
col("Boiler", (-10.6, 1.3, 7.2), (1.6, 2.6, 1.6))
kit.tube("Pipe", [U(-10.6, 2.6, 7.2), U(-10.6, 3.1, 7.2), U(-6, 3.1, 12.5), U(-1, 3.1, 12.5)], [0.09] * 4, copper, parent=rp)
cyl("Returns Bin", 0.45, 0.7, U(-1.2, 0.35, 6.2), mat(WOOD_MID, tex="Wood"), r2=0.5, verts=20, r=0.03, parent=rp)
box("Bin Sign", US(0.4, 0.22, 0.03), U(-1.2, 0.9, 5.8), mat(CREAM), r=0.04, parent=rp)
col("Returns Bin", (-1.2, 0.35, 6.2), (1.0, 0.7, 1.0))
box("Tool Shelf", US(0.4, 2.2, 2.4), U(-11.75, 1.1, 10.4), TRIM, r=0.03, parent=rp)
for k in range(3):
    for j in range(4):
        box("Tool Box", US(0.3, 0.22, 0.45), U(-11.7, 0.4 + k * 0.7, 9.5 + j * 0.6), mat(random.choice([RED, GOLD, "3A86FF", GREEN])), rot=(0, 0, random.uniform(-4, 4)), r=0.03, parent=rp)
col("Tool Shelf", (-11.75, 1.1, 10.4), (0.45, 2.2, 2.4))
lantern(-6.0, 9.0, power=1.0)
candy_cane((-11.7, 2.25, 10.0), 0)
mark("MARK_Cane2", (-11.7, 2.4, 10.0))

# ============================================================================ COZY LOUNGE  x -12..12, z -13..-5
floor("Lounge Floor", -12, 12, -13, -5)
ceiling("Lounge", -12, 12, -13, -5)
FX, FZ = -7.0, -5.0   # fireplace against the hall wall, facing south into the lounge
fp = G("Fireplace")
box("Hearth", US(3.0, 0.14, 1.0), U(FX, 0.07, FZ - 0.5), mat(STONE_DARK, tex="Stone"), r=0.05, parent=fp)
box("Firebox", US(1.4, 1.05, 0.1), U(FX, 0.6, FZ - 0.02), mat("2A1A14"), r=0.02, parent=fp)
for row in range(10):
    y = 0.2 + row * 0.19
    xx = FX - 1.4 + (row % 2) * 0.17
    while xx < FX + 1.3:
        sw = random.uniform(0.24, 0.36)
        cx = xx + sw / 2
        if not (abs(cx - FX) < 0.68 and y < 1.1):
            box("Stone", US(sw - 0.02, 0.17 + random.uniform(-0.02, 0.02), 0.3 + random.uniform(-0.05, 0.05)), U(cx, y, FZ - 0.15 - random.uniform(0, 0.04)),
                random.choice(STONES), rot=(random.uniform(-3, 3), random.uniform(-3, 3), random.uniform(-4, 4)), r=0.05, segs=2, parent=fp)
        xx += sw
box("Chimney", US(2.1, H - 2.05, 0.5), U(FX, 2.05 + (H - 2.05) / 2, FZ - 0.2), mat(STONE, tex="Stone"), r=0.04, parent=fp)
box("Mantel", US(3.1, 0.16, 0.44), U(FX, 2.02, FZ - 0.35), mat(WOOD_MID, tex="Wood"), r=0.04, parent=fp)
for k in range(14):
    ball("Mantel Pine", 0.11 + 0.02 * (k % 2), U(FX - 1.4 + k * 0.21, 2.14, FZ - 0.53), mat(PINE), parent=fp)
for i, c in enumerate(PCOL):
    sx = FX - 0.9 + i * 0.6
    kit.tube("Stocking", [U(sx, 1.97, FZ - 0.55), U(sx, 1.72, FZ - 0.57), U(sx, 1.56, FZ - 0.57), U(sx + 0.11, 1.48, FZ - 0.57)], [0.08, 0.085, 0.085, 0.07], mat(c, tex="Felt"), parent=fp)
    ring("Stocking Cuff", 0.08, 0.035, U(sx, 1.97, FZ - 0.55), mat(CREAM), parent=fp)
for k, a in enumerate((-12, 14, 0)):
    cyl("Log", 0.09, 0.85, U(FX, 0.29 + (0.11 if k == 2 else 0), FZ - 0.25), mat(WOOD_DARK), rot=(0, 90, a), verts=12, r=0.02, parent=fp)
blob("Flames", [(0, 0, 0.1, 0.24), (0.16, 0.05, 0.27, 0.17), (-0.18, 0, 0.22, 0.18), (0.02, 0, 0.46, 0.12)], U(FX, 0.34, FZ - 0.27), mat(FIRE, glow=6.0), resolution=0.03, parent=fp)
blob("Flame Core", [(0, 0, 0.08, 0.14), (0.06, 0, 0.22, 0.1)], U(FX, 0.34, FZ - 0.35), mat(FLAME, glow=9.0), resolution=0.025, parent=fp)
col("Fireplace", (FX, 1.0, FZ - 0.45), (3.2, 2.0, 1.0))
light(FIRE, 2.6, 7, (FX, 0.7, FZ - 1.2), flicker=True)
# tree in the south-east corner by the big window
TX, TZ = 8.5, -11.0
tr = G("Tree")
cyl("Pot", 0.36, 0.4, U(TX, 0.2, TZ), mat(RED), r2=0.3, r=0.03, parent=tr)
for k in range(4):
    rad = 1.1 - k * 0.23
    t = cyl("Tier", rad, 0.85, U(TX, 0.95 + k * 0.48, TZ), mat(GREEN), r2=rad * 0.25, verts=28, r=0.06, parent=tr)
    subsurf(t, 1)
    for j in range(10):
        a = j / 10 * math.tau + k
        ball("Bulb", 0.05, U(TX + math.cos(a) * rad * 0.8, 0.68 + k * 0.48, TZ + math.sin(a) * rad * 0.8), mat(random.choice([RED, GOLD, "3A86FF", "FFFFFF"]), glow=5.0), parent=tr)
    for j in range(4):
        a = j / 4 * math.tau + k * 0.7 + 0.4
        ball("Bauble", 0.08, U(TX + math.cos(a) * rad * 0.72, 0.78 + k * 0.48, TZ + math.sin(a) * rad * 0.72), mat(RED if j % 2 else GOLD, gloss=True), parent=tr)
kit.star("Star", 0.22, 0.1, 0.07, U(TX, 2.95, TZ), mat(GOLD, glow=2.0), parent=tr)
col("Tree", (TX, 1.2, TZ), (2.0, 2.4, 2.0))
light("FFC870", 1.0, 4, (TX - 0.8, 1.6, TZ + 0.8), flicker=True)
gift_pile(TX - 1.0, TZ + 1.0, 6)
candy_cane((TX + 0.7, 0, TZ - 0.9), 120)
mark("MARK_Cane3", (TX + 0.7, 0.15, TZ - 0.9))
# sofa and armchairs facing the fire, rug, coffee table with cookies and milk
SZ = FZ - 3.6
rug(FX, FZ - 2.2, 4.2, 3.0, "2E7D3E")
so = G("Sofa")
SOFA = mat("B8463F", tex="Felt")
box("Sofa Seat", US(2.6, 0.38, 0.9), U(FX, 0.3, SZ), SOFA, r=0.12, segs=3, parent=so)
box("Sofa Back", US(2.6, 0.7, 0.28), U(FX, 0.68, SZ - 0.38), SOFA, r=0.12, segs=3, parent=so)
for s in (-1, 1):
    box("Sofa Arm", US(0.3, 0.5, 0.9), U(FX + s * 1.3, 0.45, SZ), SOFA, r=0.12, segs=3, parent=so)
    box("Cushion", US(0.5, 0.42, 0.14), U(FX + s * 0.7, 0.66, SZ - 0.18), mat(GOLD if s < 0 else GREEN, tex="Felt"), rot=(-15, 0, s * 8), r=0.07, segs=2, parent=so)
col("Sofa", (FX, 0.45, SZ - 0.1), (2.9, 0.9, 1.1))
mark("MARK_Sofa", (FX, 0.45, SZ), 0)
for s, (ax, ry) in zip((-1, 1), ((FX - 2.5, 70), (FX + 2.5, -70))):
    ch = empty("Armchair", U(ax, 0, FZ - 2.0), so)
    ch.rotation_euler = Euler((0, 0, math.radians(ry)))
    box("Seat", (0.9, 0.85, 0.36), (0, 0, 0.3), mat("2E6A8E", tex="Felt"), r=0.12, parent=ch)
    box("Back", (0.9, 0.26, 0.7), (0, -0.36, 0.7), mat("2E6A8E", tex="Felt"), r=0.12, parent=ch)
    for t in (-1, 1):
        box("Arm", (0.22, 0.85, 0.45), (t * 0.45, 0, 0.45), mat("2E6A8E", tex="Felt"), r=0.1, parent=ch)
    col(f"Armchair {s}", (ax, 0.45, FZ - 2.0), (1.0, 0.9, 1.0))
CT = FZ - 2.2
box("Coffee Table", US(1.2, 0.08, 0.7), U(FX, 0.42, CT), TOP, r=0.03, parent=so)
for lx in (-0.5, 0.5):
    for lz in (-0.28, 0.28):
        box("Table Leg", US(0.07, 0.38, 0.07), U(FX + lx, 0.19, CT + lz), mat(WOOD_MID, tex="Wood"), r=0.015, parent=so)
col("Coffee Table", (FX, 0.23, CT), (1.2, 0.46, 0.7))
cyl("Plate", 0.15, 0.02, U(FX - 0.2, 0.47, CT), mat("F4F1EA"), r=0.008, parent=so)
for k in range(3):
    cyl("Cookie", 0.05, 0.016, U(FX - 0.25 + k * 0.05, 0.49 + k * 0.013, CT - 0.02 + k * 0.02), mat(CARAMEL), rot=(random.uniform(-8, 8), 0, 0), verts=14, r=0.005, parent=so)
cyl("Milk", 0.045, 0.14, U(FX + 0.25, 0.53, CT + 0.1), mat("F4F1EA"), r=0.01, verts=16, parent=so)
# bookshelf, scroll, rocking chair spot, candy canes
bk = G("Bookshelf")
box("Shelf Case", US(0.45, 2.4, 2.2), U(-11.7, 1.2, -9.5), TRIM, r=0.03, parent=bk)
for k in range(4):
    y = 0.35 + k * 0.55
    zz = -10.5
    while zz < -8.6:
        w = random.uniform(0.06, 0.12)
        box("Book", US(0.3, random.uniform(0.3, 0.42), w), U(-11.55, y + 0.18, zz), mat(random.choice([RED, GREEN, GOLD, "3A86FF", "8E5CC7", CREAM])), rot=(random.uniform(-6, 6), 0, 0), r=0.01, parent=bk)
        zz += w + 0.01
col("Bookshelf", (-11.7, 1.2, -9.5), (0.5, 2.4, 2.2))
candy_cane((-11.55, 1.45, -8.9), 0)
mark("MARK_Cane4", (-11.55, 1.6, -8.9))
box("Scroll", US(0.5, 0.9, 0.01), U(-3.0, 1.8, -5.15), mat(CREAM, tex="Plaster"), rot=(0, 0, 3), r=0.004, parent=G("Decor"))
for k in range(9):
    box("Scroll Line", US(random.uniform(0.2, 0.36), 0.012, 0.004), U(-3.04, 2.15 - k * 0.075, -5.16), mat(RED if k % 3 == 2 else LEATHER), r=0, parent=G("Decor"))
lantern(0.0, -9.0, power=1.0)
lantern(6.0, -8.0, power=0.9)
garland(-11.8, 11.8, -5.25)
gift_pile(-10.8, -12.0, 5)
candy_cane((3.0, 0, -12.6), 210)
mark("MARK_Cane5", (3.0, 0.15, -12.6))
mark("MARK_Podium", (0, 0, -8.6), 0)



# ============================================================================ Christmas density pass (emissive, WebGL-cheap)
BULBS = [mat("FFE6A8", glow=6.0), mat(RED, glow=5.0), mat("3CB05A", glow=5.0), mat(GOLD, glow=6.0), mat("5AA0FF", glow=5.0)]
_bulb_i = [0]


def string_lights(pts, sag=0.18, spacing=0.34):
    """Fairy lights strung through pts (Unity coords): a thin wire that sags between hooks, glowing bulbs along it."""
    g = G("Lights Deco")
    for a, b in zip(pts[:-1], pts[1:]):
        ax, ay, az = a
        bx, by, bz = b
        L = math.dist((ax, az), (bx, bz)) + abs(ay - by)
        n = max(2, int(L / spacing))
        path = []
        for i in range(n + 1):
            t = i / n
            p = (ax + (bx - ax) * t, ay + (by - ay) * t - sag * math.sin(t * math.pi), az + (bz - az) * t)
            path.append(p)
            if 0 < i < n:
                m = BULBS[_bulb_i[0] % len(BULBS)]
                _bulb_i[0] += 1
                ball("Bulb", 0.028, U(p[0], p[1] - 0.04, p[2]), m, scale=(1, 1, 1.3), seg=6, parent=g)
        kit.tube("Light Wire", [U(*p) for p in path[::max(1, len(path) // 6)]] + [U(*path[-1])], [0.006] * (len(path[::max(1, len(path) // 6)]) + 1), mat("1F3A2A"), parent=g, res=8, sides=4)   # hair-thin wire: 4 sides is plenty


def perimeter(x0, x1, z0, z1, y=3.28, inset=0.18, step=1.6):
    """Hooks every `step` metres around a room just under the ceiling, swagged lights between them."""
    corners = [(x0 + inset, z0 + inset), (x1 - inset, z0 + inset), (x1 - inset, z1 - inset), (x0 + inset, z1 - inset), (x0 + inset, z0 + inset)]
    pts = []
    for (ax, az), (bx, bz) in zip(corners[:-1], corners[1:]):
        n = max(1, int(math.dist((ax, az), (bx, bz)) / step))
        for i in range(n):
            t = i / n
            pts.append((ax + (bx - ax) * t, y, az + (bz - az) * t))
    pts.append((corners[-1][0], y, corners[-1][1]))
    string_lights(pts)


for room in ((-12, 12, -5, 5), (-12, 0, 5, 13), (0, 12, 5, 13), (-12, 12, -13, -5)):
    perimeter(*room)
# ceiling drapes across the hall and lounge (from wall to wall, sagging low and cosy)
for z in (-3.2, 3.2):
    string_lights([(-11.8, 3.3, z), (-4, 3.3, z * 0.4), (4, 3.3, z * 0.4), (11.8, 3.3, z)], sag=0.55, spacing=0.4)
for x in (-8, 0, 8):
    string_lights([(x, 3.3, -12.8), (x * 0.5, 3.3, -9), (x, 3.3, -5.2)], sag=0.5, spacing=0.4)
# lights round every doorway
for (dx, dz, w, h, ax) in ((-5, 5, 2.2, 2.6, "x"), (5, 5, 2.2, 2.6, "x"), (0, -5, 3.0, 2.8, "x"), (0, 7, 2.2, 2.6, "z")):
    r = w / 2
    spring = h - r
    arc = []
    for i in range(13):
        t = math.pi * i / 12
        a_ = math.cos(t) * (r + 0.12)
        y_ = spring + math.sin(t) * (r + 0.12)
        arc.append((dx + a_, y_, dz - 0.2) if ax == "x" else (dx - 0.2, y_, dz + a_))
    string_lights(arc, sag=0.02, spacing=0.25)


def wreath(at, facing="z", s=1.0):
    g = G("Decor")
    rot = (90, 0, 0) if facing == "z" else (90, 0, 90)
    ring("Wreath", 0.3 * s, 0.1 * s, U(*at), mat(PINE), rot=rot, seg=18, parent=g)
    for k in range(8):
        a = k / 8 * math.tau
        off = (math.cos(a) * 0.3 * s, math.sin(a) * 0.3 * s)
        p = (at[0] + off[0], at[1] + off[1], at[2]) if facing == "z" else (at[0], at[1] + off[1], at[2] + off[0])
        ball("Berry", 0.035 * s, U(*p), mat(RED, gloss=True), seg=8, parent=g)
    bow_at = (at[0], at[1] - 0.3 * s, at[2]) if facing == "z" else (at[0], at[1] - 0.3 * s, at[2])
    for sx in (-1, 1):
        ball("Wreath Bow", 0.08 * s, U(bow_at[0] + (sx * 0.08 * s if facing == "z" else 0), bow_at[1], bow_at[2] + (0 if facing == "z" else sx * 0.08 * s)), mat(RED), scale=(1.4, 0.6, 0.8), seg=10, parent=g)


# wreaths on the walls (between windows, over door headers, on the hatches wall)
for at in ((-11.0, 2.3, -12.88), (11.0, 2.3, -12.88), (-2.6, 2.4, -12.88), (2.6, 2.4, -12.88)):
    wreath(at, "z")
for at in ((-5.0, 3.15, 4.82), (5.0, 3.15, 4.82), (0.0, 3.15, -4.82), (5.0, 2.4, 12.82), (-6.2, 2.5, 12.82)):
    wreath(at, "z", 0.8)
for at in ((-11.85, 2.95, -3.0), (11.85, 2.95, -3.0), (-11.85, 2.95, 3.0), (11.85, 2.95, 3.0), (-11.85, 2.3, -9.0), (11.85, 2.3, -9.0)):   # hall ones above the decor belts
    wreath(at, "x")

# ornaments hanging from the hall and lounge beams on little strings
for k in range(26):
    x = random.uniform(-11, 11)
    z = random.choice([random.uniform(-4.5, -1.5), random.uniform(-12.5, -6)])
    drop = random.uniform(0.25, 0.7)
    cyl("Hook String", 0.004, drop, U(x, H - 0.28 - drop / 2, z), mat(GOLD), verts=4, r=0, parent=G("Decor"))
    ball("Hanging Bauble", random.uniform(0.06, 0.1), U(x, H - 0.3 - drop, z), mat(random.choice([RED, GOLD, "3A86FF", "3CB05A", WALLS]), gloss=True), seg=10, parent=G("Decor"))
    if k % 4 == 0:
        kit.star("Hanging Star", 0.09, 0.04, 0.02, U(x + 0.3, H - 0.4 - drop, z), mat(GOLD, glow=1.5), parent=G("Decor"))

# second, smaller tree in the hall's north-east corner, presents underneath
T2X, T2Z = 10.6, 3.6
t2 = G("Tree 2")
cyl("Pot", 0.26, 0.3, U(T2X, 0.15, T2Z), mat("3CB05A"), r2=0.22, r=0.03, parent=t2)
for k in range(3):
    rad = 0.75 - k * 0.2
    t = cyl("Tier", rad, 0.6, U(T2X, 0.65 + k * 0.36, T2Z), mat(GREEN), r2=rad * 0.25, verts=24, r=0.05, parent=t2)
    subsurf(t, 1)
    for j in range(8):
        a = j / 8 * math.tau + k
        ball("Bulb", 0.04, U(T2X + math.cos(a) * rad * 0.8, 0.45 + k * 0.36, T2Z + math.sin(a) * rad * 0.8), random.choice(BULBS), seg=8, parent=t2)
kit.star("Star", 0.15, 0.07, 0.05, U(T2X, 1.95, T2Z), mat(GOLD, glow=2.0), parent=t2)
col("Tree 2", (T2X, 0.9, T2Z), (1.4, 1.8, 1.4))
gift_pile(T2X - 0.6, T2Z - 0.8, 4, 0.8)

# snowflake decals stuck on the window glass (flat white stars on every window)
for (cx, cz, ax, r) in ((0.0, -13.0, "x", 1.4), (-6.5, -13.0, "x", 0.8), (5.0, -13.0, "x", 0.8), (-12.0, 0.0, "z", 0.8), (12.0, 0.0, "z", 0.8)):
    for k in range(5):
        off = random.uniform(-r * 0.7, r * 0.7)
        y = random.uniform(1.3, 2.5)
        p = (cx + off, y, cz + (0.12 if cz < 0 else 0)) if ax == "x" else (cx + (0.12 if cx < 0 else -0.12), y, cz + off)
        kit.star("Window Flake", random.uniform(0.06, 0.11), 0.03, 0.008, U(*p), mat("FFFFFF", glow=0.6), rot=(0, 0, 90 if ax == "z" else 0), parent=G("Decor"))

# warm floor lamps in the lounge: cream shades glowing, a little pool of light each
for (lx, lz) in ((-10.6, -6.2), (-3.4, -10.6)):
    g = G("Decor")
    cyl("Lamp Base", 0.18, 0.05, U(lx, 0.025, lz), IRON, verts=16, r=0.01, parent=g)
    cyl("Lamp Pole", 0.025, 1.45, U(lx, 0.75, lz), IRON, verts=8, r=0, parent=g)
    cyl("Lamp Shade", 0.28, 0.32, U(lx, 1.55, lz), mat("FFE3B0", glow=2.2), r2=0.18, verts=20, r=0.02, parent=g)
    light("FFD9A0", 1.0, 4.5, (lx, 1.4, lz))
    col("Lamp", (lx, 0.8, lz), (0.4, 1.6, 0.4))

# candy canes hung on the hall walls, stockings over the hatch wall
for (x, z, rot) in ((-9.5, 4.85, 0), (-1.5, 4.85, 0), (9.0, 4.85, 0), (-11.85, -1.5, 90), (11.85, -1.5, -90)):
    candy_cane((x, 2.4, z), rot)
for i, c in enumerate(PCOL):
    sx = LANE_X[i]
    kit.tube("Hatch Stocking", [U(sx + 0.45, 2.1, 12.82), U(sx + 0.45, 1.86, 12.8), U(sx + 0.45, 1.72, 12.8), U(sx + 0.55, 1.64, 12.8)], [0.06, 0.065, 0.065, 0.055], mat(c, tex="Felt"), parent=G("Decor"))

# ============================================================================ FESTIVE PASS (user, 16:45): decor conveyors + big tree + fill
# Decorative present conveyors run high along walls, from one wall chute to another. The belt surface reaches inside
# both chute housings, so BeltRiders' wrap (end -> start) happens out of sight behind the flaps: no gift pops in or out.
DB = empty("DecorBelts", parent=root)   # not a G() group: its children must stay separate objects (Unity adds BeltScroll/BeltRiders)
_db = [0]


def chute(x, z, top, facing, axis="z"):
    """Wall chute housing around a belt end. facing = +1/-1: the open side points along +axis/-axis (into the room)."""
    g = G("Belts")
    w, h, d = 0.95, 0.75, 0.7
    def P(along, y, perp=0.0):
        return U(x + perp, y, z + along) if axis == "z" else U(x + along, y, z + perp)
    def S(a, y, p):
        return US(p, y, a) if axis == "z" else US(a, y, p)
    c = -facing * d / 2   # housing sits behind the opening, toward the wall
    box("Chute Top", S(d, 0.08, w), P(c, top + h - 0.04), mat("3A4256"), r=0.03, segs=1, parent=g)
    for s in (-1, 1):
        box("Chute Side", S(d, h, 0.08), P(c, top + h / 2 - 0.12, s * (w / 2 - 0.04)), mat("3A4256"), r=0.03, segs=1, parent=g)
    box("Chute Back", S(0.05, h, w), P(-facing * d, top + h / 2 - 0.12), mat("16202E"), r=0, parent=g)
    box("Chute Bottom", S(d, 0.06, w), P(c, top - 0.15), mat("3A4256"), r=0.02, segs=1, parent=g)
    box("Chute Rim", S(0.08, 0.1, w + 0.12), P(0, top + h), mat(RED), r=0.03, segs=1, parent=g)
    box("Chute Lamp", S(0.1, 0.12, 0.3), P(0.02 * facing, top + h + 0.1), mat(GOLD, glow=6.0), r=0.04, segs=1, parent=g)
    for k in range(4):   # hanging flap strips over the opening
        box("Chute Flap", S(0.03, h - 0.2, w / 4 - 0.02), P(0.01 * facing, top + (h - 0.2) / 2 + 0.05, -w / 2 + w / 8 + k * w / 4), mat(WALLS),
            rot=(random.uniform(-4, 4), 0, 0), r=0.01, segs=1, parent=g)


def decor_belt(x, z0, z1, top, axis_x=None):
    """Elevated wall belt along z from z0 to z1 (travel direction), chutes at both ends, brackets to the wall at axis_x."""
    _db[0] += 1
    yaw = 0 if z1 > z0 else 180
    s = belt(f"DecorBelt{_db[0]}@{yaw}", DB, x, z0, z1, top=top, width=0.6, legs=False)
    d = 1 if z1 > z0 else -1
    chute(x, z0 + d * 0.45, top, d)      # entry: open side faces the travel direction
    chute(x, z1 - d * 0.45, top, -d)     # exit
    if axis_x is not None:
        for zz in [z0 + (z1 - z0) * t for t in (0.12, 0.38, 0.62, 0.88)]:
            box("Belt Bracket", US(abs(axis_x - x) + 0.1, 0.08, 0.08), U((x + axis_x) / 2, top - 0.22, zz), IRON, r=0.01, parent=G("Belts"))
            box("Bracket Strut", US(0.06, 0.4, 0.06), U(axis_x - 0.05 * (1 if axis_x > x else -1), top - 0.42, zz), IRON, r=0.01, parent=G("Belts"))
    for side in (-1, 1):   # fairy lights along both rails
        string_lights([(x + side * 0.36, top + 0.1, z0 + d * 0.8), (x + side * 0.36, top + 0.1, z1 - d * 0.8)], sag=0.04, spacing=0.3)
    return s


decor_belt(-11.4, -4.95, 4.95, 2.2, axis_x=-11.87)    # hall west wall, north-bound
decor_belt(11.4, 4.95, -4.95, 2.2, axis_x=11.87)      # hall east wall, south-bound
decor_belt(11.45, 5.15, 12.95, 2.2, axis_x=11.87)     # belt room east wall, into the north wall

# big lit tree in the middle of the hall (between benches 2 and 3, clear of the beams)
BTX, BTZ = 0.0, 0.15
bt = G("Big Tree")
cyl("Pot", 0.34, 0.36, U(BTX, 0.18, BTZ), mat(RED), r2=0.28, r=0.03, parent=bt)
box("Pot Band", US(0.72, 0.06, 0.72), U(BTX, 0.3, BTZ), mat(GOLD, gloss=True), r=0.02, parent=bt)
for k in range(5):
    rad = 1.0 - k * 0.18
    t = cyl("Tier", rad, 0.75, U(BTX, 0.72 + k * 0.5, BTZ), mat(GREEN), r2=rad * 0.25, verts=28, r=0.06, parent=bt)
    subsurf(t, 1)
    for j in range(12):
        a = j / 12 * math.tau + k * 0.5
        ball("Bulb", 0.05, U(BTX + math.cos(a) * rad * 0.82, 0.48 + k * 0.5, BTZ + math.sin(a) * rad * 0.82), BULBS[(j + k) % len(BULBS)], seg=8, parent=bt)
    for j in range(5):
        a = j / 5 * math.tau + k * 0.9 + 0.3
        ball("Bauble", 0.075, U(BTX + math.cos(a) * rad * 0.7, 0.6 + k * 0.5, BTZ + math.sin(a) * rad * 0.7), mat([RED, GOLD, "3A86FF", WALLS, "8E5CC7"][j], gloss=True), seg=10, parent=bt)
kit.star("Star", 0.24, 0.11, 0.08, U(BTX, 3.2, BTZ), mat(GOLD, glow=6.0), parent=bt)
col("Big Tree", (BTX, 1.3, BTZ), (1.7, 2.6, 1.7))
light("FFC060", 1.6, 6, (BTX, 1.6, BTZ - 1.1))
for (gx, gz) in ((-0.75, -0.75), (0.8, -0.7)):
    for k in range(3):
        s_ = random.uniform(0.2, 0.3)
        c_, rb = random.choice(GIFTS)
        gift((BTX + gx + random.uniform(-0.15, 0.15), 0, BTZ + gz + random.uniform(-0.1, 0.1)), (s_, s_ * 0.85, s_), c_, rb)

# fill: more presents, garlands down the side walls, stockings, candy canes
for (px, pz, n) in ((-11.0, -1.0, 4), (3.0, 4.2, 3), (11.2, 10.5, 4), (-0.8, 10.5, 3), (2.0, -12.2, 4)):
    gift_pile(px, pz, n, 0.8)
garland(-11.8, 11.8, -12.85, y=3.2)
garland(0.2, 11.8, 12.85, y=3.25)
for (x, z, rot) in ((-4.0, -4.85, 180), (4.0, -4.85, 180), (-9.0, 12.85, 0), (-1.5, 12.85, 0)):
    candy_cane((x, 2.3, z), rot)
for k, c in enumerate([RED, GREEN, GOLD, "3A86FF", RED, GREEN]):   # stockings along the hall's south wall under the bunting
    sx = -10.5 + k * 4.2 if k < 3 else 2.1 + (k - 3) * 4.2
    kit.tube("Wall Stocking", [U(sx, 2.0, -4.85), U(sx, 1.76, -4.83), U(sx, 1.62, -4.83), U(sx + 0.1, 1.54, -4.83)], [0.07, 0.075, 0.075, 0.06], mat(c, tex="Felt"), parent=G("Decor"))
    ring("Stocking Cuff", 0.07, 0.03, U(sx, 2.0, -4.85), mat(CREAM), parent=G("Decor"))

# ============================================================================ scavenging pickup spots (empties, Game Dev spawns parts here)
MATS = [(-11.2, 0.4, 4.3), (11.2, 0.4, 1.4), (0.0, 0.4, -4.4),            # hall corners and by the lounge door
        (11.4, 0.4, 7.5), (0.6, 0.4, 12.2), (5.0, 0.4, 9.2),              # belt room
        (-11.7, 2.6, 9.6), (-9.0, 0.4, 6.0), (-2.6, 0.4, 6.2),            # repair: on the tool shelf, by the boiler, by the returns bin
        (-5.0, 0.4, -6.0), (-6.7, 0.8, -7.2), (9.9, 0.4, -10.0)]          # lounge: by the hearth, on the coffee table, under the tree
for k, at in enumerate(MATS):   # NightFlow finds MAT_01..MAT_12 by name: keep these
    empty(f"MAT_{k + 1:02d}", U(*at), G("Markers"))

# ============================================================================ walls + outside
W = "Walls"
wall("Hall North", -12, 12, "x", 5.0, inward=-1, doors=[(-5.0, 2.2, 2.6), (5.0, 2.2, 2.6)])
wall("Lounge North", -12, 12, "x", -5.0, inward=1, doors=[(0.0, 3.0, 2.8)])
wall("North Outer", -12, 12, "x", 13.13, inward=-1)
wall("South Outer", -12, 12, "x", -13.13, inward=1, windows=[(0.0, 1.4, 0.9, 2.1), (-6.5, 0.8, 1.0, 2.15), (5.0, 0.8, 1.0, 2.15)])
wall("Divider", 5, 13, "z", 0.0, doors=[(7.0, 2.2, 2.6)])
wall("West Outer", -13, 13, "z", -12.13, inward=1, windows=[(0.0, 0.8, 1.0, 2.15)])
wall("East Outer", -13, 13, "z", 12.13, inward=-1, windows=[(0.0, 0.8, 1.0, 2.15)])
out = G("Outside")
for side, (cx, cz, w_, d_, ax) in {"South": (0, -19.0, 34, 0.1, "x"), "West": (-18.0, 0, 0.1, 30, "z"), "East": (18.0, 0, 0.1, 30, "z")}.items():
    box(f"Sky {side}", US(w_, 8, d_), U(cx, 3.0, cz), mat(NAVY, glow=0.6), r=0, parent=out)
for k, (mx, mz, rot) in enumerate([(3.0, -18.8, (90, 0, 0)), (-17.8, 2.0, (0, 90, 0))]):
    cyl("Moon", 0.6, 0.05, U(mx, 4.2, mz), mat(MOON, glow=4.0), rot=rot, verts=40, r=0.01, parent=out)
box("Snow Ground S", US(34, 0.3, 6), U(0, 0.2, -16.0), mat(SNOW), r=0, parent=out)
box("Snow Ground W", US(6, 0.3, 30), U(-15.2, 0.2, 0), mat(SNOW), r=0, parent=out)
box("Snow Ground E", US(6, 0.3, 30), U(15.2, 0.2, 0), mat(SNOW), r=0, parent=out)
def pine(px, pz, hgt):
    for k in range(3):
        cyl("Pine", hgt * (0.42 - k * 0.11), hgt * 0.45, U(px, 0.4 + k * hgt * 0.28, pz), mat(PINE), r2=0.0, verts=12, r=0, parent=out)
        cyl("Pine Snow", hgt * (0.3 - k * 0.09), hgt * 0.14, U(px, 0.4 + k * hgt * 0.28 + hgt * 0.17, pz), mat(SNOW), r2=0.0, verts=12, r=0, parent=out)
for i in range(22):
    pine(-13 + i * 1.25 + random.uniform(-0.3, 0.3), random.uniform(-17.5, -15.0), random.uniform(1.0, 1.9))
for i in range(10):
    pine(random.uniform(-17.0, -14.5), -4 + i * 0.9, random.uniform(1.0, 1.8))
    pine(random.uniform(14.5, 17.0), -4 + i * 0.9, random.uniform(1.0, 1.8))
mark("MARK_SnowSouth", (0, 3.8, -13.6), 180)
mark("MARK_SnowWest", (-12.6, 3.8, 0), -90)
mark("MARK_SnowEast", (12.6, 3.8, 0), 90)

# ============================================================================ finish
kit.apply_all()
for c in cutters:
    bpy.data.objects.remove(c, do_unlink=True)
for name, g in groups.items():
    if name not in ("Colliders", "Markers", "Lights"):
        join_by_material(g, name)
print("WORKSHOP_TRIS", tris(root))
export_fbx(os.path.join(OUT, "Env_Workshop.fbx"), root)
