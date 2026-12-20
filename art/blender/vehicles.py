"""World vehicles: surf van (beach), snowcat (winter), tuk-tuk + cart (park). Same contract as truck4: origin on the
centre of the front cell, front toward -Y, colour = body, dish on the roof, white chevron pointing the way it drives."""
import math, bpy
def install(g):
    globals().update({k: g[k] for k in ("box", "cyl", "ball", "prism", "material", "rgba", "dish", "empty", "COLORS", "side_plates")})
CREAM, CHROME, RUBBER = 0xFFF6E6, 0xC9CED8, 0x1B1D24

def _mats(color):
    c = COLORS[color]
    return dict(body=material(f"Body4_{color}", rgba(c), rough=0.35), deep=material(f"Body4Deep_{color}", rgba(c, 0.62), rough=0.4),
                cream=material("Cream", rgba(CREAM), rough=0.5), glass=material("Glass", rgba(0x1D2A44), rough=0.1, metal=0.2),
                chrome=material("Chrome", rgba(CHROME), rough=0.25, metal=0.8), tyre=material("Tyre", rgba(RUBBER), rough=0.85),
                lamp=material("Headlamp", rgba(0xFFF3C4), rough=0.2, emit=2.0), arrow=material("Arrow", rgba(0xFFFFFF), rough=0.4))

def _plate(color):
    return material(f"DecalPlate_{color}", rgba(COLORS[color], 0.45), rough=0.4)

def _chevron(root, m, y, z):
    prism("Chevron", [(0.0, y), (-0.2, y + 0.16), (-0.11, y + 0.16), (0.0, y + 0.075), (0.11, y + 0.16), (0.2, y + 0.16)][::-1],
          z - 0.01, z + 0.012, m["arrow"], root, bevel=0.004)

PLATE_Y = (0.27, 0.66, 1.16)   # same spot as truck4, so Unity's capacity beads ring the dish on every vehicle
def _dish(root, m, color, cells, roof):
    y, z = PLATE_Y[min(cells, 3) - 1], 0.875
    if roof < z - 0.03:
        cyl("PlatePost", 0.07, z - roof, (0, y, (z + roof) / 2), m["chrome"], root)
    cyl("RoofPlate", 0.2 if cells == 1 else 0.28, 0.03, (0, y, z), m["cream"], root, bevel=0.012)
    d = dish(color); d.parent = root; d.location = (0, y, z + 0.015)
    s = 1.45 if cells == 1 else 2.0 if cells == 2 else 2.3; d.scale = (s, s, s)

def _wheel(root, m, x, y, r=0.14):
    cyl("Tyre", r, 0.12, (x, y, r), m["tyre"], root, rot=(0, math.pi / 2, 0), bevel=0.04)
    cyl("Hub", r * 0.43, 0.125, (x, y, r), m["chrome"], root, rot=(0, math.pi / 2, 0))

