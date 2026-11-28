"""Co-op booster art: emote bubbles, award card + award icons, and the soft snow flake.

Run from ElfWorkshop:  python Tools/make_coop_art.py <ui_out_dir>
(The flake goes to <ui_out_dir>/../Textures.) Reuses the drawing helpers in make_ui_art.py.
"""
import math, os, sys
sys.path.insert(0, os.path.dirname(__file__))
import make_ui_art as ui
from make_ui_art import S, C, canvas, shadowed, holly, CREAM, CHOC, RED, GREEN, GOLD, WHITE
from PIL import Image, ImageDraw, ImageFilter

OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join("Assets", "Art", "UI")
ui.OUT = OUT
BLUE, SKY, YEL, TIN = C("3A86FF"), C("4FA3D9"), C("FFE15A"), C("9FB4C2")


def save(im, name):
    ui.save(im, name)


def snow_soft():
    im, d = canvas(64, 64)
    glow = Image.new("RGBA", im.size, (0, 0, 0, 0))
    ImageDraw.Draw(glow).ellipse([12 * S, 12 * S, 52 * S, 52 * S], fill=(255, 255, 255, 255))
    im.alpha_composite(glow.filter(ImageFilter.GaussianBlur(7 * S)))
    d.ellipse([22 * S, 22 * S, 42 * S, 42 * S], fill=WHITE)
    path = os.path.join(OUT, "..", "Textures", "T_SnowSoft.png")
    im.resize((64, 64), Image.LANCZOS).save(path)
    print("T_SnowSoft.png")


def bubble(name, rim, draw_icon):
    """Speech bubble with a tail and a coloured rim; the icon reads at 48 px."""
    im, d = canvas(160, 160)
    d.rounded_rectangle([8 * S, 8 * S, 152 * S, 128 * S], radius=40 * S, fill=CHOC)
    d.polygon([(52 * S, 120 * S), (80 * S, 156 * S), (92 * S, 120 * S)], fill=CHOC)
    d.rounded_rectangle([14 * S, 14 * S, 146 * S, 122 * S], radius=34 * S, fill=CREAM)
    d.polygon([(60 * S, 116 * S), (79 * S, 146 * S), (86 * S, 116 * S)], fill=CREAM)
    d.rounded_rectangle([14 * S, 14 * S, 146 * S, 122 * S], radius=34 * S, outline=rim, width=6 * S)
    draw_icon(d)
    save(shadowed(im, blur=5, offset=(0, 5)), name)


def emo_help(d):   # elf hat with two waving arms
    for sx in (-1, 1):
        x = 80 + sx * 44
        d.line([(80 * S + sx * 22 * S, 86 * S), (x * S, 46 * S)], fill=CHOC, width=10 * S)
        d.ellipse([(x - 12) * S, 32 * S, (x + 12) * S, 56 * S], fill=CHOC)
    d.polygon([(62 * S, 96 * S), (80 * S, 40 * S), (98 * S, 96 * S)], fill=GREEN, outline=CHOC, width=3 * S)
    d.rounded_rectangle([54 * S, 90 * S, 106 * S, 104 * S], radius=6 * S, fill=RED, outline=CHOC, width=3 * S)
    d.ellipse([72 * S, 30 * S, 88 * S, 46 * S], fill=GOLD, outline=CHOC, width=2 * S)


def emo_here(d):   # fat pointing arrow
    d.polygon([(28 * S, 56 * S), (90 * S, 56 * S), (90 * S, 34 * S), (134 * S, 68 * S), (90 * S, 102 * S), (90 * S, 80 * S), (28 * S, 80 * S)], fill=BLUE, outline=CHOC, width=4 * S)


def star_pts(cx, cy, ro, ri):
    pts = []
    for i in range(10):
        a = -math.pi / 2 + i * math.pi / 5
        r = ro if i % 2 == 0 else ri
        pts.append((cx + math.cos(a) * r, cy + math.sin(a) * r))
    return pts


