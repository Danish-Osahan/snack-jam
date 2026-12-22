"""Per-world dishes (board SJ-1). Same contract as snackjam_v2.dish: about 0.3 across, origin at the plate bottom, the
plate in the slot's colour, the food carries it too. Colour parts use materials named *_<slot> (Food2_red, ...) so
Unity's BoardView.Recolour moves them to each world's palette. Within a world every slot has its own silhouette:
shape, not only colour, tells dishes apart.

Run from the repo root:
    Blender -b -P art/blender/dishes.py -- sheet      # one render per world in its palette -> renders/dishes_<world>.png
"""
import math, os, random, sys
import bpy

sys.path.insert(0, os.path.join(os.getcwd(), "art", "blender"))
import snackjam_assets as A  # noqa: E402
from snackjam_assets import COLORS, box, cyl, empty, finish, material, rgba  # noqa: E402

V2 = None  # snackjam_v2 module dict, loaded lazily (Night's dishes and ball/prism)

# Mirrors Look.Palette in unity/.../BoardView.cs (red yellow blue green purple).
PALETTES = {
    "night": "EF476F FFB703 3A86FF 3FAE5A 9B5DE5",
    "beach": "FF6B5B FDD138 1CC8C8 A4E152 D27EEB",
    "snow": "C21E45 E8B23A 7EC8F2 1E7A5A 6A3D8F",
    "park": "FF6347 FFE45C 6FC1FF 58C45A AD89EE",
    "canyon": "C0502E D9A23C 4A6FA5 8FA86B 9C5A7E",
    "blossom": "E8577E FFD447 3F6FD8 7CC45E BD8CEA",
    "harbour": "E63B2E FFC72C 1F4E99 2BA88C 724EBD",
    "harvest": "B23A2A F0A030 4C6A9E 8A9A3A 6B2E6B",
}
SLOTS = ("red", "yellow", "blue", "green", "purple")


def v2():
    global V2
    if V2 is None:
        import runpy
        V2 = runpy.run_path(os.path.join(os.getcwd(), "art", "blender", "snackjam_v2.py"), run_name="sj")
    return V2


def ball(*a, **k): return v2()["ball"](*a, **k)


def tint(c, k=1.0, white=0.0, rough=0.3, name="Food2"):
    return material(f"{name}_{c}" if k == 1 and not white else f"{name}{int(k * 100)}w{int(white * 100)}_{c}", rgba(COLORS[c], k, white), rough)


def fixed(name, hexv, rough=0.5):  # never put a slot name in a fixed material's name
    return material(name, rgba(hexv), rough)


def torus(name, R, r, loc, mat, root, scale=(1, 1, 1), rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, location=loc, rotation=rot)
    o = finish(bpy.context.active_object, name, mat, root)
    o.scale = scale
    return o


def cone(name, r1, r2, depth, loc, mat, root, rot=(0, 0, 0), verts=32):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r1, radius2=r2, depth=depth, location=loc, rotation=rot)
    return finish(bpy.context.active_object, name, mat, root)


def plate(c, root):
    cyl("Plate", 0.16, 0.025, (0, 0, 0.012), tint(c, 1.0, 0.25, 0.25, "Plate"), root, verts=40, bevel=0.008)
    torus("PlateRim", 0.155, 0.014, (0, 0, 0.024), tint(c), root)


def stick(root, loc, h=0.16, rot=(0, 0, 0)):
    return cyl("Stick", 0.008, h, loc, fixed("Stick", 0xE9D3A8, 0.7), root, rot=rot, verts=8)


def glass(root, r=0.06, h=0.16):
    return torus("GlassRim", r, 0.007, (0, 0, 0.025 + h), fixed("CupRim", 0xFFFFFF, 0.2), root)


