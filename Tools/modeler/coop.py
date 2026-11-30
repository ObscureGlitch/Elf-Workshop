"""Co-op props (art-staging/modeler/BRIEF-stations-coop.md §2): twin consoles, handcart, clamp.
The springy-flap decal is drawn by make_springy_decal.py.

    D:\\Blender\\blender.exe -b --python Tools/modeler/coop.py -- [review.png]

  Coop_Console_L / _R   a mirrored pair for EventDirector.consoles (0.5 x 1.1 x 0.4 m), lever on the outer side.
                        Front faces the player at Unity -Z (Blender -Y), like the fix panel. Origin floor centre.
  Coop_Handcart         wooden toy cart, 1.1 x 0.6 m bed, 0.25 m red wheels; origin at the AXLE centre (brief).
                        The push handle is at -Y (the elf pushes toward +Y).
  Coop_Clamp            ~0.25 m chunky C-clamp toy, origin at the bottom centre.
"""
import math, os, sys
import bpy

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mk, style  # noqa: E402

OUT = os.path.join(style.PROJECT, "Assets", "Art", "Models", "Modeler")
TIN, SLATE, GREEN, RED, GOLD, CREAM, WALNUT, DARK, IRON, SCREEN = \
    "9FB4C2", "3A4256", "2E7D3E", "D2393D", "F5C542", "EBCB9F", "86563A", "5E3A24", "4A5A7A", "4FA3D9"


# ------------------------------------------------------------------ twin consoles (repair family: tin / teal)
def console(side):
    """side -1 = left console (lever on its left, the outer side), +1 = right."""
    W, H, D = 0.5, 1.1, 0.4
    s = side
    p = [mk.box("Console_Plinth", (W + 0.06, D + 0.06, 0.08), SLATE, "Paint")]
    p.append(mk.box("Console_Body", (W, D, 0.80), TIN, "Metal", at=(0, 0, 0.08), taper=0.06))
    # Sloped control desk facing the player (-Y): a tilted slab on top of the body.
    desk = mk.box("Console_Desk", (W + 0.04, 0.34, 0.08), TIN, "Metal", hero=True)
    desk.rotation_euler = (math.radians(-28), 0, 0); desk.location = (0, -0.02, 0.86)
    p.append(desk)
    tilt = math.radians(-28)
    def on_desk(x, v, lift=0.0):   # a point on the desk's top face, v along its slope (-0.15..0.15)
        return (x, -0.02 + v * math.cos(tilt) - (0.08 + lift) * math.sin(tilt), 0.86 + v * -math.sin(tilt) * -1 + (0.08 + lift) * math.cos(tilt))
    scr = mk.box("Console_Screen", (0.22, 0.13, 0.015), SCREEN, "Paint", glow=1.2)   # dim: a hint, not a lamp
    scr.rotation_euler = (tilt, 0, 0); scr.location = on_desk(-0.08 * s, 0.04)
    p.append(scr)
    for k, col in enumerate((GREEN, RED)):
        b = mk.lathe(f"Console_Button{k}", [(0.0, 0.0), (0.035, 0.0), (0.038, 0.012), (0.03, 0.026), (0.0, 0.03)], col, "Lacquer", sides=14)
        b.rotation_euler = (tilt, 0, 0); b.location = on_desk(0.13 * s, 0.07 - k * 0.11)
        p.append(b)
    # The one toy feature: a big chunky lever on the outer side, red ball knob, thrown back at rest.
    pivot = (s * (W / 2 + 0.05), 0.02, 0.62)
    hub = mk.cyl("Console_LeverHub", 0.07, 0.07, IRON, "Metal", axis="X", at=(pivot[0] - 0.035, pivot[1], pivot[2] - 0.07 + 0.07), sides=16)
    hub.location = (pivot[0] - (0.035 if s > 0 else 0.035), pivot[1], pivot[2])
    rod = mk.cyl("Console_LeverRod", 0.022, 0.42, IRON, "Metal", sides=10)
    knob = mk.ball("Console_LeverKnob", 0.065, RED, "Lacquer", at=(0, 0, 0.40))
    lever = mk.group("Console_Lever", [rod, knob])
    lever.location = (pivot[0], pivot[1], pivot[2]); lever.rotation_euler = (math.radians(25), 0, 0)
    p += [hub, lever]
    # Little rivet feet on the side panels so the tin reads as a toy, not a fridge.
    for z in (0.25, 0.65):
        for x in (-1, 1):
            p.append(mk.ball(f"Console_Rivet{'R' if x > 0 else 'L'}{int(z * 100)}", 0.018, TIN, "Metal", at=(x * (W / 2 - 0.06), -D / 2 - 0.004, z)))
    return p


