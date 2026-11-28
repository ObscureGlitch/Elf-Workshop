"""Playful UI art (Pillow). Run from ElfWorkshop:  python Tools/make_ui_art.py [out_dir]

Pictures instead of words: a drawn logo, round icon buttons, keycaps, garland and snowflakes.
Palette from Assets/Scripts/Palette.cs. The logo's letters are rasterized (no font ships with the game).
Everything is drawn at 4x and downsampled for clean edges.
"""
import math, os, random, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter

OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join("Assets", "Art", "UI")
S = 4
rng = random.Random(5)
C = lambda h, a=255: tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (a,)
CREAM, CHOC, RED, GREEN, GOLD, WHITE, PINE = C("F1E3C8"), C("6B3E26"), C("D2393D"), C("2E7D3E"), C("F5C542"), C("FFFFFF"), C("1F4A3A")
FONT = r"C:\Windows\Fonts\ARLRDBD.TTF"


def canvas(w, h):
    im = Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))
    return im, ImageDraw.Draw(im)


def save(im, name):
    im.resize((im.width // S, im.height // S), Image.LANCZOS).save(os.path.join(OUT, name))
    print(name)


def shadowed(im, offset=(0, 10), blur=10, alpha=90):
    """Soft drop shadow under the whole drawing, so it sits on top of the 3D scene."""
    a = im.split()[3].point(lambda v: v * alpha // 255)
    sh = Image.new("RGBA", im.size, CHOC[:3] + (0,))
    sh.putalpha(a)
    sh = sh.filter(ImageFilter.GaussianBlur(blur))
    out = Image.new("RGBA", im.size, (0, 0, 0, 0))
    out.alpha_composite(sh, (offset[0], offset[1]))
    out.alpha_composite(im)
    return out


def holly(d, cx, cy, s):
    for ang in (-35, 35):
        a = math.radians(ang)
        pts = []
        for i in range(9):
            t = i / 8
            r = s * (0.35 + 0.12 * (i % 2))
            w = math.sin(t * math.pi) * r
            x, y = t * s * 1.1, w
            pts.append((cx + x * math.cos(a) - y * math.sin(a) * (1 if ang > 0 else -1), cy + x * math.sin(a) * -1 + y * math.cos(a)))
        for i in range(8, -1, -1):
            t = i / 8
            w = -math.sin(t * math.pi) * s * 0.35
            x, y = t * s * 1.1, w
            pts.append((cx + x * math.cos(a) - y * math.sin(a) * (1 if ang > 0 else -1), cy + x * math.sin(a) * -1 + y * math.cos(a)))
        d.polygon(pts, fill=GREEN, outline=PINE, width=S * 2)
    for dx, dy in ((-0.12, 0.08), (0.12, 0.08), (0, -0.08)):
        d.ellipse([cx + dx * s - s * 0.14, cy + dy * s - s * 0.14, cx + dx * s + s * 0.14, cy + dy * s + s * 0.14], fill=RED, outline=CHOC, width=S * 2)


def logo():
    """Wordmark on a big gift tag: chunky letters with a chocolate outline, candy-cane stripe frame, holly."""
    w, h = 1100, 420
    im, d = canvas(w, h)
    pad = 40 * S
    # candy-cane border: red/cream diagonal stripes clipped to a rounded rect
    border = Image.new("RGBA", im.size, (0, 0, 0, 0))
    bd = ImageDraw.Draw(border)
    for x in range(-h * S, w * S, 36 * S):
        bd.polygon([(x, 0), (x + 18 * S, 0), (x + 18 * S + h * S, h * S), (x + h * S, h * S)], fill=RED)
    mask = Image.new("L", im.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle([pad, pad, w * S - pad, h * S - pad], radius=70 * S, fill=255)
    base = Image.new("RGBA", im.size, (0, 0, 0, 0))
    ImageDraw.Draw(base).rounded_rectangle([pad, pad, w * S - pad, h * S - pad], radius=70 * S, fill=CREAM, outline=CHOC, width=8 * S)
    stripes = Image.composite(border, Image.new("RGBA", im.size, (0, 0, 0, 0)), mask)
    im.alpha_composite(base)
    im.alpha_composite(stripes)
    inner = [pad + 30 * S, pad + 30 * S, w * S - pad - 30 * S, h * S - pad - 30 * S]
    d.rounded_rectangle(inner, radius=50 * S, fill=CREAM, outline=CHOC, width=6 * S)
    d.rounded_rectangle([pad, pad, w * S - pad, h * S - pad], radius=70 * S, outline=CHOC, width=8 * S)
    # letters: each one a little rotated and bobbed, so it feels hand-set, not typed
    text = "ELF WORKSHOP"
    size = 150
    while True:   # shrink until the word fits inside the tag with room for the holly
        f = ImageFont.truetype(FONT, size * S)
        widths = [d.textlength(ch, font=f) for ch in text]
        if sum(widths) < (w - 260) * S or size < 60:
            break
        size -= 6
    x = (w * S - sum(widths)) / 2
    for i, ch in enumerate(text):
        if ch == " ":
            x += widths[i]
            continue
        g = Image.new("RGBA", (int(widths[i] + 60 * S), 240 * S), (0, 0, 0, 0))
        gd = ImageDraw.Draw(g)
        fill = RED if i < 3 else GREEN
        gd.text((30 * S, 20 * S), ch, font=f, fill=fill, stroke_width=14 * S, stroke_fill=CHOC)
        gd.text((30 * S, 14 * S), ch, font=f, fill=fill, stroke_width=0)
        g = g.rotate(rng.uniform(-6, 6), resample=Image.BICUBIC, expand=False)
        im.alpha_composite(g, (int(x - 30 * S), int(h * S / 2 - 20 * S - size * S * 0.62 + rng.uniform(-8, 8) * S)))
        x += widths[i]
    holly(d, 78 * S, 74 * S, 80 * S)
    holly(d, w * S - 100 * S, h * S - 70 * S, 80 * S)
    save(shadowed(im), "T_Logo.png")


def round_button(name, color, draw_icon):
    im, d = canvas(220, 220)
    d.ellipse([10 * S, 10 * S, 210 * S, 210 * S], fill=CHOC)
    d.ellipse([18 * S, 14 * S, 202 * S, 198 * S], fill=color)
    shine = Image.new("RGBA", im.size, (0, 0, 0, 0))   # soft shine, blended rather than painted over
    ImageDraw.Draw(shine).ellipse([44 * S, 26 * S, 150 * S, 76 * S], fill=(255, 255, 255, 70))
    im.alpha_composite(shine)
    draw_icon(d)
    save(shadowed(im, blur=6, offset=(0, 8)), name)


def icon_solo(d):   # one elf hat
    d.polygon([(70 * S, 150 * S), (110 * S, 55 * S), (150 * S, 150 * S)], fill=WHITE)
    d.rounded_rectangle([60 * S, 140 * S, 160 * S, 168 * S], radius=12 * S, fill=CREAM)
    d.ellipse([98 * S, 40 * S, 124 * S, 66 * S], fill=GOLD)


def icon_host(d):   # little workshop house with a star
    d.polygon([(55 * S, 110 * S), (110 * S, 58 * S), (165 * S, 110 * S)], fill=WHITE)
    d.rectangle([70 * S, 105 * S, 150 * S, 165 * S], fill=WHITE)
    d.rounded_rectangle([98 * S, 125 * S, 122 * S, 165 * S], radius=6 * S, fill=CHOC)
    d.regular_polygon((110 * S, 92 * S, 14 * S), 5, fill=GOLD)


def icon_join(d):   # arrow into a door
    d.rounded_rectangle([110 * S, 55 * S, 160 * S, 165 * S], radius=10 * S, fill=WHITE)
    d.ellipse([140 * S, 105 * S, 150 * S, 115 * S], fill=CHOC)
    d.polygon([(50 * S, 95 * S), (90 * S, 95 * S), (90 * S, 75 * S), (125 * S, 110 * S), (90 * S, 145 * S), (90 * S, 125 * S), (50 * S, 125 * S)], fill=GOLD, outline=CHOC, width=3 * S)


def icon_play(d):
    d.polygon([(85 * S, 60 * S), (165 * S, 110 * S), (85 * S, 160 * S)], fill=WHITE)


def keycap(name, label, w=90):
    im, d = canvas(w, 90)
    d.rounded_rectangle([4 * S, 10 * S, (w - 4) * S, 86 * S], radius=16 * S, fill=CHOC)
    d.rounded_rectangle([4 * S, 4 * S, (w - 4) * S, 74 * S], radius=16 * S, fill=CREAM, outline=CHOC, width=4 * S)
    f = ImageFont.truetype(FONT, (40 if len(label) == 1 else 26) * S)
    tw = d.textlength(label, font=f)
    d.text(((w * S - tw) / 2, 14 * S), label, font=f, fill=CHOC)
    save(im, name)


def mouse(name, side):
    im, d = canvas(80, 110)
    d.rounded_rectangle([8 * S, 6 * S, 72 * S, 104 * S], radius=32 * S, fill=CREAM, outline=CHOC, width=5 * S)
    d.line([(40 * S, 8 * S), (40 * S, 48 * S)], fill=CHOC, width=4 * S)
    d.line([(10 * S, 48 * S), (70 * S, 48 * S)], fill=CHOC, width=4 * S)
    box = [10 * S, 10 * S, 38 * S, 46 * S] if side == "L" else [42 * S, 10 * S, 70 * S, 46 * S]
    d.rounded_rectangle(box, radius=10 * S, fill=GOLD)
    save(im, name)


def garland():
    """Draped pine garland with baubles, tiles horizontally across the top of the screen."""
    w, h = 512, 120
    im, d = canvas(w, h)
    for i in range(70):
        t = i / 69
        x = t * w * S
        y = (30 + 40 * math.sin(t * math.pi)) * S
        r = rng.uniform(18, 26) * S
        d.ellipse([x - r, y - r, x + r, y + r], fill=PINE if i % 3 else GREEN)
    for i, t in enumerate((0.15, 0.38, 0.62, 0.85)):
        x = t * w * S
        y = (30 + 40 * math.sin(t * math.pi) + 30) * S
        d.line([(x, y - 30 * S), (x, y - 12 * S)], fill=GOLD, width=3 * S)
        d.ellipse([x - 16 * S, y - 14 * S, x + 16 * S, y + 18 * S], fill=[RED, GOLD, C("5868C0"), RED][i], outline=CHOC, width=3 * S)
        d.ellipse([x - 9 * S, y - 8 * S, x - 2 * S, y - 1 * S], fill=(255, 255, 255, 140))
    save(im, "T_Garland.png")


def snowflake():
    im, d = canvas(64, 64)
    c = 32 * S
    for k in range(6):
        a = k * math.pi / 3
        ex, ey = c + math.cos(a) * 26 * S, c + math.sin(a) * 26 * S
        d.line([(c, c), (ex, ey)], fill=WHITE, width=4 * S)
        for f in (0.55, 0.8):
            bx, by = c + math.cos(a) * 26 * S * f, c + math.sin(a) * 26 * S * f
            for s_ in (-1, 1):
                b = a + s_ * 0.7
                d.line([(bx, by), (bx + math.cos(b) * 8 * S, by + math.sin(b) * 8 * S)], fill=WHITE, width=3 * S)
    save(im, "T_Snowflake.png")


def hourglass():
    im, d = canvas(96, 120)
    d.rounded_rectangle([12 * S, 4 * S, 84 * S, 18 * S], radius=6 * S, fill=CHOC)
    d.rounded_rectangle([12 * S, 102 * S, 84 * S, 116 * S], radius=6 * S, fill=CHOC)
    d.polygon([(20 * S, 18 * S), (76 * S, 18 * S), (52 * S, 60 * S), (76 * S, 102 * S), (20 * S, 102 * S), (44 * S, 60 * S)], fill=CREAM, outline=CHOC, width=4 * S)
    d.polygon([(30 * S, 30 * S), (66 * S, 30 * S), (48 * S, 56 * S)], fill=GOLD)
    d.polygon([(48 * S, 72 * S), (68 * S, 98 * S), (28 * S, 98 * S)], fill=GOLD)
    save(im, "T_Hourglass.png")


def gift_tile():
    """A wrapped box face for the join-code letters."""
    im, d = canvas(140, 150)
    d.rounded_rectangle([6 * S, 20 * S, 134 * S, 144 * S], radius=18 * S, fill=CHOC)
    d.rounded_rectangle([6 * S, 14 * S, 134 * S, 136 * S], radius=18 * S, fill=RED)
    d.rectangle([60 * S, 14 * S, 80 * S, 136 * S], fill=GOLD)
    d.ellipse([40 * S, 0, 72 * S, 26 * S], outline=GOLD, width=7 * S)
    d.ellipse([68 * S, 0, 100 * S, 26 * S], outline=GOLD, width=7 * S)
    d.rounded_rectangle([26 * S, 44 * S, 114 * S, 120 * S], radius=14 * S, fill=CREAM, outline=CHOC, width=4 * S)
    save(im, "T_GiftTile.png")


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    logo()
    round_button("T_Btn_Solo.png", GREEN, icon_solo)
    round_button("T_Btn_Host.png", RED, icon_host)
    round_button("T_Btn_Join.png", C("D08F4E"), icon_join)
    round_button("T_Btn_Play.png", GREEN, icon_play)
    for k in "WASDE":
        keycap(f"T_Key_{k}.png", k)
    keycap("T_Key_Space.png", "SPACE", w=200)
    mouse("T_Mouse_L.png", "L")
    mouse("T_Mouse_R.png", "R")
    garland()
    snowflake()
    hourglass()
    gift_tile()


# ---------------------------------------------------------------- mini-game panels and belt
def fix_panel():
    """Tin fix-it panel: rounded metal plate, hazard stripes on top, rivets in the corners."""
    w, h = 900, 640
    im, d = canvas(w, h)
    d.rounded_rectangle([6 * S, 16 * S, (w - 6) * S, (h - 4) * S], radius=50 * S, fill=CHOC)
    d.rounded_rectangle([6 * S, 6 * S, (w - 6) * S, (h - 14) * S], radius=50 * S, fill=C("9FB4C2"), outline=CHOC, width=8 * S)
    d.rounded_rectangle([40 * S, 110 * S, (w - 40) * S, (h - 50) * S], radius=30 * S, fill=C("2C3242"), outline=CHOC, width=6 * S)
    stripe = Image.new("RGBA", im.size, (0, 0, 0, 0))
    sd = ImageDraw.Draw(stripe)
    for x in range(-200 * S, w * S, 60 * S):
        sd.polygon([(x, 30 * S), (x + 30 * S, 30 * S), (x + 80 * S, 85 * S), (x + 50 * S, 85 * S)], fill=C("F5C542"))
    mask = Image.new("L", im.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle([40 * S, 30 * S, (w - 40) * S, 85 * S], radius=14 * S, fill=255)
    band = Image.new("RGBA", im.size, (0, 0, 0, 0))
    ImageDraw.Draw(band).rounded_rectangle([40 * S, 30 * S, (w - 40) * S, 85 * S], radius=14 * S, fill=C("2A3048"))
    im.alpha_composite(Image.composite(band, Image.new("RGBA", im.size, (0, 0, 0, 0)), mask))
    im.alpha_composite(Image.composite(stripe, Image.new("RGBA", im.size, (0, 0, 0, 0)), mask))
    d.rounded_rectangle([40 * S, 30 * S, (w - 40) * S, 85 * S], radius=14 * S, outline=CHOC, width=5 * S)
    for cx, cy in ((26, 26), (w - 26, 26), (26, h - 34), (w - 26, h - 34)):
        d.ellipse([(cx - 9) * S, (cy - 9) * S, (cx + 9) * S, (cy + 9) * S], fill=C("D8E2E8"), outline=CHOC, width=3 * S)
    save(shadowed(im, blur=10), "T_FixPanel.png")


def socket():
    im, d = canvas(120, 120)
    d.ellipse([6 * S, 6 * S, 114 * S, 114 * S], fill=CHOC)
    d.ellipse([14 * S, 14 * S, 106 * S, 106 * S], fill=C("D8E2E8"))
    d.ellipse([30 * S, 30 * S, 90 * S, 90 * S], fill=C("1A1F2B"))
    save(im, "T_Socket.png")


def plug():
    """White plug head; tinted by the wire colour in Unity."""
    im, d = canvas(120, 120)
    d.rounded_rectangle([10 * S, 22 * S, 110 * S, 98 * S], radius=26 * S, fill=CHOC)
    d.rounded_rectangle([16 * S, 26 * S, 104 * S, 90 * S], radius=22 * S, fill=WHITE)
    d.rounded_rectangle([30 * S, 34 * S, 70 * S, 46 * S], radius=6 * S, fill=(255, 255, 255, 255))
    save(im, "T_Plug.png")


def shapes():
    """Colour-blind helpers drawn on each socket pair: circle, star, square, triangle."""
    for name, draw in (
        ("Circle", lambda d: d.ellipse([12 * S, 12 * S, 52 * S, 52 * S], fill=WHITE)),
        ("Star", lambda d: d.regular_polygon((32 * S, 34 * S, 24 * S), 5, fill=WHITE)),
        ("Square", lambda d: d.rounded_rectangle([12 * S, 12 * S, 52 * S, 52 * S], radius=6 * S, fill=WHITE)),
        ("Triangle", lambda d: d.polygon([(32 * S, 8 * S), (56 * S, 54 * S), (8 * S, 54 * S)], fill=WHITE)),
    ):
        im, d = canvas(64, 64)
        draw(d)
        save(im, f"T_Shape_{name}.png")


def gear():
    """Chunky cog for the Unjam mini-game (tinted in Unity)."""
    im, d = canvas(200, 200)
    c = 100 * S
    pts = []
    for i in range(48):
        a = i / 48 * math.tau
        r = (86 if (i // 3) % 2 == 0 else 68) * S
        pts.append((c + math.cos(a) * r, c + math.sin(a) * r))
    d.polygon(pts, fill=CHOC)
    pts2 = [(c + (x - c) * 0.9, c + (y - c) * 0.9) for x, y in pts]
    d.polygon(pts2, fill=WHITE)
    d.ellipse([c - 26 * S, c - 26 * S, c + 26 * S, c + 26 * S], fill=CHOC)
    d.ellipse([c - 16 * S, c - 16 * S, c + 16 * S, c + 16 * S], fill=C("D8E2E8"))
    save(im, "T_Gear.png")


def belt_texture():
    """Rubber belt surface with raised chevron cleats; tiles along V so it can scroll."""
    w = h = 256
    im = Image.new("RGB", (w, h), (0x2C, 0x32, 0x42))
    d = ImageDraw.Draw(im)
    for y in range(0, h, 64):
        d.line([(20, y + 40), (w // 2, y + 12), (w - 20, y + 40)], fill=(0x46, 0x50, 0x66), width=14, joint="curve")
        d.line([(20, y + 46), (w // 2, y + 18), (w - 20, y + 46)], fill=(0x1E, 0x23, 0x2F), width=4)
    for x in (6, w - 6):
        d.line([(x, 0), (x, h)], fill=(0x1E, 0x23, 0x2F), width=6)
    im.save(os.path.join(OUT, "..", "Textures", "T_Belt.png"))
    print("T_Belt.png")


if __name__ == "__main__" and len(sys.argv) > 2 and sys.argv[2] == "minigames":
    fix_panel(); socket(); plug(); shapes(); gear(); belt_texture()
