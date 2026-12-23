using System;
using System.Collections.Generic;
using System.Linq;

namespace SnackJam.Rules
{
    /// <summary>
    /// Level generator, ported from prototype/snack-jam/scripts/levels.ts. Trucks are placed in reverse leaving order
    /// (each new truck has a clear road out past the ones already placed), preferring spots that block the most earlier
    /// trucks: that is the jam. Mechanics are layered on, then a level is kept only if random play can win it and its
    /// random-play win rate falls in the wanted band. Seeded: the same id always gives the same level.
    /// </summary>
    public static class Generator
    {
        public const int CuratedLevels = 60;
        const int MaxPile = 10;

        public sealed class Spec
        {
            public string Band;
            public World World;
            public int W, H, Trucks, Colors, Bays, Piles, Blockers, Tide, Frozen, Gates, Hidden, Locks, Ties, Tractors;
            public bool Ferry;
            public bool Twisty => Locks > 0 || Ties > 0 || Ferry || Tractors > 0;
            public double Long;
        }

        static readonly Dictionary<string, (double lo, double hi)> Bands = new()
        {
            ["tutorial"] = (0.8, 1), ["easy"] = (0.4, 0.8), ["medium"] = (0.15, 0.4), ["hard"] = (0.03, 0.15),
        };

        // A 20-level chapter: a sawtooth that eases off after each hard level, ending on a hard finale.
        static readonly string[] Saw =
        {
            "easy", "medium", "medium", "hard", "easy", "medium", "hard", "medium", "easy", "medium",
            "medium", "hard", "easy", "medium", "hard", "medium", "medium", "easy", "medium", "hard",
        };

        static readonly World[] Cycle = { World.Night, World.Beach, World.Snow, World.Park };

        /// <summary>Red Canyon, the first new world: 40 levels that bring padlocked trucks.</summary>
        public const int CanyonFirst = CuratedLevels + 1, CanyonLast = CuratedLevels + 40;

        /// <summary>After the curated 60, the four new worlds in turn, 40 levels each, each bringing its twist.</summary>
        static readonly World[] Fresh = { World.Canyon, World.Blossom, World.Harbour, World.Harvest };
        static readonly World[] Every = { World.Night, World.Beach, World.Snow, World.Park, World.Canyon, World.Blossom, World.Harbour, World.Harvest };

        /// <summary>First level of a new world's first visit (its lesson), or 0.</summary>
        public static int FirstOf(World w) => Array.IndexOf(Fresh, w) is var i and >= 0 ? CuratedLevels + 1 + i * 40 : 0;

        /// <summary>The world a generated level belongs to: Canyon, Blossom, Harbour, Harvest, then 40-level visits to all eight in turn.</summary>
        public static World WorldOf(int id) => id <= CuratedLevels ? World.Night
            : id <= CuratedLevels + 160 ? Fresh[(id - CuratedLevels - 1) / 40] : Every[(id - CuratedLevels - 161) / 40 % 8];

        static readonly Dictionary<World, string> Lessons = new()
        {
            [World.Canyon] = "Padlocked! It can't leave until the truck with the matching key has gone.",
            [World.Blossom] = "Tied together! Tap one and both drive out, so both roads must be clear.",
            [World.Harbour] = "The ferry! It takes 2 trucks across, then it's back after 2 more leave by road.",
            [World.Harvest] = "Tractor! It rolls one space every time a truck leaves. Plan around it.",
        };

        /// <summary>
        /// What to build for level id (above the curated ones). Lots start as big as the curated finale's and grow
        /// slowly to a full phone screen. Each world keeps its own mechanic, mixed with another world's half the time
        /// (always from the second lap). ponytail: no new mechanics past 60 yet; add them here as they are built.
        /// </summary>
        public static Spec SpecFor(int id)
        {
            var step = id - CuratedLevels - 1;
            var chapter = step / 20;
            var lap = chapter / 4;
            var band = Saw[step % 20];
            var tier = Math.Min(chapter, 8);
            var r = new Random(id * 7919);
            var s = new Spec
            {
                Band = band,
                World = WorldOf(id),
                W = 7,
                H = 9,
                Trucks = Math.Min(24, 18 + tier / 2 + (band == "easy" ? -3 : band == "hard" ? 2 : 0)), // level 60 has 23
                Colors = 5,
                Bays = band == "hard" && tier >= 4 ? 3 : 4,
                Piles = 5,
                Long = 0.25,
            };
            void Add(World w) => AddTwist(s, w, tier, band, r);
            Add(s.World);
            // Mix in a second world's mechanic: never on easy (the breather), half the time on medium, hard always from the second lap.
            var learning = FirstOf(s.World) is var f and > 0 && id < f + 20; // a new twist alone while it is new
            if (!learning && band != "easy" && ((band == "hard" && lap >= 1) || r.NextDouble() < 0.5)) Add(Cycle[(chapter + 1 + r.Next(0, 3)) % 4]);
            return s;
        }

