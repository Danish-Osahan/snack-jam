using System;
using System.IO;
using System.Linq;
using System.Text;
using SnackJam.Game;
using SnackJam.Rules;
using UnityEditor;
using Debug = UnityEngine.Debug;

/// <summary>
/// Report on a range of levels, to catch duds before players do: random-play win rate (fresh seed, 1000 runs) against its
/// band, the same with the twist removed (padlocks, ribbons, ferry, tractors; no change = the twist does nothing), trucks free at the start, solution length,
/// and repeated layouts. Writes docs/levels/audit-FROM-TO.md.
///   AUDIT_FROM=61 AUDIT_TO=100 Unity -batchmode -quit -projectPath unity/SnackJam -executeMethod LevelAudit.Run
/// </summary>
public static class LevelAudit
{
    public static void Run()
    {
        var from = int.TryParse(Environment.GetEnvironmentVariable("AUDIT_FROM"), out var f) ? f : 61;
        var to = int.TryParse(Environment.GetEnvironmentVariable("AUDIT_TO"), out var t) ? t : 100;
        var sb = new StringBuilder($"# Level audit {from}-{to}\n\n| id | band | rate | no-twist rate | trucks | bays | twists | free at start | solve len | flags |\n|---|---|---|---|---|---|---|---|---|---|\n");
        var seen = new System.Collections.Generic.Dictionary<string, int>();
        int duds = 0;
        var ids = Environment.GetEnvironmentVariable("AUDIT_IDS")?.Split(',').Select(int.Parse).ToArray() ?? Enumerable.Range(from, to - from + 1).ToArray(); // AUDIT_IDS=446,1913
        var n = ids.Length;
        var lvs = ids.Select(Levels.Load).ToArray(); // Resources only on the main thread
        var opens = ids.Select(Levels.Load).ToArray();
        var rows = new (string key, string row, System.Collections.Generic.List<string> flags)[n];
        System.Threading.Tasks.Parallel.For(0, n, i =>
        {
            var id = ids[i]; var lv = lvs[i]; var open = opens[i];
            var rate = Generator.RandomWinRate(lv, 1000, 99_991 + id);
            var locks = lv.Trucks.Count(x => x.LockedBy > 0) + lv.Trucks.Count(x => x.TiedTo > 0) / 2 + (lv.Ferry != null ? 1 : 0) + lv.Tractors.Count;
            foreach (var x in open.Trucks) (x.LockedBy, x.TiedTo) = (0, 0);
            (open.Ferry, open.Tractors) = (null, new());
            var noLock = locks > 0 ? Generator.RandomWinRate(open, 1000, 77_773 + id) : rate;
            var free = GameController.FromLevel(lv).LegalTaps().Count;
            var line = Solver.Solve(GameController.FromLevel(lv), 200_000);
            var flags = new System.Collections.Generic.List<string>();
            var measured = Generator.BandFor(rate);
            if (measured == "tutorial") measured = "easy";
            if (measured != lv.Band) flags.Add($"measures {measured}");
            if (locks > 0 && Math.Abs(noLock - rate) < 0.02) flags.Add("twist does nothing");
            if (free <= 1) flags.Add("one move at start");
            if (line == null) flags.Add("NOT SOLVED");
            rows[i] = (string.Join(";", lv.Trucks.Select(x => $"{x.X},{x.Y},{x.Facing},{x.Length}")), $"| {id} | {lv.Band} | {rate:F2} | {noLock:F2} | {lv.Trucks.Count} | {lv.Bays} | {locks} | {free} | {line?.Count.ToString() ?? "-"} | ", flags);
        });
        for (var i = 0; i < n; i++)
        {
            var (key, row, flags) = rows[i];
            if (seen.TryGetValue(key, out var twin)) flags.Add($"same layout as {twin}"); else seen[key] = ids[i];
            if (flags.Count > 0) duds++;
            sb.Append(row + string.Join(", ", flags) + " |\n");
        }
        sb.Append($"\n{duds} flagged of {n}.\n");
        var dir = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "../../../docs/levels"));
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, $"audit-{from}-{to}.md"), sb.ToString());
        Debug.Log($"[audit] {duds} flagged of {n}");
    }
}
