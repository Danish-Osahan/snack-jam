using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SnackJam.Rules;
using UnityEngine;

namespace SnackJam.Game
{
    /// <summary>
    /// Builds the 3D board for a level from the Blender models in Resources/Models, laid out like the design render
    /// (canvas WorldNew2, art/blender world2): kitchen with pass hatches at the back, loading bays, the lot in its ring
    /// road, the pickup queue at the front.
    /// One lot cell is one world unit. Grid y grows toward the camera (-Z). Models face +Z.
    /// </summary>
    public sealed class BoardView
    {
        public const float TrayGap = 1.05f;
        public const float StandGap = 1.05f;
        /// <summary>World width the design camera shows (Blender ortho 9.2 at 900x1400).</summary>
        public const float DesignWidth = 5.9f;
        /// <summary>Distance from the lot edge to the centre of the ring road trucks drive on.</summary>
        public const float Ring = 0.6f;

        public readonly Transform Root;
        public readonly Dictionary<string, Transform> Trucks = new();
        public readonly List<List<Transform>> StandDishes = new();
        public readonly List<Transform> Stands = new();
        public readonly List<Transform> Trays = new();
        public readonly float LotTop, LotBottom, TrayZ, StandZ, CrowdZ, ViewWidth;
        /// <summary>How far the queue and customers sit below their design spot, into the empty band above the tools.</summary>
        public const float CrowdDrop = 0.7f;
        /// <summary>World size of one lot cell. Small lots get big cells, big lots shrink to fit the screen.</summary>
        public readonly float S;
        /// <summary>Centre line of the ring road: x = ±RingX, z = ±RingZ.</summary>
        public float RingX => level.GridWidth * S / 2 + Ring;
        public float RingZ => LotTop + Ring;
        /// <summary>Centre of the design's board picture; the camera frames this.</summary>
        public readonly Vector3 Focus;
        public readonly Look W;
        /// <summary>Snow piled on snowed-in trucks, by truck id; shown while the truck is still snowed in.</summary>
        public readonly Dictionary<string, GameObject> Snow = new();
        /// <summary>Mystery trucks' tarps, by truck id; removed when the dish is revealed.</summary>
        public readonly Dictionary<string, GameObject> Tarps = new();
        /// <summary>The truck model's own renderers (body and roof dish), hidden while a tarp covers it.</summary>
        public readonly Dictionary<string, Renderer[]> Bodies = new();
        /// <summary>Canyon padlocks on locked trucks, and the keys floating over the trucks that open them, by truck id.</summary>
        public readonly Dictionary<string, GameObject> Locks = new(), Keys = new();
        /// <summary>Key and padlock colours: the n-th locked truck in the level and its key share colour n.</summary>
        static readonly Color32[] LockColors = { new(0xFF, 0xC9, 0x3C, 255), new(0x3E, 0xC1, 0xD3, 255), new(0xFF, 0x6F, 0xA8, 255) };
        /// <summary>Harvest tractors, in level order.</summary>
        public readonly List<Transform> Tractors = new();
        /// <summary>Harbour ferry, its spot at the slip, and the two cars-aboard markers on its deck.</summary>
        public Transform Ferry;
        public Vector3 FerryDock;
        public readonly List<GameObject> FerryDeck = new();
        /// <summary>Park barriers: the arm (pivot at the post) by cell; it swings up when the gate opens.</summary>
        public readonly Dictionary<(int x, int y), Transform> Gates = new();
        Transform water;
        float waterUp;

        readonly LevelDef level;

        /// <summary>Everything that changes between worlds (art/blender/concepts.py WORLDS).</summary>
        public sealed class Look
        {
            public World World;
            public Color32 Sky, Ground, Road, Pave, Paint, Kerb, Dash;
            public bool Day, Planks;
            public string Landmark, Second, Roof, Outfit = "", Vehicle = "truck", Kitchen = "night";
            /// <summary>Dish colours red, yellow, blue, green, purple (hex). Vehicles and 3D dishes take them; Night's are the art's own.</summary>
            public string Palette = "EF476F FFB703 3A86FF 3FAE5A 9B5DE5";
            /// <summary>Decor for the top-left, top-right, bottom-left and bottom-right corners, outside the road.</summary>
            public string[] Props;
        }

        public static Look LookOf(World w) => w switch
        {
            World.Beach => new Look
            {
                World = w, Palette = "FF6B5B FDD138 1CC8C8 A4E152 D27EEB", Day = true, Planks = true,
                Sky = new(0xFF, 0xD2, 0xB0, 255), Ground = new(0xE8, 0xD0, 0xA4, 255), Road = new(0xD2, 0xB4, 0x80, 255),
                Pave = new(0xC7, 0x9A, 0x62, 255), Paint = new(0xFF, 0xFF, 0xFF, 255), Kerb = new(0x9F, 0xD6, 0xD2, 255),
                Dash = new(0xFF, 0xFF, 0xFF, 255),
                Landmark = "sandcastle", Second = "umbrella_red", Roof = "roof_thatch", Outfit = "_beach", Vehicle = "surfvan", Kitchen = "beach",
                Props = new[] { "umbrella_blue", "umbrella_yellow", "palm", "palm" },
            },
            World.Snow => new Look
            {
                World = w, Palette = "C21E45 E8B23A 7EC8F2 1E7A5A 6A3D8F", Day = true,
                // world2.py: bg DDEFF6, ground E6ECF4, ring road 7E8296, asphalt 5C6072 (no kerb), soft marks C9CED8.
                Sky = new(0xDD, 0xEF, 0xF6, 255), Ground = new(0xE6, 0xEC, 0xF4, 255), Road = new(0x7E, 0x82, 0x96, 255),
                Pave = new(0x5C, 0x60, 0x72, 255), Paint = new(0xC9, 0xCE, 0xD8, 255), Kerb = new(0x5C, 0x60, 0x72, 255),
                Dash = new(0xFF, 0xC9, 0x3C, 255),
                Landmark = "snowman", Second = "ice_block", Roof = "roof_snow", Outfit = "_snow", Vehicle = "snowcat", Kitchen = "snow",
                Props = new[] { "pine", "pine", "pine", "pine" },
            },
            World.Park => new Look
            {
                World = w, Palette = "FF6347 FFE45C 6FC1FF 58C45A AD89EE", Day = true,
                Sky = new(0xA8, 0xD8, 0xEE, 255), Ground = new(0x84, 0xB5, 0x6E, 255), Road = new(0x5E, 0x63, 0x70, 255),
                Pave = new(0xB8, 0xB0, 0xA2, 255), Paint = new(0xFF, 0xFF, 0xFF, 255), Kerb = new(0xEE, 0xE8, 0xDC, 255),
                Dash = new(0xFF, 0xD3, 0x6E, 255),
                Landmark = "fountain", Second = "planter", Outfit = "", Vehicle = "tuktuk", Kitchen = "park",
                Props = new[] { "pine", "umbrella_yellow", "pine", "umbrella_red" },
            },
            World.Canyon => new Look
            {
                World = w, Palette = "C0502E D9A23C 4A6FA5 8FA86B 9C5A7E", Day = true,
                // Canyon island (island.py desert): warm sand ground, terracotta paving, cactus and banded red rock.
                Sky = new(0xFF, 0xDD, 0xB8, 255), Ground = new(0xEB, 0xC0, 0x85, 255), Road = new(0xA8, 0x6A, 0x48, 255),
                Pave = new(0xD9, 0x9A, 0x66, 255), Paint = new(0xFF, 0xF3, 0xDF, 255), Kerb = new(0xE2, 0xB4, 0x7A, 255),
                Dash = new(0xFF, 0xF3, 0xDF, 255),
                Landmark = "cactus", Second = "rock_red", Outfit = "_beach", Kitchen = "canyon", Vehicle = "jeep",
                Props = new[] { "cactus", "palm", "rock_red", "cactus" },
            },
            World.Blossom => new Look
            {
                World = w, Palette = "E8577E FFD447 3F6FD8 7CC45E BD8CEA", Day = true,
                // Blossom island (island.py blossom): spring grass, soft grey road, pink kerbs, cherry trees and stone lanterns.
                Sky = new(0xF9, 0xDC, 0xE8, 255), Ground = new(0xB4, 0xD8, 0x8C, 255), Road = new(0x8A, 0x82, 0x96, 255),
                Pave = new(0xEE, 0xE2, 0xD6, 255), Paint = new(0xFF, 0xFF, 0xFF, 255), Kerb = new(0xF2, 0xC6, 0xD6, 255),
                Dash = new(0xFF, 0xFF, 0xFF, 255),
                Landmark = "stone_lantern", Second = "cherry", Kitchen = "blossom", Vehicle = "kei",
                Props = new[] { "cherry", "stone_lantern", "cherry", "cherry" },
            },
            World.Harbour => new Look
            {
                World = w, Palette = "E63B2E FFC72C 1F4E99 2BA88C 724EBD", Day = true,
                // Harbour island (island.py harbor): grey quay stone, dark asphalt, yellow dashes, crates and bollards.
                Sky = new(0xCF, 0xE8, 0xF5, 255), Ground = new(0xBF, 0xC8, 0xD2, 255), Road = new(0x5C, 0x60, 0x72, 255),
                Pave = new(0x9A, 0xA3, 0xB0, 255), Paint = new(0xFF, 0xFF, 0xFF, 255), Kerb = new(0xE6, 0xEC, 0xF0, 255),
                Dash = new(0xFF, 0xC9, 0x3C, 255),
                Landmark = "crates", Second = "bollard", Kitchen = "harbour", Vehicle = "portvan",
                Props = new[] { "crates", "bollard", "lamp_post", "crates" },
            },
            World.Harvest => new Look
            {
                World = w, Palette = "B23A2A F0A030 4C6A9E 8A9A3A 6B2E6B", Day = true,
                // Harvest island (island.py autumn): straw field, dirt road, hay bales and pumpkins.
                Sky = new(0xFF, 0xE6, 0xC0, 255), Ground = new(0xD2, 0xB0, 0x62, 255), Road = new(0x8A, 0x6A, 0x4A, 255),
                Pave = new(0xC9, 0xA8, 0x77, 255), Paint = new(0xFF, 0xF3, 0xDF, 255), Kerb = new(0xE9, 0xC4, 0x6A, 255),
                Dash = new(0xFF, 0xF3, 0xDF, 255),
                Landmark = "hay_bale", Second = "pumpkins", Kitchen = "harvest", Vehicle = "farmtruck",
                Props = new[] { "hay_bale", "pine", "pumpkins", "hay_bale" },
            },
            _ => new Look
            {
                World = w,
                Sky = new(0x3B, 0x35, 0x50, 255), Ground = new(0x2C, 0x27, 0x3C, 255), Road = new(0x37, 0x32, 0x4B, 255),
                Pave = new(0x58, 0x53, 0x72, 255), Paint = new(0xD6, 0xCF, 0xEA, 255), Kerb = new(0xC9, 0xC1, 0xDD, 255),
                Dash = new(0xFF, 0xD3, 0x6E, 255),
                Landmark = "fountain", Second = "planter",
                Props = new[] { "planter", "planter", "lamp_post", "lamp_post" },
            },
        };