def beach_red(c, root):  # watermelon wedge leaning back, so its face shows from the game camera above
    w = empty("Wedge"); w.parent = root; w.location = (0, 0.05, 0.035); w.rotation_euler = (-1.1, 0, 0)
    flesh = prism("Flesh", [(-0.12, 0.02), (0.12, 0.02), (0.0, 0.15)], -0.035, 0.035, tint(c), w)
    flesh.rotation_euler = (math.pi / 2, 0, 0)
    box("Pith", (0.25, 0.072, 0.012), (0, 0, 0.016), fixed("Pith", 0xF4FBE8), w, bevel=0.004, seg=1)
    box("Rind", (0.26, 0.076, 0.03), (0, 0, 0.0), fixed("Rind", 0x2E8B3E), w, bevel=0.01)
    for x, z in ((-0.045, 0.06), (0.045, 0.06), (0.0, 0.11), (-0.02, 0.085), (0.022, 0.08)):
        ball("Pip", 0.009, (x, -0.037, z), fixed("Pip", 0x1B1D24), w, scale=(1, 0.5, 1.5), segs=8)


def beach_yellow(c, root):  # stack of pineapple rings with a cherry
    for k in range(3):
        torus("Ring", 0.075, 0.03, (0.01 * k, 0, 0.05 + k * 0.04), tint(c), root, scale=(1, 1, 0.7))
    ball("Cherry", 0.025, (0.02, 0, 0.16), fixed("Cherry", 0xC8102E, 0.3), root)


def beach_blue(c, root):  # slushie: coloured ice in a cup, dome on top, straw
    cone("Cup", 0.05, 0.068, 0.13, (0, 0, 0.09), tint(c, 1.0, 0.1), root)
    glass(root, 0.068, 0.13)
    ball("Dome", 0.068, (0, 0, 0.155), tint(c, 1.0, 0.3), root, scale=(1, 1, 0.6))
    cyl("Straw", 0.01, 0.16, (0.02, 0, 0.22), fixed("Straw", 0xFFFFFF, 0.4), root, rot=(0, 0.3, 0), verts=10)


def beach_green(c, root):  # coconut half with paper umbrella
    ball("Shell", 0.09, (0, 0, 0.09), fixed("CoconutShell", 0x7A4A28, 0.8), root, scale=(1, 1, 0.8))
    cyl("Milk", 0.085, 0.01, (0, 0, 0.15), tint(c, 1.0, 0.35), root)
    stick(root, (0.03, 0, 0.2), 0.12, (0, 0.25, 0))
    cone("Umbrella", 0.07, 0.0, 0.04, (0.045, 0, 0.27), tint(c), root)


def beach_purple(c, root):  # acai bowl topped with banana and berries
    ball("Bowl", 0.12, (0, 0, 0.08), fixed("Bowl", 0xF4EEE2, 0.3), root, scale=(1, 1, 0.55))
    cyl("Acai", 0.105, 0.02, (0, 0, 0.12), tint(c, 0.8), root)
    for a in (0.3, 1.1, 1.9):
        cyl("Banana", 0.022, 0.01, (math.cos(a) * 0.05, math.sin(a) * 0.05, 0.135), fixed("Banana", 0xFFF1B5), root)
    for a in (3.4, 4.2, 5.0):
        ball("Berry", 0.016, (math.cos(a) * 0.05, math.sin(a) * 0.05, 0.14), tint(c, 0.6), root, segs=12)


# ---------- Winter: candy apple, pretzel, snow cone, mint cookies, berry pie ----------
def snow_red(c, root):
    ball("Apple", 0.08, (0, 0, 0.11), tint(c, 1.0, 0.0, 0.15), root)
    stick(root, (0, 0, 0.21), 0.12)


def snow_yellow(c, root):  # pretzel: three loops
    m = tint(c, 0.75, 0.0, 0.5)
    torus("Loop", 0.05, 0.018, (-0.04, 0.01, 0.05), m, root)
    torus("Loop", 0.05, 0.018, (0.04, 0.01, 0.05), m, root)
    torus("Belly", 0.09, 0.018, (0, -0.01, 0.045), m, root, scale=(1, 0.75, 1))
    for x, y in ((-0.05, 0.04), (0.06, -0.02), (0.0, -0.07)):
        box("Salt", (0.01, 0.01, 0.01), (x, y, 0.07), fixed("Salt", 0xFFFFFF), root, bevel=0.002, seg=1)


