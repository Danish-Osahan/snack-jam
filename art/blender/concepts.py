"""
Snack Jam layout and world concepts for a hard level (~22 long trucks), rendered at the phone play-area aspect.

    blender --background --python art/blender/concepts.py -- A B C          # layouts, Night Market
    blender --background --python art/blender/concepts.py -- world:beach    # chosen layout in another world

Renders go to art/blender/renders/concept_*.png (780x1200 = the 390x600 board band of the canvas design, 2x).
Uses the real game models from snackjam_v2.py (truck4, tiered_stand, person3, stall, ...).
"""

import json
import math
import os
import random
import sys

import bpy

sys.path.insert(0, os.path.join(os.getcwd(), "art", "blender"))
import snackjam_assets as A  # noqa: E402
import snackjam_v2 as V  # noqa: E402
from snackjam_assets import CREAM, box, cyl, material, rgba  # noqa: E402

LEVELS = os.path.join(os.getcwd(), "prototype", "snack-jam", "src", "levels")
W, H = 780, 1200
ROT = {"S": 0.0, "E": math.pi / 2, "N": math.pi, "W": -math.pi / 2}

# Each world: sky, ground, lot paving, slot paint, kerb, light colours, props builder name.
WORLDS = {
    "night": dict(sky=0x1A1E3A, sky_k=0.8, ground=0x3B3550, lot=0x4E4866, paint=0xEDE6FF, kerb=0xC9C1DD,
                  sun=(0.75, 0.82, 1.0), sun_e=1.4, fill=(1.0, 0.93, 0.82), fill_e=1500, lights=True, blocker="fountain", road=0x252133),
    "beach": dict(sky=0xFFB38A, sky_k=0.5, ground=0xE8C88E, lot=0xCFC3AA, paint=0xFFFFFF, kerb=0x9FD6D2,
                  sun=(1.0, 0.8, 0.62), sun_e=1.5, fill=(1.0, 0.9, 0.8), fill_e=380, lights=False, roof="thatch", planks=True, lot2=0xC79A62, road=0xF0DDB0,
                  dash=0xFFFFFF, blocker="castle", look=dict(acc=("shades",), outfit="tee")),
    "snow": dict(sky=0xBFD9F2, sky_k=0.5, ground=0xDCE6F4, lot=0x7D8AA4, paint=0xFFFFFF, kerb=0xE6EEF9,
                 sun=(0.92, 0.95, 1.0), sun_e=1.4, fill=(0.95, 0.97, 1.0), fill_e=360, lights=True, roof="snow", road=0x4A5068, blocker="snowman",
                 look=dict(acc=("scarf",), outfit="jacket")),
}


def stage(w):
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 24
    scene.cycles.use_denoising = True
    scene.view_settings.view_transform = "Standard"
    world = bpy.data.worlds.new("Sky")
    scene.world = world
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = rgba(w["sky"])
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = w["sky_k"]
    sun = bpy.data.lights.new("Sun", "SUN")
    sun.energy = w["sun_e"]
    sun.color = w["sun"]
    sun.angle = math.radians(12)
    s = bpy.data.objects.new("Sun", sun)
    s.rotation_euler = (math.radians(38), math.radians(-22), math.radians(-30))
    scene.collection.objects.link(s)
    fill = bpy.data.lights.new("Fill", "AREA")
    fill.energy = w["fill_e"]
    fill.size = 10
    fill.color = w["fill"]
    f = bpy.data.objects.new("Fill", fill)
    f.location = (0, -1.5, 8)
    scene.collection.objects.link(f)
    g = box("Ground", (30, 30, 0.02), (0, 0, -0.01), material("Ground", rgba(w["ground"]), 0.9), bevel=0)
    return g


def level(n):
    with open(os.path.join(LEVELS, f"level-{n:02d}.json")) as fh:
        return json.load(fh)