def snowcat(color, cells=1, name=None):
    root = empty(name or f"Snowcat_{color}_{cells}"); m = _mats(color)
    W, front = 0.84, -0.45; back = 0.45 + (cells - 1); L = back - front; mid = (front + back) / 2
    for sx in (-1, 1):                                   # tank tracks with bogie wheels
        box("Track", (0.2, L - 0.02, 0.26), (sx * (W / 2 - 0.1), mid, 0.13), m["tyre"], root, bevel=0.12, seg=6)
        n = max(3, round(L / 0.24))
        for i in range(n):
            cyl("Bogie", 0.07, 0.205, (sx * (W / 2 - 0.1), front + 0.14 + i * (L - 0.28) / (n - 1), 0.13), m["chrome"], root, rot=(0, math.pi / 2, 0))
    box("Deck", (W - 0.06, L - 0.1, 0.12), (0, mid, 0.3), m["deep"], root, bevel=0.04)
    box("Blade", (W + 0.16, 0.07, 0.22), (0, front - 0.1, 0.2), material("BladeYellow", rgba(0xFFC93C), 0.35), root, bevel=0.03, rot=(math.radians(-12), 0, 0))
    for sx in (-0.3, 0, 0.3):
        box("BladeStripe", (0.08, 0.075, 0.2), (sx, front - 0.105, 0.2), material("Ink", rgba(0x2A1E3D), 0.4), root, rot=(math.radians(-12), 0, 0))
    cab = 0.36
    box("Cab", (W - 0.04, cab, 0.34), (0, front + cab / 2, 0.52), m["body"], root, bevel=0.1, seg=5)
    box("Windshield", (W - 0.2, 0.04, 0.15), (0, front + 0.005, 0.56), m["glass"], root, bevel=0.03)
    side_plates(root, _plate(color), front + 0.18, 0.53, (W - 0.04) / 2, w=0.26, h=0.22)
    ball("Beacon", 0.055, (0.28, front + 0.12, 0.72), material("BeaconGlow", rgba(0xFF9A3C), 0.2, emit=3.0), root)
    for sx in (-1, 1):
        cyl("Headlamp", 0.05, 0.03, (sx * 0.27, front - 0.005, 0.42), m["lamp"], root, rot=(math.pi / 2, 0, 0))
    kf = front + cab - 0.02; kl = back - kf; ky = (kf + back) / 2
    box("Kitchen", (W - 0.06, kl - 0.04, 0.42), (0, ky, 0.57), m["body"], root, bevel=0.08, seg=4)
    box("Band", (W - 0.04, kl - 0.08, 0.05), (0, ky, 0.42), m["cream"], root, bevel=0.02)
    box("Roof", (W, kl, 0.06), (0, ky, 0.8), material(f"Body4Roof_{color}", rgba(COLORS[color], 0.92), 0.35), root, bevel=0.03)
    for sx in (-1, 1):
        box("Hatch", (0.03, min(0.4, kl - 0.2), 0.14), (sx * (W / 2 - 0.03), ky, 0.6), m["glass"], root, bevel=0.015)
    cyl("Chimney", 0.04, 0.2, (-0.3, back - 0.15, 0.92), m["chrome"], root)
    _chevron(root, m, front + 0.03, 0.71)
    _dish(root, m, color, cells, 0.83)
    return root

def surfvan(color, cells=1, name=None):
    root = empty(name or f"Surfvan_{color}_{cells}"); m = _mats(color)
    W, front = 0.84, -0.45; back = 0.45 + (cells - 1); L = back - front; mid = (front + back) / 2
    for y in [front + 0.2, back - 0.2] + ([mid] if cells >= 3 else []):
        for sx in (-1, 1): _wheel(root, m, sx * (W / 2 - 0.04), y, 0.15)
    box("Lower", (W, L, 0.32), (0, mid, 0.35), m["body"], root, bevel=0.14, seg=6)
    box("Upper", (W - 0.02, L - 0.04, 0.3), (0, mid, 0.62), m["body"], root, bevel=0.14, seg=6)
    box("Belt", (W + 0.01, L - 0.1, 0.06), (0, mid, 0.5), m["cream"], root, bevel=0.03)
    side_plates(root, _plate(color), 0.375 if cells == 3 else mid, 0.33, W / 2, w=0.18, h=0.16)  # between the wheels
    box("Windows", (W + 0.004, L - 0.34, 0.13), (0, mid + 0.06, 0.64), m["glass"], root, bevel=0.04)
    box("Windshield", (W - 0.16, 0.04, 0.16), (0, front + 0.005, 0.64), m["glass"], root, bevel=0.04)
    prism("NoseV", [(-0.3, front - 0.006), (0.3, front - 0.006), (0, front + 0.004)][::-1], 0.38, 0.5, m["cream"], root, bevel=0.01)
    for sx in (-1, 1):
        ball("Headlamp", 0.06, (sx * 0.28, front + 0.02, 0.36), m["lamp"], root, scale=(1, 0.5, 1))
    box("RackL", (0.03, L - 0.3, 0.03), (-0.3, mid, 0.8), m["chrome"], root); box("RackR", (0.03, L - 0.3, 0.03), (0.3, mid, 0.8), m["chrome"], root)
    board = ball("Surfboard", 1.0, (W / 2 + 0.04, mid, 0.5), material("Board", rgba(0xFFFFFF), 0.3), root, scale=(0.03, min(0.75, L / 2 - 0.05), 0.11))
    box("BoardStripe", (0.065, min(1.3, L - 0.15), 0.03), (W / 2 + 0.04, mid, 0.5), m["deep"], root, bevel=0.01)
    _chevron(root, m, front + 0.05, 0.79)
    _dish(root, m, color, cells, 0.8)
    return root

