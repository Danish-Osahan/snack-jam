using System;
using System.Linq;
using UnityEngine;

namespace SnackJam.Game
{
    /// <summary>
    /// Daily treats and mystery crates (Master Plan §8.4, canvas GDaily and GCrate). Both come from play only and are
    /// never sold. A missed day pauses the 7-day calendar and never resets it. Crates fill every 3 wins and are banked
    /// until opened. What a crate holds is drawn from a seed (crates opened so far), so it can't be rerolled by reopening.
    /// </summary>
    public static class Rewards
    {
        public enum Kind { Coins, Hint, Tray, Crate, Part }
        public readonly struct Prize
        {
            public readonly Kind Kind; public readonly int Amount; public readonly string Style;
            public Prize(Kind k, int n, string style = null) { Kind = k; Amount = n; Style = style; }
        }

        public static readonly Prize[] Calendar =
        {
            new(Kind.Coins, 50), new(Kind.Hint, 1), new(Kind.Coins, 100), new(Kind.Tray, 1),
            new(Kind.Coins, 150), new(Kind.Hint, 2), new(Kind.Crate, 1),
        };

        /// <summary>
        /// Garage styles (canvas 61, 63): the whole fleet wears one. A style adds kit around a truck and never changes its
        /// colour, which is how players match it to its dish. Each is bought with coins, or unlocked by `ads` rewarded ads or
        /// `parts` crate parts. Owning the whole Night Market set adds 10% to every win's coins.
        /// </summary>
        public static readonly (string id, string name, int price, int ads, int parts)[] Styles =
        {
            ("classic", "Classic", 0, 0, 0), ("neon", "Neon Night", 1200, 3, 0), ("retro", "Retro Diner", 1500, 0, 3), ("lantern", "Lanterns", 1800, 0, 0),
        };

        public const string DayKey = "snackjam.daily.day", LastKey = "snackjam.daily.last", CratesKey = "snackjam.crates", OpenedKey = "snackjam.crates.opened";
        public const string WornKey = "snackjam.style.on";
        public static string StyleKey(string id) => $"snackjam.style.{id}";
        public static string ProgressKey(string id) => $"snackjam.style.{id}.n";

        // ---------- Daily ----------

        /// <summary>0..6: the calendar day the next claim pays.</summary>
        public static int Day => PlayerPrefs.GetInt(DayKey);
        static string Stamp(DateTime d) => d.ToString("yyyyMMdd");
        public static bool CanClaim(DateTime today) => PlayerPrefs.GetString(LastKey) != Stamp(today);

        public static Prize? Claim(DateTime today)
        {
            if (!CanClaim(today)) return null;
            var p = Calendar[Day];
            Grant(p, "daily");
            PlayerPrefs.SetInt(DayKey, (Day + 1) % Calendar.Length);
            PlayerPrefs.SetString(LastKey, Stamp(today));
            PlayerPrefs.Save();
            return p;
        }

        // ---------- Free gift (Shop): a rewarded ad for coins, a few times a day ----------

        public const string GiftKey = "snackjam.gift", GiftDayKey = "snackjam.gift.day";
        public const int GiftsADay = 3, GiftCoins = 100;
        public static int GiftsLeft(DateTime today) => PlayerPrefs.GetString(GiftDayKey) == Stamp(today) ? GiftsADay - PlayerPrefs.GetInt(GiftKey) : GiftsADay;

        /// <summary>Call after the ad was watched to the reward.</summary>
        public static bool Gift(DateTime today)
        {
            var left = GiftsLeft(today);
            if (left == 0) return false;
            PlayerPrefs.SetString(GiftDayKey, Stamp(today));
            PlayerPrefs.SetInt(GiftKey, GiftsADay - left + 1);
            Wallet.Earn(GiftCoins);
            PlayerPrefs.Save();
            Analytics.Coins(true, GiftCoins, "ad", "gift");
            return true;
        }

        // ---------- Free boosters (Shop): a rewarded ad for a tray or hint, capped so ads don't replace coins ----------

        public const string FreeKey = "snackjam.freebooster", FreeDayKey = "snackjam.freebooster.day";
        public const int FreeBoostersADay = 3;
        public static int FreeLeft(DateTime today) => PlayerPrefs.GetString(FreeDayKey) == Stamp(today) ? FreeBoostersADay - PlayerPrefs.GetInt(FreeKey) : FreeBoostersADay;