def lot(lv, cx, cy, c, w, shape="rect", skip=(), ice=(), caps=False):
    """Paved lot with a painted slot under each truck and a soft dot on every free cell; trucks fill ~80% of
    their slot so there is air between neighbours."""
    gw, gh = lv["gridWidth"], lv["gridHeight"]
    pave = material("LotPave", rgba(w.get("lot2", w["lot"])), 0.85)
    paint = material("SlotPaint", rgba(w["paint"]), 0.6)
    kerb = material("Kerb", rgba(w["kerb"]), 0.7)
    pw, ph = gw * c + 0.5, gh * c + 0.5
    box("Kerb", (pw + 0.16, ph + 0.16, 0.08), (cx, cy, 0.04), kerb, bevel=0.07 if shape == "rect" else 0.35, seg=6)
    box("Lot", (pw, ph, 0.1), (cx, cy, 0.05), pave, bevel=0.05 if shape == "rect" else 0.3, seg=6)

    def at(x, y):
        return (cx + (x - (gw - 1) / 2) * c, cy - (y - (gh - 1) / 2) * c)

    if w.get("planks"):  # boardwalk: plank seams across the lot
        seam = material("Seam", rgba(0x9A7444), 0.8)
        k = -ph / 2 + 0.3
        while k < ph / 2 - 0.1:
            box("Seam", (pw - 0.1, 0.02, 0.004), (cx, cy + k, 0.101), seam, bevel=0)
            k += 0.3
    iceM = material("Ice", rgba(0xBFE6FF), 0.03)
    for x, y in ice:
        box("IceTile", (c - 0.04, c - 0.04, 0.02), (*at(x, y), 0.105), iceM, bevel=0.02)
    taken = set()
    for i, t in enumerate(lv["trucks"]):
        L = t.get("length", 1)
        dx, dy = {"N": (0, -1), "S": (0, 1), "E": (1, 0), "W": (-1, 0)}[t["facing"]]
        cells = [(t["x"] - dx * k, t["y"] - dy * k) for k in range(L)]
        taken.update(cells)
        xs = [at(*p) for p in cells]
        mx = sum(p[0] for p in xs) / L
        my = sum(p[1] for p in xs) / L
        horiz = dx != 0
        long_, short = L * c - 0.06, c - 0.06
        sx, sy = (long_, short) if horiz else (short, long_)
        # slot: two side lines + a back line, like a painted parking bay
        for s in (-1, 1):
            if horiz:
                box("Slot", (sx, 0.025, 0.006), (mx, my + s * sy / 2, 0.103), paint, bevel=0)
            else:
                box("Slot", (0.025, sy, 0.006), (mx + s * sx / 2, my, 0.103), paint, bevel=0)
        if i in skip:
            continue
        tr = V.truck4(t["color"], L)
        fx, fy = at(t["x"], t["y"])
        tr.location = (fx, fy, 0.1)
        tr.rotation_euler = (0, 0, ROT[t["facing"]])
        tr.scale = (c * 0.86,) * 3
        if caps:
            beads(tr, L, t.get("capacity", 3), 0)
    for y in range(gh):
        for x in range(gw):
            if (x, y) not in taken and (x, y) not in ice and not any(b["x"] == x and b["y"] == y for b in lv["blockers"]):
                cyl("Dot", 0.035, 0.006, (*at(x, y), 0.103), paint)
    return at


def fountain(x, y, s):
    stone = material("Stone", rgba(0xD9D2C3), 0.7)
    water = material("Water", rgba(0x6EC6E8), 0.05)
    cyl("Basin", 0.46 * s, 0.22, (x, y, 0.21), stone, bevel=0.05)
    cyl("Water", 0.4 * s, 0.03, (x, y, 0.31), water)
    cyl("Spout", 0.08 * s, 0.4, (x, y, 0.45), stone, bevel=0.02)
    V.ball("Jet", 0.12 * s, (x, y, 0.7), material("Spray", rgba(0xCFEFFF), 0.1, emit=0.6), scale=(1, 1, 1.4))


def kitchen(y, piles, bays, w, parked=()):
    """Compact strip: stalls behind, the stands on a low deck, long trays in front of it."""
    sw = len(piles) * 1.0
    plank = material("Plank", rgba(0x8A5A2B), 0.75)
    box("Deck", (sw + 1.2, 1.15, 0.12), (0, y, 0.06), plank, bevel=0.03)
    for i, cols in enumerate(piles):
        d = V.tiered_stand(cols, name=f"Stand{i}")
        d.location = ((i - (len(piles) - 1) / 2) * 1.0, y - 0.15, 0.12)
        d.scale = (0.92, 0.92, 0.92)
    chef = V.person3(V.SKINS[3], V.HAIRS[2], 0xFFFFFF, 0x3A3F4E, mood="happy", pose="wave", outfit="chef")
    chef.location = (sw / 2 + 0.3, y - 0.1, 0.12)
    chef.scale = (0.95,) * 3
    if True:  # stalls in every world; string lights only where it is dark
        for i, col in enumerate(("red", "green", "blue", "purple")):
            sx = (i - 1.5) * 1.55
            V.stall(sx, y + 1.35, col, 0xFFE0A3)
            if w.get("roof") == "thatch":  # beach: tiki shack
                straw = material("Straw", rgba(0xD9B56A), 0.9)
                box("Thatch", (1.35, 0.9, 0.12), (sx, y + 1.3, 1.3), straw, bevel=0.05, rot=(math.radians(-18), 0, 0))
                for k in range(7):
                    box("Fringe", (0.16, 0.05, 0.16), (sx - 0.6 + k * 0.2, y + 0.88, 1.17), straw, bevel=0.03)
            elif w.get("roof") == "snow":  # snow: chalet with a snow load
                box("SnowRoof", (1.3, 0.8, 0.14), (sx, y + 1.33, 1.32), material("Snow", rgba(0xFFFFFF), 0.6),
                    bevel=0.07, rot=(math.radians(-18), 0, 0))
                for k in range(5):
                    bpy.ops.mesh.primitive_cone_add(vertices=6, radius1=0.035, depth=0.14,
                                                    location=(sx - 0.5 + k * 0.25, y + 0.94, 1.1), rotation=(math.pi, 0, 0))
                    V.finish(bpy.context.active_object, "Icicle", material("Ice", rgba(0xBFE6FF), 0.03), None)
    wood = material("TrayWood", rgba(0xB07A45), 0.6)
    rim = material("PlankDark", rgba(0x5E3B1C), 0.8)
    ty = y - 1.35
    for i in range(bays):
        x = (i - (bays - 1) / 2) * 0.95
        box("Tray", (0.78, 1.1, 0.05), (x, ty, 0.025), wood, bevel=0.02)
        box("TrayRim", (0.78, 0.05, 0.08), (x, ty + 0.55, 0.05), rim, bevel=0.02)
        if i < len(parked):
            t = V.truck4(parked[i], 2)
            t.location = (x, ty + 0.25, 0.05)
            t.rotation_euler = (0, 0, math.pi)
            t.scale = (0.5,) * 3
    return ty


