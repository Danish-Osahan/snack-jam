using System;
using System.Collections.Generic;
using System.Diagnostics;
using NUnit.Framework;
using SnackJam.Game;
using SnackJam.Rules;
using UnityEngine;

namespace SnackJam.Tests
{
    public class DailyTests
    {
        static readonly string[] Keys =
        {
            Daily.LastKey, Daily.StreakKey, Daily.BestKey, Daily.WinsKey, Wallet.CoinsKey,
            Wallet.KeyOf(Wallet.Item.Hint), Wallet.KeyOf(Wallet.Item.Tray), Rewards.CratesKey,
            Stats.FestPaid, Rewards.LastKey, Rewards.DayKey, "snackjam.week", "snackjam.weekdishes", Stats.Dishes,
        };
        readonly Dictionary<string, (bool has, int i, string s)> saved = new();
        static readonly DateTime D1 = new(2027, 3, 1);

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
                if (k == Daily.LastKey || k == Rewards.LastKey) PlayerPrefs.SetString(k, v.s); else PlayerPrefs.SetInt(k, v.i);
            }
        }

        [Test]
        public void StreakGrowsDayByDayAndResetsAfterAMissedDayKeepingTheBest()
        {
            Assert.That(Daily.Win(D1).coins, Is.EqualTo(Daily.Coins));
            Assert.That(Daily.Win(D1).coins, Is.Zero, "once a day");
            Daily.Win(D1.AddDays(1));
            Assert.That(Daily.Streak(D1.AddDays(1)), Is.EqualTo(2));
            Assert.That(Daily.Streak(D1.AddDays(2)), Is.EqualTo(2), "still alive the next day, before playing");
            Assert.That(Daily.Streak(D1.AddDays(3)), Is.Zero, "a missed day ends it");
            Daily.Win(D1.AddDays(3));
            Assert.That(Daily.Streak(D1.AddDays(3)), Is.EqualTo(1));
            Assert.That(Daily.Best, Is.EqualTo(2));
        }

        [Test]
        public void ClaimingTodaysTreatDoesNotSolveThePuzzle()
        {
            Rewards.Claim(D1);
            Assert.That(Daily.SolvedToday(D1), Is.False);
        }

        [Test]
        public void ThirdDayPaysTheFirstMilestone()
        {
            Daily.Win(D1);
            Daily.Win(D1.AddDays(1));
            var (coins, milestone) = Daily.Win(D1.AddDays(2));
            Assert.That(milestone?.Kind, Is.EqualTo(Rewards.Kind.Coins));
            Assert.That(Wallet.Coins, Is.EqualTo(3 * Daily.Coins + 100));
        }

        [Test]
        public void WinStreakGivesHintAtThreeTrayAtFiveAndALossResets()
        {
            int hints = Wallet.Owned(Wallet.Item.Hint), trays = Wallet.Owned(Wallet.Item.Tray);
            Assert.That(Daily.LevelWon(), Is.Null);
            Assert.That(Daily.LevelWon(), Is.Null);
            Assert.That(Daily.LevelWon(), Is.EqualTo(Wallet.Item.Hint));
            Assert.That(Wallet.Owned(Wallet.Item.Hint), Is.EqualTo(hints + 1));
            Daily.LevelWon();
            Assert.That(Daily.LevelWon(), Is.EqualTo(Wallet.Item.Tray));
            Assert.That(Wallet.Owned(Wallet.Item.Tray), Is.EqualTo(trays + 1));
            Assert.That(Daily.Wins, Is.Zero, "starts again after five");
            Daily.LevelWon();
            Daily.LevelLost();
            Assert.That(Daily.Wins, Is.Zero);
        }

        [Test]
        public void FestivalStopsPayOnceAWeek()
        {
            Stats.Add(Stats.Dishes, 30);
            Assert.That(Stats.PayFestival()?.at, Is.EqualTo(25));
            Assert.That(Wallet.Coins, Is.EqualTo(50));
            Assert.That(Stats.PayFestival(), Is.Null, "paid once");
            Stats.Add(Stats.Dishes, 50); // 80: the 50 coins and the crate together
            Assert.That(Stats.PayFestival()?.at, Is.EqualTo(75));
            Assert.That(Wallet.Coins, Is.EqualTo(150));
            Assert.That(Rewards.Crates, Is.EqualTo(1));
        }

        static string Sig(LevelDef l) => string.Join(";", l.Trucks.ConvertAll(t => $"{t.X},{t.Y},{t.Facing},{t.Color},{t.Length}"));

        [Test]
        public void DailyLevelIsTheSameForEveryoneSolvableQuickAndOnlyTaughtTwists()
        {
            var day = new DateTime(2027, 3, 6); // day 429: Blossom's turn (ribbons)
            var watch = Stopwatch.StartNew();
            var a = Generator.DailyLevel(day, _ => true);
            var ms = watch.ElapsedMilliseconds;
            var b = Generator.DailyLevel(day, _ => true);
            Assert.That(Sig(a), Is.EqualTo(Sig(b)), "built from the date alone");
            Assert.That(Generator.RandomWinRate(a, 60, 1), Is.GreaterThan(0), "solvable");
            Assert.That(ms, Is.LessThan(4000), $"built in {ms} ms");
            var fresh = Generator.DailyLevel(day, w => w == World.Night);
            Assert.That(fresh.World, Is.EqualTo(World.Night), "an unfinished world's twist is never used");
            UnityEngine.Debug.Log($"daily {day:d}: {a.World}, {a.Trucks.Count} trucks, built in {ms} ms");
            for (var i = 1; i <= 8; i++) // every world's turn: solvable and quick
            {
                watch.Restart();
                var l = Generator.DailyLevel(day.AddDays(i), _ => true);
                Assert.That(watch.ElapsedMilliseconds, Is.LessThan(4000), $"{l.World} built in {watch.ElapsedMilliseconds} ms");
                var rate = Generator.RandomWinRate(l, 200, 2);
                Assert.That(rate, Is.GreaterThan(0), $"{l.World} solvable");
                UnityEngine.Debug.Log($"daily {l.World}: {l.Trucks.Count} trucks, rate {rate:0.00}, {watch.ElapsedMilliseconds} ms");
            }
        }
    }
}