def snow_blue(c, root):  # snow cone: paper cone, ice ball
    cone("Paper", 0.03, 0.07, 0.13, (0, 0, 0.09), fixed("Paper", 0xFFFFFF, 0.6), root)
    ball("Ice", 0.075, (0, 0, 0.18), tint(c, 1.0, 0.2, 0.5), root)


def snow_green(c, root):  # stack of mint cookies
    for k in range(3):
        cyl("Cookie", 0.075, 0.025, (0.008 * (k % 2), 0, 0.04 + k * 0.03), fixed("Cookie", 0x5A3522, 0.7), root, bevel=0.01)
        cyl("Cream", 0.07, 0.008, (0.008 * (k % 2), 0, 0.057 + k * 0.03), tint(c, 1.0, 0.4), root)


def snow_purple(c, root):  # berry pie with lattice
    crust = fixed("Crust", 0xE0A050, 0.6)
    cyl("PieBase", 0.13, 0.05, (0, 0, 0.045), crust, root, verts=40, bevel=0.015)
    cyl("Filling", 0.115, 0.01, (0, 0, 0.072), tint(c, 0.8), root)
    for k in (-0.06, 0, 0.06):
        box("Lattice", (0.022, 0.22, 0.012), (k, 0, 0.08), crust, root, bevel=0.004, seg=1)
        box("Lattice", (0.22, 0.022, 0.012), (0, k, 0.085), crust, root, bevel=0.004, seg=1)


# ---------- Park: hot dog, lemonade, cotton candy, wrap, grape ice pop ----------
def park_red(c, root):  # hot dog: sausage sticks out of both ends
    bun = fixed("Bun", 0xE59A3A, 0.45)
    for s in (-1, 1):
        ball("Bun", 0.1, (0, s * 0.03, 0.06), bun, root, scale=(1, 0.32, 0.3))
    ball("Sausage", 0.135, (0, 0, 0.09), tint(c, 0.85, 0.0, 0.35), root, scale=(1, 0.22, 0.22))
    for k in range(5):
        box("Mustard", (0.03, 0.008, 0.008), (-0.06 + k * 0.03, 0, 0.122), fixed("Mustard", 0xFFD43B), root,
            bevel=0.003, seg=1, rot=(0, 0, 0.6 if k % 2 else -0.6))

def park_yellow(c, root):  # lemonade: the drink is the cup, lemon wheel on the rim, straw
    cone("Lemonade", 0.05, 0.065, 0.15, (0, 0, 0.1), tint(c, 1.0, 0.25), root)
    glass(root, 0.065, 0.15)
    cyl("Lemon", 0.045, 0.014, (0.065, 0, 0.17), tint(c), root, rot=(math.pi / 2, 0, 0.3))
    cyl("Straw", 0.01, 0.12, (-0.02, 0, 0.21), fixed("Straw", 0xFFFFFF, 0.4), root, rot=(0, -0.3, 0), verts=10)


def park_blue(c, root):  # cotton candy cloud on a stick
    stick(root, (0, 0, 0.09), 0.14)
    rnd = random.Random(11)
    for _ in range(7):
        ball("Floss", 0.05, (rnd.uniform(-0.04, 0.04), rnd.uniform(-0.03, 0.03), 0.2 + rnd.uniform(-0.03, 0.04)),
             tint(c, 1.0, 0.35, 0.8), root, segs=16)


def park_green(c, root):  # wrap cut in half, two halves standing, filling on top
    for s in (-1, 1):
        cyl("Wrap", 0.055, 0.13, (s * 0.055, 0, 0.09), fixed("Tortilla", 0xF2D49B, 0.6), root, rot=(0, s * 0.3, 0))
        cyl("Filling", 0.046, 0.02, (s * 0.075, 0, 0.152), tint(c), root, rot=(0, s * 0.3, 0))