def palm(x, y):
    """Leaning ringed trunk with long drooping leaves (each leaf two boxes: out, then bending down)."""
    trunk = material("PalmTrunk", rgba(0xB0814F), 0.8)
    ring = material("PalmRing", rgba(0x8A6238), 0.8)
    leaf = material("PalmLeaf", rgba(0x3FAE5A), 0.6)
    leaf2 = material("PalmLeafDark", rgba(0x2E8C47), 0.6)
    for k in range(6):
        cyl("Trunk", 0.085 - k * 0.007, 0.3, (x + k * k * 0.012, y, 0.15 + k * 0.28), trunk, bevel=0.02)
        cyl("Ring", 0.09 - k * 0.007, 0.03, (x + k * k * 0.012, y, 0.29 + k * 0.28), ring, bevel=0.01)
    tx, tz = x + 0.3, 1.72
    for a in range(8):
        ang = a * math.tau / 8 + 0.2
        c, s_ = math.cos(ang), math.sin(ang)
        m = leaf if a % 2 == 0 else leaf2
        box("Leaf", (0.42, 0.15, 0.025), (tx + c * 0.22, y + s_ * 0.22, tz + 0.03), m, bevel=0.01, rot=(0, math.radians(10), ang))
        box("LeafTip", (0.36, 0.11, 0.022), (tx + c * 0.55, y + s_ * 0.55, tz - 0.1), m, bevel=0.01, rot=(0, math.radians(38), ang))
    for k in range(3):
        V.ball("Coconut", 0.06, (tx + math.cos(k * 2.1) * 0.08, y + math.sin(k * 2.1) * 0.08, tz - 0.08),
               material("Coconut", rgba(0x6B4426), 0.7))


def umbrella(x, y, col, s=1.0):
    """Beach parasol: striped canopy (colour / white wedges) on a tilted pole, with a little rim of flaps."""
    cyl("Pole", 0.025, 1.1 * s, (x, y, 0.55 * s), material("Pole", rgba(0xFFFFFF), 0.4))
    bpy.ops.mesh.primitive_cone_add(vertices=16, radius1=0.62 * s, depth=0.22 * s, location=(x, y, 1.12 * s))
    o = bpy.context.active_object
    V.finish(o, "Umbrella", material(f"Umb_{col:x}", rgba(col), 0.5), None, smooth=False)
    o.data.materials.append(material("UmbWhite", rgba(0xFFFFFF), 0.5))
    side = [p for p in o.data.polygons if len(p.vertices) == 3]
    side.sort(key=lambda p: math.atan2(p.center.y, p.center.x))
    for i, p in enumerate(side):
        p.material_index = (i // 2) % 2
    V.ball("Knob", 0.04 * s, (x, y, 1.25 * s), material("Pole", rgba(0xFFFFFF), 0.4))


def pine(x, y, s=1.0):
    green = material("Pine", rgba(0x2E6B4E), 0.8)
    snow = material("Snow", rgba(0xFFFFFF), 0.6)
    cyl("PineTrunk", 0.06 * s, 0.3 * s, (x, y, 0.15 * s), material("PlankDark", rgba(0x5E3B1C), 0.8))
    for k, (r, z) in enumerate(((0.45, 0.5), (0.36, 0.85), (0.25, 1.15))):
        bpy.ops.mesh.primitive_cone_add(vertices=10, radius1=r * s, depth=0.5 * s, location=(x, y, z * s))
        V.finish(bpy.context.active_object, "Pine", green, None)
        bpy.ops.mesh.primitive_cone_add(vertices=10, radius1=r * 0.55 * s, depth=0.22 * s, location=(x, y, (z + 0.16) * s))
        V.finish(bpy.context.active_object, "PineSnow", snow, None)


def snowman(x, y):
    snow = material("Snow", rgba(0xFFFFFF), 0.6)
    for r, z in ((0.28, 0.25), (0.2, 0.66), (0.14, 0.96)):
        V.ball("Snowball", r, (x, y, z), snow)
    bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=0.035, depth=0.16, location=(x, y - 0.18, 0.97), rotation=(math.pi / 2, 0, 0))
    V.finish(bpy.context.active_object, "Carrot", material("Carrot", rgba(0xFF8C42), 0.5), None)
    box("Scarf", (0.3, 0.3, 0.06), (x, y, 0.83), material("Scarf", rgba(0xEF476F), 0.6), bevel=0.03)


