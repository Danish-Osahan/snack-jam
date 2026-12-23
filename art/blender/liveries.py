"""
Snack Jam garage styles (liveries), the showroom stage and the wooden market crate. Canvas design art.

A style never changes a truck's body colour: colour is how players match a truck to its dish. Styles change the kit
around it (trim, lights, lanterns, signs), so every truck in the fleet wears it and it reads in every level.

    blender -b -P art/blender/liveries.py              # every style, the showroom and the crate
    blender -b -P art/blender/liveries.py -- crate     # just one part: styles | showroom | crate
"""

import math
import os
import sys

import bpy

sys.path.insert(0, os.path.join(os.getcwd(), "art", "blender"))
import snackjam_assets as A  # noqa: E402
import snackjam_v2 as V  # noqa: E402
from snackjam_assets import box, cyl, empty, rgba  # noqa: E402

RENDERS = os.path.join(os.getcwd(), "art", "blender", "renders")
W, FRONT, KF = 0.84, -0.45, -0.13  # truck4: width, front, kitchen box front


def dims(cells):
    """truck4's back, kitchen centre and kitchen length for a truck `cells` long."""
    back = 0.45 + (cells - 1)
    return back, (KF + back) / 2, back - KF


def mat(name, hexcol, **kw):
    return A.material(name, rgba(hexcol), **kw)


def recolour(root, part, m):
    for o in root.children_recursive:
        if o.name.startswith(part):
            o.data.materials.clear()
            o.data.materials.append(m)


def neon(t, cells=1):
    """Neon Night: dark trim, glowing tubes along the roof and band, a magenta glow under the chassis."""
    BACK, KY, KL = dims(cells)
    ink = mat("NeonInk", 0x241A36, rough=0.35)
    recolour(t, "Band", ink)
    recolour(t, "RoofPlate", ink)
    cyan = mat("NeonCyan", 0x5CF2FF, emit=9.0)
    pink = mat("NeonPink", 0xFF4FB8, emit=9.0)
    for sx in (-1, 1):
        box("TubeRoof", (0.08, KL + 0.06, 0.08), (sx * (W / 2 + 0.045), KY, 0.88), cyan, t, bevel=0.035)  # SJ-13: thick enough to read at game size
        box("TubeAwning", (0.075, KL + 0.12, 0.075), (sx * 0.6, KY, 0.72), cyan, t, bevel=0.03)  # the awning edge: reads from the level camera
        box("TubeBand", (0.065, KL, 0.065), (sx * (W / 2 + 0.035), KY, 0.45), pink, t, bevel=0.028)
        box("TubeCab", (0.06, 0.32, 0.06), (sx * (W / 2 + 0.03), FRONT + 0.17, 0.67), cyan, t, bevel=0.025)
        for z in (0.53, 0.71):  # glowing frame round the serving hatch
            box("HatchTube", (0.045, min(0.46, KL * 0.6), 0.045), (sx * (W / 2 + 0.022), KY, z), pink, t, bevel=0.018)
    py = max(KY, KF + 0.03 + 0.17 + (0.2 if cells == 1 else 0.28))  # the dish plate, as truck4 places it
    bpy.ops.mesh.primitive_torus_add(major_radius=0.25 if cells == 1 else 0.33, minor_radius=0.034, location=(0, py, 0.9))
    A.finish(bpy.context.active_object, "Halo", cyan, t, 0.0, 2)
    box("Underglow", (W - 0.2, BACK - FRONT - 0.2, 0.01), (0, 0, 0.04), mat("Glow", 0xFF4FB8, emit=4.0), t, bevel=0.0)


