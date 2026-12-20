"""Splash design: the live island as hero, three-point light, distant islands and clouds for depth, a chunky 3D logo.
blender -b -P art/blender/splash.py -- OUT_DIR [world]"""
import math, os, random, runpy, sys, bpy
out = sys.argv[sys.argv.index("--") + 1]
extra = sys.argv[sys.argv.index("--") + 2:]
world = (extra or ["night"])[0]
VAR = extra[1] if len(extra) > 1 else "a"   # a: cloud sea + moon, b: dusk skyline + sky lanterns
sys.argv = [sys.argv[0], "--", out, "scene", world]
g = runpy.run_path(os.path.join(os.getcwd(), "art", "blender", "island.py"), run_name="isle")
material, rgba, ball, box = g["material"], g["rgba"], g["ball"], g["box"]
sc = bpy.context.scene; rnd = random.Random(11)
SKY = {"night": (0x1C1638, 0x4A3A7A), "winter": (0x9CC8EE, 0xE6F3FB), "beach": (0x5EC6E8, 0xFFE2B0), "park": (0x7EC8F0, 0xD8F2D0)}[world]

# sky: vertical gradient behind everything (world colour stays for light)
sc.render.film_transparent = False
w = sc.world.node_tree; n = w.nodes
tc, grad, ramp, mix, lp = n.new("ShaderNodeTexCoord"), n.new("ShaderNodeSeparateXYZ"), n.new("ShaderNodeValToRGB"), n.new("ShaderNodeMixShader"), n.new("ShaderNodeLightPath")
w.links.new(tc.outputs["Window"], grad.inputs[0]); w.links.new(grad.outputs["Y"], ramp.inputs[0])
ramp.color_ramp.elements[0].color = rgba(SKY[1]); ramp.color_ramp.elements[1].color = rgba(SKY[0])
sky = n.new("ShaderNodeBackground"); w.links.new(ramp.outputs[0], sky.inputs[0])
bg = n["Background"]; out_n = n["World Output"]
w.links.new(lp.outputs["Is Camera Ray"], mix.inputs[0]); w.links.new(bg.outputs[0], mix.inputs[1]); w.links.new(sky.outputs[0], mix.inputs[2]); w.links.new(mix.outputs[0], out_n.inputs[0])

# three-point light: warm key, cool fill, strong rim from behind to lift the island off the sky
def light(name, kind, energy, col, rot, size=3):
    L = bpy.data.lights.new(name, kind); L.energy = energy; L.color = col
    if kind == "AREA": L.size = size
    o = bpy.data.objects.new(name, L); sc.collection.objects.link(o); o.rotation_euler = [math.radians(a) for a in rot]; return o
for o in [o for o in sc.objects if o.type == "LIGHT" and o.data.type == "SUN"]: o.data.energy = 2.2; o.data.color = (1, 0.93, 0.82)
light("LGT_Fill", "SUN", 0.7, (0.7, 0.78, 1.0), (55, 0, 150))
light("LGT_Rim", "SUN", 3.5, (1.0, 0.75, 0.55) if world != "night" else (0.75, 0.6, 1.0), (-60, 0, 20))

