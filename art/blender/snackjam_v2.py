"""
Snack Jam art v2: ingredient dispenser with food-grain contents, truck v2 with more character,
and the Night Market play-screen diorama. Builds on the helpers in snackjam_assets.py.

Run from the repo root:
    blender --background --python art/blender/snackjam_v2.py              # everything
    blender --background --python art/blender/snackjam_v2.py -- trucks   # one part: trucks | dispenser | market
"""

import math
import os
import random
import sys

import bpy
from mathutils import Vector

sys.path.insert(0, os.path.join(os.getcwd(), "art", "blender"))
import snackjam_assets as A  # noqa: E402
from snackjam_assets import BRASS, CHROME, COLORS, CREAM, RUBBER, box, cyl, empty, finish, material, rgba  # noqa: E402

RENDERS = A.RENDERS
DISH_TOPPER = True  # truck roof shows the dish it sells (kitchen v3); False = v2 food icons

# dark, base, light, fleck, grain scale. Each food has its own grain look, not just its own colour.
GRAIN = {
    "red": (0xB8203F, 0xEF476F, 0xFF8095, 0xFF9F1C, 60),     # tomato powder, orange flecks
    "blue": (0x1F5FCC, 0x3A86FF, 0x80B2FF, 0xFFFFFF, 70),    # blueberry sugar, white sparkle
    "green": (0x23753A, 0x3FAE5A, 0x8AD87E, 0xE2F7C4, 32),   # lettuce flakes, bigger pieces
    "yellow": (0xD98E00, 0xFFB703, 0xFFD45C, 0xFFF3C4, 40),  # cheese crumbs
    "purple": (0x6A35B0, 0x9B5DE5, 0xC79DF6, 0xFFFFFF, 55),  # onion bits, white flecks
}


# ---------- helpers ----------

def ball(name, r, loc, mat, parent=None, scale=(1, 1, 1), segs=32):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=r, segments=segs, ring_count=segs // 2, location=loc)
    o = bpy.context.active_object
    o.scale = scale
    return finish(o, name, mat, parent)


def prism(name, pts, z0, z1, mat, parent=None, bevel=0.01):
    """Extrude a counter-clockwise 2D outline between two heights."""
    n = len(pts)
    verts = [(x, y, z0) for x, y in pts] + [(x, y, z1) for x, y in pts]
    faces = [list(range(n))[::-1], list(range(n, 2 * n))]
    faces += [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)]
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.update()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    return finish(o, name, mat, parent, bevel, 2)


def grain_material(col):
    """Granular food: every Voronoi cell is one grain with its own shade, a few are flecks."""
    name = f"Grain_{col}"
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    dark, base, light, fleck, scale = GRAIN[col]
    m = material(name, rgba(base), rough=0.7)
    nt = m.node_tree
    nodes, links = nt.nodes, nt.links
    p = nodes["Principled BSDF"]
    tc = nodes.new("ShaderNodeTexCoord")
    vor = nodes.new("ShaderNodeTexVoronoi")
    vor.inputs["Scale"].default_value = scale * 2.2
    links.new(tc.outputs["Object"], vor.inputs["Vector"])
    bw = nodes.new("ShaderNodeRGBToBW")
    links.new(vor.outputs["Color"], bw.inputs["Color"])
    ramp = nodes.new("ShaderNodeValToRGB")
    cr = ramp.color_ramp
    cr.interpolation = "CONSTANT"
    cr.elements[0].position = 0.0
    cr.elements[0].color = rgba(dark)
    cr.elements[1].position = 0.8
    cr.elements[1].color = rgba(fleck)
    cr.elements.new(0.3).color = rgba(base)
    cr.elements.new(0.62).color = rgba(light)
    links.new(bw.outputs["Val"], ramp.inputs["Fac"])
    links.new(ramp.outputs["Color"], p.inputs["Base Color"])
    bump = nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.8
    bump.invert = True
    links.new(vor.outputs["Distance"], bump.inputs["Height"])
    links.new(bump.outputs["Normal"], p.inputs["Normal"])
    if col == "blue":  # sugar glints
        p.inputs["Specular IOR Level"].default_value = 0.9
        p.inputs["Roughness"].default_value = 0.35
    return m


# ---------- ingredient dispenser (silo v2) ----------

def dispenser(colors, height=2.0, seed=0, name="Dispenser"):
    """Glass dispenser on brass posts with a painted cap and funnel. Origin on the ground under the spout.
    `colors` bottom to top, at most 10 layers. Contents are preview only; the game simulates its own grains."""
    root = empty(name)
    glass = material("SiloGlass2", rgba(0xE6F4F8), rough=0.03, glass=True)
    brass = material("Brass", rgba(BRASS), rough=0.3, metal=0.75)
    paint = material("DispenserPaint", rgba(0xC9441F), rough=0.4)
    cream = material("Cream", rgba(CREAM), rough=0.5)
    R = 0.36
    base = 0.62

    bpy.ops.mesh.primitive_cylinder_add(vertices=48, radius=R, depth=height, location=(0, 0, base + height / 2))
    tube = bpy.context.active_object
    sol = tube.modifiers.new("shell", "SOLIDIFY")
    sol.thickness = 0.02
    bpy.ops.object.modifier_apply(modifier=sol.name)
    finish(tube, "Tube", glass, root, bevel=0.02, seg=3)

    for z in (base, base + height):
        bpy.ops.mesh.primitive_torus_add(major_radius=R + 0.025, minor_radius=0.035, location=(0, 0, z))
        finish(bpy.context.active_object, "Ring", brass, root)
    post_h = base + height + 0.05
    for k in range(4):
        a = math.pi / 4 + k * math.pi / 2
        cyl("Post", 0.03, post_h, (math.cos(a) * (R + 0.06), math.sin(a) * (R + 0.06), post_h / 2), brass, root)
        ball("PostKnob", 0.045, (math.cos(a) * (R + 0.06), math.sin(a) * (R + 0.06), post_h + 0.02), brass, root)

    ball("Cap", R + 0.06, (0, 0, base + height + 0.02), paint, root, scale=(1, 1, 0.42))
    ball("CapKnob", 0.07, (0, 0, base + height + 0.2), brass, root)
    bpy.ops.mesh.primitive_cone_add(vertices=48, radius1=0.09, radius2=R + 0.03, depth=0.3, location=(0, 0, base - 0.15))
    finish(bpy.context.active_object, "Funnel", paint, root, bevel=0.015, seg=2)
    cyl("Spout", 0.07, 0.16, (0, 0, base - 0.37), brass, root, bevel=0.02)
    # valve wheel on the front of the spout
    bpy.ops.mesh.primitive_torus_add(major_radius=0.07, minor_radius=0.014, location=(0, -0.1, base - 0.34))
    wheel = finish(bpy.context.active_object, "Valve", paint, root)
    wheel.rotation_euler = (math.pi / 2, 0, 0)
    box("ValveSpoke", (0.13, 0.015, 0.02), (0, -0.1, base - 0.34), paint, root, bevel=0.005, seg=2)
    box("ValveSpoke", (0.02, 0.015, 0.13), (0, -0.1, base - 0.34), paint, root, bevel=0.005, seg=2)
    # name plate on the front ring
    box("Plate", (0.3, 0.03, 0.11), (0, -(R + 0.045), base + 0.11), cream, root, bevel=0.015)

    if colors:
        rnd = random.Random(seed)
        layer = (height - 0.35) / 10
        z = base + 0.02
        for i, col in enumerate(colors):
            o = cyl(f"Grains{i}", R - 0.022, layer * 1.08, (0, 0, z + layer / 2), grain_material(col), root, verts=48)
            o.rotation_euler = (rnd.uniform(-0.035, 0.035), rnd.uniform(-0.035, 0.035), 0)
            z += layer
        ball("Mound", R - 0.022, (0, 0, z - layer * 0.1), grain_material(colors[-1]), root, scale=(1, 1, 0.35), segs=48)
    return root


# ---------- truck v2 ----------

def topper(color, y, z, parent):
    """Big food sign on the roof: the thing you read first from above."""
    c = COLORS[color]
    m = material(f"Food2_{color}", rgba(c), rough=0.3)
    deep = material(f"Food2Dark_{color}", rgba(c, 0.6), rough=0.4)
    leaf = material("Leaf", rgba(0x2E8B3E), rough=0.5)
    cream = material("Cream", rgba(CREAM), rough=0.5)
    cyl("SignBase", 0.21, 0.05, (0, y, z + 0.025), cream, parent, bevel=0.02)
    t = z + 0.05
    if color == "red":  # tomato
        ball("Tomato", 0.17, (0, y, t + 0.14), m, parent, scale=(1, 1, 0.8))
        for i in range(5):
            a = i * math.tau / 5
            box("Leaf", (0.12, 0.04, 0.018), (math.cos(a) * 0.05, y + math.sin(a) * 0.05, t + 0.27), leaf, parent,
                bevel=0.008, rot=(0, 0.3, a))
        cyl("Stem", 0.018, 0.07, (0, y, t + 0.3), leaf, parent)
    elif color == "blue":  # blueberry cluster
        for dx, dy, dz in ((-0.08, -0.03, 0.1), (0.08, -0.03, 0.1), (0, 0.07, 0.1), (0, 0, 0.22)):
            ball("Berry", 0.1, (dx, y + dy, t + dz), m, parent)
            ball("Crown", 0.03, (dx, y + dy, t + dz + 0.095), deep, parent, scale=(1, 1, 0.5))
    elif color == "green":  # lettuce head
        for i in range(7):
            a = i * math.tau / 7
            o = ball("LettuceLeaf", 0.11, (math.cos(a) * 0.08, y + math.sin(a) * 0.08, t + 0.1), m, parent,
                     scale=(1, 0.55, 0.5))
            o.rotation_euler = (0.5, 0, a + math.pi / 2)
        ball("LettuceHeart", 0.09, (0, y, t + 0.14), material("LettuceLight", rgba(0x8AD87E), 0.5), parent)
    elif color == "yellow":  # cheese wedge with holes
        prism("Cheese", [(-0.18, -0.13), (0.18, -0.13), (0.0, 0.17)], t, t + 0.17, m, parent, bevel=0.02)
        holes = material("CheeseHole", rgba(0xD98E00), rough=0.6)
        for hx, hy, hr in ((-0.06, -0.04, 0.035), (0.05, 0.0, 0.028), (0.0, 0.08, 0.022)):
            ball("Hole", hr, (hx, y + hy, t + 0.17), holes, parent, scale=(1, 1, 0.3))
        for hx, hr in ((-0.08, 0.03), (0.07, 0.025)):
            ball("Hole", hr, (hx, y - 0.13, t + 0.08), holes, parent, scale=(1, 0.3, 1))
    else:  # onion
        ball("Onion", 0.15, (0, y, t + 0.14), m, parent, scale=(1, 1, 0.9))
        bpy.ops.mesh.primitive_cone_add(vertices=24, radius1=0.06, radius2=0.0, depth=0.13, location=(0, y, t + 0.3))
        finish(bpy.context.active_object, "OnionTip", m, parent)
        for zz, rr in ((t + 0.1, 0.14), (t + 0.17, 0.13)):
            bpy.ops.mesh.primitive_torus_add(major_radius=rr, minor_radius=0.008, location=(0, y, zz))
            finish(bpy.context.active_object, "OnionLine", material("OnionLine", rgba(0xE9D8FF), 0.5), parent)


def truck2(color, cells=1, name=None):
    """Food truck v2. Origin = centre of the front cell on the ground, front toward -Y."""
    root = empty(name or f"Truck2_{color}_{cells}")
    c = COLORS[color]
    body = material(f"Body2_{color}", rgba(c), rough=0.35)
    dark = material(f"BodyDark2_{color}", rgba(c, 0.5), rough=0.4)
    roof = material(f"Roof2_{color}", rgba(c, 1.0, 0.35), rough=0.4)
    cream = material("Cream", rgba(CREAM), rough=0.5)
    glass = material("Glass", rgba(0x1D2A44), rough=0.1, metal=0.2)
    chrome = material("Chrome", rgba(CHROME), rough=0.25, metal=0.8)
    tyre = material("Tyre", rgba(RUBBER), rough=0.85)
    chassis = material("Chassis", rgba(0x2B2F3A), rough=0.7)
    white = material("EyeWhite", rgba(0xFFFFFF), rough=0.2)
    pupil = material("Pupil", rgba(0x15121F), rough=0.15)
    arrow = material("Arrow", rgba(0xFFFFFF), rough=0.4)

    W = 0.74
    front = -0.43
    back = 0.43 + (cells - 1)
    length = back - front

    box("Chassis", (W - 0.08, length - 0.08, 0.12), (0, (front + back) / 2, 0.17), chassis, root, bevel=0.03)
    box("Bumper", (W + 0.02, 0.07, 0.08), (0, front - 0.005, 0.2), chrome, root, bevel=0.035)

    cab_back = front + 0.31
    box("Cab", (W, 0.31, 0.37), (0, (front + cab_back) / 2, 0.41), dark, root, bevel=0.12, seg=5)
    box("Windshield", (W - 0.2, 0.04, 0.12), (0, front - 0.002, 0.48), glass, root, bevel=0.03)
    # headlight eyes
    for sx in (-1, 1):
        cyl("Eye", 0.058, 0.03, (sx * 0.22, front - 0.012, 0.31), white, root, rot=(math.pi / 2, 0, 0))
        ball("Pupil", 0.026, (sx * 0.205, front - 0.03, 0.322), pupil, root)
    # direction chevron on the cab roof
    prism("ArrowRoof", [(0.0, front + 0.04), (-0.15, front + 0.22), (-0.07, front + 0.22), (0.0, front + 0.14),
                        (0.07, front + 0.22), (0.15, front + 0.22)][::-1], 0.585, 0.6, arrow, root, bevel=0.004)

    cargo_front = cab_back - 0.03
    cargo_len = back - cargo_front
    cy = (cargo_front + back) / 2
    box("Cargo", (W, cargo_len, 0.45), (0, cy, 0.46), body, root, bevel=0.13, seg=5)
    box("Skirt", (W + 0.01, cargo_len - 0.12, 0.09), (0, cy, 0.285), dark, root, bevel=0.035)
    box("Stripe", (W + 0.014, cargo_len - 0.16, 0.025), (0, cy, 0.37), cream, root, bevel=0.01)
    box("Roof", (W - 0.1, cargo_len - 0.1, 0.06), (0, cy, 0.7), roof, root, bevel=0.03)

    win_len = min(0.46, cargo_len - 0.24) if cells == 1 else cargo_len * 0.55
    for sx in (-1, 1):
        box("Window", (0.03, win_len, 0.16), (sx * (W / 2 + 0.004), cy, 0.48), cream, root, bevel=0.012)
        box("Counter", (0.06, win_len + 0.02, 0.03), (sx * (W / 2 + 0.02), cy, 0.395), chrome, root, bevel=0.01)
        stripes = max(4, round(win_len / 0.08))
        w = (win_len + 0.06) / stripes
        for i in range(stripes):
            y = cy - (win_len + 0.06) / 2 + w * (i + 0.5)
            box("Awning", (0.15, w + 0.002, 0.018), (sx * (W / 2 + 0.065), y, 0.6),
                cream if i % 2 else body, root, bevel=0.005, seg=2, rot=(0, sx * math.radians(28), 0))

    axles = [front + 0.2, back - 0.2] + ([front + 1.0] if cells == 2 else [])
    for y in axles:
        for sx in (-1, 1):
            x = sx * (W / 2 - 0.04)
            cyl("Tyre", 0.13, 0.13, (x, y, 0.13), tyre, root, rot=(0, math.pi / 2, 0), bevel=0.04)
            cyl("Hub", 0.06, 0.135, (x, y, 0.13), body, root, rot=(0, math.pi / 2, 0))

    if DISH_TOPPER:
        d = dish(color)
        d.parent = root
        d.location = (0, cy, 0.73)
        d.scale = (1.5, 1.5, 1.5)
    else:
        topper(color, cy, 0.73, root)
    return root