def tuktuk(color, cells=1, name=None):
    root = empty(name or f"Tuktuk_{color}_{cells}"); m = _mats(color)
    W, front = 0.84, -0.45; back = 0.45 + (cells - 1)
    cab_back = front + 0.55 if cells > 1 else back
    _wheel(root, m, 0, front + 0.14, 0.12)               # single front wheel
    box("Nose", (0.34, 0.24, 0.3), (0, front + 0.14, 0.36), m["body"], root, bevel=0.1, seg=5)
    box("Floor", (W - 0.2, cab_back - front - 0.12, 0.14), (0, (front + 0.12 + cab_back) / 2, 0.24), m["body"], root, bevel=0.05)
    box("Seat", (W - 0.3, 0.2, 0.16), (0, cab_back - 0.2, 0.38), m["cream"], root, bevel=0.06)
    for sx in (-1, 1):
        cyl("Post", 0.02, 0.5, (sx * 0.3, front + 0.12, 0.55), m["chrome"], root)
        cyl("Post", 0.02, 0.5, (sx * 0.3, cab_back - 0.08, 0.55), m["chrome"], root)
    pc, pl = (front + 0.12 + cab_back - 0.08) / 2, cab_back - 0.08 - front - 0.12
    for sx in (-1, 1):                                   # half doors on the passenger bay
        box("SideDoor", (0.04, pl, 0.28), (sx * (W / 2 - 0.1), pc, 0.42), m["body"], root, bevel=0.02)
    side_plates(root, _plate(color), pc, 0.42, W / 2 - 0.08, w=min(0.26, pl - 0.04), h=0.22, t=0.04)
    canopy_l = cab_back - front - 0.02
    for i in range(6):
        box("Canopy", (W / 6 + 0.002, canopy_l, 0.05), (-W / 2 + W / 6 * (i + 0.5), (front + cab_back) / 2, 0.82),
            m["cream"] if i in (1, 4) else m["body"], root, bevel=0.015)
    box("Windshield", (0.6, 0.03, 0.2), (0, front + 0.1, 0.6), m["glass"], root, bevel=0.03, rot=(math.radians(10), 0, 0))
    _chevron(root, m, front + 0.03, 0.86)
    if cells == 1:
        for sx in (-1, 1): _wheel(root, m, sx * (W / 2 - 0.06), back - 0.2, 0.12)
        _dish(root, m, color, 1, 0.86)
        return root
    cf = cab_back + 0.1; cl = back - cf; cy = (cf + back) / 2       # the food cart it pulls
    cyl("Hitch", 0.025, 0.2, (0, cab_back + 0.02, 0.25), m["chrome"], root, rot=(math.pi / 2, 0, 0))
    for sx in (-1, 1):
        for y in ([back - 0.25] if cells == 2 else [cf + 0.25, back - 0.25]):
            _wheel(root, m, sx * (W / 2 - 0.05), y, 0.13)
    box("Cart", (W - 0.02, cl, 0.4), (0, cy, 0.5), m["body"], root, bevel=0.07, seg=4)
    box("CartBand", (W, cl - 0.06, 0.05), (0, cy, 0.38), m["cream"], root, bevel=0.02)
    for sx in (-1, 1):
        box("Hatch", (0.03, cl * 0.6, 0.14), (sx * (W / 2 - 0.01), cy, 0.55), m["glass"], root, bevel=0.015)
    box("CartRoof", (W + 0.04, cl + 0.04, 0.06), (0, cy, 0.73), m["body"], root, bevel=0.03)
    box("RoofTrim", (W + 0.05, cl + 0.05, 0.03), (0, cy, 0.7), m["cream"], root, bevel=0.015)
    _dish(root, m, color, cells, 0.76)
    return root

