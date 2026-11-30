"""Top-down sketch of Map v3 (L2) -> vault/Design/img/map_v3.png. Unity metres: x east, z north (drawn north-up).
    python Tools/level/map_v3_sketch.py
"""
import os
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))   # D:\Mini Gamejam\ElfWorkshop -> ..
OUT = os.path.join(os.path.dirname(ROOT), "vault", "Design", "img", "map_v3.png")
X0, X1, Z0, Z1, S, M = -42, 34, -34, 31, 16, 40          # world window, pixels per metre, margin
W, H = int((X1 - X0) * S) + 2 * M, int((Z1 - Z0) * S) + 2 * M + 120


def P(x, z):
    return (M + (x - X0) * S, M + (Z1 - z) * S)


def font(sz, bold=False):
    for f in (("arialbd.ttf" if bold else "arial.ttf"), "ARIALN.TTF"):
        try:
            return ImageFont.truetype(os.path.join("C:\\Windows\\Fonts", f), sz)
        except OSError:
            pass
    return ImageFont.load_default()


img = Image.new("RGB", (W, H), (35, 43, 66))
d = ImageDraw.Draw(img)
# 1 m grid, 10 m bold
for x in range(X0, X1 + 1):
    d.line([P(x, Z0), P(x, Z1)], fill=(52, 62, 88) if x % 10 else (70, 82, 112), width=1)
for z in range(Z0, Z1 + 1):
    d.line([P(X0, z), P(X1, z)], fill=(52, 62, 88) if z % 10 else (70, 82, 112), width=1)

EXIST, NEW, OUTDOOR, UP = (210, 190, 160), (245, 197, 66), (235, 240, 245), (142, 92, 199)


def room(x0, x1, z0, z1, name, fill, note="", ink=(40, 30, 25)):
    a, b = P(x0, z1), P(x1, z0)
    d.rounded_rectangle([a, b], radius=6, fill=fill, outline=(60, 40, 30), width=3)
    cx, cz = (x0 + x1) / 2, (z0 + z1) / 2
    d.text(P(cx, cz + 0.6), name, fill=ink, font=font(17, True), anchor="mm")
    if note:
        d.text(P(cx, cz - 1.2), note, fill=ink, font=font(13), anchor="mm")


def door(x, z, w=2.0, along="x", col=(120, 220, 120)):
    if along == "x":
        d.line([P(x - w / 2, z), P(x + w / 2, z)], fill=col, width=7)
    else:
        d.line([P(x, z - w / 2), P(x, z + w / 2)], fill=col, width=7)


def spot(x, z, label, col=(0, 200, 230)):
    cx, cy = P(x, z)
    d.ellipse([cx - 6, cy - 6, cx + 6, cy + 6], fill=col, outline=(20, 30, 40))
    tw = d.textlength(label, font=font(11))
    d.rectangle([cx + 7, cy - 8, cx + 11 + tw, cy + 6], fill=(20, 30, 45))
    d.text((cx + 9, cy - 7), label, fill=(230, 250, 255), font=font(11))


# --- existing house (M1)
room(-12, 12, -5, 5, "WRAPPING HALL", EXIST, "4 benches, TV")
room(-12, 0, 5, 13, "REPAIR", EXIST)
room(0, 12, 5, 13, "BELT ROOM", EXIST, "To Santa hatches (N wall)")
room(-20, -12, -5, 5, "LIVING", EXIST)
room(-20, -12, -13, -5, "KITCHEN", EXIST)
room(12, 20, -13, -5, "POSTAL", EXIST)
room(-12, 12, -27, -5.3, "HUB (atrium)", EXIST, "tree, shop, gallery at 5 m")
for bx in (-7.5, -2.5, 2.5, 7.5):
    a, b = P(bx - 1.3, 0.8), P(bx + 1.3, -0.8)
    d.rectangle([a, b], fill=(150, 110, 80))
# --- L2 new spaces
room(12.13, 28, -5, 13, "", NEW)
d.text(P(20.06, 12.3), "TOY WAREHOUSE  (8 m, shelf aisles, rolling ladders)", fill=(40, 30, 25), font=font(13, True), anchor="mm")
for ax in (15.5, 19.0, 22.5, 26.0):   # shelf aisles (shelves 4.5 m tall)
    d.rectangle([P(ax - 0.5, 10.5), P(ax + 0.5, -3.0)], fill=(180, 140, 70))