        /// <summary>Amber glow under each tray (the last free one warns) and red (all full), by tray index.</summary>
        public readonly List<GameObject> TrayAmber = new(), TrayRed = new(), BayLit = new();
        /// <summary>Dashed slot where Extra Bay would add a tray; tap it to use the booster. Null once used.</summary>
        public Transform ExtraSlot;
        /// <summary>Tray positions are laid out for this many, the ghost slot included, so nothing jumps when it is used.</summary>
        public int TraySlots => Trays.Count + (ExtraSlot != null ? 1 : 0);

        public BoardView(Transform parent, LevelDef level, int trayCount, IReadOnlyList<IReadOnlyList<Dish>> stands, bool extraSlot = false)
        {
            this.level = level;
            W = LookOf(level.World);
            Hues = HuesOf(W);
            DishWorld = level.World == World.Night ? "" : level.World.ToString().ToLower();
            Root = new GameObject("Board").transform;
            Root.SetParent(parent, false);

            S = Mathf.Min(0.85f, 5.5f / level.GridWidth, 7.6f / level.GridHeight); // portrait lots: height is the roomy side
            LotTop = level.GridHeight * S / 2;
            LotBottom = -LotTop;
            TrayZ = LotTop + 2.5f; // room for the ring road between lot and the (long) trays
            StandZ = TrayZ + 2.1f; // a little air between trays and stands: kitchen, trays and lot read as three bands
            CrowdZ = LotBottom - Ring - 2.0f - CrowdDrop; // below the ring road, bubbles clear of the bottom row, dropped into the space above the tools
            var standsW = stands.Count * StandGap;
            ViewWidth = Mathf.Max(DesignWidth, level.GridWidth * S + 3.6f + (level.Ferry != null ? 2.8f : 0), standsW + 1.7f); // lot + ring road both sides + ground past it, near corners included
            // The design picture spans stalls (StandZ + 2.3) to just under the queue (CrowdZ - 0.9).
            Focus = new Vector3(0, 0, (StandZ + 2.3f + CrowdZ + CrowdDrop - 0.9f) / 2); // framing ignores the drop: the board stays put

            Set(standsW);
            Lot();
            if (extraSlot) ExtraSlot = GhostTray();
            for (var i = 0; i < trayCount; i++) AddTray();
            if (ExtraSlot != null) ExtraSlot.position = TrayPos(TraySlots - 1, TraySlots);
            for (var k = 0; k < stands.Count; k++) AddStand(k, stands.Count, stands[k]);
            for (var i = 0; i < level.Trucks.Count; i++) AddTruck($"truck-{i}", level.Trucks[i]);
            Twists();
        }

        /// <summary>Ropes between tied trucks, the ferry at its slip, the tractors.</summary>
        void Twists()
        {
            var k = 0;
            for (var i = 0; i < level.Trucks.Count; i++)
            {
                var j = level.Trucks[i].TiedTo - 1;
                if (j <= i) continue;
                // A rope from roof to roof, a bow in the middle, one colour per pair. Rope sags and swings as they move.
                var c = LockColors[(k++ + 2) % LockColors.Length]; // pink first
                var r = new GameObject("Rope").transform;
                r.SetParent(Root, false);
                var segs = new Transform[Rope.Points - 1];
                for (var n = 0; n < segs.Length; n++) segs[n] = Part(r, PrimitiveType.Cylinder, Vector3.zero, Vector3.one, c, 0.4f).transform;
                var bow = new GameObject("Bow").transform;
                bow.SetParent(r, false);
                bow.localScale = Vector3.one * S * 1.6f;
                Tint(Spawn("bow", bow), c);
                Vector3 Roof(int n) => new(0, 1.15f, -(level.Trucks[n].Length - 1) / 2f);
                r.gameObject.AddComponent<Rope>().Tie(Trucks[$"truck-{i}"], Roof(i), Trucks[$"truck-{j}"], Roof(j), segs, bow, 0.09f * S);
            }
            foreach (var (x, y, f) in level.Tractors)
            {
                var t = Spawn("tractor", Root).transform;
                t.SetLocalPositionAndRotation(Cell(x, y), Facing(f));
                t.localScale = Vector3.one * S;
                Tractors.Add(t);
            }
            if (level.Ferry is { } side)
            {
                // The ring road on that side runs along a quay: water beyond it, the ferry moored bow-up at the slip.
                var sx = side == Rules.Facing.E ? 1 : -1;
                float lo = -RingZ - 0.75f, hi = RingZ - 0.5f; // an inlet beside the lot: ends below the ring road, clear of the queue
                Quad(Root, new Vector3(sx * (RingX + 0.45f + 3), 0.006f, (lo + hi) / 2), new Vector2(6, hi - lo), new Color32(0x4F, 0xA8, 0xD9, 255), 0.85f);
                Quad(Root, new Vector3(sx * (RingX + 0.48f), 0.008f, (lo + hi) / 2), new Vector2(0.06f, hi - lo), new Color32(0xFF, 0xFF, 0xFF, 255));
                FerryDock = new Vector3(sx * (RingX + 0.95f), 0, 0);
                Quad(Root, new Vector3(sx * (RingX + 0.55f), 0.012f, 0), new Vector2(0.3f, 0.7f), W.Kerb); // the slip
                Ferry = Spawn("ferry", Root).transform;
                Ferry.localPosition = FerryDock;
                Ferry.localScale = Vector3.one * 0.6f;
                foreach (var z in new[] { 0.7f, -0.15f })
                    FerryDeck.Add(Part(Ferry, PrimitiveType.Cube, new Vector3(0, 0.42f, z), new Vector3(0.6f, 0.26f, 0.62f), new Color32(0xFF, 0xF6, 0xE6, 255), 0.4f));
            }
        }

        public Vector3 Cell(int x, int y) =>
            new((x - (level.GridWidth - 1) / 2f) * S, 0, ((level.GridHeight - 1) / 2f - y) * S);

        /// <summary>Scale of a truck parked on a tray: long trucks shrink more so they fit.</summary>
        public static float ParkedScale(int length) => length >= 3 ? 0.5f : length == 2 ? 0.66f : 0.72f;

