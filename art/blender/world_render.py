"""Design render for the game world (canvas WorldNew2), level 21. Run from the repo root:
Blender -b -P art/blender/world_render.py -- <out dir>. Unity matches it: PlayLevelTests.DesignMatch, unity/dm.sh.
Gameplay world redesign, level 21, laid out with BoardView.cs numbers (cell 0.85, trays z 5.9, stands z 8.0, crowd z -6)."""
import json, math, os, random, runpy, sys, bpy
OUT = sys.argv[sys.argv.index("--") + 1]
ROOT = os.getcwd()
g = runpy.run_path(os.path.join(ROOT, "art", "blender", "snackjam_v2.py"), run_name="sj")
A, ball, material, rgba, cyl, box, person3, truck4, dish, empty, lamp_post, SKINS, HAIRS, COLORS = (g[k] for k in (
    "A", "ball", "material", "rgba", "cyl", "box", "person3", "truck4", "dish", "empty", "lamp_post", "SKINS", "HAIRS", "COLORS"))
V = runpy.run_path(os.path.join(os.path.dirname(__file__), "vehicles.py")); V["install"](g); VEH = V["snowcat"]
L = json.load(open(os.path.join(ROOT, "prototype", "snack-jam", "src", "levels", "level-21.json")))
GW, GH, S = L["gridWidth"], L["gridHeight"], 0.85
cell = lambda x, y: ((x - (GW - 1) / 2) * S, ((GH - 1) / 2 - y) * S)
LOT_T = GH * S / 2; TRAY_Y = LOT_T + 2.5; STAND_Y = TRAY_Y + 2.1; CROWD_Y = -LOT_T - 0.6 - 2.0
RX, RY = GW * S / 2 + 0.6, LOT_T + 0.6

def cone(name, r1, r2, d, loc, mat, verts=24, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r1, radius2=r2, depth=d, location=loc, rotation=rot)
    o = bpy.context.active_object; o.name = name; o.data.materials.append(mat); bpy.ops.object.shade_smooth(); return o
def text(body, loc, size, mat, rot=(math.pi / 2, 0, 0), extrude=0.01):
    bpy.ops.object.text_add(location=loc, rotation=rot); t = bpy.context.active_object
    t.data.body = body; t.data.align_x = "CENTER"; t.data.align_y = "CENTER"; t.data.size = size; t.data.extrude = extrude
    t.data.materials.append(mat); return t
def pine(x, y, s=1.0):
    green = material("Pine", rgba(0x2F7A4A), 0.8); snow = material("PineSnow", rgba(0xFFFFFF), 0.7)
    cyl("Trunk", 0.06 * s, 0.25 * s, (x, y, 0.12 * s), material("Trunk", rgba(0x6B4426), 0.8))
    for k, (r, z) in enumerate(((0.42, 0.45), (0.32, 0.8), (0.2, 1.1))):
        cone("Pine", r * s, 0, 0.5 * s, (x, y, z * s), green if k < 2 else snow)

A.clear(); A.stage(bg=0xDDEFF6); sc = bpy.context.scene
sc.cycles.samples = 32; sc.view_settings.exposure = -0.5
white, ink = material("PaintWhite", rgba(0xFFFFFF), 0.5), material("Ink", rgba(0x2A1E3D), 0.4)
yellow = material("PaintYellow", rgba(0xFFC93C), 0.5)
A.ground((60, 60), 0xE6ECF4)

# ---------- LOT: asphalt with painted corner marks per cell, ring road with a centre line
box("Ring", (2 * RX + 0.6, 2 * RY + 0.6, 0.03), (0, 0, 0.015), material("RingRoad", rgba(0x7E8296), 0.9), bevel=0.15)
box("Lot", (GW * S + 0.06, GH * S + 0.06, 0.04), (0, 0, 0.03), material("Asphalt", rgba(0x5C6072), 0.85), bevel=0.04)
for i in range(GW + 1):
    for j in range(GH + 1):
        x, y = -GW * S / 2 + i * S, LOT_T - j * S
        box("MarkH", (0.2, 0.03, 0.006), (x, y, 0.053), material("PaintSoft", rgba(0xC9CED8), 0.5))
        box("MarkV", (0.03, 0.2, 0.006), (x, y, 0.053), material("PaintSoft", rgba(0xC9CED8), 0.5))
