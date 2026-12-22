using System.Collections.Generic;
using System.Linq;

namespace SnackJam.Rules
{
    /// <summary>The parking lot. A truck leaves by driving straight along its facing off any edge.</summary>
    public sealed class ParkingGrid
    {
        sealed class Body
        {
            public string Id;
            public int X, Y, Length, Frozen;
            public Facing Facing;
            /// <summary>Id of the truck carrying this one's key, or null.</summary>
            public string Key;
            /// <summary>Id of the truck tied to this one, or null.</summary>
            public string Tie;
        }

        public enum Block { None, Blocked, Frozen, Flooded, Gated, Locked, Ferry }

        /// <summary>The ferry sails when this many trucks are aboard, and is back after this many more trucks have left by road.</summary>
        public const int FerryHolds = 2, FerryAwayFor = 2;

        public readonly int Width, Height;
        readonly HashSet<(int, int)> blockers;
        // A list, not a dictionary: order matters (it is the order the solver tries taps in).
        List<Body> trucks;
        readonly int tideRows, tidePeriod;
        readonly List<(int X, int Y, int Opens)> gates;
        readonly Facing? ferry;
        int ferryLoad, ferryBack;
        List<(int X, int Y, Facing Facing)> tractors;

        /// <summary>Trucks that have left the lot. Snow thaws and the tide turns on this count.</summary>
        public int Exits { get; private set; }

        public ParkingGrid(int width, int height, IEnumerable<(int X, int Y)> blockers, IEnumerable<TruckState> trucks,
            int tideRows = 0, int tidePeriod = 0, List<(int X, int Y, int Opens)> gates = null, Facing? ferry = null,
            List<(int X, int Y, Facing Facing)> tractors = null)
        {
            this.ferry = ferry;
            this.tractors = new(tractors ?? new());
            this.gates = gates ?? new();
            Width = width;
            Height = height;
            if (tideRows > 0 && tidePeriod > 0) (this.tideRows, this.tidePeriod) = (tideRows, tidePeriod);
            this.blockers = new HashSet<(int, int)>(blockers.Select(b => (b.X, b.Y)));
            this.trucks = trucks.Select(t => new Body { Id = t.Id, X = t.X, Y = t.Y, Length = t.Length, Frozen = t.Frozen, Facing = t.Facing, Key = t.LockedBy > 0 ? $"truck-{t.LockedBy - 1}" : null, Tie = t.TiedTo > 0 ? $"truck-{t.TiedTo - 1}" : null }).ToList();
        }

        ParkingGrid(ParkingGrid o)
        {
            Width = o.Width;
            Height = o.Height;
            blockers = o.blockers; // never mutated
            gates = o.gates;
            trucks = new List<Body>(o.trucks);
            (tideRows, tidePeriod, Exits) = (o.tideRows, o.tidePeriod, o.Exits);
            (ferry, ferryLoad, ferryBack, tractors) = (o.ferry, o.ferryLoad, o.ferryBack, new(o.tractors));
        }

        public int TideRows => tideRows;

        /// <summary>Tide is out for the first period exits, in for the next period, and so on.</summary>
        public bool TideIn => tidePeriod > 0 && Exits / tidePeriod % 2 == 1;

        /// <summary>Exits left until the tide turns, or null with no tide.</summary>
        public int? TideTurnsIn => tidePeriod > 0 ? tidePeriod - Exits % tidePeriod : null;

        public bool IsFlooded(int x, int y) => TideIn && y >= Height - tideRows;

        public ParkingGrid Clone() => new(this);

        public Facing? Ferry => ferry;
        /// <summary>Trucks on the ferry's deck, waiting for it to fill.</summary>
        public int FerryLoad => ferryLoad;
        /// <summary>Trucks still to leave by road before the ferry is back at its slip; 0 = it is there.</summary>
        public int FerryBackIn => System.Math.Max(0, ferryBack - Exits);
        public IReadOnlyList<(int X, int Y, Facing Facing)> Tractors => tractors;

        /// <summary>The parts of the position that the trucks alone do not tell (they depend on the leaving order). Empty without them.</summary>
        public string Key() => (ferry == null ? "" : $"/f{ferryLoad}.{FerryBackIn}")
            + (tractors.Count == 0 ? "" : "/t" + string.Join(".", tractors.Select(t => $"{t.X},{t.Y},{(int)t.Facing}")));

        /// <summary>A gate is closed until Opens trucks have left the lot.</summary>
        public bool GateClosed(int x, int y) => gates.Exists(g => g.X == x && g.Y == y && g.Opens > Exits);

        public static (int dx, int dy) Delta(Facing f) => f switch
        {
            Facing.N => (0, -1),
            Facing.S => (0, 1),
            Facing.E => (1, 0),
            _ => (-1, 0),
        };

        /// <summary>Cells a truck occupies: its front cell, then the body trailing behind.</summary>
        public static IEnumerable<(int x, int y)> Cells(int x, int y, Facing f, int length)
        {
            var (dx, dy) = Delta(f);
            for (var k = 0; k < length; k++) yield return (x - dx * k, y - dy * k);
        }

