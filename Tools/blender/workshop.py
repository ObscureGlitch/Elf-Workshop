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


def light(hexc, intensity, rng, at, flicker=False, shadow=False):
    empty(f"LIGHT_{hexc}_{intensity}_{rng}" + ("_F" if flicker else "") + ("_S" if shadow else ""), U(*at), G("Lights"))


WOOD = [mat(FLOOR, tex="Wood"), mat(WOOD_MID, tex="Wood"), mat("6E4429", tex="Wood")]
PLASTER, WAINS, TRIM = mat(WALLS, tex="Plaster"), mat(WOOD_MID, tex="Wood"), mat(WOOD_DARK, tex="Wood")
STONES = [mat(STONE, tex="Stone"), mat(STONE_DARK, tex="Stone"), mat("BFAE95", tex="Stone")]
TOP = mat(WOOD_LIGHT, tex="Wood")
IRON = mat(SHADOW)
PCOL = ["E8B23A", "C8423F", "EBCB9F", "5868C0"]   # Palette.Players: gold, red, cream, blue
PAPER = bpy.data.materials.new("M_GiftPaper")      # Unity maps this name onto the existing striped paper material


# ============================================================================ shell
HUB = os.environ.get("ELF_JAM_LOUNGE") != "1"
KIT = os.environ.get("ELF_JAM_STATIONS") != "1"   # 2026-11-30: benches, hatches, belt frames, kitchen island/ovens come from the Modeler kit (Imports places them); ELF_JAM_STATIONS=1 = the jam boxes   # 2026-11-30: the hub (Env_Hub, Level design) replaces the jam lounge; ELF_JAM_LOUNGE=1 rebuilds it
MERGE_FLOORS = os.environ.get("ELF_PLANK_MESH") != "1"   # v2: one slab per room with the 17 cm plank texture (ART_DIRECTION v2 §3); ELF_PLANK_MESH=1 for the jam planks   # WebGL fallback: one textured slab per room instead of ~250 planks


def floor(name, x0, x1, z0, z1, shades=WOOD, plank=0.36):
    g = G(name)
    if MERGE_FLOORS:
        box("Floor Slab", US(x1 - x0, 0.05, z1 - z0), U((x0 + x1) / 2, -0.025, (z0 + z1) / 2), mat("9A6844", tex="Planks"), r=0, parent=g)   # v2: warmer, lighter honey wood so the floor stays wood under the cool moon fill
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
    if MERGE_FLOORS:   # v2: square 33 cm tiles with light grout, no rotation jitter
        box("Floor Slab", US(x1 - x0, 0.05, z1 - z0), U((x0 + x1) / 2, -0.025, (z0 + z1) / 2), mat("E2CCA4", tex="Tiles"), r=0, parent=g)   # v2.1: warm cream tile (CDBBA2 went grey under the moon fill)
        col(name, ((x0 + x1) / 2, -0.25, (z0 + z1) / 2), (x1 - x0, 0.5, z1 - z0))
        return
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


CEILINGS = os.environ.get("ELF_CEILINGS") == "1"   # v2: ceilings are owned by Level design's LVL_Grand (7.2 m / 3.6 m); ELF_CEILINGS=1 restores the jam ones


def ceiling(name, x0, x1, z0, z1):
    if not CEILINGS:
        return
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


LANTERNS = []


def lantern(x, z, y=2.55, power=1.1):
    """A hero lantern: its own root "Lantern N" with the pivot at the cord's top (VFX DecorWobble swings it), parts and
    its warm light as children (the light pool swings with it). Not batched-static in Unity (Imports skips it)."""
    top = H - 0.3
    lan = empty(f"Lantern {len(LANTERNS) + 1}", U(x, top, z), root)
    LANTERNS.append(lan)
    L = lambda dy: U(0, dy - top, 0)
    chain = top - (y + 0.25)
    cyl("Chain", 0.012, chain, L((top + y + 0.25) / 2), IRON, verts=6, r=0, parent=lan)
    cyl("Cap", 0.16, 0.12, L(y + 0.25), IRON, r2=0.05, verts=8, r=0.01, parent=lan)
    box("Glass", US(0.22, 0.3, 0.22), L(y + 0.05), mat(LANTERN, glow=8.0), r=0.02, parent=lan)
    for sx in (-1, 1):
        for sz in (-1, 1):
            box("Bar", US(0.03, 0.34, 0.03), U(sx * 0.11, y + 0.05 - top, sz * 0.11), IRON, r=0.008, segs=1, parent=lan)
    box("Base", US(0.27, 0.05, 0.27), L(y - 0.13), IRON, r=0.015, parent=lan)
    empty(f"LIGHT_FFC27A_{round(power * 2.0, 2)}_5", L(y - 0.1), lan)   # v2: a real warm pool, tight range


def bunting(x0, x1, z, y=3.1, sag=0.35):
    g = G("Decor")
    n = int(abs(x1 - x0) / 0.34)
    cols = [RED, WALLS, GREEN]   # v2: 3 hues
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
    if not KIT: box("Bench Top", US(2.6, 0.08, 1.6), U(bx, 0.56, 0), TOP, r=0.03, parent=g)   # 1.6 deep: room for 0.5 m paper flaps
    for lx in (-1.15, 1.15):
        for lz in (-0.7, 0.7):
            if not KIT: box("Bench Leg", US(0.12, 0.52, 0.12), U(bx + lx, 0.26, lz), mat(WOOD_MID, tex="Wood"), r=0.03, parent=g)
    if not KIT: box("Bench Shelf", US(2.4, 0.05, 1.4), U(bx, 0.14, 0), mat(WOOD_MID, tex="Wood"), r=0.015, parent=g)
    if not KIT: box("Runner", US(2.6, 0.012, 0.16), U(bx, 0.606, -0.72), mat(PCOL[i], tex="Felt"), r=0.004, parent=g)      # player colour strip
    box("Crate", US(0.6, 0.26, 0.5), U(bx + 0.6, 0.3, 0), mat(PCOL[i]), r=0.04, parent=g)
    col(f"Bench {n}", (bx, 0.3, 0), (2.7, 0.6, 1.7))   # top exactly at 0.6, a little bigger than the top
    # paper roll stand (right end) and tape stand
    if not KIT: cyl("Roll Stand", 0.03, 0.5, U(bx + 1.05, 0.85, 0.35), IRON, verts=10, r=0, parent=g)
    if not KIT: roll = cyl("Paper Roll", 0.09, 0.55, U(bx + 1.05, 0.85, 0.35), PAPER, rot=(0, 90, 0), verts=24, r=0.012, parent=g)
    if not KIT: box("Tape Stand", US(0.22, 0.12, 0.14), U(bx + 1.05, 0.66, -0.35), mat(RED), r=0.03, parent=g)
    if not KIT: cyl("Tape On Stand", 0.06, 0.05, U(bx + 1.05, 0.76, -0.35), mat("F3E9C8"), rot=(0, 90, 0), verts=20, r=0.01, parent=g)
    # wall hatch + this station's incoming belt from the north wall down to the bench's back-left
    hx = bx - 0.8
    if not KIT: box("Hatch", US(0.95, 0.75, 0.2), U(hx, 1.05, 4.85), mat("3A4256"), r=0.06, parent=g)
    if not KIT: box("Hatch Flaps", US(0.7, 0.5, 0.05), U(hx, 1.05, 4.74), mat(WALLS), r=0.02, parent=g)
    if not KIT: box("Hatch Number", US(0.36, 0.36, 0.04), U(hx, 1.65, 4.73), mat(PCOL[i]), r=0.08, parent=g)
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
    if not KIT: box("Hatch Frame", US(1.1, 1.05, 0.3), U(lx, 0.95, 12.78), TRIM, r=0.06, parent=hs)
    if not KIT: box("Hatch Glow", US(0.85, 0.75, 0.05), U(lx, 0.92, 12.9), mat(FLAME, glow=3.5), r=0.03, parent=hs)
    for k in range(4):
        if not KIT: box("Hatch Flap", US(0.2, 0.68, 0.03), U(lx - 0.3 + k * 0.2, 0.96, 12.62), mat(WALLS), rot=(random.uniform(-3, 3), 0, 0), r=0.02, parent=hs)
    if not KIT: box("Plaque", US(0.62, 0.34, 0.05), U(lx, 1.75, 12.83), mat(CREAM), r=0.06, parent=hs)
    if not KIT: cyl("Plaque Hat", 0.1, 0.2, U(lx - 0.02, 1.79, 12.79), mat(RED), r2=0.02, rot=(0, 0, -15), verts=16, r=0.01, parent=hs)
    if not KIT: box("Plaque Hat Brim", US(0.26, 0.05, 0.03), U(lx, 1.68, 12.79), mat(WHITE_FUR), r=0.02, parent=hs)
    if not KIT: ball("Plaque Hat Pom", 0.035, U(lx + 0.07, 1.89, 12.79), mat(WHITE_FUR), parent=hs)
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