for k in range(-6, 7):
    box("Dash", (0.28, 0.05, 0.006), (k * 0.6, RY, 0.035), yellow); box("Dash", (0.28, 0.05, 0.006), (k * 0.6, -RY, 0.035), yellow)
for k in range(-7, 8):
    box("Dash", (0.05, 0.28, 0.006), (RX, k * 0.6, 0.035), yellow); box("Dash", (0.05, 0.28, 0.006), (-RX, k * 0.6, 0.035), yellow)

# trucks: front cell at (x, y), body trails behind; truck4 faces -Y with its origin on the front cell
ROT = {"N": 180, "S": 0, "E": 90, "W": -90}
snowmat = material("SnowPile", rgba(0xFFFFFF), 0.7)
def lump(x, y, z, r, sz=0.55):
    ball("Snow", r, (x, y, z), snowmat, scale=(1, 1, sz), segs=20)
rnd = random.Random(21)
signwood = material("SignWood", rgba(0x8C5A3C), 0.6)
for t in L["trucks"]:
    n = t.get("length", 1); o = VEH(t["color"], n); cx, cy = cell(t["x"], t["y"])
    a = math.radians(ROT[t["facing"]]); o.location = (cx, cy, 0.05); o.rotation_euler = (0, 0, a); o.scale = (S, S, S)
    if not t.get("frozen"):
        continue
    W = lambda lx, ly: (cx + (lx * math.cos(a) - ly * math.sin(a)) * S, cy + (lx * math.sin(a) + ly * math.cos(a)) * S)
    back = 0.45 + (n - 1)
    u = -0.45
    while u <= back + 0.01:                       # lumpy cap on the roof
        for lx in (-0.2, 0.05, 0.25):
            x, y = W(lx + rnd.uniform(-0.05, 0.05), u); lump(x, y, 0.8 * S + rnd.uniform(0.0, 0.06), rnd.uniform(0.14, 0.22) , 0.5)
        u += 0.2
    u = -0.5
    while u <= back + 0.05:                       # drifts banked against both sides, burying the tracks
        for side in (-1, 1):
            x, y = W(side * (0.47 + rnd.uniform(0, 0.06)), u); lump(x, y, 0.06, rnd.uniform(0.2, 0.3), 0.75)
        u += 0.22
    for ly in (-0.62, back + 0.15):               # and over the nose and tail
        for lx in (-0.25, 0.0, 0.25):
            x, y = W(lx, ly); lump(x, y, 0.05, rnd.uniform(0.2, 0.28), 0.7)
    u = -0.3
    while u <= back - 0.1:                         # icicles under the roof edge
        for side in (-1, 1):
            x, y = W(side * 0.43, u); cone("Icicle", 0.03, 0, rnd.uniform(0.1, 0.18), (x, y, 0.62 * S), material("Ice", rgba(0xD8ECFA), 0.15), verts=8, rot=(math.pi, 0, 0))
        u += 0.18
    mx, my = W(0, (back - 0.45) / 2)               # a wooden sign stuck in the snow: trucks to wait for
    cyl("SignStake", 0.025, 0.42, (mx, my, 0.95), signwood)
    cyl("SignDisc", 0.2, 0.05, (mx, my - 0.02, 1.25), signwood, rot=(math.pi / 2, 0, 0), bevel=0.015)
    cyl("SignFace", 0.165, 0.02, (mx, my - 0.05, 1.25), material("BadgeInk", rgba(0x2A1E3D), 0.4), rot=(math.pi / 2, 0, 0))
    text(str(t["frozen"]), (mx, my - 0.065, 1.24), 0.24, white)
    lump(mx, my, 1.02, 0.12, 0.5)

