"""Export the redesigned world (canvas WorldNew2) to Unity: per-world vehicles, kitchen buildings, pickup booth, cocoa table.
Run from the repo root: Blender -b -P art/blender/world_v2.py -- [props] [vehicles]
Built facing -Y like the stalls; Unity turns them 180 so Blender (x, y, z) reads as Unity local (x, z, y)."""
import math, os, runpy, sys, bpy
g = runpy.run_path(os.path.join(os.getcwd(), "art", "blender", "snackjam_v2.py"), run_name="sj")
V = runpy.run_path(os.path.join(os.path.dirname(__file__), "vehicles.py")); V["install"](g)
A, box, cyl, ball, material, rgba, dish, empty, export_fbx, COLORS = (g[k] for k in ("A", "box", "cyl", "ball", "material", "rgba", "dish", "empty", "export_fbx", "COLORS"))
OUT = g["UNITY_MODELS"]; prism = g["prism"]
only = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []

def gather(name, build):
    A.clear(); r = empty(name); build()
    for o in list(bpy.data.objects):
        if o is not r and o.parent is None and o.type in ("MESH", "CURVE", "EMPTY", "FONT"):
            o.parent = r
    return r
def text(body, loc, size, mat):
    bpy.ops.object.text_add(location=loc, rotation=(math.pi / 2, 0, 0)); t = bpy.context.active_object
    t.data.body = body; t.data.align_x = "CENTER"; t.data.align_y = "CENTER"; t.data.size = size; t.data.extrude = 0.01
    t.data.materials.append(mat); bpy.ops.object.convert(target="MESH"); return t
cream, ink = material("Cream", rgba(0xFFF6E6), 0.5), material("Ink", rgba(0x2A1E3D), 0.4)
wood = lambda: material("Wood", rgba(0x8C5A3C), 0.6)
snow = lambda: material("SnowPile", rgba(0xFFFFFF), 0.7)
ROOF = {"snow": 0xEF476F, "beach": 0x2BB3A8, "park": 0x3F8F4A, "night": 0x5B3F8C, "canyon": 0xC0623A, "blossom": 0xE86A92, "harbour": 0x2F6690, "harvest": 0xB8432F}

def kitchen(world):
    def b():
        cr = material("Cream", rgba(0xFFF6E6), 0.5); k = material("Ink", rgba(0x2A1E3D), 0.4)
        box("Kitchen", (5.6, 1.2, 1.45), (0, 0.6, 0.72), cr, bevel=0.08)
        box("Base", (5.7, 1.3, 0.18), (0, 0.6, 0.09), k, bevel=0.04)
        box("Roof", (5.9, 1.45, 0.12), (0, 0.6, 1.5), material(f"Roof_{world}", rgba(ROOF[world]), 0.4), bevel=0.06)
        if world == "snow":
            box("RoofSnow", (5.8, 1.35, 0.08), (0, 0.6, 1.59), snow(), bevel=0.05)
        box("SignBoard", (1.7, 0.1, 0.34), (0, 0.1, 1.82), k, bevel=0.06)
        text("KITCHEN", (0, 0.04, 1.82), 0.22, material("SignText", rgba(0xFFC93C), 0.3))
        cyl("Chimney", 0.12, 0.45, (2.2, 0.9, 1.8), material("Brick", rgba(0xB5543B), 0.7))
        cw = material("CrateWood", rgba(0xC08A55), 0.7)
        for (bx, by, bz) in ((-2.98, -0.25, 0.13), (-2.7, -0.3, 0.13), (-2.84, -0.27, 0.39)):
            box("Crate", (0.26, 0.26, 0.26), (bx, by, bz), cw, bevel=0.02)
        box("MenuBoard", (0.5, 0.05, 0.62), (2.98, -0.35, 0.42), k, bevel=0.03, rot=(math.radians(-12), 0, 0))
        for i in range(3):
            box("MenuLine", (0.32, 0.01, 0.03), (2.98, -0.39 - i * 0.003, 0.58 - i * 0.12), material("Chalk", rgba(0xFFF3DF), 0.6), rot=(math.radians(-12), 0, 0))
    export_fbx(gather("Kitchen", b), f"kitchen_{world}")

def booth(snowy):
    def b():
        box("Booth", (0.9, 0.9, 1.15), (0, 0, 0.58), material("Cream", rgba(0xFFF6E6), 0.5), bevel=0.06)
        box("BoothRoof", (1.1, 1.1, 0.1), (0, 0, 1.2), material("RoofRed", rgba(0xEF476F), 0.4), bevel=0.04)
        if snowy:
            ball("RoofSnow", 0.5, (0, 0, 1.27), snow(), scale=(1.05, 1.05, 0.22))
        box("BoothWindow", (0.06, 0.55, 0.4), (0.45, 0, 0.78), material("Sign_HatchWarm", rgba(0x6B4A33), 0.6), bevel=0.03)
        box("BoothLedge", (0.24, 0.65, 0.05), (0.55, 0, 0.56), wood(), bevel=0.02)
        box("BoothSign", (0.85, 0.06, 0.26), (0, -0.46, 1.42), material("Ink", rgba(0x2A1E3D), 0.4), bevel=0.05)
        text("PICKUP", (0, -0.5, 1.41), 0.15, material("SignText", rgba(0xFFC93C), 0.3))
    export_fbx(gather("Booth", b), "booth_snow" if snowy else "booth")

