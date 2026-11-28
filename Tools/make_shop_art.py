"""Economy art: coin, quota bar, "Christmas is cancelled" screen art, shop cards and item icons, inventory slot,
Santa's hat and letter for the TV (Santa himself is never shown). Run from ElfWorkshop:
    python Tools/make_shop_art.py <ui_out_dir>
"""
import math, os, sys
sys.path.insert(0, os.path.dirname(__file__))
import make_ui_art as ui
from make_ui_art import S, C, canvas, shadowed, holly, CREAM, CHOC, RED, GREEN, GOLD, WHITE
from PIL import Image, ImageDraw, ImageFilter

OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join("Assets", "Art", "UI")
ui.OUT = OUT
BLUE, SKY, TIN, NAVY, CARAMEL = C("3A86FF"), C("4FA3D9"), C("9FB4C2"), C("232B42"), C("D08F4E")
DGOLD = C("C9962A")
save = ui.save


def star_pts(cx, cy, ro, ri, rot=0.0):
    return [(cx + math.cos(-math.pi / 2 + rot + i * math.pi / 5) * (ro if i % 2 == 0 else ri),
             cy + math.sin(-math.pi / 2 + rot + i * math.pi / 5) * (ro if i % 2 == 0 else ri)) for i in range(10)]


def coin():
    im, d = canvas(128, 128)
    d.ellipse([6 * S, 10 * S, 122 * S, 126 * S], fill=CHOC)
    d.ellipse([6 * S, 4 * S, 122 * S, 118 * S], fill=DGOLD)
    d.ellipse([16 * S, 12 * S, 112 * S, 108 * S], fill=GOLD)
    d.polygon(star_pts(64 * S, 62 * S, 30 * S, 13 * S), fill=DGOLD)
    d.arc([22 * S, 18 * S, 106 * S, 102 * S], 200, 280, fill=(255, 255, 255, 180), width=6 * S)
    save(im, "T_Coin.png")


