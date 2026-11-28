"""New-gameplay props: Conveyor, FixStation, Chute, Siren, Gift_Spare_{Red,Green,Gold}.

Run: D:\\Blender\\blender.exe -b --factory-startup --python Tools/blender/belts.py -- <out_dir> [preview]
Local layout uses Unity-style coordinates via P(x, y, z) (Unity = Blender (x, z, y), checked in Unity).
Each prop is its own root and FBX; pivots sit on the floor (or the wall, for the station).
"""
import sys, os, math, random
sys.path.append(os.path.dirname(__file__))
from kit import *  # noqa: F401,F403
import kit

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = argv[0] if argv else "."
PREVIEW = "preview" in argv


def P(x, y, z):
    return (x, z, y)


def S(x, y, z):
    return (x, z, y)


kit.reset()
SLATE, RUBBER = "3A4256", "2C3242"

# ================================================================== CONVEYOR: 4 m long along +Z, belt top at 0.75 m
conv = empty("Conveyor")
L, W, TOP = 4.0, 0.8, 0.75
box("Frame", S(W + 0.12, 0.22, L), P(0, TOP - 0.16, 0), mat(SLATE), r=0.05, parent=conv)
for s in (-1, 1):
    box("Rail", S(0.07, 0.12, L + 0.06), P(s * (W / 2 + 0.06), TOP + 0.02, 0), mat(YELLOW), r=0.03, parent=conv)
    for i in range(9):
        cyl("Roller Cap", 0.085, 0.04, P(s * (W / 2 + 0.07), TOP - 0.12, -L / 2 + 0.25 + i * (L - 0.5) / 8), mat(GOLD, gloss=True), rot=(0, 90, 0), verts=20, r=0.012, parent=conv)
for z in (-L / 2 + 0.3, 0, L / 2 - 0.3):
    for s in (-1, 1):
        box("Leg", S(0.1, TOP - 0.25, 0.1), P(s * (W / 2 - 0.05), (TOP - 0.25) / 2, z), mat(SLATE), r=0.02, parent=conv)
    box("Foot", S(W + 0.1, 0.05, 0.16), P(0, 0.025, z), mat(SHADOW), r=0.02, parent=conv)
# End drums so the belt looks like it wraps round.
for z in (-L / 2, L / 2):
    cyl("Drum", 0.07, W, P(0, TOP - 0.07, z), mat(RUBBER), rot=(0, 90, 0), verts=20, r=0.01, parent=conv)
# Belt surface: one flat plane, UV V runs along the belt, so BeltScroll can slide the texture.
bpy.ops.mesh.primitive_plane_add(size=1)
belt = bpy.context.active_object
belt.scale = (W, L, 1)
bpy.ops.object.transform_apply(scale=True)
belt.name = "Belt Surface"
belt.data.materials.append(mat("FFFFFF", tex="Belt"))
belt.location = P(0, TOP + 0.002, 0)
belt.parent = conv
for p in belt.data.polygons:
    p.use_smooth = False
uv = belt.data.uv_layers.active.data   # stretch V to L tiles (1 tile per metre), U to 1
for loop in belt.data.loops:
    co = belt.data.vertices[loop.vertex_index].co
    uv[loop.index].uv = (co.x / W + 0.5, (co.y / L + 0.5) * L)

# ================================================================== FIX STATION: wall unit the elf runs to (pivot at floor, back on the wall, faces +Z)
st = empty("FixStation")
box("Cabinet", S(0.9, 1.1, 0.3), P(0, 1.2, 0.15), mat(TIN), r=0.08, segs=3, parent=st)
box("Hazard Band", S(0.92, 0.12, 0.32), P(0, 1.72, 0.15), mat(GOLD), r=0.03, parent=st)
for i in range(6):
    box("Hazard Stripe", S(0.06, 0.13, 0.33), P(-0.38 + i * 0.15, 1.72, 0.15), mat(COAL), rot=(0, 0, 35), r=0.01, parent=st)
box("Screen", S(0.62, 0.42, 0.04), P(0, 1.3, 0.31), mat("2C3242", glow=0.4), r=0.05, parent=st)
for i, c in enumerate([RED, GOLD, GREEN]):
    cyl("Button", 0.04, 0.04, P(-0.2 + i * 0.2, 0.86, 0.31), mat(c, gloss=True), rot=(90, 0, 0), verts=16, r=0.01, parent=st)
cyl("Lever Base", 0.07, 0.08, P(0.36, 0.95, 0.31), mat(SHADOW), rot=(90, 0, 0), verts=16, r=0.015, parent=st)
kit.tube("Lever", [P(0.36, 0.95, 0.35), P(0.42, 1.12, 0.4), P(0.44, 1.25, 0.42)], [0.022, 0.02, 0.018], mat(SHADOW), parent=st)
ball("Lever Knob", 0.05, P(0.44, 1.27, 0.42), mat(RED, gloss=True), parent=st)
for s in (-1, 1):
    kit.tube("Cable", [P(s * 0.35, 0.66, 0.1), P(s * 0.4, 0.4, 0.15), P(s * 0.3, 0.05, 0.1)], [0.025, 0.025, 0.025], mat(RUBBER), parent=st)