def table():
    def b():
        cyl("Table", 0.36, 0.05, (0, 0, 0.6), wood(), bevel=0.02); cyl("TableLeg", 0.04, 0.58, (0, 0, 0.3), material("Ink", rgba(0x2A1E3D), 0.4))
        cyl("TableFoot", 0.18, 0.03, (0, 0, 0.015), material("Ink", rgba(0x2A1E3D), 0.4))
        for dx, c in ((-0.13, 0x3A86FF), (0.13, 0xFFC93C)):
            cyl("Mug", 0.055, 0.11, (dx, -0.05, 0.68), material(f"Mug_{c:x}", rgba(c), 0.4), bevel=0.01)
    export_fbx(gather("Table", b), "cocoa_table")

if not only or "props" in only:
    for w in ("snow", "beach", "park", "night"): kitchen(w)
    booth(True); booth(False); table()
if "canyon" in only:   # Red Canyon: its kitchen, a saguaro and a banded red rock for the corners and blocked cells
    kitchen("canyon")
    def cactus():
        g_ = material("Cactus", rgba(0x4FA05A), 0.7)
        cyl("Cactus", 0.16, 1.1, (0, 0, 0.55), g_); ball("Cactus", 0.16, (0, 0, 1.1), g_)
        for side, h in ((-1, 0.5), (1, 0.68)):
            o = cyl("Cactus", 0.09, 0.26, (side * 0.13, 0, h), g_); o.rotation_euler = (0, math.pi / 2, 0)
            cyl("Cactus", 0.09, 0.32, (side * 0.26, 0, h + 0.16), g_); ball("Cactus", 0.09, (side * 0.26, 0, h + 0.32), g_)
    export_fbx(gather("Cactus", cactus), "cactus")
    def rock():
        for k, (w, d, c) in enumerate(((0.9, 0.8, 0xC0623A), (0.78, 0.7, 0xD9804A), (0.64, 0.58, 0xB4532F))):
            box("Mesa", (w, d, 0.24), (0, 0, 0.12 + 0.24 * k), material(f"Mesa{k}", rgba(c), 0.9), bevel=0.05)
    export_fbx(gather("Rock", rock), "rock_red")
    # Padlock and key for locked trucks. "Tint" parts are white here; Unity colours them per lock pair.
    def padlock():
        tint, steel, ink = material("Tint", rgba(0xFFFFFF), 0.35), material("Chrome", rgba(0xC9CED8), 0.25, metal=0.8), material("Ink", rgba(0x2A1E3D), 0.4)
        bpy.ops.mesh.primitive_torus_add(major_radius=0.17, minor_radius=0.05, location=(0, 0, 0.42), rotation=(math.pi / 2, 0, 0))
        sh = bpy.context.active_object; sh.name = "Lock"; sh.data.materials.append(steel)
        for sx in (-1, 1): cyl("Lock", 0.05, 0.16, (sx * 0.17, 0, 0.36), steel)
        box("Lock", (0.56, 0.22, 0.44), (0, 0, 0.12), tint, bevel=0.1, seg=4)
        box("Lock", (0.6, 0.24, 0.06), (0, 0, 0.3), steel, bevel=0.025)
        cyl("Lock", 0.07, 0.03, (0, -0.11, 0.15), ink, rot=(math.pi / 2, 0, 0))
        box("Lock", (0.05, 0.03, 0.12), (0, -0.115, 0.07), ink)
    export_fbx(gather("Lock", padlock), "padlock")
    def key():
        tint, ink = material("Tint", rgba(0xFFFFFF), 0.35), material("Ink", rgba(0x2A1E3D), 0.4)
        bpy.ops.mesh.primitive_torus_add(major_radius=0.17, minor_radius=0.065, location=(-0.24, 0, 0), rotation=(math.pi / 2, 0, 0))
        b = bpy.context.active_object; b.name = "Key"; b.data.materials.append(tint)
        cyl("Key", 0.045, 0.5, (0.12, 0, 0), tint, rot=(0, math.pi / 2, 0))
        for x, h in ((0.24, 0.13), (0.33, 0.09)): box("Key", (0.06, 0.07, h), (x, 0, -h / 2), tint, bevel=0.015)
        ball("Key", 0.05, (0.38, 0, 0), tint)
    export_fbx(gather("Key", key), "lockkey")
