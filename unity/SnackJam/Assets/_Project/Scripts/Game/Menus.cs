using System;
using System.Collections.Generic;
using System.Linq;
using SnackJam.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static SnackJam.Game.GameHud;

namespace SnackJam.Game
{
    /// <summary>Lifetime counters for the Profile screen, kept in PlayerPrefs, plus this week's orders for the Festival tab.</summary>
    public static class Stats
    {
        public const string Served = "snackjam.stat.served", Dishes = "snackjam.stat.dishes", Undos = "snackjam.stat.undos", Rush = "snackjam.stat.rush";
        const string WeekKey = "snackjam.week", WeekDishes = "snackjam.weekdishes";
        static readonly DateTime Monday = new(2024, 1, 1); // weeks run Monday to Monday, local time
        static int WeekId => (int)(DateTime.Now - Monday).TotalDays / 7;
        public static int ThisWeek => PlayerPrefs.GetInt(WeekKey, -1) == WeekId ? PlayerPrefs.GetInt(WeekDishes) : 0;
        public static TimeSpan WeekLeft => Monday.AddDays((WeekId + 1) * 7) - DateTime.Now;
        public static int Get(string key) => PlayerPrefs.GetInt(key);
        public static void Max(string key, int n) { if (n > PlayerPrefs.GetInt(key)) PlayerPrefs.SetInt(key, n); }
        /// <summary>Festival track stops (SJ-14): each pays once a week when this week's orders reach it.</summary>
        public static readonly (int at, Rewards.Prize prize)[] FestPrizes =
        {
            (25, new Rewards.Prize(Rewards.Kind.Coins, 50)), (50, new Rewards.Prize(Rewards.Kind.Coins, 100)),
            (75, new Rewards.Prize(Rewards.Kind.Crate, 1)), (100, new Rewards.Prize(Rewards.Kind.Coins, 300)),
        };
        public const string FestPaid = "snackjam.fest.paid"; // week * 1000 + the last stop paid

        /// <summary>Pays every stop reached and not yet paid this week; returns the highest one paid now, if any.</summary>
        public static (int at, Rewards.Prize prize)? PayFestival()
        {
            var v = PlayerPrefs.GetInt(FestPaid);
            var paid = v / 1000 == WeekId ? v % 1000 : 0;
            (int, Rewards.Prize)? got = null;
            foreach (var (at, prize) in FestPrizes)
                if (at > paid && ThisWeek >= at) { Rewards.Grant(prize, "festival"); got = (at, prize); paid = at; }
            if (got == null) return null;
            PlayerPrefs.SetInt(FestPaid, WeekId * 1000 + paid);
            PlayerPrefs.Save();
            return got;
        }

        public static void Add(string key, int n = 1)
        {
            if (key == Dishes) { PlayerPrefs.SetInt(WeekDishes, ThisWeek + n); PlayerPrefs.SetInt(WeekKey, WeekId); }
            PlayerPrefs.SetInt(key, PlayerPrefs.GetInt(key) + n);
        }
    }

    /// <summary>
    /// The screens around a level, laid out at the canvas artboards' own coordinates (HomeJ2, Tab*, G*): a tabbed shell
    /// (Shop, Garage, Home, Journey, Festival), Profile, Splash, the Level intro sheet and Chapter complete. Each screen draws
    /// into a 390 x 844 frame that only moves down when the notch needs more room than the design's 46 px status bar.
    /// Numbers are real (chapters, stats, this week's orders, time left in the week). Buying is not built: prices show, taps do nothing.
    /// </summary>
    public sealed class Menus
    {
        public sealed class WorldInfo
        {
            public readonly string Name, Twist, Key, Feast;
            public WorldInfo(string name, string twist, string key, string feast) { Name = name; Twist = twist; Key = key; Feast = feast; }
            public bool Dark => Key == "night";
        }

        public static readonly Dictionary<World, WorldInfo> Worlds = new()
        {
            [World.Night] = new("Night Market", "The basics", "night", "Night Feast"),
            [World.Beach] = new("Beach Boardwalk", "High tide", "beach", "Beach Feast"),
            [World.Snow] = new("Winter Fair", "Snowed-in trucks", "winter", "Snow Feast"),
            [World.Park] = new("City Park", "Barriers", "park", "Park Feast"),
            [World.Canyon] = new("Red Canyon", "Locked trucks", "desert", "Canyon Feast"),
            [World.Blossom] = new("Blossom Garden", "Tied trucks", "blossom", "Blossom Feast"),
            [World.Harbour] = new("Harbour", "The ferry", "harbor", "Harbour Feast"),
            [World.Harvest] = new("Harvest Farm", "The tractor", "autumn", "Harvest Feast"),
        };

        /// <summary>Home stays out of the way until these levels are beaten.</summary>
        public const int TutorialLevels = 3;
        const float SplashTime = 1.6f, StatusBar = 46; // the design's frames leave 46 px for the status bar
        static readonly string[] Tabs = { "Shop", "Garage", "Home", "Journey", "Festival" };

        readonly SnackJamGame g;
        readonly List<VisualElement> screens = new(), frames = new();
        readonly VisualElement shell, profile, splash, intro, chapterView;
        readonly List<(World world, int first, int last)> chapters = new();
        readonly Dictionary<string, VisualElement> pages = new(), tabs = new();
        int openChapter = -1;
        float shift;

        readonly VisualElement header, tabbar;
        readonly Label coins;
        readonly VisualElement homeFrame, isleArt, segs, nodes, crateFill, clouds, flakes;
        readonly Label kicker, worldName, segText, crateText, playSub;
        readonly ScrollView journeyList;
        readonly Label journeySub;
        readonly VisualElement shopFrame, garageFrame, festFrame, profileFrame, splashFrame, chapterFrame, sheet, dailyView, dailySheet, crateView, crateFrame, trailView, trailSheet;
        readonly Label dailyTag;

        public bool Owns(VisualElement e) => screens.Contains(e);
        public bool Open => screens.Any(s => s.style.display == DisplayStyle.Flex);
        public bool IntroOpen => intro.style.display == DisplayStyle.Flex;
        public int LevelId => g.LevelId;
        public bool IsDaily => g.IsDaily;
        public float Shift => shift;
        public World World => g.Controller.Level.World;

