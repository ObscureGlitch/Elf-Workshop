"""Widens Assets/Art/Resources/FX/T_FX_Sheet.png from a 2x2 to a 4x2 grid of 128 px cells (VFX).

Row 0 keeps the four original cells untouched (0 disc, 1 star, 2 spark, 3 square).
Row 1 adds:  4 coin  - full colour (gold face, lighter rim, highlight, chocolate edge); emit it untinted
             5 puff  - white soft round with an alpha falloff; tint it per effect (Palette.Dust)
             6, 7    - empty, free for later effects
Colours mirror Assets/Scripts/Palette.cs (Accent, Highlight, ElfLeather). Idempotent: reads the
original 2x2 block from the top-left, so running it twice gives the same file.
    python Tools/make_fx_sheet.py
"""
import math
import os
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
SHEET = os.path.join(HERE, "..", "Assets", "Art", "Resources", "FX", "T_FX_Sheet.png")
CELL = 128
SS = 4  # supersampling for smooth edges

ACCENT = (0xF5, 0xC5, 0x42)      # Palette.Accent
HIGHLIGHT = (0xFF, 0xF6, 0xE0)   # Palette.Highlight
LEATHER = (0x6B, 0x3E, 0x26)     # Palette.ElfLeather


def mix(a, b, t):
    return tuple(round(x + (y - x) * t) for x, y in zip(a, b))


def coin():
    n = CELL * SS
    im = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    c = n / 2
    def disc(r, col):
        d.ellipse((c - r, c - r, c + r, c + r), fill=col + (255,))
    R = 56 * SS
    disc(R, LEATHER)                                  # 1-2 px chocolate edge after downsampling
    disc(R - 2.5 * SS, mix(ACCENT, HIGHLIGHT, 0.4))   # lighter rim ring, kept thin so the face dominates at distance
    disc(R - 7 * SS, ACCENT)                          # gold face, pure Accent
    d.ellipse((c - (R - 13 * SS),) * 2 + (c + (R - 13 * SS),) * 2,
              outline=mix(ACCENT, LEATHER, 0.22) + (255,), width=2 * SS)  # pressed inner ring
    # small highlight, top-left
    hx, hy, hr = c - 22 * SS, c - 24 * SS, 6 * SS
    d.ellipse((hx - hr * 1.4, hy - hr, hx + hr * 1.4, hy + hr), fill=HIGHLIGHT + (255,))
    return im.resize((CELL, CELL), Image.LANCZOS)


def puff():
    im = Image.new("RGBA", (CELL, CELL), (255, 255, 255, 0))
    px = im.load()
    c = (CELL - 1) / 2
    R = CELL * 0.47
    for y in range(CELL):
        for x in range(CELL):
            r = math.hypot(x - c, y - c) / R
            a = 0.0 if r >= 1 else (1 - r * r) ** 1.8  # soft core, long feathered edge
            px[x, y] = (255, 255, 255, round(255 * a))
    return im


def main():
    old = Image.open(SHEET).convert("RGBA")
    out = Image.new("RGBA", (CELL * 4, CELL * 2), (255, 255, 255, 0))
    if old.size == (CELL * 4, CELL * 2):             # already widened: keep row 0 as it is
        out.paste(old.crop((0, 0, CELL * 4, CELL)), (0, 0))
    else:                                            # original 2x2 order (TL, TR, BL, BR) -> top row 0..3
        for i in range(4):
            out.paste(old.crop(((i % 2) * CELL, (i // 2) * CELL, (i % 2 + 1) * CELL, (i // 2 + 1) * CELL)), (i * CELL, 0))
    out.paste(coin(), (0, CELL))
    out.paste(puff(), (CELL, CELL))
    out.save(SHEET)
    print("wrote", SHEET, out.size)


if __name__ == "__main__":
    main()
