"""Hand-made-looking detail textures (Pillow only). Run from ElfWorkshop:  python Tools/make_textures.py [out_dir]

They are near-white with darker detail, so the material color tints them (Unity _BaseColor x _BaseMap):
the palette stays in charge and the texture only adds grain, blotches and wear, which breaks the
"everything is the same smooth plastic" look. All tile seamlessly. Seeded, so reruns are identical.
"""
import math, os, random, sys
from PIL import Image, ImageDraw, ImageFilter

OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join("Assets", "Art", "Textures")
N = 512   # 1 tile per metre in Unity (kit cube-projects MT_ UVs at 1 m): 512 px/m, crisp at 1080p
rng = random.Random(11)


def tile_noise(n, cells, seed):
    """Smooth value noise that wraps at the edges (seamless)."""
    r = random.Random(seed)
    grid = [[r.random() for _ in range(cells)] for _ in range(cells)]
    img = Image.new("L", (n, n))
    px = img.load()
    for y in range(n):
        for x in range(n):
            fx, fy = x / n * cells, y / n * cells
            x0, y0 = int(fx), int(fy)
            tx, ty = fx - x0, fy - y0
            tx, ty = tx * tx * (3 - 2 * tx), ty * ty * (3 - 2 * ty)
            a = grid[y0 % cells][x0 % cells]; b = grid[y0 % cells][(x0 + 1) % cells]
            c = grid[(y0 + 1) % cells][x0 % cells]; d = grid[(y0 + 1) % cells][(x0 + 1) % cells]
            v = (a * (1 - tx) + b * tx) * (1 - ty) + (c * (1 - tx) + d * tx) * ty
            px[x, y] = int(v * 255)
    return img


def blend(base, layer, lo, hi):
    """Map layer 0..255 into a multiply between lo..hi (1.0 = untouched) and apply to base."""
    b, l = base.load(), layer.load()
    for y in range(N):
        for x in range(N):
            k = lo + (hi - lo) * l[x, y] / 255
            b[x, y] = int(min(255, b[x, y] * k))
    return base


def wood():
    """Long grain streaks along V (planks run along the texture's V), a couple of knots, soft wear."""
    img = Image.new("L", (N, N), 255)
    px = img.load()
    warp = tile_noise(N, 4, 1)
    wp = warp.load()
    for y in range(N):
        for x in range(N):
            w = (wp[x, y] / 255 - 0.5) * 10
            g = 0.5 + 0.5 * math.sin((x + w) / N * math.tau * 9) * math.sin((x + w * 0.5) / N * math.tau * 23 + 1.3)
            px[x, y] = int(255 * (0.86 + 0.14 * g))
    d = ImageDraw.Draw(img)
    for _ in range(2):  # knots
        cx, cy = rng.randrange(20, N - 20), rng.randrange(20, N - 20)
        for r in range(14, 2, -3):
            d.ellipse([cx - r * 0.6, cy - r, cx + r * 0.6, cy + r], outline=int(150 + r * 4), width=2)
    img = img.filter(ImageFilter.GaussianBlur(0.8))
    return blend(img, tile_noise(N, 3, 2), 0.88, 1.0)


def plaster():
    """v2: CLEAN painted plaster. The jam's cloud noise read as dirt; now only a whisper of paper-fibre grain (<= 3%)."""
    img = Image.new("L", (N, N), 250)
    img = blend(img, tile_noise(N, 64, 31), 0.97, 1.0)
    return img.filter(ImageFilter.GaussianBlur(0.5))


def plaster_jam():
    """Soft blotchy lime plaster with a few hairline cracks (jam version, unused)."""
    img = Image.new("L", (N, N), 250)
    img = blend(img, tile_noise(N, 5, 3), 0.9, 1.0)
    img = blend(img, tile_noise(N, 16, 4), 0.95, 1.0)
    d = ImageDraw.Draw(img)
    for _ in range(3):
        x, y = rng.randrange(N), rng.randrange(N)
        for _ in range(10):
            nx, ny = x + rng.randint(-9, 9), y + rng.randint(2, 10)
            d.line([(x % N, y % N), (nx % N, ny % N)], fill=215, width=1)
            x, y = nx, ny
    return img.filter(ImageFilter.GaussianBlur(0.4))


def stone():
    """Speckled, pitted stone."""
    img = Image.new("L", (N, N), 245)
    img = blend(img, tile_noise(N, 6, 5), 0.82, 1.0)
    px = img.load()
    for _ in range(900):
        x, y = rng.randrange(N), rng.randrange(N)
        px[x, y] = int(px[x, y] * rng.uniform(0.7, 0.9))
    return img.filter(ImageFilter.GaussianBlur(0.6))


def felt():
    """Fine fuzzy fibres for the elves' felt and the rug."""
    img = Image.new("L", (N, N), 245)
    img = blend(img, tile_noise(N, 32, 6), 0.9, 1.0)
    img = blend(img, tile_noise(N, 64, 7), 0.93, 1.0)
    return img


