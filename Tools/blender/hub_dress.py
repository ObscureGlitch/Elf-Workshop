"""Hub dressing set (Game art, hub pass 2): window frames + sills + snow, wall vignettes (toy shelf units, framed
pieces), garland swags. Built in Unity WORLD coordinates of the hub (Env_Hub blockout, x -12..12, z -5.3..-27),
so HubDress places the FBX root at the world origin.

    D:/Blender/blender.exe -b --factory-startup -P Tools/blender/hub_dress.py -- <outdir>
"""
import sys, os, math, random
sys.path.append(os.path.dirname(__file__))
from kit import *  # noqa: F401,F403
import kit

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = argv[0] if argv else "."
random.seed(31)


def U(x, y, z):          # Unity (x, y, z) -> Blender, same convention as workshop.py
    return (x, z, y)


kit.reset()
root = empty("Env_HubDress")
groups = {}


def G(name):
    if name not in groups:
        groups[name] = empty(name, parent=root)
    return groups[name]


N = {"n": (0, 1), "s": (0, -1), "e": (1, 0), "w": (-1, 0)}   # direction the piece faces (into the room), in Unity x/z


class Wall:
    """A frame on a wall: a = along the wall (to the viewer's right), out = into the room, y = height."""
    def __init__(self, x, z, facing):
        self.x, self.z, self.f = x, z, facing
        n = N[facing]
        self.n = n
        self.r = (-n[1], n[0])   # along-vector to the viewer's right (viewer looks along -n)

    def P(self, a, y, out):
        return U(self.x + self.r[0] * a + self.n[0] * out, y, self.z + self.r[1] * a + self.n[1] * out)

    def S(self, w, h, d):     # size: w along the wall, h up, d out of the wall
        return U(w, h, d) if self.f in "ns" else U(d, h, w)


FELT = lambda h: mat(h, tex="Felt")
WOOD = mat(WOOD_MID, tex="Wood")
DARKWOOD = mat(WOOD_DARK, tex="Wood")
PAINT_CREAM = mat("F1E3C8")
SNOWM = mat(SNOW)


# ---------------------------------------------------------------- windows: frame, mullions, sill, snow
def window(x, z, facing, w=2.0, h=3.2, yc=10.5):
    W = Wall(x, z, facing); g = G("Hub Windows")
    t, d = 0.16, 0.14
    for a in (-w / 2 - t / 2, w / 2 + t / 2):
        box("Frame Side", W.S(t, h + 2 * t, d), W.P(a, yc, d / 2), DARKWOOD, r=0.02, parent=g)
    for y in (yc - h / 2 - t / 2, yc + h / 2 + t / 2):
        box("Frame Head", W.S(w + 2 * t, t, d), W.P(0, y, d / 2), DARKWOOD, r=0.02, parent=g)
    box("Mullion", W.S(0.07, h, 0.06), W.P(0, yc, 0.04), DARKWOOD, r=0.01, parent=g)
    box("Transom", W.S(w, 0.07, 0.06), W.P(0, yc + h * 0.18, 0.04), DARKWOOD, r=0.01, parent=g)
    sy = yc - h / 2 - t
    box("Sill", W.S(w + 0.6, 0.12, 0.42), W.P(0, sy - 0.06, 0.21), PAINT_CREAM, r=0.03, parent=g)
    box("Sill Bracket", W.S(0.1, 0.3, 0.3), W.P(-w / 2, sy - 0.27, 0.15), DARKWOOD, r=0.02, parent=g)
    box("Sill Bracket", W.S(0.1, 0.3, 0.3), W.P(w / 2, sy - 0.27, 0.15), DARKWOOD, r=0.02, parent=g)
    # snow drifted into the bottom corners of the panes, and a soft lump along the sill
    for a in (-w / 2 + 0.25, w / 2 - 0.25):
        ball("Pane Snow", 0.3, W.P(a, yc - h / 2 + 0.02, 0.03), SNOWM, scale=(1.4, 0.35, 0.5) if facing in "ns" else (0.35, 1.4, 0.5), seg=10, parent=g)
    ball("Sill Snow", 0.5, W.P(0.1, sy + 0.02, 0.2), SNOWM, scale=(2.4, 0.4, 0.22) if facing in "ns" else (0.4, 2.4, 0.22), seg=12, parent=g)
    # a little candle lantern on each sill (a warm dot up high, under the moon-blue glass)
    cyl("Sill Candle", 0.07, 0.22, W.P(-w / 2 + 0.2, sy + 0.11, 0.22), mat(CREAM), verts=10, r=0.01, parent=g)
    ball("Sill Flame", 0.045, W.P(-w / 2 + 0.2, sy + 0.27, 0.22), mat("FFC27A", glow=6.0), scale=(1, 1, 1.5), seg=8, parent=g)


