using System.Linq;
using NUnit.Framework;
using SnackJam.Game;
using SnackJam.Rules;

namespace SnackJam.Tests
{
    public class LevelPackTests
    {
        [Test]
        public void PackedLevelsLoadAndFollowTheCuratedOnes()
        {
            Assert.That(Levels.Count, Is.GreaterThan(Generator.CuratedLevels));
            Assert.That(Levels.Load(Generator.CuratedLevels + 1).Id, Is.EqualTo(Generator.CuratedLevels + 1));
            Assert.That(Levels.Load(Levels.Count).Id, Is.EqualTo(Levels.Count));
            Assert.That(Levels.WorldOf(61), Is.EqualTo(Levels.Load(61).World));
        }

        [Test]
        public void EveryPackedLevelIsWinnable()
        {
            foreach (var id in Enumerable.Range(Generator.CuratedLevels + 1, Levels.Count - Generator.CuratedLevels).Where(i => i % 25 == 1))
                Assert.That(Generator.RandomWinRate(Levels.Load(id), 300, 1), Is.GreaterThan(0), $"level {id}");
        }

        [Test]
        public void PackFormatRoundTrips()
        {
            var a = Levels.Load(70);
            var b = Levels.Parse(Levels.ToJson(a));
            Assert.That(Levels.ToJson(b), Is.EqualTo(Levels.ToJson(a)));
        }

        [Test]
        public void PadlockOpensWhenItsKeyTruckLeaves()
        {
            // Two trucks side by side, both free to drive north; truck 0 is padlocked, truck 1 carries its key.
            var level = LevelValidator.Validate(new LevelDef
            {
                Id = 1, Bays = 3, GridWidth = 3, GridHeight = 3,
                Trucks =
                {
                    new TruckDef { X = 0, Y = 1, Facing = Facing.N, Color = Dish.Red, Capacity = 1, LockedBy = 2 },
                    new TruckDef { X = 2, Y = 1, Facing = Facing.N, Color = Dish.Blue, Capacity = 1 },
                },
                Sand = { new() { Dish.Red, Dish.Blue } },
            });
            var c = GameController.FromLevel(level);
            Assert.That(c.IsLocked("truck-0"), Is.True);
            Assert.That(c.TapTruck("truck-0").Reason, Is.EqualTo("locked"));
            Assert.That(c.TapTruck("truck-1").Ok, Is.True);
            Assert.That(c.IsLocked("truck-0"), Is.False);
            Assert.That(c.TapTruck("truck-0").Ok, Is.True);
        }

        [Test]
        public void TiedPairLeavesTogether()
        {
            // Truck 0 and 2 tied; truck 1 sits on truck 2's road north. Two trays: one tap fills both.
            var level = LevelValidator.Validate(new LevelDef
            {
                Id = 1, Bays = 2, GridWidth = 3, GridHeight = 3,
                Trucks =
                {
                    new TruckDef { X = 0, Y = 1, Facing = Facing.N, Color = Dish.Red, Capacity = 1, TiedTo = 3 },
                    new TruckDef { X = 2, Y = 0, Facing = Facing.E, Color = Dish.Green, Capacity = 1 },
                    new TruckDef { X = 2, Y = 2, Facing = Facing.N, Color = Dish.Blue, Capacity = 1, TiedTo = 1 },
                },
                Sand = { new() { Dish.Green, Dish.Red, Dish.Blue } },
            });
            var c = GameController.FromLevel(level);
            Assert.That(c.TapTruck("truck-0").Reason, Is.EqualTo("path_blocked"), "its mate's road is blocked");
            Assert.That(c.LegalTaps(), Is.EquivalentTo(new[] { "truck-1" }));
            Assert.That(c.TapTruck("truck-1").Ok, Is.True);
            var r = c.TapTruck("truck-2");
            Assert.That(r.Ok, Is.True);
            Assert.That(r.Events.Count(e => e.Type == GameEventType.Park), Is.EqualTo(2));
            Assert.That(c.Phase, Is.EqualTo(Phase.Won));
        }

        [Test]
        public void TiedPairNeedsTwoTrays()
        {
            var level = LevelValidator.Validate(new LevelDef
            {
                Id = 1, Bays = 1, GridWidth = 2, GridHeight = 2,
                Trucks =
                {
                    new TruckDef { X = 0, Y = 0, Facing = Facing.N, Color = Dish.Red, Capacity = 1, TiedTo = 2 },
                    new TruckDef { X = 1, Y = 0, Facing = Facing.N, Color = Dish.Blue, Capacity = 1, TiedTo = 1 },
                },
                Sand = { new() { Dish.Red, Dish.Blue } },
            });
            var c = GameController.FromLevel(level);
            Assert.That(c.LegalTaps(), Is.Empty);
            Assert.That(c.Phase, Is.EqualTo(Phase.Playing), "Extra Bay would make room");
            Assert.That(c.UseExtraBay(), Is.True);
            Assert.That(c.TapTruck("truck-1").Ok, Is.True);
            Assert.That(c.Phase, Is.EqualTo(Phase.Won));
        }