def quota_frame():
    """9-slice candy-cane frame for the team quota bar (border 40 px on a 160 px tile)."""
    w, h = 160, 96
    im, d = canvas(w, h)
    stripes = Image.new("RGBA", im.size, (0, 0, 0, 0))
    sd = ImageDraw.Draw(stripes)
    for x in range(-h * S, w * S, 24 * S):
        sd.polygon([(x, 0), (x + 12 * S, 0), (x + 12 * S + h * S, h * S), (x + h * S, h * S)], fill=RED)
    d.rounded_rectangle([0, 0, w * S - 1, h * S - 1], radius=44 * S, fill=CHOC)
    d.rounded_rectangle([5 * S, 5 * S, (w - 5) * S, (h - 5) * S], radius=40 * S, fill=CREAM)
    mask = Image.new("L", im.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle([5 * S, 5 * S, (w - 5) * S, (h - 5) * S], radius=40 * S, fill=255)
    ImageDraw.Draw(mask).rounded_rectangle([18 * S, 18 * S, (w - 18) * S, (h - 18) * S], radius=28 * S, fill=0)
    im.alpha_composite(Image.composite(stripes, Image.new("RGBA", im.size, (0, 0, 0, 0)), mask))
    d.rounded_rectangle([18 * S, 18 * S, (w - 18) * S, (h - 18) * S], radius=28 * S, fill=C("3A2A20"), outline=CHOC, width=3 * S)
    save(im, "T_QuotaFrame.png")
    im, d = canvas(64, 64)   # the fill: gold with a soft top shine, 9-slice border 24
    d.rounded_rectangle([0, 0, 64 * S - 1, 64 * S - 1], radius=26 * S, fill=GOLD)
    d.rounded_rectangle([6 * S, 6 * S, 58 * S, 24 * S], radius=10 * S, fill=(255, 240, 190, 200))
    save(im, "T_QuotaFill.png")


def droopy_hat():
    """The fail screen: Santa's hat, flopped and sad, with a tear (no Santa)."""
    im, d = canvas(420, 360)
    d.ellipse([60 * S, 300 * S, 360 * S, 350 * S], fill=(0, 0, 0, 60))
    hat = [(70, 270), (130, 150), (210, 110), (300, 140), (350, 230), (372, 300), (340, 300), (300, 230), (240, 200), (330, 270)]
    d.polygon([(x * S, y * S) for x, y in [(60, 280), (120, 150), (210, 105), (300, 135), (345, 215), (360, 290), (300, 250), (300, 280)]], fill=RED, outline=CHOC, width=6 * S)
    d.rounded_rectangle([44 * S, 250 * S, 330 * S, 312 * S], radius=30 * S, fill=WHITE, outline=CHOC, width=6 * S)
    d.ellipse([330 * S, 266 * S, 390 * S, 326 * S], fill=WHITE, outline=CHOC, width=6 * S)
    for (x, y) in ((150, 196), (230, 186)):   # closed sad eyes on the hat
        d.arc([(x - 20) * S, (y - 6) * S, (x + 20) * S, (y + 22) * S], 200, 340, fill=CHOC, width=6 * S)
    d.polygon([(250 * S, 212 * S), (262 * S, 238 * S), (238 * S, 238 * S)], fill=SKY)
    d.ellipse([236 * S, 228 * S, 264 * S, 258 * S], fill=SKY, outline=CHOC, width=3 * S)
    save(shadowed(im), "T_SadHat.png")


def broken_bauble():
    im, d = canvas(160, 160)
    d.ellipse([20 * S, 34 * S, 140 * S, 154 * S], fill=GREEN, outline=CHOC, width=5 * S)
    d.rectangle([66 * S, 18 * S, 94 * S, 38 * S], fill=GOLD, outline=CHOC, width=4 * S)
    d.line([(52 * S, 70 * S), (80 * S, 96 * S), (66 * S, 118 * S), (96 * S, 140 * S)], fill=CHOC, width=6 * S)
    d.ellipse([44 * S, 52 * S, 70 * S, 74 * S], fill=(255, 255, 255, 150))
    save(im, "T_BrokenBauble.png")


def shop_card():
    """Catalog page: cream card, a round plate for the icon, a price tag notch at the bottom."""
    w, h = 360, 480
    im, d = canvas(w, h)
    d.rounded_rectangle([10 * S, 16 * S, (w - 10) * S, (h - 4) * S], radius=36 * S, fill=CHOC)
    d.rounded_rectangle([14 * S, 10 * S, (w - 14) * S, (h - 12) * S], radius=32 * S, fill=CREAM, outline=CHOC, width=6 * S)
    d.ellipse([70 * S, 40 * S, (w - 70) * S, 260 * S], fill=C("FFF4D6"), outline=C("E2D2B0"), width=4 * S)
    for x in range(30, w - 30, 24):   # stitched edge, like a felt catalog
        d.line([(x * S, 24 * S), ((x + 12) * S, 24 * S)], fill=C("D8C3A0"), width=3 * S)
    holly(d, 40 * S, 42 * S, 44 * S)
    save(shadowed(im, blur=7), "T_ShopCard.png")


def item(name, draw):
    im, d = canvas(220, 220)
    draw(im, d)
    save(im, f"T_Item_{name}.png")


def it_bigroll(im, d):
    d.rounded_rectangle([30 * S, 70 * S, 190 * S, 160 * S], radius=44 * S, fill=RED, outline=CHOC, width=5 * S)
    for x in range(40, 190, 28):
        d.line([(x * S, 72 * S), ((x + 22) * S, 158 * S)], fill=CREAM, width=9 * S)
    d.rounded_rectangle([30 * S, 70 * S, 190 * S, 160 * S], radius=44 * S, outline=CHOC, width=5 * S)
    d.ellipse([160 * S, 70 * S, 205 * S, 160 * S], fill=CREAM, outline=CHOC, width=5 * S)
    d.ellipse([174 * S, 100 * S, 192 * S, 130 * S], fill=CARAMEL)
    d.polygon([(40 * S, 150 * S), (40 * S, 200 * S), (80 * S, 186 * S), (70 * S, 150 * S)], fill=RED, outline=CHOC)


def it_tapegun(im, d):
    d.rounded_rectangle([70 * S, 120 * S, 110 * S, 200 * S], radius=12 * S, fill=CHOC)
    d.rounded_rectangle([50 * S, 80 * S, 180 * S, 130 * S], radius=16 * S, fill=RED, outline=CHOC, width=5 * S)
    d.ellipse([90 * S, 30 * S, 170 * S, 110 * S], fill=C("F3E9C8"), outline=CHOC, width=5 * S)
    d.ellipse([115 * S, 55 * S, 145 * S, 85 * S], fill=CARAMEL, outline=CHOC, width=3 * S)
    d.polygon([(180 * S, 100 * S), (205 * S, 112 * S), (180 * S, 124 * S)], fill=TIN, outline=CHOC)


def it_hotglue(im, d):
    d.rounded_rectangle([60 * S, 130 * S, 100 * S, 205 * S], radius=12 * S, fill=CHOC)
    d.rounded_rectangle([40 * S, 80 * S, 170 * S, 140 * S], radius=22 * S, fill=GOLD, outline=CHOC, width=5 * S)
    d.polygon([(170 * S, 100 * S), (205 * S, 110 * S), (170 * S, 120 * S)], fill=TIN, outline=CHOC)
    d.rounded_rectangle([10 * S, 98 * S, 44 * S, 122 * S], radius=8 * S, fill=WHITE, outline=CHOC, width=3 * S)
    d.ellipse([196 * S, 118 * S, 214 * S, 140 * S], fill=C("FFF1B8"), outline=CHOC, width=2 * S)   # glue drop


def it_scanner(im, d):
    d.ellipse([30 * S, 30 * S, 150 * S, 150 * S], fill=C("BFE0F2"), outline=CHOC, width=8 * S)
    d.line([(60 * S, 70 * S), (90 * S, 96 * S), (78 * S, 118 * S)], fill=RED, width=6 * S)   # a glowing weak spot
    d.ellipse([84 * S, 88 * S, 98 * S, 102 * S], fill=RED)
    d.line([(140 * S, 140 * S), (200 * S, 200 * S)], fill=CHOC, width=24 * S)
    d.line([(140 * S, 140 * S), (196 * S, 196 * S)], fill=CARAMEL, width=14 * S)


def inv_slot():
    im, d = canvas(120, 120)
    d.rounded_rectangle([4 * S, 8 * S, 116 * S, 118 * S], radius=26 * S, fill=CHOC)
    d.rounded_rectangle([4 * S, 4 * S, 116 * S, 112 * S], radius=26 * S, fill=CREAM, outline=CHOC, width=5 * S)
    d.rounded_rectangle([14 * S, 14 * S, 106 * S, 102 * S], radius=18 * S, outline=C("D8C3A0"), width=3 * S)
    save(im, "T_InvSlot.png")


def santa_letter():
    """For the TV: Santa is only a hat and a letter, never a body."""
    im, d = canvas(200, 160)
    d.rounded_rectangle([10 * S, 40 * S, 190 * S, 150 * S], radius=10 * S, fill=CREAM, outline=CHOC, width=5 * S)
    d.line([(10 * S, 42 * S), (100 * S, 100 * S), (190 * S, 42 * S)], fill=CHOC, width=5 * S)
    d.ellipse([84 * S, 86 * S, 116 * S, 118 * S], fill=RED, outline=CHOC, width=3 * S)   # wax seal
    d.polygon([(60 * S, 40 * S), (100 * S, 0), (150 * S, 28 * S), (120 * S, 40 * S)], fill=RED, outline=CHOC, width=4 * S)   # little hat on top
    d.rounded_rectangle([54 * S, 32 * S, 132 * S, 48 * S], radius=8 * S, fill=WHITE, outline=CHOC, width=3 * S)
    d.ellipse([140 * S, 18 * S, 164 * S, 42 * S], fill=WHITE, outline=CHOC, width=3 * S)
    save(im, "T_SantaLetter.png")


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    coin(); quota_frame(); droopy_hat(); broken_bauble(); shop_card(); inv_slot(); santa_letter()
    for n, f in (("BigRoll", it_bigroll), ("TapeGun", it_tapegun), ("HotGlue", it_hotglue), ("StressScanner", it_scanner)):
        item(n, f)
