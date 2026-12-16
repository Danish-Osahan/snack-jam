"""
Snack Jam 3D assets, built from code. Style test: food truck (any color, 1 or 2 cells long) and silo.

Run from the repo root:
    blender --background --python art/blender/snackjam_assets.py
    blender --background --python art/blender/snackjam_assets.py -- sprites   # one part only

Writes preview renders to art/blender/renders/ and .glb models to art/blender/export/.

Conventions (match the rules engine and level JSON):
- 1 grid cell = 1 Blender unit (metre). Ground is z = 0.
- A truck's origin is the centre of its FRONT cell; the body trails behind it.
- The front of a truck points to Blender -Y, which the glTF exporter writes as +Z (Unity forward).
  Verify on first Unity import.
- Materials are named by role (Body, BodyDark, Glass, Tyre, ...) so the game can recolor Body/BodyDark.
"""

import math
import os

import bpy

ROOT = os.getcwd()
RENDERS = os.path.join(ROOT, "art", "blender", "renders")
EXPORT = os.path.join(ROOT, "art", "blender", "export")

# Same palette as prototype/snack-jam/src/colors.ts.
COLORS = {
    "red": 0xEF476F,
    "blue": 0x3A86FF,
    "green": 0x3FAE5A,
    "yellow": 0xFFB703,
    "purple": 0x9B5DE5,
}
CREAM = 0xFFF6E6
CHROME = 0xC9CED8
RUBBER = 0x1B1D24
CHASSIS = 0x2B2F3A
ASPHALT = 0x4A4F5C
SLOT = 0x5A6070
BRASS = 0xB89B68


# ---------- helpers ----------

def linear(c: float) -> float:
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def rgba(hexv: int, k: float = 1.0, white: float = 0.0):
    out = []
    for shift in (16, 8, 0):
        c = linear(((hexv >> shift) & 255) / 255)
        c = c * k
        c = c + (1 - c) * white
        out.append(c)
    return (*out, 1.0)