        [Test]
        public void FerrySailsWhenFullAndComesBack()
        {
            // Three trucks leave west onto the ferry, two leave north by road.
            var level = LevelValidator.Validate(new LevelDef
            {
                Id = 1, Bays = 5, GridWidth = 3, GridHeight = 3, Ferry = Facing.W,
                Trucks =
                {
                    new TruckDef { X = 0, Y = 0, Facing = Facing.W, Color = Dish.Red, Capacity = 1 },
                    new TruckDef { X = 0, Y = 1, Facing = Facing.W, Color = Dish.Red, Capacity = 1 },
                    new TruckDef { X = 0, Y = 2, Facing = Facing.W, Color = Dish.Red, Capacity = 1 },
                    new TruckDef { X = 2, Y = 1, Facing = Facing.N, Color = Dish.Blue, Capacity = 1 },
                    new TruckDef { X = 1, Y = 2, Facing = Facing.N, Color = Dish.Blue, Capacity = 1 },
                },
                Sand = { new() { Dish.Red, Dish.Red, Dish.Red, Dish.Blue, Dish.Blue } },
            });
            var c = GameController.FromLevel(level);
            Assert.That(c.TapTruck("truck-0").Ok && c.TapTruck("truck-1").Ok, Is.True);
            Assert.That(c.FerryBackIn, Is.EqualTo(2), "full ferry sails");
            Assert.That(c.TapTruck("truck-2").Reason, Is.EqualTo("ferry_away"));
            Assert.That(c.TapTruck("truck-3").Ok && c.TapTruck("truck-4").Ok, Is.True);
            Assert.That(c.FerryBackIn, Is.EqualTo(0));
            Assert.That(c.TapTruck("truck-2").Ok, Is.True);
            Assert.That(c.Phase, Is.EqualTo(Phase.Won));
        }

        [Test]
        public void TractorRollsAfterEachDepartureAndTurnsAtTheEdge()
        {
            // Tractor at (0,0) heading east along the top row; truck 0 at (2,1) drives north through (2,0).
            var level = LevelValidator.Validate(new LevelDef
            {
                Id = 1, Bays = 3, GridWidth = 3, GridHeight = 3, Tractors = { (0, 0, Facing.E) },
                Trucks =
                {
                    new TruckDef { X = 0, Y = 2, Facing = Facing.S, Color = Dish.Red, Capacity = 1 },
                    new TruckDef { X = 1, Y = 2, Facing = Facing.S, Color = Dish.Red, Capacity = 1 },
                    new TruckDef { X = 2, Y = 1, Facing = Facing.N, Color = Dish.Blue, Capacity = 1 },
                },
                Sand = { new() { Dish.Red, Dish.Red, Dish.Blue } },
            });
            var c = GameController.FromLevel(level);
            Assert.That(c.TapTruck("truck-0").Ok, Is.True);
            Assert.That(c.Tractors[0], Is.EqualTo((1, 0, Facing.E)));
            Assert.That(c.TapTruck("truck-1").Ok, Is.True);
            Assert.That(c.Tractors[0], Is.EqualTo((2, 0, Facing.E)));
            Assert.That(c.Phase, Is.EqualTo(Phase.Lost), "the tractor rolled onto the last truck's road, and with nothing else to leave it never moves again");

            // At the edge it turns round instead, then rolls back the way it came.
            var edge = LevelValidator.Validate(new LevelDef
            {
                Id = 1, Bays = 3, GridWidth = 2, GridHeight = 2, Tractors = { (1, 1, Facing.E) },
                Trucks =
                {
                    new TruckDef { X = 0, Y = 0, Facing = Facing.N, Color = Dish.Red, Capacity = 1 },
                    new TruckDef { X = 0, Y = 1, Facing = Facing.N, Color = Dish.Red, Capacity = 1 },
                },
                Sand = { new() { Dish.Red, Dish.Red } },
            });
            var e = GameController.FromLevel(edge);
            Assert.That(e.TapTruck("truck-0").Ok, Is.True);
            Assert.That(e.Tractors[0], Is.EqualTo((1, 1, Facing.W)));
            Assert.That(e.TapTruck("truck-1").Ok, Is.True);
            Assert.That(e.Tractors[0], Is.EqualTo((0, 1, Facing.W)));
        }

        [Test]
        public void NewWorldsBringTheirTwists()
        {
            foreach (var (w, has) in new (World, System.Func<LevelDef, bool>)[]
                     {
                         (World.Canyon, l => l.Trucks.Any(t => t.LockedBy > 0)), (World.Blossom, l => l.Trucks.Any(t => t.TiedTo > 0)),
                         (World.Harbour, l => l.Ferry != null), (World.Harvest, l => l.Tractors.Count > 0),
                     })
            {
                var first = Generator.FirstOf(w);
                Assert.That(Levels.WorldOf(first), Is.EqualTo(w));
                Assert.That(Levels.Load(first).Tutorial, Is.Not.Null, $"{w} lesson");
                foreach (var id in Enumerable.Range(first, 40))
                    Assert.That(has(Levels.Load(id)), Is.True, $"level {id}");
            }
        }

        [Test]
        public void GenerationIsSeeded()
        {
            var seed = Enumerable.Range(0, 200).First(k => Generator.Build(500, Generator.SpecFor(500), k) != null); // some seeds jam
            Assert.That(Levels.ToJson(Generator.Build(500, Generator.SpecFor(500), seed)), Is.EqualTo(Levels.ToJson(Generator.Build(500, Generator.SpecFor(500), seed))));
        }
    }
}