        public Menus(VisualElement root, SnackJamGame game)
        {
            g = game;
            for (var id = 1; id <= Levels.Count; id++)
            {
                var w = Levels.WorldOf(id);
                if (chapters.Count > 0 && chapters[^1].world == w) chapters[^1] = (w, chapters[^1].first, id);
                else chapters.Add((w, id, id));
            }
            Trails.EarnWorlds(WorldDone); // saves from before world trails existed get theirs
            Daily.Ready(DateTime.Today, WorldDone); // start building today's puzzle now: it takes a few seconds on a phone

            // ---------- Shell: one page at a time, the shared header and tab bar on top ----------
            shell = Screen(root, "shell");
            foreach (var t in Tabs) pages[t] = Add(shell, "page");
            var hf = Frame(shell);
            hf.pickingMode = PickingMode.Ignore;
            header = Add(hf, "row header");
            var avatar = Add(header, "round avatar");
            Icon(avatar, "user", "avicon");
            avatar.OnTap(_ => ShowProfile());
            Add(header, "spacer").pickingMode = PickingMode.Ignore;
            var pill = Add(header, "row pill");
            Add(pill, "coin big");
            coins = Text(pill, "", "pilltext");
            // ponytail: no gear; Settings live in the Profile sheet the avatar opens
            hf.pickingMode = header.pickingMode = PickingMode.Ignore;
            tabbar = Add(shell, "row tabbar");
            foreach (var t in Tabs)
            {
                var tab = Add(tabbar, "tab");
                Icon(tab, t.ToLowerInvariant(), "tabicon");
                Text(tab, t, "tablabel");
                if (t is "Shop" or "Garage") Add(tab, "tabdot");
                var name = t;
                tab.OnTap(_ => ShowTab(name));
                tabs[t] = tab;
            }

            // ---------- Home (canvas HomeJ2) ----------
            homeFrame = Frame(pages["Home"]);
            clouds = Add(homeFrame, "layer");
            foreach (var (x, y, w, o) in new[] { (26, 232, 70, 0.85f), (300, 214, 64, 0.6f) })
            {
                var c = Add(clouds, "cloud");
                c.style.left = x;
                c.style.top = y;
                c.style.width = w;
                c.style.opacity = o;
                Add(c, "puff p1");
                Add(c, "puff p2");
            }
            flakes = Flakes(homeFrame, new[] { (40, 120), (120, 210), (352, 150), (300, 300), (70, 330), (240, 120) });
            var daily = Add(homeFrame, "rail r-left");
            var dic = Add(daily, "railic");
            Icon(dic, "cal", "railglyph blue");
            dailyTag = Text(dic, "1", "railtag hot");
            Text(daily, "Daily", "raillabel");
            daily.OnTap(_ => ShowDaily());
            var crate = Add(homeFrame, "rail r-right");
            crate.OnTap(_ => { if (Rewards.Crates > 0) ShowCrate(() => ShowTab("Home")); });
            Icon(Add(crate, "railic"), "gift", "railglyph purple");
            crateFill = Add(Add(crate, "railmeter"), "railfill");
            crateText = Text(crate, "", "raillabel");
            var mid = Add(homeFrame, "homehead");
            kicker = Text(mid, "", "kickerchip");
            worldName = Text(mid, "", "worldname");
            segs = Add(mid, "row segs");
            segText = Text(mid, "", "segtext");
            isleArt = Add(homeFrame, "isleart");
            isleArt.pickingMode = PickingMode.Ignore;
            var bubbles = new List<VisualElement>();
            foreach (var (x, y, c) in new[] { (122, 48, "red"), (168, 34, "blue"), (214, 20, "yellow") })
            {
                var b = Add(isleArt, "bub");
                b.style.left = x;
                b.style.top = y;
                Add(b, "bubtail");
                homeDishes.Add((Art(b, $"dish_{c}", "bubdish"), c));
                bubbles.Add(b);
            }
            homeFrame.schedule.Execute(() =>
            {
                var t = Time.unscaledTime;
                isleArt.style.translate = new Translate(0, -2.5f - Mathf.Sin(t * Mathf.PI / 2) * 2.5f); // 4 s bob, 5 px
                for (var i = 0; i < bubbles.Count; i++) bubbles[i].style.translate = new Translate(0, Mathf.Sin(t * 2.4f + i) * 3);
            }).Every(16);
            nodes = Add(homeFrame, "row nodes");
            var play = Add(homeFrame, "row playbig");
            var pc = Add(play, "grow");
            Text(pc, "Play", "playword");
            playSub = Text(pc, "", "playsub");
            Icon(Add(play, "playsq"), "play2", "playglyph");
            play.OnTap(_ => Play(g.Best));

            // ---------- Journey (canvas TabJourney): the worlds float upward, the one you are on is alive ----------
            var jf = Frame(pages["Journey"]);
            Text(jf, "Journey", "h1");
            journeySub = Text(jf, "", "h1sub");
            journeyList = List(pages["Journey"]);
            journeyList.AddToClassList("journeylist");

            // ---------- Shop, Garage, Festival (canvas TabShop, TabGarage, TabFestival): filled when shown ----------
            shopFrame = ScrollFrame(pages["Shop"], 1440); // last rows: world trails
            garageFrame = ScrollFrame(pages["Garage"], 784);
            festFrame = ScrollFrame(pages["Festival"], 670);

            // ---------- Profile (canvas GProfile) ----------
            profile = Screen(root, "profile");
            profileFrame = Frame(profile);

            // ---------- Level intro (canvas GIntro): a sheet over the board ----------
            intro = Screen(root, "intro veil");
            sheet = Add(intro, "sheet");

            // ---------- Chapter complete (canvas GChapter) ----------
            chapterView = Screen(root, "chapterview");
            chapterFrame = Frame(chapterView);

            // ---------- Daily treats (canvas GDaily): a sheet over Home ----------
            dailyView = Add(shell, "layer veil dailyview");
            dailyView.style.display = DisplayStyle.None;
            dailySheet = Add(dailyView, "sheet dailysheet");

            // ---------- Trail preview (canvas 68): a sheet over the Shop ----------
            trailView = Add(shell, "layer veil dailyview");
            trailView.style.display = DisplayStyle.None;
            trailSheet = Add(trailView, "sheet trailsheet");

            // ---------- Mystery crate (canvas GCrate) ----------
            crateView = Screen(root, "crateview");
            crateFrame = Frame(crateView);

            // ---------- Splash (canvas GSplash) ----------
            splash = Screen(root, "splash");
            splashFrame = Frame(splash);

            void Redraw() { if (shell.style.display == DisplayStyle.Flex && pages["Shop"].style.display == DisplayStyle.Flex) ShowTab("Shop"); } // prices or coins changed
            Store.Changed += Redraw;
            root.RegisterCallback<DetachFromPanelEvent>(_ => Store.Changed -= Redraw);
            Hide();
        }

        VisualElement Screen(VisualElement root, string classes)
        {
            var s = Add(root, classes);
            s.AddToClassList("screen");
            screens.Add(s);
            return s;
        }

        /// <summary>A 390 x 844 box in design coordinates, moved down by the notch room the design doesn't have.</summary>
        VisualElement Frame(VisualElement parent)
        {
            var f = Add(parent, "frame");
            f.style.top = shift;
            frames.Add(f);
            return f;
        }

        const float HeaderEnd = 100; // the fixed avatar and coin pill sit above this design y
        readonly List<(ScrollView list, VisualElement box, float end)> scrolled = new();

        /// <summary>A design frame that scrolls under the header and ends above the tab bar, so no phone hides its last row.</summary>
        VisualElement ScrollFrame(VisualElement page, float end) // end: design y of the page's last row
        {
            var l = List(page);
            var box = Add(l, ""); // in flow, sized by Inset: design y HeaderEnd down to the tab bar
            box.style.flexShrink = 0;
            box.style.overflow = Overflow.Hidden; // else the scroll view counts the whole 844-tall frame
            var f = At(Add(box, "frame"), 0, -HeaderEnd);
            scrolled.Add((l, box, end));
            return f;
        }

        void Show(VisualElement s)
        {
            foreach (var x in screens) x.style.display = x == s ? DisplayStyle.Flex : DisplayStyle.None;
            Isle3D.Showing(s != null); // the live island only renders while a menu is up
        }

        public void Hide() => Show(null);

        readonly List<(VisualElement, string)> homeDishes = new();

        /// <summary>UI icon of a dish slot in a world: Night keeps dish_red, the others dish_beach_red and so on.</summary>
        static string DishArt(string c, World w) => w == World.Night ? $"dish_{c}" : $"dish_{w.ToString().ToLower()}_{c}";

        static VisualElement Art(VisualElement parent, string name, string classes)
        {
            var e = Add(parent, classes);
            e.style.backgroundImage = Resources.Load<Texture2D>($"UI/{name}");
            e.pickingMode = PickingMode.Ignore;
            return e;
        }

        static VisualElement At(VisualElement e, float x, float y)
        {
            e.style.position = Position.Absolute;
            e.style.left = x;
            e.style.top = y;
            return e;
        }

        static readonly Dictionary<string, Texture2D[]> Loops = new();

        /// <summary>The world's island as the canvas shows it: a 72-frame loop (a truck drives laps, people hop, food steams), the still if no frames.</summary>
        static void Alive(VisualElement e, string key)
        {
            if (e.userData as string == key) return; // already playing this world
            e.userData = key;
            e.pickingMode = PickingMode.Ignore;
            var live = Isle3D.For(key);
            if (live != null) { e.style.backgroundImage = Background.FromRenderTexture(live); return; }
            if (!Loops.TryGetValue(key, out var f)) Loops[key] = f = Resources.LoadAll<Texture2D>($"UI/isle_{key}").OrderBy(t => t.name).ToArray();
            if (f.Length == 0) { e.style.backgroundImage = Resources.Load<Texture2D>($"UI/island_{key}"); return; }
            e.style.backgroundImage = f[0];
            e.schedule.Execute(() => e.style.backgroundImage = f[(int)(Time.unscaledTime * 24) % f.Length]).Every(40).Until(() => e.userData as string != key);
        }

        static ScrollView List(VisualElement screen)
        {
            var l = new ScrollView(ScrollViewMode.Vertical);
            l.AddToClassList("list");
            l.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            l.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            screen.Add(l);
            return l;
        }

        /// <summary>Snowflakes drifting down 60 px every 6 s, staggered, as on the canvas.</summary>
        static VisualElement Flakes(VisualElement parent, (int x, int y)[] at)
        {
            var layer = Add(parent, "layer");
            for (var i = 0; i < at.Length; i++)
            {
                var f = At(Add(layer, "flake"), at[i].x, at[i].y);
                var k = i;
                f.schedule.Execute(() => f.style.translate = new Translate(0, -20 + ((Time.unscaledTime + k * 2) / 6f % 1) * 80)).Every(33);
            }
            layer.pickingMode = PickingMode.Ignore;
            return layer;
        }

