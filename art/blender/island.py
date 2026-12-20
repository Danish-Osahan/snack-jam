import math, os, runpy, sys, bpy
argv = sys.argv[sys.argv.index("--") + 1:]
OUT, MODE = argv[0], argv[1]          # MODE: test | anim | winter | beach | park | night | fbx (live 3D island for Unity, theme as third arg)
THEME = argv[2] if len(argv) > 2 else MODE if MODE in ("beach", "park", "night", "desert", "harbor", "blossom", "autumn") else "winter"   # anim takes its theme as a third arg
g = runpy.run_path(os.path.join(os.getcwd(), "art", "blender", "snackjam_v2.py"), run_name="sj")
A, ball, material, rgba, cyl, box, stall, person3, truck4, SKINS, HAIRS, empty, lamp_post = (g[k] for k in (
    "A", "ball", "material", "rgba", "cyl", "box", "stall", "person3", "truck4", "SKINS", "HAIRS", "empty", "lamp_post"))
FRAMES = 72

def cone(name, r1, r2, depth, loc, mat, verts=24, rot=(0, 0, 0), smooth=True):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r1, radius2=r2, depth=depth, location=loc, rotation=rot)
    o = bpy.context.active_object; o.name = name; o.data.materials.append(mat)
    if smooth: bpy.ops.object.shade_smooth()
    return o

def pine(x, y, s=1.0):
    if THEME == "beach": return palm(x, y, s)
    if THEME == "desert": return cactus(x, y, s)
    if THEME == "blossom": return tree(x, y, s, 0xF7A8C8)
    if THEME == "autumn": return tree(x, y, s, (0xE8743A, 0xD9A23A, 0xC94A2E)[int(abs(x * 7 + y * 3)) % 3])
    if THEME in ("park", "night", "harbor"): return tree(x, y, s)
    green = material("Pine", rgba(0x2F7A4A), 0.8); snow = material("PineSnow", rgba(0xFFFFFF), 0.7)
    cyl("Trunk", 0.06 * s, 0.25 * s, (x, y, 0.12 * s), material("Trunk", rgba(0x6B4426), 0.8))
    for k, (r, z) in enumerate(((0.42, 0.45), (0.32, 0.8), (0.2, 1.1))):
        cone("Pine", r * s, 0, 0.5 * s, (x, y, z * s), green if k < 2 else snow)

def palm(x, y, s):
    cyl("PalmTrunk", 0.07 * s, 1.3 * s, (x, y, 0.65 * s), material("PalmTrunk", rgba(0x9A6B3F), 0.8))
    leaf = material("PalmLeaf", rgba(0x3FAE5A), 0.6)
    for k in range(6):
        a = k * math.pi / 3
        ball("Leaf", 0.4 * s, (x + 0.3 * s * math.cos(a), y + 0.3 * s * math.sin(a), 1.3 * s), leaf, scale=(1, 0.35, 0.18))
        bpy.context.active_object.rotation_euler = (0, 0.35, a)
def tree(x, y, s, col=0x4C9A4A):
    cyl("Trunk", 0.07 * s, 0.5 * s, (x, y, 0.25 * s), material("Trunk", rgba(0x6B4426), 0.8))
    ball("Crown", 0.45 * s, (x, y, 0.85 * s), material(f"Crown{col:x}", rgba(col), 0.7))
    ball("Crown2", 0.3 * s, (x + 0.2 * s, y - 0.1 * s, 1.15 * s), material(f"Crown{col:x}", rgba(col), 0.7))
def cactus(x, y, s):
    g_ = material("Cactus", rgba(0x4FA05A), 0.7)
    cyl("Cactus", 0.13 * s, 1.0 * s, (x, y, 0.5 * s), g_, verts=10); ball("Cactus", 0.13 * s, (x, y, 1.0 * s), g_, segs=10)
    for side, h in ((-1, 0.45), (1, 0.6)):
        cyl("Cactus", 0.08 * s, 0.28 * s, (x + side * 0.2 * s, y, (h + 0.14) * s), g_, verts=8); ball("Cactus", 0.08 * s, (x + side * 0.2 * s, y, (h + 0.28) * s), g_, segs=8)
        o = cyl("Cactus", 0.07 * s, 0.2 * s, (x + side * 0.1 * s, y, h * s), g_, verts=8); o.rotation_euler = (0, math.pi / 2, 0)
A.clear(); A.stage(bg=0xDDEFF6); sc = bpy.context.scene
sc.render.film_transparent = True; sc.view_settings.exposure = -0.45
sc.cycles.samples = 64 if MODE == "test" else 24

# --- island body: snow top, earth block, rocky pyramid underneath, icicles on the two faces we see
earth, dark = material("Earth", rgba(0x8C5A3C), 0.9), material("EarthDark", rgba(0x6B4430), 0.9)
box("Earth", (7.4, 7.4, 1.4), (0, 0, -0.72), earth, bevel=0.35)
box("EarthDark", (7.0, 7.0, 0.6), (0, 0, -1.5), dark, bevel=0.3)
DIO = {  # per world: mountain rock, rock top, water, bank, underside strata
    "night":  (0x5B5480, 0xB8B2E0, 0x5FC4F0, 0x5E5888, (0x8A6A52, 0x6B4E3C, 0x9C7A5E, 0x5E4434, 0x7E5E48, 0x54402F)),
    "winter": (0x8C9AB4, 0xFFFFFF, 0x9FDCF5, 0xC9D6E6, (0x8C7A70, 0x6E5E56, 0xA08E82, 0x5E504A, 0x7F6E64, 0x54463F)),
    "beach":  (0xC99A64, 0xE8C690, 0x46C8D6, 0xE2C28C, (0xD9A86C, 0xB9844E, 0xE6BC84, 0xA4703E, 0xC8945A, 0x936236)),
    "park":   (0x6F8A5A, 0x9CC46A, 0x5CB8EE, 0x7FA35C, (0x8A6A52, 0x6B4E3C, 0x9C7A5E, 0x5E4434, 0x7E5E48, 0x54402F)),
    "desert": (0xC0623A, 0xE59A5C, 0x3FC4D2, 0xE2B47A, (0xC8703E, 0xA4532E, 0xD98A50, 0x8E4426, 0xB8623A, 0x7A3A22)),
    "harbor": (0x7C8798, 0xC9D1DA, 0x2F9ED8, 0x8E99A8, (0x8A7A70, 0x6E625A, 0x9C8C80, 0x5E524A, 0x7E6E64, 0x544840)),
    "blossom":(0x7F9A6A, 0xB9D98A, 0x6CC6E8, 0x8FB46A, (0x8A6A52, 0x6B4E3C, 0x9C7A5E, 0x5E4434, 0x7E5E48, 0x54402F)),
    "autumn": (0x8A7A5A, 0xD9B45A, 0x5CB0D8, 0xA08A52, (0x8A6A52, 0x6B4E3C, 0x9C7A5E, 0x5E4434, 0x7E5E48, 0x54402F))}[THEME]
