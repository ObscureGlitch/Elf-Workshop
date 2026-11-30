"""The hub's giant tree (Spec-Hub: ~12 m in the 15 m atrium) + an optional concept render of the hub.
Blender coords (z up). The tree faces nothing in particular; its origin is the centre of the trunk at floor level.

  blender -b --python Tools/blender/hub_tree.py -- <out_dir> [render]

Exports <out_dir>/Env_HubTree.fbx with objects named for Unity:
  Tree_Body, Tree_Trunk, Tree_Pot      static meshes (joined by material)
  Bulbs_B0..B9   / BulbsDim_B0..B9     lit / unlit bulbs per height band (B0 = bottom): TreeLights fills bands with quota
  Tree_Garland / Tree_GarlandLit       the spiral garland, dark / lit (100% quota)
  Tree_Ornaments / Tree_OrnamentsLit   the baubles, plain / glowing (125%)
  Tree_Star                            the star (150%: burst + a real light at LIGHT_*)
  ORN_01..ORN_30                       empties on the tree surface: one earned ornament per star is spawned here
  LIGHT_FFD27A_3_10                    the star's point light (Imports convention: hex, intensity, range)
"""
import math, os, random, sys
import bpy
import bmesh
from mathutils import Vector

sys.path.insert(0, os.path.dirname(__file__))
from kit import *  # noqa: F401,F403
import kit

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = argv[0] if argv else "."
RENDER = "render" in argv
random.seed(12)
kit.reset()

TREE_H = 12.0
TIERS = 8
root = empty("Env_HubTree")
grp = {}


def G(n):
    if n not in grp:
        grp[n] = empty(n, parent=root)
    return grp[n]


PINE = "2E7D3E"          # Palette.ElfPrimary: the tree reads as "the elves' colour"
PINE_DARK = "1F5A2C"
PINE_LIGHT = "4A9E58"
GOLD, RED, CREAM, BLUE, WHITE = "F5C542", "D2393D", "F1E3C8", "5AA0FF", "FFF4D8"
BULB_COLS = [GOLD, RED, "3CB05A", BLUE]

# ---------------------------------------------------------------- pot + trunk (short trunk: never a lollipop)
cyl("Pot", 1.3, 1.1, (0, 0, 0.55), mat(RED), r2=1.1, verts=28, r=0.04, parent=G("Tree_Pot"))
ring("Pot Rim", 1.32, 0.09, (0, 0, 1.1), mat(GOLD, gloss=True), seg=32, parent=G("Tree_Pot"))
ring("Pot Band", 1.2, 0.06, (0, 0, 0.45), mat(CREAM), seg=32, parent=G("Tree_Pot"))
cyl("Trunk", 0.45, 1.2, (0, 0, 1.5), mat("6B3E26"), verts=12, r=0.02, parent=G("Tree_Trunk"))