def retro(t, cells=1):
    """Retro Diner: chequered band, chrome roof rails, whitewall tyres and a marquee of bulbs on the roof."""
    BACK, KY, KL = dims(cells)
    black = mat("CheckBlack", 0x1E1A24, rough=0.4)
    white = mat("CheckWhite", 0xFFFFFF, rough=0.4)
    chrome = mat("Chrome", 0xC9CED8, rough=0.2, metal=0.9)
    n = 8 * cells
    w = (KL - 0.04) / n
    for sx in (-1, 1):
        for i in range(n):
            for j in range(2):
                box("Check", (0.014, w, 0.045), (sx * (W / 2 + 0.012), KY - (KL - 0.04) / 2 + w * (i + 0.5), 0.42 + j * 0.045),
                    black if (i + j) % 2 else white, t, bevel=0.0)
        box("Rail", (0.05, KL + 0.06, 0.05), (sx * (W / 2 - 0.01), KY, 0.9), chrome, t, bevel=0.02)
        box("Fin", (0.03, 0.3, 0.16), (sx * (W / 2 - 0.0), BACK - 0.12, 0.7), chrome, t, bevel=0.02)
        for y in [FRONT + 0.21, BACK - 0.21] + ([(FRONT + BACK) / 2] if cells >= 2 else []):
            cyl("Whitewall", 0.1, 0.126, (sx * (W / 2 - 0.03), y, 0.14), white, t, rot=(0, math.pi / 2, 0))
            cyl("Hub2", 0.06, 0.13, (sx * (W / 2 - 0.03), y, 0.14), chrome, t, rot=(0, math.pi / 2, 0))
    sign = mat("Marquee", 0xFFF6E6, rough=0.5)
    bulb = mat("Bulb", 0xFFE08A, emit=7.0)
    box("Marquee", (0.8, 0.07, 0.26), (0, BACK - 0.04, 1.02), sign, t, bevel=0.03)
    box("MarqueeRed", (0.66, 0.075, 0.12), (0, BACK - 0.04, 1.02), mat("Red", 0xE8432A, rough=0.4), t, bevel=0.02)
    for i in range(10):
        for z in (1.12, 0.92):
            V.ball("Bulb", 0.022, (-0.36 + i * 0.08, BACK - 0.085, z), bulb, t)


def lantern(t, cells=1):
    """Lantern Stall: paper lanterns along both awnings on a thin cord, and a wooden crate rack on the roof."""
    BACK, KY, KL = dims(cells)
    cord = mat("Cord", 0x3A2A1E, rough=0.8)
    red = mat("LanternGlowRed", 0xE8432A, rough=0.6, emit=1.6)
    gold = mat("LanternGlowGold", 0xFFB84A, rough=0.6, emit=1.6)
    wood = mat("Wood", 0xA9713F, rough=0.75)
    for sx in (-1, 1):
        box("Cord", (0.012, KL + 0.1, 0.012), (sx * 0.58, KY, 0.71), cord, t, bevel=0.0)
        k = 1 + 2 * cells
        for i, y in enumerate(KY - KL * 0.38 + KL * 0.76 * j / (k - 1) for j in range(k)):
            l = A.cyl("Lantern", 0.085, 0.15, (sx * 0.58, y, 0.6), red if i % 2 == 0 else gold, t, verts=16, bevel=0.05)
            l.scale = (1, 1, 1.1)
            cyl("Cap", 0.045, 0.03, (sx * 0.58, y, 0.69), cord, t)
    for sx in (-1, 1):  # two posts and an arc of lanterns over the roof
        box("Pole", (0.03, 0.03, 0.45), (sx * 0.4, BACK - 0.06, 1.05), wood, t, bevel=0.008)
    for i in range(5):
        x = -0.32 + i * 0.16
        z = 1.22 - 0.08 * math.sin(math.pi * i / 4)
        A.cyl("TopLantern", 0.06, 0.1, (x, BACK - 0.06, z), gold if i % 2 else red, t, verts=16, bevel=0.035)
    box("TopCord", (0.8, 0.01, 0.01), (0, BACK - 0.06, 1.27), cord, t, bevel=0.0)
    for i in range(3):  # roof rack behind the dish
        box("Slat", (0.5, 0.03, 0.02), (0, BACK - 0.05 - i * 0.05, 0.9), wood, t, bevel=0.006)
    for sx in (-1, 1):
        box("Post", (0.03, 0.15, 0.06), (sx * 0.24, BACK - 0.1, 0.89), wood, t, bevel=0.008)