        public static Quaternion Facing(Facing f) => Quaternion.Euler(0, f switch
        {
            Rules.Facing.N => 0,
            Rules.Facing.E => 90,
            Rules.Facing.S => 180,
            _ => 270,
        }, 0);

        /// <summary>People stand upright and face the camera, turned by <paramref name="turn"/> degrees (positive = to their left).</summary>
        public static Quaternion FaceCamera(float turn) => Quaternion.Euler(0, 180 + turn, 0); // upright, as in the render

        public Vector3 TrayPos(int i, int count) => new((i - (count - 1) / 2f) * TrayGap, 0, TrayZ);

        /// <summary>Servings shown on a conveyor: the one on the pickup plate and the next 3 riding behind it.</summary>
        public const int OnBelt = 4;
        /// <summary>Snow glows a touch so it stays white in shade, like the render's soft bounce light.</summary>
        const float Bright = 0.3f;

        /// <summary>World position of serving <paramref name="step"/> on conveyor <paramref name="k"/> (0 = pickup plate).</summary>
        public Vector3 StepPos(int k, int step) => Stands[k].TransformPoint(StepPos(step));

        /// <summary>Inside the hatch behind the top step: where new servings come out of the kitchen from.</summary>
        public Vector3 HatchPos(int k) => Stands[k].TransformPoint(StepPos(OnBelt - 1) + new Vector3(0, 0, 0.45f));

        static Vector3 StepPos(int step) =>
            new Vector3(0, 0.14f + Mathf.Min(step, OnBelt - 1) * 0.3f, -1.05f + Mathf.Min(step, OnBelt - 1) * 0.2f);

        /// <summary>Size of a serving on the conveyor: the one to pick up is big, as in the design.</summary>
        public static float DishScale(int step) => step == 0 ? 2.4f : 1.62f; // the serving to pick up reads first (SJ-35); render had 2.1

        /// <summary>Covered cloches at the back of each conveyor: shown while more servings wait than fit on the belt.</summary>
        public readonly List<GameObject> Cloches = new();

        /// <summary>Each conveyor's belt; it runs for a moment whenever its servings move up.</summary>
        public readonly List<Belt> Belts = new();

        /// <summary>Capacity beads on each truck's roof, by truck id: gold once a serving is loaded.</summary>
        public readonly Dictionary<string, List<GameObject>> Beads = new();

        public void SetFill(string id, int filled)
        {
            if (!Beads.TryGetValue(id, out var b)) return;
            for (var i = 0; i < b.Count; i++)
                Paint(b[i], i < filled ? new Color32(0xFF, 0xD2, 0x3F, 255) : new Color32(0xF4, 0xEE, 0xE2, 255), 0.3f, i < filled ? 1.2f : 0);
        }

        public void AddTray()
        {
            var t = new GameObject("Bay").transform;
            t.SetParent(Root, false);
            BayPaint(t);
            var white = new Color32(0xFF, 0xFF, 0xFF, 255);
            foreach (var sx in new[] { -1, 1 }) // chevron pointing in, toward the kitchen
                Part(t, PrimitiveType.Cube, new Vector3(sx * 0.09f, 0.152f, -0.38f), new Vector3(0.26f, 0.01f, 0.06f), white, 0.3f).transform.localRotation = Quaternion.Euler(0, sx * 35, 0);
            Part(t, PrimitiveType.Cube, new Vector3(0, 0.18f, 0.46f), new Vector3(0.5f, 0.07f, 0.1f), new Color32(0x2B, 0x2F, 0x3A, 255), 0.3f); // wheel stop
            Part(t, PrimitiveType.Cylinder, new Vector3(0, 0.152f, 0.1f), new Vector3(0.34f, 0.005f, 0.34f), white, 0.3f); // number disc (the number is a HUD label)
            var lit = new GameObject("KerbLit"); // a truck is filling here: the kerb glows warm all round it
            lit.transform.SetParent(t, false);
            Rounded(lit.transform, 0.04f, 0.141f, 0.965f, 1.425f, 0.14f, new Color32(0xFF, 0xC4, 0x6B, 255), 2f);
            lit.SetActive(false);
            BayLit.Add(lit);
            TrayAmber.Add(Glow(t, new Color32(0x8E, 0x74, 0x52, 255), 0f)); // last free tray: a dark amber base; the warm kitchen lights lift it to a soft amber, quieter than a filling bay's kerb
            TrayRed.Add(Glow(t, new Color32(0xFF, 0x3B, 0x3B, 255)));
            Trays.Add(t);
            for (var i = 0; i < Trays.Count; i++) Trays[i].position = TrayPos(i, TraySlots);
        }

        /// <summary>
        /// A bay's slice of the concrete apron and its kerbed pad: a raised slab with a white rounded kerb (canvas board 52,
        /// design A, art/blender/world_render.py BAYS=A). The extra bay's pad is paler, as it is closed.
        /// </summary>
        void BayPaint(Transform t, bool closed = false)
        {
            var apron = Color32.Lerp(W.Pave, new Color32(0xFF, 0xFF, 0xFF, 255), W.Day ? 0.75f : 0.15f); // night: barely lighter than the lot, no glare
            Part(t, PrimitiveType.Cube, new Vector3(0, 0.02f, 0), new Vector3(TrayGap + 0.01f, 0.04f, 1.9f), apron, 0.15f);
            Rounded(t, 0.04f, 0.14f, 0.96f, 1.42f, 0.14f, Color32.Lerp(apron, new Color32(0xFF, 0xFF, 0xFF, 255), 0.8f));
            var pad = Color32.Lerp(W.Pave, apron, W.Day ? 0.6f : 0.5f); // winter: B9C2D2 between asphalt and concrete
            Rounded(t, 0.05f, 0.15f, 0.82f, 1.28f, 0.1f, closed ? Color32.Lerp(pad, apron, 0.8f) : pad);
        }

        /// <summary>A slab with rounded corners from y0 to y1: two crossed boxes and a post in each corner.</summary>
        static void Rounded(Transform t, float y0, float y1, float w, float d, float r, Color32 c, float glow = 0)
        {
            var h = y1 - y0; var y = (y0 + y1) / 2;
            Part(t, PrimitiveType.Cube, new Vector3(0, y, 0), new Vector3(w - 2 * r, h, d), c, 0.2f, glow);
            Part(t, PrimitiveType.Cube, new Vector3(0, y, 0), new Vector3(w, h, d - 2 * r), c, 0.2f, glow);
            foreach (var sx in new[] { -1, 1 })
            foreach (var sz in new[] { -1, 1 })
                Part(t, PrimitiveType.Cylinder, new Vector3(sx * (w / 2 - r), y, sz * (d / 2 - r)), new Vector3(2 * r, h / 2, 2 * r), c, 0.2f, glow);
        }

        static GameObject Glow(Transform tray, Color32 c, float glow = 1.6f)
        {
            var g = Part(tray, PrimitiveType.Cube, new Vector3(0, 0.151f, 0), new Vector3(0.8f, 0.004f, 1.26f), c, 0.2f, glow); // under the number disc
            g.SetActive(false);
            return g;
        }

        /// <summary>A dashed outline on the ground where Extra Bay adds a tray, with a collider so it can be tapped.</summary>
        Transform GhostTray()
        {
            var g = new GameObject("ExtraSlot").transform;
            g.SetParent(Root, false);
            const float w = 0.86f, d = 1.4f;
            BayPaint(g, true);
            var gold = new Color32(0xFF, 0xC9, 0x3C, 255);
            Part(g, PrimitiveType.Cube, new Vector3(0, 0.66f, -0.64f), new Vector3(0.2f, 0.16f, 0.06f), gold, 0.5f); // padlock: body and shackle
            foreach (var sx in new[] { -1, 1 })
                Part(g, PrimitiveType.Cube, new Vector3(sx * 0.055f, 0.78f, -0.64f), new Vector3(0.03f, 0.1f, 0.03f), new Color32(0x9A, 0xA3, 0xB5, 255), 0.6f);
            Part(g, PrimitiveType.Cube, new Vector3(0, 0.83f, -0.64f), new Vector3(0.14f, 0.03f, 0.03f), new Color32(0x9A, 0xA3, 0xB5, 255), 0.6f);
            foreach (var sx in new[] { -1, 1 })
                Part(g, PrimitiveType.Cylinder, new Vector3(sx * 0.42f, 0.26f, -0.62f), new Vector3(0.12f, 0.225f, 0.12f), new Color32(0xFF, 0xC9, 0x3C, 255), 0.4f);
            Part(g, PrimitiveType.Cylinder, new Vector3(0, 0.38f, -0.62f), new Vector3(0.03f, 0.42f, 0.03f), new Color32(0xEF, 0x47, 0x6F, 255), 0.4f)
                .transform.localRotation = Quaternion.Euler(0, 0, 90);
            var col = g.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(w, 0.3f, d);
            col.center = new Vector3(0, 0.15f, 0);
            return g;
        }