# ---------- LOADING BAYS (were orange planks): concrete apron, painted bays, wheel stops, a chained-off extra bay
BAYS = os.environ.get("BAYS", "lines")       # design variants for the loading bays: lines (today) | A | B | C
box("Apron", (5.8, 1.9, 0.04), (0, TRAY_Y, 0.02), material("Concrete", rgba(0xD5D9E1), 0.8), bevel=0.08)
rubber = material("Rubber", rgba(0x2B2F3A), 0.7)
def lock_tag(x, y, z):                       # padlock + "+1": the extra bay you can open
    box("LockBody", (0.2, 0.06, 0.16), (x, y, z), material("Gold", rgba(0xFFC93C), 0.3, metal=0.4), bevel=0.03)
    bpy.ops.mesh.primitive_torus_add(major_radius=0.06, minor_radius=0.016, location=(x, y, z + 0.1), rotation=(math.pi / 2, 0, 0))
    bpy.context.active_object.data.materials.append(material("Steel", rgba(0x9AA3B5), 0.3, metal=0.8))
    text("+1", (x, y - 0.035, z - 0.01), 0.12, ink)
def rope_off(x, y):
    for sx in (-1, 1):
        cyl("Bollard", 0.06, 0.45, (x + sx * 0.42, y, 0.26), material("BollardY", rgba(0xFFC93C), 0.4), bevel=0.02)
    cyl("Chain", 0.015, 0.84, (x, y, 0.38), material("ChainRed", rgba(0xEF476F), 0.4), rot=(0, math.pi / 2, 0))
