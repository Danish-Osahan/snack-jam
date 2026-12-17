using System.Collections.Generic;
using System.Linq;
using SnackJam.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static SnackJam.Game.GameHud;

namespace SnackJam.Game
{
    /// <summary>
    /// Home screen and Journey map (canvas Main.dc.html and Map.dc.html), drawn over the live board. Shows only real data:
    /// chapters are the runs of levels in one world, progress is the highest unlocked level. No festival, daily, garage
    /// or shop yet: those come with their systems.
    /// </summary>
    public sealed class Menus
    {
        public static readonly Dictionary<World, (string name, string twist)> Worlds = new()
        {
            [World.Night] = ("Night Market", "The basics"),
            [World.Beach] = ("Beach Boardwalk", "New: tide"),
            [World.Snow] = ("Winter Fair", "New: snowed in"),
            [World.Park] = ("City Park", "New: barriers"),
        };

        /// <summary>Home stays out of the way until these levels are beaten.</summary>
        public const int TutorialLevels = 3;
        const string MapSeenKey = "snackjam.mapseen";

        readonly SnackJamGame g;
        readonly VisualElement home, map, top, crateFill;
        readonly ScrollView list;
        readonly Label coins, crate, kicker, chapter, chapterSub, playLevel, journeySub, crateText, mapCount;
        readonly List<(World world, int first, int last)> chapters = new();
        int openChapter = -1;

        public bool Owns(VisualElement e) => e == home || e == map;

        public bool Open => home.style.display == DisplayStyle.Flex || map.style.display == DisplayStyle.Flex;

        public Menus(VisualElement root, SnackJamGame game)
        {
            g = game;
            foreach (var id in Levels.All())
            {
                var w = Levels.Load(id).World;
                if (chapters.Count > 0 && chapters[^1].world == w) chapters[^1] = (w, chapters[^1].first, id);
                else chapters.Add((w, id, id));
            }

            home = Add(root, "home");
            top = Add(home, "hometop");
            var bar = Add(top, "row homebar");
            var cp = Add(bar, "row pill");
            Icon(cp, "crate", "pillicon");
            crate = Text(cp, "", "bold");
            Add(bar, "spacer");
            var tp = Add(bar, "row pill");
            Add(tp, "coin");
            coins = Text(tp, "", "bold");
            kicker = Text(top, "", "kicker bold");
            chapter = Text(top, "", "chaptername");
            chapterSub = Text(top, "", "chaptersub bold");

            var panel = Add(home, "homepanel");
            var play = Add(panel, "chunk row playbtn");
            Icon(play, "play", "playicon");
            Text(play, "Play", "playtext");
            playLevel = Text(play, "", "playchip bold");
            play.RegisterCallback<ClickEvent>(_ => Play());
            var journey = Add(panel, "chunk row journeybtn");
            Icon(journey, "map", "journeyicon");
            var jt = Add(journey, "grow");
            Text(jt, "Journey", "journeytitle");
            journeySub = Text(jt, "", "journeysub bold");
            journey.RegisterCallback<ClickEvent>(_ => { PlayerPrefs.SetInt(MapSeenKey, 1); ShowMap(); });
            // Until the map has been opened once, the Journey card gently pulses so it gets noticed.
            journey.schedule.Execute(() => journey.style.scale = new Scale(Vector3.one *
                (PlayerPrefs.HasKey(MapSeenKey) ? 1 : 1 + Mathf.Max(0, Mathf.Sin(Time.unscaledTime * 4)) * 0.04f))).Every(16);
            var cb = Add(panel, "cratebox");
            var ch = Add(cb, "row cratehead");
            Icon(ch, "crate", "crateicon");
            crateText = Text(ch, "", "cratetext bold");
            crateFill = Add(Add(cb, "cratetrack"), "cratefill");
            var toggles = Add(panel, "row toggles hometoggles");
            var sound = Text(toggles, "", "chunk toggle bold");
            var music = Text(toggles, "", "chunk toggle bold");
            void Sync()
            {
                sound.text = Feel.SoundOn ? "Sound: on" : "Sound: off";
                music.text = Feel.MusicOn ? "Music: on" : "Music: off";
                sound.EnableInClassList("off", !Feel.SoundOn);
                music.EnableInClassList("off", !Feel.MusicOn);
            }
            sound.RegisterCallback<ClickEvent>(_ => { Feel.SoundOn = !Feel.SoundOn; Sync(); });
            music.RegisterCallback<ClickEvent>(_ => { Feel.MusicOn = !Feel.MusicOn; Sync(); });
            Sync();

            map = Add(root, "map");
            var mb = Add(map, "row mapbar");
            var back = Add(mb, "chunk backbtn");
            Icon(back, "back", "backicon");
            back.RegisterCallback<ClickEvent>(_ => ShowHome());
            Text(mb, "Journey", "maptitle");
            Add(mb, "spacer");
            mapCount = Text(mb, "", "mapcount bold");
            list = new ScrollView(ScrollViewMode.Vertical);
            list.AddToClassList("maplist");
            list.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            list.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            map.Add(list);
            Hide();
        }