for z in (-10.9, -20.9):
    window(-11.95, z, "e")
    window(11.95, z, "w")
window(0.0, -26.85, "n", w=3.0)


# ---------------------------------------------------------------- wall vignettes: a tall toy shelf + a big and a small frame
TOYS = [RED, GOLD, "3A86FF", GREEN, CREAM, "8E5CC7"]


def toy(W, a, y, out, g):
    k = random.choice(["blocks", "ball", "drum", "gift", "bear"])
    c = random.choice(TOYS)
    if k == "blocks":
        for i in range(3):
            s = 0.16 - i * 0.03
            box("Toy Block", W.S(s, s, s), W.P(a + random.uniform(-0.03, 0.03), y + 0.08 + i * 0.15, out), mat(random.choice(TOYS)), r=0.015, parent=g)
    elif k == "ball":
        ball("Toy Ball", 0.13, W.P(a, y + 0.13, out), mat(c, gloss=True), seg=12, parent=g)
    elif k == "drum":
        cyl("Toy Drum", 0.14, 0.2, W.P(a, y + 0.1, out), mat(RED), verts=14, r=0.01, parent=g)
        cyl("Toy Drum Top", 0.145, 0.03, W.P(a, y + 0.215, out), mat(CREAM), verts=14, r=0.005, parent=g)
    elif k == "gift":
        s = random.uniform(0.18, 0.26)
        box("Toy Gift", W.S(s, s * 0.8, s), W.P(a, y + s * 0.4, out), mat(c), r=0.015, parent=g)
        box("Toy Ribbon", W.S(0.04, s * 0.82, s + 0.01), W.P(a, y + s * 0.4, out), mat(GOLD if c != GOLD else RED), r=0.0, parent=g)
    else:
        ball("Toy Bear", 0.12, W.P(a, y + 0.12, out), FELT(CARAMEL), seg=12, parent=g)
        ball("Toy Bear Head", 0.09, W.P(a, y + 0.3, out), FELT(CARAMEL), seg=12, parent=g)


def frame(W, a, y, w, h, g, kind):
    box("Frame", W.S(w, h, 0.06), W.P(a, y, 0.03), DARKWOOD, r=0.015, parent=g)
    bg = {"tree": "2C3E6B", "star": "2E7D3E", "moon": "1F2A48", "list": CREAM}[kind]
    box("Canvas", W.S(w - 0.12, h - 0.12, 0.01), W.P(a, y, 0.065), mat(bg), r=0, parent=g)
    if kind == "tree":
        cyl("Pic Tree", w * 0.22, h * 0.5, W.P(a, y - h * 0.05, 0.075), mat(GREEN), r2=0.0, rot=(90, 0, 0) if W.f in "ns" else (0, 90, 0), verts=3, r=0, parent=g)
    elif kind == "star":
        kit.star("Pic Star", w * 0.22, w * 0.1, 0.02, W.P(a, y, 0.08), mat(GOLD), rot=(90, 0, 0) if W.f in "ns" else (90, 0, 90), parent=g)
    elif kind == "moon":
        cyl("Pic Moon", w * 0.14, 0.01, W.P(a + w * 0.15, y + h * 0.15, 0.075), mat(MOON), rot=(90, 0, 0) if W.f in "ns" else (0, 90, 0), verts=14, r=0, parent=g)
        box("Pic Hill", W.S(w - 0.12, h * 0.2, 0.01), W.P(a, y - h * 0.32, 0.072), mat(SNOW), r=0, parent=g)
    else:
        box("Poster Head", W.S(w - 0.2, 0.12, 0.01), W.P(a, y + h * 0.36, 0.075), mat(RED), r=0, parent=g)
        for i in range(5):
            box("Poster Line", W.S(random.uniform(0.3, w - 0.3), 0.03, 0.01), W.P(a - 0.05, y + h * 0.2 - i * 0.12, 0.075), mat(LEATHER), r=0, parent=g)