if "blossom" in only:   # Blossom garden: kitchen, cherry tree, stone lantern, and the ribbon bow for tied trucks
    kitchen("blossom")
    def cherry():
        cyl("Trunk", 0.07, 0.6, (0, 0, 0.3), material("Trunk", rgba(0x6B4426), 0.8))
        for (x, y, z, r) in ((0, 0, 0.85, 0.36), (0.2, -0.08, 1.05, 0.26), (-0.18, 0.1, 1.0, 0.24)):
            ball("Crown", r, (x, y, z), material("CrownPink", rgba(0xF7A8C8), 0.7), segs=16)
    export_fbx(gather("Cherry", cherry), "cherry")
    def lantern():
        st = material("Stone", rgba(0xC9C3B8), 0.8)
        cyl("Lantern", 0.18, 0.08, (0, 0, 0.04), st, verts=8); cyl("Lantern", 0.08, 0.4, (0, 0, 0.28), st, verts=8)
        box("Lantern", (0.3, 0.3, 0.2), (0, 0, 0.58), material("LanternGlow", rgba(0xFFE3A3), 0.4, emit=1.2), bevel=0.02)
        bpy.ops.mesh.primitive_cone_add(vertices=4, radius1=0.3, depth=0.18, location=(0, 0, 0.77), rotation=(0, 0, math.pi / 4))
        bpy.context.active_object.data.materials.append(st)
    export_fbx(gather("StoneLantern", lantern), "stone_lantern")
    def bow():
        tint = material("Tint", rgba(0xFFFFFF), 0.4)
        for sx in (-1, 1):
            bpy.ops.mesh.primitive_torus_add(major_radius=0.13, minor_radius=0.05, location=(sx * 0.14, 0, 0.1), rotation=(math.pi / 2, 0, sx * 0.3))
            o = bpy.context.active_object; o.name = "Bow"; o.scale = (1, 1, 0.75); o.data.materials.append(tint)
            box("Bow", (0.07, 0.04, 0.24), (sx * 0.07, 0, -0.08), tint, bevel=0.015, rot=(0, sx * 0.4, 0))
        ball("Bow", 0.07, (0, 0, 0.1), tint, segs=12)
    export_fbx(gather("Bow", bow), "bow")
if "harbour" in only:   # Harbour: kitchen, crates, bollard, and the ferry
    kitchen("harbour")
    def crates():
        cw, band = material("Crate", rgba(0xB0814A), 0.8), material("CrateBand", rgba(0x5E3B1C), 0.7)
        for (x, y, z) in ((-0.17, 0, 0.17), (0.17, 0.02, 0.17), (0, 0, 0.5)):
            box("Crate", (0.32, 0.32, 0.32), (x, y, z), cw, bevel=0.02); box("Crate", (0.33, 0.33, 0.04), (x, y, z), band)
    export_fbx(gather("Crates", crates), "crates")
    def bollard():
        steel, rope = material("Bollard", rgba(0x2E3442), 0.5), material("Rope", rgba(0xE9D6A8), 0.8)
        cyl("Bollard", 0.16, 0.36, (0, 0, 0.18), steel, verts=16); ball("Bollard", 0.19, (0, 0, 0.38), steel, scale=(1, 1, 0.45), segs=16)
        bpy.ops.mesh.primitive_torus_add(major_radius=0.18, minor_radius=0.04, location=(0, 0, 0.22)); bpy.context.active_object.data.materials.append(rope)
        buoy = material("LifeRing", rgba(0xFF6B4A), 0.5)
        bpy.ops.mesh.primitive_torus_add(major_radius=0.2, minor_radius=0.06, location=(0.32, 0, 0.06)); bpy.context.active_object.data.materials.append(buoy)
    export_fbx(gather("Bollard", bollard), "bollard")
    def ferry():
        # Flat car ferry, bow to -Y: red hull, cream deck with two parking spots, wheelhouse at the stern, a funnel.
        hull, deck, cab, fun = material("FerryHull", rgba(0xE8453C), 0.5), material("FerryDeck", rgba(0xFFF6E6), 0.6), material("BoatCab", rgba(0xFFFFFF), 0.5), material("Funnel", rgba(0xFFB703), 0.5)
        box("Hull", (1.15, 2.5, 0.3), (0, 0, 0.12), hull, bevel=0.12, seg=4)
        box("Deck", (1.0, 2.2, 0.04), (0, -0.05, 0.28), deck, bevel=0.02)
        for y in (-0.7, 0.15):
            for sx in (-1, 1): box("Spot", (0.04, 0.7, 0.01), (sx * 0.4, y, 0.305), material("SpotLine", rgba(0x2F6690), 0.5))
        box("Wheelhouse", (0.8, 0.4, 0.34), (0, 1.0, 0.47), cab, bevel=0.05)
        box("Windows", (0.7, 0.42, 0.1), (0, 1.0, 0.54), material("Glass", rgba(0x1D2A44), 0.1, metal=0.2), bevel=0.02)
        cyl("Funnel", 0.09, 0.3, (0.25, 1.1, 0.78), fun, verts=12)
        for sx in (-1, 1): box("Rail", (0.03, 2.0, 0.03), (sx * 0.53, -0.1, 0.42), material("Chrome", rgba(0xC9CED8), 0.25, metal=0.8))
    export_fbx(gather("Ferry", ferry), "ferry")
