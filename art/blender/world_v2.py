"""Export the redesigned world (canvas WorldNew2) to Unity: per-world vehicles, kitchen buildings, pickup booth, cocoa table.
Run from the repo root: Blender -b -P art/blender/world_v2.py -- [props] [vehicles]
Built facing -Y like the stalls; Unity turns them 180 so Blender (x, y, z) reads as Unity local (x, z, y)."""
import math, os, runpy, sys, bpy
g = runpy.run_path(os.path.join(os.getcwd(), "art", "blender", "snackjam_v2.py"), run_name="sj")
V = runpy.run_path(os.path.join(os.path.dirname(__file__), "vehicles.py")); V["install"](g)
A, box, cyl, ball, material, rgba, dish, empty, export_fbx, COLORS = (g[k] for k in ("A", "box", "cyl", "ball", "material", "rgba", "dish", "empty", "export_fbx", "COLORS"))
OUT = g["UNITY_MODELS"]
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
ROOF = {"snow": 0xEF476F, "beach": 0x2BB3A8, "park": 0x3F8F4A, "night": 0x5B3F8C, "canyon": 0xC0623A}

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
    for w in ROOF: kitchen(w)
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
if not only or "vehicles" in only or "jeep" in only:
    for kind, fn in (("snowcat", V["snowcat"]), ("surfvan", V["surfvan"]), ("tuktuk", V["tuktuk"]), ("jeep", V["jeep"])):
        if kind not in only and "vehicles" not in only and only: continue  # e.g. `-- jeep` exports only jeeps
        for c in COLORS:
            for cells, suf in ((1, ""), (2, "_long"), (3, "_xl")):
                A.clear(); export_fbx(fn(c, cells), f"{kind}_{c}{suf}")