if True:   # carved rock underside: faceted, uneven, with chunks hanging off (other worlds follow)
    import random as _r; rr = _r.Random(3)
    rk, rk2 = material("UnderRock", rgba(0x5E4636), 0.95), material("UnderRock2", rgba(0x4A3628), 0.95)
    # stacked rock strata, each a jittered, slightly offset ring: ledges and colour bands read as stone, not polygons
    shades = [material(f"Strata{i}", rgba(c), 0.95) for i, c in enumerate(DIO[4])]
    z, r = -1.75, 3.7
    for i in range(8):
        h = rr.uniform(0.45, 0.7); r2 = max(r * rr.uniform(0.8, 0.88) - 0.15, 0.2)
        bpy.ops.mesh.primitive_cone_add(vertices=12, radius1=r2, radius2=r, depth=h, location=(rr.uniform(-.15, .15), rr.uniform(-.15, .15), z - h / 2))
        o = bpy.context.active_object; o.name = "Strata"; o.data.materials.append(shades[i % len(shades)])
        for v in o.data.vertices:
            k = 1 + rr.uniform(-0.1, 0.1); v.co.x *= k; v.co.y *= k; v.co.z += rr.uniform(-0.06, 0.06)
        z -= h * 0.92; r = r2 * 1.06   # next band tucks in under a small ledge
    # boulders bulging out of the strata, a few glowing crystals, roots hanging from the soil
    for k in range(14):
        a = rr.uniform(0, 6.28); d = rr.uniform(0.4, 1.0); zz = rr.uniform(-4.2, -2.0); rad = (zz + 6.0) * 0.8 * d
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=rr.uniform(0.25, 0.45), location=(rad * math.cos(a), rad * math.sin(a), zz))
        o = bpy.context.active_object; o.name = "UnderChunk"; o.scale = (1, 1, rr.uniform(0.6, 1.1)); o.data.materials.append(shades[k % len(shades)])
    glow = material("Crystal", rgba({"night": 0x9FE8FF, "winter": 0xCFF2FF, "beach": 0xFF9EC8, "park": 0xB6F07A, "desert": 0xFFB25A, "harbor": 0x7FD8FF, "blossom": 0xFFB3D9, "autumn": 0xFFC24A}[THEME]), 0.2, emit=2.0 if THEME == "night" else 0.6)
    for x, y, zz, t in ((-2.2, -1.6, -2.6, 0.5), (-1.0, -2.4, -3.1, -0.4), (-2.6, 0.2, -2.9, 0.3)):
        for j in range(3): cone("Crystal", 0.09 - 0.02 * j, 0, 0.45 - 0.1 * j, (x + 0.08 * j, y - 0.05 * j, zz), glow, verts=5, rot=(t + 0.3 * j, -0.5, 0), smooth=False)
    root_m = material("Root", rgba(0x3E2A1C), 0.9)
    for k in range(9):
        a = rr.uniform(3.4, 5.6); L = rr.uniform(0.4, 0.9)   # front faces only: the ones the camera sees
        cyl("Root", 0.025, L, (3.3 * math.cos(a), 3.3 * math.sin(a), -1.9 - L / 2), root_m, verts=5)
else:
    cone("Under", 6.6 / math.sqrt(2) * 1.0, 0.25, 4.6, (0, 0, -4.05), dark, verts=4, rot=(math.pi, 0, math.radians(45)), smooth=False)
TOP = {"winter": 0xEEF3FA, "beach": 0xF2D9A6, "park": 0xA6C86A, "night": 0x7A74A8, "desert": 0xEBC085, "harbor": 0xBFC8D2, "blossom": 0xB4D88C, "autumn": 0xD2B062}[THEME]
box("Snow", (7.5, 7.5, 0.2), (0, 0, -0.08), material("SnowTop", rgba(TOP), 0.8), bevel=0.12)
ice = material("Ice", rgba(0xD8ECFA), 0.15)
for i in range(15 if THEME == "winter" else 0):
    t = -3.4 + i * 0.48; d = 0.18 + 0.14 * ((i * 7) % 3) / 2
    cone("Icicle", 0.06, 0, d, (t, -3.72, -0.18 - d / 2), ice, verts=8, rot=(math.pi, 0, 0))
    cone("Icicle", 0.06, 0, d, (-3.72, t, -0.18 - d / 2), ice, verts=8, rot=(math.pi, 0, 0))

# --- wider ring road around the lot, so a truck can drive laps
LOT_C = (0.4, -0.8)
box("Road", (5.0, 4.6, 0.03), (LOT_C[0], LOT_C[1], 0.03), material("Road", rgba(0x7E8296), 0.9), bevel=0.02)
box("Lot", (3.6, 3.2, 0.04), (LOT_C[0], LOT_C[1], 0.06), material("Lot", rgba(0xF4F1EA), 0.7), bevel=0.02)
dash = material("Dash", rgba(0xFFC93C), 0.5)
for k in range(5):
    box("Dash", (0.32, 0.06, 0.012), (-1.0 + k * 0.9, -3.47 + 0.72, 0.05), dash)   # bottom lane marks

parked = []
def place(o, x, y, rot=0):
    o.location = (x, y, 0.08); o.rotation_euler = (0, 0, math.radians(rot)); parked.append(o); return o
place(truck4("yellow", 2), 0.9, -1.6, 0)
place(truck4("red"), -0.6, -1.6, 0)
place(truck4("blue"), -0.7, 0.1, 90)
place(truck4("green"), 1.75, -0.15, 180)

# --- stalls with snow on the awnings, visitors in front
snowcap = material("SnowCap", rgba(0xFFFFFF), 0.7)
DIORAMA = True   # mountain, river, waterfall, carved rock: every world, coloured per world (DIO)
SX = -0.9 if DIORAMA else -2.2   # stalls step right to make room for the mountain
STALLS = []
for i, col in enumerate(("red", "blue", "purple")):
    s = stall(SX + 1.45 * i, 2.75, col, 0xFFE0A3); STALLS.append((s, f"stall_{col}")); s.location.z = 0.08
    if THEME == "winter": box("AwningSnow", (1.16, 0.2, 0.05), (s.location.x, s.location.y + 0.2, 1.29), snowcap, bevel=0.025, rot=(math.radians(-18), 0, 0))
people = []
for i, (sk, hr, top, pose) in enumerate(((SKINS[1], HAIRS[0], 0xEF476F, "wave"), (SKINS[3], HAIRS[3], 0x3A86FF, "eat"), (SKINS[4], HAIRS[1], 0x3FAE5A, "cheer"))):
    p = person3(sk, hr, top, mood="happy", pose=pose, name=f"P{i}"); p.location = (SX + 0.2 + 1.45 * i, 2.0, 0.08); p.scale = (0.8, 0.8, 0.8)
    people.append(p)

# --- details: pines, snowman, lamp posts, fair sign
for x, y, s in (((-3.1, -2.7, 1.1),) if THEME in ("winter", "night") else ()) + ((3.25, 2.9, 1.2), (3.3, -2.8, 1.0), (3.3, 1.0, 0.8)) + (() if DIORAMA else ((-3.15, 0.7, 0.9),)):
    pine(x, y, s)

