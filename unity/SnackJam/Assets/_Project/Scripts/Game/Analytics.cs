using System.Collections.Generic;
using GameAnalyticsSDK;
using UnityEngine;

namespace SnackJam.Game
{
    /// <summary>
    /// What testers do, sent to GameAnalytics: the level funnel (start, win, fail, quit), boosters, coins in and out,
    /// purchases, and every error the game logs (the SDK's SubmitErrors). Keys live in Resources/GameAnalytics/Settings
    /// (docs/analytics/README.md). Silent in the editor, in tests and until keys are set, so nothing else depends on it.
    /// </summary>
    public static class Analytics
    {
        static bool on;
        static string open; // the level being played and not yet won, lost or left: ("night", "level_006")
        static string world;

        public static void Start()
        {
            if (on || Application.isEditor) return;
            var settings = Resources.Load<GameAnalyticsSDK.Setup.Settings>("GameAnalytics/Settings");
            var i = settings == null ? -1 : settings.Platforms.IndexOf(Application.platform);
            if (i < 0 || string.IsNullOrEmpty(settings.GetGameKey(i))) return;
            settings.ResourceCurrencies = new List<string> { "coins" }; // read by Initialize
            settings.ResourceItemTypes = new List<string> { "win", "pack", "booster", "reward", "decal", "ad" };
            Object.DontDestroyOnLoad(new GameObject("GameAnalytics").AddComponent<GameAnalytics>());
            GameAnalytics.Initialize();
            on = true;
        }

        static string Id(int level) => $"level_{level:000}";

        public static void LevelStart(int level, string worldKey)
        {
            Leave();
            open = Id(level);
            world = worldKey;
            if (on) GameAnalytics.NewProgressionEvent(GAProgressionStatus.Start, world, open);
        }

        public static void LevelWin(int level, int tips)
        {
            if (on) GameAnalytics.NewProgressionEvent(GAProgressionStatus.Complete, world, Id(level), tips);
            open = null;
        }

        /// <summary>Stuck. Undo can bring the level back, so it stays open: a later win still counts.</summary>
        public static void LevelFail(int level, int trucksLeft)
        {
            if (on) GameAnalytics.NewProgressionEvent(GAProgressionStatus.Fail, world, Id(level), trucksLeft);
        }

        /// <summary>The player walked away from an unfinished level (home, or another level).</summary>
        public static void Leave()
        {
            if (open != null && on) GameAnalytics.NewDesignEvent($"level:quit:{open}");
            open = null;
        }

        public static void Booster(string name)
        {
            if (on) GameAnalytics.NewDesignEvent($"booster:{name}:{open ?? "menu"}");
        }

        public static void Coins(bool earned, int amount, string type, string item)
        {
            if (on && amount > 0) GameAnalytics.NewResourceEvent(earned ? GAResourceFlowType.Source : GAResourceFlowType.Sink, "coins", amount, type, item);
        }

        /// <summary>A real-money purchase; price in the store's local currency.</summary>
        /// <summary>An ad shown: "ad:rewarded:double_coins:watched", "ad:interstitial:after_win:shown".</summary>
        public static void Ad(string kind, string placement, bool watched)
        {
            if (on) GameAnalytics.NewDesignEvent($"ad:{kind}:{placement}:{(kind == "rewarded" ? watched ? "watched" : "skipped" : "shown")}");
        }

        public static void Purchase(string productId, decimal price, string currency)
        {
            if (on && !string.IsNullOrEmpty(currency)) GameAnalytics.NewBusinessEvent(currency, (int)(price * 100), "pack", productId, "shop");
        }
    }
}
