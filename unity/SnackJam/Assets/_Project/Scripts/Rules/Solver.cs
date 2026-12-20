using System.Collections.Generic;
using System.Linq;

namespace SnackJam.Rules
{
    /// <summary>Booster-free search, ported from prototype/snack-jam/src/game/solver.ts. Same move order, same answers.</summary>
    public static class Solver
    {
        /// <summary>
        /// Depth-first search for a winning tap order. Returns the taps, an empty list if already won, or null if none
        /// was found within the node budget. With a crowd, taps that serve the front customer are tried first
        /// (VIP counts triple), then taps that send nobody, then taps that skip the front customer.
        /// </summary>
        public static List<string> Solve(GameController start, int maxNodes = 200_000, CrowdState crowd = null)
        {
            var seen = new HashSet<string>();
            var nodes = 0;
            var path = new List<string>();

            bool Visit(GameController c, CrowdState cs)
            {
                if (c.Phase == Phase.Won) return true;
                if (c.Phase == Phase.Lost || ++nodes > maxNodes) return false;
                if (!seen.Add(c.StateKey())) return false;
                var moves = c.LegalTaps().Select(id =>
                {
                    var next = c.Clone();
                    var events = next.TapTruck(id).Events;
                    if (cs == null) return (id, next, cs, score: 0);
                    var state = cs;
                    var score = 0;
                    foreach (var e in events)
                    {
                        if (e.Type != GameEventType.Depart) continue;
                        var r = Crowd.Serve(state, c.Truck(e.TruckId).Color);
                        state = r.state;
                        score += r.result.Match ? (r.result.IsVip ? 3 : 1) : -1;
                    }
                    return (id, next, cs: state, score);
                }).ToList();
                // OrderByDescending is stable: ties keep the plain order, like Array.sort in JavaScript.
                if (cs != null) moves = moves.OrderByDescending(m => m.score).ToList();
                foreach (var m in moves)
                {
                    path.Add(m.id);
                    if (Visit(m.next, m.cs)) return true;
                    path.RemoveAt(path.Count - 1);
                }
                return false;
            }

            return Visit(start.Clone(), crowd) ? path : null;
        }

        /// <summary>
        /// The longest clean chain found in any winning line (canvas 65): matched serves in a row by trucks that never
        /// waited full on a tray. A wrong serve or a truck left waiting breaks it. Searches until the node budget runs
        /// out, so this is the best found, a floor on the true best.
        /// </summary>
        public static int BestChain(GameController start, CrowdState crowd, int maxNodes = 50_000)
        {
            var seen = new HashSet<string>();
            var nodes = 0;
            var best = 0;

            void Visit(GameController c, CrowdState cs, int chain, int top, HashSet<string> waited)
            {
                if (c.Phase == Phase.Won) { best = System.Math.Max(best, top); return; }
                if (c.Phase == Phase.Lost || ++nodes > maxNodes || top + c.Trucks.Count(t => !t.Departed) <= best) return;
                if (!seen.Add($"{c.StateKey()}|{chain}|{top}")) return;
                var moves = c.LegalTaps().Select(id =>
                {
                    var next = c.Clone();
                    var events = next.TapTruck(id).Events;
                    var state = cs;
                    int ch = chain, tp = top, score = 0;
                    foreach (var e in events)
                    {
                        if (e.Type != GameEventType.Depart) continue;
                        var r = Crowd.Serve(state, c.Truck(e.TruckId).Color);
                        state = r.state;
                        score += r.result.Match ? 1 : -1;
                        if (!r.result.Match) ch = 0;
                        else if (!waited.Contains(e.TruckId)) tp = System.Math.Max(tp, ++ch);
                    }
                    var w = waited;
                    foreach (var t in next.Trucks)
                        if (t.BayIndex != null && !t.Departed && t.Filled >= t.Capacity && !w.Contains(t.Id))
                        {
                            if (w == waited) w = new HashSet<string>(waited);
                            w.Add(t.Id);
                            ch = 0;
                            score -= 2;
                        }
                    return (next, state, ch, tp, w, score);
                }).OrderByDescending(m => m.score).ToList();
                foreach (var m in moves) Visit(m.next, m.state, m.ch, m.tp, m.w);
            }

            Visit(start.Clone(), crowd, 0, 0, new HashSet<string>());
            return best;
        }

        /// <summary>Tips a tap line would earn from here.</summary>
        public static int LineTips(GameController start, CrowdState crowd, IEnumerable<string> taps)
        {
            var c = start.Clone();
            var cs = crowd;
            foreach (var id in taps)
                foreach (var e in c.TapTruck(id).Events)
                    if (e.Type == GameEventType.Depart) cs = Crowd.Serve(cs, c.Truck(e.TruckId).Color).state;
            return cs.Tips;
        }

        /// <summary>Hint line: the order-aware search or the plain one, whichever earns more tips.</summary>
        public static List<string> HintLine(GameController start, CrowdState crowd, int maxNodes = 60_000)
        {
            var lines = new[] { Solve(start, maxNodes, crowd), Solve(start, maxNodes) }.Where(l => l != null).ToList();
            if (lines.Count == 0) return null;
            return lines.Aggregate((a, b) => LineTips(start, crowd, b) > LineTips(start, crowd, a) ? b : a);
        }
    }
}
