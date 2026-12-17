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
        [Serializable] class TruckFile { public int x, y, capacity, length = 1, frozen; public bool hidden; public string facing, color; }
        [Serializable] class TideFile { public int rows, period; }
        [Serializable] class CellFile { public int x, y; }
        [Serializable] class GateFile { public int x, y, opens; }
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
            public ColumnFile[] sand;
        }

        public static LevelDef Load(int id)
        {
            var asset = Resources.Load<TextAsset>($"Levels/level-{id:00}");
            if (asset == null) throw new ArgumentException($"Missing level {id}");
            return Parse(asset.text);
        }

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
                }).ToList(),
                Gates = (f.gates ?? Array.Empty<GateFile>()).Select(g => (g.x, g.y, g.opens)).ToList(),
                Blockers = (f.blockers ?? Array.Empty<CellFile>()).Select(b => (b.x, b.y)).ToList(),
                Sand = f.sand.Select(c => c.cells.Select(Dishes.Parse).ToList()).ToList(),
            });
        }

        /// <summary>Ids of every bundled level, ascending.</summary>
        public static int[] All() => Resources.LoadAll<TextAsset>("Levels")
            .Select(a => int.Parse(a.name.Substring("level-".Length)))
            .OrderBy(i => i)
            .ToArray();
    }
}
