"""Santa (03-santa), shake-test stage (17-shake-test-stage), Golden Hat and Coal (23-reward-props-v2).

Run: D:\\Blender\\blender.exe -b --factory-startup --python Tools/blender/props.py -- <out_dir> [preview]
Each prop is its own root (feet / base pivot at the origin, facing Unity +Z) and its own FBX.
"""
import sys, os, math, random
sys.path.append(os.path.dirname(__file__))
from kit import *  # noqa: F401,F403
import kit

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = argv[0] if argv else "."
PREVIEW = "preview" in argv

# Blender local axes for a prop that faces Unity +Z: front = -Y, up = +Z, right(Unity +x) = -X.
def P(x, y, z):  # Unity-style local (x right, y up, z forward) -> Blender; checked: Unity = Blender (x, z, y)
    return (x, z, y)


def S(x, y, z):
    return (x, z, y)


kit.reset()

# =========================================================== SANTA  (about 1.7 m: big next to 1.3 m elves)
santa = empty("Santa")
red, fur, leather, gold, skin = mat(RED), mat(WHITE_FUR), mat(LEATHER), mat(GOLD, gloss=True), mat(SKIN)
for s in (-1, 1):
    box("Boot", S(0.2, 0.16, 0.3), P(s * 0.15, 0.08, 0.04), leather, r=0.07, parent=santa)
    cyl("Leg", 0.1, 0.28, P(s * 0.14, 0.3, 0), red, r=0.04, parent=santa)
    ring("Boot Fur", 0.1, 0.04, P(s * 0.14, 0.18, 0), fur, parent=santa)
coat = ball("Coat", 0.46, P(0, 0.78, 0), red, scale=(1.0, 0.9, 0.95), seg=40, parent=santa)
ring("Hem Fur", 0.4, 0.07, P(0, 0.45, 0), fur, seg=40, parent=santa)
ring("Belt", 0.44, 0.045, P(0, 0.75, 0), leather, seg=40, parent=santa).scale = (1.0, 0.9, 1.4)
box("Buckle", S(0.2, 0.15, 0.05), P(0, 0.75, 0.43), gold, r=0.03, parent=santa)
box("Buckle Hole", S(0.11, 0.07, 0.06), P(0, 0.75, 0.44), leather, r=0.015, parent=santa)
box("Front Fur", S(0.12, 0.3, 0.06), P(0, 1.0, 0.38), fur, r=0.05, parent=santa)
for s in (-1, 1):
    arm = cyl("Arm", 0.11, 0.42, P(s * 0.5, 0.86, 0), red, rot=(0, s * 35, 0), r=0.05, parent=santa)
    ring("Cuff", 0.11, 0.05, P(s * 0.62, 0.68, 0.02), fur, rot=(0, s * 35, 0), parent=santa)
    ball("Mitten", 0.11, P(s * 0.66, 0.58, 0.03), leather, scale=(0.9, 0.8, 1.1), parent=santa)
    ball("Thumb", 0.045, P(s * 0.6, 0.61, 0.1), leather, parent=santa)
ring("Collar", 0.24, 0.07, P(0, 1.2, 0), fur, parent=santa)
head = ball("Head", 0.27, P(0, 1.42, 0), skin, seg=40, parent=santa)
# Beard and moustache: soft metaball clumps, like the clay reference.
beard = [(x, -0.05 - 0.02 * abs(x) * 4, 0, 0.13) for x in (-0.18, -0.09, 0, 0.09, 0.18)]
beard += [(x, -0.18, -0.02, 0.12) for x in (-0.12, 0, 0.12)] + [(0, -0.3, -0.03, 0.1), (-0.07, -0.26, -0.03, 0.09), (0.07, -0.26, -0.03, 0.09)]
blob("Beard", [(-x, -(z) - 0.2, y, r) for x, y, z, r in beard], P(0, 1.42, 0), fur, resolution=0.025, parent=santa)
blob("Moustache", [(-0.08, -0.26, -0.03, 0.075), (0.08, -0.26, -0.03, 0.075), (-0.15, -0.25, -0.05, 0.05), (0.15, -0.25, -0.05, 0.05)], P(0, 1.42, 0), fur, resolution=0.02, parent=santa)
ball("Nose", 0.055, P(0, 1.42, 0.27), mat(NOSE), parent=santa)
for s in (-1, 1):
    ball("Eye", 0.03, P(s * 0.09, 1.5, 0.24), mat("1F1412", gloss=True), scale=(1, 0.6, 1.25), parent=santa)
    ball("Cheek", 0.05, P(s * 0.15, 1.42, 0.2), mat("E9A08A"), scale=(1, 0.5, 0.8), parent=santa)
    ball("Brow", 0.05, P(s * 0.1, 1.58, 0.22), fur, scale=(1.3, 0.6, 0.6), parent=santa)
# Hat: fur brim, red cone flopping back and to the side, pom-pom.
ring("Hat Brim", 0.26, 0.08, P(0, 1.62, -0.02), fur, rot=(-8, 0, 0), seg=40, parent=santa)
# Hat cone as a tapered tube: up from the brim, flopping back and to the side (local Unity-style coords via P).
hat_pts = [P(0, 1.62, -0.02), P(0, 1.85, -0.06), P(0.05, 2.02, -0.16), P(0.14, 2.04, -0.32), P(0.2, 1.9, -0.42)]
tube("Hat", hat_pts, [0.25, 0.2, 0.13, 0.07, 0.035], red, parent=santa)
ball("Pom", 0.1, P(0.22, 1.84, -0.44), fur, parent=santa)