if "harvest" in only:   # Harvest farm: kitchen, hay bale, pumpkin pile, and the tractor
    kitchen("harvest")
    def bale():
        hay = material("Hay", rgba(0xE9C46A), 0.9); tie = material("Twine", rgba(0xA0702A), 0.8)
        box("Bale", (0.6, 0.4, 0.36), (0, 0, 0.18), hay, bevel=0.05)
        for x in (-0.16, 0.16): box("Twine", (0.03, 0.41, 0.37), (x, 0, 0.18), tie)
    export_fbx(gather("Bale", bale), "hay_bale")
    def pumpkins():
        p_, st = material("Pumpkin", rgba(0xF08A24), 0.6), material("Stem", rgba(0x4C7A3A), 0.7)
        for (x, y, r) in ((-0.15, 0, 0.17), (0.17, 0.05, 0.14), (0, -0.2, 0.12)):
            ball("Pumpkin", r, (x, y, r * 0.8), p_, scale=(1, 1, 0.8), segs=14); cyl("Stem", 0.02, 0.07, (x, y, r * 1.6), st, verts=6)
    export_fbx(gather("Pumpkins", pumpkins), "pumpkins")
    def tractor():
        # One cell, front to -Y: green body, big rear wheels, small front ones, exhaust, yellow seat and a hint of the
        # way it rolls: a white arrow on the hood (the same chevron as the trucks).
        green, yel, tyre, ch = material("TractorGreen", rgba(0x3FAE5A), 0.45), material("TractorYellow", rgba(0xFFC93C), 0.45), material("Tyre", rgba(0x1B1D24), 0.85), material("Chrome", rgba(0xC9CED8), 0.25, metal=0.8)
        for sx in (-1, 1):
            cyl("Tyre", 0.26, 0.16, (sx * 0.36, 0.2, 0.26), tyre, rot=(0, math.pi / 2, 0), bevel=0.05); cyl("Hub", 0.12, 0.17, (sx * 0.36, 0.2, 0.26), yel, rot=(0, math.pi / 2, 0))
            cyl("Tyre", 0.13, 0.1, (sx * 0.28, -0.3, 0.13), tyre, rot=(0, math.pi / 2, 0), bevel=0.03); cyl("Hub", 0.06, 0.105, (sx * 0.28, -0.3, 0.13), yel, rot=(0, math.pi / 2, 0))
        box("Hood", (0.36, 0.5, 0.26), (0, -0.2, 0.34), green, bevel=0.08, seg=4)
        box("Body", (0.5, 0.4, 0.2), (0, 0.18, 0.4), green, bevel=0.06)
        box("Seat", (0.24, 0.16, 0.16), (0, 0.24, 0.58), yel, bevel=0.05)
        box("Wheel", (0.2, 0.03, 0.03), (0, 0.06, 0.66), material("Ink", rgba(0x2A1E3D), 0.4))
        cyl("Exhaust", 0.03, 0.34, (0.12, -0.32, 0.6), ch, verts=10)
        prism("Chevron", [(0.0, -0.44), (-0.12, -0.34), (-0.06, -0.34), (0.0, -0.39), (0.06, -0.34), (0.12, -0.34)][::-1], 0.47, 0.48, material("Arrow", rgba(0xFFFFFF), 0.4), None, bevel=0.003)
    export_fbx(gather("Tractor", tractor), "tractor")
if not only or "vehicles" in only or "jeep" in only or "newvehicles" in only:
    for kind, fn in (("snowcat", V["snowcat"]), ("surfvan", V["surfvan"]), ("tuktuk", V["tuktuk"]), ("jeep", V["jeep"]),
                     ("kei", V["kei"]), ("portvan", V["portvan"]), ("farmtruck", V["farmtruck"])):
        if kind not in only and "vehicles" not in only and only and not ("newvehicles" in only and kind in ("kei", "portvan", "farmtruck")): continue  # `-- jeep` exports only jeeps
        for cells, suf in ((1, ""), (2, "_long"), (3, "_xl")):  # one white model each; Unity tints it per colour
            g["export_white"](lambda c, fn=fn, cells=cells: fn(c, cells), f"{kind}{suf}")
