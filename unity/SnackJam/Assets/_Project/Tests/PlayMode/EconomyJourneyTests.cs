using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SnackJam.Game;
using SnackJam.Rules;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SnackJam.Tests
{
    /// <summary>
    /// QA of the economy through the real screens: buttons are found by their text and clicked, as a player would.
    /// Shop booster, Garage style, a won level filling a crate, a "restart" (scene reload), opening the crate from Home,
    /// and the daily treat. Starts from an empty save and wipes it after.
    /// </summary>
    public class EconomyJourneyTests
    {
        static SnackJamGame game;

        static VisualElement Root => game.Hud.Doc.rootVisualElement;

        /// <summary>Clicks the visible button holding a label with this text (inside an element with `within` class, if given).</summary>
        static void Click(string text, string within = null)
        {
            var label = Root.Query<Label>().ToList().FirstOrDefault(l => l.text == text && Shown(l) && (within == null || Has(l, within)));
            Assert.IsNotNull(label, $"no visible button '{text}'");
            var b = (VisualElement)label;
            while (b != null && !b.ClassListContains("btn")) b = b.parent;
            Assert.IsNotNull(b, $"'{text}' is not on a button");
            using var e = ClickEvent.GetPooled();
            e.target = b;
            b.SendEvent(e);
        }

        static bool Shown(VisualElement v)
        {
            for (; v != null; v = v.parent) if (v.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }

        static bool Has(VisualElement v, string cls)
        {
            for (; v != null; v = v.parent) if (v.ClassListContains(cls)) return true;
            return false;
        }

        static IEnumerator Boot(int best)
        {
            PlayerPrefs.SetInt("snackjam.best", best);
            SceneManager.LoadScene("Main");
            yield return null;
            game = UnityEngine.Object.FindFirstObjectByType<SnackJamGame>();
            yield return new WaitForSeconds(2.2f);
        }

        [UnityTest]
        public IEnumerator ShopGarageWinCrateDaily()
        {
            AudioListener.volume = 0;
            PlayerPrefs.DeleteAll();
            PlayerPrefs.SetInt(Wallet.CoinsKey, 2000);
            PlayerPrefs.SetInt("snackjam.wins", 2); // one win from a crate
            yield return Boot(21);
            Assert.IsTrue(game.Hud.Menus.Open, "a returning player lands on Home");

            // Shop: buy a hint for 150.
            game.Hud.Menus.ShowTab("Shop");
            yield return new WaitForSeconds(0.3f);
            var hints = Wallet.Owned(Wallet.Item.Hint);
            Click("150", "bcard");
            Assert.AreEqual(hints + 1, Wallet.Owned(Wallet.Item.Hint));
            Assert.AreEqual(1850, Wallet.Coins);

            // Garage: buy Lanterns (1,800) from its card; the fleet wears it.
            game.Hud.Menus.ShowGarage("lantern");
            yield return new WaitForSeconds(0.3f);
            Click("1,800", "styleinfo");
            Assert.IsTrue(Rewards.Owns("lantern"));
            Assert.AreEqual("lantern", Rewards.Worn);
            Assert.AreEqual(50, Wallet.Coins);
            yield return null;
            Assert.IsTrue(Root.Query<Label>().ToList().Any(l => l.text == "WEARING" && Shown(l)), "the Garage says it is worn");

            // Can't afford Neon: its coin button does nothing.
            game.Hud.Menus.ShowGarage("neon");
            yield return new WaitForSeconds(0.3f);
            Click("1,200", "styleinfo");
            Assert.IsFalse(Rewards.Owns("neon"));
            Assert.AreEqual(50, Wallet.Coins);

            // Win level 21 by tapping the solver's line: coins go up, the crate fills, level 22 unlocks.
            game.Hud.Menus.Hide();
            game.Load(21);
            yield return new WaitForSeconds(0.5f);
            foreach (var id in Solver.Solve(game.Controller, 60_000))
            {
                Assert.IsTrue(game.Tap(id).Ok, id);
                while (game.Busy) yield return null;
            }
            for (var t = 0f; game.Controller.Phase != Phase.Won && t < 10; t += Time.deltaTime) yield return null;
            Assert.AreEqual(Phase.Won, game.Controller.Phase);
            yield return new WaitForSeconds(1f);
            var won = Wallet.Coins;
            Assert.Greater(won, 50, "a win pays coins");
            Assert.AreEqual(1, Rewards.Crates, "the third win fills a crate");
            Assert.AreEqual(22, game.Best);

            // "Restart" the app: everything is still there.
            yield return Boot(PlayerPrefs.GetInt("snackjam.best"));
            Assert.AreEqual(22, game.Best);
            Assert.AreEqual(won, Wallet.Coins);
            Assert.AreEqual("lantern", Rewards.Worn);
            Assert.AreEqual(hints + 1, Wallet.Owned(Wallet.Item.Hint));

            // Home's crate rail reads "Open!"; it opens the crate and pays its prize.
            Assert.IsTrue(game.Hud.Menus.Open);
            game.Hud.Menus.ShowTab("Home");
            yield return null;
            var prize = Rewards.Draw(0);
            var coins = Wallet.Coins;
            var trays = Wallet.Owned(Wallet.Item.Tray);
            hints = Wallet.Owned(Wallet.Item.Hint);
            Click("Open!");
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0, Rewards.Crates);
            switch (prize.Kind)
            {
                case Rewards.Kind.Coins: Assert.AreEqual(coins + prize.Amount, Wallet.Coins); break;
                case Rewards.Kind.Hint: Assert.AreEqual(hints + 1, Wallet.Owned(Wallet.Item.Hint)); break;
                case Rewards.Kind.Tray: Assert.AreEqual(trays + 1, Wallet.Owned(Wallet.Item.Tray)); break;
                case Rewards.Kind.Part: Assert.AreEqual(1, Rewards.Progress(prize.Style)); break;
            }
            Click(prize.Kind == Rewards.Kind.Part && Rewards.Owns(prize.Style) ? "Keep it for later" : "Nice!");
            yield return null;
            Assert.IsTrue(Root.Query<Label>().ToList().Any(l => l.text == "Crate 0/3" && Shown(l)), "Home shows the next crate starting");

            // Daily treat: day 1 pays 50 coins, once.
            coins = Wallet.Coins;
            Click("Daily");
            yield return new WaitForSeconds(0.3f);
            Click("Collect 50 coins");
            Assert.AreEqual(coins + 50, Wallet.Coins);
            Assert.IsFalse(Rewards.CanClaim(DateTime.Today));
            game.Hud.Menus.ShowDaily();
            yield return null;
            Assert.IsTrue(Root.Query<Label>().ToList().Any(l => l.text == "Next treat tomorrow" && Shown(l)));

            PlayerPrefs.DeleteAll();
        }
    }
}