        /// <summary>Space for the notch and home bar.</summary>
        public void Inset(float topInset, float bottomInset)
        {
            top.style.paddingTop = 16 + topInset;
            map.style.paddingTop = topInset;
            home.Q(className: "homepanel").style.paddingBottom = 18 + bottomInset;
        }

        int Chapter(int id) => Mathf.Max(0, chapters.FindIndex(c => id >= c.first && id <= c.last));

        public void ShowHome()
        {
            var best = g.Best;
            var (w, first, last) = chapters[Chapter(best)];
            crate.text = $"{g.CrateProgress}/3";
            coins.text = $"{g.TotalTips}";
            kicker.text = $"CHAPTER {Chapter(best) + 1}";
            chapter.text = Worlds[w].name;
            chapterSub.text = $"Levels {first}–{last} · {best - first} of {last - first + 1} done";
            playLevel.text = $"Level {best}";
            journeySub.text = $"{best - 1} of {chapters[^1].last} levels done";
            var c = g.CrateProgress;
            crateText.text = $"Mystery crate {c}/3 · opens in {3 - c} more";
            crateFill.style.width = Length.Percent(100f * c / 3);
            home.style.display = DisplayStyle.Flex;
            map.style.display = DisplayStyle.None;
        }

        public void ShowMap()
        {
            var best = g.Best;
            mapCount.text = $"{best - 1} of {chapters[^1].last} levels";
            if (openChapter < 0) openChapter = Chapter(best);
            list.Clear();
            for (var i = 0; i < chapters.Count; i++) list.Add(Card(i, best));
            home.style.display = DisplayStyle.None;
            map.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            home.style.display = DisplayStyle.None;
            map.style.display = DisplayStyle.None;
        }

        void Play()
        {
            if (g.LevelId != g.Best || g.Controller.Phase != Phase.Playing) g.Load(g.Best); // Load hides the menus
            else Hide();
        }

        /// <summary>One chapter: done ones in teal, the current one dark, locked ones dimmed. Tap a header to open its levels.</summary>
        VisualElement Card(int i, int best)
        {
            var (w, first, last) = chapters[i];
            var state = best > last ? "done" : best >= first ? "now" : "locked";
            var card = new VisualElement();
            card.AddToClassList("chunk");
            card.AddToClassList("chapter");
            card.AddToClassList(state);
            var head = Add(card, "row chapterhead");
            if (state == "locked") Icon(head, "lock", "lockicon");
            var t = Add(head, "grow");
            Text(t, $"CHAPTER {i + 1} · LEVELS {first}–{last}", "chapterkicker bold");
            Text(t, Worlds[w].name, "chaptertitle");
            Text(head, state == "done" ? "Complete" : Worlds[w].twist, "chip bold");
            if (state == "locked") return card;
            head.RegisterCallback<ClickEvent>(_ => { openChapter = openChapter == i ? -1 : i; ShowMap(); });
            if (openChapter == i) card.Add(Path(first, last, best));
            return card;
        }

        /// <summary>Level nodes on a winding road, five to a row, rows alternating direction.</summary>
        VisualElement Path(int first, int last, int best)
        {
            const int Cols = 5, Gap = 60, RowH = 70, Pad = 32;
            var n = last - first + 1;
            var rows = (n + Cols - 1) / Cols;
            var area = new VisualElement();
            area.AddToClassList("path");
            area.style.height = Pad * 2 + (rows - 1) * RowH;
            var pts = new List<Vector2>();
            for (var k = 0; k < n; k++)
            {
                var r = k / Cols;
                var col = r % 2 == 0 ? k % Cols : Cols - 1 - k % Cols;
                pts.Add(new Vector2(Pad + col * Gap, Pad + r * RowH));
            }
            area.generateVisualContent += ctx =>
            {
                var p = ctx.painter2D;
                p.strokeColor = new Color32(0x5E, 0x54, 0xA0, 255);
                p.lineWidth = 8;
                p.lineCap = LineCap.Round;
                p.lineJoin = LineJoin.Round;
                p.BeginPath();
                p.MoveTo(pts[0]);
                foreach (var q in pts.Skip(1)) p.LineTo(q);
                p.Stroke();
            };
            for (var k = 0; k < n; k++)
            {
                var id = first + k;
                var node = Text(area, $"{id}", "node");
                node.AddToClassList(id < best ? "done" : id == best ? "now" : "locked");
                node.style.left = pts[k].x;
                node.style.top = pts[k].y;
                if (id <= best) node.RegisterCallback<ClickEvent>(_ => g.Load(id));
            }
            return area;
        }
    }
}
