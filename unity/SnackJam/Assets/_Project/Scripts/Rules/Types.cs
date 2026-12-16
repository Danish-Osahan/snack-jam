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
    }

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
    }

    public sealed class TruckState
    {
        public string Id;
        public int X, Y;
        public Facing Facing;
        public Dish Color;
        public int Capacity;
        public int Length;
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
        /// <summary>not_playing | invalid_truck | path_blocked | bays_full, or null when Ok.</summary>
        public string Reason;
        public List<GameEvent> Events = new();
    }
}