def park_purple(c, root):  # grape ice pop lying on the plate, stick out to one side
    box("Pop", (0.17, 0.11, 0.05), (-0.02, 0, 0.055), tint(c), root, bevel=0.03)
    stick(root, (0.1, 0, 0.045), 0.09, (0, math.pi / 2, 0))
    ball("Bite", 0.03, (-0.105, 0.04, 0.07), tint(c, 0.7), root, segs=12)


def canyon_red(c, root):
    cyl("Pot", 0.1, 0.09, (0, 0, 0.07), fixed("CastIron", 0x2A2A30, 0.6), root, bevel=0.02)
    for s in (-1, 1):
        torus("Handle", 0.025, 0.008, (s * 0.11, 0, 0.1), fixed("CastIron", 0x2A2A30, 0.6), root, rot=(math.pi / 2, 0, 0))
    cyl("Chili", 0.09, 0.02, (0, 0, 0.11), tint(c, 0.85, 0.0, 0.6), root)
    ball("Sour", 0.03, (0.02, 0, 0.12), fixed("SourCream", 0xFFF8EC), root, scale=(1, 1, 0.5))


def canyon_yellow(c, root):  # nachos: big chips standing in a heap, a little cheese
    rnd = random.Random(4)
    for k in range(10):
        a, r = k * 2.4, 0.03 + (k % 3) * 0.025
        o = prism("Chip", [(-0.05, -0.035), (0.05, -0.035), (0, 0.055)], 0, 0.008, tint(c, 0.9, 0.0, 0.6), root)
        o.location = (math.cos(a) * r, math.sin(a) * r, 0.06 + (k % 4) * 0.012)
        o.rotation_euler = (rnd.uniform(0.5, 1.1), 0, a + math.pi / 2)
    ball("Cheese", 0.035, (0.01, 0, 0.1), fixed("Queso", 0xFFC23C), root, scale=(1.2, 1, 0.35))
    for a in (1.0, 3.5):
        cyl("Jalapeno", 0.014, 0.006, (math.cos(a) * 0.04, math.sin(a) * 0.04, 0.11), fixed("PepperSlice", 0x4F9E45), root, verts=12)

def canyon_blue(c, root):  # blue-corn taco on its back, filling on top
    half = [(0.09 * math.cos(t), 0.09 * math.sin(t)) for t in [math.pi + k * math.pi / 12 for k in range(13)]]
    for y in (-0.03, 0.03):
        o = prism("Shell", half, -0.007, 0.007, tint(c, 0.85, 0.0, 0.6), root)
        o.rotation_euler = (math.pi / 2, 0, 0); o.location = (0, y, 0.125)
    ball("Lettuce", 0.08, (0, 0, 0.125), fixed("Lettuce", 0x8AD87E), root, scale=(0.95, 0.35, 0.28))
    ball("Meat", 0.07, (0, 0, 0.115), fixed("Meat", 0x8B4A2B), root, scale=(0.95, 0.3, 0.25))
    for x in (-0.04, 0.0, 0.04):
        ball("Tomato", 0.012, (x, 0, 0.145), fixed("Sauce", 0xD8342C), root, segs=8)

def canyon_green(c, root):  # three jalapenos
    for k, a in enumerate((-0.5, 0.2, 0.9)):
        o = ball("Pepper", 0.09, (math.cos(a) * 0.02, -0.04 + k * 0.04, 0.06), tint(c, 0.9, 0.0, 0.15), root, scale=(1, 0.28, 0.28))
        o.rotation_euler = (0, 0, a)
        cyl("Stem", 0.008, 0.03, (math.cos(a) * 0.1, -0.04 + k * 0.04 + math.sin(a) * 0.09, 0.07), fixed("Stem", 0x3B6B2A), root, rot=(0, math.pi / 2, a), verts=8)