def props(world, spots):
    """Decor outside the lot: the thing that makes each world read at a glance."""
    for i, (x, y) in enumerate(spots):
        if world == "beach":
            (palm if i % 2 == 0 else (lambda a, b: umbrella(a, b, (0xEF476F, 0x3A86FF, 0xFFB703)[i % 3])))(x, y)
        elif world == "snow":
            (pine if i != 1 else snowman)(x, y)
        else:
            V.planter(x, y)


def sandcastle(x, y, s):
    sand = material("Sand", rgba(0xE9C98A), 0.9)
    box("CastleBase", (0.62 * s, 0.62 * s, 0.22), (x, y, 0.21), sand, bevel=0.03)
    for dx in (-1, 1):
        for dy in (-1, 1):
            cyl("Tower", 0.11 * s, 0.38, (x + dx * 0.24 * s, y + dy * 0.24 * s, 0.4), sand, bevel=0.02)
            bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=0.13 * s, depth=0.16,
                                            location=(x + dx * 0.24 * s, y + dy * 0.24 * s, 0.67))
            V.finish(bpy.context.active_object, "TowerTop", sand, None)
    box("Flag", (0.14, 0.01, 0.09), (x + 0.07, y, 0.72), material("Flag", rgba(0xEF476F), 0.5), bevel=0)
    cyl("FlagPole", 0.01, 0.3, (x, y, 0.62), material("Pole", rgba(0xFFFFFF), 0.4))


def road(cx, cy, hw, hh, top, w):
    """Asphalt ring around the lot (hw/hh = half size of the kerb) joining a road under the trays at y=top.
    Trucks only ever drive here; decor stays outside it."""
    R = 0.7
    mat = material("Road", rgba(w.get("road", 0x37324B)), 0.85)
    y0 = cy - hh - R
    box("Road", (2 * (hw + R), top + R / 2 - y0, 0.02), (cx, (top + R / 2 + y0) / 2, 0.01), mat, bevel=0.15, seg=6)
    dash = material("Dash", rgba(w.get("dash", 0xFFD36E)), 0.5)
    xl, xr, yb = cx - hw - R / 2, cx + hw + R / 2, cy - hh - R / 2
    for (ax, ay), (bx, by) in (((xl, yb), (xl, top)), ((xl, top), (xr, top)), ((xr, top), (xr, yb)), ((xr, yb), (xl, yb))):
        n = int(math.hypot(bx - ax, by - ay) / 0.4)
        for k in range(1, n):
            t = k / n
            box("Dash", (0.18 if ay == by else 0.04, 0.04 if ay == by else 0.18, 0.004),
                (ax + (bx - ax) * t, ay + (by - ay) * t, 0.022), dash, bevel=0)
    if w.get("blocker") == "snowman":  # ploughed snow banks along the outside of the ring
        snow = material("Snow", rgba(0xFFFFFF), 0.6)
        for k in range(14):
            yy = y0 + k * (top - y0) / 13
            for sx in (-1, 1):
                V.ball("Bank", 0.22, (cx + sx * (hw + R + 0.12), yy, 0.05), snow, scale=(1, 1.6, 0.6))
    return xl, xr, yb


def route(pts, col=0xFFFFFF):
    """Glowing chevron trail along a polyline: where the tapped truck is driving."""
    m = material("Route", rgba(col), 0.3, emit=2.0)
    for (ax, ay), (bx, by) in zip(pts, pts[1:]):
        L = math.hypot(bx - ax, by - ay)
        ang = math.atan2(by - ay, bx - ax)
        n = max(1, int(L / 0.3))
        for k in range(n):
            t = (k + 0.5) / n
            x, y = ax + (bx - ax) * t, ay + (by - ay) * t
            for s in (-1, 1):  # two strokes make a > pointing along the path
                box("Chevron", (0.13, 0.035, 0.006), (x - math.cos(ang) * 0.04 - math.sin(ang) * s * 0.045,
                    y - math.sin(ang) * 0.04 + math.cos(ang) * s * 0.045, 0.03), m, bevel=0,
                    rot=(0, 0, ang - s * math.radians(40)))


def queue(points, n=5, look=None):
    rnd = random.Random(4)
    for k, (px, py, face) in enumerate(points[:n]):
        c = V.CAST4[k % len(V.CAST4)]
        if k == 1:
            p = V.person3(V.SKINS[1], V.HAIRS[2], 0xE8B84A, 0x15121F, style="beret", mood="happy", pose="hold",
                          outfit="jacket", acc=("shades", "watch"), vip=True, shoes=0x15121F, name="VIP")
            cyl("VipSpot", 0.38, 0.01, (px, py, 0.005), material("VipGlow", rgba(0xFFE58A), 0.3, emit=1.2))
        else:
            lk = look or {}
            p = V.person3(*c[:4], style=c[4], mood=c[5], pose=c[6],
                          outfit=lk.get("outfit", c[7]) if c[7] != "dress" else c[7], body=c[8],
                          acc=tuple(set(c[9]) | set(lk.get("acc", ()))), iris=c[10], shoes=c[11])
        p.location = (px, py, 0)
        p.rotation_euler = (math.radians(-8), 0, face + rnd.uniform(-0.2, 0.2))
        s = 0.95 if c[8] == "kid" and k != 1 else 1.15
        p.scale = (s, s, s)


