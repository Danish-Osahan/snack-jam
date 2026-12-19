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
        readonly VisualElement shopFrame, garageFrame, festFrame, profileFrame, splashFrame, chapterFrame, sheet, dailyView, dailySheet, crateView, crateFrame;
        readonly Label dailyTag;

        public bool Owns(VisualElement e) => screens.Contains(e);
        public bool Open => screens.Any(s => s.style.display == DisplayStyle.Flex);
        public bool IntroOpen => intro.style.display == DisplayStyle.Flex;
        public int LevelId => g.LevelId;
        public float Shift => shift;
        public World World => g.Controller.Level.World;

        public Menus(VisualElement root, SnackJamGame game)
        {
            g = game;
            foreach (var id in Levels.All())
            {
                var w = Levels.Load(id).World;
                if (chapters.Count > 0 && chapters[^1].world == w) chapters[^1] = (w, chapters[^1].first, id);
                else chapters.Add((w, id, id));
            }

            // ---------- Shell: one page at a time, the shared header and tab bar on top ----------
            shell = Screen(root, "shell");
            foreach (var t in Tabs) pages[t] = Add(shell, "page");
            var hf = Frame(shell);
            hf.pickingMode = PickingMode.Ignore;
            header = Add(hf, "row header");
            var avatar = Add(header, "round avatar");
            Icon(avatar, "user", "avicon");
            avatar.RegisterCallback<ClickEvent>(_ => ShowProfile());
            Add(header, "spacer").pickingMode = PickingMode.Ignore;
            var pill = Add(header, "row pill");
            Add(pill, "coin big");
            coins = Text(pill, "", "pilltext");
            var gear = Add(header, "round");
            Icon(gear, "gear2", "gearicon");
            gear.RegisterCallback<ClickEvent>(_ => ShowProfile());
            hf.pickingMode = header.pickingMode = PickingMode.Ignore;
            tabbar = Add(shell, "row tabbar");
            foreach (var t in Tabs)
            {
                var tab = Add(tabbar, "tab");
                Icon(tab, t.ToLowerInvariant(), "tabicon");
                Text(tab, t, "tablabel");
                if (t is "Shop" or "Garage") Add(tab, "tabdot");
                var name = t;
                tab.RegisterCallback<ClickEvent>(_ => ShowTab(name));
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
            daily.RegisterCallback<ClickEvent>(_ => ShowDaily());
            var crate = Add(homeFrame, "rail r-right");
            crate.RegisterCallback<ClickEvent>(_ => { if (Rewards.Crates > 0) ShowCrate(() => ShowTab("Home")); });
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
            foreach (var (x, y, c) in new[] { (74, 45, "red"), (112, 30, "blue"), (150, 16, "yellow") })
            {
                var b = Add(isleArt, "bub");
                b.style.left = x;
                b.style.top = y;
                Add(b, "bubtail");
                Art(b, $"dish_{c}", "bubdish");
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
            play.RegisterCallback<ClickEvent>(_ => Play(g.Best));

            // ---------- Journey (canvas TabJourney): the worlds float upward, the one you are on is alive ----------
            var jf = Frame(pages["Journey"]);
            Text(jf, "Journey", "h1");
            journeySub = Text(jf, "", "h1sub");
            journeyList = List(pages["Journey"]);
            journeyList.AddToClassList("journeylist");

            // ---------- Shop, Garage, Festival (canvas TabShop, TabGarage, TabFestival): filled when shown ----------
            shopFrame = ScrollFrame(pages["Shop"], 690);
            garageFrame = ScrollFrame(pages["Garage"], 728);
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
        }

        public void Hide() => Show(null);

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
        static void Sky(VisualElement e, WorldInfo w)
        {
            e.style.backgroundImage = Resources.Load<Texture2D>($"UI/sky_{w.Key}");
            e.EnableInClassList("dark", w.Dark);
        }

        static VisualElement Big(VisualElement parent, string text, Action click, string extra = "")
        {
            var b = Text(parent, text, $"bigbtn {extra}");
            b.RegisterCallback<ClickEvent>(_ => click());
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
            sheet.style.paddingBottom = dailySheet.style.paddingBottom = Mathf.Max(34, bottomInset + 16);
        }

        int Chapter(int id) => Mathf.Max(0, chapters.FindIndex(c => id >= c.first && id <= c.last));
        int Done => Mathf.Clamp(g.Best - 1, 0, chapters[^1].last);
        int Finished => chapters.Count(c => g.Best > c.last);
        WorldInfo Here => Worlds[chapters[Chapter(g.Best)].world];
        static string BandName(string band) => band switch { "tutorial" => "Tutorial", "easy" => "Easy", "hard" => "Hard", _ => "Medium" };
        static string Left(TimeSpan t) => t.TotalHours >= 24 ? $"{(int)t.TotalDays}d {t.Hours}h left" : $"{t.Hours}h {t.Minutes}m left";

        // ---------- Splash ----------

        /// <summary>Cold start: the logo while the first level is set up, then Home (or straight into the level for new players).</summary>
        public void ShowSplash(Action then)
        {
            var w = Here;
            Sky(splash, w);
            splashFrame.Clear();
            if (w.Key == "winter") Flakes(splashFrame, new[] { (40, 160), (120, 250), (350, 140), (300, 330), (70, 420), (250, 110), (330, 520) });
            var head = Add(splashFrame, "splashhead");
            Text(head, "Snack\nJam", "title logo");
            Text(head, "Clear the lot. Feed the crowd.", "tagline");
            var isle = Add(splashFrame, "splashisle");
            Alive(isle, w.Key);
            var load = Add(splashFrame, "loadbox");
            var fill = Add(Add(load, "loadtrack"), "loadfill");
            Text(load, "Warming up the trucks…", "loadtext");
            Show(splash);
            var t0 = Time.unscaledTime;
            splash.schedule.Execute(() =>
            {
                fill.style.width = Length.Percent(Mathf.Clamp01((Time.unscaledTime - t0) / SplashTime) * 100);
                isle.style.translate = new Translate(0, -2.5f - Mathf.Sin(Time.unscaledTime * Mathf.PI / 2) * 2.5f);
            }).Every(16).Until(() => Time.unscaledTime - t0 > SplashTime);
            splash.schedule.Execute(() => { if (splash.style.display == DisplayStyle.Flex) then(); }).StartingIn((long)(SplashTime * 1000) + 150);
        }

        // ---------- Shell ----------

        public void ShowHome() { Analytics.Leave(); ShowTab("Home"); }

        public void ShowTab(string name)
        {
            coins.text = $"{g.TotalTips:N0}";
            dailyView.style.display = DisplayStyle.None;
            foreach (var (k, p) in pages) p.style.display = k == name ? DisplayStyle.Flex : DisplayStyle.None;
            foreach (var (k, t) in tabs) t.EnableInClassList("on", k == name);
            var plain = name is "Shop" or "Festival"; // shop and event pages sit on flat grey, as designed
            if (plain) { shell.style.backgroundImage = StyleKeyword.None; shell.RemoveFromClassList("dark"); }
            else Sky(shell, Here);
            switch (name)
            {
                case "Home": FillHome(); break;
                case "Journey": openChapter = -1; FillJourney(); break;
                case "Shop": FillShop(); break;
                case "Garage": garageDecal = Rewards.On(garageTruck); FillGarage(); Turntable.Show(Model(garageTruck)); break;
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
            _ => ("DECAL", p.Decal, Rewards.Decals.First(d => d.name == p.Decal).icon, Rewards.Decals.First(d => d.name == p.Decal).tint),
        };

        static void PrizeIcon(VisualElement box, Rewards.Prize p)
        {
            var (_, _, icon, _) = Look(p);
            if (p.Kind == Rewards.Kind.Coins) Art(box, "icon_coins", "coinstack");
            else if (p.Kind == Rewards.Kind.Crate) Art(box, "art_crate", "tilecrate");
            else Icon(box, icon, "tinticon");
        }

        public void ShowDaily()
        {
            dailySheet.Clear();
            var close = Add(dailySheet, "round closebtn");
            Icon(close, "close", "closeicon");
            close.RegisterCallback<ClickEvent>(_ => dailyView.style.display = DisplayStyle.None);
            Text(dailySheet, "A TREAT FOR EVERY DAY YOU PLAY", "lbl orange");
            Text(dailySheet, "Daily treats", "sheettitle dailytitle");
            var open = Rewards.CanClaim(DateTime.Today);
            var today = Rewards.Day; // the day the next claim pays
            Text(dailySheet, $"Day {(open ? today + 1 : (today + 6) % 7 + 1)} of 7", "dailysub");
            var grid = Add(dailySheet, "row dailygrid");
            for (var i = 0; i < Rewards.Calendar.Length; i++)
            {
                var p = Rewards.Calendar[i];
                var done = open ? i < today : i < today || today == 0;
                var now = open && i == today;
                var t = Add(grid, (i == 6 ? "dtile wide" : "dtile") + (done ? " done" : "") + (now ? " today" : ""));
                if (i == 6)
                {
                    Art(t, "art_crate", "dcrate");
                    var col = Add(t, "col");
                    Text(col, now ? "TODAY" : "DAY 7", "lbl purpletext");
                    Text(col, "Mystery crate", "dname");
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
            Text(col, label, "lbl");
            Text(col, name, "prizename");
            Text(col, p.Kind switch
            {
                Rewards.Kind.Decal => "A new look for your trucks",
                Rewards.Kind.Coins => "Added to your coins",
                _ => "Added to your boosters",
            }, "prizesub");
            if (p.Kind == Rewards.Kind.Decal) Text(card, "NEW", "newtag");
            var foot = Add(crateFrame, "winfoot cratefoot");
            if (p.Kind == Rewards.Kind.Decal)
            {
                Big(foot, "Put it on a truck", () => ShowGarage(p.Decal));
                Text(foot, "Keep it for later", "endlink").RegisterCallback<ClickEvent>(_ => back());
            }
            else Big(foot, Rewards.Crates > 0 ? "Open the next one" : "Nice!", () => { if (Rewards.Crates > 0) ShowCrate(back); else back(); });
            var also = Add(crateFrame, "cratealso");
            Text(also, "A CRATE CAN ALSO HOLD", "lbl center alsolbl");
            var chips = Add(also, "row alsochips");
            foreach (var x in new[] { "100–250 coins", "Hints", "Extra bays", "Decals" }) Text(chips, x, "alsochip");
            Feel.Play("win");
            Show(crateView);
        }

        void FillHome()
        {
            var best = g.Best;
            var ci = Chapter(best);
            var (w, first, last) = chapters[ci];
            var info = Worlds[w];
            kicker.text = best == first && ci > 0 ? $"CHAPTER {ci + 1} · NEW" : $"CHAPTER {ci + 1}";
            worldName.text = info.Name;
            segs.Clear();
            for (var i = first; i <= last; i++) Add(segs, i < best ? "seg on" : "seg");
            segText.text = $"{Mathf.Clamp(best - first, 0, last - first + 1)} of {last - first + 1} levels";
            var c = g.CrateProgress;
            crateText.text = Rewards.Crates > 0 ? "Open!" : $"Crate {c}/3";
            crateFill.style.width = Length.Percent(Rewards.Crates > 0 ? 100 : 100f * c / 3);
            dailyTag.style.display = Rewards.CanClaim(DateTime.Today) ? DisplayStyle.Flex : DisplayStyle.None;
            Alive(isleArt, info.Key);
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
                if (id <= best) n.RegisterCallback<ClickEvent>(_ => Play(lid));
            }
            playSub.text = best == first && ci > 0 ? $"Level {best} · New: {info.Twist.ToLowerInvariant()}" : $"Level {best}";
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
            for (var i = chapters.Count - 1; i >= 0; i--)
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
            var size = state == "now" ? 270 : 220;
            var art = Art(row, $"island_{info.Key}", "isart");
            if (state == "now") Alive(art, info.Key);
            art.style.width = size;
            art.style.height = size * 0.88f;
            if (right) art.style.right = state == "now" ? 14 : 20;
            else art.style.left = 8;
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
                Text(card, info.Name, "isname big");
                Add(Add(card, "bar"), "barfill").style.width = Length.Percent(Mathf.Max(4, 100f * (best - first) / n));
                Text(card, $"{best - first} of {n} done", "issmall");
                Text(card, $"Play {best}", "price go").RegisterCallback<ClickEvent>(e => { e.StopPropagation(); Play(best); });
            }
            else
            {
                var r = Add(card, "row");
                Icon(Add(r, state == "done" ? "isbox ok" : "isbox"), state == "done" ? "tick" : "lock2", "isboxicon");
                var t = Add(r, "col");
                Text(t, info.Name, "isname");
                Text(t, state == "done" ? $"{n} of {n} done" : $"Levels {first}–{last}", state == "done" ? "issmall ok" : "issmall");
            }
            if (state == "locked") return (row, art);
            row.RegisterCallback<ClickEvent>(_ => { openChapter = openChapter == i ? -1 : i; FillJourney(); });
            if (openChapter == i)
            {
                var picker = Add(row, "row picker");
                for (var id = first; id <= Mathf.Min(last, best); id++)
                {
                    var b = Text(picker, $"{id}", id == best ? "pnode now" : "pnode");
                    var lid = id;
                    b.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); Play(lid); });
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
            Text(f, "Shop", "h1");
            Text(f, "Boosters help when a lot gets stuck", "h1sub");
            var bundle = At(Add(f, "card bundle"), 16, 176);
            Art(bundle, "art_truck_yellow", "bundleart");
            var bt = Add(bundle, "bundletext");
            Text(bt, $"{Here.Name.Split(' ')[0].ToUpperInvariant()} BUNDLE · BEST VALUE", "lbl gold"); // no countdown: it never runs out
            Text(bt, "3 Extra bays\n+ 2,000 coins", "bundletitle");
            PriceButton(bt, Store.Bundle, "price bundleprice");
            At(Text(f, "BOOSTERS", "lbl"), 22, 330);
            var boosters = At(Add(f, "row cards3"), 11, 348);
            foreach (var (n, what, ic, tint, item) in new (string, string, string, string, Wallet.Item?)[]
                     {
                         ("Extra bay", "One more tray for this level", "bay2", "green", Wallet.Item.Tray), ("Undo", "Take back your last truck", "undo2", "blue", null),
                         ("Hint", "Shows the best truck to tap", "hint2", "purple", Wallet.Item.Hint),
                     })
            {
                var c = Add(boosters, "card booster");
                Text(c, item is Wallet.Item o ? $"×{Wallet.Owned(o)}" : "free", "owned");
                Icon(Add(c, $"tint {tint}"), ic, "tinticon");
                Text(c, n, "cardname");
                Text(c, what, "cardwhat");
                if (item is not Wallet.Item it) { Text(c, "Always free", "price soft"); continue; }
                var p = Add(c, Wallet.Coins >= Wallet.Price(it) ? "row price" : "row price off");
                Add(p, "coin mid");
                Text(p, $"{Wallet.Price(it)}", "pricetext");
                p.RegisterCallback<ClickEvent>(_ =>
                {
                    if (!Wallet.Buy(it)) return;
                    Feel.Play("coin");
                    ShowTab("Shop"); // new counts and balance
                });
            }
            At(Text(f, "COINS", "lbl"), 22, 534);
            var packs = At(Add(f, "row cards3"), 11, 552);
            foreach (var (n, pack, best) in new[] { (3, Store.Coins500, false), (6, Store.Coins1500, true), (9, Store.Coins4000, false) })
            {
                var c = Add(packs, "card pack");
                var stack = Add(c, "stack");
                for (var k = 0; k < n; k++) At(Add(stack, "stackcoin"), 22 + k % 3 * 9, 40 - k * 5);
                Text(c, $"{pack.Coins:N0}", "cardamount");
                PriceButton(c, pack, "price soft");
                if (best) Text(c, "MOST POPULAR", "besttag");
            }
        }

        /// <summary>A real-money price; a tap opens the App Store sheet, or says the store is out of reach.</summary>
        static void PriceButton(VisualElement parent, Store.Pack pack, string classes)
        {
            var b = Text(parent, Store.PriceOf(pack), classes);
            b.RegisterCallback<ClickEvent>(_ => { if (!Store.Buy(pack)) b.text = "Store offline"; });
        }

        // ---------- Garage ----------

        string garageTruck = "yellow", garageDecal = "None";
        static string Model(string truck) => truck == "blue" ? "truck_blue_long" : $"truck_{truck}";

        /// <summary>The Garage with a decal already picked, on the truck shown (from a crate).</summary>
        public void ShowGarage(string decal)
        {
            ShowTab("Garage");
            garageDecal = decal;
            FillGarage();
            Turntable.Show(Model(garageTruck), decal);
        }

        void FillGarage()
        {
            var f = garageFrame;
            f.Clear();
            Text(f, "Garage", "h1");
            Text(f, "One decal per truck · colours match orders", "h1sub");
            var stage = Add(f, "stage");
            Turntable.Attach(stage, Model(garageTruck), () => shell.style.display == DisplayStyle.Flex && pages["Garage"].style.display == DisplayStyle.Flex);
            var picks = Add(f, "row picks");
            foreach (var c in new[] { "yellow", "red", "blue", "green", "purple" })
            {
                var b = Add(picks, c == garageTruck ? "pick on" : "pick");
                Art(b, c == "blue" ? "art_truck_blue_long" : $"art_truck_{c}", "pickart");
                b.RegisterCallback<ClickEvent>(_ =>
                {
                    garageTruck = c;
                    garageDecal = Rewards.On(c);
                    FillGarage();
                    Turntable.Show(Model(c));
                });
            }

            // The picked decal: try it on, buy it, put it on.
            var d = Rewards.Decals.First(x => x.name == garageDecal);
            var on = Rewards.On(garageTruck) == d.name;
            var owns = Rewards.Owns(d.name);
            var bar = Add(f, "card row decalbar");
            Icon(Add(bar, $"tint {d.tint}"), d.icon, "tinticon");
            var col = Add(bar, "grow");
            Text(col, d.name, "barname");
            Text(col, on ? $"On your {garageTruck} truck" : owns ? "Yours to put on" : d.price > 0 ? $"Trying it on your {garageTruck} truck" : "Festival prize", "barsub");
            void Act(VisualElement btn, Action act) => btn.RegisterCallback<ClickEvent>(_ => { act(); coins.text = $"{g.TotalTips:N0}"; FillGarage(); Turntable.Show(Model(garageTruck)); });
            if (!on && owns) Act(Text(bar, "Put on", "barbtn green"), () => Rewards.Put(garageTruck, d.name));
            else if (!owns && d.price > 0 && Wallet.Coins >= d.price)
            {
                var buy = Add(bar, "row barbtn");
                Text(buy, "Buy", "barlabel");
                Add(buy, "coin mid barcoin");
                Text(buy, $"{d.price}", "barlabel");
                Act(buy, () => { if (Rewards.BuyDecal(d.name)) Rewards.Put(garageTruck, d.name); });
            }
            else if (!owns && d.price > 0) Text(bar, "Get coins", "barbtn grey").RegisterCallback<ClickEvent>(_ => ShowTab("Shop"));

            var grid = Add(f, "row decals");
            foreach (var (n, ic, tint, price) in Rewards.Decals)
            {
                var c = Add(grid, n == garageDecal ? "card decal sel" : "card decal");
                Icon(Add(c, $"tint {tint}"), ic, "tinticon");
                Text(c, n, "decalname");
                if (Rewards.On(garageTruck) == n) Text(c, "On", "decalfoot ok");
                else if (Rewards.Owns(n)) Text(c, "Owned", "decalfoot");
                else if (price > 0)
                {
                    var p = Add(c, "row decalprice");
                    Add(p, "coin mid");
                    Text(p, $"{price}", "decalfoot dark");
                }
                else Text(c, "Festival prize", "decalfoot prize");
                c.RegisterCallback<ClickEvent>(_ =>
                {
                    garageDecal = n;
                    FillGarage();
                    Turntable.Show(Model(garageTruck), n);
                });
            }
        }

        // ---------- Festival ----------

        void FillFestival()
        {
            var f = festFrame;
            f.Clear();
            var week = Stats.ThisWeek;
            var banner = Add(f, "card banner");
            foreach (var (c, cls) in new[] { ("red", "bd1"), ("yellow", "bd2"), ("blue", "bd3") }) Art(banner, $"dish_{c}", $"bannerdish {cls}");
            Text(banner, "THIS WEEK", "lbl light");
            Text(banner, Here.Feast, "bannertitle");
            Text(banner, "Serve orders in any level. Most served wins.", "bannertext");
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
            var back = Add(f, "round backbtn");
            Icon(back, "back2", "backicon");
            back.RegisterCallback<ClickEvent>(_ => ShowHome());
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
            bool WorldDone(World w) => chapters.Where(c => c.world == w).All(c => g.Best > c.last);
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
            foreach (var (k, v) in new[] { ("Language", "English"), ("Restore purchases", ""), ("Privacy", "") })
            {
                var r = Add(set, "row settingrow");
                Text(r, k, "settingname");
                Add(r, "spacer");
                if (v != "") Text(r, v, "settingval");
                Icon(r, "chev", "chevicon");
                if (k == "Privacy") r.RegisterCallback<ClickEvent>(_ => Ads.ShowPrivacyOptions(() => { }));
            }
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
            sw.RegisterCallback<ClickEvent>(_ => { set(!get()); Sync(); });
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
            var close = Add(sheet, "round closebtn");
            Icon(close, "close", "closeicon");
            close.RegisterCallback<ClickEvent>(_ => ShowHome());
            Text(sheet, $"{info.Name.ToUpperInvariant()} · {BandName(band).ToUpperInvariant()}", "lbl");
            Text(sheet, $"Level {lv.Id}", "sheettitle");
            var tw = Add(sheet, "row twist");
            var pic = Add(tw, "twistart");
            Art(pic, lv.World == World.Snow ? "art_truck_blue" : "art_truck_red", "twisttruck");
            if (lv.World == World.Snow && isNew) { Add(pic, "twistveil"); Text(pic, "2", "twistnum"); }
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
            Text(head, $"NEW WORLD · CHAPTER {i + 1}", "kickerchip big");
            Text(head, next.Name, "title chaptitle");
            var art = Add(f, "chapisle");
            Alive(art, next.Key);
            art.schedule.Execute(() => art.style.translate = new Translate(0, -2.5f - Mathf.Sin(Time.unscaledTime * Mathf.PI / 2) * 2.5f)).Every(16);
            var c = Add(f, "card row chapcard");
            Text(Add(c, "chapbox"), next.Key == "winter" ? "2" : $"{i + 1}", "chapnum");
            var t = Add(c, "grow");
            Text(t, next.Twist, "cardname big");
            Text(t, $"{nlast - nfirst + 1} levels · {nfirst} to {nlast}", "cardsub");
            Big(f, "Let's go", () => { g.Load(nfirst); ShowIntro(); }, "chapgo");
            Show(chapterView);
        }
    }
}