for i in range(5):
    x = (i - 2) * 1.05; extra = i == 4; busy = i == 1   # bay 2 has a truck heading in: it shows its ready state
    if BAYS == "lines":
        for sx in (-1, 1):
            box("BayLine", (0.05, 1.35, 0.006), (x + sx * 0.47, TRAY_Y, 0.043), yellow)
        box("BayTop", (0.99, 0.05, 0.006), (x, TRAY_Y + 0.65, 0.043), yellow)
        box("WheelStop", (0.5, 0.1, 0.07), (x, TRAY_Y + 0.5, 0.075), rubber, bevel=0.025)
    elif BAYS == "A":                          # kerbed pads (picked): raised slab, white kerb, number disc, chevron in, light strip
        filling = i == 0                       # the parked truck is filling here: its kerb glows warm, visible all round the truck
        kerb = material("KerbLit", rgba(0xFFC46B), 0.3, emit=3.0) if filling else material("KerbWhite", rgba(0xF6F7FA), 0.6)
        box("Kerb", (0.96, 1.42, 0.1), (x, TRAY_Y, 0.09), kerb, bevel=0.14)
        pad = 0xE9EEF5 if extra else 0xB9C2D2
        box("Pad", (0.82, 1.28, 0.1), (x, TRAY_Y, 0.1), material(f"Pad{pad:x}", rgba(pad), 0.85), bevel=0.1)
        if not extra:
            for sx in (-1, 1):                 # chevron pointing in, toward the kitchen
                box("Chevron", (0.26, 0.06, 0.01), (x + sx * 0.09, TRAY_Y - 0.38, 0.152), white, rot=(0, 0, sx * math.radians(-35)))
            box("WheelStop", (0.5, 0.1, 0.07), (x, TRAY_Y + 0.46, 0.18), rubber, bevel=0.025)
            cyl("NumDisc", 0.17, 0.01, (x, TRAY_Y + 0.1, 0.153), white)          # number painted on the pad, readable from the game camera
            text(str(i + 1), (x, TRAY_Y + 0.1, 0.16), 0.22, ink, rot=(0, 0, 0), extrude=0.002)
    elif BAYS == "B":                          # loading dock: a raised dock lip at the back with bumpers and a lit serve ledge
        box("Dock", (1.0, 0.34, 0.34), (x, TRAY_Y + 0.62, 0.21), material("DockGrey", rgba(0x8B93A7), 0.7), bevel=0.05)
        box("DockTop", (1.02, 0.36, 0.04), (x, TRAY_Y + 0.62, 0.4), material("SignYellow", rgba(0xFFC93C), 0.4), bevel=0.02)
        for k in range(10):                    # tiled floor, two tones
            for j in range(4):
                c = 0xDDE2EA if (k + j) % 2 else 0xC9D0DC
                if extra: c = 0xEDEFF3
                box("Tile", (0.86 / 4 - 0.015, 0.11 - 0.015, 0.01), (x - 0.43 + 0.86 / 4 * (j + 0.5), TRAY_Y - 0.55 + 0.11 * k, 0.045), material(f"Tile{c:x}", rgba(c), 0.8), bevel=0.004)
        if not extra:
            for sx in (-1, 1):
                box("Bumper", (0.12, 0.08, 0.2), (x + sx * 0.3, TRAY_Y + 0.43, 0.2), rubber, bevel=0.03)
            box("NumPlate", (0.3, 0.02, 0.2), (x, TRAY_Y + 0.44, 0.22), white, bevel=0.03)
            text(str(i + 1), (x, TRAY_Y + 0.428, 0.215), 0.15, ink)
            lamp_on = material("DockLamp", rgba(0xFFC46B), 0.3, emit=12.0)
            box("Lamp", (0.9, 0.06, 0.04), (x, TRAY_Y + 0.46, 0.43), lamp_on if busy else material("LampOff", rgba(0xF3E6C8), 0.4), bevel=0.01)
        for sx in (-1, 1):                     # short hazard posts at the mouth
            cyl("Post", 0.05, 0.3, (x + sx * 0.5, TRAY_Y - 0.62, 0.19), material("BollardY", rgba(0xFFC93C), 0.4), bevel=0.02)
            cyl("PostBand", 0.052, 0.06, (x + sx * 0.5, TRAY_Y - 0.62, 0.24), ink)
    elif BAYS == "C":                          # garden drive-in: snowy planter dividers, soft pad, a light strip that wakes up
        pad = 0xEEF1F6 if extra else 0xC7CEDB
        box("Pad", (0.84, 1.36, 0.02), (x, TRAY_Y, 0.05), material(f"Pad{pad:x}", rgba(pad), 0.85), bevel=0.12)
        strip = material("StripOn", rgba(0xFFC46B), 0.3, emit=12.0) if busy else material("StripOff", rgba(0xE6D9B8), 0.4)
        if not extra:
            box("Strip", (0.74, 0.08, 0.03), (x, TRAY_Y + 0.6, 0.07), strip, bevel=0.01)
            box("WheelStop", (0.5, 0.1, 0.07), (x, TRAY_Y + 0.46, 0.1), rubber, bevel=0.025)
            cyl("NumDisc", 0.17, 0.01, (x, TRAY_Y - 0.1, 0.065), material("SignYellow", rgba(0xFFC93C), 0.4))
            text(str(i + 1), (x, TRAY_Y - 0.1, 0.072), 0.22, ink, rot=(0, 0, 0), extrude=0.002)
        if i < 4:                               # planter between this bay and the next
            px = x + 0.525
            box("Planter", (0.14, 1.3, 0.16), (px, TRAY_Y, 0.12), material("PlanterWood", rgba(0x8C5A3C), 0.7), bevel=0.04)
            for k in range(4):
                ball("Shrub", 0.1, (px, TRAY_Y - 0.48 + k * 0.32, 0.26), material("Shrub", rgba(0x3F8F4A), 0.8), scale=(1, 1, 0.9), segs=16)
                ball("Snow", 0.08, (px, TRAY_Y - 0.48 + k * 0.32, 0.33), snowmat, scale=(1, 1, 0.5), segs=16)
    if extra and BAYS != "lines":
        rope_off(x, TRAY_Y - 0.62); lock_tag(x, TRAY_Y - 0.64, 0.66)
    elif extra:
        rope_off(x, TRAY_Y - 0.62)
        box("PriceSign", (0.5, 0.04, 0.24), (x, TRAY_Y - 0.6, 0.62), white, bevel=0.03)
        cyl("Coin", 0.06, 0.02, (x - 0.12, TRAY_Y - 0.625, 0.62), material("Gold", rgba(0xFFC93C), 0.3, metal=0.4), rot=(math.pi / 2, 0, 0))
        text("300", (x + 0.06, TRAY_Y - 0.625, 0.61), 0.13, ink)