        /// <summary>Why a truck cannot leave right now, or None if it can. A tied truck leaves with its mate, so both roads must be clear.</summary>
        public Block ExitBlock(string id)
        {
            var t = trucks.Find(b => b.Id == id);
            if (t == null) return Block.Blocked;
            var mate = t.Tie == null ? null : trucks.Find(b => b.Id == t.Tie);
            // ponytail: a tied pair both heading for the ferry needs two free deck spots; generated levels never mix the two.
            if (ferry != null && FerryBackIn == 0 && (t.Facing == ferry ? 1 : 0) + (mate?.Facing == ferry ? 1 : 0) > FerryHolds - ferryLoad) return Block.Ferry;
            var b = Own(t, mate?.Id);
            return b != Block.None || mate == null ? b : Own(mate, id);
        }

        /// <summary>This truck's own way out, ignoring its tied mate's.</summary>
        public Block OwnBlock(string id) => trucks.Find(b => b.Id == id) is { } t ? Own(t, t.Tie) : Block.Blocked;

        Block Own(Body t, string mate)
        {
            if (t.Frozen > Exits) return Block.Frozen;
            if (t.Key != null && trucks.Exists(b => b.Id == t.Key)) return Block.Locked;
            if (t.Facing == ferry && FerryBackIn > 0) return Block.Ferry;
            if (Cells(t.X, t.Y, t.Facing, t.Length).Any(c => IsFlooded(c.x, c.y))) return Block.Flooded;
            var (dx, dy) = Delta(t.Facing);
            for (int x = t.X + dx, y = t.Y + dy; x >= 0 && y >= 0 && x < Width && y < Height; x += dx, y += dy)
            {
                if (IsFlooded(x, y)) return Block.Flooded;
                if (GateClosed(x, y)) return Block.Gated;
                if (IsOccupied(x, y, t.Id, mate)) return Block.Blocked;
            }
            return Block.None;
        }

        public bool CanExit(string id) => ExitBlock(id) == Block.None;

        public List<string> Movable() => trucks.Where(t => CanExit(t.Id)).Select(t => t.Id).ToList();

        /// <summary>A truck leaves the lot: the ferry takes it if it went that way, then every tractor rolls a cell.</summary>
        public void Remove(string id)
        {
            var t = trucks.Find(b => b.Id == id);
            if (t == null) return;
            trucks.Remove(t);
            Exits++;
            if (t.Facing == ferry && ++ferryLoad == FerryHolds) (ferryLoad, ferryBack) = (0, Exits + FerryAwayFor);
            for (var i = 0; i < tractors.Count; i++)
            {
                var (x, y, f) = tractors[i];
                var (dx, dy) = Delta(f);
                if (x + dx < 0 || y + dy < 0 || x + dx >= Width || y + dy >= Height) tractors[i] = (x, y, (Facing)(((int)f + 2) % 4)); // turns at the edge
                else if (!IsOccupied(x + dx, y + dy) && !GateClosed(x + dx, y + dy)) tractors[i] = (x + dx, y + dy, f);
            }
        }

        public bool IsOccupied(int x, int y, string ignoreId = null, string ignore2 = null)
        {
            if (blockers.Contains((x, y)) || tractors.Exists(t => t.X == x && t.Y == y)) return true;
            foreach (var t in trucks)
            {
                if (t.Id == ignoreId || t.Id == ignore2) continue;
                foreach (var c in Cells(t.X, t.Y, t.Facing, t.Length))
                    if (c.x == x && c.y == y) return true;
            }
            return false;
        }
    }

    /// <summary>Serving trays: a shared buffer of parked trucks.</summary>
    public sealed class Bays
    {
        readonly List<string> slots;

        public Bays(int count) => slots = Enumerable.Repeat<string>(null, count).ToList();
        Bays(List<string> s) => slots = new List<string>(s);
        public Bays Clone() => new(slots);

        public int Capacity => slots.Count;
        public int Occupied => slots.Count(s => s != null);
        public bool IsFull => Occupied == Capacity;

        /// <summary>The lowest free tray, or null.</summary>
        public int? TryAssign(string truckId)
        {
            var i = slots.IndexOf(null);
            if (i < 0) return null;
            slots[i] = truckId;
            return i;
        }

        public void Release(int index)
        {
            if (index >= 0 && index < slots.Count) slots[index] = null;
        }

        public void Add() => slots.Add(null);

        public List<(int bay, string truckId)> ListOccupied()
        {
            var o = new List<(int, string)>();
            for (var i = 0; i < slots.Count; i++)
                if (slots[i] != null) o.Add((i, slots[i]));
            return o;
        }
    }

    /// <summary>Dish stands. Each is a column served from the bottom.</summary>
    public sealed class Stands
    {
        readonly List<List<Dish>> columns;

        public Stands(IEnumerable<IEnumerable<Dish>> cols) => columns = cols.Select(c => c.ToList()).ToList();
        public Stands Clone() => new(columns);

        public int Width => columns.Count;
        public IReadOnlyList<Dish> Column(int x) => columns[x];
        public List<List<Dish>> ToColumns() => columns.Select(c => c.ToList()).ToList();

        /// <summary>Take up to <paramref name="room"/> dishes of <paramref name="dish"/> from the bottom of a stand; returns how many.</summary>
        public int Scoop(int x, Dish dish, int room)
        {
            if (room <= 0) return 0;
            var col = columns[x];
            var run = 0;
            while (run < col.Count && col[run] == dish) run++;
            var take = System.Math.Min(run, room);
            col.RemoveRange(0, take);
            return take;
        }
    }
}