        /// <summary>Puts world w's mechanic on spec s, sized by tier and band (Night: two blockers).</summary>
        public static void AddTwist(Spec s, World w, int tier, string band, Random r)
        {
            switch (w)
            {
                case World.Beach: s.Tide = r.Next(3, 5); break;
                case World.Snow: s.Frozen = 2 + tier / 3 + (band == "hard" ? 1 : 0); break;
                case World.Park: s.Gates = 1 + r.Next(0, 2); s.Hidden = 2 + tier / 3; break;
                case World.Canyon: s.Locks = Math.Min(3, 1 + tier / 2 + (band == "hard" ? 1 : 0)); break;
                case World.Blossom: s.Ties = Math.Min(3, 1 + tier / 2 + (band == "hard" ? 1 : 0)); break;
                case World.Harbour: s.Ferry = true; break;
                case World.Harvest: s.Tractors = Math.Min(2, 1 + tier / 3 + (band == "hard" ? 1 : 0)); break;
                default: s.Blockers = 2; break;
            }
        }

        /// <summary>
        /// The puzzle of the day (SJ-10): built from the date, so every player gets the same one. Its twist is the day's world
        /// (worlds take turns) when the player has finished that world, else Night's blockers. Medium, a mid-size lot, and a
        /// small search budget so a phone builds it in a moment; always solvable (Generate keeps only levels random play wins).
        /// </summary>
        public static LevelDef DailyLevel(DateTime date, Func<World, bool> done)
        {
            var day = (int)(date.Date - new DateTime(2026, 1, 1)).TotalDays;
            var w = (World)(((day % 8) + 8) % 8);
            if (!done(w)) w = World.Night;
            var s = new Spec { Band = "medium", World = w, W = 7, H = 9, Trucks = 18, Colors = 5, Bays = 4, Piles = 5, Long = 0.25 };
            AddTwist(s, w, 2, "medium", new Random(day));
            // A lean search, not Generate: a phone builds it on a worker thread, so a few candidates with 40 random plays each.
            // First solvable one in the medium band wins, else the closest; too hard throughout and the lot shrinks.
            // ponytail: no TwistMatters check here (it doubles the cost); the twist is always on the board anyway.
            var (lo, hi) = Bands["medium"];
            for (;;)
            {
                (LevelDef level, double gap)? best = null;
                for (var a = 0; a < 16; a++)
                {
                    var seed = (DailyBase + day) * 100 + a + s.Trucks * 7;
                    var level = Build(DailyBase + day, s, seed);
                    if (level == null) continue;
                    var rate = RandomWinRate(level, 40, seed);
                    if (rate == 0) continue;
                    if (rate >= lo - 0.05 && rate <= hi + 0.05) rate = RandomWinRate(level, 160, seed + 1); // near the band: measure properly
                    var gap = rate < lo ? lo - rate : rate > hi ? rate - hi : 0;
                    if (gap == 0) { level.World = w; return level; }
                    if (best == null || gap < best.Value.gap) best = (level, gap);
                }
                if (best != null && (best.Value.gap <= 0.05 || s.Trucks <= 10)) { best.Value.level.World = w; return best.Value.level; } // else too far off: smaller lot
                if (s.Trucks <= 8) throw new InvalidOperationException($"daily {date:d}: no solvable candidate");
                s.Trucks -= 2;
            }
        }

        /// <summary>Daily puzzles use ids from here up, clear of the bundled levels.</summary>
        public const int DailyBase = 900_000;

        /// <summary>Share of games a player tapping random legal trucks wins, without boosters. 0 = not proven solvable.</summary>
        public static double RandomWinRate(LevelDef level, int runs, int seed)
        {
            var r = new Random(seed);
            var wins = 0;
            for (var i = 0; i < runs; i++)
            {
                var c = GameController.FromLevel(level);
                for (;;)
                {
                    var taps = c.LegalTaps();
                    if (taps.Count == 0) break;
                    c.TapTruck(taps[r.Next(taps.Count)]);
                }
                if (c.Phase == Phase.Won) wins++;
            }
            return (double)wins / runs;
        }