lt = VEH("yellow", 2); lt.location = (-2.1, TRAY_Y - 0.25, 0.05); lt.rotation_euler = (0, 0, math.pi); lt.scale = (0.66, 0.66, 0.66)

# ---------- KITCHEN (was market stalls + treadmill belts): one building, four pass hatches, dishes slide to the front
cream = material("Cream", rgba(0xFFF3DF), 0.5); wood = material("Wood", rgba(0x8C5A3C), 0.6)
FY = STAND_Y - 0.3                        # building front face
box("Kitchen", (5.6, 1.2, 1.45), (0, FY + 0.6, 0.72), cream, bevel=0.08)
box("Base", (5.7, 1.3, 0.18), (0, FY + 0.6, 0.09), material("Plinth", rgba(0x2A1E3D), 0.5), bevel=0.04)
box("Roof", (5.9, 1.45, 0.12), (0, FY + 0.6, 1.5), material("RoofRed", rgba(0xEF476F), 0.4), bevel=0.06)
box("RoofSnow", (5.8, 1.35, 0.08), (0, FY + 0.6, 1.59), snowmat, bevel=0.05)
box("SignBoard", (1.7, 0.1, 0.34), (0, FY + 0.1, 1.82), ink, bevel=0.06)
text("KITCHEN", (0, FY + 0.04, 1.82), 0.22, material("SignCream", rgba(0xFFC93C), 0.3))
cyl("Chimney", 0.12, 0.45, (2.2, FY + 0.9, 1.8), material("Brick", rgba(0xB5543B), 0.7))
lamp = material("HeatLamp", rgba(0xFFB347), 0.3, emit=3.0)
cols = L["sand"]["columns"]
for k, col in enumerate(cols):
    x = (k - (len(cols) - 1) / 2) * 1.05
    box("Hatch", (0.82, 0.06, 0.72), (x, FY - 0.01, 0.98), material("HatchWarm", rgba(0x6B4A33), 0.6, emit=0.6), bevel=0.04)
    for i in range(6):                     # striped awning over each hatch
        box("Awning", (0.92 / 6 + 0.002, 0.42, 0.025), (x - 0.46 + 0.92 / 6 * (i + 0.5), FY - 0.2, 1.4),
            material("AwnRed", rgba(0xEF476F), 0.35) if i % 2 == 0 else cream, bevel=0.006, rot=(math.radians(-20), 0, 0))
    chef = person3(SKINS[k % 6], HAIRS[k % 6], 0xFFFFFF, outfit="chef", pose="idle", name=f"Chef{k}")
    chef.location = (x, FY + 0.35, 0.18); chef.scale = (0.78, 0.78, 0.78)
    # the pass (Unity BoardView.Conveyor): the serving to pick up sits big on a lit counter at the front, nearest the
    # bays; the next ones wait on a stepped shelf climbing back to the hatch, so each pick slides the queue out of the kitchen
    step = lambda m: (FY + 0.3 - 1.05 + 0.2 * min(m, 3), 0.14 + 0.3 * min(m, 3))    # (y, top) in the stand's frame
    for m in (1, 2, 3):
        y, top = step(m)
        box("Step", (0.74, 0.2, top), (x, y, top / 2), cream)
        box("StepTop", (0.78, 0.22, 0.03), (x, y - 0.005, top - 0.015), wood)
    y, top = step(0)
    box("Counter", (0.86, 0.42, top), (x, y, top / 2), wood)
    cyl("CounterGlow", 0.35, 0.008, (x, y, top + 0.004), lamp)
    cyl("CounterPlate", 0.3, 0.012, (x, y, top + 0.01), material("Plate", rgba(0xF4EEE2), 0.4))
    for m, c in enumerate(col[:4]):
        y, top = step(m); d = dish(c); d.location = (x, y, top + (0.016 if m == 0 else 0)); s_ = 2.1 if m == 0 else 1.7; d.scale = (s_, s_, s_)