def camera(cy, ortho):
    # 56 degrees down from the horizon, like the game camera.
    tilt = math.radians(34)
    d = 14
    A.camera((0, cy - d * math.sin(tilt), d * math.cos(tilt)), (tilt, 0, 0), ortho=ortho)


def layout(name, world="night", n=30):
    A.clear()
    w = WORLDS[world]
    stage(w)
    lv = level(n)
    piles = lv["sand"]["columns"]
    if name == "A":
        # A: compact kitchen strip on top, big lot, queue in one row underneath.
        c = 0.66
        ty = kitchen(4.1, piles, lv["bays"], w, parked=("red", "blue"))
        cy = ty - 0.95 - lv["gridHeight"] * c / 2
        lot(lv, 0, cy, c, w)
        qy = cy - lv["gridHeight"] * c / 2 - 1.35
        queue([(-2.2 + k * 1.05, qy, 0) for k in range(5)])
        for x in (-3.3, 3.3):
            V.lamp_post(x, cy - 1.0)
        camera(cy + 1.7, 11.2)
    elif name == "B":
        # B: queue walks up a sidewalk on the left to the counter; the lot takes the rest of the screen.
        c = 0.64
        ty = kitchen(4.2, piles, lv["bays"], w, parked=("red", "blue"))
        cx = 0.55
        cy = ty - 0.9 - lv["gridHeight"] * c / 2
        side = material("Sidewalk", rgba(w["kerb"]), 0.8)
        box("Sidewalk", (0.95, lv["gridHeight"] * c + 1.4, 0.05), (-3.0, cy + 0.2, 0.025), side, bevel=0.03)
        lot(lv, cx, cy, c, w)
        queue([(-3.0, ty - 0.2 - k * 1.05, -math.pi / 2 + 0.6) for k in range(5)])
        V.planter(-3.0, cy - lv["gridHeight"] * c / 2 - 0.2)
        camera(cy + 1.9, 10.6)
    else:
        # C: plaza lot inside a road ring; blocked cells hold the world's landmark; one truck shown driving out.
        lv = level(27)
        piles = lv["sand"]["columns"]
        c = 0.6
        ty = kitchen(4.1, piles, lv["bays"], w, parked=("green", "yellow"))
        gw, gh = lv["gridWidth"], lv["gridHeight"]
        hw, hh = gw * c / 2 + 0.33, gh * c / 2 + 0.33
        top = ty - 0.95
        cy = top - 0.35 - hh
        xl, xr, yb = road(0, cy, hw, hh, top, w)
        ice = ((2, 3), (2, 4), (2, 5), (6, 0), (6, 1)) if world == "snow" else ()
        at = lot(lv, 0, cy, c, w, shape="round", skip=(0,), ice=ice)
        b0, b1 = lv["blockers"]
        kind = w.get("blocker", "fountain")
        {"fountain": lambda p: fountain(*p, c * 1.3), "castle": lambda p: sandcastle(*p, c * 1.2),
         "snowman": lambda p: snowman(*p)}[kind](at(b0["x"], b0["y"]))
        if world == "beach":
            umbrella(*at(b1["x"], b1["y"]), 0xEF476F, 0.45)
        elif world == "snow":
            box("IceBlock", (c * 0.8, c * 0.8, c * 0.6), (*at(b1["x"], b1["y"]), c * 0.3 + 0.1),
                material("Ice", rgba(0xBFE6FF), 0.03), bevel=0.05)
        else:
            V.planter(*at(b1["x"], b1["y"]))
        # The first truck (0,0 facing W, length 2) is free: it drives out west, up the left road, along the
        # top road and into tray 3. Show it part way, with the rest of its route as chevrons.
        sx, sy = at(0.5, 0)
        tray3 = (2 - (lv["bays"] - 1) / 2) * 0.95
        tx = -1.0  # on the top road, heading east to the counter
        route([(sx - 0.3, sy), (xl, sy), (xl, top), (tx - 1.25, top)])
        route([(tx + 0.35, top), (tray3, top), (tray3, ty - 0.35)])
        t = V.truck4(lv["trucks"][0]["color"], 2)
        t.location = (tx, top, 0.03)
        t.rotation_euler = (0, 0, math.pi / 2)
        t.scale = (c * 0.86,) * 3
        props(world, [(-3.35, top + 0.9), (3.35, top + 0.9), (-3.4, yb - 0.75), (3.4, yb - 0.75)])
        qy = yb - 0.95
        queue([(-2.2 + k * 1.05, qy, 0) for k in range(5)], look=w.get("look"))
        if world == "snow":  # falling snow
            rnd = random.Random(7)
            flake = material("Flake", rgba(0xFFFFFF), 0.5, emit=0.4)
            for _ in range(90):
                V.ball("Flake", 0.035, (rnd.uniform(-4, 4), rnd.uniform(-7, 6), rnd.uniform(1.0, 5.0)), flake)
        if world == "beach":  # the sea along the bottom edge
            box("Sea", (12, 3, 0.02), (0, qy - 2.4, 0.005), material("Sea", rgba(0x4FC3D9), 0.1), bevel=0)
            box("Foam", (12, 0.12, 0.022), (0, qy - 0.95, 0.008), material("Foam", rgba(0xFFFFFF), 0.4), bevel=0.05)
        camera(cy + 1.45, 11.4)
    if w.get("lights"):
        V.string_lights(-3.6, 3.6, 3.0, 3.0, 0.4)
    out = os.path.join(A.RENDERS, f"concept_{name}_{world}.png")
    A.render(out, W, H)
    print("rendered", out)