        /// <summary>
        /// A twist that changes nothing is a dud: with the padlocks, ribbons, ferry and tractors taken away, random play must win
        /// clearly more often (by 0.06), so the twist is something the player has to plan for. Lesson levels too (SJ-7): a lesson
        /// whose twist changes nothing teaches nothing.
        /// </summary>
        public static bool TwistMatters(LevelDef level, double rate, int runs, int seed)
        {
            var keys = level.Trucks.Select(t => (t.LockedBy, t.TiedTo)).ToList();
            var (ferry, tractors) = (level.Ferry, level.Tractors);
            level.Trucks.ForEach(t => (t.LockedBy, t.TiedTo) = (0, 0));
            (level.Ferry, level.Tractors) = (null, new());
            var open = RandomWinRate(level, runs, seed + 1); // its own dice: the same seed would replay the same taps
            var open2 = open - rate >= 0.06 ? RandomWinRate(level, 4 * runs, seed + 2) : 0;
            for (var i = 0; i < keys.Count; i++) (level.Trucks[i].LockedBy, level.Trucks[i].TiedTo) = keys[i];
            (level.Ferry, level.Tractors) = (ferry, tractors);
            // Confirm on fresh dice both ways: across 300 candidates a dud twist passes one noisy check by luck alone.
            return open - rate >= 0.06 && open2 - RandomWinRate(level, 4 * runs, seed + 3) >= 0.05;
        }

        public static string BandFor(double rate) => rate >= 0.8 ? "tutorial" : rate >= 0.4 ? "easy" : rate >= 0.15 ? "medium" : "hard";

        /// <summary>Level id, generated: the in-band candidate, or the closest one after the attempt budget.</summary>
        public static (LevelDef level, double rate, bool inBand) Generate(int id, Spec spec, int attempts = 150, int runs = 120)
        {
            var (lo, hi) = Bands[spec.Band];
            var mid = (lo + hi) / 2;
            (LevelDef level, double rate)? best = null;
            for (var a = 0; a < attempts; a++)
            {
                var seed = id * 10_000 + a;
                var level = Build(id, spec, seed);
                if (level == null) continue;
                // Screen cheaply; measure properly only near the band. ponytail: 150 screening runs, raise if bands drift.
                var rate = RandomWinRate(level, Math.Min(runs, 150), seed);
                if (rate == 0) continue;
                if (runs > 150 && rate >= lo - 0.05 && rate <= hi + 0.05) rate = RandomWinRate(level, runs, seed);
                if (rate >= lo && rate <= hi)
                {
                    if (spec.Twisty && !TwistMatters(level, rate, runs, seed)) continue;
                    return (level, rate, true);
                }
                if ((best == null || Math.Abs(rate - mid) < Math.Abs(best.Value.rate - mid))
                    && (!spec.Twisty || TwistMatters(level, rate, runs, seed))) best = (level, rate); // fallback keeps a real twist too
            }
            // Too hard (or nothing solvable): ease off and try again; the floor keeps late lots from shrinking to nothing.
            var tooHard = best == null || best.Value.rate < lo;
            if (tooHard && spec.Trucks > 14)
            {
                spec.Trucks -= 2;
                spec.Bays = Math.Max(spec.Bays, 4);
                spec.Frozen = Math.Max(0, spec.Frozen - 1);
                spec.Gates = Math.Max(0, spec.Gates - 1);
                spec.Hidden = Math.Max(0, spec.Hidden - 1);
                spec.Blockers = Math.Max(0, spec.Blockers - 1);
                spec.Locks = Math.Max(Math.Min(spec.Locks, 1), spec.Locks - 1); // a Canyon level keeps one lock
                spec.Ties = Math.Max(Math.Min(spec.Ties, 1), spec.Ties - 1);
                spec.Tractors = Math.Max(Math.Min(spec.Tractors, 1), spec.Tractors - 1);
                return Generate(id, spec, attempts, runs);
            }
            if (best != null) return (best.Value.level, best.Value.rate, false);
            if (spec.Trucks <= 8) throw new InvalidOperationException($"level {id}: no solvable candidate");
            spec.Trucks -= 2;
            return Generate(id, spec, attempts, runs);
        }

