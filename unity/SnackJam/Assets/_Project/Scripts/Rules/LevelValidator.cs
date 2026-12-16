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
            bool Inside(int x, int y) => x >= 0 && y >= 0 && x < l.GridWidth && y < l.GridHeight;
            var taken = new HashSet<(int, int)>();
            for (var i = 0; i < l.Blockers.Count; i++)
            {
                if (!Inside(l.Blockers[i].X, l.Blockers[i].Y)) throw new ArgumentException($"blockers[{i}] outside grid");
                taken.Add((l.Blockers[i].X, l.Blockers[i].Y));
            }
            for (var i = 0; i < l.Trucks.Count; i++)
            {
                var t = l.Trucks[i];
                if (t.Capacity < 1) throw new ArgumentException($"trucks[{i}].capacity must be >= 1");
                if (t.Length != 1 && t.Length != 2) throw new ArgumentException($"trucks[{i}].length must be 1 or 2");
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