        /// <summary>The world's sky behind a screen; the night sky turns the text light.</summary>
        /// <summary>Splash per world (art/blender/splash.py LOOK): sky horizon, middle, top; five ridges far to near.</summary>
        static readonly Dictionary<string, (int[] sky, int[] ridges)> SplashLook = new()
        {
            ["night"] = (new[] { 0xE8A79A, 0x5E4C7E, 0x1A1D3A }, new[] { 0xB0849A, 0x8A6A8E, 0x5E4A74, 0x3A2F58, 0x221C3C }),
            ["park"] = (new[] { 0xFFF1C9, 0x9FD8F0, 0x4A9FE0 }, new[] { 0xB9D9C8, 0x8CC0A0, 0x5E9E76, 0x3E7C58, 0x285C40 }),
            ["beach"] = (new[] { 0xFFC27A, 0xF07E6A, 0x5A3D7A }, new[] { 0xF2A58A, 0xD98370, 0xA85E62, 0x7A4258, 0x4A2A44 }),
            ["winter"] = (new[] { 0xF4F8FF, 0xBFD8F2, 0x6F95C8 }, new[] { 0xDCE8F5, 0xB8CDE6, 0x8EA8CC, 0x6A84AE, 0x4A6090 }),
            ["desert"] = (new[] { 0xFFE2B0, 0xF5A86A, 0x8A4A6E }, new[] { 0xE8A87A, 0xD07E52, 0xB05A3A, 0x8A3E2A, 0x5E2A20 }),
            ["blossom"] = (new[] { 0xFFE8F0, 0xF7A8C8, 0x7A5A8E }, new[] { 0xF2C6D6, 0xD9A0B8, 0xB07A96, 0x845A78, 0x583C58 }),
            ["harbor"] = (new[] { 0xFFF1D6, 0x8FCBEA, 0x2F5E8E }, new[] { 0xBFD8E6, 0x94B8CE, 0x6A94B0, 0x46708E, 0x2A4A68 }),
            ["autumn"] = (new[] { 0xFFE6B0, 0xF2A65A, 0x7A3E2E }, new[] { 0xE8C07A, 0xD09A52, 0xA8703A, 0x7E4E2A, 0x52321E }),
        };

        static readonly Dictionary<string, Texture2D> Skies = new();
        /// <summary>The splash sky gradient, horizon to top (1x64, stretched).</summary>
        static Texture2D Dusk(string key, int[] c)
        {
            if (Skies.TryGetValue(key, out var dusk)) return dusk;
            Skies[key] = dusk = new Texture2D(1, 64) { wrapMode = TextureWrapMode.Clamp };
            for (var y = 0; y < 64; y++)
            {
                var v = y / 63f; // 0 = bottom
                dusk.SetPixel(0, y, v < 0.4f ? Color.Lerp(Hex(c[0]), Hex(c[1]), v / 0.4f) : Color.Lerp(Hex(c[1]), Hex(c[2]), (v - 0.4f) / 0.6f));
            }
            dusk.Apply();
            return dusk;
        }

        static Color Hex(int c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);

        /// <summary>A mountain ridge silhouette: three sine octaves (shoulders, peaks, jagged edge), filled down past the frame.</summary>
        static VisualElement Ridge(VisualElement parent, float baseY, float amp, int col, int seed)
        {
            var e = Add(parent, "ridge");
            e.pickingMode = PickingMode.Ignore;
            var r = new System.Random(seed);
            var oct = new[] { (0.35f / 33.76f, 1f), (0.9f / 33.76f, 0.45f), (2.3f / 33.76f, 0.18f) }.Select(o => (o.Item1, o.Item2, (float)r.NextDouble() * 6.28f)).ToArray();
            e.generateVisualContent += mg =>
            {
                var p = mg.painter2D;
                p.fillColor = Hex(col);
                p.BeginPath();
                p.MoveTo(new Vector2(-40, 900));
                for (var x = -40f; x <= 430; x += 6)
                {
                    var h = oct.Sum(o => o.Item2 * Mathf.Sin((x - 195) * o.Item1 + o.Item3));
                    p.LineTo(new Vector2(x, baseY - amp * h));
                }
                p.LineTo(new Vector2(430, 900));
                p.ClosePath();
                p.Fill();
            };
            return e;
        }

        static void Sky(VisualElement e, WorldInfo w)
        {
            e.style.backgroundImage = Resources.Load<Texture2D>($"UI/sky_{w.Key}");
            e.EnableInClassList("dark", w.Dark);
        }

        static VisualElement Big(VisualElement parent, string text, Action click, string extra = "")
        {
            var b = Text(parent, text, $"bigbtn {extra}");
            b.OnTap(_ => click());
            return b;
        }

        /// <summary>Space for the notch and home bar.</summary>
        public void Inset(float topInset, float bottomInset)
        {
            shift = Mathf.Max(0, topInset - StatusBar);
            foreach (var f in frames) f.style.top = shift;
            tabbar.style.bottom = Mathf.Max(26, bottomInset);
            foreach (var (l, box, end) in scrolled)
            {
                l.style.top = HeaderEnd + shift;
                box.style.height = end - HeaderEnd + 12 + 68 + Mathf.Max(26, bottomInset); // to the last row, gap, tab bar, its margin: scrolls only on short phones
            }
            journeyList.style.top = 172 + shift;
            sheet.style.paddingBottom = dailySheet.style.paddingBottom = trailSheet.style.paddingBottom = Mathf.Max(34, bottomInset + 16);
        }

        /// <summary>A chapter's title: its world's name, numbered from the world's second visit ("Night Market 2").</summary>
        string ChapterName(int i) => Lap(i) > 1 ? $"{Worlds[chapters[i].world].Name} {Lap(i)}" : Worlds[chapters[i].world].Name;

        /// <summary>Which visit to its world chapter i is: 1 the first time.</summary>
        int Lap(int i) => chapters.Take(i + 1).Count(c => c.world == chapters[i].world);

        int Chapter(int id) => Mathf.Max(0, chapters.FindIndex(c => id >= c.first && id <= c.last));
        int Done => Mathf.Clamp(g.Best - 1, 0, chapters[^1].last);
        int Finished => chapters.Count(c => g.Best > c.last);
        bool WorldDone(World w) => chapters.Any(c => c.world == w) && g.Best > chapters.First(c => c.world == w).last; // first visit only
        WorldInfo Here => Preview != null ? Worlds.Values.First(v => v.Key == Preview) : Worlds[chapters[Chapter(g.Best)].world];

        /// <summary>Debug builds only: launch with "-world beach" to see that world's splash and island. Null otherwise.</summary>
        static readonly string Preview = Debug.isDebugBuild && Environment.GetCommandLineArgs() is var a && Array.IndexOf(a, "-world") is var i && i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        static string BandName(string band) => band switch { "tutorial" => "Tutorial", "easy" => "Easy", "hard" => "Hard", _ => "Medium" };
        static string Left(TimeSpan t) => t.TotalHours >= 24 ? $"{(int)t.TotalDays}d {t.Hours}h left" : $"{t.Hours}h {t.Minutes}m left";

        // ---------- Splash ----------

        /// <summary>Cold start: the logo while the first level is set up, then Home (or straight into the level for new players).</summary>
        public void ShowSplash(Action then)
        {
            var w = Here;
            var look = SplashLook[SplashLook.ContainsKey(w.Key) ? w.Key : "night"];
            splash.style.backgroundImage = Dusk(w.Key, look.sky);
            splash.EnableInClassList("dark", true);
            splashFrame.Clear();
            // Design: canvas/renders splash_night_c. Five misty ridges drawn in code (no image), farthest palest.
            var ridges = new List<VisualElement>();
            foreach (var (bse, amp, i) in new[] { (523f, 47f, 0), (604f, 40f, 1), (679f, 37f, 2), (753f, 30f, 3), (820f, 24f, 4) })
                ridges.Add(Ridge(splashFrame, bse, amp, look.ridges[i], 20 + i));
            var isle = Add(splashFrame, "splashisle");
            Alive(isle, w.Key);
            var logo = Art(splashFrame, "logo", "splashlogo");
            var load = Add(splashFrame, "loadbox");
            var fill = Add(Add(load, "loadtrack"), "loadfill");
            Text(load, "Warming up the trucks…", "loadtext");
            Show(splash);
            var t0 = Time.unscaledTime;
            splash.schedule.Execute(() =>
            {
                fill.style.width = Length.Percent(Mathf.Clamp01((Time.unscaledTime - t0) / SplashTime) * 100);
                var t = Time.unscaledTime;
                isle.style.translate = new Translate(0, -4f - Mathf.Sin(t * Mathf.PI / 2) * 4f);
                for (var i = 0; i < ridges.Count; i++) ridges[i].style.translate = new Translate(Mathf.Sin(t * 0.25f) * (2 + i * 2.5f), 0); // near ridges drift more
                var k = Mathf.Clamp01((t - t0) / 0.5f); // logo drops in with a squash
                var s = k < 1 ? 1 - Mathf.Pow(1 - k, 3) : 1;
                logo.style.translate = new Translate(0, (1 - s) * -60);
                logo.style.scale = new Scale(new Vector2(1 + Mathf.Sin(k * Mathf.PI) * 0.06f, 1 - Mathf.Sin(k * Mathf.PI) * 0.06f));
            }).Every(16).Until(() => Time.unscaledTime - t0 > SplashTime);
            splash.schedule.Execute(() => { if (splash.style.display == DisplayStyle.Flex) then(); }).StartingIn((long)(SplashTime * 1000) + 150);
        }