# ---------- PICKUP WINDOW: a little booth the queue faces; served people move on to the cocoa tables
KX, KY = -2.55, CROWD_Y + 0.2
box("Booth", (0.9, 0.9, 1.15), (KX, KY, 0.58), cream, bevel=0.06)
box("BoothRoof", (1.1, 1.1, 0.1), (KX, KY, 1.2), material("RoofRed", rgba(0xEF476F), 0.4), bevel=0.04)
lump(KX, KY, 1.28, 0.45, 0.25)
box("BoothWindow", (0.06, 0.55, 0.4), (KX + 0.45, KY, 0.78), material("HatchWarm", rgba(0x6B4A33), 0.6, emit=0.6), bevel=0.03)
box("BoothLedge", (0.24, 0.65, 0.05), (KX + 0.55, KY, 0.56), wood, bevel=0.02)
d = dish("red"); d.location = (KX + 0.55, KY + 0.12, 0.585); d.scale = (1.3, 1.3, 1.3)
box("BoothSign", (0.85, 0.06, 0.26), (KX, KY - 0.46, 1.42), material("SignInk", rgba(0x2A1E3D), 0.4), bevel=0.05)
text("PICKUP", (KX, KY - 0.5, 1.41), 0.15, material("SignCream", rgba(0xFFC93C), 0.3))
post = material("Brass", rgba(0xD9A441), 0.3, metal=0.6); rope = material("Rope", rgba(0xEF476F), 0.5)
xs = [-2.05, -1.2, -0.35, 0.5]; PY = CROWD_Y + 0.62
for x in xs:
    cyl("Post", 0.035, 0.5, (x, PY, 0.25), post); ball("PostTop", 0.055, (x, PY, 0.52), post); cyl("PostBase", 0.11, 0.04, (x, PY, 0.02), post)
for a_, b_ in zip(xs, xs[1:]):
    cyl("Rope", 0.02, b_ - a_ - 0.1, ((a_ + b_) / 2, PY, 0.43), rope, rot=(0, math.pi / 2, 0))
queue = ((SKINS[1], HAIRS[0], 0xEF476F, "excited", "hold", "jacket", "adult", -1.8, 0.0, -75),
         (SKINS[3], HAIRS[3], 0x3A86FF, "happy", "phone", "hoodie", "adult", -1.05, 0.12, -55),
         (SKINS[4], HAIRS[1], 0x3FAE5A, "happy", "idle", "jacket", "kid", -0.45, -0.05, -40),
         (SKINS[2], HAIRS[2], 0x9B5DE5, "impatient", "hips", "tee", "tall", 0.2, 0.1, -30))
for i, (sk, hr, top, mood, pose, outfit, body, x, dy, turn) in enumerate(queue):
    p = person3(sk, hr, top, mood=mood, pose=pose, outfit=outfit, body=body, acc=("scarf",), name=f"Q{i}")
    p.location = (x, CROWD_Y + dy, 0.02); p.scale = (1.2, 1.2, 1.2); p.rotation_euler = (0, 0, math.radians(turn))
for (tx, ty) in ((1.35, CROWD_Y + 0.3), (2.45, CROWD_Y - 0.25)):
    cyl("Table", 0.36, 0.05, (tx, ty, 0.6), wood, bevel=0.02); cyl("TableLeg", 0.04, 0.58, (tx, ty, 0.3), ink)
    for dx in (-0.13, 0.13):
        cyl("Mug", 0.055, 0.11, (tx + dx, ty - 0.05, 0.68), material("Mug", rgba(0x3A86FF if dx < 0 else 0xFFC93C), 0.4), bevel=0.01)
        ball("Steam", 0.04, (tx + dx, ty - 0.05, 0.82), snowmat); ball("Steam", 0.03, (tx + dx + 0.02, ty - 0.05, 0.92), snowmat)