STYLES = {"classic": None, "neon": neon, "retro": retro, "lantern": lantern}


def styled_truck(style, color="red", cells=1):
    t = V.truck4(color, cells)
    if STYLES[style]:
        STYLES[style](t, cells)
    return t


def unity_kits():
    """Each style's parts alone, in truck4's own space, as kit_<style>[_long|_xl].fbx: Unity puts the kit on every
    Night Market truck the player's fleet style applies to."""
    for st, fn in STYLES.items():
        if not fn:
            continue
        for cells, suffix in ((1, ""), (2, "_long"), (3, "_xl")):
            A.clear()
            root = empty(f"Kit_{st}")
            fn(root, cells)
            V.export_fbx(root, f"kit_{st}{suffix}")


def ui_art():
    """The Garage and Shop cards: a red truck in each style, transparent, three-quarter, into Unity's UI folder."""
    ui = os.path.join(os.getcwd(), "unity", "SnackJam", "Assets", "_Project", "Resources", "UI")
    for s in STYLES:
        A.clear()
        A.stage()
        bpy.context.scene.render.film_transparent = True
        t = styled_truck(s)
        t.rotation_euler = (0, 0, math.radians(-38))
        aim((0, 0, 0.55), 62, 1.95)
        A.render(os.path.join(ui, f"art_style_{s}.png"), 360, 320)
    for name, open_lid in (("art_crate", False), ("art_crate_open", True)):  # the wooden crate replaces the purple one
        A.clear()
        A.stage()
        bpy.context.scene.render.film_transparent = True
        c = crate(open_lid)
        c.rotation_euler = (0, 0, math.radians(-30))
        aim((0, 0, 0.75 if open_lid else 0.45), 62, 2.7 if open_lid else 2.0)
        A.render(os.path.join(ui, f"{name}.png"), 320, 320)


def aim(target, pitch, ortho, dist=10):
    p = math.radians(pitch)
    A.camera((target[0], target[1] - dist * math.sin(p), target[2] + dist * math.cos(p)), (p, 0, 0), ortho=ortho)


def styles():
    """One truck per style, three-quarter, transparent: the Shop and Garage cards."""
    for s in STYLES:
        A.clear()
        A.stage()
        bpy.context.scene.render.film_transparent = True
        t = styled_truck(s)
        t.rotation_euler = (0, 0, math.radians(-38))
        aim((0, 0, 0.55), 62, 1.95)
        A.render(os.path.join(RENDERS, f"livery_{s}.png"), 360, 320)


def showroom(style="neon", color="red"):
    """Garage hero: the truck on a turntable under a spotlight, dark glossy floor, warm string lights behind."""
    A.clear()
    A.stage(bg=0x140F22)
    scene = bpy.context.scene
    scene.world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.25
    for o in list(scene.objects):
        if o.type == "LIGHT":
            o.data.energy = 0.6
    floor = mat("Floor", 0x1C1530, rough=0.18, metal=0.3)
    A.ground((30, 30), 0x1C1530).data.materials[0] = floor
    disc = mat("Turntable", 0x17122A, rough=0.5, metal=0.1)
    rim = mat("Rim", 0xFFC86B, emit=2.0)
    cyl("Table", 1.05, 0.08, (0, 0, 0.04), disc, None, verts=64, bevel=0.03)
    bpy.ops.mesh.primitive_torus_add(major_radius=1.05, minor_radius=0.018, major_segments=96, location=(0, 0, 0.075))
    A.finish(bpy.context.active_object, "Rim", rim, None, 0.0, 2)  # a thin glowing ring round the edge
    t = styled_truck(style, color)
    t.location = (0, 0, 0.08)
    t.rotation_euler = (0, 0, math.radians(-38))
    spot = bpy.data.lights.new("Spot", "SPOT")
    spot.energy = 110
    spot.spot_size = math.radians(48)
    spot.spot_blend = 0.6
    spot.color = (1.0, 0.92, 0.8)
    s = bpy.data.objects.new("Spot", spot)
    s.location = (0.6, -1.2, 4.2)
    s.rotation_euler = (math.radians(16), math.radians(8), 0)
    scene.collection.objects.link(s)
    bulb = mat("BackBulb", 0xFFD27A, emit=8.0)
    for i in range(15):  # string lights across the back wall
        x = -2.1 + i * 0.3
        z = 1.75 - 0.3 * math.sin(math.pi * i / 14)
        A.cyl("String", 0.03, 0.04, (x, 2.0, z), bulb, None, verts=12)
    aim((0, 0.2, 0.6), 66, 3.6)
    A.render(os.path.join(RENDERS, f"showroom_{style}.png"), 780, 640)


