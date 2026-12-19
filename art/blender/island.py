import math, os, runpy, sys, bpy
argv = sys.argv[sys.argv.index("--") + 1:]
OUT, MODE = argv[0], argv[1]          # MODE: test | anim | winter | beach | park | night
THEME = argv[2] if len(argv) > 2 else MODE if MODE in ("beach", "park", "night") else "winter"   # anim takes its theme as a third arg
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
    if THEME in ("park", "night"): return tree(x, y, s)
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
def tree(x, y, s):
    cyl("Trunk", 0.07 * s, 0.5 * s, (x, y, 0.25 * s), material("Trunk", rgba(0x6B4426), 0.8))
    ball("Crown", 0.45 * s, (x, y, 0.85 * s), material("Crown", rgba(0x4C9A4A), 0.7))
    ball("Crown2", 0.3 * s, (x + 0.2 * s, y - 0.1 * s, 1.15 * s), material("Crown", rgba(0x4C9A4A), 0.7))
A.clear(); A.stage(bg=0xDDEFF6); sc = bpy.context.scene
sc.render.film_transparent = True; sc.view_settings.exposure = -0.45
sc.cycles.samples = 64 if MODE == "test" else 24

# --- island body: snow top, earth block, rocky pyramid underneath, icicles on the two faces we see
earth, dark = material("Earth", rgba(0x8C5A3C), 0.9), material("EarthDark", rgba(0x6B4430), 0.9)
box("Earth", (7.4, 7.4, 1.4), (0, 0, -0.72), earth, bevel=0.35)
box("EarthDark", (7.0, 7.0, 0.6), (0, 0, -1.5), dark, bevel=0.3)
cone("Under", 6.6 / math.sqrt(2) * 1.0, 0.25, 4.6, (0, 0, -4.05), dark, verts=4, rot=(math.pi, 0, math.radians(45)), smooth=False)
TOP = {"winter": 0xEEF3FA, "beach": 0xF2D9A6, "park": 0xA6C86A, "night": 0x7A74A8}[THEME]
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
for i, col in enumerate(("red", "blue", "purple")):
    s = stall(-2.2 + 1.55 * i, 2.75, col, 0xFFE0A3); s.location.z = 0.08
    if THEME == "winter": box("AwningSnow", (1.16, 0.2, 0.05), (s.location.x, s.location.y + 0.2, 1.29), snowcap, bevel=0.025, rot=(math.radians(-18), 0, 0))
people = []
for i, (sk, hr, top, pose) in enumerate(((SKINS[1], HAIRS[0], 0xEF476F, "wave"), (SKINS[3], HAIRS[3], 0x3A86FF, "eat"), (SKINS[4], HAIRS[1], 0x3FAE5A, "cheer"))):
    p = person3(sk, hr, top, mood="happy", pose=pose, name=f"P{i}"); p.location = (-2.0 + 1.5 * i, 2.0, 0.08); p.scale = (0.8, 0.8, 0.8)
    people.append(p)

# --- details: pines, snowman, lamp posts, fair sign
for x, y, s in ((-3.1, -2.7, 1.1), (3.25, 2.9, 1.2), (-3.15, 0.7, 0.9), (3.3, -2.8, 1.0), (3.3, 1.0, 0.8)):
    pine(x, y, s)
white, coal, carrot = material("SnowmanWhite", rgba(0xFFFFFF), 0.6), material("Coal", rgba(0x1B1D24), 0.4), material("Carrot", rgba(0xF28C28), 0.5)
sx, sy = -2.95, -1.0
if THEME == "winter":
    ball("SnowBase", 0.3, (sx, sy, 0.3), white); ball("SnowMid", 0.22, (sx, sy, 0.72), white); ball("SnowHead", 0.16, (sx, sy, 1.04), white)
    cone("Nose", 0.04, 0, 0.18, (sx, sy - 0.22, 1.04), carrot, verts=12, rot=(math.pi / 2, 0, 0))
    for e in (-1, 1): ball("Eye", 0.025, (sx + e * 0.06, sy - 0.14, 1.1), coal)
    cyl("Scarf", 0.19, 0.07, (sx, sy, 0.88), material("Scarf", rgba(0xEF476F), 0.6), bevel=0.02)
    cyl("Hat", 0.11, 0.2, (sx, sy, 1.27), coal, bevel=0.02); cyl("HatBrim", 0.17, 0.03, (sx, sy, 1.18), coal, bevel=0.01)
lamps_before = {o.name for o in bpy.data.objects}
lamp_post(-2.4, -3.35); lamp_post(3.2, -3.35)
for o in bpy.data.objects:
    if o.name not in lamps_before and o.type == "LIGHT": o.data.energy = 30
for px in (-0.35, 1.15):
    cyl("SignPost", 0.04, 0.9, (px, -3.5, 0.45), material("StallWood", rgba(0x6B4426), 0.7))
box("SignBoard", (1.75, 0.08, 0.42), (0.4, -3.52, 0.72), material("SignRed", rgba(0xEF476F), 0.4), bevel=0.06)
if THEME == "winter": box("SignSnow", (1.8, 0.14, 0.06), (0.4, -3.52, 0.95), snowcap, bevel=0.03)
bpy.ops.object.text_add(location=(0.4, -3.57, 0.63), rotation=(math.pi / 2, 0, 0))
t = bpy.context.active_object; t.data.body = {"winter": "WINTER FAIR", "beach": "BOARDWALK", "park": "CITY PARK", "night": "NIGHT MARKET"}[THEME]; t.data.align_x = "CENTER"; t.data.size = 0.24; t.data.extrude = 0.01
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

if MODE not in ("test", "anim"):
    sc.cycles.samples = 48; pose(10); A.render(os.path.join(OUT, f"island_{THEME}.png"), 900, 1054)
elif MODE == "test":
    pose(10); A.render(os.path.join(OUT, "island2_test.png"), 1400, 1640)
else:
    os.makedirs(os.path.join(OUT, f"frames_{THEME}"), exist_ok=True)
    for f in range(FRAMES):
        pose(f); A.render(os.path.join(OUT, f"frames_{THEME}", f"f{f:03d}.png"), 700, 820)