def text3d(txt, loc, size, mat, rot=(0, 0, 0)):
    bpy.ops.object.text_add(location=loc, rotation=rot)
    o = bpy.context.active_object
    o.data.body = txt
    o.data.size = size
    o.data.extrude = 0.01
    o.data.align_x = "CENTER"
    o.data.align_y = "CENTER"
    o.data.materials.append(mat)
    return o


def beads(truck, cells, cap, filled):
    """Capacity beads round the roof plate: one per serving, gold when loaded, dark when empty."""
    py = {1: 0.27, 2: 0.66, 3: 1.16}[cells]
    r = (0.2 if cells == 1 else 0.28) + 0.07
    on = material("BeadOn", rgba(0xFFD23F), 0.3, emit=1.2)
    off = material("BeadOff", rgba(0xFFFFFF), 0.5)
    for k in range(cap):
        a = math.pi / 2 + (k - (cap - 1) / 2) * 0.62  # arc along the back of the plate
        b = V.ball("Bead", 0.085, (math.cos(a) * r, py + math.sin(a) * r, 0.93), on if k < filled else off)
        b.parent = truck


def counter(x, y, cols, more):
    """Conveyor pass: a dark belt between steel rails runs toward the trays. The next 4 servings ride on it single
    file; the front one waits on a glowing pickup plate at the belt end. The rest wait as covered cloches at the start."""
    steel = material("Steel", rgba(0x9AA3B2), 0.35, metal=0.6)
    belt = material("Belt", rgba(0x2B2F3A), 0.7)
    slat = material("BeltSlat", rgba(0x3A3F4E), 0.6)
    box("BeltBase", (0.7, 1.55, 0.2), (x, y + 0.45, 0.1), steel, bevel=0.03)
    box("Belt", (0.58, 1.5, 0.03), (x, y + 0.45, 0.215), belt, bevel=0.01)
    for k in range(10):
        box("Slat", (0.58, 0.015, 0.004), (x, y - 0.27 + k * 0.155, 0.232), slat, bevel=0)
    for sx in (-1, 1):
        box("Rail", (0.04, 1.6, 0.07), (x + sx * 0.33, y + 0.45, 0.25), steel, bevel=0.015)
    for sy in (y - 0.32, y + 1.22):
        cyl("Roller", 0.11, 0.66, (x, sy, 0.15), steel, rot=(0, math.pi / 2, 0), bevel=0.02)
    cyl("Pickup", 0.3, 0.03, (x, y - 0.5, 0.24), material("PickupPlate", rgba(0xF4EEE2), 0.4), bevel=0.01)
    cyl("PickupGlow", 0.34, 0.01, (x, y - 0.5, 0.225), material("NextGlow", rgba(0xFFE58A), 0.3, emit=2.0))
    for i, c in enumerate(cols[:4]):
        d = V.dish(c)
        d.location = (x, y - 0.5 + i * 0.4 if i else y - 0.5, 0.25 if i == 0 else 0.235)
        if i:
            d.location = (x, y - 0.05 + (i - 1) * 0.38, 0.235)
        s = 1.9 if i == 0 else 1.45
        d.scale = (s, s, s)
    if more:
        cloche = material("Cloche", rgba(0xD8DEE8), 0.25, metal=0.7)
        for k in range(min(3, more)):
            V.ball("Cloche", 0.11, (x - 0.12 + k * 0.12, y + 1.35, 0.3 + (k % 2) * 0.02), cloche, scale=(1, 1, 0.75))
        cyl("MoreTag", 0.15, 0.03, (x + 0.24, y + 1.45, 0.48), material("Tag", rgba(0xFFFFFF), 0.4), bevel=0.01,
            rot=(math.radians(50), 0, 0))
        text3d(f"+{more}", (x + 0.24, y + 1.43, 0.5), 0.14, material("Ink", rgba(0x2A1E3D), 0.4), rot=(math.radians(50), 0, 0))


