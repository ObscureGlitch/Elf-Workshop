"""Springy-flap decal (BRIEF-stations-coop.md §2): a coiled-spring glyph in ink (#6B3E26) on a cream gift-tag shape,
with a small "boing" swirl, so a springy flap reads at a glance on candy-red gift paper. 512x512, transparent.
Stroke follows the Particle-UI icon set (6 px on a 128 px grid = 24 px here).

    python Tools/modeler/make_springy_decal.py   ->  Assets/Art/Textures/T_SpringyFlap.png (+ a preview on red paper)
"""
import math, os, sys
from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import style  # noqa: E402

PAL = {n: tuple(round(v * 255) for v in c) for n, c in style.palette()}
INK = PAL["ElfLeather"]          # #6B3E26
TAG = PAL["ElfSecondary"]        # #EBCB9F felt cream
PAPER = PAL["Props"]             # #D2393D candy red (preview only)
SS, N = 4, 512
W = 24 * SS                      # 6 px icon stroke, scaled from the 128 grid
OUT = os.path.join(style.PROJECT, "Assets", "Art", "Textures", "T_SpringyFlap.png")


def P(x, y):
    return (x * SS, y * SS)


def poly(d, pts, width, fill):
    pts = [P(x, y) for x, y in pts]
    d.line(pts, fill=fill, width=width, joint="curve")
    r = width / 2
    for x, y in (pts[0], pts[-1]):
        d.ellipse((x - r, y - r, x + r, y + r), fill=fill)


def main():
    img = Image.new("RGBA", (N * SS, N * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    # Rounded-corner rectangle body + a soft pointed left end, ink rim around cream.
    for grow, col in ((0, INK), (14, TAG)):
        d.rounded_rectangle(P(120 + grow, 96 + grow) + P(440 - grow, 416 - grow), radius=40 * SS, fill=col)
        d.polygon([P(150, 96 + grow), P(40 + grow * 1.6, 256), P(150, 416 - grow)], fill=col)
    d.ellipse(P(96, 240) + P(128, 272), fill=(0, 0, 0, 0))                        # string hole (cut through)
    d.ellipse(P(88, 232) + P(136, 280), outline=INK, width=8 * SS)
    # Coiled spring glyph: a real coil, a helix seen slightly from above. Back halves of each turn are thin,
    # front halves full stroke, so the loops read as wrapping round (not a zig-zag).
    cx, top, bot, rx, ry, turns = 262, 172, 340, 60, 14, 4
    n = 240
    pts = []
    for i in range(n + 1):
        t = 2 * math.pi * turns * i / n
        y = top + (bot - top) * i / n + ry * math.cos(t)
        pts.append((cx + rx * math.sin(t), y, math.cos(t) > 0))       # cos > 0: the near (lower) half of the loop
    for front, width in ((False, int(W * 0.45)), (True, int(W * 0.8))):
        run = []
        for x, y, f in pts:
            if f == front:
                run.append((x, y))
            elif run:
                if len(run) > 1: poly(d, run, width, INK)
                run = []
        if len(run) > 1: poly(d, run, width, INK)
    for y in (top - ry + 2, bot + ry - 2):                                        # flat end plates, joined to the coil ends
        poly(d, [(cx - 50, y), (cx + 50, y)], W, INK)
    # "Boing" swirl: two curved motion lines off the top-right of the spring.
    for k, r in enumerate((40, 64)):
        a0, a1 = math.radians(-60), math.radians(40)   # ) ) motion lines to the right of the coil
        arc = [(cx + 100 + r * math.cos(a), top + 60 + r * math.sin(a)) for a in [a0 + (a1 - a0) * i / 12 for i in range(13)]]
        poly(d, arc, (W * 2) // 3, INK)
    img = img.resize((N, N), Image.LANCZOS)
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    img.save(OUT)
    prev = Image.new("RGBA", (N, N), PAPER + (255,))
    prev.alpha_composite(img)
    prev.save(os.path.join(style.PROJECT, "Screenshots", "springy_flap_preview.png"))
    print(OUT)


if __name__ == "__main__":
    main()