def _jam_lounge():
    global FX, FZ, CT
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
    light(FIRE, 3.0, 7, (FX, 0.7, FZ - 1.2), flicker=True, shadow=True)   # v2: shadowed practical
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
    gift_pile(-9.6, -12.3, 5)   # clear of the kitchen door
    candy_cane((3.0, 0, -12.6), 210)
    mark("MARK_Cane5", (3.0, 0.15, -12.6))
    mark("MARK_Podium", (0, 0, -8.6), 0)





if not HUB:
    _jam_lounge()


# ============================================================================ Christmas density pass (emissive, WebGL-cheap)
BULBS = [mat("FFE6A8", glow=6.0), mat("FFE6A8", glow=6.0), mat(GOLD, glow=6.0), mat("FFE6A8", glow=6.0), mat(RED, glow=5.0)]   # v2: warm-white led, gold + red accents (3 hues)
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


for room in ((-12, 12, -5, 5), (-12, 0, 5, 13), (0, 12, 5, 13)) + (() if HUB else ((-12, 12, -13, -5),)):
    perimeter(*room)
# ceiling drapes across the hall and lounge (from wall to wall, sagging low and cosy)
# v2 declutter: the ceiling drapes are cut (one strong motif per room: the perimeter lights + the garland)
# lights round every doorway
for (dx, dz, w, h, ax) in ((-5, 5, 2.2, 2.6, "x"), (5, 5, 2.2, 2.6, "x"), (0, 7, 2.2, 2.6, "z")) + (() if HUB else ((0, -5, 3.0, 2.8, "x"),)):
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
for at in (() if HUB else ((-11.0, 2.3, -12.88), (11.0, 2.3, -12.88), (-2.6, 2.4, -12.88), (2.6, 2.4, -12.88))):
    wreath(at, "z")
for at in ((-5.0, 3.15, 4.82), (5.0, 3.15, 4.82), (5.0, 2.4, 12.82), (-6.2, 2.5, 12.82)) + (() if HUB else ((0.0, 3.15, -4.82),)):
    wreath(at, "z", 0.8)
for at in ((-11.85, 2.95, -3.0), (11.85, 2.95, -3.0), (-11.85, 2.95, 3.0), (11.85, 2.95, 3.0), (-11.85, 2.3, -9.0), (11.85, 2.3, -7.9))[:4 if HUB else 6]:   # hall ones above the decor belts (the two lounge ones go with the lounge)
    wreath(at, "x")

# ornaments hanging from the hall and lounge beams on little strings
for k in range(0):   # v2 declutter: hanging baubles cut (ceiling noise)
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
for (cx, cz, ax, r) in ((-12.0, 0.0, "z", 0.8), (12.0, 0.0, "z", 0.8)) + (() if HUB else ((0.0, -13.0, "x", 1.4), (-6.5, -13.0, "x", 0.8), (5.0, -13.0, "x", 0.8))):
    for k in range(5):
        off = random.uniform(-r * 0.7, r * 0.7)
        y = random.uniform(1.3, 2.5)
        p = (cx + off, y, cz + (0.12 if cz < 0 else 0)) if ax == "x" else (cx + (0.12 if cx < 0 else -0.12), y, cz + off)
        kit.star("Window Flake", random.uniform(0.06, 0.11), 0.03, 0.008, U(*p), mat("FFFFFF", glow=0.6), rot=(0, 0, 90 if ax == "z" else 0), parent=G("Decor"))

# warm floor lamps in the lounge: cream shades glowing, a little pool of light each
for (lx, lz) in (() if HUB else ((-10.6, -6.2), (-3.4, -10.6))):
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

def _hall_tree():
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



if not HUB:   # the hub's giant tree is the landmark now; a hall tree would block the benches' view through the arch
    _hall_tree()


# fill: more presents, garlands down the side walls, stockings, candy canes
for (px, pz, n) in ((-11.0, -1.0, 4), (3.0, 4.2, 3), (11.2, 10.5, 4), (-0.8, 10.5, 3)) + (() if HUB else ((2.0, -12.2, 4),)):   # (2.0, -12.2) sat in the old lounge = inside the hub
    gift_pile(px, pz, n, 0.8)
if not HUB:
    garland(-11.8, 11.8, -12.85, y=3.2)
garland(0.2, 11.8, 12.85, y=3.25)
for (x, z, rot) in ((-9.0, 12.85, 0), (-1.5, 12.85, 0)) + (() if HUB else ((-4.0, -4.85, 180), (4.0, -4.85, 180))):
    candy_cane((x, 2.3, z), rot)
for k, c in enumerate([RED, GREEN, GOLD, "3A86FF", RED, GREEN]):   # stockings along the hall's south wall under the bunting
    sx = -10.5 + k * 4.2 if k < 3 else 2.1 + (k - 3) * 4.2
    if HUB and abs(sx) < 6.2:
        continue   # inside the 12 m arch to the hub
    kit.tube("Wall Stocking", [U(sx, 2.0, -4.85), U(sx, 1.76, -4.83), U(sx, 1.62, -4.83), U(sx + 0.1, 1.54, -4.83)], [0.07, 0.075, 0.075, 0.06], mat(c, tex="Felt"), parent=G("Decor"))
    ring("Stocking Cuff", 0.07, 0.03, U(sx, 2.0, -4.85), mat(CREAM), parent=G("Decor"))

# ============================================================================ DECORATION PASS 2 (user: "More decorations first", 17:20)
# Low-poly set dressing at eye height: gift rows along wall bases, wall art, small trees per room, toys, cocoa station,
# zig-zag ceiling lights, snow drifts at doorways. Everything joins per room group (few draw calls), r=0/segs=1 boxes.
GIFT_C = [(RED, GOLD), (GREEN, RED), (GOLD, RED), ("3A86FF", WALLS), (WALLS, RED), ("8E5CC7", GOLD), (RED, WALLS), ("3CB05A", GOLD)]


def cheap_gift(at, s, grp):
    c, rb = random.choice(GIFT_C)
    w, h, d = s * random.uniform(0.85, 1.15), s * random.uniform(0.7, 1.1), s * random.uniform(0.85, 1.1)
    yaw = random.uniform(-20, 20)
    x, y, z = at
    box("Gift Box", US(w, h, d), U(x, y + h / 2, z), mat(c), rot=(0, 0, yaw), r=0.015, segs=1, parent=G(grp))
    box("Gift Ribbon", US(w + 0.01, h + 0.01, 0.05), U(x, y + h / 2, z), mat(rb), rot=(0, 0, yaw), r=0, parent=G(grp))
    box("Gift Ribbon", US(0.05, h + 0.01, d + 0.01), U(x, y + h / 2, z), mat(rb), rot=(0, 0, yaw), r=0, parent=G(grp))
    ball("Gift Bow", 0.045 + s * 0.08, U(x, y + h + 0.02, z), mat(rb), scale=(1.4, 1, 0.5), seg=6, parent=G(grp))
    return h


def gift_row(a0, a1, at, axis, grp, depth=0.45):
    """v2: ONE clustered pile per wall span (odd count, mixed sizes, a big one at the back, some tipped), never an even row.
    The pile sits at a random point of the span; the rest of the wall stays empty on purpose (negative space)."""
    span = a1 - a0
    n = 3 if span < 2.5 else 5
    c = a0 + span * random.uniform(0.35, 0.65)
    p0 = (c, at) if axis == "x" else (at, c)
    out = 1 if (at > 0) else -1   # push the big box toward the wall
    for i in range(n):
        big = i == 0
        s = random.uniform(0.38, 0.48) if big else random.uniform(0.18, 0.32)
        da = random.uniform(-0.45, 0.45) if not big else 0.0
        dp = (0.08 * out if big else random.uniform(-0.15, 0.2) * -out)
        p = (p0[0] + (da if axis == "x" else dp), p0[1] + (dp if axis == "x" else da))
        h = cheap_gift((p[0], 0, p[1]), s, grp)
        if big and n == 5:
            cheap_gift((p[0] + 0.03, h, p[1] - 0.02), s * 0.55, grp)
    col("Gift Pile", (p0[0], 0.3, p0[1]), (1.1, 0.6, 1.0))