def emo_nice(d):   # star with a sparkle
    d.polygon(star_pts(80 * S, 72 * S, 46 * S, 20 * S), fill=GOLD, outline=CHOC, width=4 * S)
    d.line([(126 * S, 24 * S), (126 * S, 46 * S)], fill=GOLD, width=5 * S)
    d.line([(115 * S, 35 * S), (137 * S, 35 * S)], fill=GOLD, width=5 * S)


def emo_oops(d):   # big sweat drop
    d.polygon([(80 * S, 24 * S), (112 * S, 74 * S), (48 * S, 74 * S)], fill=SKY)
    d.ellipse([48 * S, 50 * S, 112 * S, 108 * S], fill=SKY, outline=CHOC, width=4 * S)
    d.line([(80 * S, 24 * S), (49 * S, 76 * S)], fill=CHOC, width=4 * S)
    d.line([(80 * S, 24 * S), (111 * S, 76 * S)], fill=CHOC, width=4 * S)
    d.ellipse([62 * S, 64 * S, 74 * S, 80 * S], fill=(255, 255, 255, 210))


def award_card():
    """Gift-tag award card: cream tag, red ribbon banner for the title, tag hole with string, holly."""
    w, h = 520, 640
    im, d = canvas(w, h)
    d.rounded_rectangle([20 * S, 40 * S, (w - 20) * S, (h - 10) * S], radius=40 * S, fill=CHOC)
    d.rounded_rectangle([26 * S, 34 * S, (w - 26) * S, (h - 18) * S], radius=36 * S, fill=CREAM, outline=CHOC, width=6 * S)
    d.line([((w // 2) * S, 0), ((w // 2) * S, 64 * S)], fill=RED, width=6 * S)
    d.ellipse([(w // 2 - 22) * S, 52 * S, (w // 2 + 22) * S, 96 * S], fill=CHOC)
    d.ellipse([(w // 2 - 13) * S, 61 * S, (w // 2 + 13) * S, 87 * S], fill=C("E2D2B0"))
    ry = 300
    for side in (1, -1):   # ribbon tails
        x0 = 4 if side > 0 else w - 4
        d.polygon([(x0 * S, (ry - 46) * S), ((x0 + side * 56) * S, (ry - 46) * S), ((x0 + side * 36) * S, ry * S), ((x0 + side * 56) * S, (ry + 46) * S), (x0 * S, (ry + 46) * S)], fill=C("A82E31"))
    d.rounded_rectangle([40 * S, (ry - 56) * S, (w - 40) * S, (ry + 40) * S], radius=12 * S, fill=RED, outline=CHOC, width=5 * S)
    holly(d, 76 * S, (h - 64) * S, 60 * S)
    save(shadowed(im, blur=8), "T_AwardCard.png")


def plate(draw):
    im, d = canvas(200, 200)
    d.ellipse([10 * S, 10 * S, 190 * S, 190 * S], fill=CHOC)
    d.ellipse([18 * S, 14 * S, 182 * S, 178 * S], fill=C("FFF4D6"))
    draw(im, d)
    return im


def aw_butter(im, d):   # a block slipping out of a mitten, sweat drops
    d.ellipse([60 * S, 112 * S, 140 * S, 166 * S], fill=CHOC)
    d.rounded_rectangle([70 * S, 40 * S, 128 * S, 98 * S], radius=12 * S, fill=YEL, outline=CHOC, width=4 * S)
    for x in (52, 140):
        d.line([(x * S, 56 * S), (x * S, 86 * S)], fill=SKY, width=6 * S)


def aw_fixer(im, d):    # wrench over a gear
    d.regular_polygon((100 * S, 96 * S, 54 * S), 8, fill=TIN, outline=CHOC, width=4 * S)
    d.ellipse([82 * S, 78 * S, 118 * S, 114 * S], fill=C("FFF4D6"), outline=CHOC, width=4 * S)
    d.line([(52 * S, 150 * S), (138 * S, 60 * S)], fill=RED, width=16 * S)
    d.ellipse([124 * S, 38 * S, 162 * S, 76 * S], outline=RED, width=11 * S)


def aw_goblin(im, d):   # pile of crumpled paper
    for x, y, r in ((70, 122, 34), (124, 120, 38), (96, 86, 32), (132, 80, 24)):
        d.ellipse([(x - r) * S, (y - r) * S, (x + r) * S, (y + r) * S], fill=RED, outline=CHOC, width=4 * S)
        d.line([((x - r // 2) * S, (y - 4) * S), ((x + r // 2) * S, (y + 6) * S)], fill=CREAM, width=5 * S)


def aw_neat(im, d):     # crisp gift with a sparkle
    d.rectangle([56 * S, 74 * S, 144 * S, 152 * S], fill=GREEN, outline=CHOC, width=4 * S)
    d.rectangle([92 * S, 74 * S, 108 * S, 152 * S], fill=GOLD)
    d.ellipse([70 * S, 46 * S, 100 * S, 76 * S], outline=GOLD, width=8 * S)
    d.ellipse([100 * S, 46 * S, 130 * S, 76 * S], outline=GOLD, width=8 * S)
    d.line([(158 * S, 38 * S), (158 * S, 70 * S)], fill=GOLD, width=5 * S)
    d.line([(142 * S, 54 * S), (174 * S, 54 * S)], fill=GOLD, width=5 * S)


def aw_speed(im, d):    # stopwatch with speed lines
    d.rectangle([98 * S, 34 * S, 118 * S, 52 * S], fill=CHOC)
    d.ellipse([62 * S, 50 * S, 158 * S, 146 * S], fill=WHITE, outline=CHOC, width=6 * S)
    d.line([(110 * S, 98 * S), (110 * S, 68 * S)], fill=RED, width=6 * S)
    d.line([(110 * S, 98 * S), (132 * S, 98 * S)], fill=CHOC, width=6 * S)
    for y in (76, 98, 120):
        d.line([(24 * S, y * S), (56 * S, y * S)], fill=BLUE, width=6 * S)


def aw_cane(im, d):     # candy cane
    cane = Image.new("RGBA", im.size, (0, 0, 0, 0))
    cd = ImageDraw.Draw(cane)
    cd.line([(112 * S, 166 * S), (112 * S, 70 * S)], fill=CHOC, width=34 * S)
    cd.arc([56 * S, 26 * S, 126 * S, 106 * S], 180, 360, fill=CHOC, width=34 * S)
    cd.line([(112 * S, 166 * S), (112 * S, 70 * S)], fill=WHITE, width=24 * S)
    cd.arc([61 * S, 31 * S, 121 * S, 101 * S], 180, 360, fill=WHITE, width=24 * S)
    for y in range(80, 164, 20):
        cd.line([(101 * S, (y + 9) * S), (123 * S, y * S)], fill=RED, width=8 * S)
    im.alpha_composite(cane)


def aw_chat(im, d):     # two overlapping speech bubbles
    d.rounded_rectangle([34 * S, 44 * S, 128 * S, 110 * S], radius=26 * S, fill=BLUE, outline=CHOC, width=4 * S)
    d.polygon([(54 * S, 106 * S), (48 * S, 130 * S), (76 * S, 108 * S)], fill=BLUE)
    d.rounded_rectangle([82 * S, 90 * S, 170 * S, 150 * S], radius=24 * S, fill=GOLD, outline=CHOC, width=4 * S)
    d.polygon([(148 * S, 146 * S), (158 * S, 168 * S), (132 * S, 148 * S)], fill=GOLD)
    for x in (60, 82, 104):
        d.ellipse([(x - 6) * S, 71 * S, (x + 6) * S, 83 * S], fill=WHITE)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    snow_soft()
    bubble("T_Emote_Help.png", RED, emo_help)
    bubble("T_Emote_Here.png", BLUE, emo_here)
    bubble("T_Emote_Nice.png", GOLD, emo_nice)
    bubble("T_Emote_Oops.png", SKY, emo_oops)
    award_card()
    for nm, fn in (("Butterfingers", aw_butter), ("Fixer", aw_fixer), ("PaperGoblin", aw_goblin), ("NeatFreak", aw_neat),
                   ("SpeedElf", aw_speed), ("CandyCaneHunter", aw_cane), ("Chatterbox", aw_chat)):
        save(plate(fn), f"T_Award_{nm}.png")
