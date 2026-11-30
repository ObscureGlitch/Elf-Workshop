"""Composite the game icon, favicon and itch cover from AgentScripts/Icon.cs passes (Pillow).
Background = the real scene blurred into bokeh; hero = the sharp elf + gift (mask pass on magenta) with a chunky outline
so it reads at 64 px; candy-cane rim on the icon; the title-screen logo on the cover.
Run from ElfWorkshop:  python Tools/make_icon.py"""
import os
from PIL import Image, ImageDraw, ImageFilter, ImageChops, ImageEnhance

S = "Screenshots"
INK = (74, 38, 20)   # chocolate outline, the UI's shadow colour


def hero_mask(path):
    m = Image.open(path).convert("RGB")
    r, g, b = m.split()
    # magenta = (255,0,255): anything with green above a little, or red/blue not both maxed, is hero
    key = ImageChops.lighter(g.point(lambda v: 255 if v > 40 else 0),
                             ImageChops.invert(ImageChops.multiply(r.point(lambda v: 255 if v > 215 else 0), b.point(lambda v: 255 if v > 215 else 0))))
    return key.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(1.2))


def compose(name, blur, outline):
    full = Image.open(f"{S}/_{name}_full.png").convert("RGB")
    mask = hero_mask(f"{S}/_{name}_mask.png")
    bg = full.filter(ImageFilter.GaussianBlur(blur))
    bg = ImageEnhance.Brightness(bg).enhance(0.82)
    bg = ImageEnhance.Color(bg).enhance(1.15)
    halo = mask.filter(ImageFilter.MaxFilter(outline * 2 + 1)).filter(ImageFilter.GaussianBlur(1.5))
    out = Image.composite(Image.new("RGB", full.size, INK), bg, halo)
    hero = Image.open(f"{S}/_{name}_mask.png").convert("RGB")   # crisp pass: no bloom haze on the hero
    hero = ImageEnhance.Color(hero).enhance(1.1)
    out = Image.composite(hero, out, mask)
    return out


def vignette(im, strength=0.55):
    w, h = im.size
    v = Image.new("L", (w, h), 0)
    ImageDraw.Draw(v).ellipse([-w * 0.25, -h * 0.25, w * 1.25, h * 1.25], fill=255)
    v = v.filter(ImageFilter.GaussianBlur(w * 0.12))
    dark = ImageEnhance.Brightness(im).enhance(1 - strength)
    return Image.composite(im, dark, v)


def candy_rim(im, width, radius):
    w, h = im.size
    stripes = Image.new("RGB", (w, h), (236, 232, 222))
    d = ImageDraw.Draw(stripes)
    step = width * 1.6
    k = -h
    while k < w + h:
        d.polygon([(k, 0), (k + step / 2, 0), (k + step / 2 + h, h), (k + h, h)], fill=(208, 52, 52))
        k += step
    outer = Image.new("L", (w, h), 0)
    ImageDraw.Draw(outer).rounded_rectangle([0, 0, w - 1, h - 1], radius, fill=255)
    inner = Image.new("L", (w, h), 0)
    ImageDraw.Draw(inner).rounded_rectangle([width, width, w - 1 - width, h - 1 - width], max(4, radius - width), fill=255)
    ring = ImageChops.subtract(outer, inner)
    out = Image.composite(stripes, im, ring)
    ImageDraw.Draw(out).rounded_rectangle([width, width, w - 1 - width, h - 1 - width], max(4, radius - width), outline=INK, width=max(2, width // 6))
    alpha = outer
    out = out.convert("RGBA"); out.putalpha(alpha)
    return out


if __name__ == "__main__":
    ic = vignette(compose("icon", 16, 7), 0.45)
    ic = ic.resize((512, 512), Image.LANCZOS)
    ic = candy_rim(ic, 26, 96)
    ic.save(f"{S}/icon_512.png")
    for n in (256, 64):
        ic.resize((n, n), Image.LANCZOS).save(f"{S}/icon_{n}.png")
    ic.save(f"{S}/favicon.ico", sizes=[(16, 16), (32, 32), (48, 48)])

    cv = vignette(compose("cover", 12, 6), 0.4)
    logo = Image.open("Assets/Art/UI/T_Logo.png").convert("RGBA")
    lw = int(cv.width * 0.6)
    logo = logo.resize((lw, int(logo.height * lw / logo.width)), Image.LANCZOS).rotate(4, expand=True, resample=Image.BICUBIC)
    shadow = Image.new("RGBA", logo.size, INK + (0,)); shadow.putalpha(logo.split()[3].point(lambda a: a * 0.5))
    x, y = int(cv.width * 0.38), int(cv.height * 0.30)
    cv = cv.convert("RGBA")
    cv.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(6)), (x + 8, y + 12))
    cv.alpha_composite(logo, (x, y))
    cv.convert("RGB").resize((630, 500), Image.LANCZOS).save(f"{S}/itch_cover_v2.png")
    print("icon_512/256/64, favicon.ico, itch_cover_v2 written")
