"""LVL_Grand rebuilt with the Modeler style kit (Level design; ART_DIRECTION v2 §3-5, Game art's review: "one hand").

    D:\\Blender\\blender.exe -b --factory-startup --python Tools/level/grand.py -- [review_dir]

Writes Assets/Art/Models/Level/Grand_*.fbx. AgentScripts/LevelGrand.cs places them in the LVL_Grand prefab.
Blender +Y = Unity +Z, Blender +Z = Unity +Y (W() converts Unity coordinates).

World pieces (authored where they stand, origin at the world origin):
  Grand_Shell       tall walls 3.6 -> 7.2 m (hall, belt room, living room; split round the hall's 12 m arch), trim rails,
                    crowns, light-wood ceilings for every room, ridges and purlins, LIGHT_ empties = warm truss uplights
  Grand_GearWall    repair: two meshing gears and a giant wrench on the divider (tin / teal accent)
  Grand_MailTube    postal: tin pneumatic tube from the desk, along the wall and ceiling, into a letter chute
  Grand_Cookie      kitchen: a giant chocolate-chip cookie on the wall between the two ovens (the copper hood is the
                    Modeler oven's own accent)
  Grand_TrainRing   living room: a ring of track hung at 3.4 m, train under "Train Pivot" (can spin later)
  Grand_PipeRun     repair ceiling motif: a tin pipe along the room axis with a red valve wheel
  Grand_PotRack     kitchen ceiling motif: a copper pot rack over the island
  Grand_MailLine    postal ceiling motif: a line of letters pegged along the room axis
Instanced pieces (origin at their mount point, facing Blender -Y = Unity -Z):
  Grand_Truss_Hall / _Belt / _Living   king-post trusses (origin: underside centre of the tie beam, span along +Y)
  Grand_RoundWindow                     r 0.95 night-sky round window (origin: window centre on the wall face)
  Grand_SignBoard_S / _M / _L          sign boards for TMP text (origin: board centre)
  Grand_FloorArrow_Cream / _Red        painted floor chevrons (origin: floor centre, pointing +Y)
"""
import math, os, sys
import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(os.path.dirname(HERE), "modeler"))
import mk, style  # noqa: E402

OUT = os.path.join(style.PROJECT, "Assets", "Art", "Models", "Level")
ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
REVIEW = ARGS[0] if ARGS else None

H, TALL = 3.6, 7.2
TRIM, LIGHTWOOD, CREAM, RED, TIN, COPPER, CARAMEL, CHOC = "5E3A24", "9A6440", "ElfSecondary", "Props", "ToyMetal", "C87533", "ToyBrown", "ElfLeather"
NAVY = "232B42"


def W(x, y, z):
    """Unity (x, y up, z) -> Blender (x, y = Unity z, z = Unity y)."""
    return (x, z, y)


def named_mat(o, name):
    """Use an existing project material by exact name (e.g. MT_Plaster_F1E3C8, which has no kit family)."""
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    o.data.materials.clear(); o.data.materials.append(m)
    return o


def beam(name, a, b, t, color, family, hero=False):
    """A square-section bevelled beam between two Blender points."""
    a, b = Vector(a), Vector(b)
    d = b - a
    o = mk.box(name, (t, d.length, t), color, family, at=(0, 0, 0), hero=hero)
    for v in o.data.vertices:          # centre the section on the axis
        v.co.z -= t / 2
    o.rotation_mode = "QUATERNION"
    o.rotation_quaternion = Vector((0, 1, 0)).rotation_difference(d.normalized())
    o.location = (a + b) / 2
    return o


def pipe(name, a, b, r, color, family, sides=14):
    a, b = Vector(a), Vector(b)
    d = b - a
    o = mk.cyl(name, r, d.length, color, family, at=(0, 0, 0), sides=sides)
    o.rotation_mode = "QUATERNION"
    o.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(d.normalized())
    o.location = a
    return o


