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
            Rewards.DayKey, Rewards.LastKey, Rewards.GiftKey, Rewards.GiftDayKey, Rewards.FreeKey, Rewards.FreeDayKey, Rewards.CratesKey, Rewards.OpenedKey,
            Wallet.CoinsKey, Wallet.KeyOf(Wallet.Item.Hint), Wallet.KeyOf(Wallet.Item.Tray),
        }.Concat(Rewards.Styles.SelectMany(d => new[] { Rewards.StyleKey(d.id), Rewards.ProgressKey(d.id) })).Append(Rewards.WornKey).ToArray();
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
                if (k == Rewards.LastKey || k == Rewards.GiftDayKey || k == Rewards.WornKey) PlayerPrefs.SetString(k, v.s); else PlayerPrefs.SetInt(k, v.i);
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
        public void CratesHoldEveryKindAndNeverAPartOfAnOwnedStyle()
        {
            var kinds = Enumerable.Range(0, 200).Select(Rewards.Draw).ToList();
            foreach (var k in new[] { Rewards.Kind.Coins, Rewards.Kind.Hint, Rewards.Kind.Tray, Rewards.Kind.Part })
                Assert.That(kinds.Any(p => p.Kind == k), $"no {k} in 200 crates");
            foreach (var d in Rewards.Styles) PlayerPrefs.SetInt(Rewards.StyleKey(d.id), 1);
            Assert.That(Enumerable.Range(0, 200).Select(Rewards.Draw).Any(p => p.Kind == Rewards.Kind.Part), Is.False);
        }

        [Test]
        public void AStyleIsBoughtOrEarnedOnceThenTheWholeFleetWearsIt()
        {
            Assert.That(Rewards.Worn, Is.EqualTo("classic"));
            Assert.That(Rewards.Wear("neon"), Is.False); // not owned yet
            Wallet.Earn(1300);
            Assert.That(Rewards.BuyStyle("lantern"), Is.False); // 1,800, can't afford
            Assert.That(Rewards.BuyStyle("neon"), Is.True);
            Assert.That(Wallet.Coins, Is.EqualTo(100));
            Assert.That(Rewards.BuyStyle("neon"), Is.False); // owned
            Assert.That(Rewards.Wear("neon"), Is.True);
            Assert.That(Rewards.Worn, Is.EqualTo("neon"));
            // Retro: three crate parts
            Assert.That(Rewards.Step("retro"), Is.False);
            Assert.That(Rewards.Step("retro"), Is.False);
            Assert.That(Rewards.Step("retro"), Is.True);
            Assert.That(Rewards.Owns("retro"), Is.True);
            Assert.That(Rewards.Step("lantern"), Is.False); // coins only
        }

        [Test]
        public void ThreeFreeGiftsADay()
        {
            for (var i = 0; i < 3; i++) Assert.That(Rewards.Gift(Mon), Is.True);
            Assert.That(Rewards.Gift(Mon), Is.False);
            Assert.That(Wallet.Coins, Is.EqualTo(300));
            Assert.That(Rewards.GiftsLeft(Mon.AddDays(1)), Is.EqualTo(3));
        }

        [Test]
        public void ThreeFreeShopBoostersADay()
        {
            var (hints, trays) = (Wallet.Owned(Wallet.Item.Hint), Wallet.Owned(Wallet.Item.Tray));
            for (var i = 0; i < 3; i++) Assert.That(Rewards.FreeBooster(Mon, Wallet.Item.Hint), Is.True);
            Assert.That(Rewards.FreeBooster(Mon, Wallet.Item.Tray), Is.False);
            Assert.That((Wallet.Owned(Wallet.Item.Hint) - hints, Wallet.Owned(Wallet.Item.Tray) - trays), Is.EqualTo((3, 0)));
            Assert.That(Rewards.FreeLeft(Mon.AddDays(1)), Is.EqualTo(3));
        }

        [Test]
        public void TheWholeSetAddsTenPercentToWins()
        {
            Assert.That(Rewards.WinCoins(100), Is.EqualTo(100));
            foreach (var d in Rewards.Styles) PlayerPrefs.SetInt(Rewards.StyleKey(d.id), 1);
            Assert.That(Rewards.WinCoins(100), Is.EqualTo(110));
        }
    }
}