        void AddStand(int k, int count, IReadOnlyList<Dish> dishes)
        {
            var s = new GameObject($"Conveyor_{k}").transform;
            s.SetParent(Root, false);
            s.localPosition = new Vector3((k - (count - 1) / 2f) * StandGap, 0, StandZ);
            Stands.Add(s);
            Conveyor(s);
            var list = new List<Transform>();
            for (var i = 0; i < dishes.Count; i++)
            {
                var d = DishModel(dishes[i], s, true);
                d.position = StepPos(k, i);
                d.gameObject.SetActive(i < OnBelt);
                list.Add(d);
            }
            StandDishes.Add(list);
        }

        /// <summary>
        /// Conveyor pass (concepts.py counter): a dark belt between steel rails runs toward the trays; the front serving
        /// waits on a glowing pickup plate at the belt end, the rest wait as covered cloches at the start.
        /// </summary>
        /// <summary>
        /// Kitchen pass: the serving to pick up waits big on a lit counter at the front, nearest the bays; the next ones
        /// wait on a stepped shelf that climbs back to the hatch, each step high enough to clear the one in front from the
        /// game camera, so the queue reads in order and nothing overlaps. Stand at StandZ, building front at -0.3.
        /// </summary>
        void Conveyor(Transform s)
        {
            var cream = new Color32(0xFF, 0xF3, 0xDF, 255);
            var wood = new Color32(0x8C, 0x5A, 0x3C, 255);
            Part(s, PrimitiveType.Cube, new Vector3(0, 0.98f, -0.31f), new Vector3(0.82f, 0.72f, 0.06f), new Color32(0x6B, 0x4A, 0x33, 255), 0.2f, 0.6f); // hatch
            for (var i = 0; i < 6; i++)
                Part(s, PrimitiveType.Cube, new Vector3(-0.46f + 0.92f / 6 * (i + 0.5f), 1.4f, -0.5f), new Vector3(0.155f, 0.025f, 0.42f),
                    i % 2 == 0 ? new Color32(0xEF, 0x47, 0x6F, 255) : cream, 0.3f).transform.localRotation = Quaternion.Euler(20, 0, 0);
            for (var m = 1; m < OnBelt; m++) // shelf steps, from the ground up to under each waiting serving
            {
                var top = StepPos(m);
                Part(s, PrimitiveType.Cube, new Vector3(0, top.y / 2, top.z), new Vector3(0.74f, top.y, 0.2f), cream, 0.2f);
                Part(s, PrimitiveType.Cube, new Vector3(0, top.y - 0.015f, top.z - 0.005f), new Vector3(0.78f, 0.03f, 0.22f), wood, 0.3f);
            }
            var pick = StepPos(0);
            Part(s, PrimitiveType.Cube, new Vector3(0, pick.y / 2, pick.z), new Vector3(0.86f, pick.y, 0.42f), wood, 0.3f); // pickup counter
            Part(s, PrimitiveType.Cylinder, new Vector3(0, pick.y + 0.004f, pick.z), new Vector3(0.84f, 0.004f, 0.84f), new Color32(0xFF, 0xE5, 0x8A, 255), 0.3f, 3f);
            Part(s, PrimitiveType.Cylinder, new Vector3(0, pick.y + 0.008f, pick.z), new Vector3(0.6f, 0.006f, 0.6f), new Color32(0xF4, 0xEE, 0xE2, 255), 0.4f);
            Belts.Add(s.gameObject.AddComponent<Belt>()); // no slats: Kick() is a no-op, kept for the game's call
            var cloches = new GameObject("Cloches"); // more servings waiting inside than fit on the shelf
            cloches.transform.SetParent(s, false);
            for (var k = 0; k < 2; k++)
                Part(cloches.transform, PrimitiveType.Sphere, new Vector3(-0.2f + k * 0.4f, 1.1f, -0.36f), new Vector3(0.16f, 0.12f, 0.16f), new Color32(0xD8, 0xDE, 0xE8, 255), 0.75f);
            Cloches.Add(cloches);
        }

