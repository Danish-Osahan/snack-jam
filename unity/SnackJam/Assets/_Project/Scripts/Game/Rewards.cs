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
        public enum Kind { Coins, Hint, Tray, Crate, Decal }
        public readonly struct Prize
        {
            public readonly Kind Kind; public readonly int Amount; public readonly string Decal;
            public Prize(Kind k, int n, string decal = null) { Kind = k; Amount = n; Decal = decal; }
        }

        public static readonly Prize[] Calendar =
        {
            new(Kind.Coins, 50), new(Kind.Hint, 1), new(Kind.Coins, 100), new(Kind.Tray, 1),
            new(Kind.Coins, 150), new(Kind.Hint, 2), new(Kind.Crate, 1),
        };

        /// <summary>Garage decals: name, icon, tint, coin price (0 = not for sale). Star and None come free.</summary>
        public static readonly (string name, string icon, string tint, int price)[] Decals =
        {
            ("None", "none", "grey", 0), ("Star", "star", "gold", 0), ("Stripes", "stripes", "pink", 200), ("Flame", "flame", "orange", 350),
            ("Snowflake", "snow", "blue", 250), ("Polka", "polka", "purple", 200), ("Heart", "heart", "pink", 300), ("Crown", "crown", "gold", 0),
        };

        public const string DayKey = "snackjam.daily.day", LastKey = "snackjam.daily.last", CratesKey = "snackjam.crates", OpenedKey = "snackjam.crates.opened";
        public static string DecalKey(string name) => $"snackjam.decal.{name.ToLowerInvariant()}";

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

        /// <summary>Crate n's prize: coins 45%, hint 25%, tray 15%, an unowned decal 15% (coins if all are owned).</summary>
        public static Prize Draw(int n)
        {
            var r = new System.Random(n * 7919 + 17);
            var roll = r.Next(100);
            var coins = new Prize(Kind.Coins, 100 + 50 * r.Next(4));
            if (roll < 45) return coins;
            if (roll < 70) return new Prize(Kind.Hint, 1);
            if (roll < 85) return new Prize(Kind.Tray, 1);
            var left = Decals.Where(d => d.price > 0 && !Owns(d.name)).ToArray();
            return left.Length == 0 ? coins : new Prize(Kind.Decal, 1, left[r.Next(left.Length)].name);
        }

        // ---------- Decals ----------

        public static bool Owns(string decal) => decal is "None" or "Star" || PlayerPrefs.GetInt(DecalKey(decal)) == 1;
        public static string OnKey(string truck) => $"snackjam.decal.on.{truck}";

        /// <summary>The decal a truck colour wears; each colour wears its own.</summary>
        public static string On(string truck) => PlayerPrefs.GetString(OnKey(truck), "None");

        public static bool Put(string truck, string decal)
        {
            if (!Owns(decal)) return false;
            PlayerPrefs.SetString(OnKey(truck), decal);
            PlayerPrefs.Save();
            return true;
        }

        public static bool BuyDecal(string decal)
        {
            var price = Decals.FirstOrDefault(d => d.name == decal).price;
            if (price == 0 || Owns(decal) || Wallet.Coins < price) return false;
            Wallet.Earn(-price);
            PlayerPrefs.SetInt(DecalKey(decal), 1);
            PlayerPrefs.Save();
            Analytics.Coins(false, price, "decal", decal.ToLowerInvariant());
            return true;
        }

        static void Grant(Prize p, string from)
        {
            switch (p.Kind)
            {
                case Kind.Coins: Wallet.Earn(p.Amount); Analytics.Coins(true, p.Amount, "reward", from); break;
                case Kind.Hint: Wallet.Give(Wallet.Item.Hint, p.Amount); break;
                case Kind.Tray: Wallet.Give(Wallet.Item.Tray, p.Amount); break;
                case Kind.Crate: PlayerPrefs.SetInt(CratesKey, Crates + p.Amount); break;
                case Kind.Decal: PlayerPrefs.SetInt(DecalKey(p.Decal), 1); break;
            }
        }
    }
}