# --- diorama: a faceted mountain in the back-left corner, a spring at its foot, a river down the left side
#     and a waterfall pouring off the front-left face into mist. Water is one ribbon, v running downstream,
#     so Unity scrolls its texture to make it flow.
water = []
if DIORAMA:
    import bmesh, random
    rnd = random.Random(7)
    rock, cap = material("Rock", rgba(DIO[0]), 0.85), material("RockCap", rgba(DIO[1]), 0.8); rock2 = material("RockDark", rgba(DIO[4][3]), 0.9)
    def peak(x, y, r, h, top):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1, location=(x, y, 0))
        o = bpy.context.active_object; o.name = "Mountain"
        for v in o.data.vertices:
            v.co.x *= r * rnd.uniform(0.85, 1.1); v.co.y *= r * rnd.uniform(0.85, 1.1)
            v.co.z = max(v.co.z, -0.05) * h * rnd.uniform(0.9, 1.08)
        o.data.materials.append(rock); o.data.materials.append(cap)
        for f in o.data.polygons: f.material_index = 1 if f.center.z > h * top else 0
        return o
    if THEME == "winter": peak(-2.85, 2.7, 1.05, 2.5, 0.45); peak(-1.5, 3.15, 0.8, 1.9, 0.45)
    elif THEME == "night": peak(-2.75, 2.75, 1.05, 2.3, 0.62); peak(-1.75, 3.15, 0.75, 1.35, 0.7); peak(-3.2, 1.75, 0.55, 0.75, 0.8)
    for x, y, s in () if THEME != "night" else ((-2.05, 2.2, 0.22), (-3.35, 0.35, 0.16), (-2.5, -0.35, 0.18), (-3.4, -1.55, 0.2), (-2.45, 1.45, 0.14)):
        ball("Boulder", s, (x, y, 0.02), rock2, scale=(1.2, 1, 0.7), segs=8); bpy.ops.object.shade_flat()
    def smooth(pts, n=3):
        for _ in range(n):
            q = [pts[0]]
            for a, b in zip(pts, pts[1:]): q += [tuple(a[k] * 0.75 + b[k] * 0.25 for k in range(3)), tuple(a[k] * 0.25 + b[k] * 0.75 for k in range(3))]
            pts = q + [pts[-1]]
        return pts
    Z = 0.04
    bed = smooth([(-2.35, 1.95, Z), (-2.85, 1.25, Z), (-2.75, 0.45, Z), (-3.05, -0.3, Z), (-3.4, -0.75, Z), (-3.78, -0.95, Z)])
    fall = [(-3.84, -0.95, Z - 0.02), (-3.86, -0.95, -1.9)]
    def ribbon(name, pts, side, w, mat):
        bm = bmesh.new(); uv = bm.loops.layers.uv.new(); rows, v = [], 0.0
        for i, p in enumerate(pts):
            if i: v += math.dist(p, pts[i - 1])
            a, b = pts[max(i - 1, 0)], pts[min(i + 1, len(pts) - 1)]
            d = (b[0] - a[0], b[1] - a[1]); L = math.hypot(*d) or 1
            nx, ny = (-d[1] / L, d[0] / L) if side is None else side
            rows.append(((bm.verts.new((p[0] + nx * w, p[1] + ny * w, p[2])), bm.verts.new((p[0] - nx * w, p[1] - ny * w, p[2]))), v))
        for (r0, v0), (r1, v1) in zip(rows, rows[1:]):
            f = bm.faces.new((r0[0], r0[1], r1[1], r1[0]))
            for lp, uvv in zip(f.loops, ((0, v0), (1, v0), (1, v1), (0, v1))): lp[uv].uv = uvv
        me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
        o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); o.data.materials.append(mat); return o
    wmat = material("Water", rgba(DIO[2]), 0.15, emit=0.25)
    bank = material("Bank", rgba(DIO[3]), 0.9)
    if THEME == "beach":
        # Boardwalk: a lagoon along the left side spilling off the edge, a pier with a bobbing boat,
        # a striped lighthouse on a rocky point, umbrellas on the front sand. No mountain, no river.
        sand2 = material("WetSand", rgba(0xD9B47A), 0.9); foam = material("Foam", rgba(0xFFFFFF), 0.6)
        shore = smooth([(-3.2, 2.3, Z), (-2.95, 1.2, Z), (-3.15, 0.0, Z), (-2.9, -1.4, Z), (-3.1, -2.4, Z), (-3.35, -3.3, Z)])
        ribbon("Bank", [(x, y, Z - 0.012) for x, y, _ in shore], None, 0.82, sand2)
        ribbon("Foam", [(x + 0.66, y, Z + 0.004) for x, y, _ in shore], None, 0.045, foam)
        water.append(ribbon("Water", shore, None, 0.66, wmat))
        ribbon("Deep", [(x - 0.12, y, Z + 0.003) for x, y, _ in shore[2:-2]], None, 0.3, material("DeepWater", rgba(0x1E9FB0), 0.15))
        water.append(ribbon("Fall", [(-3.84, -0.55, Z - 0.02), (-3.86, -0.55, -1.9)], (0, 1), 0.5, wmat))
        for k in range(4): ball("MistPuff", 0.26, (-3.98, -0.55 + 0.28 * (k - 1.5), -1.95 - 0.04 * (k % 2)), foam, segs=12)
        wood, post = material("Plank", rgba(0x9A6A3C), 0.8), material("PlankDark", rgba(0x5E3B1C), 0.8)
        box("Pier", (1.4, 0.42, 0.06), (-3.05, 0.75, 0.14), wood, bevel=0.015)
        for x in (-3.65, -3.05, -2.45):
            for y in (0.57, 0.93): cyl("PierPost", 0.04, 0.3, (x, y, 0.02), post, verts=8)
        hull, deck, sail = material("BoatHull", rgba(0xEF476F), 0.5), material("BoatDeck", rgba(0xFFF3DF), 0.6), material("Sail", rgba(0xFFFFFF), 0.7)
        bx, by = -3.15, -1.35
        box("BoatHull", (0.42, 0.85, 0.2), (bx, by, 0.1), hull, bevel=0.08)
        box("BoatDeck", (0.34, 0.7, 0.04), (bx, by, 0.21), deck, bevel=0.02)
        cyl("BoatMast", 0.018, 0.75, (bx, by + 0.05, 0.58), post, verts=8)
        bpy.ops.mesh.primitive_cone_add(vertices=3, radius1=0.3, depth=0.6, location=(bx, by - 0.05, 0.6)); o = bpy.context.active_object
        o.name = "BoatSail"; o.scale = (0.08, 1, 1); o.data.materials.append(sail); bpy.ops.object.shade_flat()
        # rocky point + lighthouse, back-left corner
        for x, y, r_ in ((-2.95, 2.95, 0.62), (-2.45, 3.25, 0.4), (-3.3, 2.45, 0.38), (-2.6, 2.6, 0.3)):
            bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=r_, location=(x, y, 0.05)); o = bpy.context.active_object
            o.name = "PointRock"; o.scale = (1, 1, 0.6); o.data.materials.append(rock)
        red, wht = material("LHRed", rgba(0xE8453C), 0.5), material("LHWhite", rgba(0xFFF8EE), 0.5)
        z0, r0 = 0.3, 0.4
        for k in range(4):
            h = 0.48; r1 = r0 - 0.04
            bpy.ops.mesh.primitive_cone_add(vertices=20, radius1=r0, radius2=r1, depth=h, location=(-2.95, 2.95, z0 + h / 2))
            o = bpy.context.active_object; o.name = "Lighthouse"; o.data.materials.append(red if k % 2 == 0 else wht); bpy.ops.object.shade_smooth()
            z0 += h; r0 = r1
        cyl("LHGallery", r0 + 0.1, 0.06, (-2.95, 2.95, z0 + 0.03), post, verts=20)
        cyl("LHLamp", r0 - 0.05, 0.32, (-2.95, 2.95, z0 + 0.22), material("LHLamp", rgba(0xFFE08A), 0.2, emit=3.0), verts=16)
        bpy.ops.mesh.primitive_cone_add(vertices=16, radius1=r0 + 0.02, depth=0.3, location=(-2.95, 2.95, z0 + 0.53))
        bpy.context.active_object.data.materials.append(red)
        for x, c_ in ((1.75, 0xEF476F), (2.55, 0x3A86FF)):   # umbrellas + towels on the front sand
            cyl("UmbPole", 0.02, 0.7, (x, -3.42, 0.37), post, verts=6)
            bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=0.38, depth=0.2, location=(x, -3.42, 0.76)); bpy.context.active_object.data.materials.append(material(f"Umb{c_:x}", rgba(c_), 0.6))
            box("Towel", (0.3, 0.5, 0.015), (x + 0.3, -3.35, 0.03), material(f"Towel{c_:x}", rgba(c_), 0.8), bevel=0)
    elif THEME == "winter":
        # Winter Fair: twin snowy peaks with a cable car gliding down to a hut, a frozen lake with skaters,
        # a log cabin with chimney smoke, a frozen icefall over the edge. Gondola and Skaters export separately.
        ice, steel = material("LakeIce", rgba(0xBFE6F7), 0.08), material("Cable", rgba(0x3A3F4E), 0.5)
        pc = (-2.95, -0.9)
        bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=1, depth=0.05, location=(pc[0], pc[1], Z - 0.005))
        o = bpy.context.active_object; o.name = "LakeRim"; o.scale = (0.8, 1.48, 1); o.data.materials.append(material("SnowBank", rgba(0xFFFFFF), 0.8))
        bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=1, depth=0.02, location=(pc[0], pc[1], Z + 0.02))
        o = bpy.context.active_object; o.name = "Lake"; o.scale = (0.68, 1.36, 1); o.data.materials.append(ice)
        ribbon("Icefall", [(-3.84, -1.3, Z - 0.02), (-3.86, -1.3, -1.6)], (0, 1), 0.28, ice)
        for k in range(7): cone("Icicle", 0.05, 0, 0.3 + 0.12 * (k % 3), (-3.87, -1.3 + 0.08 * (k - 3), -1.65 - 0.06 * (k % 3)), ice, verts=6, rot=(math.pi, 0, 0))
        coat = (0xEF476F, 0x3A86FF)
        for k in range(2):   # two skaters on the ice
            a = k * math.pi; dx, dy = pc[0] + 0.35 * math.cos(a), pc[1] + 0.75 * math.sin(a)
            for o in (cone("Skaters", 0.08, 0.04, 0.26, (dx, dy, Z + 0.16), material(f"Coat{coat[k]:x}", rgba(coat[k]), 0.6), verts=10),
                      ball("Skaters", 0.055, (dx, dy, Z + 0.33), material("SkSkin", rgba(0xF1C27D), 0.6), segs=10),
                      ball("Skaters", 0.04, (dx, dy, Z + 0.37), material(f"Hat{coat[k]:x}", rgba(0xFFFFFF if k else 0xFFD23F), 0.6), segs=8)):
                o.name = "Skaters"
        # log cabin + chimney smoke between the lake and the peaks
        log, roof = material("Log", rgba(0x7A4A2A), 0.8), material("RoofSnow", rgba(0xFFFFFF), 0.7)
        box("Cabin", (0.75, 0.6, 0.5), (-2.75, 1.15, 0.27), log, bevel=0.03)
        bpy.ops.mesh.primitive_cone_add(vertices=4, radius1=0.62, depth=0.4, location=(-2.75, 1.15, 0.72), rotation=(0, 0, math.pi / 4))
        o = bpy.context.active_object; o.scale = (1.0, 0.75, 1); o.data.materials.append(roof); bpy.ops.object.shade_flat()
        box("CabinDoor", (0.16, 0.02, 0.3), (-2.75, 0.84, 0.17), material("Door", rgba(0x4A2A16), 0.8), bevel=0.01)
        box("CabinWin", (0.14, 0.02, 0.12), (-2.95, 0.84, 0.32), material("CabinLight", rgba(0xFFD27A), 0.4, emit=2.0), bevel=0.01)
        cyl("Chimney", 0.07, 0.35, (-2.55, 1.25, 0.85), material("Brick", rgba(0x9A4A3A), 0.8), verts=8)
        for k in range(3): ball("Smoke", 0.09 + 0.04 * k, (-2.55 + 0.06 * k, 1.25, 1.12 + 0.2 * k), material("Smoke", rgba(0xE6E9F0), 0.9), segs=10)
        # cable car: summit pylon to a valley hut at the back-right; the gondola rides between #cableA and #cableB
        top_, bot_ = (-2.85, 2.7, 2.55), (2.85, 2.05, 1.25)
        cyl("Pylon", 0.05, 0.5, (top_[0], top_[1], top_[2] - 0.2), steel, verts=8)
        box("Hut", (0.55, 0.5, 0.45), (bot_[0], bot_[1], 0.24), material("HutRed", rgba(0xE8453C), 0.6), bevel=0.04)
        box("HutRoof", (0.65, 0.6, 0.08), (bot_[0], bot_[1], 0.5), roof, bevel=0.03)
        cyl("Pylon", 0.05, 0.85, (bot_[0], bot_[1], 0.9), steel, verts=8)
        d = [b - a for a, b in zip(top_, bot_)]; L = math.sqrt(sum(c * c for c in d))
        o = cyl("Cable", 0.012, L, tuple((a + b) / 2 for a, b in zip(top_, bot_)), steel, verts=6)
        o.rotation_euler = (0, math.acos(d[2] / L), math.atan2(d[1], d[0]))
        g = box("Gondola", (0.26, 0.2, 0.24), (top_[0], top_[1], top_[2] - 0.28), material("GondolaRed", rgba(0xEF476F), 0.5), bevel=0.05)
        cyl("Gondola", 0.012, 0.16, (top_[0], top_[1], top_[2] - 0.08), steel, verts=6)
        for nm, (x, y, z) in (("#cableA", top_), ("#cableB", bot_)):
            empty(nm, (x, y, z))   # parented to the island root with everything else below
    elif THEME == "park":
        # City Park: a Ferris wheel in the back corner, an oval pond with a fountain and ducks, spilling off the
        # front-left edge; flower beds and hedges. Wheel and Ducks export as their own meshes so Unity turns them.
        stone, steel = material("Stone", rgba(0xC9C3B8), 0.8), material("Steel", rgba(0xF4F1EA), 0.4)
        pc = (-2.95, -0.9)
        bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=1, depth=0.06, location=(pc[0], pc[1], Z - 0.01))
        o = bpy.context.active_object; o.name = "PondRim"; o.scale = (0.78, 1.45, 1); o.data.materials.append(stone)
        bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=1, depth=0.02, location=(pc[0], pc[1], Z + 0.022))
        o = bpy.context.active_object; o.name = "Water"; o.scale = (0.66, 1.33, 1); o.data.materials.append(wmat); water.append(o)
        water.append(ribbon("Fall", [(-3.84, -1.3, Z - 0.02), (-3.86, -1.3, -1.9)], (0, 1), 0.22, wmat))
        for k in range(3): ball("MistPuff", 0.22, (-3.97, -1.3 + 0.2 * (k - 1), -1.95), material("Mist", rgba(0xEAF6FF), 0.9), segs=12)
        for r_, h_, z_ in ((0.3, 0.1, 0.08), (0.18, 0.22, 0.2), (0.1, 0.08, 0.36)):   # fountain tiers + spout
            cyl("Fountain", r_, h_, (pc[0], pc[1], z_), stone, verts=16)
        bpy.ops.mesh.primitive_cone_add(vertices=10, radius1=0.08, depth=0.35, location=(pc[0], pc[1], 0.55)); bpy.context.active_object.data.materials.append(material("Spout", rgba(0xDFF6FF), 0.2, emit=0.4))
        duck, beak = material("Duck", rgba(0xFFD23F), 0.5), material("Beak", rgba(0xF28C28), 0.5)
        ducks = empty("Ducks", (pc[0], pc[1], Z))
        for k in range(3):
            a = k * 2.1; dx, dy = pc[0] + 0.42 * math.cos(a), pc[1] + 0.85 * math.sin(a)
            for o in (ball("DuckBody", 0.08, (dx, dy, Z + 0.06), duck, scale=(1, 1.4, 0.8), segs=12), ball("DuckHead", 0.05, (dx, dy + 0.09, Z + 0.14), duck, segs=10),
                      ball("DuckBeak", 0.025, (dx, dy + 0.14, Z + 0.13), beak, segs=8)):
                o.name = "Ducks"
        # Ferris wheel facing the camera, back-left corner
        wx, wy, wz, wr = -2.8, 2.75, 1.75, 1.25
        for sx_ in (-1, 1):   # A-frame legs
            for side in (-0.12, 0.12):
                o = cyl("WheelLeg", 0.04, 1.95, (wx + sx_ * 0.45, wy + side, wz / 2), steel, verts=8); o.rotation_euler = (0, -sx_ * 0.25, 0)
        bpy.ops.mesh.primitive_torus_add(major_radius=wr, minor_radius=0.04, major_segments=32, minor_segments=6, location=(wx, wy, wz), rotation=(math.pi / 2, 0, 0))
        o = bpy.context.active_object; o.name = "Wheel"; o.data.materials.append(steel)
        cols = (0xEF476F, 0x3A86FF, 0xFFB703, 0x3FAE5A, 0x9B5DE5, 0xFF8C42, 0x2BB3A8, 0xE8453C)
        for k in range(8):
            a = k * math.pi / 4
            o = cyl("Wheel", 0.018, wr, (wx + wr / 2 * math.cos(a), wy, wz + wr / 2 * math.sin(a)), steel, verts=6); o.rotation_euler = (0, math.pi / 2 - a, 0)
            box("Wheel", (0.2, 0.2, 0.22), (wx + wr * math.cos(a), wy - 0.02, wz + wr * math.sin(a) - 0.12), material(f"Cab{cols[k]:x}", rgba(cols[k]), 0.5), bevel=0.05)
        cyl("Wheel", 0.1, 0.3, (wx, wy, wz), material("Hub", rgba(0xE8453C), 0.5), rot=(math.pi / 2, 0, 0), verts=12)
        # flower beds + hedges
        hedge = material("Hedge", rgba(0x3F8F4A), 0.8)
        for x, y, w_, d_ in ((-3.0, -3.25, 1.2, 0.35), (2.2, -3.3, 1.1, 0.3)):
            box("Hedge", (w_, d_, 0.25), (x, y, 0.13), hedge, bevel=0.1)
            for k in range(6): ball("Flower", 0.06, (x - w_ / 2 + 0.12 + k * (w_ - 0.24) / 5, y, 0.29), material(f"Fl{k % 3}", rgba((0xEF476F, 0xFFD23F, 0xFFFFFF)[k % 3]), 0.5), segs=8)
    elif THEME == "desert":
        # Canyon: banded red mesas in the back-left corner, an oasis with palms down the left side spilling off
        # the edge, a hot-air balloon over the back-right. Balloon exports as Gondola so Unity can bob it.
        bands = [material(f"Mesa{i}", rgba(c), 0.9) for i, c in enumerate((0xC0623A, 0xD9804A, 0xB4532F, 0xE59A5C))]
        for x, y, w, d, n in ((-2.8, 2.7, 1.6, 1.4, 6), (-1.65, 3.2, 0.9, 0.7, 3), (-3.2, 1.45, 0.75, 0.9, 2)):
            z = 0
            for k in range(n):
                f = 1 - 0.05 * k; box("Mesa", (w * f, d * f, 0.32), (x, y, z + 0.16), bands[k % 4], bevel=0.06); z += 0.32
        pc = (-2.95, -0.9)
        bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=1, depth=0.05, location=(pc[0], pc[1], Z - 0.005))
        o = bpy.context.active_object; o.name = "OasisBank"; o.scale = (0.8, 1.4, 1); o.data.materials.append(bank)
        bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=1, depth=0.02, location=(pc[0], pc[1], Z + 0.02))
        o = bpy.context.active_object; o.name = "Water"; o.scale = (0.66, 1.26, 1); o.data.materials.append(wmat); water.append(o)
        water.append(ribbon("Fall", [(-3.84, -1.3, Z - 0.02), (-3.86, -1.3, -1.9)], (0, 1), 0.22, wmat))
        for k in range(3): ball("MistPuff", 0.22, (-3.97, -1.3 + 0.2 * (k - 1), -1.95), material("Mist", rgba(0xEAF6FF), 0.9), segs=12)
        palm(-3.35, 0.15, 0.8); palm(-2.45, -1.95, 0.7); palm(-3.4, -2.3, 0.6)
        for x, y, r_ in ((-2.2, 1.6, 0.2), (-3.5, 0.9, 0.16), (2.9, -3.35, 0.18)): ball("Boulder", r_, (x, y, 0.02), rock2, scale=(1.2, 1, 0.7), segs=8)
        bx_, by_, bz_, q = 3.3, -1.3, 2.3, 0.62   # front-right corner, over the cactus: clear of the UI above the island
        ball("Gondola", 0.6 * q, (bx_, by_, bz_), material("EnvRed", rgba(0xEF476F), 0.5), scale=(1, 1, 1.12), segs=24)
        bpy.ops.mesh.primitive_torus_add(major_radius=0.6 * q, minor_radius=0.07 * q, location=(bx_, by_, bz_)); o = bpy.context.active_object; o.name = "Gondola"; o.data.materials.append(material("EnvYellow", rgba(0xFFD23F), 0.5))
        cone("Gondola", 0.42 * q, 0.12 * q, 0.45 * q, (bx_, by_, bz_ - 0.62 * q), material("EnvRed", rgba(0xEF476F), 0.5))
        box("Gondola", (0.3 * q, 0.3 * q, 0.22 * q), (bx_, by_, bz_ - 0.95 * q), material("Basket", rgba(0x9A6A3C), 0.8), bevel=0.03)
        for dx, dy in ((-1, -1), (1, -1), (-1, 1), (1, 1)): cyl("Gondola", 0.01, 0.45 * q, (bx_ + 0.12 * q * dx, by_ + 0.12 * q * dy, bz_ - 0.65 * q), material("Rope", rgba(0x5E3B1C), 0.8), verts=4)
    elif THEME == "harbor":
        # Harbour: a sea inlet down the left side behind a stone quay, a tugboat at the quay, a dockside crane over
        # stacked shipping containers in the back-left corner, bollards and crates. Tug exports as Boat.
        quay, steel = material("Quay", rgba(0x9AA3B0), 0.8), material("Bollard", rgba(0x2E3442), 0.5)
        shore = smooth([(-3.0, 1.6, Z), (-3.05, 0.4, Z), (-3.0, -0.9, Z), (-3.05, -2.2, Z), (-3.1, -3.3, Z)])
        water.append(ribbon("Water", shore, None, 0.6, wmat))
        water.append(ribbon("Fall", [(-3.84, -1.6, Z - 0.02), (-3.86, -1.6, -1.9)], (0, 1), 0.45, wmat))
        for k in range(4): ball("MistPuff", 0.24, (-3.98, -1.6 + 0.26 * (k - 1.5), -1.95), material("Foam", rgba(0xFFFFFF), 0.6), segs=12)
        box("QuayEdge", (0.18, 5.0, 0.16), (-2.3, -0.9, 0.08), quay, bevel=0.03)
        for y in (-2.6, -1.3, 0.0, 1.2): cyl("Bollard", 0.06, 0.16, (-2.3, y, 0.22), steel, verts=10)
        hull, cab, fun = material("BoatHull", rgba(0xE8453C), 0.5), material("BoatCab", rgba(0xFFF8EE), 0.5), material("Funnel", rgba(0xFFB703), 0.5)
        tx, ty = -3.0, -0.6
        box("BoatHull", (0.5, 1.1, 0.24), (tx, ty, 0.1), hull, bevel=0.1)
        box("BoatCab", (0.36, 0.42, 0.26), (tx, ty + 0.15, 0.35), cab, bevel=0.04)
        cyl("BoatFunnel", 0.08, 0.26, (tx, ty - 0.12, 0.42), fun, verts=12)
        for k in range(3): ball("BoatTyre", 0.06, (tx + 0.26, ty - 0.35 + 0.35 * k, 0.12), steel, segs=8)
        cols = (0xEF476F, 0x3A86FF, 0x3FAE5A, 0xFFB703, 0x9B5DE5, 0xFF8C42)
        for k, (x, y, z) in enumerate(((-3.0, 2.3, 0), (-3.0, 3.05, 0), (-2.1, 2.3, 0), (-2.1, 3.05, 0), (-3.0, 2.3, 1), (-2.1, 3.05, 1), (-3.0, 3.05, 1))):
            box("Container", (0.85, 0.62, 0.5), (x, y, 0.27 + 0.52 * z), material(f"Box{cols[k % 6]:x}", rgba(cols[k % 6]), 0.6), bevel=0.03)
        crane = material("Crane", rgba(0xFFB703), 0.5)
        for x in (-1.45, -0.95):
            for y in (2.25, 3.15): box("Crane", (0.1, 0.1, 2.4), (x, y, 1.2), crane, bevel=0.02)
        box("Crane", (0.7, 1.1, 0.16), (-1.2, 2.7, 2.42), crane, bevel=0.03)
        o = box("Crane", (2.6, 0.18, 0.14), (-2.3, 2.7, 2.6), crane, bevel=0.03); o.rotation_euler = (0, math.radians(-8), 0)
        box("CraneCab", (0.36, 0.36, 0.3), (-1.2, 2.25, 2.0), material("CraneCab", rgba(0xE8453C), 0.5), bevel=0.04)
        cyl("CraneHook", 0.012, 0.8, (-3.2, 2.7, 2.35), steel, verts=4)
        for x, y in ((2.95, -3.35), (2.6, -3.4)): box("Crate", (0.28, 0.28, 0.28), (x, y, 0.15), material("Crate", rgba(0xB0814A), 0.8), bevel=0.03)
    elif THEME == "blossom":
        # Blossom garden: a koi pond with a red arched bridge down the left side spilling off the edge, a tea house
        # with a two-tier roof in the back-left corner, stone lanterns, petals on the grass. Koi export as Ducks.
        stone = material("Stone", rgba(0xC9C3B8), 0.8); red = material("BridgeRed", rgba(0xD9413A), 0.5)
        pc = (-2.95, -0.9)
        bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=1, depth=0.06, location=(pc[0], pc[1], Z - 0.01))
        o = bpy.context.active_object; o.name = "PondRim"; o.scale = (0.78, 1.45, 1); o.data.materials.append(stone)
        bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=1, depth=0.02, location=(pc[0], pc[1], Z + 0.022))
        o = bpy.context.active_object; o.name = "Water"; o.scale = (0.66, 1.33, 1); o.data.materials.append(wmat); water.append(o)
        water.append(ribbon("Fall", [(-3.84, -1.6, Z - 0.02), (-3.86, -1.6, -1.9)], (0, 1), 0.22, wmat))
        for k in range(3): ball("MistPuff", 0.22, (-3.97, -1.6 + 0.2 * (k - 1), -1.95), material("Mist", rgba(0xEAF6FF), 0.9), segs=12)
        for k in range(9):   # arched bridge across the pond's middle
            a = math.pi * k / 8; x = pc[0] - 0.75 * math.cos(a)
            box("Bridge", (0.2, 0.42, 0.05), (x, pc[1] + 0.25, 0.06 + 0.32 * math.sin(a)), red, bevel=0.01)
            if k % 2 == 0:
                for side in (-0.2, 0.2): cyl("Bridge", 0.02, 0.18, (x, pc[1] + 0.25 + side, 0.15 + 0.32 * math.sin(a)), red, verts=6)
        koi = empty("Ducks", (pc[0], pc[1], Z))
        for k, c_ in enumerate((0xFF8C42, 0xFFFFFF, 0xFF8C42)):
            a = k * 2.1 + 0.5
            ball("Ducks", 0.07, (pc[0] + 0.4 * math.cos(a), pc[1] - 0.6 + 0.5 * math.sin(a), Z + 0.035), material(f"Koi{c_:x}", rgba(c_), 0.4), scale=(0.6, 1.5, 0.4), segs=10)
        wood, roof = material("TeaWood", rgba(0x8A5A3A), 0.8), material("TeaRoof", rgba(0x4A4A62), 0.6)
        wall, z = material("TeaWall", rgba(0xFFF3DF), 0.7), 0.0
        for k in range(3):   # three-tier pagoda: wall, wide roof, step in
            f = 1 - 0.22 * k
            box("Pagoda", (0.95 * f, 0.95 * f, 0.5), (-2.85, 2.75, z + 0.25), wall if k else material("PagodaRed", rgba(0xD9413A), 0.6), bevel=0.03)
            bpy.ops.mesh.primitive_cone_add(vertices=4, radius1=1.0 * f, radius2=0.45 * f, depth=0.26, location=(-2.85, 2.75, z + 0.62), rotation=(0, 0, math.pi / 4))
            o = bpy.context.active_object; o.data.materials.append(roof); bpy.ops.object.shade_flat(); z += 0.75
        cyl("Spire", 0.04, 0.45, (-2.85, 2.75, z + 0.1), material("Gold", rgba(0xFFC93C), 0.4), verts=8)
        for x, y in ((-2.25, 1.55), (-3.5, 0.75), (-2.3, -2.7)):   # stone lanterns
            cyl("Lantern", 0.07, 0.3, (x, y, 0.15), stone, verts=8); box("Lantern", (0.2, 0.2, 0.14), (x, y, 0.37), material("LanternGlow", rgba(0xFFE3A3), 0.4, emit=1.2), bevel=0.02)
            bpy.ops.mesh.primitive_cone_add(vertices=4, radius1=0.2, depth=0.12, location=(x, y, 0.5), rotation=(0, 0, math.pi / 4)); bpy.context.active_object.data.materials.append(stone)
        tree(-3.35, 1.6, 0.8, 0xF7A8C8); tree(-2.2, -3.25, 0.75, 0xFBC4DA)
        petal = material("Petal", rgba(0xF9B8D0), 0.7); pr = random.Random(11)
        for k in range(60): cyl("Petal", 0.035, 0.01, (pr.uniform(-3.6, 3.6), pr.uniform(-3.6, 3.6), 0.025), petal, verts=6)
    elif THEME == "autumn":
        # Harvest farm: a red barn and a windmill in the back-left corner, a pumpkin patch and hay bales down the
        # left side, a duck pond spilling off the front-left edge. Windmill blades export as Wheel so Unity turns them.
        red, trim, roofm = material("Barn", rgba(0xB8432F), 0.7), material("Trim", rgba(0xFFF8EE), 0.6), material("BarnRoof", rgba(0x5E4A44), 0.7)
        bx0, by0 = -2.85, 1.05
        box("Barn", (1.0, 0.9, 0.75), (bx0, by0, 0.4), red, bevel=0.03)
        bpy.ops.mesh.primitive_cone_add(vertices=4, radius1=0.82, depth=0.5, location=(bx0, by0, 1.02), rotation=(0, 0, math.pi / 4))
        o = bpy.context.active_object; o.scale = (1.0, 0.78, 1); o.data.materials.append(roofm); bpy.ops.object.shade_flat()
        box("BarnDoor", (0.03, 0.45, 0.5), (bx0 + 0.51, by0, 0.28), trim, bevel=0.01)
        wx, wy = -2.85, 2.8
        bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=0.45, radius2=0.24, depth=2.3, location=(wx, wy, 1.15)); o = bpy.context.active_object; o.data.materials.append(trim)
        bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=0.34, depth=0.45, location=(wx, wy, 2.52)); bpy.context.active_object.data.materials.append(roofm)
        hub = (wx, wy - 0.38, 2.1); sail = material("Sail", rgba(0xEFE3CC), 0.7)
        for k in range(4):
            a = k * math.pi / 2 + 0.4
            o = box("Wheel", (0.2, 0.03, 1.1), (hub[0] + 0.58 * math.sin(a), hub[1], hub[2] + 0.58 * math.cos(a)), sail, bevel=0.01); o.rotation_euler = (0, a, 0)
        cyl("Wheel", 0.07, 0.12, hub, material("Hub", rgba(0x5E3B1C), 0.6), rot=(math.pi / 2, 0, 0), verts=10)
        pc = (-2.95, -2.1)
        bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=1, depth=0.05, location=(pc[0], pc[1], Z - 0.005))
        o = bpy.context.active_object; o.name = "PondRim"; o.scale = (0.7, 0.95, 1); o.data.materials.append(bank)
        bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=1, depth=0.02, location=(pc[0], pc[1], Z + 0.02))
        o = bpy.context.active_object; o.name = "Water"; o.scale = (0.58, 0.83, 1); o.data.materials.append(wmat); water.append(o)
        water.append(ribbon("Fall", [(-3.84, -2.1, Z - 0.02), (-3.86, -2.1, -1.9)], (0, 1), 0.2, wmat))
        for k in range(3): ball("MistPuff", 0.2, (-3.97, -2.1 + 0.2 * (k - 1), -1.95), material("Mist", rgba(0xEAF6FF), 0.9), segs=12)
        duck = material("Duck", rgba(0xFFFFFF), 0.5); empty("Ducks", (pc[0], pc[1], Z))
        for k in range(2): ball("Ducks", 0.07, (pc[0] + 0.25 * (k * 2 - 1), pc[1] + 0.2 * k, Z + 0.06), duck, scale=(1, 1.4, 0.8), segs=10)
        pump, stem = material("Pumpkin", rgba(0xF28C28), 0.6), material("Stem", rgba(0x4C7A3A), 0.7)
        for k in range(8):
            x, y = -3.4 + 0.42 * (k % 3) + 0.1 * (k // 3 % 2), 0.0 + 0.45 * (k // 3) - 0.35
            ball("Pumpkin", 0.13, (x, y, 0.1), pump, scale=(1, 1, 0.75), segs=12); cyl("Stem", 0.02, 0.08, (x, y, 0.22), stem, verts=6)
        hay = material("Hay", rgba(0xE8C25A), 0.9)
        for x, y in ((-2.2, 0.55), (-2.2, 0.15), (2.95, -3.3)): cyl("Hay", 0.2, 0.36, (x, y, 0.2), hay, rot=(0, math.pi / 2, 0), verts=14)
    else:
        ribbon("Bank", [(x, y, Z - 0.012) for x, y, _ in bed], None, 0.3, bank)
        water.append(ribbon("Water", bed, None, 0.2, wmat))
        water.append(ribbon("Fall", fall, (0, 1), 0.2, wmat))
        pool = wmat
        cyl("Spring", 0.34, 0.03, (-2.35, 1.98, Z), pool, verts=20)
        for k in range(4):   # stones ringing the spring
            a = k * 1.4 + 0.6; ball("Stone", 0.09, (-2.35 + 0.4 * math.cos(a), 1.98 + 0.36 * math.sin(a), 0.05), rock2, scale=(1.2, 1, 0.6), segs=8)
        mist = material("Mist", rgba(0xEAF6FF), 0.9)
        for k in range(4): ball("MistPuff", 0.22 + 0.05 * k, (-3.95, -0.95 + 0.18 * (k - 1.5), -1.95 - 0.05 * k), mist, segs=12)

white, coal, carrot = material("SnowmanWhite", rgba(0xFFFFFF), 0.6), material("Coal", rgba(0x1B1D24), 0.4), material("Carrot", rgba(0xF28C28), 0.5)
sx, sy = 1.95, -3.3
if THEME == "winter":
    ball("SnowBase", 0.3, (sx, sy, 0.3), white); ball("SnowMid", 0.22, (sx, sy, 0.72), white); ball("SnowHead", 0.16, (sx, sy, 1.04), white)
    cone("Nose", 0.04, 0, 0.18, (sx, sy - 0.22, 1.04), carrot, verts=12, rot=(math.pi / 2, 0, 0))
    for e in (-1, 1): ball("Eye", 0.025, (sx + e * 0.06, sy - 0.14, 1.1), coal)
    cyl("Scarf", 0.19, 0.07, (sx, sy, 0.88), material("Scarf", rgba(0xEF476F), 0.6), bevel=0.02)
    cyl("Hat", 0.11, 0.2, (sx, sy, 1.27), coal, bevel=0.02); cyl("HatBrim", 0.17, 0.03, (sx, sy, 1.18), coal, bevel=0.01)
lamps_before = {o.name for o in bpy.data.objects}
lamp_post(-2.4, -3.35); lamp_post(3.2, -3.35)
LAMPS = [o for o in bpy.data.objects if o.name not in lamps_before]
for o in bpy.data.objects:
    if o.name not in lamps_before and o.type == "LIGHT": o.data.energy = 30
for px in (-0.35, 1.15):
    cyl("SignPost", 0.04, 0.9, (px, -3.5, 0.45), material("StallWood", rgba(0x6B4426), 0.7))
box("SignBoard", (1.75, 0.08, 0.42), (0.4, -3.52, 0.72), material("SignRed", rgba(0xEF476F), 0.4), bevel=0.06)
if THEME == "winter": box("SignSnow", (1.8, 0.14, 0.06), (0.4, -3.52, 0.95), snowcap, bevel=0.03)
bpy.ops.object.text_add(location=(0.4, -3.57, 0.63), rotation=(math.pi / 2, 0, 0))
t = bpy.context.active_object; t.data.body = {"winter": "WINTER FAIR", "beach": "BOARDWALK", "park": "CITY PARK", "night": "NIGHT MARKET", "desert": "CANYON", "harbor": "HARBOUR", "blossom": "BLOSSOM", "autumn": "HARVEST"}[THEME]; t.data.align_x = "CENTER"; t.data.size = 0.24; t.data.extrude = 0.01
t.data.materials.append(material("SignText", rgba(0xFFF3DF), 0.4))

# --- the lap truck and steam puffs (moved per frame below)
lap = truck4("purple"); lap.scale = (0.62, 0.62, 0.62)
def rounded_rect(x0, y0, x1, y1, r, n=8):
    pts = []
    for cx, cy, a0 in ((x1 - r, y0 + r, -90), (x1 - r, y1 - r, 0), (x0 + r, y1 - r, 90), (x0 + r, y0 + r, 180)):
        for k in range(n + 1):
            a = math.radians(a0 + 90 * k / n); pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    pts.append(pts[0]); return pts
PATH = rounded_rect(-1.75, -2.75, 2.55, 1.15, 0.4)
seg = [math.dist(PATH[i], PATH[i + 1]) for i in range(len(PATH) - 1)]; TOTAL = sum(seg)
def along(u):
    d = (u % 1) * TOTAL
    for i, L in enumerate(seg):
        if d <= L:
            (ax, ay), (bx, by) = PATH[i], PATH[i + 1]; f = d / L
            return ax + (bx - ax) * f, ay + (by - ay) * f, math.atan2(by - ay, bx - ax)
        d -= L
steam_mat = material("Steam", rgba(0xFFFFFF), 0.9)
puffs = []
for o in parked:
    ky = 0.16 if "_1" in o.name else 0.66
    a = o.rotation_euler.z
    bx, by = o.location.x - math.sin(a) * ky, o.location.y + math.cos(a) * ky
    for k in range(3):
        puffs.append((ball("Puff", 0.15, (bx, by, 1.1), steam_mat, segs=16), bx, by, k / 3 + 0.17 * len(puffs)))

# --- everything under one root, turned 35 degrees for the three-quarter view
root = empty("IslandRoot")
for o in list(bpy.data.objects):
    if o.parent is None and o is not root and o.type != "CAMERA":
        o.parent = root
root.rotation_euler = (0, 0, math.radians(35))

p = math.radians(56); tz = -2.0
A.camera((0, -30 * math.sin(p), tz + 30 * math.cos(p)), (p, 0, 0), ortho=15.0)

def pose(f):
    u = f / FRAMES
    x, y, h = along(u); lap.location = (x, y, 0.06); lap.rotation_euler = (0, 0, h + math.pi / 2)
    for i, pp in enumerate(people):
        ph = (u * 3 + i / 3) % 1                       # three hops per loop each, staggered
        pp.location.z = 0.08 + 0.16 * max(0.0, math.sin(ph * 2 * math.pi)) ** 1.5
    for b, bx, by, off in puffs:
        q = (u * 2 + off) % 1                          # rise, grow, then fade to nothing
        b.location = (bx, by, 1.05 + 0.7 * q); s = (0.6 + 0.8 * q) * (1 - q) ** 0.6; b.scale = (s, s, s)

if MODE == "scene":   # leave the posed scene for another script (splash.py) to light and frame
    pose(10)
elif MODE == "fbx":
    # Terrain + water only. Trucks, stalls, people and lamps already ship as Unity models: mark them with
    # empties named @<model> so the game reuses them instead of carrying copies.
    pose(10)
    keep = {"IslandRoot"}
    marks = [(o, f"@truck_{o.name.split('_')[1]}" + ("_long" if o.name.endswith("_2") else "")) for o in parked]
    marks += [(o, f"@{m}") for o, m in STALLS] + [(pp, f"@person_{i}") for i, pp in enumerate(people)] + [(lap, "@lap_truck_purple")]
    drop = set(LAMPS) | {o for o in bpy.data.objects if o.type == "LIGHT" or o.name.startswith("Puff")}
    for o, m in marks:
        e = empty(m); e.matrix_world = o.matrix_world.copy(); drop |= {o, *o.children_recursive}
    for x in (-2.4, 3.2): e = empty("@lamp_post", (x, -3.35, 0.02)); e.parent = root; e.matrix_parent_inverse = root.matrix_world.inverted()
    for k, (x, y) in enumerate(PATH[:-1]): e = empty(f"#path{k:02d}", (x, y, 0.06)); e.parent = root; e.matrix_parent_inverse = root.matrix_world.inverted()
    for o in drop:
        if o.name in bpy.data.objects: bpy.data.objects.remove(o)
    bpy.ops.object.select_all(action="DESELECT")
    for o in bpy.data.objects:
        if o.type == "FONT":
            bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.convert(target="MESH"); o.select_set(False)
    boat = [o for o in bpy.data.objects if o.type == "MESH" and o.name.startswith("Boat")]
    wheel = [o for o in bpy.data.objects if o.type == "MESH" and o.name.split(".")[0] == "Wheel"]
    duckm = [o for o in bpy.data.objects if o.type == "MESH" and o.name.split(".")[0] in ("Ducks", "Skaters")]
    gond = [o for o in bpy.data.objects if o.type == "MESH" and o.name.split(".")[0] == "Gondola"]
    boat += wheel + duckm + gond   # kept out of the land mesh; joined separately below
    land = [o for o in bpy.data.objects if o.type == "MESH" and o not in water and o not in boat and o.name.split(".")[0] not in ("Fall", "Water")]
    flow = [o for o in bpy.data.objects if o.type == "MESH" and o.name.split(".")[0] in ("Fall", "Water")]
    def join(objs, name):
        bpy.ops.object.select_all(action="DESELECT")
        for o in objs: o.select_set(True)
        bpy.context.view_layer.objects.active = objs[0]
        bpy.ops.object.convert(target="MESH")   # applies bevels
        bpy.ops.object.join(); j = bpy.context.active_object; j.name = name
        mw = j.matrix_world.copy(); j.parent = None; j.matrix_world = mw
        return j
    root.rotation_euler = (0, 0, 0)
    bpy.context.view_layer.update()
    j = join(land, "Isle"); jw = join(flow, "Flow") if flow else None
    for grp, nm in ((boat[:len(boat) - len(wheel) - len(duckm) - len(gond)], "Boat"), (wheel, "Wheel"), (duckm, "Ducks"), (gond, "Gondola")):
        if grp:
            jj = join(grp, nm); c_ = sum((jj.matrix_world @ __import__("mathutils").Vector(b) for b in jj.bound_box), __import__("mathutils").Vector()) / 8
            bpy.context.scene.cursor.location = c_
            bpy.ops.object.origin_set(type="ORIGIN_CURSOR")   # pivot at its centre: wheel turns on its hub, ducks circle the pond
    for o in bpy.data.objects:
        if o.name.startswith(("@", "#")): mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
    bpy.ops.object.select_all(action="DESELECT")
    for o in bpy.data.objects:
        if o.type == "MESH" or o.name.startswith(("@", "#")): o.select_set(True)
    path = os.path.join(OUT, f"isle_{THEME}.fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH", "EMPTY"},
                             apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True,
                             use_mesh_modifiers=True, mesh_smooth_type="FACE", add_leaf_bones=False,
                             axis_forward="-Z", axis_up="Y")
    print("wrote", path, sum(len(o.data.polygons) for o in bpy.data.objects if o.type == "MESH"), "faces")
elif MODE not in ("test", "anim"):
    sc.cycles.samples = 48; pose(10); A.render(os.path.join(OUT, f"island_{THEME}.png"), 900, 1054)
elif MODE == "test":
    pose(10); A.render(os.path.join(OUT, "island2_test.png"), 1400, 1640)
else:
    os.makedirs(os.path.join(OUT, f"frames_{THEME}"), exist_ok=True)
    for f in range(FRAMES):
        pose(f); A.render(os.path.join(OUT, f"frames_{THEME}", f"f{f:03d}.png"), 700, 820)
