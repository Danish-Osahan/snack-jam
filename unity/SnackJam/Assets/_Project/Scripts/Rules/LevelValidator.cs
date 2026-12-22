using System;
using System.Collections.Generic;

namespace SnackJam.Rules
{
    /// <summary>Same checks as prototype/snack-jam/src/game/levelLoader.ts, on an already-parsed level.</summary>
    public static class LevelValidator
    {
        public static LevelDef Validate(LevelDef l)
        {
            if (l.Bays < 1) throw new ArgumentException("bays must be >= 1");
            if (l.TideRows != 0 && (l.TideRows < 1 || l.TideRows >= l.GridHeight)) throw new ArgumentException("tide.rows must be 1 to gridHeight - 1");
            if (l.Window < 0) throw new ArgumentException("window must be >= 1");
            if (l.TideRows != 0 && l.TidePeriod < 1) throw new ArgumentException("tide.period must be >= 1");
            bool Inside(int x, int y) => x >= 0 && y >= 0 && x < l.GridWidth && y < l.GridHeight;
            var taken = new HashSet<(int, int)>();
            for (var i = 0; i < l.Blockers.Count; i++)
            {
                if (!Inside(l.Blockers[i].X, l.Blockers[i].Y)) throw new ArgumentException($"blockers[{i}] outside grid");
                taken.Add((l.Blockers[i].X, l.Blockers[i].Y));
            }
            for (var i = 0; i < l.Gates.Count; i++)
            {
                if (!Inside(l.Gates[i].X, l.Gates[i].Y)) throw new ArgumentException($"blockers[{i}] outside grid");
                if (l.Gates[i].Opens < 1) throw new ArgumentException($"gates[{i}].opens must be >= 1");
                taken.Add((l.Gates[i].X, l.Gates[i].Y));
            }
            for (var i = 0; i < l.Tractors.Count; i++)
                if (!Inside(l.Tractors[i].X, l.Tractors[i].Y) || !taken.Add((l.Tractors[i].X, l.Tractors[i].Y))) throw new ArgumentException($"tractors[{i}] outside grid or on another object");
            for (var i = 0; i < l.Trucks.Count; i++)
            {
                var t = l.Trucks[i];
                if (t.Capacity < 1) throw new ArgumentException($"trucks[{i}].capacity must be >= 1");
                if (t.Length < 1 || t.Length > 3) throw new ArgumentException($"trucks[{i}].length must be 1 to 3");
                if (t.Frozen < 0) throw new ArgumentException($"trucks[{i}].frozen must be >= 0");
                if (t.LockedBy < 0 || t.LockedBy > l.Trucks.Count || t.LockedBy == i + 1) throw new ArgumentException($"trucks[{i}].lockedBy must name another truck");
                if (t.TiedTo != 0 && (t.TiedTo < 0 || t.TiedTo > l.Trucks.Count || t.TiedTo == i + 1 || l.Trucks[t.TiedTo - 1].TiedTo != i + 1)) throw new ArgumentException($"trucks[{i}].tiedTo must name another truck tied back to it");
                foreach (var c in ParkingGrid.Cells(t.X, t.Y, t.Facing, t.Length))
                {
                    if (!Inside(c.x, c.y)) throw new ArgumentException($"trucks[{i}] outside grid");
                    if (!taken.Add(c)) throw new ArgumentException($"trucks[{i}] overlaps another object at {c.x},{c.y}");
                }
            }
            return l;
        }
    }
}