def picture(at, facing, grp, kind=None):
    """Framed cozy picture or Nice List poster on a wall. facing: 'n'/'s'/'e'/'w' = direction it faces (into the room)."""
    x, y, z = at
    kind = kind or random.choice(["tree", "star", "list", "moon"])
    t = 0.04
    def sz(w, h, d):
        return US(w, h, d) if facing in "ns" else US(d, h, w)
    def off(k):
        n = {"n": (0, 0, 1), "s": (0, 0, -1), "e": (1, 0, 0), "w": (-1, 0, 0)}[facing]
        return U(x + n[0] * k, y, z + n[2] * k)
    def off2(k, dy, side=0.0):
        n = {"n": (0, 0, 1), "s": (0, 0, -1), "e": (1, 0, 0), "w": (-1, 0, 0)}[facing]
        sx, sz_ = (1, 0) if facing in "ns" else (0, 1)
        return U(x + n[0] * k + sx * side, y + dy, z + n[2] * k + sz_ * side)
    if kind == "list":   # Nice List poster: cream paper, red header, lines, gold seal
        box("Poster", sz(0.5, 0.7, 0.01), off(0.005), mat(CREAM), r=0, parent=G(grp))
        box("Poster Head", sz(0.44, 0.1, 0.01), off2(0.012, 0.26), mat(RED), r=0, parent=G(grp))
        for k in range(6):
            box("Poster Line", sz(random.uniform(0.2, 0.36), 0.02, 0.01), off2(0.012, 0.12 - k * 0.07), mat(LEATHER if k % 3 else GREEN), r=0, parent=G(grp))
        cyl("Poster Seal", 0.05, 0.01, off2(0.015, -0.26, 0.14), mat(GOLD), rot=(90, 0, 0) if facing in "ns" else (0, 90, 0), verts=10, r=0, parent=G(grp))
        return
    box("Frame", sz(0.62, 0.5, t), off(t / 2), mat(WOOD_DARK), r=0.01, segs=1, parent=G(grp))
    bg = {"tree": "2C3E6B", "star": "2E7D3E", "moon": "1F2A48"}[kind]
    box("Canvas", sz(0.52, 0.4, 0.01), off(t + 0.003), mat(bg), r=0, parent=G(grp))
    if kind == "tree":
        cyl("Pic Tree", 0.13, 0.26, off2(t + 0.01, -0.02), mat(GREEN), r2=0.0, rot=(0, 0, 0), verts=3, r=0, parent=G(grp))
        box("Pic Snow", sz(0.52, 0.07, 0.01), off2(t + 0.008, -0.165), mat(SNOW), r=0, parent=G(grp))
    elif kind == "star":
        kit.star("Pic Star", 0.12, 0.05, 0.015, off2(t + 0.012, 0.0), mat(GOLD, glow=1.5), rot=(90, 0, 0) if facing in "ns" else (90, 0, 90), parent=G(grp))
    else:
        cyl("Pic Moon", 0.08, 0.01, off2(t + 0.01, 0.06, 0.1), mat(MOON, glow=1.5), rot=(90, 0, 0) if facing in "ns" else (0, 90, 0), verts=12, r=0, parent=G(grp))
        box("Pic Hill", sz(0.52, 0.1, 0.01), off2(t + 0.008, -0.15), mat(SNOW), r=0, parent=G(grp))


def flake(at, facing, s, grp):
    return   # v2 declutter: paper snowflakes on walls cut (confetti noise)
    kit.star("Paper Flake", s, s * 0.35, 0.01, U(*at), mat(WHITE_FUR), rot=(90, 0, 0) if facing in "ns" else (90, 0, 90), parent=G(grp))


def small_tree(x, z, h, grp):
    cyl("Small Pot", 0.2, 0.25, U(x, 0.125, z), mat(RED), r2=0.17, verts=10, r=0, parent=G(grp))
    for k in range(3):
        r_ = h * (0.32 - k * 0.08)
        cyl("Small Tier", r_, h * 0.36, U(x, 0.3 + h * 0.18 + k * h * 0.22, z), mat(GREEN), r2=0.0, verts=10, r=0, parent=G(grp))
        for j in range(6):
            a = j / 6 * math.tau + k
            ball("Small Bulb", 0.03, U(x + math.cos(a) * r_ * 0.75, 0.3 + h * 0.08 + k * h * 0.22, z + math.sin(a) * r_ * 0.75), BULBS[(j + k) % len(BULBS)], seg=6, parent=G(grp))
    kit.star("Small Star", 0.09, 0.04, 0.03, U(x, 0.3 + h * 0.86, z), mat(GOLD, glow=4.0), parent=G(grp))
    col("Small Tree", (x, h / 2, z), (h * 0.6, h, h * 0.6))
    for k in range(3):
        cheap_gift((x + math.cos(k * 2.1) * h * 0.38, 0, z + math.sin(k * 2.1) * h * 0.38), 0.22, grp)


def soldier(x, z, yaw, grp, s=1.0):
    g = empty("Toy Soldier", U(x, 0, z), G(grp))
    g.rotation_euler = Euler((0, 0, math.radians(yaw)))
    cyl("Soldier Base", 0.12 * s, 0.05 * s, (0, 0, 0.025 * s), mat(GOLD), verts=10, r=0, parent=g)
    for sx in (-1, 1):
        cyl("Soldier Leg", 0.04 * s, 0.3 * s, (sx * 0.05 * s, 0, 0.2 * s), mat("1F2A48"), verts=6, r=0, parent=g)
    box("Soldier Coat", (0.22 * s, 0.16 * s, 0.3 * s), (0, 0, 0.5 * s), mat(RED), r=0.02, segs=1, parent=g)
    box("Soldier Belt", (0.23 * s, 0.17 * s, 0.04 * s), (0, 0, 0.4 * s), mat(WALLS), r=0, parent=g)
    ball("Soldier Head", 0.08 * s, (0, 0, 0.74 * s), mat(SKIN), seg=8, parent=g)
    cyl("Soldier Hat", 0.075 * s, 0.22 * s, (0, 0, 0.92 * s), mat("1F1A1A"), verts=8, r=0, parent=g)
    box("Soldier Plume", (0.03 * s, 0.03 * s, 0.08 * s), (0, -0.06 * s, 1.05 * s), mat(GOLD), r=0, parent=g)
    col("Soldier", (x, 0.55 * s, z), (0.3 * s, 1.1 * s, 0.3 * s))


def rocking_horse(x, z, yaw, grp):
    g = empty("Rocking Horse", U(x, 0, z), G(grp))
    g.rotation_euler = Euler((0, 0, math.radians(yaw)))
    for sx in (-1, 1):
        kit.tube("Rocker", [(sx * 0.16, -0.45, 0.1), (sx * 0.16, -0.2, 0.02), (sx * 0.16, 0.2, 0.02), (sx * 0.16, 0.45, 0.1)], [0.025] * 4, mat(RED), parent=g, res=8, sides=5)
        for sy in (-1, 1):
            cyl("Horse Leg", 0.03, 0.3, (sx * 0.1, sy * 0.2, 0.18), mat(WOOD_MID), verts=6, r=0, parent=g)
    box("Horse Body", (0.24, 0.55, 0.22), (0, 0, 0.42), mat(WALLS), r=0.06, segs=1, parent=g)
    box("Horse Neck", (0.14, 0.14, 0.3), (0, 0.27, 0.6), mat(WALLS), rot=(-25, 0, 0), r=0.04, segs=1, parent=g)
    box("Horse Head", (0.14, 0.26, 0.13), (0, 0.38, 0.76), mat(WALLS), r=0.04, segs=1, parent=g)
    box("Horse Mane", (0.05, 0.12, 0.3), (0, 0.2, 0.66), mat(RED), rot=(-25, 0, 0), r=0.02, segs=1, parent=g)
    box("Horse Saddle", (0.26, 0.2, 0.05), (0, 0, 0.55), mat(GOLD), r=0.02, segs=1, parent=g)
    col("Rocking Horse", (x, 0.4, z), (0.6, 0.8, 0.6))


def teddy(at, s, grp, c=CARAMEL):
    x, y, z = at
    ball("Teddy Body", 0.16 * s, U(x, y + 0.16 * s, z), mat(c), scale=(1, 0.9, 1.1), seg=8, parent=G(grp))
    ball("Teddy Head", 0.12 * s, U(x, y + 0.4 * s, z), mat(c), seg=8, parent=G(grp))
    for sx in (-1, 1):
        ball("Teddy Ear", 0.045 * s, U(x + sx * 0.09 * s, y + 0.5 * s, z), mat(c), seg=6, parent=G(grp))
        ball("Teddy Paw", 0.06 * s, U(x + sx * 0.15 * s, y + 0.18 * s, z - 0.06 * s), mat(c), seg=6, parent=G(grp))
    ball("Teddy Bow", 0.05 * s, U(x, y + 0.3 * s, z - 0.1 * s), mat(RED), scale=(1.6, 0.6, 0.8), seg=6, parent=G(grp))


def drift(x, z, s=1.0):
    ball("Snow Drift", 0.35 * s, U(x, 0.0, z), mat(SNOW), scale=(1.2, 1.0, 0.28), seg=8, parent=G("Decor Snow"))


random.seed(2025)
# --- hall: gift rows along every wall base (gaps for doors, hatches, TV, MATs, tree 2)
for a0, a1 in ((-10.2, -8.9), (-7.7, -6.3), (-2.75, -1.25), (7.3, 9.6)):
    gift_row(a0, a1, 4.6, "x", "Decor Hall")