        // ---------- Shell ----------

        public void ShowHome() { Analytics.Leave(); ShowTab("Home"); }

        string current = "Home";

        public void ShowTab(string name)
        {
            current = name;
            Feel.Music(Feel.MenuSong); // the main theme on every menu page
            coins.text = $"{g.TotalTips:N0}";
            dailyView.style.display = DisplayStyle.None;
            trailView.style.display = DisplayStyle.None;
            foreach (var (k, p) in pages) p.style.display = k == name ? DisplayStyle.Flex : DisplayStyle.None;
            foreach (var (k, t) in tabs) t.EnableInClassList("on", k == name);
            var store = name is "Shop" or "Garage" or "Festival";
            shell.EnableInClassList("store", store); // SJ-42: a mid lavender so the white cards stand out (was pale paper / grey)
            if (store)
            {
                shell.style.backgroundImage = new StyleBackground(StyleKeyword.None);
                shell.RemoveFromClassList("dark");
            }
            else Sky(shell, Here);
            switch (name)
            {
                case "Home": FillHome(); break;
                case "Journey": openChapter = -1; FillJourney(); break;
                case "Shop": FillShop(); break;
                case "Garage": garageStyle = Rewards.Worn; FillGarage(); Turntable.Show(GarageTruck); break;
                case "Festival": FillFestival(); break;
            }
            Show(shell);
        }

        // ---------- Daily treats and the mystery crate ----------

        static (string label, string name, string icon, string tint) Look(Rewards.Prize p) => p.Kind switch
        {
            Rewards.Kind.Coins => ("COINS", $"+{p.Amount}", null, "gold"),
            Rewards.Kind.Hint => ("BOOSTER", p.Amount > 1 ? $"{p.Amount} Hints" : "Hint", "hint2", "purple"),
            Rewards.Kind.Tray => ("BOOSTER", "Extra bay", "bay2", "green"),
            Rewards.Kind.Crate => ("PRIZE", "Mystery crate", null, "purple"),
            _ => ("STYLE PART", Rewards.Styles.First(d => d.id == p.Style).name, null, "purple"),
        };

        static void PrizeIcon(VisualElement box, Rewards.Prize p)
        {
            var (_, _, icon, _) = Look(p);
            if (p.Kind == Rewards.Kind.Coins) Art(box, "icon_coins", "coinstack");
            else if (p.Kind == Rewards.Kind.Crate) Art(box, "art_crate", "tilecrate");
            else if (p.Kind == Rewards.Kind.Part) Art(box, $"art_style_{p.Style}", "tilecrate");
            else Icon(box, icon, "tinticon");
        }

        /// <summary>Puzzle of the day (canvas 73): the day streak, the next milestone, and Play once the level is built.</summary>
        void PuzzleCard(VisualElement parent)
        {
            var c = Add(parent, "row puzzlecard");
            var t = Add(c, "grow");
            Text(t, "PUZZLE OF THE DAY", "lbl puzzlekick");
            var streak = Daily.Streak(DateTime.Today);
            Text(t, streak > 0 ? $"{streak}-day streak" : "Start a streak", "puzzletitle");
            var next = Daily.Milestones.FirstOrDefault(m => m.days > streak);
            Text(t, (next.days > 0 ? $"{next.days} days: {Look(next.prize).name}" : "Every milestone reached") + (Daily.Best > 1 ? $" · best {Daily.Best}" : ""), "puzzlesub");
            if (Daily.SolvedToday(DateTime.Today)) { Text(c, "Solved", "sbtn free puzzlebtn"); return; }
            var b = Text(c, "", "sbtn claim puzzlebtn");
            void Refresh()
            {
                var ready = Daily.Ready(DateTime.Today, WorldDone) != null;
                b.text = ready ? $"Play · +{Daily.Coins}" : "Getting ready…";
                b.EnableInClassList("off", !ready);
            }
            Refresh();
            b.schedule.Execute(Refresh).Every(300);
            b.OnTap(_ =>
            {
                var lv = Daily.Ready(DateTime.Today, WorldDone);
                if (lv == null) return;
                dailyView.style.display = DisplayStyle.None;
                g.PlayDaily(lv);
            });
        }

        public void ShowDaily()
        {
            dailySheet.Clear();
            CloseX(dailySheet, () => dailyView.style.display = DisplayStyle.None);
            Text(dailySheet, "COME BACK EVERY DAY", "lbl orange");
            Text(dailySheet, "Daily", "sheettitle dailytitle");
            PuzzleCard(dailySheet);
            var open = Rewards.CanClaim(DateTime.Today);
            var today = Rewards.Day; // the day the next claim pays
            Text(dailySheet, $"Treats · day {(open ? today + 1 : (today + 6) % 7 + 1)} of 7", "dailysub");
            var grid = Add(dailySheet, "row dailygrid");
            for (var i = 0; i < Rewards.Calendar.Length; i++)
            {
                var p = Rewards.Calendar[i];
                var done = open ? i < today : i < today || today == 0;
                var now = open && i == today;
                var t = Add(grid, (i == 6 ? "dtile wide" : "dtile") + (done ? " done" : "") + (now ? " today" : ""));
                if (i == 6) // the week's prize: same shape as the other days, wider, the crate standing in the middle
                {
                    Text(t, now ? "TODAY" : "DAY 7", "lbl purpletext center");
                    Art(t, "art_crate", "dcrate");
                    Text(t, "Mystery crate", "dname");
                }
                else
                {
                    Text(t, now ? "TODAY" : $"DAY {i + 1}", now ? "lbl orange center" : "lbl center");
                    PrizeIcon(Add(t, $"dicon {Look(p).tint}"), p);
                    Text(t, Look(p).name, "dname");
                }
                if (done) Icon(Add(t, "dtick"), "tick", "dtickicon");
            }
            if (open)
            {
                var p = Rewards.Calendar[today];
                Big(dailySheet, p.Kind == Rewards.Kind.Coins ? $"Collect {p.Amount} coins" : $"Collect: {Look(p).name}", () =>
                {
                    var got = Rewards.Claim(DateTime.Today);
                    if (got?.Kind == Rewards.Kind.Crate) ShowCrate(() => ShowTab("Home"));
                    else ShowTab("Home");
                }, "dailybtn");
            }
            else Text(dailySheet, "Next treat tomorrow", "bigbtn dailybtn off");
            var note = Add(dailySheet, "row dailynote");
            Icon(note, "cal", "notecal");
            Text(note, "Missed a day? No problem. Your next treat waits for you.", "notetext");
            dailyView.style.display = DisplayStyle.Flex;
        }

        /// <summary>Opens one banked crate and shows what it held; back runs on close.</summary>
        public void ShowCrate(Action back)
        {
            if (Rewards.OpenCrate() is not { } p) { back(); return; }
            coins.text = $"{g.TotalTips:N0}";
            crateFrame.Clear();
            var head = Add(crateFrame, "chaphead cratehead");
            Text(head, Rewards.Crates > 0 ? $"{Rewards.Crates} MORE TO OPEN" : "EVERY 3 WINS", "lbl cratekick");
            Text(head, "Mystery crate!", "title cratetitle");
            Art(crateFrame, "art_crate_open", "crateart");
            var (label, name, _, tint) = Look(p);
            var card = Add(crateFrame, "card row prizecard");
            PrizeIcon(Add(card, $"tint big {tint}"), p);
            var col = Add(card, "grow");
            var got = p.Kind == Rewards.Kind.Part && Rewards.Owns(p.Style);
            Text(col, p.Kind == Rewards.Kind.Part ? $"{label} · {Mathf.Min(Rewards.Progress(p.Style), 3)} OF 3" : label, "lbl");
            Text(col, name, "prizename");
            Text(col, p.Kind switch
            {
                Rewards.Kind.Part => got ? "Style unlocked for your fleet" : "Collect 3 to unlock the style",
                Rewards.Kind.Coins => "Added to your coins",
                _ => "Added to your boosters",
            }, "prizesub");
            if (got) Text(card, "UNLOCKED", "newtag");
            var foot = Add(crateFrame, "winfoot cratefoot");
            if (got)
            {
                Big(foot, "Put it on my fleet", () => { Rewards.Wear(p.Style); ShowGarage(p.Style); });
                Text(foot, "Keep it for later", "endlink").OnTap(_ => back());
            }
            else Big(foot, Rewards.Crates > 0 ? "Open the next one" : "Nice!", () => { if (Rewards.Crates > 0) ShowCrate(back); else back(); });
            var also = Add(crateFrame, "cratealso");
            Text(also, "A CRATE CAN ALSO HOLD", "lbl center alsolbl");
            var chips = Add(also, "row alsochips");
            foreach (var x in new[] { "100–250 coins", "Hints", "Extra bays", "Style parts" }) Text(chips, x, "alsochip");
            Feel.Play("win");
            Show(crateView);
        }

