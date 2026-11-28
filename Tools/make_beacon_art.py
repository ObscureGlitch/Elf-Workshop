"""Part beacon + HUD pointer art (Pillow). Icy cyan-white: never a toy-part colour.
Run from ElfWorkshop:  python Tools/make_beacon_art.py [out_dir]  ->  T_BeaconRing, T_BeaconBubble, T_PartArrow (.png)"""
import math, os, sys
from PIL import Image, ImageDraw, ImageFilter

OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join("Assets", "Art", "Resources", "FX")
CYAN, ICE, INK = (110, 240, 255), (235, 253, 255), (20, 40, 70)


def ring():
    n = 256
    im = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    glow = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    ImageDraw.Draw(glow).ellipse([28, 28, n - 28, n - 28], outline=CYAN + (255,), width=26)
    im.alpha_composite(glow.filter(ImageFilter.GaussianBlur(10)))
    d = ImageDraw.Draw(im)
    d.ellipse([40, 40, n - 40, n - 40], outline=ICE + (255,), width=8)
    for k in range(8):   # little dashes around, like a "drop zone"
        a = k / 8 * math.tau
        x, y = n / 2 + math.cos(a) * 112, n / 2 + math.sin(a) * 112
        d.ellipse([x - 5, y - 5, x + 5, y + 5], fill=ICE + (255,))
    return im


def bubble():
    n = 256
    im = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    g = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    ImageDraw.Draw(g).ellipse([14, 14, n - 14, n - 14], fill=CYAN + (200,))
    im.alpha_composite(g.filter(ImageFilter.GaussianBlur(9)))
    d = ImageDraw.Draw(im)
    d.ellipse([26, 26, n - 26, n - 26], fill=(255, 255, 255, 255), outline=CYAN + (255,), width=12)
    return im


def arrow():
    n = 128
    im = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    pts = [(64, 8), (118, 70), (84, 70), (84, 118), (44, 118), (44, 70), (10, 70)]   # points up: rotate in the HUD
    sh = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    ImageDraw.Draw(sh).polygon([(x, y + 5) for x, y in pts], fill=INK + (150,))
    im.alpha_composite(sh.filter(ImageFilter.GaussianBlur(3)))
    d = ImageDraw.Draw(im)
    d.polygon(pts, fill=ICE + (255,), outline=INK + (255,), width=6)
    d.polygon([(64, 24), (100, 64), (64, 64)], fill=CYAN + (255,))   # shine on one side
    return im


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for name, f in (("T_BeaconRing", ring), ("T_BeaconBubble", bubble), ("T_PartArrow", arrow)):
        f().save(os.path.join(OUT, name + ".png"))
        print(name)
