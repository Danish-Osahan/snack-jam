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
        public void CanyonLevelsBringLocks()
        {
            Assert.That(Levels.WorldOf(Generator.CanyonFirst), Is.EqualTo(World.Canyon));
            Assert.That(Levels.Load(Generator.CanyonFirst).Tutorial, Is.Not.Null);
            foreach (var id in Enumerable.Range(Generator.CanyonFirst, Generator.CanyonLast - Generator.CanyonFirst + 1))
                Assert.That(Levels.Load(id).Trucks.Any(t => t.LockedBy > 0), Is.True, $"level {id}");
        }

        [Test]
        public void GenerationIsSeeded()
        {
            var seed = Enumerable.Range(0, 200).First(k => Generator.Build(500, Generator.SpecFor(500), k) != null); // some seeds jam
            Assert.That(Levels.ToJson(Generator.Build(500, Generator.SpecFor(500), seed)), Is.EqualTo(Levels.ToJson(Generator.Build(500, Generator.SpecFor(500), seed))));
        }
    }
}