def ring(name, r_in, r_out, h, color, family, at=(0, 0, 0), sides=48):
    """An open flat ring (a track, a rail): the kit's lathe caps its ends, which fills a ring into a disc."""
    import bmesh
    bm = bmesh.new()
    corners = [(r_in, 0.0), (r_out, 0.0), (r_out, h), (r_in, h)]
    loops = [[bm.verts.new((r * math.cos(2 * math.pi * i / sides), r * math.sin(2 * math.pi * i / sides), z)) for r, z in corners]
             for i in range(sides)]
    for i in range(sides):
        a, b = loops[i], loops[(i + 1) % sides]
        for k in range(4):
            bm.faces.new((a[k], b[k], b[(k + 1) % 4], a[(k + 1) % 4]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    o = mk._obj(name, me); o.location = at
    mk._finish(o, (r_out - r_in, r_out - r_in, h))
    return mk.paint(o, color, family)


def save(name, parts, cls="landmark", recenter=False):
    note = mk.export(name, parts, os.path.join(OUT, name + ".fbx"), cls=cls, recenter=recenter)
    print(note)
    if REVIEW:
        mk.review_render(os.path.join(REVIEW, name + ".png"))
    mk.reset()


# ------------------------------------------------------------------ the shell: tall walls, ceilings, uplights
def shell():
    p = []
    walls = [  # (along x?, Unity line coordinate, lo, hi, arch cut?)
        (True, 5.0, -12.26, 12.26, False), (True, -5.0, -12.26, 12.26, True), (True, 13.13, -0.13, 12.26, False),
        (True, 5.0, -20.26, -12.0, False), (True, -5.0, -20.26, -12.0, False),
        (False, 12.13, -5.13, 13.26, False), (False, -12.13, -5.13, 5.13, False), (False, 0.0, 5.0, 13.13, False),
        (False, -20.13, -5.13, 5.13, False)]
    k = 0
    for ax, at, lo, hi, arch in walls:
        spans = [(lo, -6.0, H), (6.0, hi, H), (-6.0, 6.0, 4.2)] if arch else [(lo, hi, H)]
        for a, b, y0 in spans:
            k += 1
            mid, ln = (a + b) / 2, b - a
            size = (ln, 0.25, TALL - y0) if ax else (0.25, ln, TALL - y0)
            at3 = W(mid, y0, at) if ax else W(at, y0, mid)
            p.append(named_mat(mk.box(f"HighWall_{k}", size, "Walls", "Paint", at=at3), "MT_Plaster_F1E3C8"))
            if y0 == H:   # the trim rail that hides the old wall top, and a crown under the ceiling
                rs = (ln, 0.4, 0.16) if ax else (0.4, ln, 0.16)
                p.append(mk.box(f"Rail36_{k}", rs, TRIM, "Wood", at=(at3[0], at3[1], H - 0.06)))
            cs = (ln, 0.36, 0.2) if ax else (0.36, ln, 0.2)
            p.append(mk.box(f"Crown_{k}", cs, TRIM, "Wood", at=(at3[0], at3[1], TALL - 0.22)))
    # ceilings: light wood everywhere (no black voids); tall rooms at 7.2 m, the others at 3.6 m
    rooms = [("Hall", -12.13, 12.13, -5, 5, TALL), ("Belt", 0, 12.13, 5, 13.13, TALL), ("Living", -20.13, -12.13, -5, 5, TALL),
             ("Repair", -12, 0, 5, 13, H), ("Kitchen", -20, -12.13, -13, -5, H), ("Postal", 12.13, 20, -13, -5, H)]
    for n, x0, x1, z0, z1, y in rooms:
        p.append(mk.box(f"Ceiling_{n}", (x1 - x0, z1 - z0, 0.1), LIGHTWOOD, "Wood", at=W((x0 + x1) / 2, y, (z0 + z1) / 2)))
    # ridges and purlins along each tall room's main axis (the trusses carry them)
    p.append(beam("Ridge_Hall", W(-12, 7.05, 0), W(12, 7.05, 0), 0.3, TRIM, "Wood"))
    for z in (-2.45, 2.45):
        p.append(beam(f"Purlin_Hall_{z:+.0f}", W(-12, 6.3, z), W(12, 6.3, z), 0.24, TRIM, "Wood"))
    p.append(beam("Ridge_Belt", W(0.05, 6.95, 9.07), W(12.05, 6.95, 9.07), 0.28, TRIM, "Wood"))
    p.append(beam("Ridge_Living", W(-16.13, 6.95, -4.95), W(-16.13, 6.95, 4.95), 0.28, TRIM, "Wood"))
    # warm uplights on the trusses (Unity turns LIGHT_<hex>_<intensity>_<range> into unshadowed point lights)
    for x in (-6.0, 6.0):
        p.append(mk.empty("LIGHT_FFD9A0_1.6_7", at=W(x, 4.7, 0)))
    p.append(mk.empty("LIGHT_FFD9A0_1.4_6", at=W(6.0, 4.6, 9.07)))
    p.append(mk.empty("LIGHT_FFD9A0_1.4_6", at=W(-16.07, 4.6, 0)))
    save("Grand_Shell", p)


# ------------------------------------------------------------------ instanced pieces
def truss(name, span, rise):
    p = [mk.box("Tie", (0.3, span, 0.36), TRIM, "Wood", at=(0, 0, 0)),
         mk.box("KingPost", (0.24, 0.24, rise), TRIM, "Wood", at=(0, 0, 0.36)),
         mk.cyl("Boss", 0.17, 0.08, CARAMEL, "Wood", axis="X", at=(0.12, 0, 0.18), sides=16)]   # toy feature: a round peg head
    peak = (0, 0, 0.36 + rise - 0.12)
    for s in (-1, 1):
        p.append(beam(f"Rafter{'R' if s > 0 else 'L'}", (0, s * (span / 2 - 0.15), 0.3), peak, 0.26, TRIM, "Wood"))
        p.append(beam(f"Strut{'R' if s > 0 else 'L'}", (0, 0, 0.62), (0, s * span * 0.25, 0.36 + rise * 0.5), 0.16, TRIM, "Wood"))
        p.append(mk.box(f"Corbel{'R' if s > 0 else 'L'}", (0.3, 0.3, 0.45), TRIM, "Wood", at=(0, s * (span / 2 - 0.2), -0.45), taper=0.15))
    save(name, p, cls="furniture")


def round_window():
    r = 0.95
    p = [mk.cyl("Frame", r + 0.14, 0.08, CREAM, "Paint", axis="Y", at=(0, -0.04, 0), sides=20)]
    sky = mk.cyl("Sky", r, 0.04, NAVY, "Paint", axis="Y", at=(0, -0.07, 0), sides=20)
    sky.data.materials[0] = mk.material(NAVY, "Paint", glow=1.0)
    p.append(sky)
    p.append(mk.box("BarH", (2 * r, 0.04, 0.07), CREAM, "Paint", at=(0, -0.09, -0.035)))
    p.append(mk.box("BarV", (0.07, 0.04, 2 * r), CREAM, "Paint", at=(0, -0.09, -r)))
    p.append(mk.box("Sill", (1.4 * r, 0.24, 0.1), CREAM, "Paint", at=(0, -0.12, -(r + 0.17)), round_top=True))
    for i, (x, z) in enumerate(((-0.45, 0.4), (0.3, 0.55), (0.5, -0.35))):   # three snow flecks (odd count)
        f = mk.ball(f"Snow{i}", 0.035, CREAM, "Paint", at=(x, -0.1, z), squash=(1, 0.5, 1))
        f.data.materials[0] = mk.material(CREAM, "Paint", glow=1.5)
        p.append(f)
    save("Grand_RoundWindow", p, cls="furniture")   # a 2.2 m wall fixture


def sign_board(name, w, h):
    p = [mk.box("Board", (w, 0.08, h), CHOC, "Wood", at=(0, 0, -h / 2), round_top=False),
         mk.box("Trim", (w + 0.04, 0.1, 0.05), CREAM, "Paint", at=(0, -0.01, -h / 2 - 0.02))]
    for s in (-1, 1):   # toy feature: two chunky brass-less nail heads (cream, gold stays for rewards)
        p.append(mk.cyl(f"Nail{'R' if s > 0 else 'L'}", 0.03, 0.03, CREAM, "Paint", axis="Y", at=(s * (w / 2 - 0.1), -0.07, h / 2 - 0.09), sides=12))
    save(name, p, cls="decor")


def floor_arrow(name, color):
    outline = [(-0.3, -0.18), (0.0, 0.08), (0.3, -0.18), (0.3, 0.02), (0.0, 0.28), (-0.3, 0.02)]
    o = mk.extrude("Chevron", outline, 0.012, color, "Paint", bevel=False)
    o.rotation_euler = (-math.pi / 2, 0, 0)   # flat on the floor, pointing +Y (Unity +Z)
    o.location = (0, 0, 0.012)
    save(name, [o], cls="decor")


# ------------------------------------------------------------------ landmarks (one big accent shape per room)
def gear_outline(r, teeth):
    pts, tw = [], math.pi / teeth
    for i in range(teeth):
        a = 2 * math.pi * i / teeth
        for da, rr in ((-0.5 * tw, r), (-0.3 * tw, r + 0.14), (0.3 * tw, r + 0.14), (0.5 * tw, r)):
            pts.append((rr * math.cos(a + da), rr * math.sin(a + da)))
    return pts


def wall_plate(o, unity_center, face_dir):
    """Stand an extruded XZ outline on a wall: face_dir 'west' (-X) for the divider."""
    o.rotation_euler = (0, 0, math.pi / 2)    # outline x -> Blender Y, thickness -> Blender -X
    o.location = W(*unity_center)
    return o


def gear_wall():
    p = []
    big = mk.extrude("GearBig", gear_outline(0.85, 10), 0.12, TIN, "Metal", hero=True)
    p.append(wall_plate(big, (-0.13, 2.2, 10.25), "west"))
    small = mk.extrude("GearSmall", gear_outline(0.5, 7), 0.12, RED, "Lacquer", hero=True)
    p.append(wall_plate(small, (-0.13, 1.22, 8.98), "west"))
    for n, (y, z, r) in {"HubBig": (2.2, 10.25, 0.26), "HubSmall": (1.22, 8.98, 0.16)}.items():
        p.append(mk.cyl(n, r, 0.08, CARAMEL, "Paint", axis="X", at=W(-0.33, y, z), sides=20))
    wrench = [(-1.3, -0.09), (0.95, -0.09), (1.0, -0.22), (1.32, -0.22), (1.32, -0.06), (1.12, -0.06), (1.12, 0.06),
              (1.32, 0.06), (1.32, 0.22), (1.0, 0.22), (0.95, 0.09), (-1.3, 0.09)]
    w = mk.extrude("Wrench", wrench, 0.08, TIN, "Metal", hero=True)
    p.append(wall_plate(w, (-0.11, 3.12, 10.2), "west"))
    save("Grand_GearWall", p)


def mail_tube():
    pts = [W(16.6, 1.3, -12.85), W(16.6, 3.3, -12.85), W(19.85, 3.3, -12.85), W(19.85, 3.3, -9.3), W(19.85, 2.95, -9.3)]
    p = []
    for i in range(len(pts) - 1):
        a, b = Vector(pts[i]), Vector(pts[i + 1])
        p.append(pipe(f"Tube{i}", a, b, 0.12, TIN, "Metal"))
        p.append(mk.ball(f"Elbow{i}", 0.16, COPPER, "Metal", at=(b.x, b.y, b.z - 0.16)))
        ln = (b - a).length
        for k in range(1, int(ln / 0.8)):
            c = a + (b - a) * (k * 0.8 / ln)
            p.append(pipe(f"Ring{i}_{k}", c - (b - a).normalized() * 0.04, c + (b - a).normalized() * 0.04, 0.15, COPPER, "Metal", sides=16))
    p.append(mk.box("Chute", (0.36, 0.9, 0.6), CREAM, "Paint", at=W(19.8, 2.35, -9.3), round_top=True))
    p.append(mk.box("ChuteFlap", (0.05, 0.6, 0.3), RED, "Lacquer", at=W(19.6, 2.4, -9.3)))
    p.append(mk.box("DeskMouth", (0.36, 0.36, 0.12), COPPER, "Metal", at=W(16.6, 1.2, -12.85)))
    save("Grand_MailTube", p)


def cookie():
    c = (-19.9, 2.55, -9.8)
    p = [mk.cyl("Cookie", 0.55, 0.1, CARAMEL, "Paint", axis="X", at=W(c[0] - 0.05, c[1], c[2]), sides=28, hero=True)]
    for i, (dy, dz) in enumerate(((0.0, 0.0), (0.25, 0.18), (-0.22, 0.24), (0.18, -0.28), (-0.3, -0.12))):   # five chips, odd count
        chip = mk.ball(f"Chip{i}", 0.06, CHOC, "Paint", at=W(c[0] + 0.07, c[1] + dy - 0.03, c[2] + dz), squash=(0.6, 1, 1))
        p.append(chip)
    save("Grand_Cookie", p)


def train_ring():
    cx, cy, cz, R = -16.07, 3.4, 0.0, 3.3
    p = [ring("Track", R - 0.17, R + 0.17, 0.06, CHOC, "Wood", at=W(cx, cy - 0.06, cz))]
    for s in (-0.09, 0.09):
        p.append(ring(f"Rail{'O' if s > 0 else 'I'}", R + s - 0.015, R + s + 0.015, 0.04, TIN, "Metal", at=W(cx, cy, cz)))
    for a in (65, 115, 245, 295):   # hangers up to the living-room tie beams at z +-3
        x, z = cx + R * math.cos(math.radians(a)), cz + R * math.sin(math.radians(a))
        p.append(pipe(f"Hanger{a}", W(x, cy, z), W(x, 5.4, z), 0.02, CHOC, "Wood", sides=8))
    cars = []
    bodies = [RED, "ElfPrimary", "ToyYellow", TIN]
    for k in range(4):
        ang = math.radians(k * 9)
        car = []
        car.append(mk.box(f"Car{k}_Body", (0.3, 0.44, 0.22), bodies[k], "Lacquer", at=(0, 0, 0.07), round_top=True))
        if k == 0:
            car.append(mk.cyl("Engine_Boiler", 0.12, 0.3, TIN, "Metal", axis="Y", at=(0, 0.05, 0.22), sides=16))
            car.append(mk.cyl("Engine_Chimney", 0.05, 0.14, CHOC, "Paint", at=(0, 0.3, 0.3), sides=12, taper=0.2))
        for sx in (-1, 1):
            for sy in (-0.13, 0.13):
                car.append(mk.cyl(f"Car{k}_Wheel{sx}{sy}", 0.06, 0.04, "Shadow", "Paint", axis="X", at=(sx * 0.17 - (0.02 if sx < 0 else 0), sy, 0.01), sides=12))
        g = mk.group(f"Car{k}", car)
        g.location = W(cx + R * math.cos(ang), cy + 0.03, cz + R * math.sin(ang))
        g.rotation_euler = (0, 0, ang)   # Blender +Y along the counter-clockwise tangent
        cars.append(g)
    pivot = mk.group("Train Pivot", cars, at=W(cx, cy, cz))
    p += [pivot]
    save("Grand_TrainRing", p)


# ------------------------------------------------------------------ ceiling motifs for the low rooms
def pipe_run():
    y, z = 3.25, 9.0
    p = [pipe("Pipe", W(-11.6, y, z), W(-0.5, y, z), 0.09, TIN, "Metal")]
    for x in (-10.5, -6.0, -1.5):
        p.append(pipe(f"Bracket{x:.0f}", W(x, y, z), W(x, H, z), 0.03, CHOC, "Paint", sides=8))
    wheel = mk.cyl("ValveWheel", 0.26, 0.05, RED, "Lacquer", at=W(-6.0, y - 0.25, z), sides=24, hero=True)
    p.append(wheel)
    p.append(pipe("ValveStem", W(-6.0, y - 0.2, z), W(-6.0, y, z), 0.03, TIN, "Metal", sides=8))
    for a in (0, 90):
        b = mk.box(f"Spoke{a}", (0.5, 0.05, 0.04), RED, "Lacquer", at=W(-6.0, y - 0.24, z))
        b.rotation_euler = (0, 0, math.radians(a)); p.append(b)
    save("Grand_PipeRun", p)


def pot_rack():
    cx, cz, y = -16.0, -8.8, 2.95
    p = []
    for s in (-0.45, 0.45):
        p.append(pipe(f"Bar{'E' if s > 0 else 'W'}", W(cx + s, y, cz - 0.9), W(cx + s, y, cz + 0.9), 0.035, COPPER, "Metal", sides=12))
    for s in (-0.85, 0.85):
        p.append(pipe(f"Cross{'N' if s > 0 else 'S'}", W(cx - 0.45, y, cz + s), W(cx + 0.45, y, cz + s), 0.03, COPPER, "Metal", sides=12))
    for sx in (-0.45, 0.45):
        for sz in (-0.85, 0.85):
            p.append(pipe(f"Chain{sx:+.1f}{sz:+.1f}", W(cx + sx, y, cz + sz), W(cx + sx, H, cz + sz), 0.012, "Shadow", "Paint", sides=6))
    for i, (sz, r) in enumerate(((-0.55, 0.16), (0.0, 0.2), (0.5, 0.13))):   # three pots, three sizes
        pot = mk.lathe(f"Pot{i}", [(0.0, 0.0), (r * 0.8, 0.0), (r, r * 0.2), (r, r * 1.1), (r * 1.08, r * 1.15)], COPPER, "Metal",
                       at=W(cx + (0.45 if i % 2 else -0.45), y - 0.18 - r * 1.15, cz + sz), sides=18)
        p.append(pot)
        p.append(pipe(f"PotHook{i}", W(cx + (0.45 if i % 2 else -0.45), y - 0.18, cz + sz), W(cx + (0.45 if i % 2 else -0.45), y, cz + sz), 0.01, "Shadow", "Paint", sides=6))
    save("Grand_PotRack", p)


def mail_line():
    y, z = 3.0, -9.0
    p = [pipe("Line", W(12.6, y, z), W(18.8, y, z), 0.012, CHOC, "Paint", sides=6)]
    for x in (12.6, 18.8):
        p.append(mk.box(f"Hook{x:.0f}", (0.08, 0.08, H - y), CHOC, "Wood", at=W(x, y, z)))
    for i, x in enumerate((13.4, 14.5, 15.7, 16.8, 18.0)):   # five letters, slightly turned
        env = mk.box(f"Letter{i}", (0.34, 0.02, 0.22), CREAM, "Paint", at=W(x, y - 0.27, z))
        env.rotation_euler = (0, math.radians((-1) ** i * 6), math.radians((-1) ** i * 12)); p.append(env)
        p.append(mk.ball(f"Seal{i}", 0.035, RED, "Lacquer", at=W(x, y - 0.17, z - 0.02), squash=(1, 0.4, 1)))
        p.append(mk.box(f"Peg{i}", (0.03, 0.04, 0.08), CARAMEL, "Wood", at=W(x, y - 0.06, z)))
    save("Grand_MailLine", p)


def main():
    os.makedirs(OUT, exist_ok=True)
    if REVIEW:
        os.makedirs(REVIEW, exist_ok=True)
    mk.reset()
    shell()
    truss("Grand_Truss_Hall", 9.75, 1.7)
    truss("Grand_Truss_Belt", 7.9, 1.6)
    truss("Grand_Truss_Living", 7.75, 1.6)
    round_window()
    sign_board("Grand_SignBoard_S", 1.4, 0.38)
    sign_board("Grand_SignBoard_M", 1.9, 0.44)
    sign_board("Grand_SignBoard_L", 6.4, 1.2)
    floor_arrow("Grand_FloorArrow_Cream", CREAM)
    floor_arrow("Grand_FloorArrow_Red", RED)
    gear_wall()
    mail_tube()
    cookie()
    train_ring()
    pipe_run()
    pot_rack()
    mail_line()


main()