        void FillHome()
        {
            var best = g.Best;
            var ci = Chapter(best);
            var (w, first, last) = chapters[ci];
            var info = Worlds[w];
            var fresh = best == first && ci > 0 && Lap(ci) == 1; // a world's twist is new only on its first visit
            kicker.text = fresh ? $"CHAPTER {ci + 1} · NEW" : $"CHAPTER {ci + 1}";
            worldName.text = ChapterName(ci);
            worldName.style.fontSize = Mathf.Clamp(390f / worldName.text.Length, 24, 38); // long names shrink to fit between the Daily and Crate rails
            segs.Clear();
            var count = last - first + 1;
            var parts = Mathf.Min(count, 10); // long worlds: ten segments, each a share of the levels
            for (var k = 0; k < parts; k++) Add(segs, best - first >= (k + 1) * count / parts ? "seg on" : "seg");
            segText.text = $"{Mathf.Clamp(best - first, 0, last - first + 1)} of {last - first + 1} levels";
            var c = g.CrateProgress;
            crateText.text = Rewards.Crates > 0 ? "Open!" : $"Crate {c}/3";
            crateFill.style.width = Length.Percent(Rewards.Crates > 0 ? 100 : 100f * c / 3);
            dailyTag.style.display = Rewards.CanClaim(DateTime.Today) ? DisplayStyle.Flex : DisplayStyle.None;
            Alive(isleArt, Preview ?? info.Key);
            clouds.style.display = info.Dark ? DisplayStyle.None : DisplayStyle.Flex;
            flakes.style.display = info.Key == "winter" ? DisplayStyle.Flex : DisplayStyle.None;

            // The next five levels of this chapter, the one to play first.
            nodes.Clear();
            Add(nodes, "nodeline");
            var from = Mathf.Max(first, Mathf.Min(best, last - 4));
            for (var id = from; id <= Mathf.Min(last, from + 4); id++)
            {
                var band = Levels.Load(id).Band;
                var n = Add(nodes, "node");
                n.EnableInClassList("now", id == best);
                n.EnableInClassList("hard", band == "hard" && id != best);
                Text(n, $"{id}", "nodenum");
                Text(n, BandName(band), "nodeband");
                var lid = id;
                if (id <= best) n.OnTap(_ => Play(lid));
            }
            foreach (var (e, slot) in homeDishes) e.style.backgroundImage = Resources.Load<Texture2D>($"UI/{DishArt(slot, Levels.WorldOf(best))}");
            playSub.text = fresh ? $"Level {best} · New: {info.Twist.ToLowerInvariant()}" : $"Level {best}";
        }

        void Play(int id)
        {
            if (g.LevelId != id || g.Controller.Phase != Phase.Playing) g.Load(id); // else the level is set up already
            ShowIntro();
        }

        // ---------- Journey ----------

        void FillJourney()
        {
            var best = g.Best;
            var cur = Chapter(best);
            journeySub.text = $"{Done} of {chapters[^1].last} levels · {Finished} {(Finished == 1 ? "world" : "worlds")} done";
            journeyList.Clear();
            var path = Add(journeyList, "journeypath");
            path.pickingMode = PickingMode.Ignore;
            var rows = new List<(VisualElement row, VisualElement art, bool right)>();
            VisualElement here = null;
            // A window round where the player is: thousands of levels make ~100 chapters, too many islands to draw.
            var hi = Mathf.Min(chapters.Count - 1, cur + 2);
            var lo = Mathf.Max(0, cur - 4);
            if (openChapter >= 0) lo = Mathf.Min(lo, openChapter);
            for (var i = hi; i >= lo; i--)
            {
                var right = (cur - i) % 2 != 0;
                var (row, art) = Island(i, best, right);
                rows.Add((row, art, right));
                if (i == (openChapter >= 0 ? openChapter : cur)) here = row;
            }
            // The dotted road between the islands, behind them.
            path.generateVisualContent += ctx =>
            {
                var p = ctx.painter2D;
                p.fillColor = Color.white;
                for (var k = 0; k + 1 < rows.Count; k++)
                {
                    var a = rows[k].art.layout;
                    var b = rows[k + 1].art.layout;
                    var ra = rows[k].row.layout;
                    var rb = rows[k + 1].row.layout;
                    var p0 = new Vector2(ra.x + a.x + a.width * (rows[k].right ? 0.45f : 0.55f), ra.y + a.y + a.height * 0.85f);
                    var p3 = new Vector2(rb.x + b.x + b.width * (rows[k + 1].right ? 0.3f : 0.7f), rb.y + b.y + b.height * 0.2f);
                    var bend = rows[k].right ? -90 : 90;
                    var p1 = p0 + new Vector2(bend, 50);
                    var p2 = p3 + new Vector2(bend, -40);
                    for (var t = 0f; t <= 1; t += 0.06f)
                    {
                        var u = 1 - t;
                        var q = u * u * u * p0 + 3 * u * u * t * p1 + 3 * u * t * t * p2 + t * t * t * p3;
                        p.BeginPath();
                        p.Arc(q, 2.5f, 0, 360);
                        p.Fill();
                    }
                }
            };
            journeyList.schedule.Execute(() =>
            {
                path.style.height = journeyList.contentContainer.layout.height;
                path.MarkDirtyRepaint();
                journeyList.scrollOffset = new Vector2(0, Mathf.Max(0, here.layout.y - (openChapter >= 0 ? 80 : 200))); // the current world where the design has it
            }).StartingIn(30);
        }

        /// <summary>One world: its island and a card on the other side. Locked worlds are greyed; open ones list their levels on tap.</summary>
        (VisualElement row, VisualElement art) Island(int i, int best, bool right)
        {
            var (w, first, last) = chapters[i];
            var info = Worlds[w];
            var state = best > last ? "done" : best >= first ? "now" : "locked";
            var row = Add(journeyList, $"isrow {state}");
            var size = state == "now" ? 350 : 220; // live island has more empty margin, so it draws bigger
            var art = Art(row, $"island_{info.Key}", "isart");
            if (state == "now") Alive(art, info.Key);
            art.style.width = size;
            art.style.height = size * 0.88f;
            if (state == "now") art.style.top = -40;
            if (right) art.style.right = state == "now" ? -20 : 20;
            else art.style.left = state == "now" ? -30 : 8;
            row.style.height = state == "now" ? 268 : 212;
            if (state == "locked") art.style.unityBackgroundImageTintColor = new Color(0.86f, 0.88f, 0.9f, 0.75f);
            var card = Add(row, $"card iscard {state}");
            if (right) card.style.left = 22;
            else card.style.right = 14;
            card.style.top = state == "now" ? 58 : state == "locked" ? 46 : 24;
            var n = last - first + 1;
            if (state == "now")
            {
                Text(card, "YOU ARE HERE", "lbl orange");
                Text(card, ChapterName(i), "isname big");
                Add(Add(card, "bar"), "barfill").style.width = Length.Percent(Mathf.Max(4, 100f * (best - first) / n));
                Text(card, $"{best - first} of {n} done", "issmall");
                Text(card, $"Play {best}", "price go").OnTap(e => { e.StopPropagation(); Play(best); });
            }
            else
            {
                var r = Add(card, "row");
                Icon(Add(r, state == "done" ? "isbox ok" : "isbox"), state == "done" ? "tick" : "lock2", "isboxicon");
                var t = Add(r, "col");
                Text(t, ChapterName(i), "isname");
                Text(t, state == "done" ? $"{n} of {n} done" : $"Levels {first}–{last}", state == "done" ? "issmall ok" : "issmall");
            }
            if (state == "locked") return (row, art);
            row.OnTap(_ => { openChapter = openChapter == i ? -1 : i; FillJourney(); });
            if (openChapter == i)
            {
                var picker = Add(row, "row picker");
                for (var id = first; id <= Mathf.Min(last, best); id++)
                {
                    var b = Text(picker, $"{id}", id == best ? "pnode now" : "pnode");
                    var lid = id;
                    b.OnTap(e => { e.StopPropagation(); Play(lid); });
                }
                row.style.height = StyleKeyword.Auto;
            }
            return (row, art);
        }

        // ---------- Shop ----------