def gate(x, y, color):
    """Barrier across the road: opens when every order of its colour has been served."""
    post = material("GatePost", rgba(0xF4EEE2), 0.5)
    stripe = material(f"Gate_{color}", rgba(0xEF476F), 0.4)
    white = material("GateWhite", rgba(0xFFFFFF), 0.4)
    cyl("Post", 0.06, 0.5, (x - 0.42, y, 0.25), post, bevel=0.02)
    for k in range(6):
        box("Arm", (0.15, 0.07, 0.07), (x - 0.35 + k * 0.15, y, 0.42), stripe if k % 2 == 0 else white, bevel=0.015)
    cyl("Sign", 0.16, 0.03, (x - 0.42, y, 0.62), white, rot=(math.pi / 2 - 0.6, 0, 0), bevel=0.01)
    d = V.dish(color)
    d.location = (x - 0.42, y - 0.03, 0.55)
    d.scale = (0.9, 0.9, 0.9)
    d.rotation_euler = (math.pi / 2 - 0.6, 0, 0)


def mystery(at, t, c):
    """Hidden truck: a grey tarp over the whole body with a '?'; its colour shows when a neighbour drives away."""
    L = t.get("length", 1)
    dx, dy = {"N": (0, -1), "S": (0, 1), "E": (1, 0), "W": (-1, 0)}[t["facing"]]
    pts = [at(t["x"] - dx * k, t["y"] - dy * k) for k in range(L)]
    mx, my = sum(p[0] for p in pts) / L, sum(p[1] for p in pts) / L
    horiz = dx != 0
    lng = L * c - 0.12
    box("Tarp", (lng if horiz else c * 0.78, c * 0.78 if horiz else lng, 0.42), (mx, my, 0.33),
        material("Tarp", rgba(0x77738C), 0.85), bevel=0.14, seg=5)
    for k in range(L):
        px, py = pts[k]
        V.ball("Wheel", 0.07, (px + (0 if horiz else c * 0.36), py + (c * 0.36 if horiz else 0), 0.15), material("Tyre", rgba(0x2B2F3A), 0.8))
    cyl("QDisc", 0.2, 0.02, (mx, my, 0.56), material("Tag", rgba(0xFFFFFF), 0.4), bevel=0.01)
    text3d("?", (mx, my - 0.01, 0.58), 0.3, material("Ink", rgba(0x2A1E3D), 0.4))


def gameplay_v2(world="night"):
    """D: compact counters, capacity beads, serving window of 3, a hidden truck and a gate on the road."""
    A.clear()
    w = WORLDS[world]
    stage(w)
    lv = level(27)
    piles = lv["sand"]["columns"]
    c = 0.6
    yk = 3.55
    n = len(piles)
    plank = material("Plank", rgba(0x8A5A2B), 0.75)
    box("Deck", (n * 1.05 + 1.0, 2.3, 0.08), (0, yk + 0.55, 0.04), plank, bevel=0.03)
    for i, cols in enumerate(piles):
        counter((i - (n - 1) / 2) * 1.05, yk, cols, max(0, len(cols) - 4))
    for k in (0, n - 1):
        chef = V.person3(V.SKINS[3], V.HAIRS[2], 0xFFFFFF, 0x3A3F4E, mood="happy", pose="hold", outfit="chef")
        chef.location = ((k - (n - 1) / 2) * 1.05 + (0.55 if k == 0 else -0.55), yk + 1.55, 0.08)
    # backdrop: one low row of shop fronts far behind, so the counters own the space
    for i, col in enumerate(("red", "green", "blue", "purple")):
        V.stall((i - 1.5) * 1.7, yk + 2.45, col, 0xFFE0A3)
    ty = yk - 1.25
    wood = material("TrayWood", rgba(0xB07A45), 0.6)
    rim = material("PlankDark", rgba(0x5E3B1C), 0.8)
    bays = lv["bays"]
    for i in range(bays):
        x = (i - (bays - 1) / 2) * 0.95
        box("Tray", (0.78, 1.1, 0.05), (x, ty, 0.025), wood, bevel=0.02)
        box("TrayRim", (0.78, 0.05, 0.08), (x, ty + 0.55, 0.05), rim, bevel=0.02)
        if i in (0, 1):
            col = ("yellow", "green")[i]
            t = V.truck4(col, 2)
            t.location = (x, ty + 0.25, 0.05)
            t.rotation_euler = (0, 0, math.pi)
            t.scale = (0.5,) * 3
            beads(t, 2, 3, 3 if i == 0 else 1)
    gw, gh = lv["gridWidth"], lv["gridHeight"]
    hw, hh = gw * c / 2 + 0.33, gh * c / 2 + 0.33
    top = ty - 0.95
    cy = top - 0.35 - hh
    xl, xr, yb = road(0, cy, hw, hh, top, w)
    hidden = 5
    at = lot(lv, 0, cy, c, w, shape="round", skip=(hidden,), caps=True)
    b0, b1 = lv["blockers"]
    {"fountain": lambda p: fountain(*p, c * 1.3), "castle": lambda p: sandcastle(*p, c * 1.2),
     "snowman": lambda p: snowman(*p)}[w.get("blocker", "fountain")](at(b0["x"], b0["y"]))
    V.planter(*at(b1["x"], b1["y"]))
    mystery(at, lv["trucks"][hidden], c)
    gate(xl, cy + 0.4, "red")  # arm spans the left road
    props(world, [(-3.35, top + 0.9), (3.35, top + 0.9), (-3.4, yb - 0.75), (3.4, yb - 0.75)])
    # serving window: a pickup counter; only the 3 people at it can be served, the line waits behind
    qy = yb - 1.0
    box("Pickup", (3.4, 0.28, 0.32), (0, qy + 0.32, 0.16), material("PickupWood", rgba(0xC98A4B), 0.6), bevel=0.05)
    box("PickupTop", (3.5, 0.34, 0.04), (0, qy + 0.32, 0.34), material("CounterTop", rgba(0xF4EEE2), 0.5), bevel=0.02)
    for k in range(3):
        cyl("WindowSpot", 0.36, 0.01, (-1.1 + k * 1.1, qy, 0.005), material("VipGlow", rgba(0xFFE58A), 0.3, emit=0.9))
    queue([(-1.1 + k * 1.1, qy, 0) for k in range(3)] + [(1.75 + k * 0.55, qy - 0.55 - k * 0.15, 0.3) for k in range(3)],
          n=6, look=w.get("look"))
    if w.get("lights"):
        V.string_lights(-3.6, 3.6, yk + 1.5, 2.6, 0.4)
    camera(cy + 1.25, 11.6)
    out = os.path.join(A.RENDERS, f"concept_D_{world}.png")
    A.render(out, W, H)
    print("rendered", out)