def material(name, color, rough=0.45, metal=0.0, glass=False, emit=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    try:
        m.use_nodes = True
    except Exception:
        pass
    p = m.node_tree.nodes.get("Principled BSDF")
    p.inputs["Base Color"].default_value = color
    p.inputs["Roughness"].default_value = rough
    p.inputs["Metallic"].default_value = metal
    if glass:
        p.inputs["Transmission Weight"].default_value = 1.0
        p.inputs["IOR"].default_value = 1.15
    if emit:
        p.inputs["Emission Color"].default_value = color
        p.inputs["Emission Strength"].default_value = emit
    m.diffuse_color = color
    return m


def finish(o, name, mat, parent, bevel=0.0, seg=4, smooth=True):
    o.name = name
    if bevel:
        mod = o.modifiers.new("bevel", "BEVEL")
        mod.width = bevel
        mod.segments = seg
        mod.limit_method = "ANGLE"
        bpy.ops.object.modifier_apply(modifier=mod.name)
    if smooth:
        try:
            bpy.ops.object.shade_smooth_by_angle(angle=math.radians(40))
        except Exception:
            bpy.ops.object.shade_smooth()
    o.data.materials.append(mat)
    if parent:
        o.parent = parent
    return o


def box(name, size, loc, mat, parent=None, bevel=0.04, seg=4, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o = bpy.context.active_object
    o.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    finish(o, name, mat, parent, bevel, seg)
    o.rotation_euler = rot
    return o


def cyl(name, r, depth, loc, mat, parent=None, rot=(0, 0, 0), verts=32, bevel=0.0):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=depth, location=loc)
    o = bpy.context.active_object
    finish(o, name, mat, parent, bevel, 3)
    o.rotation_euler = rot
    return o


def empty(name, loc=(0, 0, 0)):
    o = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(o)
    o.location = loc
    return o


# ---------- food sign on the roof (one shape per color, as in the prototype) ----------

def food(color, y, z, parent):
    c = COLORS[color]
    m = material(f"Food_{color}", rgba(c), rough=0.35)
    leaf = material("Leaf", rgba(0x2E8B3E), rough=0.5)
    cyl("SignBase", 0.15, 0.04, (0, y, z + 0.02), material("Cream", rgba(CREAM), 0.5), parent, bevel=0.015)
    top = z + 0.04
    if color == "red":  # tomato
        bpy.ops.mesh.primitive_uv_sphere_add(radius=0.12, segments=32, ring_count=16, location=(0, y, top + 0.1))
        o = bpy.context.active_object
        o.scale = (1, 1, 0.82)
        finish(o, "Tomato", m, parent)
        for i in range(5):
            a = i * math.tau / 5
            box("Leaf", (0.09, 0.03, 0.015), (math.cos(a) * 0.04, y + math.sin(a) * 0.04, top + 0.19), leaf, parent,
                bevel=0.006, rot=(0, 0.25, a))
    elif color == "blue":  # blueberry cube on its corner
        o = box("Blueberry", (0.15, 0.15, 0.15), (0, y, top + 0.095), m, parent, bevel=0.03)
        o.rotation_euler = (math.radians(45), math.radians(35), 0)
    elif color == "green":  # lettuce cone
        bpy.ops.mesh.primitive_cone_add(vertices=24, radius1=0.12, radius2=0.0, depth=0.22, location=(0, y, top + 0.11))
        finish(bpy.context.active_object, "Lettuce", m, parent, bevel=0.02, seg=3)
    elif color == "yellow":  # cheese wedge
        o = cyl("Cheese", 0.15, 0.12, (0, y, top + 0.06), m, parent, verts=3, bevel=0.02)
    else:  # onion star
        bpy.ops.mesh.primitive_cone_add(vertices=5, radius1=0.14, radius2=0.14, depth=0.08, location=(0, y, top + 0.06))
        finish(bpy.context.active_object, "Onion", m, parent, bevel=0.02, seg=3)


# ---------- truck ----------

def truck(color, cells=1, name=None):
    """Food truck. Origin = centre of the front cell on the ground, front toward -Y."""
    root = empty(name or f"Truck_{color}_{cells}")
    c = COLORS[color]
    body = material(f"Body_{color}", rgba(c), rough=0.4)
    dark = material(f"BodyDark_{color}", rgba(c, 0.55), rough=0.4)
    roof = material(f"Roof_{color}", rgba(c, 1.0, 0.25), rough=0.45)
    cream = material("Cream", rgba(CREAM), rough=0.5)
    glass = material("Glass", rgba(0x1D2A44), rough=0.12, metal=0.2)
    chrome = material("Chrome", rgba(CHROME), rough=0.25, metal=0.8)
    tyre = material("Tyre", rgba(RUBBER), rough=0.85)
    chassis = material("Chassis", rgba(CHASSIS), rough=0.7)
    lamp = material("Lamp", rgba(0xFFF1B8), rough=0.2, emit=2.0)

    W = 0.72
    front = -0.42
    back = 0.42 + (cells - 1)
    length = back - front

    box("Chassis", (W - 0.06, length - 0.06, 0.12), (0, (front + back) / 2, 0.16), chassis, root, bevel=0.03)
    box("Bumper", (W + 0.02, 0.07, 0.08), (0, front - 0.005, 0.19), chrome, root, bevel=0.03)

    # cab
    cab_back = front + 0.32
    box("Cab", (W, 0.32, 0.36), (0, (front + cab_back) / 2, 0.39), dark, root, bevel=0.08)
    box("Windshield", (W - 0.16, 0.04, 0.13), (0, front - 0.002, 0.45), glass, root, bevel=0.02)
    box("SideWindows", (W + 0.012, 0.16, 0.12), (0, front + 0.14, 0.45), glass, root, bevel=0.02)
    for sx in (-1, 1):
        cyl("Headlight", 0.045, 0.03, (sx * 0.24, front - 0.01, 0.29), lamp, root, rot=(math.pi / 2, 0, 0))

    # cargo box
    cargo_front = cab_back - 0.02
    cargo_len = back - cargo_front
    cy = (cargo_front + back) / 2
    box("Cargo", (W, cargo_len, 0.46), (0, cy, 0.43), body, root, bevel=0.07)
    box("Roof", (W - 0.08, cargo_len - 0.08, 0.05), (0, cy, 0.67), roof, root, bevel=0.025)

    # serving window + striped awning, both sides
    win_len = min(0.5, cargo_len - 0.2) if cells == 1 else cargo_len * 0.55
    for sx in (-1, 1):
        box("Window", (0.03, win_len, 0.17), (sx * (W / 2 + 0.004), cy, 0.44), cream, root, bevel=0.012)
        box("Counter", (0.06, win_len + 0.02, 0.03), (sx * (W / 2 + 0.02), cy, 0.355), chrome, root, bevel=0.01)
        stripes = max(4, round(win_len / 0.08))
        w = (win_len + 0.06) / stripes
        for i in range(stripes):
            y = cy - (win_len + 0.06) / 2 + w * (i + 0.5)
            box("Awning", (0.15, w + 0.002, 0.018), (sx * (W / 2 + 0.065), y, 0.565),
                cream if i % 2 else body, root, bevel=0.005, seg=2, rot=(0, sx * math.radians(28), 0))

    # wheels: front axle under the cab, rear axle at the back (and a middle one on long trucks)
    axles = [front + 0.2, back - 0.2] + ([front + 1.0] if cells == 2 else [])
    for y in axles:
        for sx in (-1, 1):
            x = sx * (W / 2 - 0.03)
            cyl("Tyre", 0.12, 0.11, (x, y, 0.12), tyre, root, rot=(0, math.pi / 2, 0), bevel=0.03)
            cyl("Hub", 0.055, 0.115, (x, y, 0.12), chrome, root, rot=(0, math.pi / 2, 0))

    food(color, cy, 0.695, root)
    return root


# ---------- silo ----------

def sand_material(col):
    """Preview sand: grainy bump so layers read as sand, not liquid."""
    name = f"Sand_{col}"
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    m = material(name, rgba(COLORS[col]), rough=0.95)
    nt = m.node_tree
    noise = nt.nodes.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = 350
    bump = nt.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.7
    nt.links.new(noise.outputs["Fac"], bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], nt.nodes["Principled BSDF"].inputs["Normal"])
    return m

