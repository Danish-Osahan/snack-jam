using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using SnackJam.Game;
using SnackJam.Rules;
using UnityEditor;
using Debug = UnityEngine.Debug;

/// <summary>
/// Generates the levels after the curated 60 into Resources/Packs/pack-NN.txt (100 a pack, one level per line), each
/// proven solvable and rated by random play, and adds each level's best clean chain to Resources/chains.txt.
///   Unity -batchmode -quit -projectPath unity/SnackJam -executeMethod LevelPacks.Write
/// PACKS=n sets how many packs (default 20: levels 61-2060); PACK_FROM=k rebuilds from pack k on (default: only missing packs).
/// Seeded, so a rebuild gives the same levels.
/// </summary>
public static class LevelPacks
{
    static string Root => Path.Combine(UnityEngine.Application.dataPath, "_Project/Resources");

    [MenuItem("Snack Jam/Write level packs")]
    public static void Write()
    {
        var packs = int.TryParse(Environment.GetEnvironmentVariable("PACKS"), out var p) ? p : 20;
        var from = int.TryParse(Environment.GetEnvironmentVariable("PACK_FROM"), out var f) ? f : int.MaxValue;
        Directory.CreateDirectory(Path.Combine(Root, "Packs"));
        var chains = ReadChains();
        // ONLY=61-100: regenerate just these levels inside their packs (more random-play runs, so bands are measured tighter).
        if (Environment.GetEnvironmentVariable("ONLY") is { } only)
        {
            var r = only.Split('-').Select(int.Parse).ToArray();
            for (var id = r[0]; id <= r[1]; id++)
            {
                var file = Path.Combine(Root, "Packs", $"pack-{(id - Generator.CuratedLevels - 1) / Levels.PackSize + 1:00}.txt");
                var lines = File.ReadAllLines(file);
                var (level, rate, inBand) = Generator.Generate(id, Generator.SpecFor(id), 300, 600);
                level.Band = Generator.BandFor(rate) == "tutorial" ? "easy" : Generator.BandFor(rate);
                lines[(id - Generator.CuratedLevels - 1) % Levels.PackSize] = Levels.ToJson(level);
                File.WriteAllText(file, string.Join("\n", lines) + "\n");
                chains[id] = Solver.BestChain(GameController.FromLevel(level), Crowd.Start(level.Trucks.Select(t => t.Color), id), 15_000);
                Debug.Log($"[packs] level {id}: {level.Band} {rate:F2}{(inBand ? "" : " OFF-BAND")}");
            }
            WriteChains(chains);
            AssetDatabase.Refresh();
            return;
        }
        for (var k = 1; k <= packs; k++)
        {
            var file = Path.Combine(Root, "Packs", $"pack-{k:00}.txt");
            if (File.Exists(file) && k < from) continue;
            var clock = Stopwatch.StartNew();
            var sb = new StringBuilder();
            int off = 0;
            for (var i = 0; i < Levels.PackSize; i++)
            {
                var id = Generator.CuratedLevels + (k - 1) * Levels.PackSize + i + 1;
                var spec = Generator.SpecFor(id);
                var (level, rate, inBand) = Generator.Generate(id, spec);
                level.Band = Generator.BandFor(rate) == "tutorial" ? "easy" : Generator.BandFor(rate); // label what it measured
                if (!inBand) off++;
                sb.Append(Levels.ToJson(level)).Append('\n');
                chains[id] = Solver.BestChain(GameController.FromLevel(level), Crowd.Start(level.Trucks.Select(t => t.Color), id), 15_000);
            }
            File.WriteAllText(file, sb.ToString());
            Debug.Log($"[packs] pack {k}: levels {Generator.CuratedLevels + (k - 1) * Levels.PackSize + 1}-{Generator.CuratedLevels + k * Levels.PackSize}, {off} off-band, {clock.Elapsed.TotalSeconds:F0} s, {sb.Length / 1024} KB");
            WriteChains(chains); // after every pack, so a stopped run keeps its work
        }
        AssetDatabase.Refresh();
    }

    internal static System.Collections.Generic.SortedDictionary<int, int> ReadChains()
    {
        var d = new System.Collections.Generic.SortedDictionary<int, int>();
        var path = Path.Combine(Root, "chains.txt");
        if (!File.Exists(path)) return d;
        foreach (var line in File.ReadAllLines(path))
        {
            var x = line.Split(' ');
            if (x.Length == 2 && int.TryParse(x[0], out var id) && int.TryParse(x[1], out var b)) d[id] = b;
        }
        return d;
    }

    internal static void WriteChains(System.Collections.Generic.SortedDictionary<int, int> d) =>
        File.WriteAllText(Path.Combine(Root, "chains.txt"),
            "# level best_chain (ChainTable.Write for 1-60, LevelPacks.Write after)\n" + string.Concat(d.Select(kv => $"{kv.Key} {kv.Value}\n")));
}