        void FillShop()
        {
            var f = shopFrame;
            f.Clear();
            Text(f, "Shop", "h1 warmtitle");
            Text(f, "Earn by playing, or grab freebies", "h1sub warmsub");

            // Free gift: a rewarded ad for coins, three a day (canvas 61).
            var left = Rewards.GiftsLeft(DateTime.Today);
            var hero = At(Add(f, "gifthero"), 16, 172);
            Art(hero, "art_rays", "giftrays");
            Art(hero, "art_coins", "giftart");
            var ht = Add(hero, "gifttext");
            Text(ht, "FREE GIFT", "ribbon");
            var amt = Add(ht, "row giftamount");
            Add(amt, "coin big");
            Text(amt, $"+{Rewards.GiftCoins}", "gifttitle");
            var pips = Add(ht, "row giftpips");
            for (var i = 0; i < Rewards.GiftsADay; i++) Add(pips, i < left ? "gpip on" : "gpip");
            Text(pips, left > 0 ? $"{left} left today" : "Back tomorrow", "pipnote");
            var go = Add(ht, left > 0 && Ads.RewardedReady ? "row gogift" : "row gogift off");
            if (left > 0) LightWhenReady(go);
            Icon(go, "play", "goicon");
            Text(go, "Watch", "gotext");
            if (left > 0) go.OnTap(_ => Ads.ShowRewarded("gift", ok => { if (ok && Rewards.Gift(DateTime.Today)) { Feel.Play("coin"); ShowTab("Shop"); } }));

            Section(f, "Boosters", "Use them in any level", 322);
            var boosters = At(Add(f, "row cards3 even"), 11, 350);
            foreach (var (n, what, ic, tint, item) in new (string, string, string, string, Wallet.Item?)[]
                     {
                         ("Extra bay", "One more tray for this level", "bay2", "green", Wallet.Item.Tray), ("Undo", "Take back your last truck", "undo2", "blue", null),
                         ("Hint", "Shows the best truck to tap", "hint2", "purple", Wallet.Item.Hint),
                     })
            {
                var c = Add(boosters, "bcard");
                var head = Add(c, $"bhead {tint}");
                Icon(Add(head, $"orb {tint}"), ic, "orbicon");
                if (item is Wallet.Item o && Wallet.Owned(o) > 0) Text(head, $"{Wallet.Owned(o)}", "own");
                Text(c, n, "bname");
                Text(c, what, "bdesc");
                Add(c, "grow"); // buttons sit on the card's bottom edge in every card
                if (item is not Wallet.Item it)
                {
                    Text(c, $"{GameHud.FreeUndos} free / level", "sbtn free");
                    Text(c, $"Then {GameHud.UndoPrice} coins", "sbtn soft gap");
                    continue;
                }
                CoinButton(c, Wallet.Price(it), () => Wallet.Buy(it));
                var free = Rewards.FreeLeft(DateTime.Today);
                var ad = AdButton(c, free > 0 ? $"Free · {free} left" : "Free tomorrow", () => Rewards.FreeBooster(DateTime.Today, it));
                ad.AddToClassList("gap");
                if (free == 0) { ad.AddToClassList("off"); ad.SetEnabled(false); }
            }

            // Trails (canvas 66): each card drives its trail live; tap the picture for the preview sheet (canvas 68).
            Section(f, "Trails", "Power up your clean chain", 552);
            var trails = At(Add(f, "row cards3 even"), 11, 580);
            foreach (var d in Trails.All.Skip(1).Where(x => !Trails.Earned.ContainsKey(x.id)))
            {
                var c = Add(trails, Trails.Worn == d.id ? "dcard sel" : "dcard");
                var head = Add(c, "dhead trailhead");
                TrailShow.Attach(Add(head, "trailart"), d.id, ShopShowing);
                Icon(Add(head, "playchip"), "play", "playchipicon");
                head.OnTap(_ => ShowTrail(d.id));
                Text(c, (Trails.Gold(d.id) ? "Gold " : "") + d.name, "bname small");
                Text(c, d.perk, "tperk");
                Add(c, "grow");
                TrailButton(c, d.id, () => ShowTab("Shop"));
            }

            // World trails (canvas 72): one per world, earned by finishing its first chapter. Looks only.
            Section(f, "World trails", "Earned by playing", 800);
            var world = Trails.All.Where(x => Trails.Earned.ContainsKey(x.id)).ToList();
            for (var r = 0; r * 3 < world.Count; r++)
            {
                var row = At(Add(f, "row cards3 even"), 11, 828 + r * 200);
                for (var j = 0; j < 3; j++)
                {
                    if (r * 3 + j >= world.Count) { Add(row, "dcard").style.visibility = Visibility.Hidden; continue; } // keeps the last row's cards the same width
                    var d = world[r * 3 + j];
                    var c = Add(row, Trails.Worn == d.id ? "dcard sel" : "dcard");
                    var head = Add(c, "dhead trailhead");
                    TrailShow.Attach(Add(head, "trailart"), d.id, ShopShowing);
                    Icon(Add(head, "playchip"), "play", "playchipicon");
                    head.OnTap(_ => ShowTrail(d.id));
                    Text(c, (Trails.Gold(d.id) ? "Gold " : "") + d.name, "bname small");
                    Text(c, d.perk, "tperk");
                    Add(c, "grow");
                    TrailButton(c, d.id, () => ShowTab("Shop"));
                }
            }
        }

        bool ShopShowing() => shell.style.display == DisplayStyle.Flex && pages["Shop"].style.display == DisplayStyle.Flex;

        /// <summary>A trail's one card action: On, Wear, buy when the coins are there, else watch towards it.</summary>
        void TrailButton(VisualElement c, string id, Action after)
        {
            var d = Trails.All.First(x => x.id == id);
            if (Trails.Worn == id) Text(c, "On", "sbtn free");
            else if (Trails.Owns(id)) Text(c, "Wear", "sbtn claim").OnTap(_ => { Trails.Wear(id); after(); });
            else if (Trails.Earned.ContainsKey(id)) Text(c, "Locked", "sbtn soft");
            else if (Wallet.Coins >= d.price) CoinButton(c, d.price, () => Trails.Buy(id), after);
            else AdButton(c, $"{Trails.Progress(id)} / {d.ads}", () => Trails.Step(id), after);
        }

        /// <summary>The trail preview sheet (canvas 68): the trail driving live, what it does, and how to get it.</summary>
        public void ShowTrail(string id)
        {
            var d = Trails.All.First(x => x.id == id);
            trailSheet.Clear();
            trailView.style.display = DisplayStyle.Flex;
            CloseX(trailSheet, () => trailView.style.display = DisplayStyle.None);
            var tr = Add(trailSheet, "row");
            Text(tr, (Trails.Gold(id) ? "Gold " : "") + d.name, "sheettitle trailtitle");
            Text(tr, "TRAIL", "trailchip");
            TrailShow.Attach(Add(trailSheet, "trailstage"), id, () => trailView.style.display == DisplayStyle.Flex && ShopShowing());
            foreach (var (badge, head, rest) in new[]
                     {
                         ("1", "Serve trucks clean.", "From bronze the trail flies, and grows to a blaze at gold."),
                         Trails.Earned.TryGetValue(id, out var ew)
                             ? ("+", "Looks only.", $"Earned by finishing {Worlds[ew].Name}'s first chapter.")
                             : ("+", "Its perk:", d.perk.Substring(0, 1).ToLower() + d.perk[1..] + "."),
                         ("★", Trails.Gold(id) ? "Gold earned." : "Hit a gold chain wearing it", Trails.Gold(id) ? "You turned it gold." : "to turn it gold. Can't be bought."),
                     })
            {
                var r = Add(trailSheet, "row trow");
                Text(Add(r, "tbadge"), badge, "tbadgetext");
                Text(r, $"<b>{head}</b> {rest}", "trowtext");
            }
            var acts = Add(trailSheet, "row tacts");
            void Again() { ShowTab("Shop"); ShowTrail(id); }
            if (Trails.Worn == id) Text(acts, "Wearing", "sbtn free");
            else if (Trails.Owns(id)) Text(acts, "Wear", "sbtn claim").OnTap(_ => { Trails.Wear(id); Again(); });
            else if (Trails.Earned.TryGetValue(id, out var lw)) Text(acts, $"Finish {Worlds[lw].Name} to earn", "sbtn soft");
            else
            {
                AdButton(acts, $"Watch · {Trails.Progress(id)} / {d.ads}", () => Trails.Step(id), Again);
                CoinButton(acts, d.price, () => Trails.Buy(id), Again);
            }
        }

        static void Section(VisualElement f, string title, string chip, float y)
        {
            var r = At(Add(f, "row sec"), 20, y);
            Text(r, title, "sectitle");
            Text(r, chip, "secchip");
        }

        /// <summary>Spend coins; greyed when short. after runs on success.</summary>
        VisualElement CoinButton(VisualElement parent, int price, Func<bool> buy, Action after = null)
        {
            var b = Add(parent, Wallet.Coins >= price ? "row sbtn coin" : "row sbtn coin off");
            Add(b, "coin mid");
            Text(b, $"{price:N0}", "sbtntext");
            b.OnTap(_ =>
            {
                if (!buy()) return;
                Feel.Play("coin");
                coins.text = $"{g.TotalTips:N0}";
                (after ?? (() => ShowTab(current)))();
            });
            return b;
        }