def canyon_purple(c, root):  # prickly pear: oval fruit with spine dots
    ball("Pear", 0.075, (0, 0, 0.11), tint(c), root, scale=(0.85, 0.85, 1.15))
    spine = fixed("Spine", 0xFFF1C9)
    for k in range(10):
        a, z = k * 2.4, 0.06 + (k % 5) * 0.025
        ball("Spine", 0.006, (math.cos(a) * 0.062, math.sin(a) * 0.062, z), spine, root, segs=6)


# ---------- Blossom: strawberry mochi, castella, ramune, matcha roll, dango ----------
def blossom_red(c, root):  # strawberry mochi
    ball("Mochi", 0.08, (0, 0, 0.075), fixed("Mochi", 0xFFF6F2, 0.6), root, scale=(1, 1, 0.72))
    cone("Berry", 0.05, 0.0, 0.08, (0, 0, 0.165), tint(c, 1.0, 0.0, 0.3), root, rot=(math.pi, 0, 0))
    cone("Leaf", 0.04, 0.0, 0.012, (0, 0, 0.21), fixed("Calyx", 0x4F9E45), root, verts=5)

def blossom_yellow(c, root):  # castella cake slice
    box("Sponge", (0.16, 0.08, 0.09), (0, 0, 0.07), tint(c, 1.0, 0.25, 0.7), root, bevel=0.01)
    box("Top", (0.16, 0.08, 0.018), (0, 0, 0.122), fixed("Caramel", 0x8B4A2B, 0.6), root, bevel=0.006)


def blossom_blue(c, root):  # ramune bottle with a marble
    cyl("Bottle", 0.045, 0.14, (0, 0, 0.1), tint(c, 1.0, 0.3, 0.1), root)
    cone("Neck", 0.045, 0.02, 0.05, (0, 0, 0.195), tint(c, 1.0, 0.3, 0.1), root)
    ball("Marble", 0.018, (0, 0, 0.21), fixed("Marble", 0xEAF6FF, 0.1), root)
    cyl("Cap", 0.022, 0.02, (0, 0, 0.23), fixed("Cap", 0xFFFFFF, 0.4), root)


def blossom_green(c, root):  # matcha roll cake slices
    for s in (-1, 1):
        cyl("Roll", 0.06, 0.05, (s * 0.06, 0, 0.09), tint(c, 0.9, 0.0, 0.6), root, rot=(math.pi / 2, 0, 0))
        cyl("Swirl", 0.035, 0.052, (s * 0.06, 0, 0.09), fixed("Cream", 0xFFF8EC), root, rot=(math.pi / 2, 0, 0))


def blossom_purple(c, root):  # dango skewer, three balls
    stick(root, (0, 0, 0.06), 0.26, (0, math.pi / 2.6, 0))
    for k, w in enumerate((0.0, 0.35, 0.6)):
        ball("Dango", 0.04, (-0.07 + k * 0.07, 0, 0.06 + k * 0.035), tint(c, 1.0, w, 0.5), root)


# ---------- Harbour: lobster roll, fish and chips, mussels, sushi, octopus ----------
def harbour_red(c, root):
    ball("Bun", 0.11, (0, 0, 0.06), fixed("Bun", 0xE59A3A, 0.45), root, scale=(1, 0.5, 0.35))
    rnd = random.Random(8)
    for k in range(6):
        ball("Lobster", 0.025, (-0.07 + k * 0.028, rnd.uniform(-0.01, 0.01), 0.1), tint(c, 1.0, 0.1, 0.4), root, segs=12)
    ball("Herb", 0.008, (0.0, 0.0, 0.125), fixed("Herb", 0x2E8B3E), root, segs=6)