# ---------- Night Market diorama ----------

def night_stage():
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 96
    scene.cycles.use_denoising = True
    scene.view_settings.view_transform = "Standard"
    world = bpy.data.worlds.new("Night")
    scene.world = world
    try:
        world.use_nodes = True
    except Exception:
        pass
    world.node_tree.nodes["Background"].inputs["Color"].default_value = rgba(0x1A1E3A)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.8
    moon = bpy.data.lights.new("Moon", "SUN")
    moon.energy = 1.4
    moon.color = (0.75, 0.82, 1.0)
    moon.angle = math.radians(15)
    m = bpy.data.objects.new("Moon", moon)
    m.rotation_euler = (math.radians(35), math.radians(-25), math.radians(-30))
    scene.collection.objects.link(m)
    fill = bpy.data.lights.new("BoardFill", "AREA")
    fill.energy = 1500
    fill.size = 9
    fill.color = (1.0, 0.93, 0.82)
    f = bpy.data.objects.new("BoardFill", fill)
    f.location = (0, -2.0, 7)
    scene.collection.objects.link(f)


def point_light(loc, energy=40, color=(1.0, 0.75, 0.45), size=0.15):
    lt = bpy.data.lights.new("Lamp", "POINT")
    lt.energy = energy
    lt.color = color
    lt.shadow_soft_size = size
    o = bpy.data.objects.new("Lamp", lt)
    o.location = loc
    bpy.context.scene.collection.objects.link(o)


def string_lights(x0, x1, y, z, sag, n=16):
    pts = []
    for i in range(n + 1):
        t = i / n
        pts.append((x0 + (x1 - x0) * t, y, z - sag * 4 * t * (1 - t)))
    curve = bpy.data.curves.new("Wire", "CURVE")
    curve.dimensions = "3D"
    curve.bevel_depth = 0.008
    spline = curve.splines.new("POLY")
    spline.points.add(len(pts) - 1)
    for p, (px, py, pz) in zip(spline.points, pts):
        p.co = (px, py, pz, 1)
    wire = bpy.data.objects.new("Wire", curve)
    wire.data.materials.append(material("Wire", rgba(0x15121F), 0.6))
    bpy.context.collection.objects.link(wire)
    bulbs = [0xFFD27A, 0xEF476F, 0x7FD38A, 0x80B2FF, 0xC79DF6]
    for i, (px, py, pz) in enumerate(pts[1:-1]):
        col = bulbs[i % len(bulbs)]
        ball("Bulb", 0.055, (px, py, pz - 0.07), material(f"Bulb_{col:x}", rgba(col), 0.3, emit=6.0), segs=16)


def stall(x, y, color, label_col):
    root = empty("Stall")
    wood = material("StallWood", rgba(0x6B4426), 0.7)
    c = COLORS[color]
    box("Counter", (1.0, 0.55, 0.6), (0, 0, 0.3), material(f"StallBody_{color}", rgba(c, 0.55), 0.5), root, bevel=0.05)
    box("CounterTop", (1.06, 0.6, 0.05), (0, 0, 0.62), wood, root, bevel=0.02)
    for sx in (-1, 1):
        cyl("StallPost", 0.03, 1.2, (sx * 0.46, 0.2, 0.6), wood, root)
    for i in range(6):
        box("StallAwning", (1.12 / 6 + 0.002, 0.62, 0.025), (-0.56 + 1.12 / 6 * (i + 0.5), -0.02, 1.2),
            material(f"Body2_{color}", rgba(c), 0.35) if i % 2 == 0 else material("Cream", rgba(CREAM), 0.5),
            root, bevel=0.006, seg=2, rot=(math.radians(-18), 0, 0))
    box("Sign", (0.6, 0.04, 0.16), (0, -0.3, 0.45), material(f"Sign_{label_col:x}", rgba(label_col), 0.3, emit=1.5),
        root, bevel=0.02)
    ball("Lantern", 0.08, (0.35, -0.3, 1.02), material("LanternGlow", rgba(0xFFC266), 0.3, emit=8.0), root,
         scale=(1, 1, 1.3))
    root.location = (x, y, 0)
    point_light((x + 0.35, y - 0.35, 0.95), energy=25)
    return root


def lamp_post(x, y):  # warm pools of light on the lot
    root = empty("LampPost")
    iron = material("Iron", rgba(0x22253A), 0.5, metal=0.6)
    cyl("Pole", 0.04, 1.7, (0, 0, 0.85), iron, root)
    cyl("PoleBase", 0.1, 0.12, (0, 0, 0.06), iron, root, bevel=0.03)
    box("LampHead", (0.2, 0.2, 0.24), (0, 0, 1.8), material("LampGlow", rgba(0xFFD9A0), 0.3, emit=7.0), root,
        bevel=0.04)
    box("LampCap", (0.26, 0.26, 0.05), (0, 0, 1.94), iron, root, bevel=0.02)
    root.location = (x, y, 0)
    point_light((x, y, 1.75), energy=160, size=0.2)


def person(x, y, shirt, skin, hair, hat=False, face=0.0, wave=False):
    """Chunky toy-style customer, about 0.8 units tall, facing `face` radians (0 = toward -Y)."""
    root = empty("Person")
    sh = material(f"Shirt_{shirt:x}", rgba(shirt), 0.6)
    sk = material(f"Skin_{skin:x}", rgba(skin), 0.55)
    pants = material("Pants", rgba(0x2C3550), 0.7)
    shoe = material("Shoe", rgba(0x1B1D24), 0.6)
    hr = material(f"Hair_{hair:x}", rgba(hair), 0.7)
    eye = material("Pupil", rgba(0x15121F), 0.15)
    for sx in (-1, 1):
        cyl("Leg", 0.045, 0.26, (sx * 0.06, 0, 0.15), pants, root, bevel=0.015)
        box("Shoe", (0.08, 0.12, 0.05), (sx * 0.06, -0.02, 0.025), shoe, root, bevel=0.02)
    box("Torso", (0.24, 0.15, 0.26), (0, 0, 0.4), sh, root, bevel=0.06, seg=4)
    for sx in (-1, 1):
        up = wave and sx == 1
        arm = cyl("Arm", 0.035, 0.24, (sx * 0.15, 0, 0.53 if up else 0.38), sh, root, bevel=0.015,
                  rot=(0, sx * math.radians(150 if up else 12), 0))
        hz = 0.68 if up else 0.26
        ball("Hand", 0.04, (sx * (0.2 if up else 0.17), 0, hz), sk, root)
    cyl("Neck", 0.035, 0.05, (0, 0, 0.55), sk, root)
    ball("Head", 0.1, (0, 0, 0.66), sk, root)
    ball("Hair", 0.105, (0, 0.015, 0.69), hr, root, scale=(1, 1, 0.75))
    for sx in (-1, 1):
        ball("Eye", 0.014, (sx * 0.035, -0.093, 0.665), eye, root)
    if hat:
        cyl("HatBrim", 0.14, 0.015, (0, 0, 0.755), material("Hat", rgba(0xFFF6E6), 0.5), root, bevel=0.005)
        cyl("HatTop", 0.08, 0.08, (0, 0, 0.8), material("Hat", rgba(0xFFF6E6), 0.5), root, bevel=0.02)
    root.location = (x, y, 0)
    root.rotation_euler = (0, 0, face)
    root.scale = (1.25, 1.25, 1.25)


def planter(x, y):
    root = empty("Planter")
    cyl("Pot", 0.22, 0.26, (0, 0, 0.13), material("Pot", rgba(0x8A5A2B), 0.7), root, bevel=0.04)
    ball("Bush", 0.26, (0, 0, 0.42), material("Bush", rgba(0x2E6B3E), 0.8), root, scale=(1, 1, 0.85))
    ball("Bush", 0.16, (0.12, -0.08, 0.6), material("Bush", rgba(0x2E6B3E), 0.8), root)
    root.location = (x, y, 0)


def market_jar(colors, seed=0, name="Jar"):
    """Big street-market glass jar with a wooden lid and a brass tap, standing on a wooden crate.
    Origin on the ground under the tap. `colors` bottom to top, at most 10 layers."""
    root = empty(name)
    glass = material("JarGlass", rgba(0xEAF6F2), rough=0.02, glass=True)
    wood = material("LidWood", rgba(0x8A5A2B), 0.6)
    wood_dark = material("PlankDark", rgba(0x5E3B1C), 0.8)
    brass = material("Brass", rgba(BRASS), rough=0.3, metal=0.75)
    rope = material("Rope", rgba(0xD9B98A), 0.9)
    tag = material("Cream", rgba(CREAM), 0.5)
    R, H, base = 0.42, 1.7, 0.42
    # crate stand
    box("Crate", (0.86, 0.86, base), (0, 0, base / 2), wood, root, bevel=0.03)
    for z in (0.1, 0.32):
        box("CrateSlat", (0.88, 0.88, 0.035), (0, 0, z), wood_dark, root, bevel=0.01)
    # barrel jar: big bevel rounds the shoulders
    bpy.ops.mesh.primitive_cylinder_add(vertices=48, radius=R, depth=H, location=(0, 0, base + H / 2))
    jar = bpy.context.active_object
    sol = jar.modifiers.new("shell", "SOLIDIFY")
    sol.thickness = 0.02
    bpy.ops.object.modifier_apply(modifier=sol.name)
    finish(jar, "Jar", glass, root, bevel=0.16, seg=6)
    cyl("Neck", R - 0.1, 0.12, (0, 0, base + H + 0.03), glass, root, verts=48)
    cyl("Lid", R - 0.04, 0.14, (0, 0, base + H + 0.14), wood, root, verts=48, bevel=0.04)
    ball("LidKnob", 0.07, (0, 0, base + H + 0.26), wood_dark, root)
    bpy.ops.mesh.primitive_torus_add(major_radius=R - 0.08, minor_radius=0.02, location=(0, 0, base + H + 0.02))
    finish(bpy.context.active_object, "Rope", rope, root)
    box("Tag", (0.26, 0.02, 0.15), (R - 0.12, -(R - 0.02), base + H - 0.05), tag, root, bevel=0.02,
        rot=(0, 0, math.radians(-20)))
    # tap near the bottom front, pours down into the truck below
    cyl("TapBody", 0.05, 0.22, (0, -(R + 0.08), base + 0.18), brass, root, rot=(math.pi / 2, 0, 0), bevel=0.015)
    cyl("TapNozzle", 0.04, 0.12, (0, -(R + 0.17), base + 0.1), brass, root, bevel=0.01)
    box("TapLever", (0.04, 0.04, 0.16), (0, -(R + 0.13), base + 0.3), material("DispenserPaint", rgba(0xC9441F), 0.4),
        root, bevel=0.015)
    if colors:
        rnd = random.Random(seed)
        layer = (H - 0.3) / 10
        z = base + 0.06
        for i, col in enumerate(colors):
            o = cyl(f"Grains{i}", R - 0.05, layer * 1.08, (0, 0, z + layer / 2), grain_material(col), root, verts=48,
                    bevel=0.03 if i == 0 else 0)
            o.rotation_euler = (rnd.uniform(-0.035, 0.035), rnd.uniform(-0.035, 0.035), 0)
            z += layer
        ball("Mound", R - 0.05, (0, 0, z - layer * 0.1), grain_material(colors[-1]), root, scale=(1, 1, 0.3), segs=48)
    return root


def gingham(cols, rows, cx, cy, sub=4, a=0x1F7A78, b=0xFFF3DF):
    """Picnic-cloth lot: each 1x1 cell is a block of woven gingham, so the grid needs no painted lines."""
    dark = material("GinghamDark", rgba(a), 0.85)
    mid = material("GinghamMid", rgba(0x86C2BA), 0.85)
    light = material("GinghamLight", rgba(b), 0.85)
    s = 1.0 / sub
    x0, y0 = cx - cols / 2, cy - rows / 2
    for i in range(cols * sub):
        for j in range(rows * sub):
            k = (i % 2) + (j % 2)
            m = (light, mid, dark)[k]
            box("Cloth", (s + 0.001, s + 0.001, 0.02), (x0 + s * (i + 0.5), y0 + s * (j + 0.5), 0.02), m, bevel=0)
    hem = material("Hem", rgba(a, 0.6), 0.85)
    w, h = cols + 0.16, rows + 0.16
    for sx in (-1, 1):
        box("HemV", (0.08, h, 0.03), (cx + sx * (cols / 2 + 0.04), cy, 0.025), hem, bevel=0.01)
        box("HemH", (w, 0.08, 0.03), (cx, cy + sx * (rows / 2 + 0.04), 0.025), hem, bevel=0.01)
    stitch = material("Stitch", rgba(0xFFF3DF), 0.7)
    n = int(w / 0.12)
    for t in range(n):  # dashed stitching along the hem
        x = cx - w / 2 + 0.06 + t * 0.12
        for sy in (-1, 1):
            box("Stitch", (0.06, 0.012, 0.005), (x, cy + sy * (rows / 2 + 0.04), 0.042), stitch, bevel=0)


def tray(x, y):
    """Serving bay: a wooden tray the truck parks on under a jar."""
    wood = material("TrayWood", rgba(0xB07A45), 0.6)
    rim = material("PlankDark", rgba(0x5E3B1C), 0.8)
    box("Tray", (0.96, 0.96, 0.04), (x, y, 0.02), wood, bevel=0.02)
    for sx in (-1, 1):
        box("TrayRim", (0.05, 0.96, 0.07), (x + sx * 0.455, y, 0.05), rim, bevel=0.02)
    box("TrayRim", (0.96, 0.05, 0.07), (x, y + 0.455, 0.05), rim, bevel=0.02)
    for h in (-0.25, 0.25):  # handles
        box("Handle", (0.18, 0.06, 0.03), (x + h, y + 0.5, 0.06), rim, bevel=0.012)