def crate(open_lid):
    """A wooden market crate with iron corners and a rope handle; open, it is packed with straw, coins and a
    folded style card."""
    root = empty("Crate")
    wood = mat("CrateWood", 0xB97A45, rough=0.7)
    dark = mat("CrateWoodDark", 0x8A5530, rough=0.75)
    iron = mat("Iron", 0x3A3442, rough=0.45, metal=0.7)
    rope = mat("Rope", 0xD9B77A, rough=0.9)
    for i in range(3):  # three planks per side
        z = 0.14 + i * 0.22
        box("PlankF", (1.0, 0.04, 0.2), (0, -0.5, z), wood if i % 2 == 0 else dark, root, bevel=0.015)
        box("PlankB", (1.0, 0.04, 0.2), (0, 0.5, z), wood, root, bevel=0.015)
        box("PlankL", (0.04, 1.0, 0.2), (-0.5, 0, z), dark if i % 2 == 0 else wood, root, bevel=0.015)
        box("PlankR", (0.04, 1.0, 0.2), (0.5, 0, z), wood, root, bevel=0.015)
    box("Floor", (0.98, 0.98, 0.04), (0, 0, 0.04), dark, root, bevel=0.01)
    for sx in (-1, 1):
        for sy in (-1, 1):
            box("Corner", (0.09, 0.09, 0.72), (sx * 0.49, sy * 0.49, 0.36), iron, root, bevel=0.02)
    tor = bpy.ops.mesh.primitive_torus_add(major_radius=0.12, minor_radius=0.025, location=(-0.53, 0, 0.5),
                                           rotation=(0, math.pi / 2, 0))
    A.finish(bpy.context.active_object, "Rope", rope, root, 0.0, 2)
    lid = empty("Lid", (0, 0.52, 0.7))
    lid.parent = root
    for i in range(4):
        box("LidPlank", (0.25, 1.04, 0.06), (-0.375 + i * 0.25, -0.52, 0.03), wood if i % 2 else dark, lid, bevel=0.012)
    box("LidBrace", (1.04, 0.1, 0.07), (0, -0.52, 0.065), iron, lid, bevel=0.015)
    if open_lid:
        lid.rotation_euler = (math.radians(-70), 0, 0)
        straw = mat("Straw", 0xE8C46A, rough=0.9)
        box("Straw", (0.92, 0.92, 0.1), (0, 0, 0.66), straw, root, bevel=0.04)
        coin = mat("Coin", 0xFFC93C, rough=0.25, metal=0.7)
        for i, (x, y, z, rx, rz) in enumerate([(-0.22, -0.15, 0.74, 20, 10), (0.08, -0.22, 0.76, 35, -30),
                                               (0.25, 0.05, 0.75, 10, 50), (-0.05, 0.12, 0.78, 50, 80)]):
            cyl(f"Coin{i}", 0.12, 0.035, (x, y, z), coin, root, rot=(math.radians(rx), 0, math.radians(rz)), bevel=0.01)
        card = mat("Card", 0xFFF6E6, rough=0.5)
        band = mat("CardBand", 0xE8532A, rough=0.4)
        c = box("StyleCard", (0.36, 0.03, 0.46), (-0.18, 0.2, 0.92), card, root, bevel=0.02, rot=(math.radians(-12), 0, math.radians(-8)))
        box("CardBand", (0.36, 0.035, 0.1), (-0.18, 0.2, 1.08), band, root, bevel=0.01, rot=(math.radians(-12), 0, math.radians(-8)))
        glow = mat("CrateGlow", 0xFFE7A0, emit=1.0)
        box("Glow", (0.86, 0.86, 0.01), (0, 0, 0.72), glow, root, bevel=0.0)
    return root