def harbour_yellow(c, root):  # battered fish and chips
    ball("Fish", 0.1, (-0.02, 0.03, 0.06), tint(c, 0.9, 0.0, 0.6), root, scale=(1, 0.45, 0.3))
    for k in range(6):
        box("Chip", (0.015, 0.015, 0.09), (0.05 + (k % 3) * 0.02, -0.05 + (k // 3) * 0.02, 0.05), fixed("Fry", 0xF7D36B, 0.6), root,
            bevel=0.004, seg=1, rot=(0.3 * (k % 2), 0.2, 0))
    cone("Lemon", 0.025, 0.0, 0.03, (-0.08, -0.06, 0.05), fixed("LemonWedge", 0xFFE45C), root)


def harbour_blue(c, root):  # mussels in a little pot
    cyl("Pot", 0.1, 0.06, (0, 0, 0.055), fixed("Enamel", 0xF4EEE2, 0.3), root, bevel=0.015)
    for k in range(6):
        a = k * math.tau / 6
        o = ball("Mussel", 0.04, (math.cos(a) * 0.05, math.sin(a) * 0.05, 0.1), tint(c, 0.55, 0.0, 0.2), root, scale=(1, 0.5, 0.35))
        o.rotation_euler = (0.4, 0, a)


def harbour_green(c, root):  # three sushi rolls
    for k in range(3):
        x = -0.07 + k * 0.07
        cyl("Nori", 0.032, 0.05, (x, 0, 0.055), tint(c, 0.6, 0.0, 0.6), root)
        cyl("Rice", 0.026, 0.052, (x, 0, 0.055), fixed("Rice", 0xFFFDF5, 0.7), root)
        cyl("Fill", 0.01, 0.054, (x, 0, 0.055), fixed("Salmon", 0xFF8A5B), root, verts=12)


def harbour_purple(c, root):  # little octopus
    m = tint(c)
    ball("Head", 0.06, (0, 0, 0.13), m, root, scale=(1, 1, 1.15))
    for k in range(6):
        a = k * math.tau / 6
        o = ball("Leg", 0.05, (math.cos(a) * 0.06, math.sin(a) * 0.06, 0.05), m, root, scale=(1, 0.3, 0.25))
        o.rotation_euler = (0, 0, a)
    for s in (-1, 1):
        ball("Eye", 0.012, (s * 0.022, -0.055, 0.14), fixed("Ink", 0x1B1D24), root, segs=8)


# ---------- Harvest: apples, corn, blueberry muffin, pear, grape jam ----------
def harvest_red(c, root):
    for x, y, z in ((-0.045, 0.02, 0.07), (0.045, 0.02, 0.07), (0, -0.03, 0.07)):
        ball("Apple", 0.048, (x, y, z), tint(c, 1.0, 0.0, 0.25), root)
        cyl("Stem", 0.005, 0.025, (x, y, z + 0.05), fixed("Stem", 0x5A3522), root, verts=6)


def harvest_yellow(c, root):  # corn cob with rows of kernels, husk peeled open
    for s in (-1, 1):
        o = ball("Husk", 0.13, (0, s * 0.055, 0.04), fixed("Husk", 0x9BBF5A, 0.6), root, scale=(1, 0.3, 0.1))
        o.rotation_euler = (s * -0.35, 0, 0)
    m = tint(c, 1.0, 0.0, 0.5)
    ball("Cob", 0.11, (0, 0, 0.075), m, root, scale=(1, 0.38, 0.38))
    for i in range(9):
        x = -0.088 + i * 0.022
        f = math.sqrt(max(0, 1 - (x / 0.11) ** 2))
        for a in (0.35, 0.95, 1.57, 2.2, 2.8):
            ball("Kernel", 0.011, (x, 0.042 * f * math.cos(a), 0.075 + 0.042 * f * math.sin(a)), m, root, segs=8)

def harvest_blue(c, root):  # blueberry muffin, berries on the dome
    cone("Case", 0.06, 0.075, 0.07, (0, 0, 0.06), tint(c, 1.0, 0.55, 0.6, "Case"), root, verts=16)
    ball("Top", 0.082, (0, 0, 0.105), fixed("Crust", 0xE0A050, 0.6), root, scale=(1, 1, 0.65))
    for k in range(9):
        a, rr = k * 2.4, 0.02 + (k % 3) * 0.022
        ball("Berry", 0.016, (math.cos(a) * rr, math.sin(a) * rr, 0.105 + 0.053 * math.sqrt(1 - (rr / 0.082) ** 2)), tint(c), root, segs=10)

def harvest_green(c, root):  # pear
    m = tint(c, 1.0, 0.0, 0.35)
    ball("Body", 0.07, (0, 0, 0.09), m, root)
    ball("Neck", 0.042, (0, 0, 0.16), m, root)
    cyl("Stem", 0.006, 0.04, (0.005, 0, 0.21), fixed("Stem", 0x5A3522), root, verts=6)
    ball("Leaf", 0.02, (0.025, 0, 0.21), fixed("PearLeaf", 0x4F9E45), root, scale=(1.4, 0.6, 0.25), segs=10)


def harvest_purple(c, root):  # jar of grape jam with a cloth lid tied on
    cyl("Jam", 0.065, 0.11, (0, 0, 0.08), tint(c, 0.8, 0.0, 0.2), root, bevel=0.012)
    cyl("Cloth", 0.08, 0.015, (0, 0, 0.14), fixed("Gingham", 0xFFFFFF, 0.8), root, verts=8)
    torus("Twine", 0.066, 0.006, (0, 0, 0.128), fixed("Twine", 0xC9A36A, 0.8), root)
    box("Label", (0.06, 0.01, 0.04), (0, -0.064, 0.08), fixed("Label", 0xFFF8EC, 0.6), root, bevel=0.004, seg=1)


def dish(color, world="night", name="Dish"):
    """The world's dish for a colour slot. Night keeps snackjam_v2.dish."""
    if world == "night":
        return v2()["dish"](color, name)
    root = empty(name)
    plate(color, root)
    globals()[f"{world}_{color}"](color, root)
    return root


def prism(*a, **k): return v2()["prism"](*a, **k)


def use_palette(world):
    for c, h in zip(SLOTS, PALETTES[world].split()):
        COLORS[c] = int(h, 16)


def sheet():
    """Per world: its five dishes in a row, three-quarter view, in the world's palette."""
    for world in PALETTES:
        A.clear()
        use_palette(world)
        A.stage(bg=0xF6F1FA)
        for i, c in enumerate(SLOTS):
            d = dish(c, world)
            d.location = (i * 0.42 - 0.84, 0, 0)
            d.scale = (1.0, 1.0, 1.0)
        A.camera((0, -2.2, 1.7), (math.radians(53), 0, 0), ortho=2.1)
        A.render(os.path.join(A.RENDERS, f"dishes_{world}.png"), 1500, 420)


if __name__ == "__main__" and "sheet" in sys.argv:
    sheet()


def unity():
    """dish_<world>_<slot>.fbx for every world after Night, in the art's base colours: Unity's BoardView.Recolour moves
    the *_<slot> materials to the world's palette, as it does for Night's dishes."""
    for world in PALETTES:
        if world == "night":
            continue
        for c in SLOTS:
            A.clear()
            v2()["export_fbx"](dish(c, world), f"dish_{world}_{c}")


if __name__ == "__main__" and "unity" in sys.argv:
    unity()


def icons():
    """Order-bubble icons for every world in its palette, straight into Unity's UI folder: dish_<slot>.png for Night,
    dish_<world>_<slot>.png for the rest (BoardView.DishIcon picks them). Same framing as snackjam_v2.dish_icons."""
    ui = os.path.join(os.getcwd(), "unity", "SnackJam", "Assets", "_Project", "Resources", "UI")
    for world in PALETTES:
        for c in SLOTS:
            A.clear()
            use_palette(world)
            A.stage()
            bpy.context.scene.render.film_transparent = True
            d = dish(c, world)
            d.scale = (3, 3, 3)
            A.camera((0, -2.2, 1.9), (math.radians(50), 0, 0), ortho=1.05)
            A.render(os.path.join(ui, f"dish_{c}.png" if world == "night" else f"dish_{world}_{c}.png"), 128, 128)
    use_palette("night")


if __name__ == "__main__" and "icons" in sys.argv:
    icons()