def market():
    """The play screen as a Night Market diorama: same layout as the game (dispensers, bays, lot)."""
    A.clear()
    night_stage()
    ground = material("Pavers", rgba(0x3B3550), 0.9)
    bpy.ops.mesh.primitive_plane_add(size=1, location=(0, 0, 0))
    g = bpy.context.active_object
    g.scale = (16, 16, 1)
    g.data.materials.append(ground)

    # the lot is a picnic cloth; bays are serving trays under the jars
    gingham(4, 3, 0, -3.6, sub=2, b=0xEFE2C8)
    for i in range(3):
        tray(i * 1.05 - 1.575, -0.6)

    # wooden stage for the dispensers
    plank = material("Plank", rgba(0x8A5A2B), 0.75)
    plank_dark = material("PlankDark", rgba(0x5E3B1C), 0.8)
    box("Deck", (4.6, 1.3, 0.14), (0, 1.15, 0.07), plank, bevel=0.03)
    for k in range(9):
        box("PlankGap", (0.02, 1.31, 0.005), (-2.0 + k * 0.5, 1.15, 0.142), plank_dark, bevel=0)
    layers = [
        ["purple", "red", "red", "red", "yellow", "red"],
        ["purple", "green", "green", "green"],
        ["blue", "blue", "blue", "blue", "yellow", "yellow", "blue"],
        ["green", "green", "purple", "purple", "yellow", "yellow"],
    ]
    for i, sand in enumerate(layers):
        d = tiered_stand(sand, name=f"Stand{i}")
        d.location = (i * 1.05 - 1.575, 0.95, 0.14)

    # market behind the stage, lights overhead
    stall(-2.3, 2.6, "red", 0xFFE0A3)
    stall(-0.8, 2.75, "green", 0xFFE0A3)
    stall(0.8, 2.75, "blue", 0xFFE0A3)
    stall(2.3, 2.6, "purple", 0xFFE0A3)
    string_lights(-3.4, 3.4, 2.0, 3.3, 0.5)
    string_lights(-3.4, 3.4, -1.6, 2.6, 0.35, n=14)
    lamp_post(-2.6, -1.7)
    lamp_post(-2.6, -5.4)
    lamp_post(2.6, -5.4)
    planter(-2.75, -3.6)
    planter(2.75, -3.0)

    # hungry crowd queueing beside the bays
    rnd = random.Random(3)
    shirts = [0xEF476F, 0x3A86FF, 0xFFB703, 0x3FAE5A, 0x9B5DE5, 0xFF8C42]
    skins = [0xF1C27D, 0xC68642, 0x8D5524, 0xFFDBAC, 0xE0AC69]
    for k, c in enumerate(CAST4[:5]):  # hungry crowd, VIP second in line
        if k == 1:
            p = person3(SKINS[1], HAIRS[2], 0xE8B84A, 0x15121F, style="beret", mood="happy", pose="hold",
                        outfit="jacket", acc=("shades", "watch"), vip=True, shoes=0x15121F, name="VIP")
        else:
            p = person3(*c[:4], style=c[4], mood=c[5], pose=c[6], outfit=c[7], body=c[8], acc=c[9], iris=c[10], shoes=c[11])
        p.location = (-2.1 + k * 0.95, -6.5, 0)  # queue in the plaza under the lot, front customer on the left
        p.rotation_euler = (0, 0, rnd.uniform(-0.25, 0.25))
        if CAST4[k][8] != "kid" or k == 1:
            p.scale = (1.2, 1.2, 1.2)
        else:
            p.scale = (0.9, 0.9, 0.9)
    for k, (px, py, po, md) in enumerate(((-2.75, 2.0, "eat", "love"), (-1.55, 2.25, "idle", "happy"),
                                          (1.6, 2.2, "wave", "excited"), (2.85, 1.95, "eat", "happy"))):
        c = CAST4[(k + 2) % 6]
        p = person3(SKINS[rnd.randrange(len(SKINS))], HAIRS[rnd.randrange(5)], shirts[(k + 2) % 6], c[3],
                    style=("bun", "cap", "curly", "bob")[k], mood=md, pose=po, outfit=("tee", "hoodie", "jacket", "dress")[k])
        p.location = (px, py, 0)
        p.rotation_euler = (0, 0, rnd.uniform(-0.5, 0.5))  # shoppers turn to watch
    for x in (-2.45, 2.45):  # chefs at the ends of the pass
        c = person3(SKINS[rnd.randrange(len(SKINS))], HAIRS[2], 0xFFFFFF, 0x3A3F4E, mood="happy", pose="wave", outfit="chef")
        c.location = (x, 0.95, 0.14)
        c.scale = (1.05, 1.05, 1.05)

    # trucks: two parked, the rest in the lot (same arrangement as v1 game view)
    parked = truck3("purple", 1)
    parked.location = (-1.575, -0.6, 0)
    parked.rotation_euler = (0, 0, math.pi)
    t = truck3("red", 1)
    t.location = (-1.5, -2.6, 0)
    t.rotation_euler = (0, 0, math.pi)
    t = truck3("blue", 2)
    t.location = (0.5, -3.6, 0)
    t.rotation_euler = (0, 0, -math.pi / 2)
    t = truck3("green", 1)
    t.location = (1.5, -2.6, 0)
    t = truck3("yellow", 1)
    t.location = (-0.5, -4.6, 0)
    t.rotation_euler = (0, 0, math.pi / 2)

    A.camera((0, -10.4, 10.0), (math.radians(44), 0, 0), ortho=9.2)
    A.render(os.path.join(RENDERS, "market_v2.png"), 900, 1400)


def trucks_preview():
    A.clear()
    A.stage()
    A.ground((14, 14), 0x4A4F5C)
    xs = [-2.0, -1.0, 0.0, 1.0, 2.0]
    for x, c in zip(xs, COLORS):
        t = truck3(c, 1)
        t.location = (x, 0.6, 0)
        t.rotation_euler = (0, 0, math.radians(-20))
    t = truck3("blue", 2)
    t.location = (-0.6, -1.0, 0)
    t.rotation_euler = (0, 0, math.radians(-100))
    A.camera((5.2, -6.0, 4.6), (math.radians(60), 0, math.radians(40)), lens=50)
    A.render(os.path.join(RENDERS, "trucks_v2.png"), 1400, 900)


def dispenser_preview():
    A.clear()
    A.stage(bg=0xFFF2DC)
    A.ground((10, 10), 0xF7E6C4)
    for i, (sand, x) in enumerate(((["purple", "red", "red", "yellow", "yellow", "green"], -0.55),
                                   (["blue", "blue", "green", "purple", "red", "yellow", "yellow", "blue"], 0.55))):
        d = dispenser(sand, height=1.9, seed=i)
        d.location = (x, 0, 0)
    A.camera((2.6, -4.6, 2.6), (math.radians(78), 0, math.radians(30)), ortho=3.4)
    A.render(os.path.join(RENDERS, "dispenser_v2.png"), 900, 1100)


# ---------- kitchen v3: dishes on warming racks, people with faces ----------

FOOD = {"red": "pizza", "blue": "blueberry pie", "green": "salad", "yellow": "cheeseburger", "purple": "ube donut"}


def arc(name, r, a0, a1, loc, thick, mat, parent, axis="y", n=12):
    """A thin bent tube: smiles, frowns, eyebrows. Arc drawn in the XZ plane facing -Y."""
    pts = [(loc[0] + r * math.cos(a0 + (a1 - a0) * t / n), loc[1], loc[2] + r * math.sin(a0 + (a1 - a0) * t / n))
           for t in range(n + 1)]
    cu = bpy.data.curves.new(name, "CURVE")
    cu.dimensions = "3D"
    cu.bevel_depth = thick
    cu.bevel_resolution = 2
    sp = cu.splines.new("POLY")
    sp.points.add(len(pts) - 1)
    for pt, (x, y, z) in zip(sp.points, pts):
        pt.co = (x, y, z, 1)
    o = bpy.data.objects.new(name, cu)
    o.data.materials.append(mat)
    bpy.context.collection.objects.link(o)
    o.parent = parent
    return o


def dish(color, name="Dish"):
    """One serving of the colour's dish on a plate, about 0.3 across, origin at the plate bottom."""
    root = empty(name)
    # the plate carries the colour, so a shelf reads at a glance even from far away
    plate = material(f"Plate_{color}", rgba(COLORS[color], 1.0, 0.25), 0.25)
    rim = material(f"Food2_{color}", rgba(COLORS[color]), 0.3)
    cyl("Plate", 0.16, 0.025, (0, 0, 0.012), plate, root, verts=40, bevel=0.008)
    bpy.ops.mesh.primitive_torus_add(major_radius=0.155, minor_radius=0.014, location=(0, 0, 0.024))
    finish(bpy.context.active_object, "PlateRim", rim, root)
    if color == "red":  # pizza
        crust = material("Crust", rgba(0xE0A050), 0.6)
        cyl("PizzaBase", 0.13, 0.02, (0, 0, 0.03), crust, root, verts=40, bevel=0.01)
        cyl("Sauce", 0.11, 0.012, (0, 0, 0.042), material("Sauce", rgba(0xD8342C), 0.4), root, verts=40)
        mozz = material("Mozz", rgba(0xFFF4D6), 0.5)
        for a, r in ((0.3, 0.06), (2.2, 0.07), (4.1, 0.05), (5.3, 0.075), (1.2, 0.0)):
            ball("Mozz", 0.025, (math.cos(a) * r, math.sin(a) * r, 0.05), mozz, root, scale=(1, 1, 0.4), segs=12)
        basil = material("Leaf", rgba(0x2E8B3E), 0.5)
        for a in (0.9, 3.2, 4.8):
            ball("Basil", 0.016, (math.cos(a) * 0.075, math.sin(a) * 0.075, 0.053), basil, root, scale=(1.4, 0.8, 0.3), segs=10)
    elif color == "blue":  # blueberry pie
        crust = material("Crust", rgba(0xE0A050), 0.6)
        cyl("PieBase", 0.13, 0.05, (0, 0, 0.045), crust, root, verts=40, bevel=0.015)
        bpy.ops.mesh.primitive_torus_add(major_radius=0.115, minor_radius=0.02, location=(0, 0, 0.07))
        finish(bpy.context.active_object, "PieRim", crust, root)
        berry = material("Food2_blue", rgba(COLORS["blue"]), 0.3)
        rnd = random.Random(7)
        for _ in range(14):
            a, r = rnd.uniform(0, math.tau), rnd.uniform(0, 0.085)
            ball("Berry", 0.028, (math.cos(a) * r, math.sin(a) * r, 0.075), berry, root, segs=12)
    elif color == "green":  # salad bowl
        bowl = material("Bowl", rgba(0xF4EEE2), 0.3)
        ball("Bowl", 0.12, (0, 0, 0.08), bowl, root, scale=(1, 1, 0.55))
        greens = [material("Leaf", rgba(0x2E8B3E), 0.5), material("LettuceLight", rgba(0x8AD87E), 0.5)]
        rnd = random.Random(3)
        for k in range(9):
            a, r = rnd.uniform(0, math.tau), rnd.uniform(0, 0.07)
            o = ball("Leaf", 0.045, (math.cos(a) * r, math.sin(a) * r, 0.13), greens[k % 2], root, scale=(1.2, 0.7, 0.35), segs=12)
            o.rotation_euler = (rnd.uniform(-0.5, 0.5), rnd.uniform(-0.5, 0.5), a)
        for a in (0.5, 2.6, 4.4):
            ball("Tomato", 0.02, (math.cos(a) * 0.05, math.sin(a) * 0.05, 0.15), material("Sauce", rgba(0xD8342C), 0.4), root, segs=12)
    elif color == "yellow":  # cheeseburger
        bun = material("Bun", rgba(0xE59A3A), 0.45)
        cyl("BunBottom", 0.1, 0.04, (0, 0, 0.04), bun, root, verts=32, bevel=0.015)
        cyl("Patty", 0.105, 0.035, (0, 0, 0.075), material("Patty", rgba(0x6B3A1F), 0.7), root, verts=32, bevel=0.012)
        box("Cheese", (0.2, 0.2, 0.012), (0, 0, 0.097), material("Food2_yellow", rgba(COLORS["yellow"]), 0.3), root,
            bevel=0.004, rot=(0, 0, 0.6))
        ball("Lettuce", 0.105, (0, 0, 0.105), material("LettuceLight", rgba(0x8AD87E), 0.5), root, scale=(1, 1, 0.12))
        ball("BunTop", 0.1, (0, 0, 0.115), bun, root, scale=(1, 1, 0.7))
        seed = material("Seed", rgba(0xFFF4D6), 0.5)
        for a in range(6):
            ball("Seed", 0.008, (math.cos(a) * 0.05, math.sin(a) * 0.05, 0.175), seed, root, scale=(1.6, 1, 0.6), segs=8)
    else:  # ube donut
        bpy.ops.mesh.primitive_torus_add(major_radius=0.08, minor_radius=0.045, location=(0, 0, 0.065))
        finish(bpy.context.active_object, "Dough", material("Crust", rgba(0xE0A050), 0.6), root)
        bpy.ops.mesh.primitive_torus_add(major_radius=0.08, minor_radius=0.043, location=(0, 0, 0.078))
        g = finish(bpy.context.active_object, "Glaze", material("Food2_purple", rgba(COLORS["purple"]), 0.25), root)
        g.scale = (1, 1, 0.75)
        rnd = random.Random(5)
        sprinkles = [0xFFFFFF, 0xFFB703, 0x3A86FF, 0xEF476F]
        for k in range(14):
            a = rnd.uniform(0, math.tau)
            box("Sprinkle", (0.02, 0.006, 0.006), (math.cos(a) * 0.08, math.sin(a) * 0.08, 0.112),
                material(f"Sprinkle_{sprinkles[k % 4]:x}", rgba(sprinkles[k % 4]), 0.4), root, bevel=0.002, seg=1,
                rot=(0, 0, rnd.uniform(0, math.pi)))
    return root


