"""
Snack Jam reward art: the mystery crate, closed and open, for the win card, the Home rail and the crate reveal.
Same light and three-quarter camera as the truck art (snackjam_v2.ui_art), transparent, straight into Unity's UI folder.

    blender -b -P art/blender/rewards.py
"""

import math
import os
import sys

import bpy

sys.path.insert(0, os.path.join(os.getcwd(), "art", "blender"))
import snackjam_assets as A  # noqa: E402
from snackjam_assets import box, cyl, empty, rgba  # noqa: E402


def material(name, hexcol, **kw):
    return A.material(name, rgba(hexcol), **kw)

UNITY_UI = os.path.join(os.getcwd(), "unity", "SnackJam", "Assets", "_Project", "Resources", "UI")

PURPLE = 0x7A4AE0
GOLD = 0xFFC93C


def crate(open_lid):
    root = empty("Crate")
    body = material("CrateBody", PURPLE, rough=0.5)
    dark = material("CrateSlat", 0x5E34B8, rough=0.55)
    gold = material("CrateGold", GOLD, rough=0.3, metal=0.6)
    box("Body", (1.0, 1.0, 0.72), (0, 0, 0.36), body, root, bevel=0.06)
    for x in (-0.25, 0.25):  # slats, front and sides
        box("SlatF", (0.06, 0.02, 0.6), (x, -0.505, 0.36), dark, root, bevel=0.01)
        box("SlatS", (0.02, 0.06, 0.6), (-0.505, x, 0.36), dark, root, bevel=0.01)
    for sx in (-1, 1):  # gold corner posts
        for sy in (-1, 1):
            box("Corner", (0.14, 0.14, 0.76), (sx * 0.46, sy * 0.46, 0.38), gold, root, bevel=0.03)
    box("Band", (1.04, 0.16, 0.06), (0, -0.0, 0.7), gold, root, bevel=0.02)
    lid = empty("Lid", (0, 0.5, 0.74))  # hinge at the back edge
    lid.parent = root
    box("LidTop", (1.08, 1.08, 0.14), (0, -0.5, 0.07), body, lid, bevel=0.05)
    box("LidBand", (0.18, 1.1, 0.16), (0, -0.5, 0.07), gold, lid, bevel=0.03)
    box("Clasp", (0.2, 0.06, 0.2), (0, -1.05, -0.02), gold, lid, bevel=0.02)
    if open_lid:
        lid.rotation_euler = (math.radians(-62), 0, 0)
        glow = material("Glow", 0xFFE7A0, emit=6.0)
        box("Light", (0.86, 0.86, 0.02), (0, 0, 0.735), glow, root, bevel=0.0)
        coin = material("Coin", GOLD, rough=0.25, metal=0.7)
        for i, (x, y, z, t) in enumerate([(-0.18, -0.1, 0.95, 20), (0.2, 0.05, 1.12, -35), (0.02, -0.2, 1.3, 60)]):
            cyl(f"Coin{i}", 0.13, 0.04, (x, y, z), coin, root, rot=(math.radians(70), math.radians(t), 0), bevel=0.01)
        spark = material("Spark", 0xFFFFFF, emit=4.0)
        for i, (x, z) in enumerate([(-0.45, 1.25), (0.5, 1.0), (0.32, 1.5)]):
            box(f"Spark{i}", (0.05, 0.05, 0.05), (x, -0.3, z), spark, root, bevel=0.0, rot=(0.7, 0.7, 0))
    return root


def decal_plane(icon, size, loc, rot, color, parent):
    """A decal as Unity draws it: the white UI icon on a quad, tinted, alpha-cut."""
    bpy.ops.mesh.primitive_plane_add(size=size, location=loc, rotation=rot)
    o = bpy.context.active_object
    m = bpy.data.materials.new(f"Decal_{icon}")
    m.use_nodes = True
    nt = m.node_tree
    p = nt.nodes["Principled BSDF"]
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(os.path.join(UNITY_UI, f"icon_{icon}.png"))
    mix = nt.nodes.new("ShaderNodeMixRGB")
    mix.blend_type = "MULTIPLY"
    mix.inputs[0].default_value = 1.0
    mix.inputs[2].default_value = rgba(color)
    nt.links.new(tex.outputs["Color"], mix.inputs[1])
    nt.links.new(mix.outputs[0], p.inputs["Base Color"])
    nt.links.new(tex.outputs["Alpha"], p.inputs["Alpha"])
    p.inputs["Roughness"].default_value = 0.4
    o.data.materials.append(m)
    o.parent = parent
    return o