def coin_pile():
    """The Shop's free-gift art: three stacks of coins and a few loose ones, on a soft shadow (no crate: the gift is coins)."""
    root = empty("Coins")
    gold = mat("Coin", 0xFFC93C, rough=0.25, metal=0.6)
    rim = mat("CoinRim", 0xE0A100, rough=0.3, metal=0.6)
    for (x, y, n) in ((-0.32, 0.1, 5), (0.05, 0.25, 8), (0.36, 0.05, 4)):
        for k in range(n):
            j = 0.012 * ((k * 7) % 3 - 1)
            cyl("Coin", 0.2, 0.06, (x + j, y - j, 0.04 + k * 0.065), rim if k % 2 else gold, root, bevel=0.012)
    for i, (x, y, rx, rz) in enumerate([(-0.05, -0.32, 70, 20), (0.35, -0.3, 0, 0), (-0.45, -0.25, 0, 0)]):
        cyl(f"Loose{i}", 0.2, 0.06, (x, y, 0.2 if rx else 0.04), gold, root, rot=(math.radians(rx), 0, math.radians(rz)), bevel=0.012)
    return root


def trail(t, kind, gold=False, face=0.0, phase=None):
    """A chain trail behind truck t (one cell): toy-like 3D bits in the game's own look, rising and spreading behind
    the back wall the way the exhaust puffs do. kind: puffs | sprinkles | popcorn | stars."""
    import random
    r = random.Random(7)
    goldm = mat("TrailGold", 0xFFC93C, rough=0.25, metal=0.6)
    puff = mat("Puff", 0xFFFFFF, rough=0.8)
    def along(n, y0=0.62, y1=2.9):
        for i in range(n):  # phase set: the bits flow back from the truck and wrap, so frames loop
            k = i / max(1, n - 1) if phase is None else (i / n + phase) % 1.0
            yield k, y0 + (y1 - y0) * k
    if kind == "puffs":
        for k, y in along(7):
            V.ball("Puff", 0.1 + 0.14 * k, (0.12 * math.sin(k * 6), y, 0.3 + 0.18 * k), goldm if gold else puff, t)
    if kind == "sprinkles":
        cols = [mat(f"Sprinkle{c:x}", c, rough=0.35) for c in (0xFF6FA8, 0xFFC93C, 0x5CC8FF, 0x6BD68A, 0xFFFFFF, 0xB98AFF)]
        for k, y in along(46):
            box("Sprinkle", (0.035, 0.13, 0.035), (r.uniform(-1, 1) * (0.12 + 0.42 * k), y + r.uniform(-0.1, 0.1), 0.22 + r.uniform(0, 0.55) * (0.3 + k)),
                goldm if gold else r.choice(cols), t, bevel=0.016, rot=(r.uniform(0, 3), r.uniform(0, 3), r.uniform(0, 3)))
        for k, y in along(4, 0.6, 1.4):
            V.ball("Puff", 0.09 + 0.07 * k, (0, y, 0.25 + 0.1 * k), puff, t)
    if kind == "popcorn":
        corn = mat("Popcorn", 0xFFF1CF, rough=0.7)
        butter = mat("Butter", 0xFFD36B, rough=0.5)
        for k, y in along(16):
            x, z = r.uniform(-1, 1) * (0.1 + 0.35 * k), 0.3 + 0.9 * math.sin(math.pi * min(1, k * 1.2)) * r.uniform(0.5, 1)
            for j in range(4):
                V.ball("Corn", r.uniform(0.045, 0.07), (x + r.uniform(-0.06, 0.06), y + r.uniform(-0.06, 0.06), z + r.uniform(-0.05, 0.05)),
                       goldm if gold else (butter if j == 0 else corn), t, segs=16)
    if kind == "stars":
        star = mat("StarGlow", 0xFFD166, rough=0.3, emit=0.6)
        for k, y in along(12):
            s5 = 0.06 + 0.1 * (1 - k)
            pts = [((s5 if i % 2 == 0 else s5 * 0.45) * math.cos(math.pi / 2 + i * math.pi / 5),
                    (s5 if i % 2 == 0 else s5 * 0.45) * math.sin(math.pi / 2 + i * math.pi / 5)) for i in range(10)]
            o = V.prism("Star", pts, -0.04, 0.04, goldm if gold else star, t, bevel=0.02)
            o.location = (0.25 * math.sin(k * 7), y, 0.35 + 0.35 * k + 0.12 * math.cos(k * 9))
            o.rotation_euler = (math.radians(62), r.uniform(-0.3, 0.3), face)  # face the camera
    if gold:  # a little glitter round any gold trail
        for k, y in along(14):
            V.ball("Glint", 0.025, (r.uniform(-0.5, 0.5), y, r.uniform(0.2, 1.0)), mat("Glint", 0xFFF6C8, emit=3.0), t, segs=8)