for a0, a1 in ((-10.2, -6.6), (6.6, 10.2)) + (() if HUB else ((-5.6, -2.4), (2.4, 5.6))):   # the 12 m arch to the hub is x -6..6
    gift_row(a0, a1, -4.6, "x", "Decor Hall")
for a0, a1 in ((-0.6, 3.6),):   # gap at z -2.5: living-room door
    gift_row(a0, a1, -11.6, "z", "Decor Hall")
for a0, a1 in ((-3.3, 0.5), (2.3, 2.7)):
    gift_row(a0, a1, 11.6, "z", "Decor Hall")
for x in (-8.4, 8.4) + (() if HUB else (-4.2, 4.2)):
    picture((x, 1.55, -4.875), "n", "Decor Hall")
for x in (-10.4, -2.2, 8.7):
    picture((x, 1.75, 4.875), "s", "Decor Hall", "list")
for z in (-2.5, 2.5):
    if z > 0:
        picture((-11.875, 1.35, z), "e", "Decor Hall")
    picture((11.875, 1.35, z), "w", "Decor Hall")
for k in range(14):   # paper snowflakes high on the hall's south and north walls
    x = -11 + k * 1.7 + random.uniform(-0.3, 0.3)
    flake((x, random.uniform(2.3, 2.7), -4.86), "n", random.uniform(0.08, 0.13), "Decor Hall")
# zig-zag fairy lights across the hall ceiling
# v2 declutter: the zig-zag ceiling lights are cut
soldier(-5.5 if HUB else -1.9, -4.4, 0, "Decor Hall")   # guards at the arch jambs (off the bench -> tree sightline)
soldier(5.5 if HUB else 1.9, -4.4, 0, "Decor Hall")
# --- belt room
gift_row(11.1, 11.9, 11.6, "z", "Decor Belt")
gift_row(8.3, 11.2, 0.4, "z", "Decor Belt")   # >= 0.7 m clear of MAT_05
small_tree(11.1, 9.15, 1.5, "Decor Belt")
for x in (2.0, 9.6):
    picture((x, 1.7, 5.125), "n", "Decor Belt")
picture((0.125, 1.6, 10.0), "e", "Decor Belt", "list")
for k in range(8):
    flake((0.13, random.uniform(2.2, 2.8), 8.4 + k * 0.55), "e", random.uniform(0.07, 0.11), "Decor Belt")
garland(0.4, 10.8, 5.3, y=2.75)
# --- repair corner
gift_row(-8.0, -6.3, 5.5, "x", "Decor Repair")
gift_row(11.8, 12.6, -11.55, "z", "Decor Repair")
small_tree(-0.85, 12.2, 1.4, "Decor Repair")
picture((-8.0, 1.7, 5.125), "n", "Decor Repair")
picture((-3.3, 1.7, 5.125), "n", "Decor Repair", "list")
picture((-11.875, 1.6, 12.2), "e", "Decor Repair")
for x in (-8.75, -6.25, -3.75):
    flake((x, 2.0, 12.86), "s", 0.12, "Decor Repair")
    flake((x + 0.25, 2.35, 12.86), "s", 0.08, "Decor Repair")
garland(-11.6, -0.4, 5.3, y=2.85)
soldier(-11.4, 5.6, 45, "Decor Repair", 0.8)
def _jam_lounge_decor():
    global FX, FZ, CT
    # --- lounge
    gift_row(-5.0, -2.0, -12.55, "x", "Decor Lounge")
    gift_row(6.2, 7.2, -12.55, "x", "Decor Lounge")
    gift_row(-12.6, -11.5, 11.55, "z", "Decor Lounge")
    for x in (-9.0, 6.6):
        picture((x, 1.5, -12.875), "n", "Decor Lounge")
    picture((-10.5, 1.7, -5.125), "s", "Decor Lounge")
    picture((8.5, 1.7, -5.125), "s", "Decor Lounge", "list")
    picture((11.875, 1.6, -7.0), "w", "Decor Lounge")
    picture((-11.875, 1.6, -6.6), "e", "Decor Lounge")
    rocking_horse(6.2, -7.2, 30, "Decor Lounge")
    for k, (tx, tz) in enumerate(((10.9, -6.0), (11.2, -6.4), (10.7, -6.5))):
        teddy((tx, 0, tz), 1.0 + 0.2 * (k == 0), "Decor Lounge", [CARAMEL, "B5835A", WALLS][k])
    teddy((11.0, 0.32, -6.25), 0.7, "Decor Lounge", "B5835A")
    col("Teddies", (11.0, 0.3, -6.3), (0.9, 0.6, 0.8))
    for k, (sx, sz_) in enumerate(((11.5, -7.5), (11.5, -8.1), (11.5, -8.7))):
        soldier(sx, sz_, -90, "Decor Lounge", 0.7)
    soldier(-1.9, -5.6, 180, "Decor Lounge")
    soldier(1.9, -5.6, 180, "Decor Lounge")
    # cocoa station against the lounge's north wall
    CX, CZ = 4.6, -5.55
    box("Cocoa Table", US(1.4, 0.06, 0.6), U(CX, 0.78, CZ), TOP, r=0.02, segs=1, parent=G("Decor Lounge"))
    for lx in (-0.62, 0.62):
        box("Cocoa Leg", US(0.06, 0.75, 0.06), U(CX + lx, 0.375, CZ), mat(WOOD_MID), r=0, parent=G("Decor Lounge"))
    box("Cocoa Cloth", US(1.44, 0.02, 0.3), U(CX, 0.82, CZ), mat(RED, tex="Felt"), r=0, parent=G("Decor Lounge"))
    cyl("Cocoa Pot", 0.13, 0.26, U(CX - 0.4, 0.94, CZ), mat("C87533", gloss=True), r2=0.1, verts=12, r=0.01, parent=G("Decor Lounge"))
    kit.tube("Cocoa Spout", [U(CX - 0.28, 0.98, CZ), U(CX - 0.18, 1.06, CZ)], [0.025, 0.018], mat("C87533", gloss=True), parent=G("Decor Lounge"), res=6, sides=5)
    for k in range(5):
        mx = CX - 0.1 + k * 0.15
        cyl("Mug", 0.045, 0.1, U(mx, 0.86, CZ + (0.1 if k % 2 else -0.08)), mat([RED, GREEN, WALLS, GOLD, "3A86FF"][k]), verts=10, r=0, parent=G("Decor Lounge"))
        ball("Marshmallow", 0.02, U(mx, 0.915, CZ + (0.1 if k % 2 else -0.08)), mat(WHITE_FUR), seg=6, parent=G("Decor Lounge"))
    for sx in (-1, 1):
        cyl("Candle", 0.03, 0.16, U(CX + sx * 0.6, 0.89, CZ - 0.15), mat(CREAM), verts=8, r=0, parent=G("Decor Lounge"))
        ball("Flame", 0.022, U(CX + sx * 0.6, 1.0, CZ - 0.15), mat(FLAME, glow=8.0), scale=(1, 1, 1.6), seg=6, parent=G("Decor Lounge"))
    box("Cocoa Sign", US(0.7, 0.24, 0.03), U(CX, 1.55, -5.15), mat(CREAM), r=0.02, segs=1, parent=G("Decor Lounge"))
    box("Cocoa Sign Mug", US(0.12, 0.12, 0.01), U(CX - 0.2, 1.55, -5.17), mat(CARAMEL), r=0, parent=G("Decor Lounge"))
    col("Cocoa Table", (CX, 0.45, CZ), (1.5, 0.9, 0.7))
    for sx in (-1, 1):   # candles on the coffee table too
        cyl("Candle", 0.03, 0.14, U(FX + 0.5, 0.53, CT + sx * 0.18), mat(CREAM), verts=8, r=0, parent=G("Decor Lounge"))
        ball("Flame", 0.02, U(FX + 0.5, 0.62, CT + sx * 0.18), mat(FLAME, glow=8.0), scale=(1, 1, 1.6), seg=6, parent=G("Decor Lounge"))
    # snow drifts tracked in at every doorway (flat, no collider)
    for (dx, dz) in ((-5, 5), (5, 5), (0, -5)):
        for side in (-1, 1):
            for zs in (-0.45, 0.45):
                drift(dx + side * 1.0, dz + zs, random.uniform(0.6, 0.9))
    for side in (-1, 1):
        for xs in (-0.45, 0.45):
            drift(xs, 7.0 + side * 1.0, random.uniform(0.6, 0.9))



if not HUB:
    _jam_lounge_decor()