def garage(icon="stripes", color="red"):
    """The Garage stage: a truck three-quarter from behind with a decal on its back wall and cab doors."""
    sys.path.insert(0, os.path.join(os.getcwd(), "art", "blender"))
    import snackjam_v2 as V  # noqa: E402
    A.clear()
    A.stage()
    bpy.context.scene.render.film_transparent = True
    t = V.truck4(color, 1)
    W, back = 0.84, 0.45
    decal_plane(icon, 0.34, (0, back + 0.003, 0.6), (math.pi / 2, 0, math.pi), 0xFFFFFF, t)
    for sx in (-1, 1):
        decal_plane(icon, 0.17, (sx * (W / 2 + 0.003), -0.45 + 0.17, 0.42), (math.pi / 2, 0, sx * math.pi / 2), 0xFFFFFF, t)
    t.rotation_euler = (0, 0, math.radians(215))
    p = math.radians(68)
    A.camera((0, -10 * math.sin(p), 0.45 + 10 * math.cos(p)), (p, 0, 0), ortho=1.6)
    A.render(os.path.join(os.getcwd(), "art", "blender", "renders", f"garage_{color}_{icon}.png"), 440, 360)


def main():
    for name, open_lid in (("art_crate", False), ("art_crate_open", True)):
        A.clear()
        A.stage()
        bpy.context.scene.render.film_transparent = True
        c = crate(open_lid)
        c.rotation_euler = (0, 0, math.radians(-30))
        p = math.radians(62)
        z = 0.8 if open_lid else 0.55
        A.camera((0, -10 * math.sin(p), z + 10 * math.cos(p)), (p, 0, 0), ortho=2.6 if open_lid else 1.9)
        A.render(os.path.join(UNITY_UI, f"{name}.png"), 320, 320)


# Where each vehicle's side plate is (Blender y, z, outer x); Unity BoardView.Decal mirrors this table.
def plate(kind, cells):
    front, back = -0.45, 0.45 + (cells - 1)
    if kind == "truck": return -0.28, 0.5, 0.42 + 0.025
    if kind == "snowcat": return front + 0.18, 0.53, 0.40 + 0.025
    if kind == "surfvan": return (0.375 if cells == 3 else (cells - 1) / 2), 0.33, 0.42 + 0.025
    cab_back = front + 0.55 if cells > 1 else back
    return (front + 0.12 + cab_back - 0.08) / 2, 0.42, 0.34 + 0.02


def fleet(icon="stripes"):
    """Canvas design: one truck per world wearing a decal on its side plates and back wall."""
    import runpy
    g = runpy.run_path(os.path.join(os.getcwd(), "art", "blender", "snackjam_v2.py"), run_name="sj")
    V = runpy.run_path(os.path.join(os.getcwd(), "art", "blender", "vehicles.py"))
    V["install"](g)
    A.clear()
    A.stage()
    bpy.context.scene.render.film_transparent = True
    builds = [("truck", g["truck4"], "red"), ("snowcat", V["snowcat"], "blue"), ("surfvan", V["surfvan"], "yellow"), ("tuktuk", V["tuktuk"], "green")]
    for i, (kind, fn, col) in enumerate(builds):
        t = fn(col, 1)
        y, z, x = plate(kind, 1)
        for sx in (-1, 1):
            decal_plane(icon, 0.13 if kind == "surfvan" else 0.18, (sx * (x + 0.003), y, z), (math.pi / 2, 0, sx * math.pi / 2), 0xFFFFFF, t)
        t.location = (i * 1.5 - 2.25, 0, 0)
        t.rotation_euler = (0, 0, math.radians(-60))
    p = math.radians(62)
    A.camera((0, -10 * math.sin(p), 0.5 + 10 * math.cos(p)), (p, 0, 0), ortho=6.4)
    A.render(os.path.join(os.getcwd(), "art", "blender", "renders", f"fleet_{icon}.png"), 2560, 840)


if "fleet" in sys.argv:
    fleet()
elif "garage" in sys.argv:
    garage()
else:
    main()