# depth layers in camera space (x right, y up, -z away): distant islands, clouds, stars
cam = sc.camera
def cs(o, x, y, d): o.parent = cam; o.location = (x, y, -d); return o
if VAR == "a":
    # cloud sea the island floats over: rows of flattened puffs, darker far back, lighter in front, cropped by the frame
    for r, (y, d, col) in enumerate(((-9.2, 64, 0x3A2F66), (-10.3, 60, 0x4A3E7C), (-11.4, 56, 0x5E5196), (-12.5, 52, 0x7568B0))):
        m = material(f"Sea{r}", rgba(col), 0.95)
        x = -8.5 + rnd.uniform(0, 0.8)
        while x < 8.5:
            rad = rnd.uniform(0.6, 1.5); o = ball("SeaPuff", rad, (0, 0, 0), m, segs=20); o.scale = (1, 0.55, 1)
            cs(o, x, y + rnd.uniform(-0.4, 0.5), d); x += rad * rnd.uniform(0.9, 1.4)
    # a big soft moon behind the logo, and a faint halo behind the island to lift it
    moon = ball("Moon", 1.9, (0, 0, 0), material("Moon", rgba(0xF3DDB0), 0.5, emit=0.5), segs=48); cs(moon, 4.0, 11.6, 80)
    for k, (rad, col) in enumerate(((2.9, 0x2E2656), (2.4, 0x3A3068))):   # moon glow, two faint steps
        cs(ball(f"MoonGlow{k}", rad, (0, 0, 0), material(f"MoonGlow{k}", rgba(col), 1.0), segs=48), 4.0, 11.6, 85 - k)
    # stars: few, varied, clustered high, a handful of four-point sparkles
    star = material("Star", rgba(0xFFF6D8), 0.5, emit=6.0)
    for i in range(34):
        cs(ball("Star", rnd.choice((0.03, 0.04, 0.05, 0.08)), (0, 0, 0), star, segs=6), rnd.uniform(-6, 6), rnd.uniform(3, 13) ** 1.0, 95)


elif VAR == "c":
    # atmospheric: misty ridges in one dusk palette, lighter and hazier with distance, soft bloom; nothing cartoon
    import bmesh
    # per world: sky (horizon, middle, top) and five ridges far to near. Mirrored in Unity Menus.SplashLook.
    LOOK = {"night":  ((0xE8A79A, 0x5E4C7E, 0x1A1D3A), (0xB0849A, 0x8A6A8E, 0x5E4A74, 0x3A2F58, 0x221C3C)),
            "park":   ((0xFFF1C9, 0x9FD8F0, 0x4A9FE0), (0xB9D9C8, 0x8CC0A0, 0x5E9E76, 0x3E7C58, 0x285C40)),
            "beach":  ((0xFFC27A, 0xF07E6A, 0x5A3D7A), (0xF2A58A, 0xD98370, 0xA85E62, 0x7A4258, 0x4A2A44)),
            "winter": ((0xF4F8FF, 0xBFD8F2, 0x6F95C8), (0xDCE8F5, 0xB8CDE6, 0x8EA8CC, 0x6A84AE, 0x4A6090))}[world]
    ramp.color_ramp.elements[0].color = rgba(LOOK[0][0]); ramp.color_ramp.elements[1].color = rgba(LOOK[0][2])
    mid = ramp.color_ramp.elements.new(0.4); mid.color = rgba(LOOK[0][1])
    def ridge(base, amp, d, col, seed):
        r_ = random.Random(seed); bm = bmesh.new(); top, bot = [], []
        xs = [-9 + i * 0.25 for i in range(73)]
        h = [0.0] * len(xs)
        for f, a in ((0.35, 1.0), (0.9, 0.45), (2.3, 0.18)):   # three octaves: big shoulders, peaks, jagged edge
            ph = r_.uniform(0, 6.28)
            for i, x in enumerate(xs): h[i] += a * math.sin(x * f + ph + r_.uniform(-0.15, 0.15))
        for x, hh in zip(xs, h): top.append(bm.verts.new((x, base + amp * hh, 0))); bot.append(bm.verts.new((x, base - 25, 0)))
        for i in range(len(xs) - 1): bm.faces.new((bot[i], bot[i + 1], top[i + 1], top[i]))
        me = bpy.data.meshes.new("Ridge"); bm.to_mesh(me); bm.free()
        o = bpy.data.objects.new("Ridge", me); sc.collection.objects.link(o); o.data.materials.append(material(f"Ridge{seed}", rgba(col), 1.0)); cs(o, 0, 0, d)
    for k, (base, amp, col) in enumerate(zip((-3.0, -5.4, -7.6, -9.8, -11.8), (1.4, 1.2, 1.1, 0.9, 0.7), LOOK[1])):
        ridge(base, amp, 90 - k * 6, col, 20 + k)
    star = material("Star", rgba(0xFFF6D8), 0.5, emit=3.0)
    for i in range(14 if world == "night" else 0): cs(ball("Star", 0.03, (0, 0, 0), star, segs=6), rnd.uniform(-6, 6), rnd.uniform(9, 13), 99)
    for o in sc.objects:
        if o.name == "LGT_Rim": o.data.color = (1.0, 0.62, 0.55); o.data.energy = 4.5
    try:   # soft bloom on lamps and water (Blender 5: compositor is a node group on the scene)
        nt = bpy.data.node_groups.new("Bloom", "CompositorNodeTree"); sc.compositing_node_group = nt
        rl = nt.nodes.new("CompositorNodeRLayers"); gl = nt.nodes.new("CompositorNodeGlare"); o_ = nt.nodes.new("NodeGroupOutput")
        nt.interface.new_socket("Image", in_out="OUTPUT", socket_type="NodeSocketColor")
        gl.inputs["Type"].default_value = "Bloom" if "Type" in gl.inputs else None
        nt.links.new(rl.outputs["Image"], gl.inputs["Image"]); nt.links.new(gl.outputs["Image"], o_.inputs[0])
    except Exception as e: print("no bloom:", e)