def warming_rack(colors, name="Rack"):
    """Pass station: a chrome warming rack, one shelf per unit, dishes slide out of the bottom shelf to the
    serving window. Heat lamp on top. Origin on the ground at the front. `colors` bottom to top."""
    root = empty(name)
    chrome = material("Chrome", rgba(CHROME), 0.25, metal=0.8)
    steel = material("Steel", rgba(0x9AA3B2), 0.35, metal=0.6)
    red = material("DispenserPaint", rgba(0xC9441F), 0.4)
    W, D, step, base = 0.82, 0.5, 0.16, 0.36
    box("Counter", (0.92, 0.62, base), (0, 0.06, base / 2), steel, root, bevel=0.03)
    box("Window", (0.6, 0.06, 0.12), (0, -0.25, base - 0.08), material("Hatch", rgba(0x2B2F3A), 0.6), root, bevel=0.02)
    for sx in (-1, 1):
        for sy in (-1, 1):
            cyl("RackPost", 0.018, 10 * step + 0.1, (sx * W / 2, 0.06 + sy * D / 2, base + 5 * step + 0.05), chrome, root)
    for k in range(11):
        box("Shelf", (W, D, 0.012), (0, 0.06, base + k * step + 0.006), chrome, root, bevel=0.004, seg=1)
    box("LampHood", (W + 0.06, D + 0.06, 0.08), (0, 0.06, base + 10 * step + 0.14), red, root, bevel=0.03)
    box("LampGlow", (W - 0.06, D - 0.06, 0.02), (0, 0.06, base + 10 * step + 0.09),
        material("HeatGlow", rgba(0xFF9A3C), 0.3, emit=5.0), root, bevel=0.005)
    for i, col in enumerate(colors):
        for sx in (-0.19, 0.19):
            d = dish(col)
            d.parent = root
            d.location = (sx, 0.04, base + i * step + 0.012)
            d.scale = (1.15, 1.15, 1.15)
    return root


def tiered_stand(colors, name="Stand"):
    """Pass station v3b: a stepped bakery-style stand. Step 0 at the front is served first; each step up and
    back holds the next unit, so the whole order reads from above. Heat lamp bar across the back."""
    root = empty(name)
    steel = material("Steel", rgba(0x9AA3B2), 0.35, metal=0.6)
    chrome = material("Chrome", rgba(CHROME), 0.25, metal=0.8)
    red = material("DispenserPaint", rgba(0xC9441F), 0.4)
    wood = material("StandWood", rgba(0xB07A45), 0.6)
    n, dy, dz, W = 10, 0.13, 0.085, 0.84
    base = 0.18
    box("Counter", (0.92, 0.5, base), (0, -0.1, base / 2), steel, root, bevel=0.03)
    box("Window", (0.6, 0.04, 0.08), (0, -0.35, base / 2), material("Hatch", rgba(0x2B2F3A), 0.6), root, bevel=0.015)
    for k in range(n):
        h = base + (k + 1) * dz
        box("Step", (W, dy + 0.002, h), (0, -0.2 + k * dy, h / 2), wood if k % 2 else steel, root, bevel=0.012, seg=2)
    top = base + n * dz
    for sx in (-1, 1):
        cyl("LampPost", 0.02, 0.5, (sx * (W / 2 - 0.02), -0.2 + (n - 0.5) * dy, top + 0.25), chrome, root)
    box("LampBar", (W + 0.04, 0.16, 0.08), (0, -0.2 + (n - 0.5) * dy, top + 0.52), red, root, bevel=0.03)
    box("LampGlow", (W - 0.1, 0.1, 0.02), (0, -0.2 + (n - 0.5) * dy, top + 0.475),
        material("HeatGlow", rgba(0xFF9A3C), 0.3, emit=5.0), root, bevel=0.005)
    for i, col in enumerate(colors):
        for sx in (-0.2, 0.2):
            d = dish(col)
            d.parent = root
            d.location = (sx, -0.2 + i * dy, base + (i + 1) * dz)
            d.scale = (1.05, 1.05, 1.05)
    return root


# ---------- trucks v3: one silhouette per dish ----------

def truck3(color, cells=1, name=None):
    """Food truck v3. Every dish has its own truck shape, so you can tell them apart by silhouette
    as well as colour: pizza oven van, salad pickup, retro pie van, diner burger box, donut parlour.
    Origin = centre of the front cell on the ground, front toward -Y."""
    root = empty(name or f"Truck3_{color}_{cells}")
    c = COLORS[color]
    body = material(f"Body2_{color}", rgba(c), rough=0.35)
    dark = material(f"BodyDark2_{color}", rgba(c, 0.5), rough=0.4)
    light = material(f"Roof2_{color}", rgba(c, 1.0, 0.35), rough=0.4)
    cream = material("Cream", rgba(CREAM), rough=0.5)
    glass = material("Glass", rgba(0x1D2A44), rough=0.1, metal=0.2)
    chrome = material("Chrome", rgba(CHROME), rough=0.25, metal=0.8)
    tyre = material("Tyre", rgba(RUBBER), rough=0.85)
    chassis = material("Chassis", rgba(0x2B2F3A), rough=0.7)
    white = material("EyeWhite", rgba(0xFFFFFF), rough=0.2)
    pupil = material("Pupil", rgba(0x15121F), rough=0.15)
    arrow = material("Arrow", rgba(0xFFFFFF), rough=0.4)
    W, front = 0.74, -0.43
    back = 0.43 + (cells - 1)
    length = back - front

    # shared: chassis, bumper, cab with eyes, roof arrow, wheels
    box("Chassis", (W - 0.08, length - 0.08, 0.12), (0, (front + back) / 2, 0.17), chassis, root, bevel=0.03)
    box("Bumper", (W + 0.02, 0.07, 0.08), (0, front - 0.005, 0.2), chrome, root, bevel=0.035)
    cab_back = front + 0.31
    cab_h = 0.37 if color != "yellow" else 0.42
    box("Cab", (W, 0.31, cab_h), (0, (front + cab_back) / 2, 0.22 + cab_h / 2), dark, root, bevel=0.12, seg=5)
    box("Windshield", (W - 0.2, 0.04, 0.12), (0, front - 0.002, 0.29 + cab_h / 2), glass, root, bevel=0.03)
    for sx in (-1, 1):
        cyl("Eye", 0.058, 0.03, (sx * 0.22, front - 0.012, 0.31), white, root, rot=(math.pi / 2, 0, 0))
        ball("Pupil", 0.026, (sx * 0.205, front - 0.03, 0.322), pupil, root)
    top = 0.22 + cab_h
    prism("ArrowRoof", [(0.0, front + 0.04), (-0.15, front + 0.22), (-0.07, front + 0.22), (0.0, front + 0.14),
                        (0.07, front + 0.22), (0.15, front + 0.22)][::-1], top - 0.005, top + 0.01, arrow, root,
          bevel=0.004)
    axles = [front + 0.2, back - 0.2] + ([front + 1.0] if cells == 2 else [])
    for y in axles:
        for sx in (-1, 1):
            x = sx * (W / 2 - 0.04)
            cyl("Tyre", 0.13, 0.13, (x, y, 0.13), tyre, root, rot=(0, math.pi / 2, 0), bevel=0.04)
            cyl("Hub", 0.06, 0.135, (x, y, 0.13), body, root, rot=(0, math.pi / 2, 0))

    cf = cab_back - 0.03
    cl = back - cf
    cy = (cf + back) / 2

    def awnings(z, win_len, a_col=body):
        for sx in (-1, 1):
            box("Window", (0.03, win_len, 0.16), (sx * (W / 2 + 0.004), cy, z - 0.12), cream, root, bevel=0.012)
            box("Counter", (0.06, win_len + 0.02, 0.03), (sx * (W / 2 + 0.02), cy, z - 0.205), chrome, root, bevel=0.01)
            n = max(4, round(win_len / 0.08))
            w = (win_len + 0.06) / n
            for i in range(n):
                box("Awning", (0.15, w + 0.002, 0.018), (sx * (W / 2 + 0.065), cy - (win_len + 0.06) / 2 + w * (i + 0.5), z),
                    cream if i % 2 else a_col, root, bevel=0.005, seg=2, rot=(0, sx * math.radians(28), 0))

    def put_dish(z, s=1.5, y=None):
        d = dish(color)
        d.parent = root
        d.location = (0, cy if y is None else y, z)
        d.scale = (s, s, s)
        return d

    win = min(0.46, cl - 0.24) if cells == 1 else cl * 0.55
    if color == "red":  # pizza oven van: brick dome and chimney on the back, checkered skirt
        box("Cargo", (W, cl, 0.42), (0, cy, 0.45), body, root, bevel=0.12, seg=5)
        for i in range(int(cl / 0.08)):
            box("Check", (W + 0.012, 0.04, 0.05), (0, cf + 0.06 + i * 0.08, 0.3), cream if i % 2 else body, root,
                bevel=0.006, seg=1)
        brick = material("Brick", rgba(0xB5532E), 0.8)
        ball("Oven", 0.17, (0.12, back - 0.16, 0.66), brick, root, scale=(1.1, 1, 0.8))
        box("OvenMouth", (0.12, 0.04, 0.07), (0.12, back - 0.32, 0.64), material("Ember", rgba(0xFF7A1A), 0.4, emit=3.0), root, bevel=0.03)
        cyl("Chimney", 0.04, 0.2, (0.2, back - 0.1, 0.84), material("Iron", rgba(0x22253A), 0.5, metal=0.6), root, bevel=0.01)
        for k, (dz, r) in enumerate(((1.04, 0.05), (1.12, 0.065), (1.22, 0.08))):
            ball("Smoke", r, (0.2 + k * 0.03, back - 0.1, dz - 0.04), material("Smoke", rgba(0xE6E6EE), 0.9), root, segs=12)
        awnings(0.6, win)
        d = put_dish(0.66, 1.2, y=cf + 0.2)
        d.location.x = -0.12
    elif color == "green":  # salad pickup: open wooden bed full of greens
        wood = material("StallWood", rgba(0x6B4426), 0.7)
        box("Bed", (W, cl, 0.12), (0, cy, 0.3), body, root, bevel=0.04)
        for sx in (-1, 1):
            box("Rail", (0.05, cl, 0.2), (sx * (W / 2 - 0.025), cy, 0.44), wood, root, bevel=0.015)
        box("Tailgate", (W, 0.05, 0.2), (0, back - 0.03, 0.44), wood, root, bevel=0.015)
        greens = [material("Leaf", rgba(0x2E8B3E), 0.5), material("LettuceLight", rgba(0x8AD87E), 0.5)]
        rnd = random.Random(11)
        for i in range(int(cl * 9)):
            x, y = rnd.uniform(-0.25, 0.25), rnd.uniform(cf + 0.08, back - 0.08)
            ball("Lettuce", rnd.uniform(0.08, 0.11), (x, y, 0.42), greens[i % 2], root, scale=(1, 1, 0.75), segs=14)
        for i in range(4):
            ball("Tomato", 0.05, (rnd.uniform(-0.2, 0.2), rnd.uniform(cf + 0.1, back - 0.1), 0.5),
                 material("Sauce", rgba(0xD8342C), 0.4), root, segs=12)
        put_dish(0.5, 1.05, y=back - 0.2)
    elif color == "blue":  # retro pie van: rounded capsule body with portholes
        bpy.ops.mesh.primitive_uv_sphere_add(radius=0.5, segments=40, ring_count=20, location=(0, cy, 0.5))
        o = bpy.context.active_object
        o.scale = (W / 1.0, cl / 1.0, 0.56)
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        finish(o, "Capsule", body, root)
        box("Belt", (W + 0.02, cl * 0.8, 0.05), (0, cy, 0.36), chrome, root, bevel=0.02)
        for sx in (-1, 1):
            for k in range(1 if cells == 1 else 3):
                y = cy + (k - (0 if cells == 1 else 1)) * 0.4
                bpy.ops.mesh.primitive_torus_add(major_radius=0.07, minor_radius=0.015, location=(sx * (W / 2 - 0.0), y, 0.52))
                t = finish(bpy.context.active_object, "Porthole", chrome, root)
                t.rotation_euler = (0, math.pi / 2, 0)
                cyl("PortGlass", 0.06, 0.02, (sx * (W / 2 - 0.01), y, 0.52), material("PortGlass", rgba(0xBFE3FF), 0.1), root,
                    rot=(0, math.pi / 2, 0))
        put_dish(0.74, 1.5)
    elif color == "yellow":  # diner box: tall square body, flame decals, giant burger
        box("Cargo", (W, cl, 0.55), (0, cy, 0.5), body, root, bevel=0.06, seg=3)
        flame = material("Flame", rgba(0xFF6B1A), 0.4)
        flame2 = material("Flame2", rgba(0xD8342C), 0.4)
        for sx in (-1, 1):
            for k in range(3):
                y0 = cf + 0.08 + k * (cl - 0.16) / 3
                pts = [(y0, 0.26), (y0 + 0.13, 0.26), (y0 + 0.1, 0.38), (y0 + 0.065, 0.48), (y0 + 0.03, 0.38)]
                for m, dx in ((flame2, 0.0), (flame, 0.005)):
                    verts = [(sx * (W / 2 + 0.006 + dx), y, z) for y, z in pts]
                    me = bpy.data.meshes.new("Flame")
                    me.from_pydata(verts, [], [list(range(len(verts)))])
                    ob = bpy.data.objects.new("Flame", me)
                    ob.data.materials.append(m)
                    bpy.context.collection.objects.link(ob)
                    ob.parent = root
        box("Vent", (0.2, 0.2, 0.06), (0.15, back - 0.18, 0.8), chrome, root, bevel=0.02)
        awnings(0.7, win, a_col=material("Flame2", rgba(0xD8342C), 0.4))
        put_dish(0.78, 2.0, y=cy - 0.04)
    else:  # donut parlour: tall body, scalloped canopy, giant standing donut
        box("Cargo", (W, cl, 0.5), (0, cy, 0.47), body, root, bevel=0.12, seg=5)
        pink = material("Canopy", rgba(0xFFC2E2), 0.4)
        box("Canopy", (W + 0.1, cl + 0.06, 0.05), (0, cy, 0.75), light, root, bevel=0.02)
        n = int((cl + 0.06) / 0.09)
        for sx in (-1, 1):
            for i in range(n):
                ball("Scallop", 0.045, (sx * (W / 2 + 0.05), cf - 0.03 + 0.045 + i * 0.09, 0.72), pink if i % 2 else light,
                     root, segs=12)
        bpy.ops.mesh.primitive_torus_add(major_radius=0.17, minor_radius=0.085, location=(0, cy, 1.0))
        dough = finish(bpy.context.active_object, "BigDonut", material("Crust", rgba(0xE0A050), 0.6), root)
        dough.rotation_euler = (math.pi / 2, 0, 0)
        for gy in (-0.025, 0.025):  # glazed on both faces, so it reads from any parking direction
            bpy.ops.mesh.primitive_torus_add(major_radius=0.17, minor_radius=0.08, location=(0, cy + gy, 1.0))
            glaze = finish(bpy.context.active_object, "BigGlaze", material("Food2_purple", rgba(COLORS["purple"]), 0.25), root)
            glaze.rotation_euler = (math.pi / 2, 0, 0)
        rnd = random.Random(2)
        for k in range(16):
            a = rnd.uniform(0, math.tau)
            col = (0xFFFFFF, 0xFFB703, 0x3A86FF, 0xEF476F)[k % 4]
            box("Sprinkle", (0.035, 0.012, 0.012), (math.cos(a) * 0.17, cy - 0.11, 1.0 + math.sin(a) * 0.17),
                material(f"Sprinkle_{col:x}", rgba(col), 0.4), root, bevel=0.003, seg=1, rot=(0, rnd.uniform(0, 3), 0))
        cyl("DonutPost", 0.03, 0.12, (0, cy, 0.8), chrome, root)
        awnings(0.62, win)
    return root