def rug():
    """Woven rug: soft diamond pattern in the middle, stripes at the ends (tinted green in Unity)."""
    img = Image.new("L", (N, N), 240)
    d = ImageDraw.Draw(img)
    for i in range(0, N, 32):
        for j in range(0, N, 32):
            d.polygon([(i + 16, j + 4), (i + 28, j + 16), (i + 16, j + 28), (i + 4, j + 16)], outline=200, width=2)
    return blend(img, tile_noise(N, 48, 8), 0.9, 1.0)


def planks():
    """v2 floor: 6 planks per metre (~17 cm, sized to the 1.3 m elf), soft seams, staggered butt joints, gentle plank tint."""
    img = wood()
    d = ImageDraw.Draw(img)
    px = img.load()
    w = N // 6
    for i in range(6):
        k = rng.uniform(0.86, 1.0)
        for y in range(N):
            for x in range(i * w, (i + 1) * w):
                px[x, y] = int(px[x, y] * k)
        d.line([(i * w, 0), (i * w, N)], fill=150, width=2)
        jy = rng.randrange(N)
        d.line([(i * w, jy), ((i + 1) * w, jy)], fill=160, width=2)
    return img


def tiles():
    """v2 stone floor: 3 tiles per metre (~33 cm), laid square, thin LIGHT grout, faint speckle (no rotation jitter)."""
    img = Image.new("L", (N, N), 236)
    img = blend(img, tile_noise(N, 24, 41), 0.94, 1.0)
    d = ImageDraw.Draw(img)
    t = N // 3
    for i in range(4):
        d.line([(i * t, 0), (i * t, N)], fill=255, width=3)
        d.line([(0, i * t), (N, i * t)], fill=255, width=3)
    return img.filter(ImageFilter.GaussianBlur(0.4))


def nightsky():
    """Window panes (hub pass 2): a moonlit sky, deep blue at the top to a softer blue at the horizon, a few stars,
    a cream moon with a soft halo, and snowy hills. RGB (used as an emissive map, not tinted)."""
    import random as rnd
    rnd.seed(7)
    img = Image.new("RGB", (N, N))
    px = img.load()
    for y in range(N):
        t = y / (N - 1)
        c = tuple(int(a + (b - a) * t) for a, b in zip((22, 30, 62), (70, 88, 140)))
        for x in range(N):
            px[x, y] = c
    d = ImageDraw.Draw(img)
    mx, my, mr = int(N * 0.68), int(N * 0.26), int(N * 0.09)
    for k in range(6, 0, -1):   # halo
        r = mr + k * 10
        a = 6 * (7 - k)
        d.ellipse([mx - r, my - r, mx + r, my + r], fill=tuple(min(255, v + a) for v in (40, 52, 96)))
    d.ellipse([mx - mr, my - mr, mx + mr, my + mr], fill=(255, 244, 208))
    for _ in range(46):
        x, y = rnd.randrange(N), rnd.randrange(int(N * 0.7))
        if (x - mx) ** 2 + (y - my) ** 2 < (mr + 40) ** 2:
            continue
        r = rnd.choice([1, 1, 2, 2, 3])
        d.ellipse([x - r, y - r, x + r, y + r], fill=(255, 246, 220))
    for cx, cy, rx in ((0.2, 1.02, 0.45), (0.75, 1.06, 0.5)):   # snowy hills
        d.ellipse([int((cx - rx) * N), int((cy - 0.22) * N), int((cx + rx) * N), int((cy + 0.3) * N)], fill=(200, 210, 232))
    return img.filter(ImageFilter.GaussianBlur(0.6))


# ---------------------------------------------------------------- AR6 texture set (Art-Pass-Fuller.md section 3)
def brick():
    """Rounded bricks (25 x 7.5 cm at 1 tile/m: 4 x 13 courses), light mortar, per-brick tint, chipped corners."""
    img = Image.new("L", (N, N), 232)            # mortar
    d = ImageDraw.Draw(img)
    rows, cols = 13, 4
    bh, bw = N / rows, N / cols
    for r in range(rows):
        off = (bw / 2) * (r % 2)
        for c in range(-1, cols + 1):
            x0, y0 = c * bw + off + 3, r * bh + 3
            v = int(rng.uniform(178, 214))
            for dx in (-N, 0, N):                 # wrap horizontally
                d.rounded_rectangle([x0 + dx, y0, x0 + dx + bw - 6, y0 + bh - 6], radius=6, fill=v)
    img = blend(img, tile_noise(N, 20, 51), 0.9, 1.0)
    return img.filter(ImageFilter.GaussianBlur(0.7))