else:
    # dusk: teal sky into warm pink at the horizon, a city skyline with lit windows, paper lanterns drifting up
    ramp.color_ramp.elements[0].color = rgba(0xFF9A8A); ramp.color_ramp.elements[1].color = rgba(0x1E2A5A)
    mid = ramp.color_ramp.elements.new(0.35); mid.color = rgba(0x7A4A8C)
    for r, (y0, d, col, hmin, hmax) in enumerate(((-10.0, 75, 0x6A4A86, 2.5, 5.5), (-11.0, 70, 0x3E2C62, 1.8, 4.2), (-12.6, 65, 0x24183E, 1.4, 3.0))):
        m = material(f"City{r}", rgba(col), 0.9); win = material(f"Win{r}", rgba(0xFFD27A), 0.5, emit=0.6 + r)
        x = -7.5
        while x < 7.5:
            w_, h_ = rnd.uniform(0.7, 1.5), rnd.uniform(hmin, hmax)
            bpy.ops.mesh.primitive_cube_add(size=1); o = bpy.context.active_object; o.scale = (w_, h_ + 4, 0.5); o.data.materials.append(m); cs(o, x + w_ / 2, y0 + (h_ - 4) / 2, d)
            for wy in range(int(h_ / 0.45)):
                for wx in range(int(w_ / 0.35)):
                    if rnd.random() < 0.35:
                        bpy.ops.mesh.primitive_plane_add(size=0.14); q = bpy.context.active_object; q.data.materials.append(win)
                        cs(q, x + 0.2 + wx * 0.35, y0 + 0.3 + wy * 0.45, d - 0.3)
            x += w_ + rnd.uniform(0.02, 0.25)
    paper = material("Lantern", rgba(0xFF9E3A), 0.6, emit=1.1); rim = material("LanternRim", rgba(0x8A2E1E), 0.6)
    for x, y, d, sz in ((-4.8, 4.5, 30, 0.42), (4.6, 2.8, 32, 0.36), (-3.9, -3.5, 26, 0.5), (5.0, -6.2, 25, 0.55), (-5.4, 11.0, 40, 0.28), (2.2, 12.6, 45, 0.24), (-1.8, -8.2, 24, 0.4), (3.6, 7.6, 38, 0.3)):
        cs(ball("Lantern", sz * 0.5, (0, 0, 0), paper, segs=16, scale=(1, 1.3, 1)), x, y, d)
        cs(box("LanternRim", (sz * 0.55, sz * 0.12, sz * 0.55), (0, 0, 0), rim, bevel=0.01), x, y - sz * 0.62, d - 0.1)
        cs(box("LanternCap", (sz * 0.4, sz * 0.1, sz * 0.4), (0, 0, 0), rim, bevel=0.01), x, y + sz * 0.64, d - 0.1)
    star = material("Star", rgba(0xFFF6D8), 0.5, emit=5.0)
    for i in range(18): cs(ball("Star", rnd.choice((0.03, 0.05)), (0, 0, 0), star, segs=6), rnd.uniform(-6, 6), rnd.uniform(8, 13), 95)
    for o in sc.objects:   # warmer rim for dusk
        if o.name == "LGT_Rim": o.data.color = (1.0, 0.6, 0.5)