        static GameObject Part(Transform parent, PrimitiveType type, Vector3 at, Vector3 size, Color32 c, float smooth, float glow = 0)
        {
            var go = GameObject.CreatePrimitive(type);
            Kill(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = size;
            Paint(go, c, smooth, glow);
            return go;
        }

        /// <summary>One serving: two plates side by side, like the renders.</summary>
        public static Transform DishModel(Dish dish, Transform parent, bool single = false)
        {
            var root = new GameObject($"Dish_{dish.Name()}").transform;
            root.SetParent(parent, false);
            foreach (var x in single ? new[] { 0f } : new[] { -0.2f, 0.2f })
            {
                var p = Spawn($"dish_{dish.Name()}", root).transform;
                p.localPosition = new Vector3(x, 0, 0);
                p.localScale = Vector3.one * 1.05f;
            }
            return root;
        }

        void AddTruck(string id, TruckDef t)
        {
            var model = $"{W.Vehicle}_{t.Color.Name()}" + t.Length switch { 1 => "", 2 => "_long", _ => "_xl" };
            var go = Spawn(model, Root);
            go.name = id;
            Bodies[id] = go.GetComponentsInChildren<Renderer>();
            go.transform.SetPositionAndRotation(Cell(t.X, t.Y), Facing(t.Facing));
            go.transform.localScale = Vector3.one * S;
            // Tap target: the truck's footprint, a little taller than the body.
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.45f, -(t.Length - 1) / 2f);
            col.size = new Vector3(0.9f, 0.9f, 0.9f + (t.Length - 1));
            Trucks[id] = go.transform;
            Style(go, Rewards.Worn, model);
            go.AddComponent<Exhaust>().Length = t.Length;
            // Soft contact shadow: grounds the truck the way ambient occlusion does in the renders.
            var blob = GameObject.CreatePrimitive(PrimitiveType.Quad);
            blob.name = "Contact";
            Kill(blob.GetComponent<Collider>());
            blob.transform.SetParent(go.transform, false);
            blob.transform.localPosition = new Vector3(0, 0.012f, -(t.Length - 1) / 2f);
            blob.transform.localRotation = Quaternion.Euler(90, 0, 0);
            blob.transform.localScale = new Vector3(1.25f, t.Length + 0.35f, 1);
            blob.GetComponent<Renderer>().sharedMaterial = ContactMaterial();
            blob.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // Capacity beads in an arc round the back of the roof plate (snackjam_v2.py truck4, concepts.py beads).
            var py = t.Length switch { 1 => 0.27f, 2 => 0.66f, _ => 1.16f };
            var br = (t.Length == 1 ? 0.2f : 0.28f) + 0.07f;
            var beads = new List<GameObject>();
            for (var k = 0; k < t.Capacity; k++)
            {
                var a = Mathf.PI / 2 + (k - (t.Capacity - 1) / 2f) * 0.62f;
                beads.Add(Part(go.transform, PrimitiveType.Sphere, new Vector3(Mathf.Cos(a) * br, 0.93f, -(py + Mathf.Sin(a) * br)), Vector3.one * 0.17f, Color.white, 0.3f));
            }
            Beads[id] = beads;
            SetFill(id, 0);
            // A big white chevron on the cab roof: the way this truck drives, readable on the biggest lots.
            var cz = t.Length == 1 ? 0.33f : 0.22f;
            foreach (var sx in new[] { -1, 1 })
            {
                var bar = Part(go.transform, PrimitiveType.Cube, new Vector3(sx * 0.1f, 0.97f, cz - 0.1f), new Vector3(0.3f, 0.035f, 0.08f), new Color32(0xFF, 0xFF, 0xFF, 255), 0.4f);
                bar.transform.localRotation = Quaternion.Euler(0, sx * 45, 0);
            }
            if (t.Frozen > 0)
            {
                // Lumpy snow: uneven mounds on the roof, drifts down the sides and against nose and tail, icicles.
                var cap = new GameObject("Snow");
                cap.transform.SetParent(go.transform, false);
                var snow = new Color32(0xF4, 0xF8, 0xFF, 255);
                var ice = new Color32(0xC8, 0xE6, 0xFA, 255);
                var mid = -(t.Length - 1) / 2f;
                var rnd = new System.Random(id.GetHashCode());
                float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
                // A blanket under the dish plate, then mounds along both roof edges so the dish still pokes out.
                Part(cap.transform, PrimitiveType.Sphere, new Vector3(0, 0.83f, mid), new Vector3(0.96f, 0.16f, 0.96f * t.Length), snow, 0.3f, Bright);
                for (var k = 0; k < 4 * t.Length; k++)
                    Part(cap.transform, PrimitiveType.Sphere, new Vector3((k % 2 * 2 - 1) * R(0.24f, 0.34f), R(0.9f, 0.96f), mid + ((k / 2 + 0.5f) / (2 * t.Length) - 0.5f) * 0.9f * t.Length + R(-0.1f, 0.1f)),
                        new Vector3(R(0.3f, 0.42f), R(0.2f, 0.3f), R(0.4f, 0.55f)), snow, 0.3f, Bright);
                foreach (var sx in new[] { -1, 1 })
                    for (var k = 0; k < 2 * t.Length; k++)
                    {
                        var z = mid + ((k + 0.5f) / (2 * t.Length) - 0.5f) * 0.9f * t.Length;
                        Part(cap.transform, PrimitiveType.Sphere, new Vector3(sx * 0.46f, R(0.05f, 0.12f), z), new Vector3(R(0.2f, 0.3f), R(0.24f, 0.38f), R(0.4f, 0.55f)), snow, 0.3f, Bright);
                        if (k % 2 == 0)
                            Part(cap.transform, PrimitiveType.Capsule, new Vector3(sx * 0.44f, 0.72f, z + R(-0.1f, 0.1f)), new Vector3(0.035f, R(0.06f, 0.1f), 0.035f), ice, 0.8f);
                    }
                foreach (var z in new[] { 0.55f, -(t.Length - 1) - 0.55f })
                    Part(cap.transform, PrimitiveType.Sphere, new Vector3(R(-0.1f, 0.1f), 0.06f, z), new Vector3(R(0.75f, 0.95f), R(0.26f, 0.36f), 0.4f), snow, 0.3f, Bright);
                Snow[id] = cap;
            }
            if (t.Hidden)
            {
                // Mystery truck: a tied-down tarp hides its colour (its dish) until its road is clear.
                var tarp = new GameObject("Tarp");
                tarp.transform.SetParent(go.transform, false);
                var mid = -(t.Length - 1) / 2f;
                var cloth = new Color32(0x8A, 0x78, 0x5C, 255); // khaki canvas: no dish colour can be read through it
                var strap = new Color32(0x4E, 0x42, 0x36, 255);
                Part(tarp.transform, PrimitiveType.Cube, new Vector3(0, 0.5f, mid), new Vector3(0.9f, 0.78f, 0.92f * t.Length), cloth, 0.15f);
                Part(tarp.transform, PrimitiveType.Sphere, new Vector3(0, 0.88f, mid), new Vector3(0.88f, 0.2f, 0.9f * t.Length), cloth, 0.15f);
                for (var k = 0; k < t.Length; k++)
                    Part(tarp.transform, PrimitiveType.Cube, new Vector3(0, 0.55f, mid + (k - (t.Length - 1) / 2f) * 0.9f), new Vector3(0.93f, 0.84f, 0.07f), strap, 0.2f);
                foreach (var sx in new[] { -0.4f, 0.4f })
                foreach (var z in new[] { 0.22f, -(t.Length - 1) - 0.22f })
                    Part(tarp.transform, PrimitiveType.Sphere, new Vector3(sx, 0.13f, z), new Vector3(0.12f, 0.26f, 0.26f), new Color32(0x26, 0x24, 0x2C, 255), 0.4f);
                foreach (var r in Bodies[id]) r.enabled = false;
                Tarps[id] = tarp;
            }
            var index = int.Parse(id.Substring(id.LastIndexOf('-') + 1));
            var locked = level.Trucks.Where(o => o.LockedBy > 0).ToList();
            if (t.LockedBy > 0)
            {
                // A big padlock standing on the roof, facing the camera, in its key's colour.
                var c = LockColors[locked.IndexOf(t) % LockColors.Length];
                var lk = new GameObject("Padlock").transform;
                lk.SetParent(go.transform, false);
                lk.localPosition = new Vector3(0, 1.0f, -(t.Length - 1) / 2f);
                                lk.localScale = Vector3.one * 1.5f;
                Tint(Spawn("padlock", lk), c);
                Locks[id] = lk.gameObject;
            }
            var opens = locked.FindIndex(o => o.LockedBy == index + 1);
            if (opens >= 0)
            {
                // The key it carries floats over the roof, turning, in the colour of the padlock it opens.
                var c = LockColors[opens % LockColors.Length];
                var key = new GameObject("Key").transform;
                key.SetParent(go.transform, false);
                key.localPosition = new Vector3(0, 1.5f, -(t.Length - 1) / 2f);
                key.localScale = Vector3.one * 1.3f;
                Tint(Spawn("lockkey", key), c);
                Keys[id] = key.gameObject;
            }
        }

        /// <summary>Everything that is not played with: plaza, kitchen building, corner props, chefs.</summary>
        void Set(float standsW)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Plane);
            g.name = "Plaza";
            g.transform.SetParent(Root, false);
            g.transform.localScale = new Vector3(6, 1, 6);
            Paint(g, W.Ground, 0.1f); // night is darker than the design bg: exposure lifts it back
            Kill(g.GetComponent<Collider>());

            // Kitchen building behind the passes (canvas WorldNew2); its chimney steams.
            var kitchen = Spawn($"kitchen_{W.Kitchen}", Root).transform;
            kitchen.localPosition = new Vector3(0, 0, StandZ - 0.3f);
            kitchen.localRotation = Quaternion.Euler(0, 180, 0);
            kitchen.localScale = new Vector3(Mathf.Max(1, (standsW + 0.6f) / 5.6f), 1, 1);
            steam.Add(kitchen.TransformPoint(new Vector3(-2.2f, 2.1f, -0.9f)));