def knit():
    """V-stitch knit: columns of little chevrons, reads as wool from 2 m (stockings, hats, cushions)."""
    img = Image.new("L", (N, N), 200)
    d = ImageDraw.Draw(img)
    cw, rh = N // 32, N // 24
    for c in range(32):
        for r in range(25):
            x, y = c * cw, r * rh - rh // 2
            d.ellipse([x + 1, y, x + cw // 2 + 2, y + rh + 2], fill=250)
            d.ellipse([x + cw // 2 - 2, y, x + cw - 1, y + rh + 2], fill=250)
    img = blend(img, tile_noise(N, 48, 52), 0.9, 1.0)
    return img.filter(ImageFilter.GaussianBlur(0.6))


def wall_stripe():
    """Kitchen / living-room wallpaper: soft wide cream stripes with a thin red pinstripe. RGB (tint white)."""
    img = Image.new("RGB", (N, N), (246, 234, 210))
    d = ImageDraw.Draw(img)
    for i in range(8):
        x = i * N // 8
        d.rectangle([x, 0, x + N // 16, N], fill=(238, 222, 194))
        d.line([(x + N // 32, 0), (x + N // 32, N)], fill=(196, 84, 72), width=2)
    return img.filter(ImageFilter.GaussianBlur(0.5))


def wall_holly():
    """Hub / postal wallpaper: small holly sprigs (two leaves + three berries) on cream, half-drop repeat. RGB."""
    img = Image.new("RGB", (N, N), (246, 234, 210))
    d = ImageDraw.Draw(img)
    step = N // 4
    for gx in range(4):
        for gy in range(5):
            cx = gx * step + step // 2
            cy = gy * step + (step // 2 if gx % 2 else 0)
            for dx in (-N, 0, N):
                for dy in (-N, 0, N):
                    x, y = cx + dx, cy + dy
                    d.ellipse([x - 22, y - 7, x - 2, y + 5], fill=(78, 140, 90))
                    d.ellipse([x + 2, y - 7, x + 22, y + 5], fill=(66, 124, 80))
                    for bx, by in ((-4, 6), (4, 6), (0, 11)):
                        d.ellipse([x + bx - 4, y + by - 4, x + bx + 4, y + by + 4], fill=(200, 58, 60))
    img = Image.blend(img, Image.new("RGB", (N, N), (246, 234, 210)), 0.35)   # soft, low contrast: it's a wall, not a prop
    return img.filter(ImageFilter.GaussianBlur(0.6))


def rug_border():
    """Patterned rug: a stepped border band and a small diamond field (greyscale, tinted by the rug colour)."""
    img = Image.new("L", (N, N), 236)
    d = ImageDraw.Draw(img)
    for i in range(0, N, 24):
        for j in range(0, N, 24):
            d.polygon([(i + 12, j + 3), (i + 21, j + 12), (i + 12, j + 21), (i + 3, j + 12)], fill=212)
    for k, v in ((0, 170), (14, 250), (22, 190)):
        d.rectangle([0, k, N, k + 8], fill=v); d.rectangle([0, N - k - 8, N, N - k], fill=v)
    return blend(img, tile_noise(N, 48, 53), 0.9, 1.0)


def normal_from(img, strength=2.0):
    """Tangent-space normal map from a greyscale height (wraps, so it stays seamless)."""
    g = img.convert("L").filter(ImageFilter.GaussianBlur(1.0))
    hp = g.load()
    out = Image.new("RGB", (N, N))
    op = out.load()
    for y in range(N):
        for x in range(N):
            dx = (hp[(x + 1) % N, y] - hp[(x - 1) % N, y]) / 255 * strength
            dy = (hp[x, (y + 1) % N] - hp[x, (y - 1) % N]) / 255 * strength
            l = math.sqrt(dx * dx + dy * dy + 1)
            op[x, y] = (int((-dx / l * 0.5 + 0.5) * 255), int((dy / l * 0.5 + 0.5) * 255), int((1 / l * 0.5 + 0.5) * 255))
    return out


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    only = sys.argv[2].split(",") if len(sys.argv) > 2 else None   # e.g. "Brick,Knit" to (re)make just those
    BUMP = {"Wood": 2.0, "Planks": 3.0, "Stone": 3.0, "Felt": 1.5, "Rug": 2.0, "Tiles": 3.0, "Brick": 4.0, "Knit": 3.0, "RugBorder": 2.0, "Plaster": 1.0}
    for name, make in (("Wood", wood), ("Plaster", plaster), ("Stone", stone), ("Felt", felt), ("Rug", rug), ("Planks", planks), ("Tiles", tiles), ("NightSky", nightsky),
                       ("Brick", brick), ("Knit", knit), ("WallStripe", wall_stripe), ("WallHolly", wall_holly), ("RugBorder", rug_border)):
        if only and name not in only:
            continue
        im = make()
        im.convert("RGB").save(os.path.join(OUT, f"T_{name}.png"))
        print(f"T_{name}.png")
        if name in BUMP:   # AR6: matching normal map (MaterialPass binds T_<name>_N to _BumpMap)
            normal_from(im, BUMP[name]).save(os.path.join(OUT, f"T_{name}_N.png"))
            print(f"T_{name}_N.png")