# ============================================================================ NEW WING (user: "Add 3 rooms now", 17:35)
# Ground floor, outside the old west/east walls: LIVING ROOM x -20..-12 z -5..5 (door from the hall at z -2.5, under the
# decor belt, so 1.95 m high), KITCHEN x -20..-12 z -13..-5 (door from the lounge at z -11.8, and from the living room),
# POSTAL OFFICE x 12..20 z -13..-5 (door from the lounge at z -10.3). Doors are 1.8 m wide. Low-poly, one group per room.
random.seed(31)
WX0, WX1 = -20.13, -12.13
floor("Living Floor", -20, -12.13, -5, 5)
ceiling("Living", -20, -12.13, -5, 5)
stone_floor("Kitchen Floor", -20, -12.13, -13, -5)
ceiling("Kitchen", -20, -12.13, -13, -5)
floor("Postal Floor", 12.13, 20, -13, -5, shades=[mat("6E4429", tex="Wood"), mat(WOOD_MID, tex="Wood")])
ceiling("Postal", 12.13, 20, -13, -5)
wall("Living North", -20.13, -12.0, "x", 5.0, inward=-1)
wall("Kitchen North", -20.13, -12.0, "x", -5.0, inward=1, doors=[(-16.0, 1.8, 2.6)])
wall("Kitchen South", -20.13, -12.0, "x", -13.13, inward=1)
wall("Wing West", -13.13, 5.13, "z", -20.13, inward=1, windows=[(-2.5, 0.8, 1.0, 2.15), (-9.0, 0.8, 1.0, 2.15)])
wall("Postal North", 12.0, 20.13, "x", -5.0, inward=-1)
wall("Postal South", 12.0, 20.13, "x", -13.13, inward=1)
wall("Postal East", -13.13, -4.87, "z", 20.13, inward=-1, windows=[(-9.0, 0.8, 1.0, 2.15)])
for room in ((-20, -12.13, -5, 5), (-20, -12.13, -13, -5), (12.13, 20, -13, -5)):
    perimeter(*room)
# base slab under each new room, reaching under the walls and doorways: no sky showing through tile/plank gaps
for (x0, x1, z0, z1) in ((-20.3, -11.9, -5.1, 5.2), (-20.3, -11.9, -13.3, -4.9), (11.9, 20.3, -13.3, -4.8)):
    box("Floor Base", US(x1 - x0, 0.05, z1 - z0), U((x0 + x1) / 2, -0.03, (z0 + z1) / 2), mat(WOOD_DARK), r=0, parent=G("Wing Floor"))
    col("Wing Floor", ((x0 + x1) / 2, -0.25, (z0 + z1) / 2), (x1 - x0, 0.5, z1 - z0))


def lamp_light(x, z, power=1.0):
    lantern(x, z, power=power)


# ---------------------------------------------------------------- LIVING ROOM
LV = "Room Living"
lamp_light(-16.0, -1.5, 1.1)
rug(-16.8, 1.0, 3.8, 3.2, "C8423F")
FTX, FTZ = -16.8, 1.0    # family tree, toy train track around it
cyl("Tree Pot", 0.3, 0.32, U(FTX, 0.16, FTZ), mat(GOLD), r2=0.25, verts=12, r=0, parent=G(LV))
for k in range(4):
    r_ = 0.95 - k * 0.2
    cyl("Tree Tier", r_, 0.7, U(FTX, 0.62 + k * 0.45, FTZ), mat(GREEN), r2=r_ * 0.2, verts=14, r=0, parent=G(LV))
    for j in range(9):
        a = j / 9 * math.tau + k
        ball("Tree Bulb", 0.045, U(FTX + math.cos(a) * r_ * 0.8, 0.4 + k * 0.45, FTZ + math.sin(a) * r_ * 0.8), BULBS[(j + k) % len(BULBS)], seg=6, parent=G(LV))
    for j in range(4):
        a = j / 4 * math.tau + k * 0.8
        ball("Tree Bauble", 0.07, U(FTX + math.cos(a) * r_ * 0.7, 0.5 + k * 0.45, FTZ + math.sin(a) * r_ * 0.7), mat([RED, GOLD, "3A86FF", WALLS][j], gloss=True), seg=8, parent=G(LV))
kit.star("Tree Star", 0.2, 0.09, 0.06, U(FTX, 2.55, FTZ), mat(GOLD, glow=5.0), parent=G(LV))
light("FFC060", 1.2, 5, (FTX + 0.9, 1.4, FTZ - 0.9))
for k in range(6):
    a = k / 6 * math.tau + 0.3
    cheap_gift((FTX + math.cos(a) * 0.8, 0, FTZ + math.sin(a) * 0.8), random.uniform(0.22, 0.32), LV)
ring("Train Track", 1.45, 0.03, U(FTX, 0.03, FTZ), mat(SHADOW), seg=28, parent=G(LV))
ring("Train Track", 1.6, 0.03, U(FTX, 0.03, FTZ), mat(SHADOW), seg=28, parent=G(LV))
for k in range(4):   # engine + 3 wagons on the track
    a = 0.9 + k * 0.42
    tx, tz = FTX + math.cos(a) * 1.52, FTZ + math.sin(a) * 1.52
    g = empty("Train Car", U(tx, 0.06, tz), G(LV))
    g.rotation_euler = Euler((0, 0, -a))
    box("Car Body", (0.2, 0.36, 0.16), (0, 0, 0.1), mat([RED, GREEN, "3A86FF", GOLD][k]), r=0.02, segs=1, parent=g)
    for sy in (-0.1, 0.1):
        for sx in (-0.11, 0.11):
            cyl("Wheel", 0.04, 0.03, (sx, sy, 0.02), mat("1F1A1A"), rot=(0, 90, 0), verts=8, r=0, parent=g)
    if k == 0:
        cyl("Chimney", 0.04, 0.12, (0, 0.1, 0.24), mat("1F1A1A"), verts=8, r=0, parent=g)
        box("Cab", (0.2, 0.14, 0.12), (0, -0.1, 0.24), mat(RED), r=0.02, segs=1, parent=g)
col("Family Tree", (FTX, 0.9, FTZ), (3.4, 1.8, 3.4))
# sofa against the north wall, armchair, coffee table
SOF = mat("2E6A8E", tex="Felt")
box("Sofa Seat", US(2.4, 0.38, 0.85), U(-16.6, 0.3, 4.3), SOF, r=0.1, segs=1, parent=G(LV))
box("Sofa Back", US(2.4, 0.7, 0.26), U(-16.6, 0.68, 4.72), SOF, r=0.1, segs=1, parent=G(LV))
for sx in (-1, 1):
    box("Sofa Arm", US(0.28, 0.5, 0.85), U(-16.6 + sx * 1.2, 0.45, 4.3), SOF, r=0.08, segs=1, parent=G(LV))
    box("Cushion", US(0.45, 0.4, 0.12), U(-16.6 + sx * 0.6, 0.66, 4.5), mat(RED if sx < 0 else GOLD, tex="Felt"), rot=(12, 0, 0), r=0.05, segs=1, parent=G(LV))
col("Living Sofa", (-16.6, 0.45, 4.4), (2.7, 0.9, 1.0))
ach = empty("Armchair", U(-13.3, 0, 3.6), G(LV))
ach.rotation_euler = Euler((0, 0, math.radians(-120)))
box("Seat", (0.85, 0.8, 0.36), (0, 0, 0.3), mat(GREEN, tex="Felt"), r=0.1, segs=1, parent=ach)
box("Back", (0.85, 0.24, 0.7), (0, -0.34, 0.7), mat(GREEN, tex="Felt"), r=0.1, segs=1, parent=ach)
for t in (-1, 1):
    box("Arm", (0.2, 0.8, 0.45), (t * 0.42, 0, 0.45), mat(GREEN, tex="Felt"), r=0.08, segs=1, parent=ach)
col("Living Armchair", (-13.3, 0.45, 3.6), (1.0, 0.9, 1.0))
# simple fireplace on the west wall (z 2.5) with stockings and a garland
LFX = -19.85
box("Hearth", US(0.9, 0.12, 2.4), U(LFX + 0.45, 0.06, 2.5), mat(STONE_DARK, tex="Stone"), r=0.03, segs=1, parent=G(LV))
box("Fire Surround", US(0.5, 1.3, 2.0), U(LFX + 0.1, 0.65, 2.5), mat(STONE, tex="Stone"), r=0.03, segs=1, parent=G(LV))
box("Firebox", US(0.05, 0.7, 1.0), U(LFX + 0.37, 0.45, 2.5), mat("2A1A14"), r=0, parent=G(LV))
box("Fire Glow", US(0.04, 0.35, 0.7), U(LFX + 0.39, 0.3, 2.5), mat(FIRE, glow=6.0), r=0, parent=G(LV))
box("Mantel", US(0.45, 0.12, 2.3), U(LFX + 0.15, 1.36, 2.5), mat(WOOD_MID, tex="Wood"), r=0.03, segs=1, parent=G(LV))
light(FIRE, 2.0, 5, (LFX + 0.9, 0.6, 2.5), flicker=True, shadow=True)   # v2: shadowed practical
garland(1.5, 3.5, LFX + 0.3, y=1.55, along="z")
for k, c in enumerate((RED, GREEN, GOLD)):
    sz_ = 1.9 + k * 0.6
    kit.tube("Stocking", [U(LFX + 0.4, 1.3, sz_), U(LFX + 0.42, 1.08, sz_), U(LFX + 0.42, 0.96, sz_), U(LFX + 0.42, 0.9, sz_ + 0.1)], [0.065, 0.07, 0.07, 0.055], mat(c, tex="Felt"), parent=G(LV), res=8, sides=6)