            // Decor stays outside the road: the bottom corners beside the queue, the top corners beside the trays.
            var corners = new[]
            {
                new Vector3(-(RingX + 0.5f), 0, TrayZ + 0.5f), new Vector3(RingX + 0.55f, 0, TrayZ + 0.7f),
                new Vector3(-(RingX + 0.65f), 0, CrowdZ + 1.2f), new Vector3(RingX + 0.65f, 0, CrowdZ + 1.4f),
            };
            for (var i = 0; i < 4; i++)
            {
                var p = corners[i];
                if (i >= 2 && level.Ferry is { } fs && (fs == Rules.Facing.E) == (i == 3)) continue; // that corner is water
                var prop = Spawn(W.Props[i], Root).transform;
                prop.localPosition = p;
                if (W.Props[i].StartsWith("umbrella")) prop.localScale = Vector3.one * 0.75f;
                if (W.Props[i] == "lamp_post") Glow(p + Vector3.up * 1.75f, 3.2f, 1.4f);
                if (!W.Day && i < 2) Glow(new Vector3(p.x, 1.75f, LotTop + Ring), 3.2f, 1.0f);
            }
            foreach (var sx in new[] { -1, 1 })
                Spawn("lamp_post", Root).transform.localPosition = new Vector3(sx * (RingX + 0.1f), 0, TrayZ - 0.9f);
            Extras();
            Root.gameObject.AddComponent<Steam>().At = steam;

        }

        /// <summary>Warm point light, standing in for the render's lamp and lantern lights.</summary>
        void Glow(Vector3 at, float range, float intensity)
        {
            var l = new GameObject("Glow").AddComponent<Light>();
            l.transform.SetParent(Root, false);
            l.transform.position = at;
            l.type = LightType.Point;
            l.color = new Color(1f, 0.75f, 0.45f);
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
        }

        /// <summary>
        /// Parking lot (layout C): a paved plaza with a painted bay under each starting truck and a dot on every free
        /// cell, wrapped in a ring road the trucks drive out onto, plus a road along the top that runs past the trays
        /// and off both sides of the screen. Blocked cells hold the world's landmarks. Tide levels get a sea strip.
        /// </summary>
        void Lot()
        {
            var lot = new GameObject("Lot").transform;
            lot.SetParent(Root, false);
            var w = level.GridWidth * S;
            var h = level.GridHeight * S;
            float rx = RingX, rz = RingZ;
            Quad(lot, new Vector3(0, 0.004f, 0), new Vector2(2 * rx + 0.9f, 2 * rz + 0.9f), W.Road);
            Quad(lot, new Vector3(0, 0.004f, rz), new Vector2(ViewWidth + 6, 0.9f), W.Road); // top road, off both sides
            Quad(lot, new Vector3(0, 0.01f, 0), new Vector2(w + 0.3f, h + 0.3f), W.Kerb);
            Quad(lot, new Vector3(0, 0.014f, 0), new Vector2(w + 0.16f, h + 0.16f), W.Pave);
            if (W.Planks)
                for (var z = -h / 2 + 0.3f; z < h / 2; z += 0.3f)
                    Quad(lot, new Vector3(0, 0.016f, z), new Vector2(w + 0.1f, 0.02f), new Color32(0x9A, 0x74, 0x44, 255));
            // Soft painted cross on every cell corner (world2.py): a parking grid that never leaves stray lines.
            for (var y = 0; y <= level.GridHeight; y++)
            for (var x = 0; x <= level.GridWidth; x++)
            {
                var c = new Vector3((x - level.GridWidth / 2f) * S, 0.018f, (level.GridHeight / 2f - y) * S);
                Quad(lot, c, new Vector2(0.2f, 0.03f), W.Paint);
                Quad(lot, c, new Vector2(0.03f, 0.2f), W.Paint);
            }
            // Dashed centre line round the ring and along the top road.
            for (var x = -(ViewWidth / 2 + 3); x < ViewWidth / 2 + 3; x += 0.6f)
            {
                Quad(lot, new Vector3(x, 0.012f, rz), new Vector2(0.28f, 0.05f), W.Dash);
                if (Mathf.Abs(x) < rx) Quad(lot, new Vector3(x, 0.012f, -rz), new Vector2(0.28f, 0.05f), W.Dash);
            }
            for (var z = -rz + 0.3f; z < rz; z += 0.6f)
            foreach (var x in new[] { -rx, rx })
                Quad(lot, new Vector3(x, 0.012f, z), new Vector2(0.05f, 0.28f), W.Dash);

            for (var i = 0; i < level.Blockers.Count; i++)
            {
                var (x, y) = level.Blockers[i];
                var model = i == 0 ? W.Landmark : W.Second;
                var b = Spawn(model, Root).transform;
                b.localPosition = Cell(x, y) + Vector3.up * 0.02f;
                b.localScale = Vector3.one * S * (model.StartsWith("umbrella") ? 0.6f : model == "fountain" ? 1.2f : 1.05f);
            }

            foreach (var (gx, gy, _) in level.Gates)
            {
                // Park barrier: a post on the cell's left and a red-and-white arm across it.
                var at = Cell(gx, gy);
                Part(Root, PrimitiveType.Cube, at + new Vector3(-0.42f * S, 0.36f * S, 0), new Vector3(0.18f, 0.72f, 0.18f) * S, new Color32(0x3A, 0x34, 0x4C, 255), 0.3f);
                var arm = new GameObject("Gate").transform;
                arm.SetParent(Root, false);
                arm.localPosition = at + new Vector3(-0.42f * S, 0.62f * S, 0);
                for (var k = 0; k < 5; k++)
                    Part(arm, PrimitiveType.Cube, new Vector3((0.11f + k * 0.18f) * S, 0, 0), new Vector3(0.18f, 0.16f, 0.16f) * S,
                        k % 2 == 0 ? new Color32(0xE8, 0x45, 0x3C, 255) : new Color32(0xFF, 0xFF, 0xFF, 255), 0.4f);
                Gates[(gx, gy)] = arm;
            }

            if (level.TideRows > 0)
            {
                // Wet sand marks the rows the tide covers; the water rises over them while the tide is in.
                var r = level.TideRows;
                var z = (Cell(0, level.GridHeight - r).z + Cell(0, level.GridHeight - 1).z) / 2;
                Quad(lot, new Vector3(0, 0.017f, z), new Vector2(w + 0.16f, r * S), new Color32(0x86, 0x6A, 0x4A, 255));
                water = new GameObject("Tide").transform;
                water.SetParent(Root, false);
                water.localPosition = new Vector3(0, -0.05f, z);
                Quad(water, Vector3.zero, new Vector2(w + 0.4f, r * S + 0.1f), new Color32(0x4F, 0xC3, 0xD9, 255), 0.85f, 0.25f);
                Quad(water, new Vector3(0, 0.003f, r * S / 2 + 0.03f), new Vector2(w + 0.4f, 0.07f), new Color32(0xFF, 0xFF, 0xFF, 255));
            }
        }

        /// <summary>Glowing chevrons along a road path: where the tapped truck is going. Caller destroys it.</summary>
        public Transform Route(List<Vector3> pts)
        {
            var r = new GameObject("Route").transform;
            r.SetParent(Root, false);
            for (var i = 1; i < pts.Count; i++)
            {
                var a = pts[i - 1];
                var d = pts[i] - a;
                d.y = 0;
                var n = Mathf.Max(1, (int)(d.magnitude / 0.32f));
                var yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                var fwd = d.normalized;
                var right = new Vector3(fwd.z, 0, -fwd.x);
                for (var k = 0; k < n; k++)
                {
                    var p = a + d * ((k + 0.5f) / n);
                    foreach (var s in new[] { -1, 1 })
                    {
                        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                        Kill(q.GetComponent<Collider>());
                        q.transform.SetParent(r, false);
                        q.transform.SetLocalPositionAndRotation(new Vector3(p.x, 0.03f, p.z) - fwd * 0.04f + right * (s * 0.045f),
                            Quaternion.Euler(0, yaw - s * 40, 0) * Quaternion.Euler(90, 0, 0));
                        q.transform.localScale = new Vector3(0.035f, 0.14f, 1);
                        Paint(q, new Color32(0xFF, 0xFF, 0xFF, 255), 0.3f, 1.6f);
                    }
                }
            }
            return r;
        }

        /// <summary>Lift the tide water over its rows (in) or sink it under the paving (out), easing each frame.</summary>
        public void Tide(bool tideIn)
        {
            if (water == null) return;
            waterUp = Mathf.MoveTowards(waterUp, tideIn ? 1 : 0, Time.deltaTime * 1.5f);
            var p = water.localPosition;
            water.localPosition = new Vector3(p.x, Mathf.Lerp(-0.05f, 0.06f, waterUp) + Mathf.Sin(Time.time * 2) * 0.008f * waterUp, p.z);
        }

        /// <summary>World extras: snow banks and falling snow, or the sea along the bottom of the beach.</summary>
        void Extras()
        {
            if (W.World == World.Snow)
            {
                var rnd = new System.Random(21);
                float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
                void Lump(Vector3 at, float r, float flat) =>
                    Part(Root, PrimitiveType.Sphere, at, new Vector3(2 * r, 2 * r * flat, 2 * r), new Color32(0xF4, 0xF8, 0xFF, 255), 0.3f, Bright);
                for (var z = -RingZ - 0.2f; z < RingZ + 0.3f; z += 0.32f)
                foreach (var sx in new[] { -1, 1 })
                    Lump(new Vector3(sx * (RingX + 0.5f + R(0, 0.08f)), 0, z), R(0.22f, 0.32f), 0.5f);
                for (var x = -RingX - 0.3f; x < RingX + 0.3f; x += 0.36f)
                    Lump(new Vector3(x, 0, -RingZ - 0.5f - R(0, 0.06f)), R(0.16f, 0.22f), 0.3f);
                new GameObject("Snowfall").AddComponent<Snowfall>().transform.SetParent(Root, false);
            }
            if (W.World == World.Beach)
            {
                var z = CrowdZ - 1.1f;
                Quad(Root, new Vector3(0, 0.006f, z - 3), new Vector2(ViewWidth + 6, 6), new Color32(0x4F, 0xC3, 0xD9, 255), 0.85f);
                Quad(Root, new Vector3(0, 0.008f, z), new Vector2(ViewWidth + 6, 0.12f), new Color32(0xFF, 0xFF, 0xFF, 255));
            }
        }

        static void Quad(Transform parent, Vector3 pos, Vector2 size, Color32 c, float smooth = 0.12f, float glow = 0)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.transform.SetParent(parent, false);
            q.transform.SetLocalPositionAndRotation(pos, Quaternion.Euler(90, 0, 0));
            q.transform.localScale = new Vector3(size.x, size.y, 1);
            Paint(q, c, smooth, glow);
            Kill(q.GetComponent<Collider>());
        }

        /// <summary>Destroy that also works outside play mode (edit-mode captures).</summary>
        public static void Kill(Object o)
        {
            if (Application.isPlaying) Object.Destroy(o);
            else Object.DestroyImmediate(o);
        }

        static readonly Dictionary<(Color32, float, float), Material> Paints = new();

        public static void Paint(GameObject go, Color32 c, float smooth = 0.12f, float glow = 0)
        {
            if (!Paints.TryGetValue((c, smooth, glow), out var m))
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = c };
                m.SetFloat("_Smoothness", smooth);
                if (glow > 0)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", ((Color)c).linear * glow);
                }
                Paints[(c, smooth, glow)] = m;
            }
            go.GetComponent<Renderer>().sharedMaterial = m;
        }

        static readonly HashSet<Material> Lit = new();
        readonly List<Vector3> steam = new();
        static Material contact;

        /// <summary>A soft dark rounded-rectangle blob (alpha falls off toward the edges), drawn unlit and blended.</summary>
        static Material ContactMaterial()
        {
            if (contact != null) return contact;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (var y = 0; y < n; y++)
            for (var x = 0; x < n; x++)
            {
                float dx = Mathf.Abs(x - (n - 1) / 2f) / (n / 2f), dy = Mathf.Abs(y - (n - 1) / 2f) / (n / 2f);
                var d = Mathf.Pow(Mathf.Pow(dx, 4) + Mathf.Pow(dy, 4), 0.25f); // squircle distance
                tex.SetPixel(x, y, new Color(0.08f, 0.06f, 0.14f, Mathf.Clamp01((1 - d) / 0.45f) * 0.55f));
            }
            tex.Apply();
            contact = new Material(Shader.Find("Sprites/Default")) { mainTexture = tex, renderQueue = 2900 };
            return contact;
        }

        /// <summary>
        /// The fleet's style kit (art/blender/liveries.py) on a truck, in the truck's own space. Only the Night Market's food
        /// trucks have kits so far; other vehicles and Classic wear none.
        /// </summary>
        public static void Style(GameObject truck, string style, string model)
        {
            var old = truck.transform.Find("Kit");
            if (old) Object.Destroy(old.gameObject);
            if (style == "classic" || !model.StartsWith("truck_")) return;
            var kit = Spawn($"kit_{style}" + (model.EndsWith("_xl") ? "_xl" : model.EndsWith("_long") ? "_long" : ""), truck.transform);
            kit.name = "Kit";
            foreach (var t in kit.GetComponentsInChildren<Transform>()) t.gameObject.layer = truck.layer;
        }

        /// <summary>Colours a model's white "Tint" parts (padlock body, key).</summary>
        static void Tint(GameObject go, Color c)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var ms = r.materials;
                foreach (var m in ms) if (m.name.StartsWith("Tint")) m.color = c;
            }
        }

        /// <summary>The current world's dish colours by name. Vehicles and 3D dishes spawned from now on wear them.</summary>
        public static Dictionary<string, Color32> Hues = HuesOf(new Look());
        static readonly Dictionary<string, Color32> Art = HuesOf(new Look()); // as COLORS in art/blender/snackjam_assets.py

        public static Dictionary<string, Color32> HuesOf(Look look)
        {
            var hex = look.Palette.Split(' ');
            return new[] { "red", "yellow", "blue", "green", "purple" }.Select((n, i) => (n, c: (Color32)(ColorUtility.TryParseHtmlString("#" + hex[i], out var c) ? c : Color.magenta)))
                .ToDictionary(x => x.n, x => x.c);
        }

        /// <summary>
        /// A 3D dish in this world's colours: every "*_red"-style material (plate, glaze, cheese…) moved from the art's hue
        /// to the world's, keeping its own lightness and saturation relative to the art colour.
        /// </summary>
        static void Recolour(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var ms = r.sharedMaterials;
                for (var i = 0; i < ms.Length; i++)
                {
                    var n = ms[i] == null ? null : Art.Keys.FirstOrDefault(k => ms[i].name.Contains("_" + k));
                    if (n == null || Hues[n].Equals(Art[n])) continue;
                    if (!tinted.TryGetValue((ms[i], Hues[n]), out var m))
                    {
                        Color.RGBToHSV(ms[i].color, out _, out var s, out var v);
                        Color.RGBToHSV(Art[n], out _, out var bs, out var bv);
                        Color.RGBToHSV(Hues[n], out var h, out var ws, out var wv);
                        m = tinted[(ms[i], Hues[n])] = new Material(ms[i]) { name = ms[i].name + "_world" };
                        m.color = Color.HSVToRGB(h, Mathf.Clamp01(s * ws / Mathf.Max(bs, 0.01f)), Mathf.Clamp01(v * wv / Mathf.Max(bv, 0.01f)));
                    }
                    ms[i] = m;
                }
                r.sharedMaterials = ms;
            }
        }
        /// <summary>The current world's dish set ("" = Night's own): Spawn("dish_red") gives dish_beach_red on the beach (art/blender/dishes.py).</summary>
        public static string DishWorld = "";

        /// <summary>The order-bubble picture of a dish in the current world (art/blender/dishes.py icons).</summary>
        public static Texture2D DishIcon(Dish d) => Resources.Load<Texture2D>(DishWorld == "" ? $"UI/dish_{d.Name()}" : $"UI/dish_{DishWorld}_{d.Name()}");
        static Dictionary<string, Vector3> mounts;
        static readonly Dictionary<(Material, Color32), Material> tinted = new();

        /// <summary>
        /// "jeep_red_long": one white vehicle per length (snackjam_v2.export_white), its *_white paint tinted to the dish colour
        /// at the shade the old bake used, and the dish set on its roof plate (Models/mounts.txt). Saves a baked FBX per colour.
        /// </summary>
        static GameObject Vehicle(string model, Transform parent)
        {
            var p = model.Split('_');
            if (p.Length < 2 || !Hues.TryGetValue(p[1], out var hue)) throw new System.ArgumentException($"no model {model}");
            var white = p[0] + (p.Length > 2 ? "_" + p[2] : "");
            var go = Spawn(white, parent);
            var lin = ((Color)hue).linear;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var ms = r.sharedMaterials;
                for (var i = 0; i < ms.Length; i++)
                {
                    if (ms[i] == null || !ms[i].name.Contains("_white")) continue;
                    if (!tinted.TryGetValue((ms[i], hue), out var m))
                    {
                        m = tinted[(ms[i], hue)] = new Material(ms[i]) { name = ms[i].name.Replace("_white", "_" + p[1]) };
                        m.color = (lin * ms[i].color.linear.r).gamma; // the bake's rgba(c, k) on white came out as grey k
                    }
                    ms[i] = m;
                }
                r.sharedMaterials = ms;
            }
            mounts ??= Resources.Load<TextAsset>("Models/mounts").text.Split('\n').Where(l => l.Length > 0).Select(l => l.Split(' '))
                .ToDictionary(f => f[0], f => new Vector3(F(f[1]), F(f[2]), F(f[3])));
            var at = mounts[white];
            var dish = new GameObject("Dish").transform;
            dish.SetParent(go.transform, false);
            dish.localPosition = new Vector3(0, at.y, -at.x); // Blender (y, z) → Unity (-z, y)
            dish.localScale = Vector3.one * at.z;
            Spawn($"dish_{p[1]}", dish);
            return go;
            static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
        }

        public static GameObject Spawn(string model, Transform parent)
        {
            if (DishWorld != "" && model.StartsWith("dish_") && model.IndexOf('_', 5) < 0) model = $"dish_{DishWorld}_{model.Substring(5)}";
            var prefab = Resources.Load<GameObject>($"Models/{model}");
            if (prefab == null) return Vehicle(model, parent);
            var go = Object.Instantiate(prefab, parent, false);
            if (model.StartsWith("dish_")) Recolour(go);
            // The importer (Editor/ModelLook) sets glow colours, but Unity drops the emission keyword on FBX
            // sub-asset materials, so switch it on here for anything with a glow colour.
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                foreach (var m in r.sharedMaterials)
                    if (m != null && Lit.Add(m) && m.GetColor("_EmissionColor").maxColorComponent > 0.01f) m.EnableKeyword("_EMISSION");
            return go;
        }
    }

    /// <summary>Snow drifting down over the whole view, recycled from the top. ponytail: spheres, swap for a particle system if it costs.</summary>
    public sealed class Snowfall : MonoBehaviour
    {
        readonly List<Transform> flakes = new();

        void Start()
        {
            for (var i = 0; i < 70; i++)
            {
                var f = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                BoardView.Kill(f.GetComponent<Collider>());
                f.transform.SetParent(transform, false);
                f.transform.localPosition = new Vector3(Random.Range(-5f, 5f), Random.Range(0.2f, 6f), Random.Range(-9f, 9f));
                f.transform.localScale = Vector3.one * Random.Range(0.04f, 0.07f);
                BoardView.Paint(f, new Color32(0xFF, 0xFF, 0xFF, 255), 0.5f, 0.4f);
                f.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // no blotches on the snow
                flakes.Add(f.transform);
            }
        }

        void Update()
        {
            for (var i = 0; i < flakes.Count; i++)
            {
                var p = flakes[i].localPosition;
                p += new Vector3(Mathf.Sin(Time.time + i) * 0.15f, -0.6f, 0) * Time.deltaTime;
                if (p.y < 0) p.y = 6;
                flakes[i].localPosition = p;
            }
        }
    }

    /// <summary>Conveyor belt slats: slide toward the pickup plate (and wrap round) while the belt runs.</summary>
    /// <summary>
    /// A rope between two tied trucks: verlet points pinned to both roofs, so it sags, swings when they hop or bump,
    /// goes taut as they pull apart and snaps once they pull too far.
    /// </summary>
    public sealed class Rope : MonoBehaviour
    {
        public const int Points = 12;
        Transform a, b, bow;
        Vector3 offA, offB;
        Transform[] segs;
        readonly Vector3[] p = new Vector3[Points], q = new Vector3[Points];
        float seg, width;

        public void Tie(Transform a, Vector3 offA, Transform b, Vector3 offB, Transform[] segs, Transform bow, float width)
        {
            (this.a, this.offA, this.b, this.offB, this.segs, this.bow, this.width) = (a, offA, b, offB, segs, bow, width);
            var (u, v) = (a.TransformPoint(offA), b.TransformPoint(offB));
            seg = (v - u).magnitude * 1.12f / (Points - 1); // a little slack so it hangs
            for (var i = 0; i < Points; i++) p[i] = q[i] = Vector3.Lerp(u, v, i / (Points - 1f));
            for (var i = 0; i < 40; i++) Step(u, v, 1 / 60f); // settle into its sag before the first frame
            Draw();
        }

        /// <summary>The truck is leaving: every rope tied to it goes.</summary>
        public static void Cut(Transform truck)
        {
            foreach (var r in FindObjectsByType<Rope>(FindObjectsSortMode.None))
                if (r.a == truck || r.b == truck) Destroy(r.gameObject);
        }

        void LateUpdate()
        {
            if (a == null || b == null) { Destroy(gameObject); return; }
            var (u, v) = (a.TransformPoint(offA), b.TransformPoint(offB));
            if ((v - u).magnitude > seg * (Points - 1) * 2.5f) { Destroy(gameObject); return; } // pulled too far: snaps
            Step(u, v, Mathf.Min(Time.deltaTime, 1 / 30f));
            Draw();
        }

        void Step(Vector3 u, Vector3 v, float dt)
        {
            for (var i = 1; i < Points - 1; i++)
            {
                var vel = (p[i] - q[i]) * 0.97f;
                q[i] = p[i];
                p[i] += vel + Vector3.down * (6f * dt * dt);
            }
            for (var it = 0; it < 12; it++)
            {
                p[0] = u;
                p[Points - 1] = v;
                for (var i = 0; i < Points - 1; i++)
                {
                    var d = p[i + 1] - p[i];
                    var fix = d * (1 - seg / Mathf.Max(d.magnitude, 1e-5f)) * 0.5f;
                    if (i > 0) p[i] += fix;
                    if (i + 1 < Points - 1) p[i + 1] -= fix;
                }
            }
        }

        void Draw()
        {
            var k = transform.lossyScale.x;
            for (var i = 0; i < segs.Length; i++)
            {
                var d = p[i + 1] - p[i];
                segs[i].SetPositionAndRotation((p[i] + p[i + 1]) / 2, Quaternion.FromToRotation(Vector3.up, d));
                segs[i].localScale = new Vector3(width, d.magnitude / k / 2 + width * 0.3f, width); // overlap hides the joints
            }
            bow.position = p[Points / 2] + Vector3.up * 0.05f;
        }
    }

    public sealed class Belt : MonoBehaviour
    {
        public readonly List<Transform> Slats = new();
        float runUntil;

        public void Kick() => runUntil = Time.time + 0.45f;

        void Update()
        {
            if (Time.time > runUntil) return;
            foreach (var t in Slats)
            {
                var p = t.localPosition;
                p.z -= 1.0f * Time.deltaTime;
                if (p.z < -0.66f) p.z += 11 * 0.18f;
                t.localPosition = p;
            }
        }
    }

    /// <summary>Little puffs (steam, exhaust, dust): a sphere that grows, drifts and shrinks away.</summary>
    public static class Fx
    {
        sealed class Runner : MonoBehaviour { }
        static Runner runner;

        /// <summary>Starts a puff on a runner that outlives whatever emitted it, so no puff is ever left frozen.</summary>
        public static void Emit(Vector3 at, Vector3 drift, float size, Color32 color, float life) =>
            Run().StartCoroutine(Puff(at, drift, size, color, life));

        static Runner Run()
        {
            if (runner != null) return runner;
            var go = new GameObject("Fx");
            Object.DontDestroyOnLoad(go);
            return runner = go.AddComponent<Runner>();
        }

        static IEnumerator Puff(Vector3 at, Vector3 drift, float size, Color32 color, float life) =>
            Fly(PrimitiveType.Sphere, null, at, drift, Vector3.one * size, color, life, 0, 0.15f, false, false, true);

        /// <summary>
        /// A trail bit: a shape (primitive, or mesh) thrown along drift, on layer. Tumble spins it; arc lets it rise
        /// and fall like popcorn. Puffs grow as they go; bits pop in and shrink away.
        /// </summary>
        public static void Bit(PrimitiveType shape, Mesh mesh, Vector3 at, Vector3 drift, Vector3 size, Color32 color, float life,
            int layer, float glow, bool tumble, bool arc = false)
        {
            Run().StartCoroutine(Fly(shape, mesh, at, drift, size, color, life, layer, glow, tumble, arc, false));
        }

        static IEnumerator Fly(PrimitiveType shape, Mesh mesh, Vector3 at, Vector3 drift, Vector3 size, Color32 color, float life,
            int layer, float glow, bool tumble, bool arc, bool puff)
        {
            var go = GameObject.CreatePrimitive(shape);
            BoardView.Kill(go.GetComponent<Collider>());
            if (mesh != null) go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.layer = layer;
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            BoardView.Paint(go, color, 0.4f, glow);
            var t = go.transform;
            var spin = tumble ? Random.rotationUniform : Quaternion.identity;
            var axis = Random.onUnitSphere;
            if (!tumble && mesh == null && !puff) t.rotation = Quaternion.LookRotation(drift.sqrMagnitude > 0 ? drift : Vector3.forward);
            for (float e = 0; e < life && t != null; e += Time.deltaTime)
            {
                var k = e / life;
                var p = at + drift * (1 - (1 - k) * (1 - k));
                if (arc) p += Vector3.down * (k * k * drift.magnitude * 0.9f); // up, then back down
                t.position = p;
                var grow = puff ? Mathf.Sin(Mathf.Min(1, k * 2.5f) * Mathf.PI / 2) * (1 - k * k) * (0.7f + k)
                    : Mathf.Min(1, k * 8) * (1 - k * k * k);
                t.localScale = size * grow;
                if (tumble) t.rotation = Quaternion.AngleAxis(e * 360, axis) * spin;
                yield return null;
            }
            if (go != null) Object.Destroy(go);
        }
    }

    /// <summary>Steam rising from the stalls' cooking pots, a puff every half second or so from one of them.</summary>
    public sealed class Steam : MonoBehaviour
    {
        public List<Vector3> At = new();
        float next;

        void Update()
        {
            if (At.Count == 0 || Time.time < next) return;
            next = Time.time + Random.Range(0.25f, 0.6f);
            var p = At[Random.Range(0, At.Count)] + new Vector3(Random.Range(-0.15f, 0.15f), 0, Random.Range(-0.1f, 0.1f));
            Fx.Emit(p, new Vector3(Random.Range(-0.15f, 0.15f), 0.9f, 0.1f), Random.Range(0.28f, 0.4f), new Color32(0xF4, 0xF2, 0xEE, 255), 1.6f);
        }
    }

    /// <summary>A truck's engine idling: a small grey puff from the exhaust now and then, more often while it drives.</summary>
    public sealed class Exhaust : MonoBehaviour
    {
        public int Length = 1;
        float next;
        Vector3 last;

        void Start() => next = Time.time + Random.Range(0.5f, 4f);

        void Update()
        {
            var moving = (transform.position - last).sqrMagnitude > 1e-6f;
            last = transform.position;
            if (Time.time < next) return;
            next = Time.time + (moving ? Random.Range(0.12f, 0.2f) : Random.Range(2.5f, 5f));
            var rear = transform.TransformPoint(new Vector3(0.3f, 0.18f, -(Length - 1) - 0.5f));
            var s = transform.lossyScale.x;
            Fx.Emit(rear, (-transform.forward * 0.25f + Vector3.up * 0.3f) * s, 0.2f * s, new Color32(0xC9, 0xCB, 0xD6, 255), 0.8f);
        }
    }
}