        /// <summary>Call after the ad was watched to the reward.</summary>
        public static bool FreeBooster(DateTime today, Wallet.Item item)
        {
            var left = FreeLeft(today);
            if (left == 0) return false;
            PlayerPrefs.SetString(FreeDayKey, Stamp(today));
            PlayerPrefs.SetInt(FreeKey, FreeBoostersADay - left + 1);
            Wallet.Give(item);
            PlayerPrefs.Save();
            return true;
        }

        // ---------- Crates ----------

        public static int Crates => PlayerPrefs.GetInt(CratesKey);
        public static void AddCrate() => PlayerPrefs.SetInt(CratesKey, Crates + 1);

        public static Prize? OpenCrate()
        {
            if (Crates == 0) return null;
            var n = PlayerPrefs.GetInt(OpenedKey);
            var p = Draw(n);
            PlayerPrefs.SetInt(CratesKey, Crates - 1);
            PlayerPrefs.SetInt(OpenedKey, n + 1);
            Grant(p, "crate");
            PlayerPrefs.Save();
            return p;
        }

        /// <summary>Crate n's prize: coins 45%, hint 25%, tray 15%, a part of an unowned style 15% (coins if none is left).</summary>
        public static Prize Draw(int n)
        {
            var r = new System.Random(n * 7919 + 17);
            var roll = r.Next(100);
            var coins = new Prize(Kind.Coins, 100 + 50 * r.Next(4));
            if (roll < 45) return coins;
            if (roll < 70) return new Prize(Kind.Hint, 1);
            if (roll < 85) return new Prize(Kind.Tray, 1);
            var left = Styles.Where(d => d.parts > 0 && !Owns(d.id)).ToArray();
            return left.Length == 0 ? coins : new Prize(Kind.Part, 1, left[r.Next(left.Length)].id);
        }

        // ---------- Styles ----------

        static (string id, string name, int price, int ads, int parts) Of(string id) => Styles.First(d => d.id == id);
        public static bool Owns(string style) => style == "classic" || PlayerPrefs.GetInt(StyleKey(style)) == 1;
        public static int Progress(string style) => PlayerPrefs.GetInt(ProgressKey(style));

        /// <summary>The style the whole fleet wears.</summary>
        public static string Worn => PlayerPrefs.GetString(WornKey, "classic");

        public static bool Wear(string style)
        {
            if (!Owns(style)) return false;
            PlayerPrefs.SetString(WornKey, style);
            PlayerPrefs.Save();
            return true;
        }

        public static bool BuyStyle(string style)
        {
            var price = Of(style).price;
            if (price == 0 || Owns(style) || Wallet.Coins < price) return false;
            Wallet.Earn(-price);
            Unlock(style);
            Analytics.Coins(false, price, "style", style);
            return true;
        }

        /// <summary>One rewarded ad (or crate part) towards a style; true once that unlocks it.</summary>
        public static bool Step(string style)
        {
            var d = Of(style);
            var need = Math.Max(d.ads, d.parts);
            if (Owns(style) || need == 0) return false;
            var n = Progress(style) + 1;
            PlayerPrefs.SetInt(ProgressKey(style), n);
            if (n >= need) Unlock(style); else PlayerPrefs.Save();
            return n >= need;
        }

        static void Unlock(string style) { PlayerPrefs.SetInt(StyleKey(style), 1); PlayerPrefs.Save(); }

        /// <summary>A win's coins: +10% once the whole set is owned.</summary>
        public static int WinCoins(int tips) => Styles.All(d => Owns(d.id)) ? tips + tips / 10 : tips;

        public static void Grant(Prize p, string from)
        {
            switch (p.Kind)
            {
                case Kind.Coins: Wallet.Earn(p.Amount); Analytics.Coins(true, p.Amount, "reward", from); break;
                case Kind.Hint: Wallet.Give(Wallet.Item.Hint, p.Amount); break;
                case Kind.Tray: Wallet.Give(Wallet.Item.Tray, p.Amount); break;
                case Kind.Crate: PlayerPrefs.SetInt(CratesKey, Crates + p.Amount); break;
                case Kind.Part: Step(p.Style); break;
            }
        }
    }
}