def side_plates(root, mat, y, z, x, w=0.24, h=0.2, t=0.05):
    """A flat plate on each side for the Garage decal (Unity BoardView.Decal puts the decal on its outer face, x + t/2)."""
    for sx in (-1, 1):
        box("DecalPlate", (t, w, h), (sx * x, y, z), mat, root, bevel=0.02, seg=3)


def truck4(color, cells=1, name=None, with_dish=True):
    """Food truck v4: one clean, chunky toy food truck for every dish; its colour and the dish on its roof tell them
    apart. Sized to fill its parking bay so a full lot reads as a packed puzzle. Cab with windshield and headlights
    at the front, a cream kitchen box with a serving hatch and striped awning behind, the dish on a roof plate, a
    white chevron on the cab roof pointing the way it drives. Origin = centre of the front cell on the ground,
    front toward -Y."""
    root = empty(name or f"Truck4_{color}_{cells}")
    c = COLORS[color]
    body = material(f"Body4_{color}", rgba(c), rough=0.35)
    deep = material(f"Body4Deep_{color}", rgba(c, 0.62), rough=0.4)
    cream = material("Cream", rgba(CREAM), rough=0.5)
    glass = material("Glass", rgba(0x1D2A44), rough=0.1, metal=0.2)
    chrome = material("Chrome", rgba(CHROME), rough=0.25, metal=0.8)
    tyre = material("Tyre", rgba(RUBBER), rough=0.85)
    chassis = material("Chassis", rgba(0x2B2F3A), rough=0.7)
    lamp = material("Headlamp", rgba(0xFFF3C4), rough=0.2, emit=2.0)
    arrow = material("Arrow", rgba(0xFFFFFF), rough=0.4)
    W, front = 0.84, -0.45
    back = 0.45 + (cells - 1)
    L = back - front
    mid = (front + back) / 2

    for y in [front + 0.21, back - 0.21] + ([mid] if cells >= 2 else []):
        for sx in (-1, 1):
            cyl("Tyre", 0.14, 0.12, (sx * (W / 2 - 0.03), y, 0.14), tyre, root, rot=(0, math.pi / 2, 0), bevel=0.04)
            cyl("Hub", 0.06, 0.125, (sx * (W / 2 - 0.03), y, 0.14), chrome, root, rot=(0, math.pi / 2, 0))
    box("Chassis", (W - 0.12, L - 0.08, 0.1), (0, mid, 0.17), chassis, root, bevel=0.03)
    box("Skirt", (W, L, 0.2), (0, mid, 0.31), deep, root, bevel=0.07, seg=4)
    box("Bumper", (W + 0.02, 0.07, 0.07), (0, front - 0.01, 0.25), chrome, root, bevel=0.03)
    for sx in (-1, 1):
        cyl("Headlamp", 0.055, 0.03, (sx * 0.27, front - 0.012, 0.36), lamp, root, rot=(math.pi / 2, 0, 0))

    cab = 0.34
    box("Cab", (W, cab, 0.3), (0, front + cab / 2, 0.5), body, root, bevel=0.12, seg=5)
    box("Windshield", (W - 0.16, 0.04, 0.13), (0, front - 0.003, 0.55), glass, root, bevel=0.03)
    side_plates(root, material(f"DecalPlate_{color}", rgba(c, 0.45), rough=0.4), front + 0.17, 0.5, W / 2, w=0.26, h=0.22)  # cab doors carry the decal

    kf = front + cab - 0.02
    kl = back - kf
    ky = (kf + back) / 2
    roof = material(f"Body4Roof_{color}", rgba(c, 0.92), rough=0.35)
    box("Kitchen", (W - 0.02, kl, 0.44), (0, ky, 0.6), body, root, bevel=0.08, seg=4)
    box("Band", (W + 0.012, kl - 0.04, 0.05), (0, ky, 0.45), cream, root, bevel=0.02)
    box("Roof", (W + 0.04, kl + 0.02, 0.06), (0, ky, 0.83), roof, root, bevel=0.03)
    # Chevron on the roof's front edge, the highest point, so the way it drives reads from every side.
    top = 0.865
    cf = kf + 0.03
    prism("Chevron", [(0.0, cf), (-0.22, cf + 0.17), (-0.12, cf + 0.17), (0.0, cf + 0.08),
                      (0.12, cf + 0.17), (0.22, cf + 0.17)][::-1], top - 0.01, top + 0.012, arrow, root, bevel=0.004)
    py = max(ky, cf + 0.17 + (0.2 if cells == 1 else 0.28))
    win = min(0.4, kl - 0.2) if cells == 1 else kl * 0.6
    for sx in (-1, 1):
        box("Hatch", (0.03, win, 0.15), (sx * (W / 2 - 0.004), ky, 0.62), glass, root, bevel=0.015)
        box("Counter", (0.07, win + 0.02, 0.03), (sx * (W / 2 + 0.02), ky, 0.535), chrome, root, bevel=0.01)
        n = max(4, round(win / 0.08))
        w = (win + 0.06) / n
        for i in range(n):
            box("Awning", (0.14, w + 0.002, 0.018), (sx * (W / 2 + 0.06), ky - (win + 0.06) / 2 + w * (i + 0.5), 0.74),
                cream if i % 2 else body, root, bevel=0.005, seg=2, rot=(0, sx * math.radians(28), 0))
    cyl("RoofPlate", 0.2 if cells == 1 else 0.28, 0.03, (0, py, 0.875), cream, root, bevel=0.012)
    s = 1.45 if cells == 1 else 2.0 if cells == 2 else 2.3
    if color == "white":  # tint export: Unity paints the body and puts the dish here
        MOUNT[0] = (py, 0.89, s)
        return root
    if not with_dish:  # level-sheet art: Unity puts the world's dish icon on the plate
        return root
    d = dish(color)
    d.parent = root
    d.location = (0, py, 0.89)
    d.scale = (s, s, s)
    return root


def trucks4_preview():
    """Every truck at the game camera angle (44 deg from vertical), facing each way, on a lot-coloured ground."""
    A.clear()
    A.stage(bg=0x2C273C)
    A.ground((20, 20), 0x6E6888)
    for i, c in enumerate(COLORS):
        for j, rz in enumerate((0, 90, 180, 270)):
            t = truck4(c, 1)
            t.location = (i * 1.0 - 2.0, -j * 1.0 + 1.5, 0)
            t.rotation_euler = (0, 0, math.radians(rz))
    for k, c in enumerate(("red", "blue")):
        t = truck4(c, 2)
        t.location = (3.4 + k, 1.5, 0)
    A.camera((0.5, -9.0, 9.3), (math.radians(44), 0, 0), ortho=7.5)
    A.render(os.path.join(RENDERS, "trucks_v4.png"), 1200, 1000)


SKINS = [0xF1C27D, 0xC68642, 0x8D5524, 0xFFDBAC, 0xE0AC69, 0x5C3A21]
HAIRS = [0x2B1B12, 0x5A3A22, 0x111111, 0xC98B3C, 0x7A2E1E, 0xB0B0B0]


def person2(skin, hair, shirt, style="short", mood="happy", pose="idle", chef=False, pants=0x2C3550, name="Person"):
    """Chibi festival-goer about 0.95 tall: big head, readable face, hair style, mood and pose.
    Faces -Y. style: short | bob | bun | spiky | cap | long. mood: happy | excited | impatient | sad.
    pose: idle | wave | cheer | eat | arms_crossed."""
    root = empty(name)
    sk = material(f"Skin_{skin:x}", rgba(skin), 0.55)
    hr = material(f"Hair_{hair:x}", rgba(hair), 0.65)
    sh = material(f"Shirt_{shirt:x}", rgba(shirt), 0.6)
    pa = material(f"Pants_{pants:x}", rgba(pants), 0.7)
    shoe = material("Shoe", rgba(0x1B1D24), 0.6)
    ink = material("Pupil", rgba(0x15121F), 0.15)
    white = material("EyeWhite", rgba(0xFFFFFF), 0.2)
    blush = material("Blush", rgba(0xFF8FA3), 0.6)
    mouth = material("Mouth", rgba(0x7A1F2B), 0.5)
    # legs and shoes
    for sx in (-1, 1):
        cyl("Leg", 0.042, 0.2, (sx * 0.055, 0, 0.12), pa, root, bevel=0.015)
        ball("Shoe", 0.05, (sx * 0.055, -0.02, 0.03), shoe, root, scale=(0.9, 1.3, 0.6))
    # body: rounded torso, apron for chefs
    ball("Torso", 0.13, (0, 0, 0.32), sh, root, scale=(1, 0.8, 1.05))
    if chef:
        box("Apron", (0.17, 0.02, 0.2), (0, -0.1, 0.3), material("Apron", rgba(0xFFFFFF), 0.5), root, bevel=0.03)
    # arms by pose: (shoulder angle about Y, hand offset)
    for sx in (-1, 1):
        if pose == "cheer" or (pose == "wave" and sx == 1):
            ang, hand = 155, (sx * 0.2, 0, 0.56)
        elif pose == "eat" and sx == 1:
            ang, hand = 60, (0.09, -0.12, 0.44)
        elif pose == "arms_crossed":
            ang, hand = 70, (-sx * 0.05, -0.11, 0.33)
        else:
            ang, hand = 12, (sx * 0.15, 0, 0.2)
        sh0 = Vector((sx * 0.12, 0, 0.38))
        v = Vector(hand) - sh0
        a = cyl("Arm", 0.034, v.length, tuple(sh0 + v / 2), sh, root, bevel=0.015)
        a.rotation_euler = Vector((0, 0, 1)).rotation_difference(v).to_euler()
        ball("Hand", 0.038, hand, sk, root)
    if pose == "eat":
        d = dish("red")
        d.parent = root
        d.location = (0.09, -0.15, 0.4)
        d.scale = (0.5, 0.5, 0.5)
        d.rotation_euler = (0.6, 0, 0)
    # head
    H = 0.62
    cyl("Neck", 0.035, 0.06, (0, 0, 0.47), sk, root)
    ball("Head", 0.16, (0, 0, H), sk, root, scale=(1, 0.95, 0.95))
    for sx in (-1, 1):
        ball("Ear", 0.035, (sx * 0.155, 0, H), sk, root, scale=(0.6, 1, 1))
    # eyes: white, pupil, glint; closed happy arcs when excited
    ey, ez = -0.14, H + 0.015
    for sx in (-1, 1):
        if mood == "excited":
            arc("EyeClosed", 0.025, 0.2, math.pi - 0.2, (sx * 0.055, ey - 0.01, ez - 0.01), 0.007, ink, root)
        else:
            ball("EyeWhite", 0.032, (sx * 0.055, ey, ez), white, root, scale=(0.9, 0.5, 1.1), segs=16)
            ball("Pupil", 0.021, (sx * 0.055, ey - 0.014, ez - 0.003), ink, root, scale=(0.9, 0.5, 1.1), segs=12)
            ball("Glint", 0.007, (sx * 0.05 + 0.008, ey - 0.026, ez + 0.01), white, root, segs=8)
        # eyebrows tell the mood
        tilt = {"impatient": -0.45, "sad": 0.4}.get(mood, 0.0) * sx
        b = box("Brow", (0.045, 0.012, 0.011), (sx * 0.057, ey + 0.005, ez + 0.05), hr, root, bevel=0.004, seg=1)
        b.rotation_euler = (0, tilt, 0)
        ball("Blush", 0.022, (sx * 0.09, ey + 0.02, H - 0.035), blush, root, scale=(1, 0.3, 0.6), segs=12)
    mz = H - 0.06
    ey = -0.152  # mouth sits on the lower face surface
    if mood in ("happy",):
        arc("Smile", 0.035, math.pi + 0.5, 2 * math.pi - 0.5, (0, ey + 0.005, mz + 0.03), 0.008, mouth, root)
    elif mood == "excited":
        ball("OpenMouth", 0.032, (0, ey + 0.012, mz), mouth, root, scale=(1, 0.4, 0.8), segs=16)
        ball("Tongue", 0.018, (0, ey + 0.004, mz - 0.012), material("Tongue", rgba(0xFF6B81), 0.5), root,
             scale=(1, 0.4, 0.6), segs=10)
    elif mood == "impatient":
        box("FlatMouth", (0.04, 0.01, 0.01), (0, ey + 0.012, mz), mouth, root, bevel=0.004, seg=1, rot=(0, 0.25, 0))
    else:
        arc("Frown", 0.03, 0.5, math.pi - 0.5, (0, ey + 0.012, mz - 0.025), 0.008, mouth, root)
    # hair
    if style != "cap":
        ball("Hair", 0.168, (0, 0.02, H + 0.035), hr, root, scale=(1, 0.98, 0.82))
    if style == "bob":
        for sx in (-1, 1):
            ball("BobSide", 0.08, (sx * 0.13, 0.02, H - 0.03), hr, root, scale=(0.6, 1, 1.3))
    elif style == "bun":
        ball("Bun", 0.07, (0, 0.05, H + 0.19), hr, root)
    elif style == "long":
        box("LongHair", (0.3, 0.1, 0.3), (0, 0.08, H - 0.08), hr, root, bevel=0.05)
    elif style == "spiky":
        for k in range(6):
            a = k * math.tau / 6
            bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=0.05, radius2=0, depth=0.12,
                                            location=(math.cos(a) * 0.08, 0.02 + math.sin(a) * 0.08, H + 0.16))
            o = finish(bpy.context.active_object, "Spike", hr, root)
            o.rotation_euler = (-math.sin(a) * 0.5, math.cos(a) * 0.5, 0)
    elif style == "cap":
        capm = material(f"Cap_{shirt:x}", rgba(shirt, 0.75), 0.5)
        ball("Cap", 0.168, (0, 0.01, H + 0.04), capm, root, scale=(1, 1, 0.7))
        box("Brim", (0.2, 0.14, 0.02), (0, -0.16, H + 0.07), capm, root, bevel=0.01, rot=(0.15, 0, 0))
    if chef:
        cyl("ChefBand", 0.13, 0.06, (0, 0.01, H + 0.13), material("Apron", rgba(0xFFFFFF), 0.5), root, bevel=0.01)
        for dx, dy in ((0, 0), (-0.06, 0.02), (0.06, 0.02), (0, 0.06)):
            ball("ChefPuff", 0.08, (dx, 0.01 + dy, H + 0.22), material("Apron", rgba(0xFFFFFF), 0.5), root)
    return root