def trails():
    """Shop cards (side three-quarter, red truck), the level overlay (blue truck driving at the camera) and gold versions."""
    def shot(kind, color, path, yaw, pitch, ortho, target, w, h, gold=False):
        A.clear()
        A.stage()
        bpy.context.scene.render.film_transparent = True
        t = V.truck4(color, 1)
        trail(t, kind, gold, face=math.radians(-yaw))
        t.rotation_euler = (0, 0, math.radians(yaw))
        aim(target, pitch, ortho)
        A.render(path, w, h)
    for k in ("puffs", "sprinkles", "popcorn", "stars"):
        shot(k, "red", os.path.join(RENDERS, f"trail_{k}.png"), -62, 62, 4.0, (1.25, 0.7, 0.55), 360, 230)
    shot("popcorn", "blue", os.path.join(RENDERS, "trail_popcorn_gold.png"), -62, 62, 4.0, (1.25, 0.7, 0.55), 360, 230, gold=True)
    shot("sprinkles", "blue", os.path.join(RENDERS, "trail_level_sprinkles.png"), 0, 50, 4.0, (0, 1.45, 0.5), 220, 420)


def drive_clip(kind, color, out, frames=16, w=360, h=230, road=False, ortho=4.0, target=(1.25, 0.7, 0.55), yaw=-62, pitch=62):
    """A looping clip of a truck driving with its trail: tyres spin, the trail streams back, road dashes scroll.
    Writes frames to renders/clip/<name>_NN.png (packed into an animated WebP outside Blender, which has no PIL);
    in Unity the same look is the live particle trail."""
    for f in range(frames):
        ph = f / frames
        A.clear()
        A.stage()
        bpy.context.scene.render.film_transparent = not road
        bpy.context.scene.cycles.samples = 24
        t = V.truck4(color, 1)
        bpy.context.view_layer.update()
        lug = mat("Lug", 0xF4F7FB, rough=0.4)
        for ty in [o for o in t.children if o.name.startswith("Tyre")]:
            c = ty.matrix_world.translation.copy()
            piv = empty("Wheel", tuple(c))
            bpy.context.view_layer.update()
            for o in [o for o in t.children if o.name.startswith(("Tyre", "Hub")) and (o.matrix_world.translation - c).length < 0.01]:
                o.parent = piv
                o.matrix_parent_inverse = piv.matrix_world.inverted()
            sx = 1 if c.x > 0 else -1
            for k in range(2):  # a cross on the hub and tread blocks, so the spin reads
                box("Spoke", (0.02, 0.2, 0.035), (sx * 0.065, 0, 0), lug, piv, bevel=0.005, rot=(math.pi / 2 * k, 0, 0))
            for k in range(8):
                ang = k * math.pi / 4
                box("Tread", (0.124, 0.03, 0.014), (0, 0.137 * math.cos(ang), 0.137 * math.sin(ang)), mat("TreadDark", 0x1E1A26, rough=0.9), piv, bevel=0.005, rot=(ang, 0, 0))
            piv.parent = t
            piv.rotation_euler = (-2 * math.pi * ph / 2, 0, 0)  # half a turn a loop: the cross is symmetric
        trail(t, kind, face=math.radians(-yaw), phase=ph)
        if road:
            asphalt = mat("Asphalt", 0x4A4458, rough=0.9)
            dash = mat("Dash", 0xFFFFFF, rough=0.6)
            box("Road", (1.7, 12, 0.02), (0, 2, -0.01), asphalt, t, bevel=0.0)
            for side in (-1, 1):
                box("Edge", (0.05, 12, 0.022), (side * 0.78, 2, -0.004), mat("EdgeYellow", 0xFFD166), t, bevel=0.0)
            for j in range(-4, 10):
                box("Dash", (0.06, 0.4, 0.022), (0, -1.5 + (j + ph) * 0.8, -0.004), dash, t, bevel=0.0)
        t.location.z = 0.012 * math.sin(ph * 4 * math.pi)
        t.rotation_euler = (0, 0, math.radians(yaw))
        aim(target, pitch, ortho)
        fp = os.path.join(RENDERS, "clip", f"{os.path.basename(out)}_{f:02d}.png")
        A.render(fp, w, h)