def silo(name="Silo", height=2.2, sand=None):
    """Glass silo on legs with a funnel spout. Origin on the ground under the spout.
    `sand` (bottom-to-top list of colors) adds preview-only layers named PreviewSand*; the game draws its own."""
    root = empty(name)
    glass = material("SiloGlass", rgba(0xDFF1F7), rough=0.05, glass=True)
    brass = material("Brass", rgba(BRASS), rough=0.35, metal=0.6)
    R = 0.38
    base = 0.55
    bpy.ops.mesh.primitive_cylinder_add(vertices=48, radius=R, depth=height, location=(0, 0, base + height / 2))
    tube = bpy.context.active_object
    sol = tube.modifiers.new("shell", "SOLIDIFY")
    sol.thickness = 0.02
    bpy.ops.object.modifier_apply(modifier=sol.name)
    finish(tube, "Tube", glass, root, bevel=0.02, seg=3)
    cyl("Cap", R + 0.04, 0.1, (0, 0, base + height + 0.03), brass, root, verts=48, bevel=0.03)
    cyl("CapKnob", 0.08, 0.08, (0, 0, base + height + 0.12), brass, root, bevel=0.025)
    bpy.ops.mesh.primitive_torus_add(major_radius=R + 0.012, minor_radius=0.022, location=(0, 0, base + 0.02))
    finish(bpy.context.active_object, "Band", brass, root)
    bpy.ops.mesh.primitive_cone_add(vertices=48, radius1=0.08, radius2=R + 0.02, depth=0.28, location=(0, 0, base - 0.12))
    finish(bpy.context.active_object, "Funnel", brass, root, bevel=0.015, seg=2)
    cyl("Spout", 0.075, 0.16, (0, 0, base - 0.32), brass, root, bevel=0.02)
    for i in range(3):
        a = i * math.tau / 3 + math.pi / 2
        cyl("Leg", 0.025, base + 0.05, (math.cos(a) * (R - 0.04), math.sin(a) * (R - 0.04), (base + 0.05) / 2),
            brass, root)

    if sand:
        layer = (height - 0.25) / max(10, len(sand))
        for i, col in enumerate(sand):
            m = sand_material(col)
            cyl(f"PreviewSand{i}", R - 0.025, layer, (0, 0, base + 0.01 + layer * (i + 0.5)), m, root, verts=48)
    return root


# ---------- scene ----------

def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def stage(bg=0xFFF2DC):
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 64
    scene.cycles.use_denoising = True
    scene.view_settings.view_transform = "Standard"
    world = bpy.data.worlds.new("World")
    scene.world = world
    try:
        world.use_nodes = True
    except Exception:
        pass
    world.node_tree.nodes["Background"].inputs["Color"].default_value = rgba(bg)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.9
    sun = bpy.data.lights.new("Sun", "SUN")
    sun.energy = 3.2
    sun.angle = math.radians(12)
    s = bpy.data.objects.new("Sun", sun)
    s.rotation_euler = (math.radians(40), math.radians(-20), math.radians(-30))
    scene.collection.objects.link(s)


def camera(loc, rot, ortho=None, lens=50):
    cam = bpy.data.cameras.new("Cam")
    if ortho:
        cam.type = "ORTHO"
        cam.ortho_scale = ortho
    else:
        cam.lens = lens
    o = bpy.data.objects.new("Cam", cam)
    o.location = loc
    o.rotation_euler = rot
    bpy.context.scene.collection.objects.link(o)
    bpy.context.scene.camera = o


def ground(size, color, z=0.0):
    bpy.ops.mesh.primitive_plane_add(size=1, location=(0, 0, z))
    g = bpy.context.active_object
    g.scale = (size[0], size[1], 1)
    g.data.materials.append(material(f"Ground_{color:x}", rgba(color), rough=0.95))
    return g


def render(path, w, h):
    scene = bpy.context.scene
    scene.render.resolution_x = w
    scene.render.resolution_y = h
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print("wrote", path)