def jeep(color, cells=1, name=None):
    """Canyon: an open desert jeep, chunky tyres, roll bar, spare wheel; longer ones carry a canvas-topped kitchen."""
    root = empty(name or f"Jeep_{color}_{cells}"); m = _mats(color)
    W, front = 0.86, -0.45; back = 0.45 + (cells - 1); L = back - front; mid = (front + back) / 2
    sand = material("Canvas", rgba(0xF2DDB0), rough=0.8)
    for y in [front + 0.2, back - 0.2] + ([mid] if cells >= 3 else []):
        for sx in (-1, 1): _wheel(root, m, sx * (W / 2 - 0.03), y, 0.17)
    for sx in (-1, 1):                                   # chunky fenders over every wheel line
        box("Fender", (0.14, L - 0.08, 0.06), (sx * (W / 2 - 0.03), mid, 0.36), m["deep"], root, bevel=0.03)
    box("Tub", (W - 0.06, L - 0.02, 0.24), (0, mid, 0.34), m["body"], root, bevel=0.08, seg=4)
    box("Hood", (W - 0.1, 0.34, 0.12), (0, front + 0.18, 0.5), m["body"], root, bevel=0.05, seg=3)
    box("Grille", (W - 0.26, 0.03, 0.16), (0, front - 0.005, 0.38), m["cream"], root, bevel=0.02)
    for gx in (-0.15, -0.05, 0.05, 0.15):
        box("Slot", (0.035, 0.035, 0.12), (gx, front - 0.02, 0.38), material("Ink", rgba(0x2A1E3D), 0.4), root)
    for sx in (-1, 1):
        cyl("Headlamp", 0.055, 0.03, (sx * 0.3, front - 0.01, 0.42), m["lamp"], root, rot=(math.pi / 2, 0, 0))
    box("Windshield", (W - 0.14, 0.03, 0.2), (0, front + 0.36, 0.66), m["glass"], root, bevel=0.02, rot=(math.radians(-12), 0, 0))
    side_plates(root, _plate(color), mid, 0.34, (W - 0.06) / 2, w=0.2, h=0.15)
    if cells == 1:
        for y in (front + 0.42, back - 0.12):            # roll bar hoops
            for sx in (-1, 1): cyl("Roll", 0.022, 0.36, (sx * 0.34, y, 0.64), m["chrome"], root)
            box("RollTop", (0.7, 0.04, 0.04), (0, y, 0.82), m["chrome"], root)
        for sx in (-1, 1): box("RollSide", (0.04, back - 0.12 - front - 0.42, 0.04), (sx * 0.34, (front + 0.42 + back - 0.12) / 2, 0.82), m["chrome"], root)
        box("Seat", (W - 0.3, 0.2, 0.14), (0, back - 0.22, 0.52), m["cream"], root, bevel=0.05)
        _chevron(root, m, front + 0.04, 0.57)
        _dish(root, m, color, 1, 0.84)
    else:
        kf = front + 0.5; kl = back - kf; ky = (kf + back) / 2
        box("Kitchen", (W - 0.1, kl - 0.04, 0.3), (0, ky, 0.6), m["body"], root, bevel=0.07, seg=4)
        for sx in (-1, 1):
            box("Hatch", (0.03, kl * 0.6, 0.12), (sx * (W / 2 - 0.05), ky, 0.62), m["glass"], root, bevel=0.015)
        box("Top", (W, kl + 0.02, 0.06), (0, ky, 0.79), m["body"], root, bevel=0.03)   # canvas top in body colour, sand piping
        box("TopTrim", (W + 0.02, kl + 0.04, 0.025), (0, ky, 0.755), sand, root, bevel=0.01)
        for sx in (-1, 1):                               # roof rack rails and two fuel cans: reads as a jeep from above
            box("Rack", (0.035, kl - 0.16, 0.035), (sx * 0.36, ky, 0.85), m["chrome"], root)
            box("Jerrycan", (0.16, 0.12, 0.13), (sx * 0.22, back - 0.14, 0.88), material("Olive", rgba(0x6B7A3A), 0.7), root, bevel=0.025)
        _chevron(root, m, front + 0.04, 0.57)
        _dish(root, m, color, cells, 0.82)
    cyl("Spare", 0.15, 0.08, (0, back + 0.03, 0.45), m["tyre"], root, rot=(math.pi / 2, 0, 0), bevel=0.03)
    cyl("SpareHub", 0.06, 0.085, (0, back + 0.03, 0.45), m["chrome"], root, rot=(math.pi / 2, 0, 0))
    return root

KINDS = {"snow": snowcat, "beach": surfvan, "park": tuktuk, "canyon": jeep}
