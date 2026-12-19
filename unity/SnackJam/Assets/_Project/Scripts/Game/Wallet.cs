using UnityEngine;

namespace SnackJam.Game
{
    /// <summary>
    /// Coins and owned boosters, kept on the device. Coins are the tips banked from wins; boosters are bought with
    /// coins in the Shop or in a level, and a new player starts with a few. Undo is always free, so it is not here.
    /// </summary>
    public static class Wallet
    {
        public enum Item { Hint, Tray }

        public const string CoinsKey = "snackjam.tips"; // wins banked tips here before there was a wallet
        public static string KeyOf(Item i) => i == Item.Hint ? "snackjam.inv.hint" : "snackjam.inv.tray";
        static int Starter(Item i) => i == Item.Hint ? 3 : 1;
        public static int Price(Item i) => i == Item.Hint ? 150 : 300;

        public static int Coins => PlayerPrefs.GetInt(CoinsKey);
        public static int Owned(Item i) => PlayerPrefs.GetInt(KeyOf(i), Starter(i));

        public static void Earn(int n) => PlayerPrefs.SetInt(CoinsKey, Coins + n);
        public static void Give(Item i, int n = 1) => PlayerPrefs.SetInt(KeyOf(i), Owned(i) + n);

        public static bool Use(Item i)
        {
            if (Owned(i) == 0) return false;
            PlayerPrefs.SetInt(KeyOf(i), Owned(i) - 1);
            return true;
        }

        public static bool Buy(Item i)
        {
            if (Coins < Price(i)) return false;
            PlayerPrefs.SetInt(CoinsKey, Coins - Price(i));
            PlayerPrefs.SetInt(KeyOf(i), Owned(i) + 1);
            PlayerPrefs.Save();
            Analytics.Coins(false, Price(i), "booster", i.ToString().ToLowerInvariant());
            return true;
        }
    }
}