# ------------------------------------------------------------------ handcart (wooden toy cart)
def handcart():
    R = 0.125                                         # wheel radius (0.25 m wheels), axle at the origin
    L, Wd = 1.1, 0.6
    p = []
    bed_z = 0.06                                      # bed sits just above the axle
    p.append(mk.box("Cart_Bed", (Wd, L, 0.06), WALNUT, "Wood", at=(0, 0.1, bed_z)))
    for s in (-1, 1):                                 # low side rails
        p.append(mk.box(f"Cart_Rail{'R' if s > 0 else 'L'}", (0.05, L, 0.10), DARK, "Wood", at=(s * (Wd / 2 - 0.025), 0.1, bed_z + 0.06)))
    p.append(mk.box("Cart_RailFront", (Wd, 0.05, 0.10), DARK, "Wood", at=(0, 0.1 + L / 2 - 0.025, bed_z + 0.06)))
    p.append(mk.cyl("Cart_Axle", 0.02, Wd + 0.16, IRON, "Metal", axis="X", at=(-(Wd + 0.16) / 2, 0, -0.0), sides=10))
    for s in (-1, 1):
        x0 = s * (Wd / 2 + 0.06)
        p.append(mk.cyl(f"Cart_Wheel{'R' if s > 0 else 'L'}", R, 0.05, RED, "Lacquer", axis="X", at=(x0 - 0.025, 0, -R + R), sides=20))
        p[-1].location = (x0 - 0.025, 0, 0)
        p[-1].data.transform(__import__("mathutils").Matrix.Translation((0, 0, -R)))   # cyl() builds from its base; centre it on the axle
        p.append(mk.ball(f"Cart_Hubcap{'R' if s > 0 else 'L'}", 0.045, GOLD, "Metal", at=(x0 + s * 0.03, 0, -0.045 * 0.6), squash=(0.6, 1, 1)))
    # Front prop leg so the cart stands level when let go.
    p.append(mk.box("Cart_Leg", (0.06, 0.06, R + bed_z), DARK, "Wood", at=(0, 0.1 + L / 2 - 0.08, -R), taper=0.1))
    # Looped push handle at the back (-Y), rising to ~0.85 m above the floor.
    hb = 0.1 - L / 2
    top = 0.85 - R
    pts = [(-Wd / 2 + 0.06, hb + 0.02, bed_z + 0.08), (-Wd / 2 + 0.06, hb - 0.18, top - 0.15), (-Wd / 2 + 0.12, hb - 0.26, top),
           (Wd / 2 - 0.12, hb - 0.26, top), (Wd / 2 - 0.06, hb - 0.18, top - 0.15), (Wd / 2 - 0.06, hb + 0.02, bed_z + 0.08)]
    p.append(mk.tube("Cart_Handle", pts, 0.022, IRON, "Metal"))
    p.append(mk.cyl("Cart_HandleGrip", 0.032, Wd - 0.34, CREAM, "Felt", axis="X", at=(-(Wd - 0.34) / 2, hb - 0.26, top), sides=12))
    return p


# ------------------------------------------------------------------ clamp (held co-op tool, <= 600 tris)
def clamp():
    p = []
    # Chunky C frame in red paint: an outline extruded 4 cm deep, bevelled by rule.
    t = 0.045                                          # bar thickness
    outer = [(-0.10, 0.0), (0.06, 0.0), (0.06, t), (-0.10 + t, t), (-0.10 + t, 0.25 - t), (0.06, 0.25 - t), (0.06, 0.25), (-0.10, 0.25)]
    frame = mk.extrude("Clamp_Frame", outer, 0.04, RED, "Lacquer", at=(0, -0.02, 0))
    p.append(frame)
    # Gold screw through the top jaw with a T-handle; felt pads on both jaw tips.
    p.append(mk.cyl("Clamp_Screw", 0.012, 0.20, GOLD, "Metal", at=(0.03, 0, 0.08), sides=10))
    p.append(mk.cyl("Clamp_THandle", 0.012, 0.14, GOLD, "Metal", axis="X", at=(-0.04, 0, 0.29), sides=10))
    p.append(mk.ball("Clamp_THandleCapL", 0.018, GOLD, "Metal", at=(-0.04, 0, 0.29 - 0.018)))
    p.append(mk.ball("Clamp_THandleCapR", 0.018, GOLD, "Metal", at=(0.10, 0, 0.29 - 0.018)))
    p.append(mk.cyl("Clamp_PadTop", 0.026, 0.02, CREAM, "Felt", at=(0.03, 0, 0.06), sides=12))
    p.append(mk.cyl("Clamp_PadBottom", 0.026, 0.02, CREAM, "Felt", at=(0.03, 0, t), sides=12))
    return p


def build(name, parts, review, cls, recenter=True, front=-1):
    line = mk.export(name, parts, os.path.join(OUT, name + ".fbx"), cls=cls, recenter=recenter)
    if review:
        mk.review_render(review.replace(".png", f"_{name}.png"), front=front)
    return line


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    review = args[0] if args else None
    out = []
    for name, side in (("Coop_Console_L", -1), ("Coop_Console_R", 1)):
        mk.reset(); out.append(build(name, console(side), review, "toy"))
    mk.reset(); out.append(build("Coop_Handcart", handcart(), review, "furniture", recenter=False))   # origin = axle centre
    mk.reset(); out.append(build("Coop_Clamp", clamp(), review, "toy"))
    print("COOP\n" + "\n".join(out))


main()