# =========================================================== SHAKE STAGE (a judging machine that sits under the toy)
stage = empty("ShakeStage")
green, cream, tin = mat(GREEN), mat(CREAM), mat(TIN)
box("Base", S(1.5, 0.12, 0.8), P(0, 0.06, 0), green, r=0.05, parent=stage)
box("Base Inset", S(1.3, 0.03, 0.6), P(0, 0.125, 0), cream, r=0.02, parent=stage)
box("Plate", S(0.7, 0.07, 0.55), P(-0.3, 0.2, 0), tin, r=0.03, parent=stage)
for i in range(3):
    cyl("Spring", 0.04, 0.06, P(-0.55 + i * 0.25, 0.15, 0.2), mat(GOLD, gloss=True), r=0.01, parent=stage)
for s in (-1, 1):
    box("Clamp Post", S(0.12, 0.5, 0.18), P(-0.3 + s * 0.42, 0.4, 0), green, r=0.05, parent=stage)
    box("Clamp Pad", S(0.06, 0.28, 0.3), P(-0.3 + s * 0.35, 0.48, 0), tin, r=0.025, parent=stage)
    cyl("Knob", 0.05, 0.06, P(-0.3 + s * 0.5, 0.58, 0), mat(GOLD, gloss=True), rot=(0, 90, 0), r=0.015, parent=stage)
# Drop pad: a soft cream cushion with tufts on its own green base.
box("Pad Base", S(0.55, 0.1, 0.6), P(0.45, 0.05, 0), green, r=0.04, parent=stage)
pad = box("Pad", S(0.5, 0.12, 0.55), P(0.45, 0.15, 0), cream, r=0.06, parent=stage)
subsurf(pad, 1)
for dx in (-0.12, 0.12):
    for dz in (-0.13, 0.13):
        ball("Tuft", 0.02, P(0.45 + dx, 0.21, dz), mat(CARAMEL), parent=stage)
cyl("Arm Post", 0.04, 0.55, P(0.5, 0.42, -0.25), tin, r=0.015, parent=stage)
box("Drop Arm", S(0.08, 0.06, 0.42), P(0.5, 0.7, -0.05), red, r=0.025, parent=stage)
box("Panel", S(0.3, 0.12, 0.04), P(-0.3, 0.14, 0.4), cream, r=0.02, parent=stage)
for i, c in enumerate([RED, GOLD, GREEN]):
    ball("Light", 0.025, P(-0.4 + i * 0.1, 0.14, 0.43), mat(c, glow=3.0), parent=stage)

# =========================================================== GOLDEN HAT (all gold, zig-zag crown brim, bell)
gh = empty("GoldenHat")
g = mat(GOLD, glow=0.12, gloss=True)
crown = cyl("Crown", 0.34, 0.14, P(0, 0.07, 0), g, verts=64, r=0.025, parent=gh)
bm = bmesh.new(); bm.from_mesh(crown.data)   # zig-zag top edge: push every other top rim vertex up
for v in bm.verts:
    if v.co.z > 0.05:
        a = math.atan2(v.co.y, v.co.x)
        v.co.z += 0.1 * (0.5 + 0.5 * math.cos(a * 8))
bm.to_mesh(crown.data); bm.free()
gh_pts = [P(0, 0.1, 0), P(0, 0.4, -0.02), P(-0.08, 0.64, -0.06), P(-0.26, 0.68, -0.08), P(-0.38, 0.52, -0.06)]
tube("Cone", gh_pts, [0.27, 0.22, 0.13, 0.07, 0.03], g, parent=gh)
ball("Bell", 0.075, P(-0.4, 0.42, -0.05), g, parent=gh)
box("Bell Slot", S(0.09, 0.012, 0.03), P(-0.4, 0.4, 0.02), mat(LEATHER), r=0.005, parent=gh)

# =========================================================== COAL (lumpy navy rock, sad face, smoke puff)
coal = empty("Coal")
lump = [(random.uniform(-0.12, 0.12), random.uniform(-0.1, 0.1), random.uniform(0.0, 0.16), random.uniform(0.13, 0.2)) for _ in range(9)]
blob("Lump", lump, P(0, 0.14, 0), mat(COAL), resolution=0.03, parent=coal)
for s in (-1, 1):
    box("Sad Eye", S(0.07, 0.014, 0.02), P(s * 0.08, 0.26, 0.2), mat("C8C8D8"), rot=(0, s * 20, 0), r=0.006, parent=coal)
ball("Nose", 0.035, P(0, 0.2, 0.22), mat(NOSE), parent=coal)
frown = cyl("Frown", 0.06, 0.012, P(0, 0.12, 0.215), mat("C8C8D8"), rot=(90, 0, 0), verts=24, r=0, parent=coal)
kit.keep_upper(frown, axis=1)
blob("Smoke", [(0.02, 0.0, 0.0, 0.08), (0.05, 0, 0.1, 0.07), (0.0, 0, 0.18, 0.06)], P(0.08, 0.38, -0.05), mat("BFC3CC"), resolution=0.02, parent=coal)

for root in (santa, stage, gh, coal):
    print(root.name, "TRIS", tris(root))
    export_fbx(os.path.join(OUT, f"{root.name}.fbx"), root)

if PREVIEW:
    # Line them up for one review render.
    for root, x in ((santa, -1.6), (stage, 0.4), (gh, 1.9), (coal, 2.7)):
        root.location = P(x, 0, 0)
    floor = box("Floor", S(10, 0.02, 4), P(0, -0.01, 0), mat(WALLS), r=0)
    render(os.path.join(OUT, "props.png"), P(0.6, 1.5, 6.2), P(0.6, 0.9, 0), lens=35, size=(1600, 800), world=(0.9, 0.85, 0.8))
