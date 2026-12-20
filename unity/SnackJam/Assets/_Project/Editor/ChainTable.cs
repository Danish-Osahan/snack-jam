using System.IO;
using System.Linq;
using SnackJam.Game;
using SnackJam.Rules;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Writes Resources/chains.txt: each level's best clean chain the solver finds, which sets its bronze, silver
/// and gold chain medals. Run again after levels change:
///   Unity -batchmode -quit -projectPath unity/SnackJam -executeMethod ChainTable.Write
/// </summary>
public static class ChainTable
{
    [MenuItem("Snack Jam/Write chain table")]
    public static void Write()
    {
        var chains = LevelPacks.ReadChains();
        var budget = int.TryParse(System.Environment.GetEnvironmentVariable("CHAIN_NODES"), out var n) ? n : 50_000;
        var only = System.Environment.GetEnvironmentVariable("CHAIN_LEVELS")?.Split(',').Select(int.Parse).ToArray();
        foreach (var id in only ?? Levels.Curated())
        {
            var level = Levels.Load(id);
            var best = Solver.BestChain(GameController.FromLevel(level), Crowd.Start(level.Trucks.Select(t => t.Color), level.Id), budget);
            chains[id] = best;
            Debug.Log($"[chains] level {id}: {level.Trucks.Count} trucks, best chain {best}");
        }
        if (only != null) return; // a probe: leave the table alone
        LevelPacks.WriteChains(chains);
        AssetDatabase.Refresh();
    }
}