# ================================================================== CHUTE: tilted slide with a funnel mouth, gifts dropped in vanish down it
ch = empty("Chute")
mouth = cyl("Funnel", 0.32, 0.45, P(0, 1.25, 0), mat(RED), r2=0.55, verts=32, r=0.03, parent=ch)   # narrow at the pipe, wide mouth on top
md = mouth.modifiers.new("Hollow", "SOLIDIFY"); md.thickness = 0.04
bpy.context.view_layer.objects.active = mouth
mouth.select_set(True)
bm = bmesh.new(); bm.from_mesh(mouth.data)   # open the top of the funnel
top = [f for f in bm.faces if f.normal.z > 0.9 and f.calc_center_median().z > 0.1]
bmesh.ops.delete(bm, geom=top, context="FACES")
bm.to_mesh(mouth.data); bm.free()
ring("Funnel Rim", 0.55, 0.05, P(0, 1.47, 0), mat(GOLD, gloss=True), parent=ch)
cyl("Pipe", 0.3, 1.0, P(0, 0.55, 0), mat(SHADOW), verts=24, r=0.02, parent=ch)
for i in range(3):
    ring("Band", 0.31, 0.03, P(0, 0.2 + i * 0.35, 0), mat(SLATE), parent=ch)
box("Arrow Sign", S(0.4, 0.22, 0.03), P(0, 0.95, 0.33), mat(CREAM), r=0.04, parent=ch)
for k in range(3):
    box("Arrow", S(0.06, 0.14, 0.04), P(-0.1 + k * 0.1, 0.95, 0.34), mat(RED), rot=(0, 0, 40), r=0.01, parent=ch)

# ================================================================== SIREN: red dome on a base (Unity adds the spinning light)
sr = empty("Siren")
cyl("Base", 0.14, 0.08, P(0, 0.04, 0), mat(SHADOW), verts=24, r=0.02, parent=sr)
dome = ball("Dome", 0.13, P(0, 0.14, 0), mat(RED, glow=2.5), scale=(1, 1, 1.1), parent=sr)
ring("Cage", 0.135, 0.012, P(0, 0.16, 0), mat(SHADOW), parent=sr)
for a in range(4):
    kit.tube("Cage Bar", [P(math.cos(a * math.pi / 2) * 0.135, 0.08, math.sin(a * math.pi / 2) * 0.135),
                          P(math.cos(a * math.pi / 2) * 0.11, 0.22, math.sin(a * math.pi / 2) * 0.11),
                          P(0, 0.29, 0)], [0.01, 0.01, 0.01], mat(SHADOW), parent=sr)

# ================================================================== SPARE GIFTS: plain boxes for the pile-up (each a little different)
gifts = []
for name, body, ribbon, size in (("Gift_Spare_Red", RED, GOLD, (0.34, 0.3, 0.28)), ("Gift_Spare_Green", GREEN, RED, (0.3, 0.3, 0.32)), ("Gift_Spare_Gold", GOLD, RED, (0.38, 0.28, 0.24))):
    g = empty(name)
    sx, sz, sy = size
    box("Box", S(sx, sy, sz), P(0, sy / 2, 0), mat(body), r=0.03, parent=g)
    box("Ribbon A", S(sx + 0.01, sy + 0.01, 0.06), P(0, sy / 2, 0), mat(ribbon), r=0.01, parent=g)
    box("Ribbon B", S(0.06, sy + 0.01, sz + 0.01), P(0, sy / 2, 0), mat(ribbon), r=0.01, parent=g)
    for s in (-1, 1):
        ring("Bow", 0.055, 0.02, P(s * 0.05, sy + 0.035, 0), mat(ribbon), rot=(90, 0, 90 + s * 30), parent=g)
    gifts.append(g)

for root in [conv, st, ch, sr] + gifts:
    print(root.name, "TRIS", tris(root))
    export_fbx(os.path.join(OUT, f"{root.name}.fbx"), root)

if PREVIEW:
    for root, x in ((conv, -2.2), (st, -0.4), (ch, 0.9), (sr, 1.9), (gifts[0], 2.4), (gifts[1], 2.85), (gifts[2], 3.3)):
        root.location = P(x, 0, 0)
    box("Floor", S(12, 0.02, 8), P(0.5, -0.01, 0), mat(WALLS), r=0)
    render(os.path.join(OUT, "belts.png"), P(0.6, 2.4, 6.0), P(0.6, 0.8, 0), lens=30, size=(1600, 800), world=(0.9, 0.85, 0.8))