def people_sheet():
    """Character close-up: moods, poses, hair styles and a chef."""
    A.clear()
    A.stage(bg=0xFFF2DC)
    A.ground((12, 12), 0xF7E6C4)
    cast = [
        (SKINS[0], HAIRS[1], 0xEF476F, "bob", "excited", "cheer", False),
        (SKINS[2], HAIRS[2], 0x3A86FF, "cap", "happy", "wave", False),
        (SKINS[3], HAIRS[3], 0xFFB703, "bun", "happy", "eat", False),
        (SKINS[1], HAIRS[0], 0x3FAE5A, "spiky", "impatient", "arms_crossed", False),
        (SKINS[4], HAIRS[4], 0x9B5DE5, "long", "sad", "idle", False),
        (SKINS[5], HAIRS[2], 0xFFFFFF, "short", "happy", "idle", True),
    ]
    for i, (sk, hr, sh, st, md, po, chef) in enumerate(cast):
        p = person2(sk, hr, sh, st, md, po, chef, pants=0x2C3550 if not chef else 0x3A3F4E)
        p.location = ((i - 2.5) * 0.5, 0, 0)
    A.camera((0, -4.2, 1.15), (math.radians(84), 0, 0), ortho=3.2)
    A.render(os.path.join(RENDERS, "people_v3.png"), 1400, 700)


# ---------- people v4: real outfits, hands, noses, body types, a VIP critic ----------

IRIS = [0x5A3A22, 0x2E6FB0, 0x3E7A3A, 0x2B1B12]


def taper(name, r_bot, r_top, h, loc, mat, parent, sy=0.78, bevel=0.04):
    """Rounded tapered tube: torsos, skirts, sleeves. Flattened front to back by sy."""
    bpy.ops.mesh.primitive_cone_add(vertices=32, radius1=r_bot, radius2=r_top, depth=h, location=loc)
    o = bpy.context.active_object
    o.scale = (1, sy, 1)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(o, name, mat, parent, bevel, 4)


def limb(name, a, b, r, mat, parent):
    """Capsule from point a to point b."""
    a, b = Vector(a), Vector(b)
    v = b - a
    o = cyl(name, r, v.length, tuple(a + v / 2), mat, parent, bevel=r * 0.45)
    o.rotation_euler = Vector((0, 0, 1)).rotation_difference(v).to_euler()
    ball(name + "Joint", r, tuple(b), mat, parent, segs=16)
    return o


def mitten(loc, mat, parent, side):
    ball("Palm", 0.036, loc, mat, parent, scale=(0.8, 0.65, 1.05), segs=20)
    ball("Thumb", 0.015, (loc[0] - side * 0.022, loc[1] - 0.018, loc[2] + 0.01), mat, parent, segs=10)


def person3(skin, hair, top, bottom=0x2C3550, style="short", mood="happy", pose="idle", outfit="tee",
            body="adult", acc=(), iris=0, shoes=0xFFFFFF, vip=False, name="Person"):
    """Festival-goer v4, about 1.0 tall (adult). Faces -Y.
    outfit: tee | hoodie | dress | overalls | jacket | chef. body: adult | kid | tall | round | elder.
    mood: happy | excited | impatient | sad | oh | love. pose: idle | wave | cheer | eat | hips | crossed | phone | hold.
    acc: glasses | shades | backpack | scarf | headphones | earrings | balloon | tote | watch."""
    root = empty(name)
    k = {"kid": 0.72, "tall": 1.12, "elder": 0.97}.get(body, 1.0)
    wide = 1.25 if body == "round" else 1.0
    sk = material(f"Skin_{skin:x}", rgba(skin), 0.55)
    hr = material(f"Hair_{hair:x}", rgba(hair), 0.6)
    tp = material(f"Top_{top:x}", rgba(top), 0.65)
    tp_d = material(f"TopDark_{top:x}", rgba(top, 0.72), 0.65)
    bt = material(f"Bottom_{bottom:x}", rgba(bottom), 0.75)
    sole = material(f"Sole_{shoes:x}", rgba(shoes), 0.5)
    shoe = material("ShoeTop", rgba(0x2B2F3A), 0.55)
    ink = material("Pupil", rgba(0x15121F), 0.15)
    white = material("EyeWhite", rgba(0xFFFFFF), 0.2)
    iri = material(f"Iris_{IRIS[iris]:x}", rgba(IRIS[iris]), 0.2)
    blush = material("Blush", rgba(0xFF8FA3), 0.6)
    mouth = material("Mouth", rgba(0x7A1F2B), 0.5)
    gold = material("Gold", rgba(0xE8B84A), 0.25, metal=0.8)

    # legs: skin for dress and shorts, trouser colour otherwise
    leg_m = sk if outfit == "dress" else bt
    hip = 0.25 * k
    for sx in (-1, 1):
        x = sx * 0.05 * wide
        foot_y = -0.03
        lift = 0.06 if (pose == "hips" and mood == "impatient" and sx == 1) else 0.0  # tapping foot
        limb("Leg", (x, 0, hip), (x, 0, 0.07 + lift), 0.04 * (1.1 if body == "round" else 1), leg_m, root)
        if outfit == "dress":
            cyl("Sock", 0.041, 0.05, (x, 0, 0.09 + lift), white, root)
        box("Sole", (0.085, 0.14, 0.03), (x, foot_y - 0.01, 0.017 + lift), sole, root, bevel=0.013, seg=3)
        ball("Shoe", 0.048, (x, foot_y, 0.05 + lift), shoe if not vip else ink, root, scale=(0.95, 1.4, 0.7))

    # torso: tapered, shoulders wider than waist
    tz = hip + 0.13 * k
    th = 0.26 * k
    if outfit == "dress":
        taper("Skirt", 0.15 * wide, 0.085 * wide, 0.17 * k, (0, 0, hip + 0.02), tp, root, bevel=0.03)
        taper("Bodice", 0.085 * wide, 0.105 * wide, 0.14 * k, (0, 0, hip + 0.16 * k), tp, root)
        box("Belt", (0.18 * wide, 0.14, 0.022), (0, 0, hip + 0.09 * k), tp_d, root, bevel=0.01)
    else:
        taper("Torso", 0.1 * wide, 0.118 * wide, th, (0, 0, tz), tp, root)
        taper("Hem", 0.104 * wide, 0.104 * wide, 0.03, (0, 0, tz - th / 2 + 0.012), tp_d, root, bevel=0.012)
        taper("Pelvis", 0.098 * wide, 0.1 * wide, 0.06, (0, 0, hip + 0.005), bt, root, bevel=0.02)
    top_z = hip + 0.24 * k
    if outfit == "hoodie":
        bpy.ops.mesh.primitive_torus_add(major_radius=0.085, minor_radius=0.035, location=(0, 0.035, top_z + 0.005))
        finish(bpy.context.active_object, "Hood", tp_d, root)
        box("Pocket", (0.12, 0.02, 0.06), (0, -0.085, tz - 0.05), tp_d, root, bevel=0.015)
        for sx in (-1, 1):
            limb("String", (sx * 0.025, -0.09, top_z - 0.01), (sx * 0.028, -0.095, top_z - 0.09), 0.005, white, root)
    elif outfit == "overalls":
        box("Bib", (0.13, 0.02, 0.11), (0, -0.088, tz - 0.01), bt, root, bevel=0.02)
        for sx in (-1, 1):
            box("Strap", (0.025, 0.2, 0.02), (sx * 0.05, 0, top_z - 0.01), bt, root, bevel=0.008, rot=(math.pi / 2, 0, 0))
            ball("Button", 0.011, (sx * 0.05, -0.1, tz + 0.03), gold, root, segs=10)
    elif outfit == "jacket":
        for sx in (-1, 1):
            box("Lapel", (0.07, 0.02, th * 0.95), (sx * 0.065, -0.082, tz), tp_d if not vip else ink, root, bevel=0.015,
                rot=(0, sx * 0.12, 0))
        box("Inner", (0.06, 0.02, th * 0.8), (0, -0.088, tz), white, root, bevel=0.01)
        if vip:
            box("Bowtie", (0.06, 0.02, 0.03), (0, -0.1, top_z - 0.02), material("Bow", rgba(0xC9441F), 0.4), root,
                bevel=0.01)
            ball("StarPin", 0.017, (0.07, -0.1, tz + 0.05), gold, root, segs=12)
    elif outfit == "chef":
        box("Apron", (0.17, 0.02, 0.22), (0, -0.09, tz - 0.04), white, root, bevel=0.03)
        for sz in (0.04, -0.01, -0.06):
            ball("ChefButton", 0.01, (0.035, -0.1, tz + sz + 0.04), ink, root, segs=8)
    else:  # tee: collar ring
        bpy.ops.mesh.primitive_torus_add(major_radius=0.05, minor_radius=0.012, location=(0, 0, top_z))
        finish(bpy.context.active_object, "Collar", tp_d, root)

    # arms by pose: (elbow, hand) per side, shoulder fixed
    sh_z = top_z - 0.03
    poses = {
        "idle": lambda sx: ((sx * 0.16, 0, sh_z - 0.1), (sx * 0.17, -0.01, sh_z - 0.2)),
        "wave": lambda sx: ((sx * 0.2, 0, sh_z + 0.05), (sx * 0.23, -0.02, sh_z + 0.17)) if sx == 1 else poses["idle"](sx),
        "cheer": lambda sx: ((sx * 0.19, 0, sh_z + 0.08), (sx * 0.21, -0.02, sh_z + 0.2)),
        "eat": lambda sx: ((sx * 0.15, -0.05, sh_z - 0.1), (sx * 0.06, -0.14, sh_z - 0.03)) if sx == 1 else poses["idle"](sx),
        "hips": lambda sx: ((sx * 0.2, 0.01, sh_z - 0.07), (sx * 0.12, -0.01, sh_z - 0.15)),
        "crossed": lambda sx: ((sx * 0.15, -0.06, sh_z - 0.1), (-sx * 0.06, -0.12, sh_z - 0.08)),
        "phone": lambda sx: ((sx * 0.15, -0.05, sh_z - 0.11), (sx * 0.05, -0.15, sh_z - 0.03)) if sx == 1 else poses["idle"](sx),
        "hold": lambda sx: ((sx * 0.15, -0.05, sh_z - 0.11), (sx * 0.06, -0.15, sh_z - 0.08)),
    }
    for sx in (-1, 1):
        s0 = (sx * 0.115 * wide, 0, sh_z)
        e, h = poses[pose](sx)
        e = (e[0] * wide, e[1], e[2])
        h = (h[0] * (wide if abs(h[0]) > 0.1 else 1), h[1], h[2])
        ball("Shoulder", 0.04, s0, tp, root, segs=16)
        limb("UpperArm", s0, e, 0.034, tp if outfit != "tee" else tp, root)
        limb("Forearm", e, h, 0.03, sk if outfit in ("tee", "dress", "overalls") else tp, root)
        if outfit not in ("tee", "dress", "overalls"):
            cyl("Cuff", 0.033, 0.02, h, tp_d, root)
        mitten(h, sk, root, sx)
        if sx == -1 and "watch" in acc:
            cyl("Watch", 0.034, 0.02, (h[0], h[1], h[2] + 0.04), gold, root)
    if pose == "eat":
        d = dish("red")
        d.parent = root
        d.location = (0.06, -0.17, sh_z - 0.02)
        d.scale = (0.45, 0.45, 0.45)
        d.rotation_euler = (0.7, 0, 0)
    if pose == "phone":
        box("Phone", (0.05, 0.012, 0.085), (0.05, -0.17, sh_z + 0.01), ink, root, bevel=0.008, rot=(0.4, 0, 0))
    if pose == "hold" and vip:
        box("Notebook", (0.12, 0.016, 0.09), (0, -0.18, sh_z - 0.07), material("Note", rgba(0xFFF3DF), 0.6), root,
            bevel=0.006, rot=(0.5, 0, 0))
        limb("Pen", (0.05, -0.2, sh_z - 0.04), (0.09, -0.22, sh_z + 0.03), 0.006, gold, root)

    # head: slightly egg shaped, cheeks
    H = top_z + 0.2 * (1.05 if body == "kid" else 1)
    R = 0.165 * (1.08 if body == "kid" else 1)
    cyl("Neck", 0.036, 0.08, (0, 0, top_z + 0.02), sk, root)
    ball("Head", R, (0, 0, H), sk, root, scale=(1, 0.95, 0.97))
    ball("Jaw", R * 0.82, (0, -0.012, H - 0.045), sk, root, scale=(1, 0.95, 0.8))
    for sx in (-1, 1):
        ball("Ear", 0.034, (sx * R * 0.97, 0.005, H - 0.005), sk, root, scale=(0.55, 0.9, 1.1))
        if "earrings" in acc:
            ball("Earring", 0.013, (sx * R * 0.99, -0.005, H - 0.05), gold, root, segs=10)
    fy = -R * 0.9  # face surface
    ez = H + 0.005
    ball("Nose", 0.02, (0, fy - 0.012, H - 0.035), sk, root, scale=(1, 0.8, 0.8), segs=14)
    for sx in (-1, 1):
        ex = sx * 0.058
        if mood in ("excited",):
            arc("EyeClosed", 0.024, 0.25, math.pi - 0.25, (ex, fy - 0.006, ez - 0.01), 0.007, ink, root)
        elif mood == "love":
            ball("HeartEyeL", 0.014, (ex - 0.009, fy - 0.01, ez + 0.006), material("HeartPink", rgba(0xFF4F7B), 0.3), root, segs=10)
            ball("HeartEyeR", 0.014, (ex + 0.009, fy - 0.01, ez + 0.006), material("HeartPink", rgba(0xFF4F7B), 0.3), root, segs=10)
            bpy.ops.mesh.primitive_cone_add(vertices=12, radius1=0.021, radius2=0, depth=0.026, location=(ex, fy - 0.01, ez - 0.012))
            c = finish(bpy.context.active_object, "HeartTip", material("HeartPink", rgba(0xFF4F7B), 0.3), root)
            c.rotation_euler = (math.pi, 0, 0)
        else:
            open_ = 1.25 if mood == "oh" else (0.75 if mood == "impatient" else 1.0)
            ball("EyeWhite", 0.032, (ex, fy + 0.004, ez), white, root, scale=(0.85, 0.45, 1.15 * open_), segs=20)
            look = -0.006 if mood == "impatient" else 0.0  # side-eye
            ball("Iris", 0.022, (ex + look, fy - 0.009, ez - 0.004), iri, root, scale=(0.85, 0.4, 1.1 * open_), segs=16)
            ball("Pupil", 0.012, (ex + look, fy - 0.016, ez - 0.004), ink, root, scale=(0.85, 0.4, 1.1), segs=12)
            ball("Glint", 0.0075, (ex + 0.008, fy - 0.022, ez + 0.012), white, root, segs=8)
            ball("Glint2", 0.0035, (ex - 0.006, fy - 0.022, ez - 0.012), white, root, segs=6)
            if mood == "impatient":  # heavy upper lid
                box("Lid", (0.06, 0.02, 0.02), (ex, fy - 0.004, ez + 0.025), sk, root, bevel=0.008, seg=2)
            if style in ("long", "bob", "bun") or body == "elder" and False:
                for t in (-1, 0, 1):
                    box("Lash", (0.004, 0.004, 0.016), (ex + sx * 0.022 + t * 0.006, fy - 0.006, ez + 0.03 + abs(t) * -0.003),
                        ink, root, bevel=0.0015, seg=1, rot=(0, sx * 0.5, 0))
        tilt = {"impatient": -0.4, "sad": 0.45, "oh": 0.0}.get(mood, -0.1) * sx
        lift = 0.012 if mood in ("oh", "excited", "love") else 0.0
        b = box("Brow", (0.048, 0.013, 0.013), (ex, fy - 0.002, ez + 0.052 + lift), hr, root, bevel=0.005, seg=2)
        b.rotation_euler = (0, tilt, 0)
        ball("Blush", 0.024, (sx * 0.095, fy + 0.018, H - 0.045), blush, root, scale=(1, 0.3, 0.6), segs=12)
    mz = H - 0.085
    my = fy + 0.012
    if mood in ("happy",):
        arc("Smile", 0.036, math.pi + 0.45, 2 * math.pi - 0.45, (0, my - 0.004, mz + 0.03), 0.0085, mouth, root)
    elif mood in ("excited", "love"):
        ball("OpenMouth", 0.034, (0, my - 0.002, mz), mouth, root, scale=(1.1, 0.4, 0.75), segs=18)
        box("Teeth", (0.05, 0.01, 0.012), (0, my - 0.014, mz + 0.016), white, root, bevel=0.005, seg=2)
        ball("Tongue", 0.018, (0, my - 0.01, mz - 0.012), material("Tongue", rgba(0xFF6B81), 0.5), root, scale=(1, 0.4, 0.6), segs=10)
    elif mood == "oh":
        ball("OhMouth", 0.017, (0, my - 0.004, mz), mouth, root, scale=(0.9, 0.4, 1.2), segs=14)
    elif mood == "impatient":
        arc("Pout", 0.05, math.pi / 2 - 0.3, math.pi / 2 + 0.3, (0.008, my - 0.002, mz - 0.04), 0.008, mouth, root)
    else:
        arc("Frown", 0.03, 0.55, math.pi - 0.55, (0, my - 0.002, mz - 0.025), 0.0085, mouth, root)
    if mood == "sad":
        ball("Tear", 0.012, (0.07, fy - 0.004, ez - 0.04), material("Tear", rgba(0x8FD3FF), 0.05), root, scale=(0.8, 0.6, 1.3), segs=10)

    # hair
    hz = H + 0.02
    cap_like = style in ("cap", "beret")
    if style == "bald":
        pass
    elif not cap_like:
        ball("Hair", R * 1.04, (0, 0.022, hz + 0.012), hr, root, scale=(1.02, 0.98, 0.86))
        # fringe: three soft clumps across the forehead
        for t in (-1, 0, 1):
            ball("Fringe", 0.05, (t * 0.06, fy * 0.82, hz + 0.085 - abs(t) * 0.02), hr, root, scale=(1.2, 0.55, 0.6), segs=16)
    else:
        ball("HairBack", R * 1.02, (0, 0.03, hz - 0.01), hr, root, scale=(1, 0.95, 0.8))
    if style == "bob":
        for sx in (-1, 1):
            ball("BobSide", 0.08, (sx * 0.135, 0.015, H - 0.04), hr, root, scale=(0.55, 1, 1.3))
    elif style == "bun":
        ball("Bun", 0.07, (0, 0.06, hz + 0.18), hr, root)
    elif style == "ponytail":
        ball("TieKnot", 0.03, (0, 0.15, hz + 0.06), material("Scrunchie", rgba(0xFF6B8A), 0.5), root)
        limb("Tail", (0, 0.17, hz + 0.05), (0, 0.22, hz - 0.12), 0.045, hr, root)
    elif style == "long":
        box("LongHair", (0.3, 0.1, 0.3), (0, 0.085, H - 0.1), hr, root, bevel=0.05)
        for sx in (-1, 1):
            box("SideLock", (0.05, 0.06, 0.2), (sx * 0.14, -0.04, H - 0.08), hr, root, bevel=0.024)
    elif style == "curly":
        rnd = random.Random(hair)
        for i in range(16):
            a = i * math.tau / 16
            ball("Curl", 0.055, (math.cos(a) * 0.13, 0.03 + math.sin(a) * 0.09, hz + 0.06 + rnd.uniform(-0.02, 0.04)), hr, root, segs=14)
        ball("CurlTop", 0.1, (0, 0.02, hz + 0.1), hr, root)
    elif style == "spiky":
        for i in range(7):
            a = i * math.tau / 7
            bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=0.05, radius2=0, depth=0.12,
                                            location=(math.cos(a) * 0.08, 0.02 + math.sin(a) * 0.08, hz + 0.14))
            o = finish(bpy.context.active_object, "Spike", hr, root)
            o.rotation_euler = (-math.sin(a) * 0.5, math.cos(a) * 0.5, 0)
    elif style == "cap":
        capm = material(f"Cap_{top:x}", rgba(top, 0.75), 0.5)
        ball("Cap", R * 1.04, (0, 0.012, hz + 0.02), capm, root, scale=(1, 1, 0.68))
        box("Brim", (0.2, 0.15, 0.018), (0, -0.17, hz + 0.04), capm, root, bevel=0.009, rot=(0.15, 0, 0))
        ball("CapButton", 0.016, (0, 0.012, hz + 0.135), capm, root, segs=10)
    elif style == "beret":
        ber = material("Beret", rgba(0x1B1D24), 0.7)
        cyl("Beret", 0.16, 0.05, (0.025, 0.01, hz + 0.1), ber, root, bevel=0.022, rot=(0, 0.25, 0))
        cyl("BeretStem", 0.012, 0.03, (0.04, 0.01, hz + 0.14), ber, root, rot=(0, 0.25, 0))
    if body == "elder" and "glasses" not in acc:
        acc = tuple(acc) + ("glasses",)
    if outfit == "chef":
        band = material("Apron", rgba(0xFFFFFF), 0.5)
        cyl("ChefBand", 0.135, 0.06, (0, 0.01, hz + 0.12), band, root, bevel=0.01)
        for dx, dy in ((0, 0), (-0.06, 0.02), (0.06, 0.02), (0, 0.06)):
            ball("ChefPuff", 0.08, (dx, 0.01 + dy, hz + 0.21), band, root)

    # accessories
    gy = fy - 0.026
    if "glasses" in acc or "shades" in acc:
        frame = material("Frame", rgba(0x2B1B12 if "glasses" in acc else 0x15121F), 0.3)
        lens = material("Lens", rgba(0x15121F), 0.08, metal=0.4) if "shades" in acc else None
        for sx in (-1, 1):
            bpy.ops.mesh.primitive_torus_add(major_radius=0.036, minor_radius=0.006, location=(sx * 0.058, gy, ez))
            t = finish(bpy.context.active_object, "Rim", frame, root)
            t.rotation_euler = (math.pi / 2, 0, 0)
            if lens:
                c = cyl("Shade", 0.034, 0.006, (sx * 0.058, gy - 0.002, ez), lens, root, rot=(math.pi / 2, 0, 0))
            limb("Temple", (sx * 0.093, gy + 0.01, ez), (sx * R * 0.95, 0.0, ez + 0.01), 0.005, frame, root)
        limb("Bridge", (-0.022, gy, ez + 0.006), (0.022, gy, ez + 0.006), 0.005, frame, root)
    if "headphones" in acc:
        hp = material("Headphones", rgba(0xFF6B8A), 0.35)
        arc("Band", R * 1.08, 0.15, math.pi - 0.15, (0, 0.0, H), 0.012, hp, root)
        for sx in (-1, 1):
            cyl("Cup", 0.045, 0.04, (sx * R * 1.0, 0, H - 0.01), hp, root, rot=(0, math.pi / 2, 0), bevel=0.015)
    if "scarf" in acc:
        sc = material("Scarf", rgba(0xFFB703), 0.8)
        bpy.ops.mesh.primitive_torus_add(major_radius=0.065, minor_radius=0.03, location=(0, 0, top_z + 0.01))
        finish(bpy.context.active_object, "Scarf", sc, root)
        box("ScarfTail", (0.045, 0.02, 0.12), (0.04, -0.09, top_z - 0.07), sc, root, bevel=0.012, rot=(0, -0.15, 0))
    if "backpack" in acc:
        bp = material("Backpack", rgba(0x1F7A78), 0.6)
        box("Backpack", (0.17, 0.09, 0.19), (0, 0.13, tz), bp, root, bevel=0.035)
        box("BPocket", (0.12, 0.03, 0.07), (0, 0.18, tz - 0.04), material("BackpackDark", rgba(0x1F7A78, 0.7), 0.6), root, bevel=0.015)
    if "tote" in acc:
        tb = material("Tote", rgba(0xF2E2C4), 0.8)
        box("Tote", (0.13, 0.035, 0.15), (-0.2 * wide, -0.03, sh_z - 0.29), tb, root, bevel=0.012)
        box("ToteLogo", (0.06, 0.01, 0.05), (-0.2 * wide, -0.05, sh_z - 0.28), material("Food2_red", rgba(0xEF476F), 0.4), root, bevel=0.01)
        arc("ToteStrap", 0.045, 0.1, math.pi - 0.1, (-0.2 * wide, -0.03, sh_z - 0.215), 0.006, tb, root)
    if "balloon" in acc:
        bl = material("Balloon", rgba(0xEF476F), 0.15)
        ball("Balloon", 0.11, (0.24, 0.05, sh_z + 0.42), bl, root, scale=(1, 1, 1.15))
        limb("BalloonString", (0.2, -0.01, sh_z - 0.2), (0.24, 0.05, sh_z + 0.29), 0.003, white, root)
    if vip:
        # gold spotlight disc under the feet and a crown-star above the head
        cyl("VipGlow", 0.24, 0.006, (0, 0, 0.003), material("VipGlow", rgba(0xFFD166), 0.4, emit=0.6), root)
        pts = [((0.07 if i % 2 == 0 else 0.03) * math.cos(math.pi / 2 + i * math.pi / 5),
                (0.07 if i % 2 == 0 else 0.03) * math.sin(math.pi / 2 + i * math.pi / 5)) for i in range(10)]
        st = prism("VipStar", pts, -0.012, 0.012, material("VipStar", rgba(0xFFD166), 0.3, emit=1.2), root, bevel=0.006)
        st.rotation_euler = (math.pi / 2, 0, 0)
        st.location = (0, 0, H + 0.3)
    root.scale = (k, k, k) if body == "kid" else (1, 1, 1)
    return root


