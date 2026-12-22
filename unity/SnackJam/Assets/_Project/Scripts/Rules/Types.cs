using System;
using System.Collections.Generic;

namespace SnackJam.Rules
{
    /// <summary>The five dishes. The web prototype calls these ingredient colours: red = pizza, green = salad, blue = blueberry pie, yellow = burger, purple = ube donut.</summary>
    public enum Dish { Red, Blue, Green, Yellow, Purple }

    public enum Facing { N, E, S, W }

    public enum Phase { Playing, Won, Lost }

    public static class Dishes
    {
        public static Dish Parse(string s) => s switch
        {
            "red" => Dish.Red,
            "blue" => Dish.Blue,
            "green" => Dish.Green,
            "yellow" => Dish.Yellow,
            "purple" => Dish.Purple,
            _ => throw new ArgumentException($"invalid colour '{s}'"),
        };

        /// <summary>Lower-case name, as in the level files and the web prototype.</summary>
        public static string Name(this Dish d) => d.ToString().ToLowerInvariant();
    }

    public sealed class TruckDef
    {
        public int X, Y;
        public Facing Facing;
        public Dish Color;
        public int Capacity;
        /// <summary>Cells along the facing axis. (X, Y) is the front; the body trails behind.</summary>
        public int Length = 1;
        /// <summary>Snowed in: cannot leave until this many trucks have left the lot. 0 = free.</summary>
        public int Frozen;
        /// <summary>Mystery truck: its dish is hidden until its road out is clear. Display only.</summary>
        public bool Hidden;
        /// <summary>Canyon: padlocked until the truck carrying its key (1-based index into Trucks) has left the lot. 0 = free.</summary>
        public int LockedBy;
        /// <summary>Blossom: tied by ribbon to this truck (1-based index into Trucks; both name each other). A tap on either drives both out. 0 = free.</summary>
        public int TiedTo;
    }

    public enum World { Night, Beach, Snow, Park, Canyon, Blossom, Harbour, Harvest }

    public sealed class LevelDef
    {
        public int Id;
        public int Bays;
        public int GridWidth;
        public int GridHeight;
        public List<TruckDef> Trucks = new();
        public List<(int X, int Y)> Blockers = new();
        /// <summary>Dish stands, each bottom to top (index 0 is served first).</summary>
        public List<List<Dish>> Sand = new();
        public string Tutorial;
        public string Band;
        /// <summary>Look of the level. Display only.</summary>
        public World World;
        /// <summary>Beach: bottom rows that flood while the tide is in; 0 = no tide.</summary>
        public int TideRows;
        /// <summary>The tide turns every this many trucks leaving the lot.</summary>
        public int TidePeriod;
        /// <summary>Serving window: only the first this-many customers can be served; 0 = no window.</summary>
        public int Window;
        /// <summary>Park: barriers on empty cells; each blocks the road until Opens trucks have left the lot.</summary>
        public List<(int X, int Y, int Opens)> Gates = new();
        /// <summary>Harbour: the lot side whose exit is a ferry slip, or null. Trucks leaving that way board the ferry.</summary>
        public Facing? Ferry;
        /// <summary>Harvest: tractors on empty cells. Each rolls one cell along its facing after every truck leaves the lot.</summary>
        public List<(int X, int Y, Facing Facing)> Tractors = new();
    }

    public sealed class TruckState
    {
        public string Id;
        public int X, Y;
        public Facing Facing;
        public Dish Color;
        public int Capacity;
        public int Length;
        public int Frozen;
        public bool Hidden;
        public int LockedBy;
        public int TiedTo;
        public int Filled;
        public int? BayIndex;
        public bool Departed;

        public TruckState Clone() => (TruckState)MemberwiseClone();
    }

    public enum GameEventType { Park, Scoop, Depart }

    /// <summary>What happened during one accepted tap, in order. Views animate these; rules never read them.</summary>
    public readonly struct GameEvent
    {
        public readonly GameEventType Type;
        public readonly string TruckId;
        public readonly int Bay;
        /// <summary>Stand scooped from; -1 unless Scoop.</summary>
        public readonly int Pile;
        /// <summary>Dishes taken; 0 unless Scoop.</summary>
        public readonly int Count;

        public GameEvent(GameEventType type, string truckId, int bay, int pile = -1, int count = 0)
        {
            Type = type;
            TruckId = truckId;
            Bay = bay;
            Pile = pile;
            Count = count;
        }
    }

    public sealed class TapResult
    {
        public bool Ok;
        /// <summary>not_playing | invalid_truck | path_blocked | snowed_in | locked | flooded | gate_closed | ferry_away | bays_full, or null when Ok.</summary>
        public string Reason;
        public List<GameEvent> Events = new();
    }
}