# ---------------------------------------------------------------- tiers: chunky scalloped cones, darker underside ring
tiers = []
z = 1.75
for k in range(TIERS):
    t = k / (TIERS - 1)
    rad = 4.2 * (1 - t) + 0.75 * t
    hgt = 2.2 * (1 - t) + 1.3 * t
    o = cyl(f"Tier {k}", rad, hgt, (0, 0, z + hgt / 2), mat(PINE), r2=rad * 0.18, verts=32, r=0.0, parent=G("Tree_Body"))
    for v in o.data.vertices:   # scalloped skirt: the bottom ring waves in and out (8-10 lobes)
        if v.co.z < -hgt / 2 + 1e-3:
            a = math.atan2(v.co.y, v.co.x)
            f = 1 + 0.16 * math.sin(a * (10 - k // 3))
            v.co.x *= f; v.co.y *= f; v.co.z -= 0.22 * (0.5 + 0.5 * math.sin(a * (10 - k // 3)))
    o.data.materials.append(mat(PINE_LIGHT))   # v2.1 value separation: upper ~45% of each tier is a lighter, sunlit green
    bm = bmesh.new(); bm.from_mesh(o.data)       # the side faces span the whole tier: cut them so the top part can be light
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, hgt * 0.05), plane_no=(0, 0, 1))
    bm.to_mesh(o.data); bm.free()
    for poly in o.data.polygons:
        if poly.center.z > hgt * 0.05:
            poly.material_index = 1
    # v2.2: no dark "Tier Shade" ring any more: it read as hard black bands from the floor
    tiers.append((z, hgt, rad))
    z += hgt * 0.62
TOP = z + 0.6

# ---------------------------------------------------------------- bulbs on every skirt, banded by height (10 bands)
BANDS = 10
for k, (tz, th, tr) in enumerate(tiers):
    clusters = max(4, int(tr * 1.6))   # v2.1: bulbs come in little clusters of 3 (varied size), not an even sprinkle
    for j in range(clusters):
        a0 = j / clusters * math.tau + k * 0.9 + random.uniform(-0.2, 0.2)
        for q, (da, dz, s) in enumerate(((0, 0, 0.18), (0.09, -0.12, 0.13), (-0.08, -0.1, 0.11))):
            a = a0 + da
            p = (math.cos(a) * tr * 0.97, math.sin(a) * tr * 0.97, tz - 0.02 + dz)
            band = min(BANDS - 1, int(p[2] / TREE_H * BANDS))
            c = BULB_COLS[(j + k + q) % 4]
            sz = s * (1.0 if k < 4 else 0.8)
            ball("Bulb", sz, p, mat(c, glow=6.0), scale=(1, 1, 1.25), seg=8, parent=G(f"Bulbs_B{band}"))
            ball("Bulb", sz, p, mat("2C3242"), scale=(1, 1, 1.25), seg=8, parent=G(f"BulbsDim_B{band}"))   # v2.2: unlit bulbs are dark glass, so the lit bands read as a progress bar (VFX TreeLights)

# ---------------------------------------------------------------- spiral garland (dark + lit copies)
pts, rads = [], []
turns, steps = 3.5, 140
for i in range(steps + 1):
    t = i / steps
    zz = 2.2 + t * (TOP - 3.4)
    # radius follows the cone surface at that height
    rr = 4.25 * (1 - (zz - 1.75) / (TOP - 1.75)) + 0.15   # hugs the tiers so it reads wrapped, not a coil around them
    a = t * turns * math.tau
    zz -= 0.35 * abs(math.sin(a * 2.5))   # swags between tie points
    pts.append((math.cos(a) * rr, math.sin(a) * rr, zz))
    rads.append(0.05)
# v2.1: a soft felt garland rope (always there), gold beads along it, and warm bulbs ON it that light up at 100%
kit.tube("Garland", pts, rads, mat(RED, tex="Felt"), parent=G("Tree_GarlandRope"), res=6, sides=8)
for i in range(0, len(pts), 3):
    ball("Garland Bead", 0.075, pts[i], mat(GOLD, gloss=True), seg=8, parent=G("Tree_GarlandRope"))
for i in range(1, len(pts), 6):
    ball("Garland Bulb", 0.09, pts[i], mat("FFE6A8"), seg=8, parent=G("Tree_Garland"))
    ball("Garland Bulb", 0.09, pts[i], mat("FFE6A8", glow=6.0), seg=8, parent=G("Tree_GarlandLit"))

# ---------------------------------------------------------------- baubles (plain + glowing copies) and the earned-ornament slots
for i in range(6):   # v2.1: 6 clusters of 3 bigger baubles (odd groups, varied size), not an even sprinkle
    zz = 2.8 + i / 5 * (TOP - 5.0)
    rr = 4.2 * (1 - (zz - 1.75) / (TOP - 1.75)) + 0.5
    a0 = i * 2.2 + random.uniform(-0.3, 0.3)
    c = [RED, GOLD, CREAM, BLUE, RED, GOLD][i]
    for q, (da, dz, s) in enumerate(((0, 0, 0.38), (0.12, -0.32, 0.27), (-0.1, -0.28, 0.22))):
        a = a0 + da
        p = (math.cos(a) * rr * 0.92, math.sin(a) * rr * 0.92, zz - 0.4 + dz)
        cc = c if q == 0 else random.choice([RED, GOLD, CREAM])
        ball("Bauble", s, p, mat(cc, gloss=True), seg=12, parent=G("Tree_Ornaments"))
        ball("Bauble", s, p, mat(cc, glow=2.5), seg=12, parent=G("Tree_OrnamentsLit"))
for i in range(30):   # spread evenly up the tree, low first: the tree "fills up" over a run
    t = (i + 0.5) / 30
    zz = 2.3 + t * (TOP - 4.2)
    rr = 4.2 * (1 - (zz - 1.75) / (TOP - 1.75)) + 0.55
    a = i * 2.399   # golden angle
    empty(f"ORN_{i + 1:02d}", (math.cos(a) * rr, math.sin(a) * rr, zz - 0.35), root)

# ---------------------------------------------------------------- the star + its light
kit.star("Star", 0.85, 0.38, 0.32, (0, 0, TOP + 0.75), mat(GOLD, glow=5.0), rot=(90, 0, 0), parent=G("Tree_Star"))
cyl("Star Stem", 0.12, 0.6, (0, 0, TOP + 0.1), mat(GOLD, gloss=True), verts=10, r=0.01, parent=G("Tree_Star"))
empty("LIGHT_FFD27A_3_10", (0, 0, TOP + 0.75), root)

# ---------------------------------------------------------------- finish + export
kit.apply_all()
for name, g in list(grp.items()):
    join_by_material(g, name)
print("TREE_TRIS", tris(root), "height", round(TOP + 1.6, 2))
export_fbx(os.path.join(OUT, "Env_HubTree.fbx"), root)

# ---------------------------------------------------------------- concept render: the first view of the game (front door -> tree)
if RENDER:
    for n in ("BulbsDim", "Tree_Garland", "Tree_Ornaments"):   # show the "full" state: everything lit
        for o in list(bpy.data.objects):
            if o.name.startswith(n) and not o.name.startswith("Tree_GarlandLit") and not o.name.startswith("Tree_OrnamentsLit"):
                o.hide_render = True
    ctx = empty("Concept")
    box("Floor", (26, 24, 0.1), (0, -2, -0.05), mat("7A4E32", tex="Wood"), r=0, parent=ctx)
    cyl("Rug", 6.2, 0.04, (0, 0, 0.02), mat(RED), verts=48, r=0, parent=ctx)
    ring("Rug Border", 6.2, 0.12, (0, 0, 0.03), mat(CREAM), seg=48, parent=ctx)
    for i in range(6):   # lounge ring: sofas facing the tree
        a = i / 6 * math.tau + 0.5
        p = Vector((math.cos(a) * 5.4, math.sin(a) * 5.4, 0))
        s = box("Sofa", (2.4, 0.9, 0.8), (p.x, p.y, 0.4), mat("2E6A8E", tex="Felt"), rot=(0, 0, math.degrees(a) + 90), r=0.15, parent=ctx)
        box("Sofa Back", (2.4, 0.3, 0.9), (p.x * 1.08, p.y * 1.08, 0.85), mat("2E6A8E", tex="Felt"), rot=(0, 0, math.degrees(a) + 90), r=0.12, parent=ctx)
    # walk-up shop counter, south-west, facing the tree, with a striped awning and a coin jar
    cx, cy = -8.0, -7.0
    box("Counter", (4.0, 1.2, 1.1), (cx, cy, 0.55), mat("86563A", tex="Wood"), rot=(0, 0, 35), r=0.06, parent=ctx)
    box("Counter Top", (4.2, 1.35, 0.1), (cx, cy, 1.15), mat(CREAM), rot=(0, 0, 35), r=0.03, parent=ctx)
    for k in range(8):
        off = Vector((-1.75 + k * 0.5, 0, 0))
        off.rotate(__import__("mathutils").Euler((0, 0, math.radians(35))))
        box("Awning", (0.5, 1.6, 0.08), (cx + off.x - 0.45, cy + off.y + 0.6, 2.9), mat(RED if k % 2 else CREAM), rot=(-20, 0, 35), r=0.01, parent=ctx)
    cyl("Coin Jar", 0.25, 0.45, (cx + 0.9, cy + 0.6, 1.45), mat("BFE3F0"), verts=16, r=0.03, parent=ctx)
    for k in range(2):
        cyl("Post", 0.08, 2.8, (cx - 1.6 + k * 3.2, cy - 0.6, 1.4), mat(RED), verts=10, r=0, parent=ctx)
    # fireplace glow on the east wall, gallery ring at 5 m, back walls
    box("Wall E", (0.3, 24, 15), (13, -2, 7.5), mat("F1E3C8", tex="Plaster"), r=0, parent=ctx)
    box("Wall N", (26, 0.3, 15), (0, 10, 7.5), mat("F1E3C8", tex="Plaster"), r=0, parent=ctx)
    box("Wall W", (0.3, 24, 15), (-13, -2, 7.5), mat("F1E3C8", tex="Plaster"), r=0, parent=ctx)
    box("Gallery", (26, 3.0, 0.4), (0, 8.5, 5.0), mat("6E4429", tex="Wood"), r=0.02, parent=ctx)
    box("Gallery Rail", (26, 0.15, 1.0), (0, 7.0, 5.7), mat("5E3A24"), r=0.02, parent=ctx)
    box("Arch", (8, 0.6, 4.5), (0, 9.8, 2.25), mat("2A1A14"), r=0.0, parent=ctx)   # dark arch to the wrapping hall
    box("Fireplace", (1.2, 4.0, 3.2), (12.3, 2.0, 1.6), mat("CDBBA2", tex="Stone"), r=0.05, parent=ctx)
    box("Fire", (0.2, 1.8, 1.0), (11.75, 2.0, 0.7), mat("FF8A2A", glow=8.0), r=0.0, parent=ctx)
    for i in range(14):   # string lights along the gallery rail
        ball("Rail Bulb", 0.07, (-12 + i * 1.85, 6.92, 6.1), mat(BULB_COLS[i % 4], glow=7.0), seg=8, parent=ctx)
    kit.apply_all()
    lights = [((0, -1.5, TOP + 0.5), "FFD27A", 2500), ((11.0, 2.0, 1.2), "FF8A2A", 900), ((0, -6, 4), "FFC890", 2200), ((-8, -7, 3.2), "FFD9A0", 500)]
    kit.render(os.path.join(OUT, "hub_concept_frontdoor.png"), (0.6, -21.0, 2.2), (0, 0, 5.6), lens=24, size=(1600, 900), sun=False, world=(0.08, 0.09, 0.16), lights=lights)
    kit.render(os.path.join(OUT, "hub_concept_gallery.png"), (-9.0, 6.4, 7.2), (0.5, -2.0, 4.5), lens=20, size=(1600, 900), sun=False, world=(0.08, 0.09, 0.16), lights=lights)
    print("RENDERED")
