using System.Linq;
using System.Collections;
using System.IO;
using NUnit.Framework;
using SnackJam.Game;
using SnackJam.Rules;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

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

        /// <summary>The app opens on Home; Journey lists the chapters; picking a level closes the menus and plays it.</summary>
        [UnityTest]
        public IEnumerator HomeAndMap()
        {
            AudioListener.volume = 0;
            PlayerPrefs.SetInt("snackjam.best", 2); // a new player skips Home and lands in their level
            SceneManager.LoadScene("Main");
            yield return null;
            yield return null;
            var game = Object.FindFirstObjectByType<SnackJamGame>();
            Assert.IsFalse(game.Hud.Menus.Open);
            Assert.AreEqual(2, game.LevelId);
            PlayerPrefs.SetInt("snackjam.best", 14); // mid Beach Boardwalk: one chapter done, one open, two locked
            SceneManager.LoadScene("Main");
            yield return null;
            game = Object.FindFirstObjectByType<SnackJamGame>();
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(game.Hud.Menus.Open);
            Assert.AreEqual(14, game.LevelId);
            yield return Capture(game, "home");
            game.Hud.Menus.ShowMap();
            yield return new WaitForSeconds(0.3f);
            yield return Capture(game, "map");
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

        /// <summary>Every level a few moves in, for a look review (contact sheet: unity/captures/all_NN.png).</summary>
        [UnityTest]
        public IEnumerator AllLevelsLook()
        {
            AudioListener.volume = 0;
            SceneManager.LoadScene("Main");
            yield return null;
            var game = Object.FindFirstObjectByType<SnackJamGame>();
            yield return null;
            Time.timeScale = 4;
            foreach (var id in Levels.All())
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
