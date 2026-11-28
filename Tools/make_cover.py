"""itch.io cover: downsizes Screenshots/cover_raw.png (1260x1000 from ArtReview.Cover) to 630x500 and adds the logo.

Run from the ElfWorkshop folder:  python Tools/make_cover.py
The logo text is rasterized into the image (no font file ships with the game).
"""
from PIL import Image, ImageDraw, ImageFont

CREAM, CHOC, GOLD = (0xF1, 0xE3, 0xC8), (0x6B, 0x3E, 0x26), (0xF5, 0xC5, 0x42)  # Palette.Walls, ElfLeather, Accent
FONT = r"C:\Windows\Fonts\ARLRDBD.TTF"  # rounded and chunky, close to the Fredoka look in ART_DIRECTION §7


def logo(img, text, size, y, fill, stroke):
    d = ImageDraw.Draw(img)
    f = ImageFont.truetype(FONT, size)
    w = d.textlength(text, font=f)
    d.text(((img.width - w) / 2, y), text, font=f, fill=fill, stroke_width=max(3, size // 10), stroke_fill=stroke)


if __name__ == "__main__":
    big = Image.open("Screenshots/cover_raw.png").convert("RGB")
    assert big.size == (1260, 1000), f"expected the 2x render, got {big.size}"
    logo(big, "ELF WORKSHOP", 128, 40, CREAM, CHOC)
    logo(big, "wrap it before Santa shakes it", 48, 190, GOLD, CHOC)
    big.resize((630, 500), Image.LANCZOS).save("Screenshots/itch_cover.png")
    print("Screenshots/itch_cover.png 630x500")