seats = ((SKINS[0], HAIRS[4], 0xFFC93C, "love", "eat", 1.75, CROWD_Y + 0.1, 25), (SKINS[5], HAIRS[5], 0xEF476F, "happy", "cheer", 2.05, CROWD_Y - 0.55, -20),
         (SKINS[3], HAIRS[0], 0x3FAE5A, "excited", "eat", 2.9, CROWD_Y - 0.05, -35))
for i, (sk, hr, top, mood, pose, x, y, turn) in enumerate(seats):
    p = person3(sk, hr, top, mood=mood, pose=pose, outfit="jacket", acc=("scarf",), name=f"Eat{i}")
    p.location = (x, y, 0.02); p.scale = (1.2, 1.2, 1.2); p.rotation_euler = (0, 0, math.radians(turn))
for x, y, r in ((-3.4, CROWD_Y - 0.6, 0.35), (3.6, CROWD_Y + 0.6, 0.35)):
    lump(x, y, 0.02, r, 0.45)

# ---------- calm detail: plowed snow along the road, crates and a menu board by the kitchen, chimney steam
for side in (-1, 1):
    y = -RY - 0.2
    while y < RY + 0.3:
        lump(side * (RX + 0.5 + rnd.uniform(0, 0.08)), y, 0.0, rnd.uniform(0.22, 0.32), 0.5); y += 0.32
x = -RX - 0.3
while x < RX + 0.3:
    lump(x, -RY - 0.5 - rnd.uniform(0, 0.06), 0.0, rnd.uniform(0.16, 0.22), 0.3); x += 0.36
for (bx, by, bz) in ((-3.05, FY - 0.25, 0.13), (-2.78, FY - 0.3, 0.13), (-2.92, FY - 0.27, 0.39)):
    box("Crate", (0.26, 0.26, 0.26), (bx, by, bz), material("CrateWood", rgba(0xC08A55), 0.7), bevel=0.02)
lump(-2.92, FY - 0.27, 0.53, 0.14, 0.45)
box("MenuBoard", (0.5, 0.05, 0.62), (3.0, FY - 0.35, 0.42), ink, bevel=0.03, rot=(math.radians(-12), 0, 0))
for k in range(3):
    box("MenuLine", (0.32, 0.01, 0.03), (3.0, FY - 0.39 - k * 0.003, 0.58 - k * 0.12), material("Chalk", rgba(0xFFF3DF), 0.6), rot=(math.radians(-12), 0, 0))
for k, (dz, r) in enumerate(((0.3, 0.12), (0.55, 0.16), (0.85, 0.2))):
    ball("ChimneySteam", r, (2.2 + 0.05 * k, FY + 0.9, 1.8 + dz), material("SteamSoft", rgba(0xFFFFFF), 0.9))

# ---------- edges: pines and lamp posts, no string lights
for x, y, s in ((-3.6, 6.4, 1.0), (3.7, 6.6, 1.1), (-3.8, -4.8, 1.0), (3.8, -4.6, 0.9), (-3.9, 2.0, 0.9), (3.9, -1.2, 0.8)):
    pine(x, y, s)
before = {o.name for o in bpy.data.objects}
lamp_post(-3.25, TRAY_Y - 0.9); lamp_post(3.25, TRAY_Y - 0.9)
for o in bpy.data.objects:
    if o.name not in before and o.type == "LIGHT": o.data.energy = 25

p = math.radians(90 - 42); fy, D = (STAND_Y + 2.3 + CROWD_Y - 0.9) / 2 - 1.0, 41.0   # Unity: pitch 42, fov 20
A.camera((0, fy - D * math.sin(p), 0.4 + D * math.cos(p)), (p, 0, 0), lens=50)
cd = sc.camera.data; cd.sensor_fit = "VERTICAL"; cd.angle_y = math.radians(20)
A.render(os.path.join(OUT, "world_new2.png" if BAYS == "lines" else f"bays_{BAYS}.png"), 900, 1950)