def crates():
    for name, open_lid in (("crate_wood", False), ("crate_wood_open", True)):
        A.clear()
        A.stage()
        bpy.context.scene.render.film_transparent = True
        c = crate(open_lid)
        c.rotation_euler = (0, 0, math.radians(-30))
        aim((0, 0, 0.75 if open_lid else 0.45), 62, 2.7 if open_lid else 2.0)
        A.render(os.path.join(RENDERS, f"{name}.png"), 360, 360)


if __name__ == "__main__":
    only = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if not only or "styles" in only:
        styles()
    if not only or "showroom" in only:
        showroom()
    if not only or "crate" in only:
        crates()
    if "wheels" in only:  # re-export the trucks with turning wheels
        for c in V.COLORS:
            for cells, suf in ((1, ""), (2, "_long"), (3, "_xl")):
                A.clear()
                V.export_fbx(V.truck4(c, cells), f"truck_{c}{suf}", wheels=True)
    if "clips" in only:
        os.makedirs(os.path.join(RENDERS, "clip"), exist_ok=True)
        for k in ("sprinkles", "popcorn", "stars"):
            if "sheet" not in only:
                drive_clip(k, "red", os.path.join(RENDERS, f"clip_{k}.webp"))
        drive_clip("sprinkles", "blue", os.path.join(RENDERS, "clip_sheet_sprinkles.webp"), w=640, h=360, road=True,
                   ortho=3.9, target=(0.75, 0.55, 0.3), yaw=-58, pitch=58)
    if "clip1" in only:
        os.makedirs(os.path.join(RENDERS, "clip"), exist_ok=True)
        drive_clip("sprinkles", "red", os.path.join(RENDERS, "clip_test.webp"), frames=2)
    if "trails" in only:
        trails()
    if "coins" in only:
        A.clear()
        A.stage()
        bpy.context.scene.render.film_transparent = True
        coin_pile().rotation_euler = (0, 0, math.radians(-20))
        aim((0, 0, 0.3), 58, 1.7)
        A.render(os.path.join(RENDERS, "coin_pile.png"), 360, 300)
    if "unity" in only:
        unity_kits()
        ui_art()
