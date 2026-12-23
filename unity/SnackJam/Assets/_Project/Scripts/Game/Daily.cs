using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SnackJam.Rules;
using UnityEngine;

namespace SnackJam.Game
{
    /// <summary>
    /// SJ-10 (canvas 73). Puzzle of the day with a day streak, and a win streak on normal levels. Nothing here is sold:
    /// a missed day resets the streak (the best is kept), and no purchase protects it.
    /// </summary>
    public static class Daily
    {
        public const string LastKey = "snackjam.puzzle.last", StreakKey = "snackjam.puzzle.streak", BestKey = "snackjam.puzzle.best"; // not snackjam.daily.*: the treats use those
        public const string WinsKey = "snackjam.winstreak";
        public const int Coins = 60;

        /// <summary>Day streak milestones and their prizes.</summary>
        public static readonly (int days, Rewards.Prize prize)[] Milestones =
        {
            (3, new Rewards.Prize(Rewards.Kind.Coins, 100)), (7, new Rewards.Prize(Rewards.Kind.Crate, 1)),
            (14, new Rewards.Prize(Rewards.Kind.Coins, 300)), (30, new Rewards.Prize(Rewards.Kind.Crate, 2)),
        };

        static string Stamp(DateTime d) => d.ToString("yyyyMMdd");
        public static bool SolvedToday(DateTime today) => PlayerPrefs.GetString(LastKey) == Stamp(today);

        /// <summary>Days in a row, still alive today if the last solve was today or yesterday.</summary>
        public static int Streak(DateTime today)
        {
            var last = PlayerPrefs.GetString(LastKey);
            return last == Stamp(today) || last == Stamp(today.AddDays(-1)) ? PlayerPrefs.GetInt(StreakKey) : 0;
        }

        public static int Best => PlayerPrefs.GetInt(BestKey);

        /// <summary>Today's puzzle solved: coins, streak up, any milestone prize. Nothing the second time today.</summary>
        public static (int coins, Rewards.Prize? milestone) Win(DateTime today)
        {
            if (SolvedToday(today)) return (0, null);
            var streak = Streak(today) + 1;
            PlayerPrefs.SetString(LastKey, Stamp(today));
            PlayerPrefs.SetInt(StreakKey, streak);
            PlayerPrefs.SetInt(BestKey, Math.Max(Best, streak));
            Wallet.Earn(Coins);
            Rewards.Prize? got = null;
            foreach (var (days, prize) in Milestones)
                if (streak == days) { got = prize; Rewards.Grant(prize, "streak"); }
            PlayerPrefs.Save();
            return (Coins, got);
        }

        static readonly Dictionary<string, Task<LevelDef>> builds = new();

        /// <summary>
        /// Today's level, or null while it is still being built. The first call starts the build on a worker thread
        /// (a phone takes several seconds); later calls pick up the result. Rebuilt when the day or the finished worlds change.
        /// </summary>
        public static LevelDef Ready(DateTime today, Func<World, bool> done)
        {
            var worlds = (World[])Enum.GetValues(typeof(World));
            var flags = Array.ConvertAll(worlds, w => done(w)); // read on this thread: done may touch Unity
            var key = Stamp(today) + string.Concat(Array.ConvertAll(flags, f => f ? "1" : "0"));
            if (!builds.TryGetValue(key, out var b) || b.IsFaulted) // one build per day and set of finished worlds; a failed one tries again
                builds[key] = b = Task.Run(() => Generator.DailyLevel(today, w => flags[Array.IndexOf(worlds, w)]));
            if (b.IsFaulted) Debug.LogException(b.Exception);
            return b.IsCompletedSuccessfully ? b.Result : null;
        }

        // ---------- Win streak on normal levels: 3 in a row gives a Hint, 5 an Extra bay, then it starts again ----------

        public static int Wins => PlayerPrefs.GetInt(WinsKey);

        /// <summary>A normal level won: the streak grows; returns the booster it just earned, if any.</summary>
        public static Wallet.Item? LevelWon()
        {
            var n = Wins + 1;
            Wallet.Item? got = n == 3 ? Wallet.Item.Hint : n == 5 ? Wallet.Item.Tray : null;
            if (got is Wallet.Item i) Wallet.Give(i);
            PlayerPrefs.SetInt(WinsKey, n >= 5 ? 0 : n);
            return got;
        }

        public static void LevelLost() => PlayerPrefs.SetInt(WinsKey, 0);
    }
}