def vignette(x, z, facing, side=1):
    W = Wall(x, z, facing); g = G("Hub Vignettes")
    sw, sh, sd = 1.3, 1.9, 0.38      # toy shelf unit
    for a in (-sw / 2, sw / 2):
        box("Shelf Side", W.S(0.06, sh, sd), W.P(a, sh / 2, sd / 2), WOOD, r=0.015, parent=g)
    box("Shelf Back", W.S(sw, sh, 0.03), W.P(0, sh / 2, 0.015), DARKWOOD, r=0, parent=g)
    box("Shelf Crown", W.S(sw + 0.14, 0.08, sd + 0.06), W.P(0, sh + 0.04, sd / 2), WOOD, r=0.02, parent=g)
    for i, y in enumerate((0.05, 0.68, 1.3)):
        box("Shelf Board", W.S(sw, 0.05, sd), W.P(0, y, sd / 2), WOOD, r=0.01, parent=g)
        n = random.choice([2, 3]) if i else 2
        for j in range(n):
            toy(W, -sw / 2 + (j + 0.5) * sw / n + random.uniform(-0.05, 0.05), y + 0.025, sd / 2, g)
    toy(W, 0.25, sh + 0.08, sd / 2, g)          # one thing on top, off-centre
    frame(W, side * 1.55, 1.7, 0.9, 1.15, g, random.choice(["tree", "moon"]))
    frame(W, side * 2.35, 1.35, 0.5, 0.62, g, random.choice(["star", "list"]))


vignette(-11.95, -19.0, "e", side=-1)
vignette(-11.95, -24.2, "e", side=1)
vignette(11.95, -21.6, "w", side=1)
vignette(-6.6, -26.85, "n", side=-1)
vignette(6.2, -26.85, "n", side=-1)


# ---------------------------------------------------------------- garland swags with bows at the tie points
def swags(a0, a1, fixed, y, along, sag=0.55, span=3.3):
    g = G("Hub Garland")
    n = max(1, round(abs(a1 - a0) / span))
    for k in range(n + 1):
        a = a0 + (a1 - a0) * k / n
        p = U(a, y, fixed) if along == "x" else U(fixed, y, a)
        ball("Bow", 0.16, p, FELT(RED), scale=(1.6, 0.6, 0.9) if along == "x" else (0.6, 1.6, 0.9), seg=10, parent=g)
        ball("Bow Knot", 0.08, p, FELT("A82E31"), seg=8, parent=g)
    for k in range(n):
        pts, rads = [], []
        for i in range(13):
            t = i / 12
            a = a0 + (a1 - a0) * (k + t) / n
            yy = y - sag * math.sin(t * math.pi)
            pts.append(U(a, yy, fixed) if along == "x" else U(fixed, yy, a))
            rads.append(0.14 - 0.03 * math.sin(t * math.pi))
        kit.tube("Swag", pts, rads, FELT("2E7D3E"), parent=g, sides=8)
        for i in (3, 6, 9):
            ball("Swag Bauble", 0.09, (pts[i][0], pts[i][1], pts[i][2] - 0.2), mat([GOLD, RED, CREAM][i // 3 - 1], gloss=True), seg=10, parent=g)


swags(-6.2, -26.4, -11.8, 7.6, "z")    # W wall, under the high windows
swags(-6.2, -26.4, 11.8, 7.6, "z")     # E wall
swags(-11.4, 11.4, -26.7, 7.0, "x")    # S wall, over the front door

for name, g in groups.items():
    kit.join_by_material(g, name.replace(" ", ""))
print("DRESS_TRIS", kit.tris(root))
export_fbx(os.path.join(OUT, "Env_HubDress.fbx"), root)