room(20.13, 30, -17, -5, "PAINT & CANDY", NEW, "paint pots, candy jars, counter")
room(-12, 12, 13.13, 27, "SLEIGH LOADING DOCK", NEW, "9 m tall: the sleigh, sacks, hatch chutes")
d.rectangle([P(-5, 27.4), P(5, 26.6)], fill=OUTDOOR)   # open barn doors onto the snow (blocked by a fence collider)
d.text(P(0, 28.4), "open snowy barn doors (look-out, fenced)", fill=(230, 240, 255), font=font(12), anchor="mm")
room(-30, -12, 5, 27, "SNOWY COURTYARD", OUTDOOR, "outdoor, open sky, snow, lamp posts")
room(-38, -30, 3, 23, "", NEW)
d.text(P(-34, 13.8), "REINDEER", fill=(40, 30, 25), font=font(16, True), anchor="mm")
d.text(P(-34, 12.4), "STABLES", fill=(40, 30, 25), font=font(16, True), anchor="mm")
d.text(P(-34, 10.8), "4 stalls, hay loft", fill=(40, 30, 25), font=font(12), anchor="mm")
# attic outline over hall + belt + repair (dashed)
for k in range(0, 24, 2):
    x = -12 + k; d.line([P(x, 13), P(min(x + 1, 12), 13)], fill=UP, width=4); d.line([P(x, -5), P(min(x + 1, 12), -5)], fill=UP, width=4)
for k in range(0, 18, 2):
    z = -5 + k; d.line([P(-12, z), P(-12, min(z + 1, 13))], fill=UP, width=4); d.line([P(12, z), P(12, min(z + 1, 13))], fill=UP, width=4)
d.text(P(0, 14.1), "ATTIC above (floor 7.4 m) over hall + repair + belt: dashed purple", fill=UP, font=font(13, True), anchor="mm")
# attic stair from the hub's west gallery, rising north over the west corridor
d.rectangle([P(-12, -10.9), P(-10, -14.9)], fill=UP)
d.text(P(-8.6, -12.9), "attic stair (gallery 5 m -> 7.4 m)", fill=(230, 220, 255), font=font(11), anchor="lm")
# --- doors (green): new ones only, plus the key existing links
door(12.13, -2.5, 2.2, "z"); door(12.13, 10.0, 2.2, "z"); door(16.0, -5.0, 2.2, "x")          # warehouse: hall, belt, postal
door(20.13, -9.0, 2.0, "z"); door(25.0, -5.0, 2.2, "x")                                       # paint shop: postal, warehouse
door(10.6, 13.13, 2.2, "x"); door(-1.0, 13.13, 1.8, "x"); door(-12.0, 20.0, 8.0, "z")       # dock: belt, repair, courtyard gate
door(-16.0, 5.0, 2.2, "x")                                                                    # living -> courtyard
door(-30.0, 13.0, 3.2, "z"); door(-34.0, 23.0, 2.2, "x")                                     # stables: barn door + north door
door(-11.0, -5.3, 1.8, "x", col=UP)                                                           # attic door from the stair landing
# --- part spawn anchors (cyan), proposed, to agree with Game Dev
spots = [(14.0, 0.0, "MAT_23"), (20.8, 8.0, "MAT_24"), (24.2, -2.0, "MAT_25"), (27.0, 11.5, "MAT_26"),
         (22.0, -8.0, "MAT_27"), (28.5, -15.5, "MAT_28"), (24.0, -15.0, "MAT_29"),
         (-8.0, 22.0, "MAT_30"), (4.0, 24.5, "MAT_31"), (10.0, 17.0, "MAT_32"),
         (-22.0, 10.0, "MAT_33"), (-27.0, 25.0, "MAT_34"),
         (-36.5, 6.0, "MAT_35"), (-33.0, 15.0, "MAT_36"), (-36.5, 21.5, "MAT_37"),
         (-9.0, 1.0, "MAT_38 (attic)"), (8.0, 9.0, "MAT_39 (attic)"), (10.5, -3.5, "MAT_40 (attic)")]
for x, z, n in spots:
    spot(x, z, n, (0, 200, 230) if "attic" not in n else (200, 160, 255))
# legend + scale
y = H - 100
d.text((M, y), "Map v3 (L2) sketch, Level design 2026-11-30.  Grid 1 m, bold 10 m.  North up.", fill=(240, 240, 240), font=font(15, True))
for i, (c, t) in enumerate(((EXIST, "existing (M1)"), (NEW, "new L2 space"), (OUTDOOR, "outdoor"), (UP, "attic / upstairs"), ((120, 220, 120), "door / gate"), ((0, 200, 230), "part spawn anchor"))):
    x = M + i * 190
    d.rectangle([x, y + 30, x + 22, y + 48], fill=c)
    d.text((x + 30, y + 31), t, fill=(240, 240, 240), font=font(13))
d.text((M, y + 62), "Run 5.6 m/s: farthest part per space from the slowest bench = warehouse 7 s, paint shop 8 s, dock 7 s, courtyard 9.5 s, stables 10 s, attic 12 s (rule <= 20 s).",
       fill=(230, 230, 230), font=font(13))
os.makedirs(os.path.dirname(OUT), exist_ok=True)
img.save(OUT)
print(OUT, img.size)
