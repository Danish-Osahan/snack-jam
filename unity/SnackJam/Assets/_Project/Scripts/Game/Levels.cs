using System;
using System.Linq;
using SnackJam.Rules;
using UnityEngine;

namespace SnackJam.Game
{
    /// <summary>
    /// Loads levels from Resources/Levels/level-NN.json. Those files are generated from the web prototype's
    /// levels by `npm run export:unity`; edit levels there, not here.
    /// </summary>
    public static class Levels
    {
        [Serializable] class TruckFile { public int x, y, capacity, length = 1, frozen, lockedBy, tiedTo; public bool hidden; public string facing, color; }
        [Serializable] class TideFile { public int rows, period; }
        [Serializable] class CellFile { public int x, y; }
        [Serializable] class GateFile { public int x, y, opens; }
        [Serializable] class TractorFile { public int x, y; public string facing; }
        [Serializable] class ColumnFile { public string[] cells; }
        [Serializable]
        class LevelFile
        {
            public int id, bays, gridWidth, gridHeight;
            public string band, tutorial, world;
            public TideFile tide;
            public int window;
            public TruckFile[] trucks;
            public CellFile[] blockers;
            public GateFile[] gates;
            public TractorFile[] tractors;
            /// <summary>Harbour ferry side (N/E/S/W), or empty.</summary>
            public string ferry;
            public ColumnFile[] sand;
        }

        /// <summary>
        /// Level id. 1-60 are curated, one file each; later levels are generated (Editor/LevelPacks.cs) and packed 100 to
        /// a file in Resources/Packs, one compact level per line, so thousands cost a few hundred KB.
        /// </summary>
        public static LevelDef Load(int id)
        {
            if (id <= Generator.CuratedLevels)
            {
                var asset = Resources.Load<TextAsset>($"Levels/level-{id:00}");
                if (asset == null) throw new ArgumentException($"Missing level {id}");
                return Parse(asset.text);
            }
            var lines = Pack((id - Generator.CuratedLevels - 1) / PackSize);
            var i = (id - Generator.CuratedLevels - 1) % PackSize;
            if (lines == null || i >= lines.Length) throw new ArgumentException($"Missing level {id}");
            return Parse(lines[i]);
        }

        public const int PackSize = 100;
        static readonly System.Collections.Generic.Dictionary<int, string[]> packs = new();
        static int count;

        static string[] Pack(int k)
        {
            if (packs.TryGetValue(k, out var lines)) return lines;
            var asset = Resources.Load<TextAsset>($"Packs/pack-{k + 1:00}");
            lines = asset ? asset.text.Split('\n', StringSplitOptions.RemoveEmptyEntries) : null;
            return packs[k] = lines;
        }

        /// <summary>How many levels ship: the curated ones plus every packed one.</summary>
        public static int Count
        {
            get
            {
                if (count > 0) return count;
                count = Generator.CuratedLevels;
                for (var k = 0; Pack(k) is { } lines; k++) count += lines.Length;
                return count;
            }
        }

        /// <summary>A level's world without loading it: curated chapters, then 20-level chapters cycling the four.</summary>
        public static World WorldOf(int id) => id > Generator.CuratedLevels ? Generator.WorldOf(id)
            : id <= 10 ? World.Night : id <= 20 ? World.Beach : id <= 30 ? World.Snow : World.Park;

        /// <summary>One level as a single line of JSON, the pack format.</summary>
        public static string ToJson(LevelDef l) => JsonUtility.ToJson(new LevelFile
        {
            id = l.Id, bays = l.Bays, gridWidth = l.GridWidth, gridHeight = l.GridHeight, band = l.Band, tutorial = l.Tutorial,
            world = l.World.ToString().ToLowerInvariant(), window = l.Window,
            tide = l.TideRows > 0 ? new TideFile { rows = l.TideRows, period = l.TidePeriod } : null,
            trucks = l.Trucks.Select(t => new TruckFile
            {
                x = t.X, y = t.Y, capacity = t.Capacity, length = t.Length, frozen = t.Frozen, hidden = t.Hidden, lockedBy = t.LockedBy, tiedTo = t.TiedTo,
                facing = t.Facing.ToString(), color = t.Color.Name(),
            }).ToArray(),
            blockers = l.Blockers.Select(b => new CellFile { x = b.X, y = b.Y }).ToArray(),
            gates = l.Gates.Select(g => new GateFile { x = g.X, y = g.Y, opens = g.Opens }).ToArray(),
            tractors = l.Tractors.Select(t => new TractorFile { x = t.X, y = t.Y, facing = t.Facing.ToString() }).ToArray(),
            ferry = l.Ferry?.ToString(),
            sand = l.Sand.Select(c => new ColumnFile { cells = c.Select(d => d.Name()).ToArray() }).ToArray(),
        });

        public static LevelDef Parse(string json)
        {
            var f = JsonUtility.FromJson<LevelFile>(json);
            return LevelValidator.Validate(new LevelDef
            {
                Id = f.id,
                Bays = f.bays,
                GridWidth = f.gridWidth,
                GridHeight = f.gridHeight,
                Band = string.IsNullOrEmpty(f.band) ? null : f.band,
                Tutorial = string.IsNullOrEmpty(f.tutorial) ? null : f.tutorial,
                World = string.IsNullOrEmpty(f.world) ? World.Night : Enum.Parse<World>(f.world, true),
                TideRows = f.tide?.rows ?? 0,
                TidePeriod = f.tide?.period ?? 0,
                Window = f.window,
                Trucks = f.trucks.Select(t => new TruckDef
                {
                    X = t.x,
                    Y = t.y,
                    Facing = Enum.Parse<Facing>(t.facing),
                    Color = Dishes.Parse(t.color),
                    Capacity = t.capacity,
                    Length = t.length,
                    Frozen = t.frozen,
                    Hidden = t.hidden,
                    LockedBy = t.lockedBy,
                    TiedTo = t.tiedTo,
                }).ToList(),
                Ferry = string.IsNullOrEmpty(f.ferry) ? null : Enum.Parse<Facing>(f.ferry),
                Tractors = (f.tractors ?? Array.Empty<TractorFile>()).Select(t => (t.x, t.y, Enum.Parse<Facing>(t.facing))).ToList(),
                Gates = (f.gates ?? Array.Empty<GateFile>()).Select(g => (g.x, g.y, g.opens)).ToList(),
                Blockers = (f.blockers ?? Array.Empty<CellFile>()).Select(b => (b.x, b.y)).ToList(),
                Sand = f.sand.Select(c => c.cells.Select(Dishes.Parse).ToList()).ToList(),
            });
        }

        /// <summary>Ids of every bundled level, ascending.</summary>
        public static int[] All() => Enumerable.Range(1, Count).ToArray();

        /// <summary>Ids of the curated level files (each has a golden trace).</summary>
        public static int[] Curated() => Resources.LoadAll<TextAsset>("Levels")
            .Select(a => int.Parse(a.name.Substring("level-".Length)))
            .OrderBy(i => i)
            .ToArray();
    }
}
