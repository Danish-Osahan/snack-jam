using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SnackJam.Game;
using SnackJam.Rules;
using UnityEngine;

namespace SnackJam.Tests
{
    /// <summary>
    /// The C# rules must do exactly what the TypeScript rules did. Golden/traces.json is recorded from the web
    /// prototype by `npm run export:unity`: every step's result, events, position key, phase and crowd score, for a
    /// solver win and a seeded random game (illegal taps, undo, extra bay, losses) on every level.
    /// </summary>
    public class GoldenTraceTests
    {
        [Serializable] class Ev { public string type, truckId; public int bay, pile, count; }
        [Serializable]
        class Step
        {
            public string action, reason, stateKey, phase, queue, vip, hidden;
            public bool ok;
            public Ev[] events;
            public int mood, tips;
        }
        [Serializable] class LevelTrace { public int levelId; public string[] solve, hint; public Step[] solveSteps, randomSteps; }
        [Serializable] class Traces { public LevelTrace[] levels; }

        static readonly LevelTrace[] All = JsonUtility.FromJson<Traces>(
            File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Tests/EditMode/Golden/traces.json"))).levels;

        static IEnumerable<int> LevelIds() => All.Select(t => t.levelId);
        static LevelTrace Trace(int id) => All.First(t => t.levelId == id);

        [Test]
        public void EveryLevelHasATrace() => CollectionAssert.AreEqual(Levels.Curated(), LevelIds().ToArray());

        [TestCaseSource(nameof(LevelIds))]
        public void SolverWinMatches(int id) => Replay(id, Trace(id).solveSteps);

        [TestCaseSource(nameof(LevelIds))]
        public void RandomGameMatches(int id) => Replay(id, Trace(id).randomSteps);

        [TestCaseSource(nameof(LevelIds))]
        public void SolverAndHintMatch(int id)
        {
            var level = Levels.Load(id);
            var c = GameController.FromLevel(level);
            CollectionAssert.AreEqual(Trace(id).solve, Solver.Solve(c, 60_000) ?? new List<string>(), "solve");
            var crowd = Crowd.Start(level.Trucks.Select(t => t.Color), level.Id);
            CollectionAssert.AreEqual(Trace(id).hint, Solver.HintLine(c, crowd) ?? new List<string>(), "hint");
        }

        /// <summary>Plays the recorded actions like the game screen does (crowd serves departures, undo rewinds) and compares each step.</summary>
        static void Replay(int id, Step[] steps)
        {
            var level = Levels.Load(id);
            var c = GameController.FromLevel(level);
            var start = Crowd.Start(level.Trucks.Select(t => t.Color), level.Id);
            var crowd = start;
            var departures = new List<List<Dish>>();
            for (var i = 0; i < steps.Length; i++)
            {
                var s = steps[i];
                var at = $"level {id} step {i} ({s.action})";
                bool ok;
                string reason = "";
                var events = new List<GameEvent>();
                if (s.action == "undo")
                {
                    ok = c.Undo();
                    if (ok)
                    {
                        departures.RemoveAt(departures.Count - 1);
                        crowd = Crowd.Replay(start, departures.SelectMany(d => d));
                    }
                }
                else if (s.action == GameController.ExtraBay)
                {
                    ok = c.UseExtraBay();
                    if (ok) departures.Add(new List<Dish>());
                }
                else
                {
                    var r = c.TapTruck(s.action);
                    ok = r.Ok;
                    reason = r.Reason ?? "";
                    events = r.Events;
                    if (ok)
                    {
                        var gone = r.Events.Where(e => e.Type == GameEventType.Depart).Select(e => c.Truck(e.TruckId).Color).ToList();
                        departures.Add(gone);
                        foreach (var g in gone) crowd = Crowd.Serve(crowd, g).state;
                    }
                }
                Assert.AreEqual(s.ok, ok, $"{at}: ok");
                Assert.AreEqual(s.reason, reason, $"{at}: reason");
                Assert.AreEqual(
                    string.Join(" ", s.events.Select(e => $"{e.type}:{e.truckId}:{e.bay}:{e.pile}:{e.count}")),
                    string.Join(" ", events.Select(e => $"{e.Type.ToString().ToLowerInvariant()}:{e.TruckId}:{e.Bay}:{e.Pile}:{e.Count}")),
                    $"{at}: events");
                Assert.AreEqual(s.stateKey, c.StateKey(), $"{at}: state");
                Assert.AreEqual(s.phase, c.Phase.ToString().ToLowerInvariant(), $"{at}: phase");
                Assert.AreEqual(s.queue, string.Join(",", crowd.Queue.Select(d => d.Name())), $"{at}: queue");
                Assert.AreEqual(s.vip, string.Join(",", crowd.Vip.Select(v => v ? 1 : 0)), $"{at}: vip");
                Assert.AreEqual(s.mood, crowd.Mood, $"{at}: mood");
                Assert.AreEqual(s.tips, crowd.Tips, $"{at}: tips");
                Assert.AreEqual(s.hidden, string.Join(",", c.Trucks.Where(t => c.IsHidden(t.Id)).Select(t => t.Id)), $"{at}: hidden");
            }
        }
    }

    public class RulesTests
    {
        [Test]
        public void OverlappingTrucksAreRejected()
        {
            const string json = "{\"id\":99,\"bays\":2,\"gridWidth\":2,\"gridHeight\":2,\"trucks\":[" +
                "{\"x\":0,\"y\":0,\"facing\":\"N\",\"color\":\"red\",\"capacity\":1,\"length\":1}," +
                "{\"x\":0,\"y\":1,\"facing\":\"S\",\"color\":\"red\",\"capacity\":1,\"length\":2}]," +
                "\"blockers\":[],\"sand\":[{\"cells\":[\"red\",\"red\"]}],\"tutorial\":\"\"}";
            Assert.Throws<ArgumentException>(() => Levels.Parse(json));
        }

        [Test]
        public void VipServedAtFrontTipsTriple()
        {
            var s = new CrowdState { Queue = new List<Dish> { Dish.Red, Dish.Blue }, Vip = new List<bool> { true, false }, Mood = 2 };
            var (_, hit) = Crowd.Serve(s, Dish.Red);
            Assert.IsTrue(hit.Match && hit.IsVip);
            Assert.AreEqual((2 + 3) * Crowd.VipMult, hit.Tip);
            var (miss, missResult) = Crowd.Serve(s, Dish.Blue);
            Assert.IsTrue(missResult.SkippedVip);
            Assert.AreEqual(0, miss.Mood);
        }

        [Test]
        public void UndoRestoresThePosition()
        {
            var c = GameController.FromLevel(Levels.Load(5));
            var before = c.StateKey();
            var tap = c.LegalTaps()[0];
            Assert.IsTrue(c.TapTruck(tap).Ok);
            Assert.AreNotEqual(before, c.StateKey());
            Assert.IsTrue(c.Undo());
            Assert.AreEqual(before, c.StateKey());
            Assert.IsFalse(c.CanUndo);
        }
    }
}