col("Living Fireplace", (LFX + 0.3, 0.7, 2.5), (0.8, 1.4, 2.4))
wreath((-16.6, 2.3, 4.85), "z")
picture((-14.0, 1.6, 4.875), "s", LV)
picture((-19.0, 1.6, 4.875), "s", LV, "list")
gift_row(-19.8, -18.2, -4.6, "x", LV)

# ---------------------------------------------------------------- KITCHEN
KT = "Room Kitchen"
lamp_light(-16.0, -9.0, 1.1)
BRICK = mat("A8503A", tex="Stone")
for oz in (-11.2, -8.4):   # two brick ovens against the west wall
    if not KIT: box("Oven", US(1.0, 1.4, 1.5), U(-19.45, 0.7, oz), BRICK, r=0.05, segs=1, parent=G(KT))
    if not KIT: box("Oven Door", US(0.04, 0.55, 0.8), U(-18.93, 0.6, oz), mat("2A1A14"), r=0, parent=G(KT))
    if not KIT: box("Oven Glow", US(0.03, 0.3, 0.6), U(-18.91, 0.6, oz), mat(FIRE, glow=6.0), r=0, parent=G(KT))
    if not KIT: box("Oven Top", US(1.05, 0.08, 1.55), U(-19.45, 1.44, oz), mat(STONE_DARK, tex="Stone"), r=0.02, segs=1, parent=G(KT))
    if not KIT: cyl("Oven Pipe", 0.12, H - 1.48, U(-19.6, 1.48 + (H - 1.48) / 2, oz), mat(SHADOW), verts=10, r=0, parent=G(KT))
    for k in range(4):   # cookie tray cooling on top
        if not KIT: cyl("Cookie", 0.06, 0.018, U(-19.6 + (k % 2) * 0.25, 1.5, oz - 0.15 + (k // 2) * 0.3), mat(CARAMEL), verts=10, r=0, parent=G(KT))
    col("Oven", (-19.45, 0.75, oz), (1.0, 1.5, 1.5))
if not KIT: light(FIRE, 1.0, 4, (-18.4, 0.8, -9.8), flicker=True)
# counter along the south wall with cookie trays and gingerbread men
box("Counter", US(4.6, 0.9, 0.65), U(-16.3, 0.45, -12.6), mat(WOOD_MID, tex="Wood"), r=0.02, segs=1, parent=G(KT))
box("Counter Top", US(4.7, 0.05, 0.7), U(-16.3, 0.92, -12.6), mat(CREAM), r=0.01, segs=1, parent=G(KT))
col("Counter", (-16.3, 0.47, -12.6), (4.7, 0.95, 0.7))


def gingerbread(x, y, z, yaw=0):
    g = empty("Gingerbread", U(x, y, z), G(KT))
    g.rotation_euler = Euler((math.radians(90), 0, math.radians(yaw)))   # lying flat on the tray
    m = mat(CARAMEL)
    box("GB Body", (0.07, 0.02, 0.1), (0, 0, 0), m, r=0.01, segs=1, parent=g)
    cyl("GB Head", 0.04, 0.02, (0, 0, 0.08), m, rot=(90, 0, 0), verts=10, r=0, parent=g)
    for sx in (-1, 1):
        box("GB Arm", (0.05, 0.02, 0.025), (sx * 0.055, 0, 0.025), m, r=0.008, segs=1, parent=g)
        box("GB Leg", (0.028, 0.02, 0.06), (sx * 0.022, 0, -0.07), m, r=0.008, segs=1, parent=g)
    box("GB Icing", (0.012, 0.022, 0.05), (0, 0, 0.0), mat(WHITE_FUR), r=0, parent=g)


for tx in (-18.0, -16.4, -14.8):
    box("Tray", US(0.6, 0.02, 0.42), U(tx, 0.96, -12.55), mat(TIN), r=0, parent=G(KT))
    for k in range(6):
        if tx == -16.4:
            gingerbread(tx - 0.2 + (k % 3) * 0.2, 0.98, -12.65 + (k // 3) * 0.2, random.uniform(-15, 15))
        else:
            cyl("Cookie", 0.05, 0.016, U(tx - 0.2 + (k % 3) * 0.2, 0.98, -12.65 + (k // 3) * 0.2), mat(random.choice([CARAMEL, "8A5A3A", "E8C79A"])), verts=10, r=0, parent=G(KT))
# island: mixing bowl, rolling pin, gingerbread house
if not KIT: box("Island", US(2.0, 0.85, 1.0), U(-16.0, 0.425, -8.8), mat(GREEN), r=0.03, segs=1, parent=G(KT))
if not KIT: box("Island Top", US(2.1, 0.06, 1.1), U(-16.0, 0.88, -8.8), mat(WOOD_LIGHT, tex="Wood"), r=0.02, segs=1, parent=G(KT))
col("Island", (-16.0, 0.45, -8.8), (2.1, 0.92, 1.1))
cyl("Bowl", 0.2, 0.15, U(-16.65, 0.98, -8.6), mat(WALLS), r2=0.12, verts=12, r=0, parent=G(KT))
cyl("Rolling Pin", 0.035, 0.4, U(-16.5, 0.94, -9.1), mat(WOOD_LIGHT), rot=(0, 90, 20), verts=8, r=0, parent=G(KT))
GHX, GHZ = -15.7, -8.7
box("GB House", US(0.36, 0.26, 0.3), U(GHX, 1.04, GHZ), mat(CARAMEL), r=0.01, segs=1, parent=G(KT))
for s_ in (-1, 1):
    box("GB Roof", US(0.42, 0.03, 0.22), U(GHX, 1.22, GHZ + s_ * 0.08), mat(WHITE_FUR), rot=(s_ * 38, 0, 0), r=0, parent=G(KT))
box("GB Door", US(0.08, 0.12, 0.01), U(GHX, 0.97, GHZ - 0.155), mat(RED), r=0, parent=G(KT))
for k in range(5):
    ball("GB Candy", 0.018, U(GHX - 0.14 + k * 0.07, 1.12, GHZ - 0.155), mat([RED, GREEN, GOLD][k % 3]), seg=6, parent=G(KT))
# milk and cookies for Santa: little round table by the living-room door, plate, glass, note
cyl("Santa Table", 0.4, 0.05, U(-14.0, 0.7, -6.0), mat(WOOD_MID, tex="Wood"), verts=14, r=0, parent=G(KT))
cyl("Santa Table Leg", 0.05, 0.68, U(-14.0, 0.34, -6.0), mat(WOOD_DARK), verts=8, r=0, parent=G(KT))
cyl("Plate", 0.15, 0.015, U(-14.1, 0.735, -6.05), mat("F4F1EA"), verts=14, r=0, parent=G(KT))
for k in range(3):
    cyl("Cookie", 0.05, 0.016, U(-14.15 + k * 0.05, 0.75 + k * 0.014, -6.05), mat(CARAMEL), verts=10, r=0, parent=G(KT))
cyl("Milk", 0.04, 0.13, U(-13.85, 0.79, -5.95), mat("F4F1EA"), verts=10, r=0, parent=G(KT))
box("Note", US(0.14, 0.005, 0.1), U(-14.0, 0.728, -6.25), mat(CREAM), rot=(0, 0, 12), r=0, parent=G(KT))
box("Note Heart", US(0.03, 0.006, 0.03), U(-14.0, 0.731, -6.25), mat(RED), rot=(0, 0, 45), r=0, parent=G(KT))
col("Santa Table", (-14.0, 0.37, -6.0), (0.85, 0.75, 0.85))
garland(-19.8, -12.4, -5.3, y=2.75)
wreath((-16.0, 2.75, -12.9), "z", 0.8)
candy_cane((-12.4, 2.3, -6.2), -90)
small_tree(-12.7, -7.2, 1.2, KT)
picture((-13.4, 1.65, -13.0), "n", KT, "star")

# ---------------------------------------------------------------- POSTAL OFFICE
PO = "Room Postal"
lamp_light(16.0, -9.0, 1.1)
# sorting shelves (pigeonholes) along the east wall
SX = 19.8
box("Sorter Back", US(0.06, 2.2, 3.4), U(SX + 0.1, 1.1, -9.3), mat(WOOD_DARK), r=0, parent=G(PO))
for r_ in range(6):
    box("Sorter Shelf", US(0.45, 0.04, 3.4), U(SX - 0.12, 0.2 + r_ * 0.4, -9.3), mat(WOOD_MID, tex="Wood"), r=0, parent=G(PO))
for c_ in range(8):
    box("Sorter Divider", US(0.45, 2.0, 0.04), U(SX - 0.12, 1.2, -10.95 + c_ * 0.47), mat(WOOD_MID, tex="Wood"), r=0, parent=G(PO))
for r_ in range(5):
    for c_ in range(7):
        if random.random() < 0.7:
            for k in range(random.randint(1, 3)):
                box("Letter", US(0.3, 0.01, 0.22), U(SX - 0.15 - k * 0.02, 0.24 + r_ * 0.4 + k * 0.012, -10.72 + c_ * 0.47), mat(random.choice([CREAM, WALLS, "F7D9D9", "D9E8F7"])), rot=(random.uniform(-6, 6), 0, random.uniform(-10, 10)), r=0, parent=G(PO))
col("Sorter", (SX - 0.1, 1.1, -9.3), (0.5, 2.2, 3.4))
# mail slot wall on the north wall: brass slots, letters poking through, a pile underneath
for k in range(5):
    sx_ = 13.6 + k * 1.1
    box("Slot Plate", US(0.5, 0.18, 0.03), U(sx_, 1.4, -5.14), mat(GOLD, gloss=True), r=0.01, segs=1, parent=G(PO))
    box("Slot", US(0.36, 0.05, 0.01), U(sx_, 1.4, -5.16), mat("1F1A1A"), r=0, parent=G(PO))
    box("Letter In Slot", US(0.26, 0.02, 0.14), U(sx_, 1.38, -5.22), mat(CREAM), rot=(-35, 0, random.uniform(-8, 8)), r=0, parent=G(PO))
    for j in range(4):
        box("Floor Letter", US(0.24, 0.01, 0.16), U(sx_ + random.uniform(-0.3, 0.3), 0.01 + j * 0.011, -5.5 + random.uniform(-0.2, 0.15)), mat(random.choice([CREAM, WALLS, "F7D9D9"])), rot=(0, 0, random.uniform(0, 180)), r=0, parent=G(PO))
box("Mail Sign", US(1.6, 0.34, 0.03), U(15.8, 2.05, -5.14), mat(RED), r=0.03, segs=1, parent=G(PO))
box("Mail Sign Envelope", US(0.3, 0.2, 0.01), U(15.8, 2.05, -5.16), mat(CREAM), r=0, parent=G(PO))
cyl("Mail Sign Seal", 0.04, 0.01, U(15.8, 2.02, -5.17), mat(RED), rot=(90, 0, 0), verts=8, r=0, parent=G(PO))
# letter sacks
for (lx, lz) in ((13.0, -6.0), (13.6, -6.2), (19.3, -6.0), (18.6, -5.8)):
    ball("Sack", 0.32, U(lx, 0.3, lz), mat("B08A5A", tex="Felt"), scale=(1, 1, 1.15), seg=8, parent=G(PO))
    cyl("Sack Neck", 0.09, 0.14, U(lx, 0.68, lz), mat("B08A5A", tex="Felt"), r2=0.13, verts=8, r=0, parent=G(PO))
    ring("Sack Tie", 0.1, 0.02, U(lx, 0.66, lz), mat(RED), seg=10, parent=G(PO))
    for k in range(3):
        box("Spilled Letter", US(0.22, 0.01, 0.15), U(lx + random.uniform(-0.45, 0.45), 0.01, lz + random.uniform(-0.45, 0.2)), mat(random.choice([CREAM, "D9E8F7"])), rot=(0, 0, random.uniform(0, 180)), r=0, parent=G(PO))
col("Sacks West", (13.3, 0.4, -6.1), (1.4, 0.8, 0.8))
col("Sacks East", (18.95, 0.4, -5.9), (1.4, 0.8, 0.8))
# "Letters to Santa" desk against the south wall
DX, DZ = 16.0, -12.4
box("Desk Top", US(2.0, 0.06, 0.9), U(DX, 0.78, DZ), mat(WOOD_MID, tex="Wood"), r=0.02, segs=1, parent=G(PO))
for sx in (-0.9, 0.9):
    box("Desk Side", US(0.08, 0.75, 0.85), U(DX + sx, 0.375, DZ), mat(WOOD_DARK), r=0, parent=G(PO))
for k in range(3):
    for j in range(random.randint(4, 8)):
        box("Letter Stack", US(0.26, 0.012, 0.18), U(DX - 0.7 + k * 0.32, 0.82 + j * 0.013, DZ + 0.15), mat(random.choice([CREAM, WALLS, "F7D9D9", "D9E8F7"])), rot=(0, 0, random.uniform(-8, 8)), r=0, parent=G(PO))
cyl("Stamp", 0.05, 0.12, U(DX + 0.5, 0.87, DZ - 0.1), mat(RED), verts=10, r=0, parent=G(PO))
cyl("Desk Lamp", 0.1, 0.12, U(DX + 0.8, 1.05, DZ + 0.25), mat("FFE3B0", glow=3.0), r2=0.05, verts=10, r=0, parent=G(PO))
cyl("Desk Lamp Arm", 0.015, 0.25, U(DX + 0.8, 0.9, DZ + 0.25), mat(SHADOW), verts=6, r=0, parent=G(PO))
col("Postal Desk", (DX, 0.42, DZ), (2.0, 0.85, 0.9))
box("Desk Chair", US(0.5, 0.45, 0.5), U(DX, 0.225, DZ + 0.85), mat(RED, tex="Felt"), r=0.05, segs=1, parent=G(PO))
box("Desk Chair Back", US(0.5, 0.5, 0.08), U(DX, 0.65, DZ + 1.08), mat(RED, tex="Felt"), r=0.03, segs=1, parent=G(PO))
col("Desk Chair", (DX, 0.45, DZ + 0.9), (0.55, 0.9, 0.6))
box("Desk Sign", US(1.4, 0.3, 0.03), U(DX, 1.75, -12.98), mat(GREEN), r=0.03, segs=1, parent=G(PO))
for k in range(5):
    box("Desk Sign Letter", US(0.16, 0.11, 0.01), U(DX - 0.48 + k * 0.24, 1.75, -12.96), mat(CREAM), r=0, parent=G(PO))
garland(12.4, 19.8, -12.85, y=2.6)
wreath((19.85, 2.6, -9.3), "x")
small_tree(13.0, -12.3, 1.2, PO)
picture((12.255, 1.6, -7.0), "e", PO, "list")
picture((12.255, 1.6, -12.2), "e", PO)

# ============================================================================ v2.1 WALL VIGNETTES: break up big flat walls in clusters, not noise
def wall_vignette(x, z, facing, grp, accent, side=1, frames=2):
    """A shelf at 1.55 m with a few things on it (odd count, varied sizes) and two frames beside it (big + small)."""
    n = {"n": (0, 1), "s": (0, -1), "e": (1, 0), "w": (-1, 0)}[facing]
    along = (side, 0) if facing in "ns" else (0, side)
    def P(a, y, out):
        return U(x + along[0] * a + n[0] * out, y, z + along[1] * a + n[1] * out)
    def S(w, h, d):
        return US(w, h, d) if facing in "ns" else US(d, h, w)
    box("Shelf", S(1.3, 0.05, 0.26), P(0, 1.55, 0.13), mat(WOOD_MID, tex="Wood"), r=0.015, segs=2, parent=G(grp))
    for a_ in (-0.5, 0.5):
        box("Shelf Bracket", S(0.04, 0.2, 0.2), P(a_, 1.44, 0.1), mat(WOOD_DARK), r=0.01, segs=1, parent=G(grp))
    items = [("jar", -0.42, 0.11), ("jar", -0.24, 0.08), ("gift", 0.02, 0.14), ("jar", 0.36, 0.1), ("jar", 0.5, 0.07)]
    for kind, a_, s_ in items[:5 if random.random() < 0.5 else 3]:
        if kind == "jar":
            cyl("Jar", s_ * 0.55, s_ * 1.6, P(a_, 1.575 + s_ * 0.8, 0.13), mat(random.choice([CREAM, "BFD8E0", accent])), verts=12, r=0.01, parent=G(grp))
            cyl("Jar Lid", s_ * 0.58, 0.03, P(a_, 1.6 + s_ * 1.6, 0.13), mat(random.choice([RED, GOLD, WOOD_DARK])), verts=12, r=0.005, parent=G(grp))
        else:
            cheap_gift((P(a_, 1.575, 0.13)[0], 1.575, P(a_, 1.575, 0.13)[1]) if False else (x + along[0] * a_ + n[0] * 0.13, 1.575, z + along[1] * a_ + n[1] * 0.13), s_, grp)
    picture((x + along[0] * 1.25, 1.75, z + along[1] * 1.25), facing, grp)
    if frames > 1:
        picture((x + along[0] * 1.95, 1.45, z + along[1] * 1.95), facing, grp, random.choice(["star", "tree"]))


random.seed(77)
wall_vignette(7.2, 5.125, "n", "Decor Belt", YELLOW, frames=1)          # belt room south wall, between the door and the lane signs
wall_vignette(-13.3, -5.125, "s", "Room Kitchen", "C87533", side=-1, frames=1)   # kitchen north wall, above the milk-and-cookies table
wall_vignette(-11.0, 5.125, "n", "Decor Repair", "9FB4C2")    # repair south wall, by the tool shelf corner

# ============================================================================ scavenging pickup spots (empties, Game Dev spawns parts here)
MATS = [(-11.2, 0.4, 4.3), (11.2, 0.4, 1.4), (0.0, 0.4, -4.4),            # hall corners and by the lounge door
        (11.4, 0.4, 7.5), (0.6, 0.4, 12.2), (5.0, 0.4, 9.2),              # belt room
        (-11.7, 2.6, 9.6), (-9.0, 0.4, 6.0), (-2.6, 0.4, 6.2),            # repair: on the tool shelf, by the boiler, by the returns bin
        (-5.0, 0.4, -6.0), (-6.7, 0.8, -7.2), (9.9, 0.4, -10.0),          # lounge: by the hearth, on the coffee table, under the tree
        (-15.25, 0.95, -9.05), (-17.6, 0.4, -6.4),                        # kitchen: island top, open floor
        (-13.4, 0.4, 0.6), (-18.9, 0.4, -2.6),                            # living room: by the armchair, by the window
        (15.6, 0.85, -12.65), (16.0, 0.4, -7.5)]                          # postal: desk top, open floor
for k, at in enumerate(MATS):   # NightFlow finds MAT_* by name: keep the names stable
    if HUB and k in (9, 10, 11):
        continue   # MAT_10/11/12 were the lounge spots: Level design re-places them in Env_Hub
    empty(f"MAT_{k + 1:02d}", U(*at), G("Markers"))

if HUB:   # NightFlow's finale podium holds a reference to this marker: keep it, now in the hub in front of the tree
    mark("MARK_Podium", (0, 0, -10.5), 0)
# ============================================================================ walls + outside
W = "Walls"
wall("Hall North", -12, 12, "x", 5.0, inward=-1, doors=[(-5.0, 2.2, 2.6), (5.0, 2.2, 2.6)])
if HUB:   # the hall's south wall opens into the hub: a 12 m wide, 4.2 m high arch (Env_Hub builds everything above 3.6 m)
    wall("Hall South W", -12, -6.0, "x", -5.0, inward=1)
    wall("Hall South E", 6.0, 12, "x", -5.0, inward=1)
    for sx in (-1, 1):
        box("Arch Jamb", US(0.36, 4.2, 0.46), U(sx * 6.0, 2.1, -5.0), TRIM, r=0.04, segs=2, parent=G("Walls"))
        box("Arch Jamb Cap", US(0.5, 0.12, 0.6), U(sx * 6.0, 4.26, -5.0), TRIM, r=0.03, segs=2, parent=G("Walls"))
else:
    wall("Lounge North", -12, 12, "x", -5.0, inward=1, doors=[(0.0, 3.0, 2.8)])
wall("North Outer", -12, 12, "x", 13.13, inward=-1)
if not HUB:
    wall("South Outer", -12, 12, "x", -13.13, inward=1, windows=[(0.0, 1.4, 0.9, 2.1), (-6.5, 0.8, 1.0, 2.15), (5.0, 0.8, 1.0, 2.15)])
wall("Divider", 5, 13, "z", 0.0, doors=[(7.0, 2.2, 2.6)])
if HUB:   # between z -13 and -5 the hub's own W/E walls (with matching openings) replace ours
    wall("West Outer", -5, 13, "z", -12.13, inward=1, windows=[(0.0, 0.8, 1.0, 2.15)], doors=[(-2.5, 1.8, 1.95)])   # living-room door under the decor belt
    wall("East Outer", -5, 13, "z", 12.13, inward=-1, windows=[(0.0, 0.8, 1.0, 2.15)])
    for (dx, dz, side) in ((-12.13, -11.8, -1), (12.13, -10.3, 1)):   # kitchen and postal doors: our frame on the room side only
        for s_ in (-1, 1):
            box("Door Jamb", US(0.34, 2.6, 0.12), U(dx + side * 0.3, 1.3, dz + s_ * 0.96), TRIM, r=0.03, segs=2, parent=G("Walls"))
        box("Door Lintel", US(0.34, 0.16, 2.04), U(dx + side * 0.3, 2.68, dz), TRIM, r=0.03, segs=2, parent=G("Walls"))
else:
    wall("West Outer", -13, 13, "z", -12.13, inward=1, windows=[(0.0, 0.8, 1.0, 2.15)], doors=[(-2.5, 1.8, 1.95), (-11.8, 1.8, 2.6)])   # living room (under the decor belt), kitchen
    wall("East Outer", -13, 13, "z", 12.13, inward=-1, windows=[(0.0, 0.8, 1.0, 2.15)], doors=[(-10.3, 1.8, 2.6)])   # postal office
out = G("Outside")
for side, (cx, cz, w_, d_, ax) in {"South": (0, -38.0 if HUB else -19.0, 56, 0.1, "x"), "West": (-27.0, 0, 0.1, 30, "z"), "East": (27.0, 0, 0.1, 30, "z")}.items():
    box(f"Sky {side}", US(w_, 8, d_), U(cx, 3.0, cz), mat(NAVY, glow=0.6), r=0, parent=out)
for k, (mx, mz, rot) in enumerate([(3.0, -37.8 if HUB else -18.8, (90, 0, 0)), (-26.8, -2.5, (0, 90, 0))]):
    cyl("Moon", 0.6, 0.05, U(mx, 4.2, mz), mat(MOON, glow=4.0), rot=rot, verts=40, r=0.01, parent=out)
box("Snow Ground S", US(56, 0.3, 6), U(0, 0.2, -33.0 if HUB else -16.0), mat(SNOW), r=0, parent=out)   # HUB: south of the hub porch (z -27..-30)
box("Snow Ground W", US(6, 0.3, 30), U(-23.2, 0.2, 0), mat(SNOW), r=0, parent=out)
box("Snow Ground E", US(6, 0.3, 19.8), U(15.2, 0.2, 5.1), mat(SNOW), r=0, parent=out)
box("Snow Ground E2", US(6, 0.3, 10.2), U(23.2, 0.2, -9.9), mat(SNOW), r=0, parent=out)
def pine(px, pz, hgt):
    for k in range(3):
        cyl("Pine", hgt * (0.42 - k * 0.11), hgt * 0.45, U(px, 0.4 + k * hgt * 0.28, pz), mat(PINE), r2=0.0, verts=12, r=0, parent=out)
        cyl("Pine Snow", hgt * (0.3 - k * 0.09), hgt * 0.14, U(px, 0.4 + k * hgt * 0.28 + hgt * 0.17, pz), mat(SNOW), r2=0.0, verts=12, r=0, parent=out)
for i in range(40):
    pine(-24 + i * 1.25 + random.uniform(-0.3, 0.3), random.uniform(-34.5, -31.5) if HUB else random.uniform(-17.5, -15.0), random.uniform(1.0, 1.9))
for i in range(10):
    pine(random.uniform(-25.0, -22.5), -13 + i * 1.8, random.uniform(1.0, 1.8))
    pine(random.uniform(14.5, 17.0), -4 + i * 0.9, random.uniform(1.0, 1.8))
    pine(random.uniform(22.0, 25.0), -13 + i * 0.85, random.uniform(1.0, 1.8))
mark("MARK_SnowSouth", (0, 3.8, -30.5) if HUB else (0, 3.8, -13.6), 180)
mark("MARK_SnowWest", (-20.6, 3.8, -2.5), -90)
mark("MARK_SnowWest2", (-20.6, 3.8, -9.0), -90)
mark("MARK_SnowEast2", (20.6, 3.8, -9.0), 90)
mark("MARK_SnowEast", (12.6, 3.8, 0), 90)

# ============================================================================ finish
kit.apply_all()
for c in cutters:
    bpy.data.objects.remove(c, do_unlink=True)
for name, g in groups.items():
    if name not in ("Colliders", "Markers", "Lights"):
        join_by_material(g, name)
for lan in LANTERNS:   # each hero lantern stays its own object tree: join its parts by material under its own root
    join_by_material(lan, lan.name)
print("WORKSHOP_TRIS", tris(root))
export_fbx(os.path.join(OUT, "Env_Workshop.fbx"), root)