def export(root, path):
    bpy.ops.object.select_all(action="DESELECT")
    for o in [root, *root.children_recursive]:
        if not o.name.startswith("PreviewSand"):
            o.select_set(True)
    bpy.ops.export_scene.gltf(filepath=path, export_format="GLB", use_selection=True, export_apply=True, export_yup=True)
    print("wrote", path)


def hero():
    """Close 3/4 view: short red truck and long blue truck."""
    clear()
    stage()
    ground((12, 12), ASPHALT)
    a = truck("red", 1)
    a.location = (-0.7, 0.2, 0)
    a.rotation_euler = (0, 0, math.radians(-25))
    b = truck("blue", 2)
    b.location = (0.9, -0.2, 0)
    b.rotation_euler = (0, 0, math.radians(-25))
    camera((4.2, -4.6, 3.4), (math.radians(62), 0, math.radians(42)), lens=55)
    render(os.path.join(RENDERS, "hero.png"), 1200, 900)


def game_view():
    """Roughly how the board reads on a phone: silos at the top, bays, then the lot."""
    clear()
    stage(bg=0xFFF2DC)
    ground((14, 6), 0xF7E6C4, z=0)
    lot = ground((14, 9), ASPHALT, z=0.002)
    lot.location.y = -4.5
    slot = material("Slot", rgba(SLOT), rough=0.9)
    for gx in range(4):
        for gy in range(3):
            box("Cell", (0.9, 0.9, 0.02), (gx - 1.5, -2.6 - gy, 0.012), slot, bevel=0.08, seg=3)
    layers = [
        ["purple", "red", "red", "red", "yellow", "red"],
        ["purple", "green", "green", "green"],
        ["blue", "blue", "blue", "blue", "yellow", "yellow", "blue"],
        ["green", "green", "purple", "purple", "yellow", "yellow"],
    ]
    for i, sand in enumerate(layers):
        s = silo(f"Silo{i}", height=2.0, sand=sand)
        s.location = (i * 1.05 - 1.575, 1.2, 0)
    bay = material("Bay", rgba(0x3A3F4B), rough=0.9)
    for i in range(3):
        box("Bay", (0.86, 0.86, 0.02), (i * 1.05 - 1.575, -0.6, 0.012), bay, bevel=0.1, seg=3)
    parked = truck("purple", 1)
    parked.location = (-1.575, -0.6, 0)
    parked.rotation_euler = (0, 0, math.pi)
    t1 = truck("red", 1)
    t1.location = (-1.5, -2.6, 0)
    t1.rotation_euler = (0, 0, math.pi)  # facing north, toward the silos
    t2 = truck("blue", 2)
    t2.location = (0.5, -3.6, 0)
    t2.rotation_euler = (0, 0, -math.pi / 2)  # facing east, body trailing west
    t3 = truck("green", 1)
    t3.location = (1.5, -2.6, 0)
    t3.rotation_euler = (0, 0, 0)  # facing south
    t4 = truck("yellow", 1)
    t4.location = (-0.5, -4.6, 0)
    t4.rotation_euler = (0, 0, math.pi / 2)  # facing west
    camera((0, -9.2, 10.4), (math.radians(40), 0, 0), ortho=8.6)
    render(os.path.join(RENDERS, "game_view.png"), 900, 1300)


def models():
    clear()
    for color in COLORS:
        export(truck(color, 1), os.path.join(EXPORT, f"truck_{color}_1.glb"))
        clear()
        export(truck(color, 2), os.path.join(EXPORT, f"truck_{color}_2.glb"))
        clear()
    export(silo(), os.path.join(EXPORT, "silo.glb"))


def sprites():
    """Transparent 3/4 renders of single assets, for UI mockups and store art."""
    jobs = [(f"truck_{c}", lambda c=c: truck(c, 1)) for c in COLORS]
    jobs += [("truck_blue_long", lambda: truck("blue", 2)),
             ("silo", lambda: silo(sand=["purple", "red", "red", "yellow", "yellow", "green", "green", "blue"]))]
    for name, build in jobs:
        clear()
        stage()
        bpy.context.scene.render.film_transparent = True
        o = build()
        long = name == "truck_blue_long"
        if name == "silo":
            o.location.z = -0.6
            camera((3.2, -3.4, 2.6), (math.radians(72), 0, math.radians(43)), ortho=3.8)
        else:
            o.location.y = -0.5 if long else 0
            camera((2.2, -2.4, 1.9), (math.radians(62), 0, math.radians(42)), ortho=2.6 if long else 1.9)
        render(os.path.join(RENDERS, f"sprite_{name}.png"), 600, 600)


if __name__ == "__main__":
    os.makedirs(RENDERS, exist_ok=True)
    os.makedirs(EXPORT, exist_ok=True)
    import sys
    only = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if not only or "hero" in only:
        hero()
    if not only or "game" in only:
        game_view()
    if not only or "models" in only:
        models()
    if not only or "sprites" in only:
        sprites()