        public static LevelDef Build(int id, Spec spec, int seed)
        {
            var r = new Random(seed);
            int Int(int lo, int hi) => lo + r.Next(hi - lo + 1);
            int gw = spec.W, gh = spec.H;
            bool Inside(int x, int y) => x >= 0 && y >= 0 && x < gw && y < gh;
            var taken = new HashSet<(int, int)>();
            var level = new LevelDef
            {
                Id = id, Bays = spec.Bays, GridWidth = gw, GridHeight = gh, Band = spec.Band, World = spec.World, Window = 3,
                Tutorial = id == FirstOf(spec.World) ? Lessons[spec.World] : null,
                TideRows = spec.Tide > 0 ? 1 : 0, TidePeriod = spec.Tide,
            };

            while (level.Blockers.Count < spec.Blockers)
            {
                var b = (Int(0, gw - 1), Int(0, gh - 1));
                if (taken.Add(b)) level.Blockers.Add(b);
            }

            List<(int, int)> Road(TruckDef t)
            {
                var (dx, dy) = ParkingGrid.Delta(t.Facing);
                var cells = new List<(int, int)>();
                for (int x = t.X + dx, y = t.Y + dy; Inside(x, y); x += dx, y += dy) cells.Add((x, y));
                return cells;
            }
            HashSet<(int, int)> Body(TruckDef t) => ParkingGrid.Cells(t.X, t.Y, t.Facing, t.Length).ToHashSet();

            var trucks = level.Trucks;
            for (var i = 0; i < spec.Trucks; i++)
            {
                TruckDef best = null;
                var bestScore = double.MinValue;
                for (var a = 0; a < 160; a++)
                {
                    var t = new TruckDef
                    {
                        X = Int(0, gw - 1), Y = Int(0, gh - 1), Facing = (Facing)r.Next(4), Capacity = 1,
                        Length = r.NextDouble() < spec.Long ? 3 : 2,
                    };
                    var body = Body(t);
                    if (!body.All(c => Inside(c.Item1, c.Item2) && !taken.Contains(c))) continue;
                    if (Road(t).Any(taken.Contains)) continue;
                    var score = trucks.Count(o => Road(o).Any(body.Contains)) + r.NextDouble() * 0.6;
                    if (score > bestScore) (best, bestScore) = (t, score);
                }
                if (best == null) return null;
                trucks.Add(best);
                taken.UnionWith(Body(best));
            }

            // Snow in the trucks that block the most others: then the snow decides the clearing order.
            var blocking = trucks.Select(t => { var b = Body(t); return trucks.Count(o => o != t && Road(o).Any(b.Contains)) + r.NextDouble() * 0.5; }).ToList();
            foreach (var i in Enumerable.Range(0, trucks.Count).OrderByDescending(i => blocking[i]).Take(spec.Frozen))
                trucks[i].Frozen = Int(2, Math.Min(5, trucks.Count - 2));

            // Gates on empty cells that sit on the most trucks' roads out.
            for (var g = 0; g < spec.Gates; g++)
            {
                (int x, int y, double n)? best = null;
                for (var x = 0; x < gw; x++)
                    for (var y = 0; y < gh; y++)
                    {
                        if (taken.Contains((x, y))) continue;
                        var n = trucks.Count(t => Road(t).Contains((x, y))) + r.NextDouble() * 0.5;
                        if (n >= 1 && (best == null || n > best.Value.n)) best = (x, y, n);
                    }
                if (best == null) return null;
                taken.Add((best.Value.x, best.Value.y));
                level.Gates.Add((best.Value.x, best.Value.y, Int(1, 3)));
            }

            // Padlocks: a truck free to leave from the start waits for the key on a boxed-in truck placed after it, so the
            // generator's own leaving order (last placed leaves first) still opens every lock.
            var keyOf = new Dictionary<TruckDef, TruckDef>();
            bool Boxed(TruckDef t) => Road(t).Any(taken.Contains);
            for (var k = 0; k < spec.Locks; k++)
            {
                var pairs = (from j in Enumerable.Range(0, trucks.Count)
                             where trucks[j].Frozen == 0 && !Boxed(trucks[j]) && !keyOf.ContainsKey(trucks[j]) && !keyOf.ContainsValue(trucks[j])
                             from i in Enumerable.Range(j + 1, trucks.Count - j - 1)
                             where Boxed(trucks[i]) && !keyOf.ContainsKey(trucks[i]) && !keyOf.ContainsValue(trucks[i])
                             select (trucks[j], trucks[i])).ToList();
                if (pairs.Count == 0) break;
                var (locked, key) = pairs[r.Next(pairs.Count)];
                keyOf[locked] = key;
            }
            if (keyOf.Count < Math.Min(spec.Locks, 1)) return null;

            // Ribbons: a pair leaves together when the later-placed one would, so the earlier one's road must already be clear of
            // everything placed between them. Close together, so the ribbon between their roofs stays short.
            var mateOf = new Dictionary<TruckDef, TruckDef>();
            bool Free(TruckDef t) => t.Frozen == 0 && !keyOf.ContainsKey(t) && !keyOf.ContainsValue(t) && !mateOf.ContainsKey(t);
            for (var k = 0; k < spec.Ties; k++)
            {
                var pairs = (from i in Enumerable.Range(0, trucks.Count)
                             where Free(trucks[i])
                             from j in Enumerable.Range(i + 1, trucks.Count - i - 1)
                             where Free(trucks[j]) && Math.Abs(trucks[i].X - trucks[j].X) + Math.Abs(trucks[i].Y - trucks[j].Y) <= 3
                                 && !Enumerable.Range(i + 1, j - i - 1).Any(m => Road(trucks[i]).Any(Body(trucks[m]).Contains))
                             select (trucks[i], trucks[j])).ToList();
                if (pairs.Count == 0) break;
                var (a, b) = pairs[r.Next(pairs.Count)];
                (mateOf[a], mateOf[b]) = (b, a);
            }
            if (mateOf.Count < 2 * Math.Min(spec.Ties, 1)) return null;

            // Ferry on the side (left or right) more trucks drive out of; it only bites with at least three of them.
            if (spec.Ferry)
            {
                var side = trucks.Count(t => t.Facing == Facing.W) + r.NextDouble() > trucks.Count(t => t.Facing == Facing.E) + r.NextDouble() ? Facing.W : Facing.E;
                if (trucks.Count(t => t.Facing == side) < 3) return null;
                level.Ferry = side;
            }

            // Tractors on empty cells across the most roads out, heading somewhere they can roll.
            for (var k = 0; k < spec.Tractors; k++)
            {
                (int x, int y, Facing f, double n)? best = null;
                for (var x = 0; x < gw; x++)
                    for (var y = 0; y < gh; y++)
                    {
                        if (taken.Contains((x, y))) continue;
                        var f = (Facing)r.Next(4);
                        var (dx, dy) = ParkingGrid.Delta(f);
                        if (!Inside(x + dx, y + dy) || taken.Contains((x + dx, y + dy))) continue;
                        var n = trucks.Count(t => Road(t).Contains((x, y))) + r.NextDouble() * 0.5;
                        if (n >= 1 && (best == null || n > best.Value.n)) best = (x, y, f, n);
                    }
                if (best == null) return null;
                taken.Add((best.Value.x, best.Value.y));
                level.Tractors.Add((best.Value.x, best.Value.y, best.Value.f));
            }

            // Mystery trucks: only ones that start boxed in, so the reveal means something. Never a key truck or a tied one.
            var boxed = trucks.Where(t => Road(t).Any(taken.Contains) && !keyOf.ContainsValue(t) && !mateOf.ContainsKey(t)).ToList();
            for (var k = 0; k < spec.Hidden && spec.Tractors == 0 && boxed.Count > 0; k++) // a tractor can hide a road again: no mystery with it
            {
                var j = Int(0, boxed.Count - 1);
                boxed[j].Hidden = true;
                boxed.RemoveAt(j);
            }

            // Dishes: each truck's load goes on the stands in one or two runs, shuffled.
            var runs = new List<(Dish c, int n)>();
            for (var i = 0; i < trucks.Count; i++)
            {
                var t = trucks[i];
                t.Color = (Dish)(i % spec.Colors);
                t.Capacity = t.Length == 3 ? Int(2, 3) : Int(1, 2);
                var first = r.NextDouble() < 0.5 ? t.Capacity : Int(1, t.Capacity - 1);
                runs.Add((t.Color, first));
                if (first < t.Capacity) runs.Add((t.Color, t.Capacity - first));
            }
            Shuffle(runs, r);
            Shuffle(trucks, r); // so list order does not leak the leaving order
            foreach (var (locked, key) in keyOf) locked.LockedBy = trucks.IndexOf(key) + 1;
            foreach (var (a, b) in mateOf) a.TiedTo = trucks.IndexOf(b) + 1;
            var cols = Enumerable.Range(0, spec.Piles).Select(_ => new List<Dish>()).ToList();
            foreach (var (c, n) in runs)
            {
                var fits = cols.Where(col => col.Count + n <= MaxPile).ToList();
                if (fits.Count == 0) return null;
                var col = fits[r.Next(fits.Count)];
                for (var k = 0; k < n; k++) col.Add(c);
            }
            level.Sand = cols;
            try { return LevelValidator.Validate(level); }
            catch (ArgumentException) { return null; }
        }

        static void Shuffle<T>(IList<T> xs, Random r)
        {
            for (var i = xs.Count - 1; i > 0; i--)
            {
                var j = r.Next(i + 1);
                (xs[i], xs[j]) = (xs[j], xs[i]);
            }
        }
    }
}
