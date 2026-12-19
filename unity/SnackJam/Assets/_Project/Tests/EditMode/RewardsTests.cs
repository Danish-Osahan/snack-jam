using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SnackJam.Game;
using UnityEngine;

namespace SnackJam.Tests
{
    public class RewardsTests
    {
        static readonly string[] Keys = new[]
        {
            Rewards.DayKey, Rewards.LastKey, Rewards.CratesKey, Rewards.OpenedKey,
            Wallet.CoinsKey, Wallet.KeyOf(Wallet.Item.Hint), Wallet.KeyOf(Wallet.Item.Tray),
        }.Concat(Rewards.Decals.Select(d => Rewards.DecalKey(d.name))).Append(Rewards.OnKey("red")).ToArray();
        readonly Dictionary<string, (bool has, int i, string s)> saved = new();
        static readonly DateTime Mon = new(2026, 12, 14);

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
                if (k == Rewards.LastKey || k == Rewards.OnKey("red")) PlayerPrefs.SetString(k, v.s); else PlayerPrefs.SetInt(k, v.i);
            }
        }

        [Test]
        public void OneClaimADay()
        {
            Assert.That(Rewards.Claim(Mon)?.Amount, Is.EqualTo(50));
            Assert.That(Wallet.Coins, Is.EqualTo(50));
            Assert.That(Rewards.CanClaim(Mon), Is.False);
            Assert.That(Rewards.Claim(Mon), Is.Null);
            Assert.That(Rewards.CanClaim(Mon.AddDays(1)), Is.True);
        }

        [Test]
        public void AMissedDayPausesTheCalendarAndNeverResetsIt()
        {
            Rewards.Claim(Mon);
            Rewards.Claim(Mon.AddDays(1));
            Assert.That(Rewards.Claim(Mon.AddDays(9))?.Amount, Is.EqualTo(100)); // day 3, a week late
            Assert.That(Rewards.Day, Is.EqualTo(3));
        }

        [Test]
        public void DaySevenGivesACrateAndTheWeekStartsOver()
        {
            for (var d = 0; d < 7; d++) Rewards.Claim(Mon.AddDays(d));
            Assert.That(Rewards.Crates, Is.EqualTo(1));
            Assert.That(Wallet.Owned(Wallet.Item.Hint), Is.EqualTo(3 + 1 + 2));
            Assert.That(Wallet.Owned(Wallet.Item.Tray), Is.EqualTo(1 + 1));
            Assert.That(Rewards.Day, Is.EqualTo(0));
        }

        [Test]
        public void ACrateOpensOnceAndItsPrizeIsFixed()
        {
            Assert.That(Rewards.OpenCrate(), Is.Null);
            Rewards.AddCrate();
            var expect = Rewards.Draw(0);
            var got = Rewards.OpenCrate();
            Assert.That(got?.Kind, Is.EqualTo(expect.Kind));
            Assert.That(got?.Amount, Is.EqualTo(expect.Amount));
            Assert.That(Rewards.Crates, Is.EqualTo(0));
            Assert.That(Rewards.OpenCrate(), Is.Null);
        }

        [Test]
        public void CratesHoldEveryKindAndNeverADecalYouOwn()
        {
            var kinds = Enumerable.Range(0, 200).Select(Rewards.Draw).ToList();
            foreach (var k in new[] { Rewards.Kind.Coins, Rewards.Kind.Hint, Rewards.Kind.Tray, Rewards.Kind.Decal })
                Assert.That(kinds.Any(p => p.Kind == k), $"no {k} in 200 crates");
            foreach (var d in Rewards.Decals) PlayerPrefs.SetInt(Rewards.DecalKey(d.name), 1);
            Assert.That(Enumerable.Range(0, 200).Select(Rewards.Draw).Any(p => p.Kind == Rewards.Kind.Decal), Is.False);
        }

        [Test]
        public void ADecalIsBoughtOnceWithCoinsThenWornByOneTruck()
        {
            Wallet.Earn(250);
            Assert.That(Rewards.Put("red", "Stripes"), Is.False); // not owned yet
            Assert.That(Rewards.BuyDecal("Stripes"), Is.True);
            Assert.That(Wallet.Coins, Is.EqualTo(50));
            Assert.That(Rewards.BuyDecal("Stripes"), Is.False); // owned
            Assert.That(Rewards.BuyDecal("Flame"), Is.False); // 350, can't afford
            Assert.That(Rewards.BuyDecal("Crown"), Is.False); // a prize, never sold
            Assert.That(Rewards.Put("red", "Stripes"), Is.True);
            Assert.That(Rewards.On("red"), Is.EqualTo("Stripes"));
            Assert.That(Rewards.On("green"), Is.EqualTo("None"));
        }
    }
}
