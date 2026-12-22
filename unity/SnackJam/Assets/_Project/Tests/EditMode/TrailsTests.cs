using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SnackJam.Game;
using UnityEngine;

namespace SnackJam.Tests
{
    public class TrailsTests
    {
        static readonly string[] Keys = Trails.All.SelectMany(t => new[] { Trails.OwnKey(t.id), Trails.ProgressKey(t.id), Trails.GoldKey(t.id) })
            .Append(Trails.WornKey).Append(Wallet.CoinsKey).Append(Trails.BestKey(999)).ToArray();
        readonly Dictionary<string, (bool has, int i, string s)> saved = new();

        [SetUp]
        public void Clear()
        {
            foreach (var k in Keys) { saved[k] = (PlayerPrefs.HasKey(k), PlayerPrefs.GetInt(k), PlayerPrefs.GetString(k)); PlayerPrefs.DeleteKey(k); }
        }

        [TearDown]
        public void Restore()
        {
            foreach (var (k, v) in saved)
            {
                PlayerPrefs.DeleteKey(k);
                if (!v.has) continue;
                if (k == Trails.WornKey) PlayerPrefs.SetString(k, v.s); else PlayerPrefs.SetInt(k, v.i);
            }
        }

        [Test]
        public void WorldTrailsComeFromFinishedWorldsOnly()
        {
            Assert.That(Trails.Earned.Keys.All(id => Trails.All.Any(t => t.id == id && t.price == 0 && t.ads == 0)), "world trails are never sold");
            Assert.That(Trails.Owns("petals"), Is.False);
            Assert.That(Trails.Buy("petals"), Is.False);
            var got = Trails.EarnWorlds(w => w == SnackJam.Rules.World.Beach || w == SnackJam.Rules.World.Blossom);
            Assert.That(got, Is.EquivalentTo(new[] { "shells", "petals" }));
            Assert.That(Trails.Owns("petals") && !Trails.Owns("leaves"));
            Assert.That(Trails.Worn, Is.EqualTo("puffs"), "earning does not swap the worn trail");
            Assert.That(Trails.EarnWorlds(_ => true), Has.No.Member("petals"), "each is earned once");
        }

        [Test]
        public void PuffsAreFreeAndOnByDefault()
        {
            Assert.That(Trails.Worn, Is.EqualTo("puffs"));
            Assert.That(Trails.Owns("puffs"));
            Assert.That(Trails.Owns("sprinkles"), Is.False);
            Assert.That(Trails.Wear("sprinkles"), Is.False);
        }

        [Test]
        public void FiveAdsUnlockAndWearIt()
        {
            for (var i = 0; i < 4; i++) Assert.That(Trails.Step("sprinkles"), Is.False);
            Assert.That(Trails.Step("sprinkles"), Is.True);
            Assert.That(Trails.Owns("sprinkles") && Trails.Worn == "sprinkles");
            Assert.That(Trails.Step("sprinkles"), Is.False); // owned: no more steps
        }

        [Test]
        public void BuyingNeedsTheCoins()
        {
            Wallet.Earn(1000);
            Assert.That(Trails.Buy("popcorn"), Is.False);
            Wallet.Earn(600);
            Assert.That(Trails.Buy("popcorn"), Is.True);
            Assert.That(Wallet.Coins, Is.EqualTo(100));
            Assert.That(Trails.Worn, Is.EqualTo("popcorn"));
        }

        [Test]
        public void ChainMultipliesFromSilver()
        {
            int[] t = { 3, 5, 7 };
            Assert.That(Trails.Mult(4, t, "puffs"), Is.EqualTo(1f));
            Assert.That(Trails.Mult(5, t, "puffs"), Is.EqualTo(1.5f));
            Assert.That(Trails.Mult(7, t, "puffs"), Is.EqualTo(2f));
            Assert.That(Trails.Mult(9, t, "stars"), Is.EqualTo(3f));
            Assert.That(Trails.Mult(2, new[] { 1, 1, 2 }, "puffs"), Is.EqualTo(1f)); // never under 3
        }

        [Test]
        public void TargetsFollowTheLevelsBestChain()
        {
            Assert.That(Trails.Targets(-1, 12), Is.EqualTo(new[] { 3, 5, 7 })); // no table line: the truck count, capped at 7
            Assert.That(Trails.Targets(-1, 5), Is.EqualTo(new[] { 2, 4, 5 }));
            Assert.That(Trails.Targets(-1, 2), Is.EqualTo(new[] { 1, 1, 2 }));
            Assert.That(Trails.Targets(-1, 1), Is.EqualTo(new[] { 1, 1, 1 }));
            foreach (var id in Levels.All()) // every level's targets climb and never ask for more than its best
            {
                var t = Trails.Targets(id, Levels.Load(id).Trucks.Count);
                Assert.That(t[0] <= t[1] && t[1] <= t[2] && t[2] <= 7, $"level {id}: {string.Join(",", t)}");
                if (Trails.SolverBest(id) > 0) Assert.That(t[2], Is.LessThanOrEqualTo(Trails.SolverBest(id)), $"level {id}");
            }
        }

        [Test]
        public void GoldOnceAndBestKeepsTheMax()
        {
            Assert.That(Trails.EarnGold("puffs"), Is.True);
            Assert.That(Trails.EarnGold("puffs"), Is.False);
            Trails.SetBest(999, 5);
            Trails.SetBest(999, 3);
            Assert.That(Trails.Best(999), Is.EqualTo(5));
        }
    }
}
