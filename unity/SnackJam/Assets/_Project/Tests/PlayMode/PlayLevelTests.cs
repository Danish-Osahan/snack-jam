using System.Linq;
using System.Collections;
using System.IO;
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
    /// Plays real levels in the real scene by tapping the solver's line, and saves phone-sized screenshots to
    /// unity/captures/ (start, middle, end) so the 3D board can be checked without opening the editor.
    /// </summary>
    public class PlayLevelTests
    {
        static readonly string Out = Path.GetFullPath(Path.Combine(Application.dataPath, "../../captures"));

        [UnityTest]
        public IEnumerator PlaysLevelsToAWin([Values(3, 11, 20, 21, 30, 31, 36, 41, 60)] int id)
        {
            AudioListener.volume = 0; // tests play silently
            SceneManager.LoadScene("Main");
            yield return null;
            var game = Object.FindFirstObjectByType<SnackJamGame>();
            Assert.IsNotNull(game, "Main scene has no SnackJamGame (run Snack Jam > Project Setup)");
            yield return null;
            game.Load(id);
            Time.timeScale = 2;
            yield return new WaitForSeconds(0.3f);
            yield return Capture(game, $"level{id:00}_a_start");

            // A blocked tap shows the red road up to whatever is in the way.
            var stuck = game.Controller.Trucks.Select(t => t.Id).Except(game.Controller.LegalTaps()).FirstOrDefault();
            if (stuck != null)
            {
                Assert.IsFalse(game.Tap(stuck).Ok);
                yield return new WaitForSeconds(0.15f);
                yield return Capture(game, $"level{id:00}_a_blocked");
                yield return new WaitForSeconds(0.5f);
            }

            var line = Solver.Solve(game.Controller, 60_000);
            Assert.IsNotNull(line, "no solution");
            for (var i = 0; i < line.Count; i++)
            {
                var r = game.Tap(line[i]);
                Assert.IsTrue(r.Ok, $"tap {line[i]}: {r.Reason}");
                if (i == line.Count / 2)
                {
                    yield return new WaitForSeconds(0.35f); // mid-animation: dishes flying, tips floating
                    yield return Capture(game, $"level{id:00}_b_middle");
                }
                while (game.Busy) yield return null;
            }
            yield return new WaitForSeconds(1.5f);
            yield return Capture(game, $"level{id:00}_c_won");
            Assert.AreEqual(Phase.Won, game.Controller.Phase);
            Assert.Greater(game.Crowd.Tips, 0);
            Time.timeScale = 1;
        }

        /// <summary>Plays badly (always the last legal tap) until a level is lost, then captures the lose screen.</summary>
        [UnityTest]
        public IEnumerator LoseScreen()
        {
            AudioListener.volume = 0;
            SceneManager.LoadScene("Main");
            yield return null;
            var game = Object.FindFirstObjectByType<SnackJamGame>();
            yield return null;
            Time.timeScale = 4;
            foreach (var id in new[] { 30, 60, 41, 20 })
            {
                game.Load(id);
                yield return null;
                for (var n = 0; n < 80 && game.Controller.Phase == Phase.Playing; n++)
                {
                    var legal = game.Controller.LegalTaps();
                    if (legal.Count == 0)
                    {
                        if (!game.Controller.ExtraBayAvailable) break;
                        if (Wallet.Owned(Wallet.Item.Tray) == 0) Wallet.Give(Wallet.Item.Tray);
                        game.ExtraTray(); // the booster too, so the level can really be lost
                        while (game.Busy) yield return null;
                        continue;
                    }
                    game.Tap(legal[^1]);
                    while (game.Busy) yield return null;
                }
                if (game.Controller.Phase != Phase.Lost) continue;
                yield return new WaitForSeconds(1f);
                yield return Capture(game, "lose_screen");
                Time.timeScale = 1;
                yield break;
            }
            Time.timeScale = 1;
            Assert.Inconclusive("bad play never lost a level");
        }

        /// <summary>The lose screen's continue (the ad is instant in the editor): back to playing, once a level, free.</summary>
        [UnityTest]
        public IEnumerator LoseThenContinue()
        {
            AudioListener.volume = 0;
            SceneManager.LoadScene("Main");
            yield return null;
            var game = Object.FindFirstObjectByType<SnackJamGame>();
            yield return null;
            Time.timeScale = 4;
            foreach (var id in new[] { 30, 60, 41, 20 })
            {
                game.Load(id);
                yield return null;
                for (var n = 0; n < 80 && game.Controller.Phase == Phase.Playing; n++)
                {
                    var legal = game.Controller.LegalTaps();
                    if (legal.Count == 0)
                    {
                        if (!game.Controller.ExtraBayAvailable) break;
                        if (Wallet.Owned(Wallet.Item.Tray) == 0) Wallet.Give(Wallet.Item.Tray);
                        game.ExtraTray();
                        while (game.Busy) yield return null;
                        continue;
                    }
                    game.Tap(legal[^1]);
                    while (game.Busy) yield return null;
                }
                if (game.Controller.Phase != Phase.Lost) continue;
                yield return new WaitForSeconds(1f);
                yield return Capture(game, "lose_continue");
                var (coins, trays) = (Wallet.Coins, Wallet.Owned(Wallet.Item.Tray));
                Assert.That(game.CanContinue, Is.True);
                game.Continue();
                while (game.Busy) yield return null;
                Assert.That(game.Controller.Phase, Is.EqualTo(Phase.Playing), $"level {id}");
                Assert.That(game.CanContinue, Is.False, "once a level");
                Assert.That(Wallet.Coins, Is.EqualTo(coins), "free");
                Assert.That(Wallet.Owned(Wallet.Item.Tray), Is.GreaterThanOrEqualTo(trays));
                Time.timeScale = 1;
                yield break;
            }
            Time.timeScale = 1;
            Assert.Inconclusive("bad play never lost a level");
        }

        /// <summary>The tutorial hand shows on the first levels after a wait, points at a truck, and never shows later.</summary>
        [UnityTest]
        public IEnumerator TutorialHand()
        {
            AudioListener.volume = 0;
            SceneManager.LoadScene("Main");
            yield return null;
            var game = Object.FindFirstObjectByType<SnackJamGame>();
            yield return null;
            foreach (var (id, wait) in new[] { (1, 1f), (3, 4.5f) })
            {
                game.Load(id);
                yield return new WaitForSeconds(wait);
                Assert.IsTrue(System.Linq.Enumerable.Any(game.Controller.Trucks, t => t.Id == game.Guide), $"level {id} hand on {game.Guide}");
                Assert.IsNotNull(game.GuideTray, $"level {id} hand has no tray to glide to");
                yield return Capture(game, $"guide_{id:00}");
            }
            game.Load(4);
            yield return new WaitForSeconds(5f);
            Assert.IsNull(game.Guide);
        }

        /// <summary>
        /// Splash, then a new player lands in their level while a returning one gets Home; every menu screen is captured
        /// (splash, home, journey, profile, level intro, chapter complete) for comparison with the canvas.
        /// </summary>
        [UnityTest]
        public IEnumerator MenuScreens()
        {
            AudioListener.volume = 0;
            PlayerPrefs.SetInt("snackjam.best", 2); // a new player skips Home and lands in their level
            SceneManager.LoadScene("Main");
            yield return null;
            yield return null;
            var game = Object.FindFirstObjectByType<SnackJamGame>();
            yield return new WaitForSeconds(0.6f);
            yield return Capture(game, "menu_splash");
            yield return new WaitForSeconds(1.6f);
            Assert.IsFalse(game.Hud.Menus.Open);
            Assert.AreEqual(2, game.LevelId);

            PlayerPrefs.SetInt("snackjam.best", 21); // first level of Winter Fair, as on the canvas
            SceneManager.LoadScene("Main");
            yield return null;
            game = Object.FindFirstObjectByType<SnackJamGame>();
            yield return new WaitForSeconds(2.2f);
            Assert.IsTrue(game.Hud.Menus.Open);
            Assert.AreEqual(21, game.LevelId);
            yield return Capture(game, "menu_home");
            foreach (var tab in new[] { "Journey", "Shop", "Garage", "Festival" })
            {
                game.Hud.Menus.ShowTab(tab);
                yield return new WaitForSeconds(0.3f);
                yield return Capture(game, $"menu_tab_{tab.ToLowerInvariant()}");
            }
            foreach (var id in new[] { "shells", "petals" }) // world trails: Beach is done at level 21, Blossom is not
            {
                game.Hud.Menus.ShowTab("Shop");
                game.Hud.Menus.ShowTrail(id);
                yield return new WaitForSeconds(1.2f);
                yield return Capture(game, $"menu_trail_{id}");
            }
            game.Hud.Menus.ShowProfile();
            yield return new WaitForSeconds(0.3f);
            yield return Capture(game, "menu_profile");
            // Daily treats on day 3 and a crate holding the last Retro Diner part, as on the canvas (GDaily, 64); the save is put back.
            var keys = new[] { Rewards.DayKey, Rewards.CratesKey, Rewards.OpenedKey, Wallet.CoinsKey, Rewards.StyleKey("retro"), Rewards.ProgressKey("retro") };
            var before = keys.Select(k => (k, PlayerPrefs.HasKey(k), PlayerPrefs.GetInt(k))).ToArray();
            var last = PlayerPrefs.GetString(Rewards.LastKey);
            var worn = PlayerPrefs.GetString(Rewards.WornKey, "classic");
            PlayerPrefs.SetInt(Rewards.DayKey, 2);
            PlayerPrefs.DeleteKey(Rewards.LastKey);
            game.Hud.Menus.ShowTab("Home");
            game.Hud.Menus.ShowDaily();
            yield return new WaitForSeconds(0.3f);
            yield return Capture(game, "menu_daily");
            // Puzzle of the day (SJ-10): built on a worker thread, then played without touching the save's level.
            var worldDone = new System.Func<World, bool>(w => true);
            for (var t = 0; t < 100 && Daily.Ready(System.DateTime.Today, worldDone) == null; t++) yield return new WaitForSeconds(0.1f);
            var puzzle = Daily.Ready(System.DateTime.Today, worldDone);
            Assert.IsNotNull(puzzle, "today's puzzle builds within 10 s");
            var resumeId = game.LevelId;
            var saveBest = game.Best;
            game.PlayDaily(puzzle);
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(game.IsDaily);
            Assert.IsFalse(game.HasNextLevel);
            Assert.AreEqual(saveBest, game.Best, "the daily never moves the journey");
            yield return Capture(game, "daily_board");
            game.Load(resumeId);
            yield return new WaitForSeconds(0.3f);
            PlayerPrefs.DeleteKey(Rewards.StyleKey("retro"));
            PlayerPrefs.SetInt(Rewards.ProgressKey("retro"), 2);
            PlayerPrefs.SetInt(Rewards.OpenedKey, Enumerable.Range(0, 1000).First(n => Rewards.Draw(n).Style == "retro"));
            PlayerPrefs.SetInt(Rewards.CratesKey, 1);
            var shown = false;
            game.Hud.Menus.ShowCrate(() => shown = true);
            Assert.IsTrue(Rewards.Owns("retro"));
            Assert.AreEqual(0, Rewards.Crates);
            yield return new WaitForSeconds(0.3f);
            yield return Capture(game, "menu_crate");
            Assert.IsFalse(shown);
            Rewards.Wear("retro"); // "Put it on my fleet"
            game.Hud.Menus.ShowGarage("retro");
            yield return new WaitForSeconds(0.4f);
            yield return Capture(game, "menu_garage_style");
            // The whole fleet wears each style in the night world (other worlds' vehicles have no kits yet).
            game.Hud.Menus.Hide();
            foreach (var st in new[] { "neon", "retro", "lantern" })
            {
                PlayerPrefs.SetInt(Rewards.StyleKey(st), 1);
                Rewards.Wear(st);
                game.Load(3);
                yield return new WaitForSeconds(0.5f);
                yield return Capture(game, $"style_level_{st}");
            }
            PlayerPrefs.DeleteKey(Rewards.StyleKey("neon"));
            PlayerPrefs.DeleteKey(Rewards.StyleKey("lantern"));
            PlayerPrefs.SetString(Rewards.WornKey, worn);
            foreach (var (k, had, v) in before) { if (had) PlayerPrefs.SetInt(k, v); else PlayerPrefs.DeleteKey(k); }

            // Trails (canvas 65-68): the Shop's live cards, the preview sheet, then a level played wearing Sprinkles.
            var tkeys = Trails.All.SelectMany(t => new[] { Trails.OwnKey(t.id), Trails.GoldKey(t.id) }).Append(Trails.BestKey(9)).Append("snackjam.wins").Append(Rewards.CratesKey).ToArray();
            tkeys = tkeys.Concat(Rewards.Styles.Select(d => Rewards.StyleKey(d.id))).ToArray(); // the whole set: the win shows SET +10%
            var tbefore = tkeys.Select(k => (k, PlayerPrefs.HasKey(k), PlayerPrefs.GetInt(k))).ToArray();
            var tworn = PlayerPrefs.GetString(Trails.WornKey, "puffs");
            game.Hud.Menus.ShowTab("Shop");
            yield return new WaitForSeconds(1.2f);
            yield return Capture(game, "menu_shop_trails");
            game.Hud.Menus.ShowTrail("sprinkles");
            yield return new WaitForSeconds(1.2f);
            yield return Capture(game, "menu_trail_sheet");
            PlayerPrefs.SetInt(Trails.OwnKey("sprinkles"), 1);
            Trails.Wear("sprinkles");
            foreach (var d in Rewards.Styles) PlayerPrefs.SetInt(Rewards.StyleKey(d.id), 1);
            game.Load(9);
            yield return new WaitForSeconds(0.5f);
            var path = Solver.Solve(game.Controller, 60_000);
            var shot = false;
            foreach (var id in path)
            {
                Assert.IsTrue(game.Tap(id).Ok);
                while (game.Busy) { if (!shot && Object.FindObjectsByType<Trail>(FindObjectsSortMode.None).Any(t => !t.Treadmill)) { yield return new WaitForSeconds(1.1f); yield return Capture(game, "chain_level"); shot = true; } yield return null; }
            }
            yield return new WaitForSeconds(1.5f);
            yield return Capture(game, "chain_won");
            Debug.Log($"[chain] best {game.BestChain} bonus {game.ChainBonus} gold {game.GoldNew}");
            PlayerPrefs.SetString(Trails.WornKey, tworn);
            foreach (var (k, had, v) in tbefore) { if (had) PlayerPrefs.SetInt(k, v); else PlayerPrefs.DeleteKey(k); }
            PlayerPrefs.SetString(Rewards.LastKey, last);
            game.Load(21);
            game.Hud.Menus.ShowIntro();
            yield return new WaitForSeconds(0.3f);
            yield return Capture(game, "menu_intro");
            game.Hud.Menus.Hide();
            game.Hud.Pause(true);
            yield return Capture(game, "menu_pause");
            game.Hud.Pause(false);
            // Out of trays: +Tray offers one for coins and leaves the level's booster unused.
            var trays = Wallet.Owned(Wallet.Item.Tray);
            PlayerPrefs.SetInt(Wallet.KeyOf(Wallet.Item.Tray), 0);
            game.ExtraTray();
            Assert.IsTrue(game.Controller.ExtraBayAvailable);
            Assert.AreEqual(0f, Time.timeScale);
            yield return Capture(game, "buy_sheet");
            game.Hud.Buy(false);
            PlayerPrefs.SetInt(Wallet.KeyOf(Wallet.Item.Tray), trays);
            Assert.IsTrue(game.Hud.Menus.EndsChapter(20));
            game.Hud.Menus.ShowChapter(20);
            yield return new WaitForSeconds(0.3f);
            yield return Capture(game, "menu_chapter");
            PlayerPrefs.SetInt("snackjam.best", 5); // the night world's Home
            SceneManager.LoadScene("Main");
            yield return null;
            game = Object.FindFirstObjectByType<SnackJamGame>();
            yield return new WaitForSeconds(2.2f);
            yield return Capture(game, "menu_home_night");
            game.Load(3);
            yield return null;
            Assert.IsFalse(game.Hud.Menus.Open);
            PlayerPrefs.DeleteKey("snackjam.best");
        }

        /// <summary>Camera candidates for the look review: level 21 mid-game at each (pitch, yaw, fov; fov 0 = orthographic).</summary>
        [UnityTest]
        public IEnumerator CameraLooks([Values("56_0_0", "42_0_20")] string look)
        {
            var v = look.Split('_').Select(float.Parse).ToArray();
            var was = (SnackJamGame.Pitch, SnackJamGame.Yaw, SnackJamGame.Fov);
            SnackJamGame.Pitch = v[0]; SnackJamGame.Yaw = v[1]; SnackJamGame.Fov = v[2];
            AudioListener.volume = 0; // tests play silently
            SceneManager.LoadScene("Main");
            yield return null;
            var game = Object.FindFirstObjectByType<SnackJamGame>();
            yield return null;
            game.Load(21);
            Time.timeScale = 4;
            var line = Solver.Solve(game.Controller, 60_000);
            for (var i = 0; i < 4; i++) { game.Tap(line[i]); while (game.Busy) yield return null; }
            yield return new WaitForSeconds(1f);
            yield return Capture(game, $"cam_{look}");
            Time.timeScale = 1;
            (SnackJamGame.Pitch, SnackJamGame.Yaw, SnackJamGame.Fov) = was;
        }

        /// <summary>
        /// Level 21 from the exact camera of the canvas render WorldNew2 (art/blender world2: pitch 42, vertical fov 20,
        /// 41 back from (0, 0.4, 0.7)), no HUD, 900x1950 like the render, so the two can be compared side by side.
        /// </summary>
        [UnityTest]
        public IEnumerator DesignMatch()
        {
            AudioListener.volume = 0;
            SceneManager.LoadScene("Main");
            yield return null;
            var game = Object.FindFirstObjectByType<SnackJamGame>();
            yield return null;
            game.Load(21);
            yield return new WaitForSeconds(1.5f);
            const int w = 900, h = 1950;
            GameObject.Find("Crowd").transform.localScale = Vector3.one; // the render's people are not scaled up for the HUD band
            var cam = Camera.main;
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt;
            cam.aspect = (float)w / h;
            cam.orthographic = false;
            cam.fieldOfView = 20;
            var p = 42 * Mathf.Deg2Rad;
            cam.transform.SetPositionAndRotation(new Vector3(0, 0.4f, 0.7f) + new Vector3(0, Mathf.Sin(p), -Mathf.Cos(p)) * 41, Quaternion.Euler(42, 0, 0));
            cam.Render();
            var tex = Read(rt, w, h);
            Directory.CreateDirectory(Out);
            File.WriteAllBytes(Path.Combine(Out, "design_match.png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            cam.targetTexture = null;
            cam.ResetAspect();
            rt.Release();
            game.Frame();
        }

        /// <summary>A generated level (after the curated 60) loads in the real scene and plays to a win.</summary>
        [UnityTest]
        public IEnumerator PackedLevelPlays()
        {
            AudioListener.volume = 0;
            SceneManager.LoadScene("Main");
            yield return null;
            var game = Object.FindFirstObjectByType<SnackJamGame>();
            yield return null;
            Time.timeScale = 4;
            foreach (var id in new[] { 61, 110, 152 })
            {
                game.Load(id);
                yield return new WaitForSeconds(0.3f);
                yield return Capture(game, $"pack_{id}");
                var locked = game.Controller.Trucks.FirstOrDefault(t => game.Controller.IsLocked(t.Id));
                if (id == Generator.CanyonFirst)
                {
                    Assert.IsNotNull(locked, "the first Canyon level has a padlock");
                    Assert.AreEqual("locked", game.Tap(locked.Id).Reason);
                    yield return new WaitForSeconds(0.15f);
                    yield return Capture(game, "pack_61_locked");
                }
                var line = Solver.Solve(game.Controller, 200_000);
                Assert.IsNotNull(line, $"level {id} has a solution");
                foreach (var t in line) { Assert.IsTrue(game.Tap(t).Ok); while (game.Busy) yield return null; }
                Assert.AreEqual(Phase.Won, game.Controller.Phase, $"level {id} won");
            }
            Time.timeScale = 1;
            game.Hud.Menus.ShowChapter(Generator.CuratedLevels); // City Park done: Red Canyon is next
            yield return new WaitForSeconds(0.5f);
            yield return Capture(game, "menu_chapter_canyon");
        }

        /// <summary>Blossom, Harbour, Harvest: the lesson level's twist card, the board, the twist mid-play, and a win.</summary>
        [UnityTest, Timeout(600_000)]
        public IEnumerator NewWorldsPlay()
        {
            AudioListener.volume = 0;
            SceneManager.LoadScene("Main");
            yield return null;
            var game = Object.FindFirstObjectByType<SnackJamGame>();
            yield return null;
            foreach (var w in new[] { World.Blossom, World.Harbour, World.Harvest })
            foreach (var id in new[] { Generator.FirstOf(w), Generator.FirstOf(w) + 23 })
            {
                Time.timeScale = 4;
                game.Load(id);
                yield return new WaitForSeconds(0.3f);
                if (id == Generator.FirstOf(w))
                {
                    game.Hud.Menus.ShowIntro();
                    yield return new WaitForSeconds(0.4f);
                    yield return Capture(game, $"intro_{id}");
                    game.Hud.Menus.Hide();
                    yield return new WaitForSeconds(0.2f);
                }
                yield return Capture(game, $"pack_{id}");
                var line = Solver.Solve(game.Controller, 200_000);
                Assert.IsNotNull(line, $"level {id} has a solution");
                for (var i = 0; i < line.Count; i++)
                {
                    Assert.IsTrue(game.Tap(line[i]).Ok);
                    while (game.Busy) yield return null;
                    if (i == line.Count / 2) { yield return new WaitForSeconds(0.3f); yield return Capture(game, $"pack_{id}_mid"); }
                }
                Assert.AreEqual(Phase.Won, game.Controller.Phase, $"level {id} won");
            }
            Time.timeScale = 1;
        }

        /// <summary>One lot per world in its own dish colours (captures/palette_world.png), for the palette review.</summary>
        [UnityTest]
        public IEnumerator WorldPalettes()
        {
            AudioListener.volume = 0;
            SceneManager.LoadScene("Main");
            yield return null;
            var game = Object.FindFirstObjectByType<SnackJamGame>();
            yield return null;
            foreach (World w in System.Enum.GetValues(typeof(World)))
            {
                game.Load(w switch { World.Night => 7, World.Beach => 15, World.Snow => 25, World.Park => 45, _ => Generator.FirstOf(w) + 6 });
                yield return new WaitForSeconds(1f);
                yield return Capture(game, $"palette_{w.ToString().ToLower()}");
            }
        }

        /// <summary>Every level a few moves in, for a look review (contact sheet: unity/captures/all_NN.png).</summary>
        [UnityTest, Timeout(900_000)]
        public IEnumerator AllLevelsLook()
        {
            AudioListener.volume = 0;
            SceneManager.LoadScene("Main");
            yield return null;
            var game = Object.FindFirstObjectByType<SnackJamGame>();
            yield return null;
            Time.timeScale = 4;
            foreach (var id in Levels.All().Where(id => id <= Generator.CuratedLevels + 4)) // the 2000 generated levels are covered by LevelAudit
            {
                game.Load(id);
                yield return null;
                var line = Solver.Solve(game.Controller, 60_000);
                for (var i = 0; line != null && i < Mathf.Min(3, line.Count); i++) { game.Tap(line[i]); while (game.Busy) yield return null; }
                yield return new WaitForSeconds(2f);
                yield return Capture(game, $"all_{id:00}");
            }
            Time.timeScale = 1;
        }

        /// <summary>Close-ups of the queue over a few seconds (idle habits, a cheer, a walk, a head shake) for character work.</summary>
        [UnityTest]
        public IEnumerator CrowdCloseUp()
        {
            AudioListener.volume = 0;
            SceneManager.LoadScene("Main");
            yield return null;
            var game = Object.FindFirstObjectByType<SnackJamGame>();
            yield return null;
            game.Load(21);
            yield return new WaitForSeconds(1.5f);
            var cam = Camera.main;
            var rt = new RenderTexture(1080, 720, 24);
            var people = Object.FindObjectsByType<Alive>(FindObjectsSortMode.None).Where(a => a.Arms).OrderBy(a => a.transform.position.x).ToList();
            var mid = people.Take(4).Aggregate(Vector3.zero, (m, a) => m + a.transform.position) / 4;
            people[3].WaitingSince = Time.time - 100; // a long wait: slumping and fidgeting
            for (var f = 0; f < 8; f++)
            {
                if (f == 1) people[0].Cheer(1.2f);
                if (f == 2) { people[1].Shake(); people[2].Wander = true; }
                if (f == 3) { people[0].Greet(); people[1].Gasp(); }
                if (f == 5) { people[0].Eat(BoardView.DishModel(Dish.Red, people[0].transform.parent, true)); people[1].Point(people[1].transform.position + new Vector3(2, 0, 4)); }
                yield return new WaitForSeconds(0.45f);
                cam.transform.position = mid + new Vector3(0, 1.6f, -3.4f);
                cam.transform.LookAt(mid + Vector3.up * 0.4f);
                cam.fieldOfView = 32;
                cam.targetTexture = rt;
                cam.aspect = 1.5f;
                cam.Render();
                var tex = Read(rt, 1080, 720);
                Directory.CreateDirectory(Out);
                File.WriteAllBytes(Path.Combine(Out, $"crowd_{f}.png"), tex.EncodeToPNG());
                Object.Destroy(tex);
                cam.targetTexture = null;
                cam.ResetAspect();
            }
            game.Frame();
        }

        /// <summary>Renders the 3D view and the HUD panel into textures at phone size and saves them composited.</summary>
        [UnityTest]
        public IEnumerator BuysACoinPackFromTheFakeStore()
        {
            AudioListener.volume = 0;
            SceneManager.LoadScene("Main");
            yield return null;
            for (var t = 0f; !Store.Ready && t < 10; t += Time.unscaledDeltaTime) yield return null;
            Assert.IsTrue(Store.Ready, "the editor's fake store should connect and list the packs");
            var before = Wallet.Coins;
            Assert.IsTrue(Store.Buy(Store.Coins500));
            for (var t = 0f; Wallet.Coins == before && t < 10; t += Time.unscaledDeltaTime) yield return null;
            Assert.AreEqual(before + 500, Wallet.Coins);
            PlayerPrefs.SetInt(Wallet.CoinsKey, before);
        }

        /// <summary>
        /// Every shown button must get its own tap: the panel's pick at its centre lands on it. A button covered by its own
        /// sheet's content (a title over a close X) fails; one under a whole other layer (a modal over Home) is skipped.
        /// </summary>
        static void AllButtonsTappable(UnityEngine.UIElements.VisualElement root, string screen)
        {
            int Depth(UnityEngine.UIElements.VisualElement v) { var d = 0; for (; v != null && v != root; v = v.parent) d++; return d; }
            bool Shown(UnityEngine.UIElements.VisualElement v)
            {
                for (; v != null; v = v.parent)
                    if (v.resolvedStyle.display == UnityEngine.UIElements.DisplayStyle.None || v.resolvedStyle.visibility == UnityEngine.UIElements.Visibility.Hidden || v.resolvedStyle.opacity < 0.05f) return false;
                return true;
            }
            var screenRect = root.worldBound;
            var bad = new System.Collections.Generic.List<string>();
            foreach (var b in root.Query(className: "btn").ToList())
            {
                var r = b.worldBound;
                if (r.width < 2 || r.height < 2 || !screenRect.Contains(r.center) || !Shown(b)) continue;
                var hit = root.panel.Pick(r.center);
                if (hit == null || hit == b || b.Contains(hit)) continue;
                var lca = hit;
                while (lca != null && !lca.Contains(b)) lca = lca.parent;
                if (lca != null && Depth(lca) >= 2) bad.Add($"{b.name}.{string.Join(".", b.GetClasses())} covered by {hit.name}.{string.Join(".", hit.GetClasses())}");
            }
            Assert.IsEmpty(bad, $"untappable buttons on {screen}");
        }

        static IEnumerator Capture(SnackJamGame game, string name)
        {
            const int w = 1080, h = 2340;
            var cam = Camera.main;
            var rt = new RenderTexture(w, h, 24);
            var ui = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var panel = game.Hud.Doc.panelSettings;
            panel.targetTexture = ui;
            panel.clearColor = true; // the capture texture starts undefined
            panel.colorClearValue = Color.clear;
            cam.targetTexture = rt;
            cam.aspect = (float)w / h;
            game.Frame();
            yield return null;
            yield return null;
            AllButtonsTappable(game.Hud.Doc.rootVisualElement, name);
            cam.Render();
            var scene = Read(rt, w, h);
            var hud = Read(ui, w, h);
            var a = scene.GetPixels32();
            var b = hud.GetPixels32();
            for (var i = 0; i < a.Length; i++) a[i] = Color32.Lerp(a[i], new Color32(b[i].r, b[i].g, b[i].b, 255), b[i].a / 255f);
            scene.SetPixels32(a);
            Directory.CreateDirectory(Out);
            File.WriteAllBytes(Path.Combine(Out, name + ".png"), scene.EncodeToPNG());
            panel.targetTexture = null;
            panel.clearColor = false;
            cam.targetTexture = null;
            cam.ResetAspect();
            game.Frame();
            Object.Destroy(scene);
            Object.Destroy(hud);
            rt.Release();
            ui.Release();
        }

        static Texture2D Read(RenderTexture rt, int w, int h)
        {
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null;
            return tex;
        }
    }
}