FONT = bpy.data.fonts.load(os.path.join(os.getcwd(), "unity/SnackJam/Assets/_Project/Resources/Fonts/Fredoka-Bold.ttf"))
plum, shadow = material("LogoEdge", rgba(0x33224F), 0.5), material("LogoShadow", rgba(0x1A1430), 0.9)
logo = bpy.data.objects.new("Logo", None); sc.collection.objects.link(logo); logo.parent = cam
def letter(ch, size, mat, offset, extrude, z):
    bpy.ops.object.text_add(); o = bpy.context.active_object
    o.data.body = ch; o.data.font = FONT; o.data.size = size; o.data.offset = offset
    o.data.extrude = extrude; o.data.bevel_depth = 0.035; o.data.bevel_resolution = 2; o.data.align_x = "CENTER"
    o.data.materials.append(mat); o.parent = logo; o.location.z = z; return o
def word(text, y, size, face, tilt):
    """Letters set one by one: each bounces to its own angle and height, thick plum outline, deep drop shadow."""
    widths = []
    for ch in text:
        t = letter(ch, size, face, 0, 0.1, 0); bpy.context.view_layer.update(); widths.append(t.dimensions.x * 0.92); bpy.data.objects.remove(t)
    x = -sum(widths) / 2
    for i, (ch, wd) in enumerate(zip(text, widths)):
        cx = x + wd / 2; x += wd
        rot = math.radians(tilt + (7 if i % 2 else -5)); dy = 0.18 if i % 2 else -0.05
        for mat, off, ext, z, sx, sy in ((shadow, 0.2, 0.05, -0.5, 0.08, -0.2), (plum, 0.2, 0.22, -0.25, 0, 0), (face, 0, 0.16, 0, 0, 0)):
            o = letter(ch, size, mat, off, ext, z + i * 0.03); o.location.x = cx + sx; o.location.y = y + dy + sy; o.rotation_euler.z = rot
word("Snack", 0.95, 2.1, material("LogoYellow", rgba(0xFFCF54), 0.35), 4)
word("JAM", -1.25, 2.9, material("LogoOrange", rgba(0xF57A45), 0.35), 4)
logo.location = (0, 7.6, -12); logo.rotation_euler = (0, 0, math.radians(-4)); logo.scale = (1.3, 1.3, 1.3)

# frame: phone portrait, island in the lower-middle, logo on top
cam.data.ortho_scale = 25   # 25 tall at 780x1688: island fills the width, logo above, room for the loader below
cam.data.clip_end = 200
cam.location = cam.location + cam.matrix_world.to_quaternion() @ __import__("mathutils").Vector((0, 1.8, 0))
sc.cycles.samples = 64
bpy.context.scene.render.film_transparent = False
if VAR == "logo":   # the logo alone on transparent, for the game's splash (sky and ridges are drawn in code there)
    keep = set(logo.children_recursive) | {logo, cam}
    for o in sc.objects:
        if o not in keep and o.type != "LIGHT": o.hide_render = True
    sc.render.film_transparent = True
    g["A"].render(os.path.join(out, "logo_full.png"), 1170, 2532)
else:
    g["A"].render(os.path.join(out, f"splash_{world}_{VAR}.png"), 780, 1688)