        /// <summary>A sheet's X, in its corner: kept above whatever the sheet adds after it (a full-width title), so it gets the tap.</summary>
        void CloseX(VisualElement sheet, Action close)
        {
            var x = Add(sheet, "round closebtn");
            Icon(x, "close", "closeicon");
            x.OnTap(_ => close());
            sheet.schedule.Execute(x.BringToFront);
        }

        /// <summary>An ad button drawn while the next ad was still loading lights up once it is ready (a capped one stays off).</summary>
        static void LightWhenReady(VisualElement b) =>
            b.schedule.Execute(() => { if (b.enabledSelf) b.EnableInClassList("off", !Ads.RewardedReady); }).Every(500);

        /// <summary>A rewarded ad; reward runs only if it was watched through.</summary>
        VisualElement AdButton(VisualElement parent, string label, Action reward, Action after = null)
        {
            var b = Add(parent, Ads.RewardedReady ? "row sbtn ad" : "row sbtn ad off");
            LightWhenReady(b);
            Icon(b, "play", "sbtnicon");
            Text(b, label, "sbtntext");
            b.OnTap(_ => Ads.ShowRewarded("shop", ok =>
            {
                if (!ok) return;
                reward();
                Feel.Play("coin");
                (after ?? (() => ShowTab(current)))();
            }));
            return b;
        }

        /// <summary>A style's one action: On, Wear, watch towards it, crate parts, or buy.</summary>
        void StyleButton(VisualElement c, string id, Action after)
        {
            var d = Rewards.Styles.First(x => x.id == id);
            if (Rewards.Worn == id) Text(c, "On", "sbtn free");
            else if (Rewards.Owns(id)) Text(c, "Wear", "sbtn claim").OnTap(_ => { Rewards.Wear(id); after(); });
            else if (d.ads > 0) AdButton(c, $"{Rewards.Progress(id)} / {d.ads}", () => Rewards.Step(id), after);
            else if (d.parts > 0) Text(c, $"{Rewards.Progress(id)}/{d.parts} parts", "sbtn soft");
            else CoinButton(c, d.price, () => Rewards.BuyStyle(id), after);
        }
        // ---------- Garage ----------

        string garageStyle = "classic";
        const string GarageTruck = "truck_red";

        /// <summary>The Garage with a style already picked (from a crate).</summary>
        public void ShowGarage(string style)
        {
            ShowTab("Garage");
            garageStyle = style;
            FillGarage();
            Turntable.Show(GarageTruck, style);
        }

        void FillGarage()
        {
            var f = garageFrame;
            f.Clear();
            Text(f, "Garage", "h1 warmtitle");
            Text(f, "Your whole fleet wears one style", "h1sub warmsub");
            var stage = Add(f, "stage");
            Turntable.Attach(stage, GarageTruck, () => shell.style.display == DisplayStyle.Flex && pages["Garage"].style.display == DisplayStyle.Flex);
            Text(f, "Drag to spin", "secchip spinchip");
            void Redo() { coins.text = $"{g.TotalTips:N0}"; FillGarage(); Turntable.Show(GarageTruck, garageStyle); }

            // The picked style: try it on, then wear, watch or buy (canvas 63).
            var d = Rewards.Styles.First(x => x.id == garageStyle);
            var stack = At(Add(f, "gstack"), 16, 368); // the info card, then the set below it at whatever height the card takes
            var info = Add(stack, "bcard styleinfo");
            var top = Add(info, "row");
            var col = Add(top, "grow");
            Text(col, d.name, "infoname");
            Text(col, Rewards.Worn == d.id ? "Every truck in your fleet wears it" : Rewards.Owns(d.id) ? "Yours to wear" : "Trying it on your fleet", "infosub");
            if (!Rewards.Owns(d.id)) Text(top, "NEW", "secchip newchip");
            else if (Rewards.Worn == d.id) Text(top, "WEARING", "secchip wearchip");
            Text(info, StyleWhat[d.id], "infowhat");
            var acts = Add(info, "row infoacts");
            if (Rewards.Worn == d.id) acts.style.display = DisplayStyle.None; // the WEARING tag says it
            else if (Rewards.Owns(d.id)) StyleButton(acts, d.id, Redo);
            else
            {
                if (d.price > 0) CoinButton(acts, d.price, () => Rewards.BuyStyle(d.id) && Rewards.Wear(d.id), Redo);
                if (d.ads > 0) AdButton(acts, $"{Rewards.Progress(d.id)} / {d.ads} ads", () => { if (Rewards.Step(d.id)) Rewards.Wear(d.id); }, Redo);
                if (d.parts > 0) Text(acts, $"{Rewards.Progress(d.id)}/{d.parts} crate parts", "sbtn soft");
            }

            var owned = Rewards.Styles.Count(x => Rewards.Owns(x.id));
            var sec = Add(stack, "row sec flow");
            Text(sec, "Night Market set", "sectitle");
            Text(sec, $"{owned} of {Rewards.Styles.Length}", "secchip");
            var bar = Add(stack, "row setbar");
            for (var i = 0; i < Rewards.Styles.Length; i++) Add(bar, i < owned ? "setseg on" : "setseg");
            Text(stack, owned == Rewards.Styles.Length ? "Set bonus on: +10% coins on every win" : "Finish the set: +10% coins on every win", "setnote");
            var tiles = Add(stack, "row cards4");
            foreach (var s in Rewards.Styles)
            {
                var c = Add(tiles, s.id == garageStyle ? "dcard tile sel" : "dcard tile");
                Art(Add(c, $"dhead {s.id}"), $"art_style_{s.id}", "dart");
                Text(c, s.name, "bname tiny");
                Text(c, Rewards.Worn == s.id ? "On" : Rewards.Owns(s.id) ? "Owned" : s.ads > 0 ? $"{s.price:N0} or ads" : s.parts > 0 ? $"{Rewards.Progress(s.id)}/{s.parts} parts" : $"{s.price:N0} coins",
                    Rewards.Worn == s.id ? "tilefoot ok" : "tilefoot");
                var id = s.id;
                c.OnTap(_ => { garageStyle = id; Redo(); });
            }
        }

        static readonly Dictionary<string, string> StyleWhat = new()
        {
            ["classic"] = "The market's own paint, clean and simple",
            ["neon"] = "Glowing tubes, a dish halo and pink underglow",
            ["retro"] = "Chequered trim, chrome rails, a bulb marquee",
            ["lantern"] = "Paper lanterns on the awnings and the roof",
        };

        // ---------- Festival ----------

        void FillFestival()
        {
            var f = festFrame;
            f.Clear();
            var paid = Stats.PayFestival(); // stops reached since the last win
            coins.text = $"{g.TotalTips:N0}";
            var week = Stats.ThisWeek;
            var banner = Add(f, "card banner");
            foreach (var (c, cls) in new[] { ("red", "bd1"), ("yellow", "bd2"), ("blue", "bd3") }) Art(banner, DishArt(c, Levels.WorldOf(g.Best)), $"bannerdish {cls}");
            Text(banner, "THIS WEEK", "lbl light");
            Text(banner, Here.Feast, "bannertitle");
            Text(banner, "Serve orders in any level. Prizes at 25, 50, 75 and 100.", "bannertext");
            Text(banner, Left(Stats.WeekLeft), "bannerchip");
            var orders = Add(f, "card ordercard");
            var oh = Add(orders, "row");
            Text(oh, "Your orders", "cardname grow");
            var count = Add(oh, "row");
            Text(count, $"{Mathf.Min(week, 100)}", "ordercount");
            Text(count, " / 100", "ordercount dim");
            var track = Add(orders, "ordertrack");
            Add(track, "orderfill").style.width = Length.Percent(Mathf.Min(100, week));
            foreach (var (x, ic) in new[] { (25, "tick"), (50, null), (75, "gift"), (100, "crown") })
            {
                var stop = Add(track, "stop");
                stop.style.left = Length.Percent(x);
                var got = week >= x;
                var box = Add(stop, got ? "stopbox got" : "stopbox");
                if (got) Icon(box, "tick", "stopicon s-got");
                else if (ic == null) Add(box, "coin");
                else Icon(box, ic, $"stopicon s-{ic}");
                Text(stop, $"{x}", "stoplabel");
            }
            if (paid is { } p) Text(orders, $"Prize collected for {p.at} orders!", "festpaid");
            // Friends need accounts, which don't exist yet: your own row is real, the others wait as empty places.
            var leader = Add(f, "card leader");
            Text(leader, "FRIENDS AND NEARBY", "lbl pad");
            for (var k = 1; k <= 3; k++)
            {
                var r = Add(leader, "row lrow");
                Text(r, $"{k}", $"medal m{k}");
                Add(r, "lavatar empty");
                Add(r, "lbar");
            }
            Text(leader, "···", "ldots");
            var me = Add(leader, "row lrow me");
            Text(me, "–", "medal");
            Add(me, "lavatar");
            Text(me, "You", "lname grow");
            Text(me, $"{week}", "lscore");
        }