CAST4 = [  # skin, hair, top, bottom, style, mood, pose, outfit, body, acc, iris, shoes
    (SKINS[0], HAIRS[1], 0xEF476F, 0x2C3550, "ponytail", "excited", "cheer", "tee", "adult", ("earrings",), 1, 0xFFFFFF),
    (SKINS[2], HAIRS[2], 0x3A86FF, 0x3A3F4E, "cap", "happy", "wave", "hoodie", "adult", ("headphones",), 0, 0xFF6B8A),
    (SKINS[3], HAIRS[3], 0xFFB703, 0x5B8DEF, "bob", "love", "eat", "overalls", "kid", ("balloon",), 2, 0xFFFFFF),
    (SKINS[1], HAIRS[0], 0x3FAE5A, 0x2C3550, "spiky", "impatient", "crossed", "jacket", "tall", ("backpack",), 3, 0xFFB703),
    (SKINS[4], HAIRS[4], 0x9B5DE5, 0x2C3550, "long", "sad", "idle", "dress", "adult", ("tote",), 0, 0xFFFFFF),
    (SKINS[5], HAIRS[5], 0xF2E2C4, 0x6B4426, "curly", "happy", "phone", "jacket", "elder", ("scarf",), 3, 0x6B4426),
]


def people_sheet4():
    """Cast: six different festival-goers, plus the gold VIP food critic and a chef."""
    A.clear()
    A.stage(bg=0xFFF2DC)
    A.ground((14, 14), 0xF7E6C4)
    for i, c in enumerate(CAST4):
        p = person3(*c[:4], style=c[4], mood=c[5], pose=c[6], outfit=c[7], body=c[8], acc=c[9], iris=c[10], shoes=c[11])
        p.location = ((i - 3.5) * 0.5, 0, 0)
    v = person3(SKINS[1], HAIRS[2], 0xE8B84A, 0x15121F, style="beret", mood="happy", pose="hold", outfit="jacket",
                body="adult", acc=("shades", "watch"), vip=True, shoes=0x15121F, name="VIP")
    v.location = (2.5 * 0.5 + 0.05, 0, 0)
    c = person3(SKINS[5], HAIRS[2], 0xFFFFFF, 0x3A3F4E, style="short", mood="happy", pose="wave", outfit="chef", name="Chef")
    c.location = (3.5 * 0.5 + 0.1, 0, 0)
    A.camera((0, -4.6, 1.0), (math.radians(86), 0, 0), ortho=4.3)
    A.render(os.path.join(RENDERS, "people_v4.png"), 1600, 640)


def reactions_sheet():
    """One customer through a whole order: waiting, impatient, wrong dish, served, love, walking off eating."""
    A.clear()
    A.stage(bg=0xFFF2DC)
    A.ground((14, 14), 0xF7E6C4)
    beats = [("happy", "idle"), ("impatient", "hips"), ("oh", "idle"), ("sad", "idle"), ("excited", "cheer"),
             ("love", "eat")]
    for i, (md, po) in enumerate(beats):
        p = person3(SKINS[0], HAIRS[1], 0x1F7A78, 0x2C3550, style="bun", mood=md, pose=po, outfit="hoodie",
                    acc=("earrings",), iris=1, shoes=0xFFFFFF)
        p.location = ((i - 2.5) * 0.52, 0, 0)
    A.camera((0, -4.6, 0.85), (math.radians(87), 0, 0), ortho=3.3)
    A.render(os.path.join(RENDERS, "reactions_v4.png"), 1500, 560)


