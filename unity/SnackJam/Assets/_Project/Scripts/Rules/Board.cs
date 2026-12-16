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
            public int X, Y, Length;
            public Facing Facing;
        }

        public readonly int Width, Height;
        readonly HashSet<(int, int)> blockers;
        // A list, not a dictionary: order matters (it is the order the solver tries taps in).
        List<Body> trucks;

        public ParkingGrid(int width, int height, IEnumerable<(int X, int Y)> blockers, IEnumerable<TruckState> trucks)
        {
            Width = width;
            Height = height;
            this.blockers = new HashSet<(int, int)>(blockers.Select(b => (b.X, b.Y)));
            this.trucks = trucks.Select(t => new Body { Id = t.Id, X = t.X, Y = t.Y, Length = t.Length, Facing = t.Facing }).ToList();
        }

        ParkingGrid(ParkingGrid o)
        {
            Width = o.Width;
            Height = o.Height;
            blockers = o.blockers; // never mutated
            trucks = new List<Body>(o.trucks);
        }

        public ParkingGrid Clone() => new(this);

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
            yield return (x, y);
            if (length == 2)
            {
                var (dx, dy) = Delta(f);
                yield return (x - dx, y - dy);
            }
        }

        public bool CanExit(string id)
        {
            var t = trucks.Find(b => b.Id == id);
            if (t == null) return false;
            var (dx, dy) = Delta(t.Facing);
            for (int x = t.X + dx, y = t.Y + dy; x >= 0 && y >= 0 && x < Width && y < Height; x += dx, y += dy)
                if (IsOccupied(x, y, id)) return false;
            return true;
        }

        public List<string> Movable() => trucks.Where(t => CanExit(t.Id)).Select(t => t.Id).ToList();

        public void Remove(string id) => trucks.RemoveAll(t => t.Id == id);

        public bool IsOccupied(int x, int y, string ignoreId = null)
        {
            if (blockers.Contains((x, y))) return true;
            foreach (var t in trucks)
            {
                if (t.Id == ignoreId) continue;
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
