using System.Collections.Generic;
using NUnit.Framework;
using SnackJam.Game;
using UnityEngine;

namespace SnackJam.Tests
{
    public class WalletTests
    {
        static readonly string[] Keys = { Wallet.CoinsKey, Wallet.KeyOf(Wallet.Item.Hint), Wallet.KeyOf(Wallet.Item.Tray) };
        readonly Dictionary<string, int?> saved = new();

        [SetUp]
        public void Clear()
        {
            foreach (var k in Keys) { saved[k] = PlayerPrefs.HasKey(k) ? PlayerPrefs.GetInt(k) : null; PlayerPrefs.DeleteKey(k); }
        }

        [TearDown]
        public void Restore()
        {
            foreach (var (k, v) in saved) { if (v is int n) PlayerPrefs.SetInt(k, n); else PlayerPrefs.DeleteKey(k); }
        }

        [Test]
        public void NewPlayerStartsWithStarterBoostersAndNoCoins()
        {
            Assert.That(Wallet.Coins, Is.EqualTo(0));
            Assert.That(Wallet.Owned(Wallet.Item.Hint), Is.EqualTo(3));
            Assert.That(Wallet.Owned(Wallet.Item.Tray), Is.EqualTo(1));
        }

        [Test]
        public void UsingABoosterTakesOneAndStopsAtZero()
        {
            Assert.That(Wallet.Use(Wallet.Item.Tray), Is.True);
            Assert.That(Wallet.Owned(Wallet.Item.Tray), Is.EqualTo(0));
            Assert.That(Wallet.Use(Wallet.Item.Tray), Is.False);
            Assert.That(Wallet.Owned(Wallet.Item.Tray), Is.EqualTo(0));
        }

        [Test]
        public void BuyingSpendsThePriceOnlyWhenAffordable()
        {
            Wallet.Earn(Wallet.Price(Wallet.Item.Hint) - 1);
            Assert.That(Wallet.Buy(Wallet.Item.Hint), Is.False);
            Assert.That(Wallet.Owned(Wallet.Item.Hint), Is.EqualTo(3));
            Wallet.Earn(1);
            Assert.That(Wallet.Buy(Wallet.Item.Hint), Is.True);
            Assert.That(Wallet.Coins, Is.EqualTo(0));
            Assert.That(Wallet.Owned(Wallet.Item.Hint), Is.EqualTo(4));
        }

        [Test]
        public void TheBundleGivesCoinsAndTrays()
        {
            Store.Grant(Store.Bundle);
            Assert.That(Wallet.Coins, Is.EqualTo(2000));
            Assert.That(Wallet.Owned(Wallet.Item.Tray), Is.EqualTo(1 + 3));
        }

        [Test]
        public void KeepsCoinsEarnedBeforeTheWalletExisted()
        {
            PlayerPrefs.SetInt("snackjam.tips", 343); // the key wins have always banked tips under
            Assert.That(Wallet.Coins, Is.EqualTo(343));
        }
    }
}