def dish_icons():
    """Order-bubble icons: each dish alone, three-quarter view, transparent background, 256 px."""
    for c in COLORS:
        A.clear()
        A.stage()
        bpy.context.scene.render.film_transparent = True
        d = dish(c)
        d.scale = (3, 3, 3)
        A.camera((0, -2.2, 1.9), (math.radians(50), 0, 0), ortho=1.05)
        A.render(os.path.join(RENDERS, f"dish_{c}.png"), 256, 256)


UNITY_UI = os.path.join(os.getcwd(), "unity", "SnackJam", "Assets", "_Project", "Resources", "UI")


def ui_art():
    """Home and splash art: each v4 truck and each stall in three-quarter view, transparent, straight into Unity's UI folder."""
    def aim(target, pitch, ortho, dist=10):
        p = math.radians(pitch)  # from vertical; camera looks along +Y and down
        A.camera((target[0], target[1] - dist * math.sin(p), target[2] + dist * math.cos(p)), (p, 0, 0), ortho=ortho)

    yaw = math.radians(-38)
    for c, cells in [(c, 1) for c in COLORS] + [("blue", 2)]:
        A.clear()
        A.stage()
        bpy.context.scene.render.film_transparent = True
        t = truck4(c, cells)
        t.rotation_euler = (0, 0, yaw)
        half = 0.5 * (cells - 1)  # the truck runs back (+Y) from its front cell
        aim((-half * math.sin(yaw), half * math.cos(yaw), 0.5), 62, 1.85 + 0.85 * (cells - 1))
        A.render(os.path.join(UNITY_UI, f"art_truck_{c}{'_long' if cells > 1 else ''}.png"), 360 + 150 * (cells - 1), 320)
    for c in ("red", "blue"):  # level sheet (SJ-40): no dish, the world's dish icon goes on the plate
        A.clear()
        A.stage()
        bpy.context.scene.render.film_transparent = True
        truck4(c, 1, with_dish=False).rotation_euler = (0, 0, yaw)
        aim((0, 0, 0.5), 62, 1.85)
        A.render(os.path.join(UNITY_UI, f"art_truck_{c}_plain.png"), 360, 320)
    if os.environ.get("PLAIN_ONLY"):
        return
    for c in ("red", "green", "blue", "purple"):
        A.clear()
        A.stage()
        bpy.context.scene.render.film_transparent = True
        stall(0, 0, c, 0xFFE0A3)
        aim((0, 0, 0.68), 62, 1.75)
        A.render(os.path.join(UNITY_UI, f"art_stall_{c}.png"), 300, 300)


# ---------- Unity export ----------

MOUNT = [None]  # the last white vehicle's roof-dish spot (y, z, scale), Blender units

def export_white(build, name):
    """One white vehicle for Unity to tint (BoardView.Spawn): body materials come out *_white, no dish; the dish spot
    goes to Models/mounts.txt (name y z scale) since the export joins everything into one mesh."""
    COLORS["white"] = 0xFFFFFF
    try:
        MOUNT[0] = None
        A.clear()
        export_fbx(build("white"), name)
    finally:
        del COLORS["white"]
    path = os.path.join(UNITY_MODELS, "mounts.txt")
    lines = [l for l in (open(path).read().splitlines() if os.path.exists(path) else []) if l and l.split()[0] != name]
    y, z, sc = MOUNT[0]
    lines.append(f"{name} {y:.4f} {z:.4f} {sc:.4f}")
    open(path, "w").write("\n".join(sorted(lines)) + "\n")

UNITY_MODELS = os.path.join(os.getcwd(), "unity", "SnackJam", "Assets", "_Project", "Resources", "Models")


def _join(objs, name):
    """Join meshes into one unparented object with its transform applied (origin at the world origin)."""
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1:
        bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    o.name = name
    mw = o.matrix_world.copy()
    o.parent = None
    o.matrix_world = mw
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return o


LEG_PARTS = ("Leg", "LegJoint", "Sock", "Sole", "Shoe")
ARM_PARTS = ("UpperArm", "UpperArmJoint", "Forearm", "ForearmJoint", "Cuff", "Palm", "Thumb", "Watch")
HEAD_PARTS = ("Head", "Jaw", "Ear", "Earring", "Nose", "EyeWhite", "Iris", "Pupil", "Glint", "Glint2", "Lid", "Lash",
              "Brow", "Blush", "Smile", "OpenMouth", "Teeth", "Tongue", "OhMouth", "Pout", "Frown", "Tear", "EyeClosed",
              "HeartEyeL", "HeartEyeR", "HeartTip", "Hair", "Fringe", "HairBack", "BobSide", "Bun", "TieKnot", "Tail", "TailJoint",
              "LongHair", "SideLock", "Curl", "CurlTop", "Spike", "Cap", "Brim", "CapButton", "Beret", "BeretStem",
              "ChefBand", "ChefPuff", "Rim", "Shade", "Temple", "Bridge", "Band", "Cup")


def export_fbx(root, name, legs=False, wheels=False):
    """Export one model for Unity as a single mesh (one draw call; nested empties confuse FBX axis baking).
    legs=True (people): each leg and its shoe become their own mesh, LegL / LegR, pivoted at the hip, so Unity can
    swing them in a walk cycle."""
    objs = [root, *root.children_recursive]
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        if o.type in ("CURVE", "MESH"):
            o.select_set(True)
    meshes = [o for o in objs if o.type in ("CURVE", "MESH")]
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.convert(target="MESH")
    bpy.ops.object.make_single_user(object=True, obdata=True)
    meshes = [o for o in bpy.context.selected_objects if o.type == "MESH"]
    parts = []
    if legs:
        for side, leg in ((-1, "LegL"), (1, "LegR")):
            grp = [o for o in meshes if o.name.split(".")[0] in LEG_PARTS and o.matrix_world.translation.x * side > 0]
            if not grp:
                continue
            meshes = [o for o in meshes if o not in grp]
            o = _join(grp, leg)
            vs = o.data.vertices
            bpy.context.scene.cursor.location = (sum(v.co.x for v in vs) / len(vs), 0, max(v.co.z for v in vs))
            bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
            parts.append(o)
        # arms, pivoted at the shoulder (the shoulder ball stays on the body so the joint never gaps)
        for side, arm in ((-1, "ArmL"), (1, "ArmR")):
            grp = [o for o in meshes if o.name.split(".")[0] in ARM_PARTS and o.matrix_world.translation.x * side > 0]
            if not grp:
                continue
            meshes = [o for o in meshes if o not in grp]
            # forearm and hand: a child part pivoted at the elbow (the upper arm's joint ball)
            elbow = [o for o in grp if o.name.split(".")[0] == "UpperArmJoint"]
            fore = [o for o in grp if o.name.split(".")[0] not in ("UpperArm", "UpperArmJoint")]
            ep = elbow[0].matrix_world.translation.copy() if elbow else None
            grp = [o for o in grp if o not in fore] if ep is not None and fore else grp
            o = _join(grp, arm)
            vs = o.data.vertices
            top = max(v.co.z for v in vs)
            hi = [v.co for v in vs if v.co.z > top - 0.03]
            bpy.context.scene.cursor.location = (sum(c.x for c in hi) / len(hi), sum(c.y for c in hi) / len(hi), top - 0.035)
            bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
            parts.append(o)
            if ep is not None and fore:
                f = _join(fore, "Fore" + arm[-1])
                bpy.context.scene.cursor.location = ep
                bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
                f.parent = o
                f.matrix_parent_inverse = o.matrix_world.inverted()
                parts.append(f)
        # head and everything on it, pivoted at the neck
        grp = [o for o in meshes if o.name.split(".")[0] in HEAD_PARTS]
        skull = [o for o in grp if o.name.split(".")[0] in ("Head", "Jaw")]
        if skull:
            neck = min((o.matrix_world @ Vector(c)).z for o in skull for c in o.bound_box)
            meshes = [o for o in meshes if o not in grp]
            o = _join(grp, "Head")
            bpy.context.scene.cursor.location = (0, 0, neck)
            bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
            parts.append(o)
        bpy.context.scene.cursor.location = (0, 0, 0)
    if wheels:  # each tyre with its hub becomes WheelN, pivoted at its axle, so Unity can turn it
        tyres = [o for o in meshes if o.name.split(".")[0] == "Tyre"]
        hubs = [o for o in meshes if o.name.split(".")[0] == "Hub"]
        groups = [(ty.matrix_world.translation.copy(), [ty] + [h for h in hubs if (h.matrix_world.translation - ty.matrix_world.translation).length < 0.01])
                  for ty in tyres]  # grouped before any join: joining removes the objects it merges
        used = {o.name for _, g in groups for o in g}
        meshes = [o for o in meshes if o.name not in used]
        lug = material("Lug", rgba(0xF4F7FB), rough=0.4)
        for i, (c, grp) in enumerate(groups):
            sx = 1 if c.x > 0 else -1
            for k in range(2):  # a white cross on the hub, so a turning wheel reads as turning
                sp = box("Spoke", (0.02, 0.2, 0.035), (c.x + sx * 0.066, c.y, c.z), lug, None, bevel=0.005, rot=(math.pi / 2 * k, 0, 0))
                grp.append(sp)
            o = _join(grp, f"Wheel{i}")
            bpy.context.scene.cursor.location = c
            bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
            parts.append(o)
        bpy.context.scene.cursor.location = (0, 0, 0)
    parts.insert(0, _join(meshes, name))
    bpy.ops.object.select_all(action="DESELECT")
    for o in parts:
        o.select_set(True)
    path = os.path.join(UNITY_MODELS, f"{name}.fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"},
                             apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True,
                             use_mesh_modifiers=True, mesh_smooth_type="FACE", add_leaf_bones=False,
                             axis_forward="-Z", axis_up="Y")
    print("wrote", path)


def unity_models():
    """Every model the first Unity level needs. Blender front (-Y) ends up as Unity -Z."""
    os.makedirs(UNITY_MODELS, exist_ok=True)
    def one(build, name, legs=False):
        A.clear()
        export_fbx(build(), name, legs)
    for cells, suf in ((1, ""), (2, "_long"), (3, "_xl")):
        export_white(lambda c, cells=cells: truck4(c, cells), f"truck{suf}")
    for c in COLORS:
        one(lambda: dish(c), f"dish_{c}")
    one(lambda: tiered_stand([]), "stand")
    def gather(build, name):
        """Builders that place loose objects: collect them under one root."""
        def run():
            r = empty(name)
            build()
            for o in bpy.data.objects:
                if o is not r and o.parent is None and o.type in ("MESH", "CURVE", "EMPTY"):
                    o.parent = r
            return r
        return run
    one(gather(lambda: tray(0, 0), "Tray"), "tray")
    for c in ("red", "green", "blue", "purple"):
        one(lambda: stall(0, 0, c, 0xFFE0A3), f"stall_{c}")
    one(gather(lambda: lamp_post(0, 0), "Lamp"), "lamp_post")
    one(gather(lambda: planter(0, 0), "Planter"), "planter")
    one(gather(lambda: string_lights(-3.4, 3.4, 0, 3.3, 0.5), "Lights"), "lights_back")
    one(gather(lambda: string_lights(-3.4, 3.4, 0, 2.6, 0.35, n=14), "Lights"), "lights_front")
    def deck():
        plank = material("Plank", rgba(0x8A5A2B), 0.75)
        dark = material("PlankDark", rgba(0x5E3B1C), 0.8)
        box("Deck", (4.6, 1.3, 0.14), (0, 0, 0.07), plank, bevel=0.03)
        for k in range(9):
            box("PlankGap", (0.02, 1.31, 0.005), (-2.0 + k * 0.5, 0, 0.142), dark, bevel=0)
    one(gather(deck, "Deck"), "deck")
    one(lambda: person3(SKINS[3], HAIRS[2], 0xFFFFFF, 0x3A3F4E, mood="happy", pose="idle", outfit="chef"), "chef", True)
    shirts = [0xEF476F, 0x3A86FF, 0xFFB703, 0x3FAE5A, 0x9B5DE5, 0xFF8C42]
    for k, (po, md) in enumerate((("eat", "love"), ("idle", "happy"), ("wave", "excited"), ("eat", "happy"))):
        c = CAST4[(k + 2) % 6]
        one(lambda: person3(SKINS[(k * 2) % len(SKINS)], HAIRS[k % 5], shirts[(k + 2) % 6], c[3],
                            style=("bun", "cap", "curly", "bob")[k], mood=md, pose="idle",  # Unity animates the arms
                            outfit=("tee", "hoodie", "jacket", "dress")[k]), f"shopper_{k}", True)
    for i, c in enumerate(CAST4):
        one(lambda: person3(*c[:4], style=c[4], mood="happy", pose="idle", outfit=c[7], body=c[8], acc=c[9],
                            iris=c[10], shoes=c[11]), f"person_{i}", True)
    one(lambda: person3(SKINS[1], HAIRS[2], 0xE8B84A, 0x15121F, style="beret", mood="happy", pose="hold",
                        outfit="jacket", acc=("shades", "watch"), vip=True, shoes=0x15121F, name="VIP"), "person_vip", True)


def kitchen_preview():
    """Close-up of two warming racks with every dish type."""
    A.clear()
    A.stage(bg=0xFFF2DC)
    A.ground((10, 10), 0xF7E6C4)
    for x, cols in ((-0.5, ["purple", "red", "red", "yellow", "yellow", "green"]),
                    (0.5, ["blue", "blue", "green", "purple", "red", "yellow", "yellow", "blue"])):
        r = tiered_stand(cols)
        r.location = (x, 0, 0)
    chef = person2(SKINS[5], HAIRS[2], 0xFFFFFF, "short", "happy", "wave", True, pants=0x3A3F4E)
    chef.location = (1.25, -0.1, 0)
    chef.scale = (1.3, 1.3, 1.3)
    A.camera((2.4, -4.6, 2.6), (math.radians(72), 0, math.radians(27)), ortho=3.4)
    A.render(os.path.join(RENDERS, "kitchen_v3.png"), 1000, 1000)



if __name__ == "__main__":
    os.makedirs(RENDERS, exist_ok=True)
    only = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if not only or "dispenser" in only:
        dispenser_preview()
    if not only or "trucks" in only:
        trucks_preview()
    if not only or "market" in only:
        market()
    if not only or "people" in only:
        people_sheet()
    if not only or "people4" in only:
        people_sheet4()
    if not only or "reactions" in only:
        reactions_sheet()
    if "trucks4" in only:
        trucks4_preview()
    if "unity" in only:
        unity_models()
    if "icons" in only:
        dish_icons()
    if "uiart" in only:
        ui_art()
    if not only or "kitchen" in only:
        kitchen_preview()
