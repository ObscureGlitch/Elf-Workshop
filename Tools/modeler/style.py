"""Elf Workshop style rules (from vault/Design/Art-Study.md §4), shared by every Modeler Blender script.

Plain Python (no bpy), so the checker, the kit builder and any asset script read the same numbers.
"""
import os, re

HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.dirname(os.path.dirname(HERE))  # the Unity project root

# ---- Bevels: 8-12% of the smallest dimension, 2 segments (3 on hero props), Weighted Normals keeps faces flat.
BEVEL_RATIO = 0.10
BEVEL_MIN, BEVEL_MAX = 0.08, 0.12
BEVEL_SEGMENTS = 2
BEVEL_SEGMENTS_HERO = 3

# ---- Shape habits: tall things lean or taper 2-5 degrees; every box gets one "toy feature".
TAPER_DEG = (2.0, 5.0)

# ---- Triangle budgets per asset class (min, max). 10x over budget is a red flag.
BUDGETS = {
    "toy":       (300, 1500),    # toys and held parts
    "decor":     (200, 800),     # small decor
    "furniture": (1500, 5000),   # furniture and stations
    "landmark":  (6000, 35000),  # giant tree, shop, belt machine
    "elf":       (8000, 12000),
    "modular":   (100, 1500),    # tiled kit pieces (a 1 m belt segment, a leg, an end cap)
}
# Name prefix -> class, so the checker can tell what an FBX is meant to be.
CLASS_BY_PREFIX = [("Elf_", "elf"), ("Toy_", "toy"), ("Hide_", "furniture"), ("Shop_", "toy"),
                   ("Conveyor", "furniture"), ("ChristmasTree", "landmark"), ("HubTree", "landmark"), ("Santa", "landmark"), ("KIT_Elf", "elf"), ("Kitchen_", "furniture"), ("Lantern", "decor"), ("Belt_", "modular"),
                   ("Station_", "furniture"), ("Hatch_", "furniture"),
                   ("Coop_Console", "toy"), ("Coop_Clamp", "toy"), ("Coop_Handcart", "furniture"),
                   ("Hub_CoffeeTable", "decor"), ("Hub_WallClock", "decor"), ("Hub_SleepyCat", "toy"), ("Hub_", "furniture")]   # co-op + hub furniture briefs
# Wall-hung or ceiling-hung pieces keep their mount point as the origin, not the bottom centre.
ORIGIN_EXEMPT = ("Clock", "Bunting", "Lantern_Hanging", "Lantern_Wall", "Belt_", "Hatch_", "Station_",
                 "Coop_Handcart",   # the handcart pivots at its axle (brief)
                 "Hub_ShopCounter", "Hub_Wardrobe", "Hub_WallClock")   # blockout pivots: the awning overhangs the front, the peg rail one side

# ---- Detail density: at 2 m, at most one secondary feature per 30 cm; background props get half.
DETAIL_SPACING = 0.30

# ---- Scale references (metres). Model next to the elf blockout.
SCALE = {"elf": 1.30, "handle": 0.60, "bench": 0.60, "seat": 0.35, "plank_w": (0.15, 0.20), "tile": 0.30}

# ---- Material families (ART_DIRECTION v2 §4): felt or painted. Names follow the project's convention, which Unity's
#      AgentScripts/Imports.cs + MaterialPass.cs turn into the right finish: MT_<Tex>_<hex> tints a detail texture
#      (T_<Tex>.png), M_<hex> is plain paint (copper, tin and gold get their metal finish from MaterialPass by hex).
FAMILIES = {
    #  name     Blender preview roughness / metallic only (Unity sets the real values)
    "Felt":    {"roughness": 0.95, "metallic": 0.0},
    "Wood":    {"roughness": 0.70, "metallic": 0.0},
    "Paint":   {"roughness": 0.70, "metallic": 0.0},
    "Stone":   {"roughness": 0.85, "metallic": 0.0},
    "Lacquer": {"roughness": 0.45, "metallic": 0.0},
    "Metal":   {"roughness": 0.35, "metallic": 0.8},
}
FAMILY_NAMES = {"Felt": "MT_Felt_{}", "Wood": "MT_Wood_{}", "Stone": "MT_Stone_{}", "Paint": "M_{}", "Lacquer": "M_{}_Gloss", "Metal": "M_{}"}

def palette():
    """Ordered [(name, (r, g, b))] from Assets/Scripts/Palette.cs; arrays become Name0..NameN."""
    src = open(os.path.join(PROJECT, "Assets", "Scripts", "Palette.cs"), encoding="utf-8").read()
    out = []
    for m in re.finditer(r"Color(\[\])?\s+(\w+)\s*=\s*(?:\{([^}]*)\}|Hex\(\"#([0-9A-Fa-f]{6})[0-9A-Fa-f]{0,2}\"\))", src):
        is_arr, name, arr, single = m.groups()
        hexes = re.findall(r"#([0-9A-Fa-f]{6})", arr) if is_arr else [single]
        for i, h in enumerate(hexes):
            out.append((f"{name}{i}" if is_arr else name, tuple(int(h[k:k + 2], 16) / 255 for k in (0, 2, 4))))
    seen, uniq = set(), []
    for n, c in out:
        if n not in seen:
            seen.add(n); uniq.append((n, c))
    return uniq


def asset_class(name):
    for prefix, cls in CLASS_BY_PREFIX:
        if name.startswith(prefix):
            return cls
    return "decor"


def bevel_width(dims, ratio=BEVEL_RATIO):
    return max(0.002, min(d for d in dims if d > 0) * ratio)


if __name__ == "__main__":
    for i, (n, c) in enumerate(palette()):
        print(i, n, "#%02X%02X%02X" % tuple(round(x * 255) for x in c))