        // ---------- Profile ----------

        public void ShowProfile()
        {
            var best = g.Best;
            var rush = Stats.Get(Stats.Rush);
            var f = profileFrame;
            f.Clear();
            var head = Add(f, "phead");
            Icon(Add(head, "bigavatar"), "user", "bigavicon");
            Text(head, "Snack Chef", "pname");
            Text(head, $"{Here.Name} · level {best}", "psub");
            var stats = Add(f, "row cards3 pstats");
            foreach (var (v, k) in new[] { ($"{Done}", "levels"), ($"{Stats.Get(Stats.Dishes)}", "orders"), (rush > 1 ? $"{rush}" : "-", "best combo") })
            {
                var s = Add(stats, "fact white");
                Text(s, v, "factval");
                Text(s, k, "factkey");
            }
            bool WorldDone(World w) => g.Best > chapters.First(c => c.world == w).last; // the first visit: worlds repeat after 60
            var badges = new List<(string name, string icon, bool got)>
            {
                ("First clear", "tick", PlayerPrefs.GetInt("snackjam.wins") > 0), ("Night done", "moon", WorldDone(World.Night)), ("Beach done", "star", WorldDone(World.Beach)),
                ("Combo ×5", "flame", rush >= 5), ("Winter done", "snow", WorldDone(World.Snow)), ("City done", "festival", WorldDone(World.Park)), ("Feast top 3", "crown", false),
            };
            var bc = Add(f, "card badgecard");
            Text(bc, $"BADGES · {badges.Count(b => b.got)} OF {badges.Count}", "lbl pad");
            var br = Add(bc, "row badges");
            foreach (var (name, icon, got) in badges.OrderBy(b => !b.got).Take(5))
            {
                var b = Add(br, got ? "badge2" : "badge2 off");
                Icon(Add(b, "bdot"), icon, "bicon");
                Text(b, name, "bname");
            }
            var set = Add(f, "card setcard");
            Text(set, "SETTINGS", "lbl pad");
            Setting(set, "Sound", () => Feel.SoundOn, v => Feel.SoundOn = v);
            Setting(set, "Music", () => Feel.MusicOn, v => Feel.MusicOn = v);
            var r = Add(set, "row settingrow"); // ponytail: Language and Restore purchases return with translations and IAP
            Text(r, "Privacy", "settingname");
            Add(r, "spacer");
            Icon(r, "chev", "chevicon");
            r.OnTap(_ => Ads.ShowPrivacyOptions(() => { }));
            var back = Add(f, "round backbtn"); // added last: the full-width header above would sit on top of it
            Icon(back, "back2", "backicon");
            back.OnTap(_ => ShowHome());
            Show(profile);
        }

        internal static void Setting(VisualElement parent, string name, Func<bool> get, Action<bool> set)
        {
            var r = Add(parent, "row settingrow");
            Text(r, name, "settingname");
            Add(r, "spacer");
            var sw = Add(r, "switch");
            Add(sw, "knob");
            void Sync() => sw.EnableInClassList("on", get());
            sw.OnTap(_ => { set(!get()); Sync(); });
            Sync();
        }

        // ---------- Level intro ----------

        static readonly Dictionary<string, (string title, string sub)> BandText = new()
        {
            ["tutorial"] = ("Learn the ropes", "Take it slow. Every truck needs a tray and its dish."),
            ["easy"] = ("Warm-up", "The crowd is easy going. Get every truck out and filled."),
            ["medium"] = ("Lunch rush", "The crowd is hungry. Get every truck out of the lot and filled."),
            ["hard"] = ("Hard level", "A tight lot. Plan a few moves ahead."),
        };

        /// <summary>The sheet before a level, over its board: what it holds and any new rule.</summary>
        public void ShowIntro()
        {
            var lv = g.Controller.Level;
            var info = Worlds[lv.World];
            var band = BandText.ContainsKey(lv.Band ?? "") ? lv.Band : "medium";
            var (title, sub) = BandText[band];
            var isNew = lv.Tutorial != null && chapters.Any(c => c.first == lv.Id) && lv.World != World.Night;
            sheet.Clear();
            CloseX(sheet, () => ShowHome());
            Text(sheet, $"{info.Name.ToUpperInvariant()} · {BandName(band).ToUpperInvariant()}", "lbl");
            Text(sheet, $"Level {lv.Id}", "sheettitle");
            var tw = Add(sheet, "row twist");
            var pic = Add(tw, "twistart");
            var snow = lv.World == World.Snow;
            Art(pic, snow ? "art_truck_blue_plain" : "art_truck_red_plain", "twisttruck");
            Add(pic, "twistdish").style.backgroundImage = BoardView.DishIcon(snow ? Dish.Blue : Dish.Red); // SJ-40: this world's dish on the roof
            if (lv.World == World.Snow && isNew) { Add(pic, "twistveil"); Text(pic, "2", "twistnum"); }
            if (lv.World == World.Canyon && isNew) { Add(pic, "twistshackle"); Add(Add(pic, "twistlock"), "twisthole"); }
            if (lv.World == World.Blossom && isNew) { Add(pic, "twistloop"); Add(pic, "twistloop right"); Add(pic, "twistknot"); }
            if (lv.World == World.Harbour && isNew) { Add(pic, "twisthull"); Add(pic, "twistcabin"); }
            if (lv.World == World.Harvest && isNew) { Add(pic, "twisttractor"); Add(pic, "twistwheel"); Add(pic, "twistwheel front"); }
            var tt = Add(tw, "grow");
            Text(tt, isNew ? "NEW" : lv.Tutorial != null ? "HEADS UP" : "TODAY", "lbl blue");
            var body = lv.Tutorial ?? sub;
            if (isNew && body.StartsWith("Snowed in! ")) body = body["Snowed in! ".Length..];
            Text(tt, isNew ? info.Twist : title, "twisttitle");
            Text(tt, body, "twisttext");
            var stats = Add(sheet, "row cards3 facts");
            foreach (var (v, k) in new[] { (lv.Trucks.Count, "trucks"), (lv.Sand.Count, "stands"), (lv.Bays, "trays") })
            {
                var s = Add(stats, "fact");
                Text(s, $"{v}", "factval");
                Text(s, k, "factkey");
            }
            var wins = Daily.Wins; // win streak (canvas 73): what the next wins pay
            if (wins > 0)
            {
                var ws = Add(sheet, "winstreak");
                Text(ws, $"{wins} {(wins == 1 ? "win" : "wins")} in a row", "winstreaktitle");
                Text(ws, wins < 3 ? $"{3 - wins} more for a free Hint · a loss resets" : $"{5 - wins} more for a free Extra bay · a loss resets", "winstreaksub");
            }
            Big(sheet, "Play", Hide);
            Show(intro);
        }

        // ---------- Chapter complete ----------

        /// <summary>True when the level just won finishes its chapter and another chapter follows.</summary>
        public bool EndsChapter(int id)
        {
            var i = chapters.FindIndex(c => c.last == id);
            return i >= 0 && i < chapters.Count - 1;
        }

        public void ShowChapter(int finished)
        {
            var i = Chapter(finished) + 1;
            var (nw, nfirst, nlast) = chapters[i];
            var next = Worlds[nw];
            Sky(chapterView, next);
            var f = chapterFrame;
            f.Clear();
            if (next.Key == "winter") Flakes(f, new[] { (40, 160), (120, 250), (350, 140), (300, 330), (70, 420), (250, 110), (330, 520) });
            var head = Add(f, "chaphead");
            var back = Lap(i) > 1; // worlds come round again after level 60, with mixed twists
            Text(head, back ? $"BACK AGAIN · CHAPTER {i + 1}" : $"NEW WORLD · CHAPTER {i + 1}", "kickerchip big");
            Text(head, ChapterName(i), "title chaptitle");
            var art = Add(f, "chapisle");
            Alive(art, next.Key);
            art.schedule.Execute(() => art.style.translate = new Translate(0, -2.5f - Mathf.Sin(Time.unscaledTime * Mathf.PI / 2) * 2.5f)).Every(16);
            var c = Add(f, "card row chapcard");
            Text(Add(c, "chapbox"), next.Key == "winter" ? "2" : $"{i + 1}", "chapnum");
            var t = Add(c, "grow");
            Text(t, back ? "Bigger lots, mixed twists" : next.Twist, "cardname big");
            Text(t, $"{nlast - nfirst + 1} levels · {nfirst} to {nlast}", "cardsub");
            foreach (var id in Trails.EarnWorlds(WorldDone)) // the world just finished hands over its trail
                Text(f, $"New trail earned: {Trails.Name(id)}! Wear it from the Shop.", "chaptrail");
            Big(f, "Let's go", () => { g.Load(nfirst); ShowIntro(); }, "chapgo");
            Show(chapterView);
        }
    }
}