def unity_world():
    """World props, stall roofs and per-world outfits for Unity (Resources/Models)."""
    def one(build, name, legs=False):
        A.clear()
        r = V.empty(name)
        build()
        for o in bpy.data.objects:
            if o is not r and o.parent is None and o.type in ("MESH", "CURVE", "EMPTY"):
                o.parent = r
        V.export_fbx(r, name, legs)
    one(lambda: palm(0, 0), "palm")
    one(lambda: pine(0, 0), "pine")
    one(lambda: snowman(0, 0), "snowman")
    one(lambda: sandcastle(0, 0, 1.0), "sandcastle")
    one(lambda: fountain(0, 0, 1.0), "fountain")
    for n, col in (("red", 0xEF476F), ("blue", 0x3A86FF), ("yellow", 0xFFB703)):
        one(lambda: umbrella(0, 0, col), f"umbrella_{n}")
    one(lambda: box("IceBlock", (0.8, 0.8, 0.6), (0, 0, 0.3), material("Ice", rgba(0xBFE6FF), 0.03), bevel=0.05), "ice_block")

    def thatch():  # sits on a stall: same origin as stall(0, 0)
        straw = material("Straw", rgba(0xD9B56A), 0.9)
        box("Thatch", (1.35, 0.9, 0.12), (0, -0.05, 1.3), straw, bevel=0.05, rot=(math.radians(-18), 0, 0))
        for k in range(7):
            box("Fringe", (0.16, 0.05, 0.16), (-0.6 + k * 0.2, -0.47, 1.17), straw, bevel=0.03)

    def snow_roof():
        box("SnowRoof", (1.3, 0.8, 0.14), (0, -0.02, 1.32), material("Snow", rgba(0xFFFFFF), 0.6),
            bevel=0.07, rot=(math.radians(-18), 0, 0))
        for k in range(5):
            bpy.ops.mesh.primitive_cone_add(vertices=6, radius1=0.035, depth=0.14, location=(-0.5 + k * 0.25, -0.41, 1.1),
                                            rotation=(math.pi, 0, 0))
            V.finish(bpy.context.active_object, "Icicle", material("Ice", rgba(0xBFE6FF), 0.03), None)
    one(thatch, "roof_thatch")
    one(snow_roof, "roof_snow")
    for world in ("beach", "snow"):
        lk = WORLDS[world]["look"]
        for i, c in enumerate(V.CAST4):
            one(lambda: V.person3(*c[:4], style=c[4], mood="happy", pose="idle",
                                  outfit=lk["outfit"] if c[7] != "dress" else c[7], body=c[8],
                                  acc=tuple(set(c[9]) | set(lk["acc"])), iris=c[10], shoes=c[11]),
                f"person_{i}_{world}", True)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["A"]
    if "unity" in args:
        V.unity_models()
        unity_world()
        args = [a for a in args if a != "unity"]
    if "props" in args:
        unity_world()
        args = [a for a in args if a != "props"]
    for a in args:
        if a.startswith("D"):
            gameplay_v2(a.split(":")[1] if ":" in a else "night")
            continue
        if a.startswith("world:"):
            _, wname, *lay = a.split(":")
            layout(lay[0] if lay else "A", wname)
        else:
            layout(a)
