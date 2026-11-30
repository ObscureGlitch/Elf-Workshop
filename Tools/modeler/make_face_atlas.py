"""Elf face decal atlas (ART_DIRECTION v2 §2): 1024x1024, a 4x4 grid of 256 px cells, transparent background,
palette ink. The face quad (Elf_Face) maps UV 0..1 onto one cell; pick a state with the material's tiling/offset:

    tiling (0.25, 0.25), offset (col * 0.25, 0.75 - row * 0.25) where col = state % 4, row = state // 4
    states: 0 idle, 1 blink, 2 happy, 3 oops (> <), 4 focused, 5 talk A, 6 talk B

Cell layout matches the face quad (0.34 x 0.34 m, centred 5 cm below the head centre): eyes 24 px above the cell
centre, mouth 34 px below, cheeks 113 px out. The nose stays geometry, so the centre of the cell is left clear.

    python Tools/modeler/make_face_atlas.py   ->  Assets/Art/Textures/T_ElfFace.png
"""
import os, sys
from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import style  # noqa: E402

PAL = {n: tuple(round(v * 255) for v in c) for n, c in style.palette()}
INK = PAL["Backdrop"]          # #232B42 night navy
BROW = PAL["Hair1"]            # #4A2C1E dark brown (brows read on every skin tone)
SHINE = PAL["Highlight"]       # #FFF6E0
BLUSH = PAL["ElfNose"] + (102,)  # rosy, ~40% alpha (lighter on pale skin)

SS = 4                         # supersample, then downscale for smooth edges
CELL = 256 * SS
OUT = os.path.join(style.PROJECT, "Assets", "Art", "Textures", "T_ElfFace.png")

STATES = ["idle", "blink", "happy", "oops", "focused", "talkA", "talkB"]


def P(x, y):
    """Cell-local pixel (0..256) at supersample scale."""
    return (x * SS, y * SS)


def line(d, pts, w, fill=INK):
    pts = [P(*p) for p in pts]
    d.line(pts, fill=fill, width=w * SS, joint="curve")
    r = w * SS / 2
    for x, y in (pts[0], pts[-1]):
        d.ellipse((x - r, y - r, x + r, y + r), fill=fill)


def arc(d, cx, cy, rx, ry, a0, a1, w, fill=INK):
    d.arc((P(cx - rx, cy - ry)) + (P(cx + rx, cy + ry)), a0, a1, fill=fill, width=w * SS)


def eye_open(d, cx, cy, small=False):
    rx, ry = (11, 15) if small else (13, 18)   # ~10% bigger than v1 (Game art review)
    d.ellipse(P(cx - rx, cy - ry) + P(cx + rx, cy + ry), fill=INK)
    d.ellipse(P(cx - rx * 0.6, cy - ry * 0.75) + P(cx - rx * 0.6 + 9, cy - ry * 0.75 + 9), fill=SHINE)
    d.ellipse(P(cx + rx * 0.25, cy + ry * 0.25) + P(cx + rx * 0.25 + 4, cy + ry * 0.25 + 4), fill=SHINE)


def brows(d, tilt=0.0, lift=0):
    for s in (-1, 1):
        cx = 128 + 66 * s
        y = 50 - lift
        line(d, [(cx - 18 * s, y + 4 + tilt * 6 * s), (cx, y - 2), (cx + 16 * s, y + 3 - tilt * 6 * s)], 6, BROW)


def cheeks(d):
    for s in (-1, 1):
        cx = 128 + 104 * s
        d.ellipse(P(cx - 20, 150) + P(cx + 20, 166), fill=BLUSH)


def face(state):
    img = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    d = ImageDraw.Draw(img, "RGBA")
    cheeks(d)
    ex, ey, my = 66, 104, 162   # eyes ~8% closer together than v1, same in every state so blinks line up
    if state in ("idle", "talkA", "talkB"):
        brows(d)
        for s in (-1, 1):
            eye_open(d, 128 + ex * s, ey)
    elif state == "blink":
        brows(d)
        for s in (-1, 1):
            arc(d, 128 + ex * s, ey - 4, 13, 9, 20, 160, 6)          # closed, lids down
    elif state == "happy":
        brows(d, lift=6)
        for s in (-1, 1):
            arc(d, 128 + ex * s, ey + 6, 14, 12, 200, 340, 7)         # ^ ^
    elif state == "oops":
        brows(d, tilt=-1.0, lift=4)
        for s in (-1, 1):                                              # > <
            cx = 128 + ex * s
            line(d, [(cx - 11 * s, ey - 12), (cx + 9 * s, ey), (cx - 11 * s, ey + 12)], 7)
    elif state == "focused":
        brows(d, tilt=1.0)
        for s in (-1, 1):
            cx = 128 + ex * s
            eye_open(d, cx, ey + 3, small=True)
            line(d, [(cx - 14, ey - 9), (cx + 14, ey - 9)], 6, INK)   # half-lid

    if state == "idle" or state == "blink":
        arc(d, 128, my - 10, 22, 14, 25, 155, 7)                       # small smile
    elif state == "happy":
        d.chord(P(128 - 28, my - 22) + P(128 + 28, my + 18), 0, 180, fill=INK)
        d.chord(P(128 - 14, my) + P(128 + 14, my + 14), 0, 180, fill=PAL["Props"])   # tongue
    elif state == "oops":
        line(d, [(104, my), (114, my - 6), (124, my), (134, my - 6), (144, my), (152, my - 4)], 6)   # wobbly
    elif state == "focused":
        line(d, [(116, my - 2), (140, my + 1)], 6)                     # flat, a little lopsided
    elif state == "talkA":
        d.ellipse(P(128 - 12, my - 10) + P(128 + 12, my + 8), fill=INK)
    elif state == "talkB":
        d.ellipse(P(128 - 18, my - 14) + P(128 + 18, my + 16), fill=INK)
        d.chord(P(128 - 10, my + 2) + P(128 + 10, my + 14), 0, 180, fill=PAL["Props"])
    return img.resize((256, 256), Image.LANCZOS)


def main():
    atlas = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
    for i, s in enumerate(STATES):
        atlas.paste(face(s), ((i % 4) * 256, (i // 4) * 256))
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    atlas.save(OUT)
    # Preview on a skin swatch, for review only.
    prev = Image.new("RGBA", (1024, 512), PAL["Skin0"] + (255,))
    prev.alpha_composite(atlas.crop((0, 0, 1024, 512)))
    prev.save(os.path.join(os.path.dirname(OUT), "..", "..", "..", "Screenshots", "elf_face_atlas_preview.png"))
    print(OUT)


if __name__ == "__main__":
    main()
