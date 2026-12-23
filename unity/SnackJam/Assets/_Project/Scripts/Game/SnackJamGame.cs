using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SnackJam.Rules;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SnackJam.Game
{
    /// <summary>
    /// The level screen: builds the 3D board, turns taps into rule calls and plays the rule events back as animation.
    /// The rules decide everything; this only shows it. HUD is IMGUI for now.
    /// </summary>
    public sealed class SnackJamGame : MonoBehaviour
    {
        const string LevelKey = "snackjam.level";

        public int LevelId { get; private set; }
        public GameController Controller { get; private set; }
        public CrowdState Crowd { get; private set; }
        public bool Busy => running > 0;
        public int TotalTips => Wallet.Coins;
        public int CrateProgress => PlayerPrefs.GetInt(WinsKey) % 3;
        public bool HasNextLevel => !IsDaily && LevelId < Levels.Count;
        /// <summary>Playing the puzzle of the day (SJ-10): no progress, its own reward and streak.</summary>
        public bool IsDaily { get; private set; }
        LevelDef daily;
        public GameHud Hud => hud;
        const string WinsKey = "snackjam.wins";
        GameHud hud;
        Light pool, queueLight, moon;
        ColorAdjustments grade;
        WhiteBalance balance;
        readonly HashSet<Transform> bumping = new(); // trucks mid-bump ignore more blocked taps
        Bloom bloomFx;
        Vignette vignette;

        Camera cam;
        BoardView board;
        CrowdQueue crowd;
        CrowdState crowdStart;
        readonly List<List<Dish>> departures = new();
        bool continued; // this level's continue ad is spent
        readonly HashSet<string> gone = new();
        readonly HashSet<string> waiting = new();
        int running;
        bool tipsBanked, counted;

        /// <summary>This win's coins were doubled by an ad.</summary>
        public bool Doubled { get; private set; }

        void Start()
        {
            Store.Connect();
            Analytics.Start();
            cam = Camera.main;
            cam.transform.rotation = Quaternion.Euler(Pitch, Yaw, 0);
            cam.backgroundColor = new Color32(0x3B, 0x35, 0x50, 255);
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            Lights();
            hud = new GameHud(gameObject)
            {
                OnUndo = Undo,
                OnHint = Hint,
                OnBay = ExtraTray,
                OnRetry = () => { if (IsDaily) PlayDaily(daily); else Load(LevelId); },
                OnCta = () =>
                {
                    if (Controller.Phase == Phase.Lost) Undo();
                    else if (IsDaily) Ads.AfterWin(Best, () => { Load(Best); hud.Menus.ShowHome(); }); // back to the journey
                    else if (hud.Menus.EndsChapter(LevelId)) hud.Menus.ShowChapter(LevelId); // a new world: celebrate before moving on
                    else Ads.AfterWin(LevelId, () => Load(HasNextLevel ? LevelId + 1 : LevelId));
                },
                OnContinue = Continue,
                OnDouble = () => Ads.ShowRewarded("double_coins", ok =>
                {
                    if (!ok || Doubled) return;
                    Doubled = true;
                    Wallet.Earn(Crowd.Tips);
                    Analytics.Coins(true, Crowd.Tips, "ad", $"level_{LevelId:000}");
                    Feel.Play("coin");
                }),
            };
            if (Best > Menus.TutorialLevels) Ads.Start(); // consent and Apple's prompt wait until the tutorial is done
            if (!PlayerPrefs.HasKey(BestKey)) PlayerPrefs.SetInt(BestKey, Best); // keep progress from saves made before Best existed
            Load(Best);
            // Splash first; then new players go straight into level 1, and once the tutorial levels are beaten the app opens on Home.
            hud.Menus.ShowSplash(() => { if (Best > Menus.TutorialLevels) hud.Menus.ShowHome(); else hud.Menus.Hide(); });
        }

        /// <summary>
        /// Back from the background after a while: open on Home, like a fresh launch. The level stays as it was, so Play
        /// carries on. A quick app switch (reading a message) drops straight back into the level.
        /// </summary>
        void OnApplicationPause(bool paused)
        {
            if (paused) { leftAt = Time.realtimeSinceStartup; PlayerPrefs.Save(); return; } // mobile OSes kill suspended apps without a quit
            if (hud != null && Best > Menus.TutorialLevels && Time.realtimeSinceStartup - leftAt > AwayForHome) hud.Menus.ShowHome();
        }

        int rush; // matched serves in a row this level, for the best-rush stat

        /// <summary>
        /// Clean chain (canvas 65): trucks served straight to their customer in a row. A truck left waiting on its tray,
        /// a wrong serve or an undo breaks it. ponytail: chain bonus coins stay banked across an undo.
        /// </summary>
        public int Chain { get; private set; }
        public int BestChain { get; private set; }
        public int ChainBonus { get; private set; }
        /// <summary>The trail that turned gold this level, if any; medal levels (0..3) before and after this win.</summary>
        public string GoldNew { get; private set; }
        public int MedalsBefore { get; private set; }
        bool waitForgiven, crateStepped;
        string worn;

        void BreakChain()
        {
            if (Chain >= 3) hud.Combo("Chain broken");
            Chain = 0;
        }

        /// <summary>Medals (0..3) a chain earns on this level.</summary>
        public int Medals(int chain) => Targets.Count(m => chain >= m);

        /// <summary>This level's bronze, silver and gold chain targets.</summary>
        public int[] Targets { get; private set; } = { 3, 5, 7 };

        /// <summary>A clean serve: the chain grows, coins multiply, and the worn trail's perk and gold may fire.</summary>
        void Chained(Transform t, int tip, out float mult)
        {
            Chain++;
            BestChain = Mathf.Max(BestChain, Chain);
            mult = Trails.Mult(Chain, Targets, worn);
            ChainBonus += Mathf.RoundToInt(tip * (mult - 1));
            if (Chain >= 3) { hud.Combo($"Chain {Chain}!"); Feel.Play("combo"); }
            if (Chain == Targets[1] && Chain >= 3 && worn == "popcorn" && !crateStepped)
            {
                crateStepped = true;
                PlayerPrefs.SetInt(WinsKey, PlayerPrefs.GetInt(WinsKey) + 1); // a crate step, as a win gives
                if (CrateProgress == 0) Rewards.AddCrate();
                hud.Float(t.position + Vector3.up * 2f, "Popcorn: crate +1", "love");
            }
            if (Chain == Targets[2] && Targets[2] >= Trails.GoldFloor && Trails.EarnGold(worn)) GoldNew = worn;
        }
        float leftAt = float.MaxValue;
        const float AwayForHome = 60; // seconds

        /// <summary>Highest unlocked level: the one after the best win (older saves: the last level played).</summary>
        public int Best
        {
            get
            {
                return Mathf.Clamp(PlayerPrefs.GetInt(BestKey, PlayerPrefs.GetInt(LevelKey, 1)), 1, Levels.Count);
            }
        }

        const string BestKey = "snackjam.best";

        /// <summary>
        /// Night market light, after the Blender night_stage(): the render is lit mostly by one big warm area light
        /// over the board (a warm pool, soft shadows) with a dim cool moon and a dark sky, so the board glows and the
        /// plaza around it falls off into the dark. URP has no realtime area lights; a wide soft spot stands in.
        /// </summary>
        void Lights()
        {
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) Destroy(l.gameObject);
            moon = new GameObject("Moon").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.78f, 0.84f, 1f);
            moon.intensity = 0.35f;
            moon.shadows = LightShadows.None;
            moon.transform.rotation = Quaternion.Euler(52, 150, 0);
            pool = new GameObject("BoardFill").AddComponent<Light>();
            pool.type = LightType.Spot;
            pool.color = new Color(1f, 0.86f, 0.68f);
            pool.spotAngle = 140;
            pool.innerSpotAngle = 95;
            pool.range = 30;
            pool.shadows = LightShadows.Soft;
            pool.shadowStrength = 0.55f;
            pool.transform.rotation = Quaternion.Euler(90, 0, 0);
            // The render's big area light reaches the queue; a URP spot fades too fast, so the crowd gets its own.
            queueLight = new GameObject("QueueFill").AddComponent<Light>();
            queueLight.type = LightType.Spot;
            queueLight.color = new Color(1f, 0.88f, 0.72f);
            queueLight.spotAngle = 130;
            queueLight.innerSpotAngle = 80;
            queueLight.range = 20;
            queueLight.shadows = LightShadows.None;
            queueLight.transform.rotation = Quaternion.Euler(70, 0, 0);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.31f, 0.29f, 0.35f);

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = bloomFx = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.9f);
            bloom.threshold.Override(1.0f);
            bloom.scatter.Override(0.6f);
            // The Cycles render is calmer: less saturated, softer highlights.
            grade = profile.Add<ColorAdjustments>(true);
            grade.saturation.Override(0f);
            grade.contrast.Override(-5f);
            grade.postExposure.Override(0.55f);
            balance = profile.Add<WhiteBalance>(true);
            var vig = vignette = profile.Add<Vignette>(true);
            vig.intensity.Override(0.25f);
            vig.smoothness.Override(0.5f);
            var v = new GameObject("Post").AddComponent<Volume>();
            v.isGlobal = true;
            v.profile = profile;
        }

        public void Load(int id)
        {
            PlayerPrefs.SetInt(LevelKey, id);
            Begin(id, Levels.Load(id), false);
        }

        /// <summary>Start today's puzzle; the save's level stays where it was.</summary>
        public void PlayDaily(LevelDef level)
        {
            daily = level;
            Begin(level.Id, level, true);
        }

        void Begin(int id, LevelDef level, bool isDaily)
        {
            StopAllCoroutines();
            running = 0;
            LevelId = id;
            IsDaily = isDaily;
            rush = 0;
            Chain = BestChain = ChainBonus = 0;
            GoldNew = null;
            waitForgiven = crateStepped = false;
            worn = Trails.Worn;
            hud.Menus.Hide();
            Targets = Trails.Targets(id, level.Trucks.Count);
            Controller = GameController.FromLevel(level);
            crowdStart = Rules.Crowd.Start(level.Trucks.Select(t => t.Color), level.Id);
            Crowd = crowdStart;
            departures.Clear();
            continued = false;
            tipsBanked = false;
            Doubled = false;
            hud.AdBoosterUsed = false;
            undos = UndoCredit = 0;
            Rebuild();
            Analytics.Leave();
            counted = false; // the start is counted at the first tap: a level loaded behind Home isn't played yet
        }

        /// <summary>Throw the board away and lay it out again from the rules' current state (start, undo, extra bay).</summary>
        void Rebuild()
        {
            StopAllCoroutines();
            running = 0;
            Guide = null; // board changed (load, undo, extra tray): look again
            idleAt = Time.time;
            if (board != null) Destroy(board.Root.gameObject);
            road.Clear(); // the road dots lived under the old board
            pressed = null;
            previewing = false;
            board = new BoardView(transform, Controller.Level, Controller.BayCapacity, Controller.StandColumns, Controller.ExtraBayAvailable);
            Shown = Controller.StandColumns;
            fill.Clear();
            foreach (var t in Controller.Trucks) { fill[t.Id] = t.Filled; board.SetFill(t.Id, t.Filled); }
            gone.Clear();
            foreach (var t in Controller.Trucks)
            {
                var tr = board.Trucks[t.Id];
                if (t.Departed)
                {
                    Destroy(tr.gameObject);
                    gone.Add(t.Id);
                }
                else if (t.BayIndex is int b) Park(tr, b, t.Length);
            }
            board.Trucks.Keys.Where(gone.Contains).ToList().ForEach(k => board.Trucks.Remove(k));
            waiting.Clear();
            crowd = new CrowdQueue(this, board.Root, board.CrowdZ, board.W.Outfit, Controller.Level.Window,
                board.W.World switch { World.Snow => 1, World.Beach or World.Canyon => 2, _ => board.W.Day ? 0 : 3 });
            // Blender: area light 7 up, 1.4 in front of the trays; scale with the board so big levels stay lit.
            var reach = Mathf.Max(7f, board.ViewWidth * 1.15f);
            pool.transform.position = new Vector3(0, reach, board.TrayZ - 1.2f);
            var day = board.W.Day;
            pool.intensity = day ? 0 : 1.05f * reach * reach; // URP lights fall off with distance squared
            // Day worlds: a real sun with shadows and a bright sky instead of the night's moon and lamp pool.
            cam.backgroundColor = board.W.Sky;
            // Day: a warm low sun from the upper left with firm soft shadows, cool sky light filling the shadows, so
            // things separate from the ground and read as a lit toy diorama rather than a flat white plane.
            // Day = the design render's light (snackjam_assets.py stage + world2.py): one white sun, strength 3.2
            // (/pi for Unity's unnormalised Lambert) from the front left, Blender euler (40, -20, -30) -> Unity (46, 52);
            // the sky colour at 0.9 fills every shadow; exposure -0.5; no grading on top.
            moon.color = day ? Color.white : new Color(0.78f, 0.84f, 1f);
            const float exposure = 0.707f; // the render's -0.5 stop, baked into the light: the camera buffer is LDR and would clip first
            moon.intensity = day ? 3.2f / Mathf.PI * exposure * 0.8f : 0.35f; // 0.8, 0.7: fitted to the render (PlayLevelTests.DesignMatch)
            moon.shadows = day ? LightShadows.Soft : LightShadows.None;
            moon.shadowStrength = 1f;
            moon.transform.rotation = day ? Quaternion.Euler(46, 52, 0) : Quaternion.Euler(52, 150, 0);
            if (day)
            {
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = (((Color)board.W.Sky).linear * (0.9f * exposure * 0.7f)).gamma; // scaled in linear, handed over as gamma
            }
            else
            {
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.36f, 0.33f, 0.44f); // night: lifted a little so the lot and queue read
            }
            grade.postExposure.Override(day ? 0f : 0.55f);
            bloomFx.threshold.Override(day ? 1.4f : 1.0f);
            grade.saturation.Override(day ? 0f : 4f);
            grade.contrast.Override(day ? 0f : 4f);
            balance.temperature.Override(0f);
            vignette.intensity.Override(day ? 0f : 0.32f);
            queueLight.transform.position = new Vector3(0, 5, board.CrowdZ - 1.8f);
            queueLight.intensity = day ? 0 : 0.8f * 30f;
            crowd.Reset(Crowd);
            Feel.Music(Feel.SongOf(board.W.World));
            Frame();
        }

        void Park(Transform t, int bay, int length)
        {
            t.SetPositionAndRotation(TraySpot(bay, length), Quaternion.identity);
            t.localScale = Vector3.one * BoardView.ParkedScale(length);
        }

        /// <summary>
        /// Frame like the design: the board picture spans the full screen width and is centred on the trays,
        /// with the HUD bars above and below it.
        /// </summary>
        /// <summary>Camera look: pitch and yaw in degrees, and a field of view (0 = orthographic).</summary>
        public static float Pitch = 42, Yaw = 0, Fov = 20; // tilted with mild perspective so truck sides show

        public void Frame()
        {
            cam.transform.rotation = Quaternion.Euler(Pitch, Yaw, 0);
            cam.orthographic = Fov <= 0;
            if (!cam.orthographic) { FramePerspective(); return; }
            // Design: the board picture is the band between the top bar and the tools, full width,
            // reaching from the back string lights down to a little below the queue.
            // Compact tools leave the band y 122..776 of 844; its centre sits 27 px below the screen centre.
            const float band = 708f / 844f, drop = -8f / 844f;
            var up = cam.transform.up;
            var top = new Vector3(0, 3.4f, board.StandZ + 1.05f);
            var bottom = new Vector3(0, 0, board.CrowdZ - 0.8f);
            var tall = Vector3.Dot(top - bottom, up) / band / 2;
            cam.orthographicSize = Mathf.Max(board.ViewWidth / cam.aspect / 2, tall);
            cam.transform.position = (top + bottom) / 2 + up * (drop * 2 * cam.orthographicSize) - cam.transform.forward * 30;
        }

        /// <summary>
        /// Perspective framing is the design render's camera (art/blender world2.py, canvas WorldNew2): pitch 42, vertical
        /// fov 20, 41 back from a point 0.4 up and 1.0 nearer than the board's Focus. The HUD floats over the sky above the
        /// kitchen and the snow under the queue, as in the design. Wider or taller boards and wider screens back off to fit.
        /// </summary>
        void FramePerspective()
        {
            var k = Mathf.Max(1, board.ViewWidth / 7.2f, (board.StandZ - board.CrowdZ - BoardView.CrowdDrop + 3.2f) / 17.2f) * Mathf.Max(1, 900f / 1950f / cam.aspect);
            var rot = Quaternion.Euler(Pitch, Yaw, 0);
            cam.fieldOfView = Fov;
            cam.transform.SetPositionAndRotation(board.Root.TransformPoint(board.Focus + new Vector3(0, 0.4f, -1.0f)) - rot * Vector3.forward * (41 * k), rot);
        }

        void Update()
        {
            if (cam != null && Mathf.Abs(cam.aspect - lastAspect) > 0.001f)
            {
                lastAspect = cam.aspect;
                Frame();
            }
            // A truck drives on release; press and hold instead to see its road to the edge, and let go to cancel.
            if (pressed != null && Input.GetMouseButton(0) && Time.time - pressAt > HoldTime) { previewing = true; ShowRoad(pressed); }
            if (pressed != null && Input.GetMouseButtonUp(0))
            {
                var id = pressed;
                pressed = null;
                if (previewing) { previewing = false; HideRoad(); return; }
                Tap(id);
                if (board.Trucks.TryGetValue(id, out var tapped)) crowd.LookAt(tapped.position);
                return;
            }
            if (!Input.GetMouseButtonDown(0)) return;
            if (hud.Blocks(Input.mousePosition)) return;
            if (!Physics.Raycast(cam.ScreenPointToRay(Input.mousePosition), out var hit, 100)) return;
            if (hit.collider.name == "ExtraSlot") { ExtraTray(); return; }
            var person = hit.collider.GetComponentInChildren<Alive>();
            if (person != null) { person.Greet(); Feel.Play("happy", 1.2f, 0.5f); return; }
            if (!board.Trucks.ContainsKey(hit.collider.name)) return;
            pressed = hit.collider.name;
            pressAt = Time.time;
        }

        const float HoldTime = 0.3f;
        string pressed;
        bool previewing;
        float pressAt;
        readonly List<Transform> road = new();

        /// <summary>Dots along a parked-in truck's road to the lot edge: gold while clear, red where something is in the way.</summary>
        void ShowRoad(string id)
        {
            var t = Controller.Truck(id);
            if (t == null || t.Departed || t.BayIndex != null) return;
            var (dx, dy) = ParkingGrid.Delta(t.Facing);
            var n = 0;
            var clear = true;
            int x = t.X + dx, y = t.Y + dy;
            for (; x >= 0 && y >= 0 && x < Controller.Level.GridWidth && y < Controller.Level.GridHeight; x += dx, y += dy)
            {
                var stop = Controller.IsOccupied(x, y, id, Controller.Mate(id)?.Id) || Controller.GateClosed(x, y);
                Dot(n++, board.Cell(x, y), stop);
                if (stop) { clear = false; break; }
            }
            if (clear) Dot(n++, board.Cell(x, y), false); // out onto the ring road
            for (var i = n; i < road.Count; i++) road[i].gameObject.SetActive(false);
        }

        void Dot(int i, Vector3 at, bool stop)
        {
            while (road.Count <= i)
            {
                var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                BoardView.Kill(d.GetComponent<Collider>());
                road.Add(d.transform);
            }
            var dot = road[i];
            dot.SetParent(board.Root, false);
            dot.gameObject.SetActive(true);
            dot.localPosition = at + Vector3.up * 0.03f;
            dot.localScale = new Vector3(0.22f, 0.01f, 0.22f) * board.S * (1 + Mathf.Sin(Time.time * 8 - i) * 0.12f);
            BoardView.Paint(dot.gameObject, stop ? new Color32(0xFF, 0x4A, 0x4A, 255) : new Color32(0xFF, 0xD2, 0x3F, 255), 0.3f, 1.2f);
        }

        void HideRoad()
        {
            foreach (var d in road) if (d != null) d.gameObject.SetActive(false);
        }

        float lastAspect;
        int lastFree = 99;

        /// <summary>Tap a truck by id, exactly as a finger would.</summary>
        public TapResult Tap(string id)
        {
            if (Busy) return new TapResult { Reason = "busy" };
            var r = Controller.TapTruck(id);
            if (r.Ok && !counted) { counted = true; Analytics.LevelStart(LevelId, board.W.World.ToString().ToLowerInvariant()); }
            if (!r.Ok)
            {
                if (r.Reason != "busy") { Feel.Play("blocked"); Feel.Haptic(Feel.Buzz.Medium); }
                // A tied truck whose own road is clear is held back by its mate's: that one bumps.
                var stuck = Controller.Mate(id) is { } mate && Controller.OwnRoadClear(id) ? mate.Id : id;
                if (stuck != id && board.Trucks.TryGetValue(id, out var tied)) { StartCoroutine(Wiggle(tied)); hud.Float(tied.position + Vector3.up, "Tied! Clear both roads"); }
                if (r.Reason is "path_blocked" or "gate_closed" && board.Trucks.TryGetValue(stuck, out var t) && bumping.Add(t))
                {
                    ShowBlocked(t, Controller.Truck(stuck));
                }
                if (r.Reason == "bays_full" && board.Trucks.TryGetValue(id, out var f))
                    hud.Float(f.position + Vector3.up, Controller.Mate(id) != null && Controller.BayOccupied < Controller.BayCapacity ? "Tied pair needs 2 trays!" : "Trays full!");
                if (r.Reason == "ferry_away" && board.Trucks.TryGetValue(id, out var fy))
                {
                    StartCoroutine(Wiggle(fy));
                    hud.Float(fy.position + Vector3.up, $"Ferry's away! Back in {Controller.FerryBackIn}");
                }
                if (r.Reason is "snowed_in" or "flooded" && board.Trucks.TryGetValue(id, out var w))
                {
                    StartCoroutine(Wiggle(w));
                    hud.Float(w.position + Vector3.up, r.Reason == "flooded" ? "Tide is in!" : "Snowed in!");
                }
                if (r.Reason == "locked" && board.Trucks.TryGetValue(id, out var l))
                {
                    StartCoroutine(Wiggle(l));
                    hud.Float(l.position + Vector3.up, "Locked! Free its key");
                    if (board.Trucks.TryGetValue($"truck-{Controller.Truck(id).LockedBy - 1}", out var key)) StartCoroutine(Wiggle(key)); // point at the key truck
                }
                return r;
            }
            Feel.Play("tap");
            Feel.Haptic(Feel.Buzz.Light);
            var served = new List<Dish>();
            var results = new List<ServeResult>();
            foreach (var e in r.Events.Where(e => e.Type == GameEventType.Depart))
            {
                var dish = Controller.Truck(e.TruckId).Color;
                served.Add(dish);
                var (next, res) = Rules.Crowd.Serve(Crowd, dish);
                Crowd = next;
                results.Add(res);
            }
            departures.Add(served);
            StartCoroutine(Play(r.Events, results));
            return r;
        }

        IEnumerator Play(List<GameEvent> events, List<ServeResult> served)
        {
            running++;
            var s = 0;
            foreach (var e in events)
            {
                var t = board.Trucks[e.TruckId];
                switch (e.Type)
                {
                    case GameEventType.Park:
                        crowd.Watch(Controller.Truck(e.TruckId).Color, board.Root.TransformPoint(TraySpot(e.Bay, Controller.Truck(e.TruckId).Length)));
                        var i = events.IndexOf(e);
                        if (i + 1 < events.Count && events[i + 1].Type == GameEventType.Park)
                        {
                            // A tied pair: both set off together, the second a beat behind.
                            StartCoroutine(DriveToTray(t, Controller.Truck(e.TruckId), e.Bay));
                            yield return new WaitForSeconds(0.6f); // far enough behind that the two never overlap on the ring road
                            break;
                        }
                        yield return DriveToTray(t, Controller.Truck(e.TruckId), e.Bay);
                        Feel.Play("park");
                        break;
                    case GameEventType.Scoop:
                        yield return Scoop(t, e.Pile, e.Count);
                        break;
                    case GameEventType.Depart:
                        // Trucks released together leave one after another, so they never overlap on the road.
                        var gap = 0.8f - (Time.time - lastDepart);
                        if (gap > 0) yield return new WaitForSeconds(gap);
                        lastDepart = Time.time;
                        if (served[s].Match && served[s].Index < crowd.People.Count) // the served customer beams: mood up
                            hud.Float(crowd.People[served[s].Index].Root.position + new Vector3(-0.6f, 1.3f, 0), "+1", "love");
                        // Tips fly as coins from the served customer (or the truck) up to the coin counter.
                        hud.Coins(cam, served[s].Index < crowd.People.Count ? crowd.People[served[s].Index].Root.position + Vector3.up * 0.9f : t.position, served[s].Tip);
                        crowd.Serve(served[s]);
                        Stats.Add(Stats.Served);
                        Stats.Add(Stats.Dishes, Controller.Truck(e.TruckId).Capacity);
                        rush = served[s].Match ? rush + 1 : 0;
                        Stats.Max(Stats.Rush, rush);
                        var mult = 1f;
                        if (served[s].Match && !waiting.Contains(e.TruckId)) Chained(t, served[s].Tip, out mult);
                        else if (!served[s].Match) BreakChain();
                        Feel.Play("depart");
                        Feel.Play(served[s].Match ? "happy" : "sad", 1, 0.75f);
                        Feel.Haptic(served[s].Match ? Feel.Buzz.Light : Feel.Buzz.Medium);
                        if (served[s].Index > 0 && crowd.People.Count > 0)
                        {
                            // Someone was served before the front customer: they sulk and the crowd's mood drops.
                            crowd.Sulk();
                            hud.Float(crowd.People[0].Root.position + new Vector3(-0.75f, 1.3f, 0), served[s].SkippedVip ? "Skipped the line -2" : "Skipped the line -1", "sad");
                            hud.Mood(true);
                            hud.ShakeNext();
                        }
                        else if (served[s].Match) hud.Mood(false);
                        hud.Float(t.position + Vector3.up * 1.2f, (served[s].IsVip && served[s].Match ? $"VIP +{served[s].Tip}" : $"+{served[s].Tip}") + (mult > 1 ? $" ×{mult:0.#}" : ""));
                        s++;
                        board.Trucks.Remove(e.TruckId);
                        gone.Add(e.TruckId);
                        Rope.Cut(t); // a leaving truck breaks its tie
                        Wear(t, Controller.Truck(e.TruckId).Length);
                        StartCoroutine(DriveOff(t));
                        yield return new WaitForSeconds(0.15f);
                        break;
                }
            }
            running--;
            // Serving window: a full truck whose customer is not at the counter yet waits on its tray.
            foreach (var t in Controller.Trucks)
                if (t.BayIndex != null && t.Filled >= t.Capacity && waiting.Add(t.Id) && board.Trucks.TryGetValue(t.Id, out var tr))
                {
                    hud.Float(tr.position + Vector3.up * 2.2f, "Waiting for its customer");
                    if (Chain > 0 && worn == "sprinkles" && !waitForgiven) { waitForgiven = true; hud.Float(tr.position + Vector3.up * 2.9f, "Sprinkles: chain kept!", "love"); }
                    else BreakChain();
                }
            if (Controller.Phase == Phase.Won && !tipsBanked)
            {
                tipsBanked = true;
                Wallet.Earn(Rewards.WinCoins(Crowd.Tips + ChainBonus));
                MedalsBefore = Medals(Trails.Best(LevelId));
                if (!IsDaily) Trails.SetBest(LevelId, BestChain);
                Analytics.Coins(true, Crowd.Tips, "win", $"level_{LevelId:000}");
                Analytics.LevelWin(LevelId, Crowd.Tips);
                PlayerPrefs.SetInt(WinsKey, PlayerPrefs.GetInt(WinsKey) + 1);
                if (CrateProgress == 0) Rewards.AddCrate();
                if (HasNextLevel) PlayerPrefs.SetInt(BestKey, Mathf.Max(Best, LevelId + 1));
                if (IsDaily)
                {
                    var (paid, milestone) = Daily.Win(System.DateTime.Today);
                    if (paid > 0) hud.Combo(milestone != null ? $"{Daily.Streak(System.DateTime.Today)}-day streak! Bonus prize" : $"{Daily.Streak(System.DateTime.Today)}-day streak! +{paid}");
                }
                else if (Daily.LevelWon() is Wallet.Item got) hud.Combo(got == Wallet.Item.Hint ? "3 wins in a row: free Hint!" : "5 wins in a row: free Extra bay!");
                if (Stats.PayFestival() is { } fp) hud.Combo(fp.prize.Kind == Rewards.Kind.Coins ? $"Festival {fp.at} orders: +{fp.prize.Amount}" : $"Festival {fp.at} orders: mystery crate!");
                PlayerPrefs.Save(); // a win's coins, crate step and unlocked level must survive the app being killed
                if (Best > Menus.TutorialLevels) Ads.Start();
                crowd.Cheer();
                Feel.Play("win");
                Feel.Haptic(Feel.Buzz.Success);
            }
            if (Controller.Phase == Phase.Lost && !IsDaily) Daily.LevelLost();
            if (Controller.Phase == Phase.Lost) { Feel.Play("lose"); Feel.Haptic(Feel.Buzz.Error); Analytics.LevelFail(LevelId, Controller.Trucks.Count(t => !t.Departed)); }
        }

        /// <summary>The stands as the player sees them: the rules scoop at once, this only when the truck reaches the stand.</summary>
        public List<List<Dish>> Shown { get; private set; } = new();

        readonly Dictionary<string, int> fill = new();

        const float DriveSpeed = 7.5f;
        float lastDepart = -10;

        /// <summary>
        /// The worn trail on a moving truck (it was bought, so it always shows); the clean chain heats it.
        /// </summary>
        void Wear(Transform t, int length)
        {
            if (!t.TryGetComponent<Trail>(out var trail)) trail = t.gameObject.AddComponent<Trail>();
            (trail.Id, trail.Gold, trail.Length) = (worn, Trails.Gold(worn), length);
            trail.Heat = Mathf.Clamp01((float)(Chain - Targets[0]) / Mathf.Max(1, Targets[2] - Targets[0]));
            trail.Blaze = Chain >= Targets[2];
        }

        /// <summary>
        /// Drive out of the lot along the truck's facing onto the ring road, round the ring to the top road, along it to
        /// the tray, and in. Corners are rounded so the truck steers through them.
        /// </summary>
        IEnumerator DriveToTray(Transform t, TruckState truck, int bay)
        {
            Rope.Cut(t); // a tied pair's job is done once it sets off; a rope between two moving trucks only tangles
            Wear(t, truck.Length); // the worn trail shows from the first drive out of the lot
            float rx = board.RingX, rz = board.RingZ;
            var (dx, dy) = ParkingGrid.Delta(truck.Facing);
            var p = t.position;
            var exit = dx != 0 ? new Vector3(dx * rx, 0, p.z) : new Vector3(p.x, 0, -dy * rz);
            var tray = TraySpot(bay, truck.Length);
            var pts = new List<Vector3> { p, exit };
            if (dy > 0) // out the bottom: round whichever side is nearer
            {
                var sx = p.x != 0 ? Mathf.Sign(p.x) : tray.x < 0 ? -1 : 1;
                pts.Add(new Vector3(sx * rx, 0, -rz));
                pts.Add(new Vector3(sx * rx, 0, rz));
            }
            else if (dx != 0) pts.Add(new Vector3(dx * rx, 0, rz));
            pts.Add(new Vector3(tray.x, 0, rz));
            pts.Add(tray);
            var route = board.Route(pts.Skip(1).ToList());
            yield return Drive(t, pts, DriveSpeed, BoardView.ParkedScale(truck.Length));
            if (route != null) Destroy(route.gameObject);
        }

        /// <summary>Where a parked truck's front sits on its tray, so the whole body lies on the tray.</summary>
        Vector3 TraySpot(int bay, int length) =>
            board.TrayPos(bay, board.TraySlots) + new Vector3(0, 0.09f, (length - 1) * 0.5f * BoardView.ParkedScale(length));

        /// <summary>Back out of the tray onto the top road, swinging the tail round, then drive off the nearer side.</summary>
        IEnumerator DriveOff(Transform t)
        {
            var rz = board.RingZ;
            var p = t.position;
            var side = p.x <= 0 ? -1 : 1;
            yield return Drive(t, new List<Vector3> { p, new(p.x, 0, rz + 0.25f), new(p.x - side * 0.6f, 0, rz) }, 3.5f, reverse: true);
            if (t == null) yield break;
            yield return Drive(t, new List<Vector3> { t.position, new(side * (board.ViewWidth / 2 + 2), 0, rz) }, DriveSpeed);
            if (t != null) Destroy(t.gameObject);
        }

        /// <summary>
        /// Follow a path at road speed: speed up, brake at the end, steer toward the road ahead, lean into turns and
        /// bounce a little on the suspension. Reverse keeps the nose pointing back along the path.
        /// </summary>
        static IEnumerator Drive(Transform t, List<Vector3> corners, float speed, float scaleTo = -1, bool reverse = false)
        {
            var path = Rounded(corners, 0.45f);
            var len = new float[path.Count];
            for (var i = 1; i < path.Count; i++) len[i] = len[i - 1] + Vector3.Distance(path[i - 1], path[i]);
            var total = len[^1];
            if (total < 1e-3f) yield break;
            const float accel = 22f;
            var scale0 = t.localScale.x;
            float d = 0, v = 0, roll = 0;
            var yaw = t.eulerAngles.y;
            var seg = 1;
            var wheels = TrailShow.Wheels(t.gameObject);
            if (!reverse) Feel.Play("drive", Random.Range(0.95f, 1.08f), 0.6f); // whoosh as it pulls away
            while (d < total && t != null)
            {
                var dt = Time.deltaTime;
                v = Mathf.MoveTowards(v, Mathf.Min(speed, Mathf.Sqrt(2 * accel * (total - d)) + 0.6f), accel * dt);
                var was = d;
                d = Mathf.Min(total, d + v * dt);
                foreach (var w in wheels) // roll: 0.14 is the tyre radius in model units
                    w.Rotate(t.right, (reverse ? -1 : 1) * (d - was) / (0.14f * t.lossyScale.x) * Mathf.Rad2Deg, Space.World);
                while (seg < path.Count - 1 && len[seg] < d) seg++;
                var a = path[seg - 1];
                var b = path[seg];
                var k = (d - len[seg - 1]) / Mathf.Max(1e-4f, len[seg] - len[seg - 1]);
                var dir = reverse ? a - b : b - a;
                var want = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                var before = yaw;
                yaw = Mathf.LerpAngle(yaw, want, 1 - Mathf.Exp(-16 * dt));
                roll = Mathf.Lerp(roll, Mathf.Clamp(Mathf.DeltaAngle(before, yaw) / Mathf.Max(dt, 1e-4f) * -0.03f, -9, 9), 1 - Mathf.Exp(-10 * dt));
                t.SetPositionAndRotation(Vector3.Lerp(a, b, k) + Vector3.up * (Mathf.Abs(Mathf.Sin(d * 9)) * 0.02f),
                    Quaternion.Euler(0, yaw, roll));
                if (scaleTo > 0) t.localScale = Vector3.one * Mathf.Lerp(scale0, scaleTo, Mathf.InverseLerp(total - 1.2f, total, d));
                yield return null;
            }
            if (t == null) yield break;
            t.SetPositionAndRotation(path[^1], Quaternion.Euler(0, Mathf.Round(yaw / 90) * 90, 0));
        }

        /// <summary>Replace each inner corner with a short curve.</summary>
        static List<Vector3> Rounded(List<Vector3> pts, float r)
        {
            var clean = new List<Vector3> { pts[0] };
            foreach (var p in pts.Skip(1))
                if ((p - clean[^1]).sqrMagnitude > 1e-4f) clean.Add(p);
            var outp = new List<Vector3> { clean[0] };
            for (var i = 1; i < clean.Count - 1; i++)
            {
                var a = clean[i - 1];
                var c = clean[i];
                var b = clean[i + 1];
                var ra = Mathf.Min(r, Vector3.Distance(a, c) / 2);
                var rb = Mathf.Min(r, Vector3.Distance(c, b) / 2);
                var p0 = c + (a - c).normalized * ra;
                var p2 = c + (b - c).normalized * rb;
                for (var s = 0; s <= 6; s++)
                {
                    var u = s / 6f;
                    outp.Add((1 - u) * (1 - u) * p0 + 2 * (1 - u) * u * c + u * u * p2);
                }
            }
            outp.Add(clean[^1]);
            return outp;
        }

        IEnumerator Scoop(Transform truck, int pile, int count)
        {
            var dishes = board.StandDishes[pile];
            var take = dishes.Take(count).ToList();
            dishes.RemoveRange(0, take.Count);
            board.Belts[pile].Kick();
            Shown[pile].RemoveRange(0, Mathf.Min(count, Shown[pile].Count));
            for (var i = 0; i < take.Count; i++)
            {
                var d = take[i];
                d.SetParent(board.Root, true);
                StartCoroutine(FlyIn(d, truck, i * 0.06f));
            }
            for (var i = 0; i < dishes.Count; i++)
            {
                if (i < BoardView.OnBelt && !dishes[i].gameObject.activeSelf)
                    dishes[i].position = board.HatchPos(pile); // a new serving slides out of the kitchen
                dishes[i].gameObject.SetActive(i < BoardView.OnBelt);
                StartCoroutine(Tween.Move(dishes[i], dishes[i].parent.InverseTransformPoint(board.StepPos(pile, i)), 0.35f));
            }
            yield return new WaitForSeconds(0.3f + take.Count * 0.06f);
            if (truck != null) hud.Float(truck.position + Vector3.up * 0.8f, $"+{take.Count}");
            StartCoroutine(Tween.Hop(truck, 0.15f, 0.15f));
        }

        IEnumerator FlyIn(Transform d, Transform truck, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (truck == null) { Destroy(d.gameObject); yield break; }
            yield return Tween.Move(d, truck.position + Vector3.up * 0.9f, 0.3f, 0.8f);
            Destroy(d.gameObject);
            Feel.Play("clink", Feel.Pentatonic(fill.TryGetValue(truck != null ? truck.name : "", out var f0) ? f0 : 0), 0.7f); // climbs a scale as the truck fills
            if (truck != null && fill.TryGetValue(truck.name, out var n)) board.SetFill(truck.name, fill[truck.name] = n + 1); // a bead lights as the serving lands
        }

        /// <summary>
        /// A blocked tap: the truck lurches forward until it bumps whatever is in its way, a puff pops at the contact,
        /// the truck it hit jolts, and it rolls back. The motion itself shows which truck must move first.
        /// </summary>
        void ShowBlocked(Transform t, TruckState truck)
        {
            var taken = new Dictionary<(int, int), string>();
            foreach (var b in Controller.Level.Blockers) taken[(b.X, b.Y)] = null;
            foreach (var tr in Controller.Tractors) taken[(tr.X, tr.Y)] = null;
            foreach (var g in Controller.Level.Gates)
                if (Controller.GateClosed(g.X, g.Y)) taken[(g.X, g.Y)] = null;
            foreach (var o in Controller.Trucks)
                if (o.Id != truck.Id && o.Id != Controller.Mate(truck.Id)?.Id && !o.Departed && o.BayIndex == null)
                    foreach (var c in ParkingGrid.Cells(o.X, o.Y, o.Facing, o.Length)) taken[c] = o.Id;
            var (dx, dy) = ParkingGrid.Delta(truck.Facing);
            int gap = 0, x = truck.X + dx, y = truck.Y + dy;
            string who = null;
            for (; x >= 0 && y >= 0 && x < Controller.Level.GridWidth && y < Controller.Level.GridHeight; x += dx, y += dy, gap++)
                if (taken.TryGetValue((x, y), out who)) break;
            board.Trucks.TryGetValue(who ?? "", out var blocker);
            StartCoroutine(Bump(t, new Vector3(dx, 0, -dy), gap * board.S + 0.2f * board.S, blocker, // nose into it a little; the hit truck jolts away
                board.Cell(truck.X, truck.Y) + new Vector3(dx, 0, -dy) * (gap + 0.5f) * board.S));
        }

        IEnumerator Bump(Transform t, Vector3 dir, float dist, Transform blocker, Vector3 contact)
        {
            var p = t.localPosition;
            var dur = Mathf.Clamp(dist / (9f * board.S), 0.06f, 0.22f);
            for (float e = 0; e < dur; e += Time.deltaTime) // accelerate into it
            {
                if (t == null) { bumping.Remove(t); yield break; }
                var k = e / dur;
                t.localPosition = p + dir * dist * k * k;
                yield return null;
            }
            if (t == null) { bumping.Remove(t); yield break; }
            t.localPosition = p + dir * dist;
            Feel.Play("bump", 1, 0.9f);
            crowd.Gasp();
            Puff(contact + Vector3.up * 0.45f * board.S, dir);
            if (blocker != null && !bumping.Contains(blocker)) StartCoroutine(Jolt(blocker, dir));
            var s0 = t.localScale;
            for (float e = 0; e < 0.32f; e += Time.deltaTime) // squash on impact, then roll back with a little settle
            {
                if (t == null) { bumping.Remove(t); yield break; }
                var k = e / 0.32f;
                t.localPosition = p + dir * dist * (1 - Tween.Ease(k)) - dir * (0.08f * board.S * Mathf.Sin(k * Mathf.PI));
                t.localScale = new Vector3(s0.x * (1 + 0.08f * Mathf.Sin(k * Mathf.PI)), s0.y * (1 - 0.1f * Mathf.Sin(k * Mathf.PI)), s0.z);
                yield return null;
            }
            t.localPosition = p;
            t.localScale = s0;
            bumping.Remove(t);
        }

        IEnumerator Jolt(Transform t, Vector3 dir)
        {
            var p = t.localPosition;
            var r = t.localRotation;
            for (float e = 0; e < 0.4f && t != null; e += Time.deltaTime)
            {
                var k = e / 0.4f;
                var w = Mathf.Sin(k * Mathf.PI * 3) * (1 - k);
                t.localPosition = p + dir * (0.16f * board.S * w) + Vector3.up * (0.06f * board.S * Mathf.Abs(w));
                t.localRotation = r * Quaternion.Euler(0, 0, 6 * w);
                yield return null;
            }
            if (t == null) yield break;
            t.localPosition = p;
            t.localRotation = r;
        }

        /// <summary>A small cartoon dust puff where two trucks touch.</summary>
        void Puff(Vector3 at, Vector3 dir)
        {
            var side = Vector3.Cross(dir, Vector3.up);
            for (var i = 0; i < 7; i++)
            {
                var a = i / 7f * Mathf.PI * 2;
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(board.Root, false);
                go.transform.localPosition = at;
                BoardView.Paint(go, new Color32(0xFF, 0xFF, 0xFF, 255), 0.5f, 0.1f);
                var to = at + (side * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a) * 0.7f - dir * 0.3f) * 0.55f * board.S;
                StartCoroutine(PuffBit(go.transform, at, to, (0.22f + 0.06f * (i % 3)) * board.S));
            }
        }

        static IEnumerator PuffBit(Transform t, Vector3 from, Vector3 to, float size)
        {
            for (float e = 0; e < 0.4f; e += Time.deltaTime)
            {
                var k = e / 0.4f;
                t.localPosition = Vector3.Lerp(from, to, 1 - (1 - k) * (1 - k));
                t.localScale = Vector3.one * size * Mathf.Sin(Mathf.Min(1, k * 1.6f) * Mathf.PI * 0.5f) * (1 - k * k);
                yield return null;
            }
            Destroy(t.gameObject);
        }

        static IEnumerator Wiggle(Transform t)
        {
            var r = t.localRotation;
            for (var i = 0; i < 6 && t != null; i++)
            {
                t.localRotation = r * Quaternion.Euler(0, i % 2 == 0 ? 7 : -7, 0);
                yield return new WaitForSeconds(0.05f);
            }
            if (t != null) t.localRotation = r;
        }

        static IEnumerator Scale(Transform t, float to, float dur)
        {
            var from = t.localScale.x;
            for (float e = 0; e < dur; e += Time.deltaTime)
            {
                t.localScale = Vector3.one * Mathf.Lerp(from, to, e / dur);
                yield return null;
            }
            t.localScale = Vector3.one * to;
        }

        int undos; // free undos used this level
        public int UndoCredit; // undos paid for (coins or an ad), past the free ones
        public int UndosLeft => Mathf.Max(0, GameHud.FreeUndos - undos);

        public void Undo()
        {
            if (Busy || !Controller.CanUndo) return;
            if (UndosLeft == 0 && UndoCredit == 0) { hud.OfferBuy(null, () => { }, () => UndoCredit++); return; } // bought undos wait on the button, the next tap uses one
            if (!TakeBack()) return;
            if (UndosLeft > 0) undos++; else UndoCredit--;
            Stats.Add(Stats.Undos);
            Analytics.Booster("undo");
            Rebuild();
        }

        /// <summary>One move back, without counting it against the level's undos.</summary>
        bool TakeBack()
        {
            var trayOut = !Controller.ExtraBayAvailable;
            if (!Controller.Undo()) return false;
            BreakChain();
            if (trayOut && Controller.ExtraBayAvailable) Wallet.Give(Wallet.Item.Tray); // undoing the extra tray gives it back
            departures.RemoveAt(departures.Count - 1);
            Crowd = Rules.Crowd.Replay(crowdStart, departures.SelectMany(d => d));
            return true;
        }

        public const int ContinueMoves = 3;
        public bool CanContinue => !continued && Controller.Phase == Phase.Lost && Controller.CanUndo;

        /// <summary>The lose screen's continue: a rewarded ad takes back the last few moves, free, once a level.</summary>
        public void Continue()
        {
            if (Busy || !CanContinue) return;
            Ads.ShowRewarded("continue", ok =>
            {
                if (!ok || !CanContinue) return;
                continued = true;
                for (var k = 0; k < ContinueMoves && Controller.CanUndo; k++) TakeBack();
                Analytics.Booster("continue");
                Rebuild();
            });
        }

        public void ExtraTray()
        {
            if (Busy || !Controller.ExtraBayAvailable || Controller.Phase != Phase.Playing) return;
            if (Wallet.Owned(Wallet.Item.Tray) == 0) { hud.OfferBuy(Wallet.Item.Tray, ExtraTray); return; }
            if (!Controller.UseExtraBay()) return;
            Wallet.Use(Wallet.Item.Tray);
            Analytics.Booster("tray");
            departures.Add(new List<Dish>());
            Rebuild();
        }

        public void Hint()
        {
            if (Busy || Controller.Phase != Phase.Playing) return;
            if (Wallet.Owned(Wallet.Item.Hint) == 0) { hud.OfferBuy(Wallet.Item.Hint, Hint); return; }
            var line = Solver.HintLine(Controller, Crowd);
            if (line == null || line.Count == 0) return;
            Wallet.Use(Wallet.Item.Hint);
            Analytics.Booster("hint");
            if (board.Trucks.TryGetValue(line[0], out var t)) StartCoroutine(Tween.Hop(t, 0.35f, 0.25f, 3));
        }

        void LateUpdate()
        {
            if (Controller == null || board == null) return;
            board.Tide(Controller.TideIn);
            // The dishes a truck would scoop next pulse, so the front of each stand reads at a glance.
            var cols = Shown;
            for (var k = 0; k < board.StandDishes.Count && k < cols.Count; k++)
            {
                var list = board.StandDishes[k];
                for (var i = 0; i < list.Count; i++)
                {
                    var next = i < cols[k].Count && cols[k][i] == cols[k][0] && cols[k].Take(i + 1).All(d => d == cols[k][0]);
                    list[i].localScale = Vector3.one * BoardView.DishScale(i) * (next ? 1.08f + Mathf.Sin(Time.time * 5 + k) * 0.05f : 1f);
                }
                board.Cloches[k].SetActive(list.Count > BoardView.OnBelt);
            }
            foreach (var (id, cap) in board.Snow)
                if (cap != null) cap.SetActive(Controller.Truck(id).Frozen > Controller.Exits);
            foreach (var (id, lk) in board.Locks)
            {
                if (lk == null) continue;
                // Floats over the roof and turns, like the key that opens it.
                lk.transform.rotation = Quaternion.Euler(0, Time.time * 90, 0);
                lk.transform.localPosition = new Vector3(0, 1.3f + Mathf.Sin(Time.time * 3 + 1.5f) * 0.08f, lk.transform.localPosition.z);
                if (lk.activeSelf != Controller.IsLocked(id))
                {
                    lk.SetActive(!lk.activeSelf);
                    if (!lk.activeSelf) { Feel.Play("tap"); hud.Float(lk.transform.position + Vector3.up * 0.5f, "Unlocked!"); }
                }
            }
            for (var i = 0; i < board.Tractors.Count; i++)
            {
                // Rolls to its new cell after each departure, and turns round at the edge.
                var (x, y, f) = Controller.Tractors[i];
                var tr = board.Tractors[i];
                tr.localPosition = Vector3.MoveTowards(tr.localPosition, board.Cell(x, y), Time.deltaTime * 2.2f * board.S);
                tr.localRotation = Quaternion.RotateTowards(tr.localRotation, BoardView.Facing(f), Time.deltaTime * 360);
            }
            if (board.Ferry != null)
            {
                // Sails off down the water once two are aboard, and is back at the slip after two road exits.
                var away = Controller.FerryBackIn > 0;
                var to = away ? board.FerryDock + new Vector3(0, 0, -(board.RingZ + 9)) : board.FerryDock;
                board.Ferry.localPosition = Vector3.MoveTowards(board.Ferry.localPosition, to, Time.deltaTime * 4) + Vector3.up * (Mathf.Sin(Time.time * 2) * 0.002f);
                for (var k = 0; k < board.FerryDeck.Count; k++) board.FerryDeck[k].SetActive(away || k < Controller.FerryLoad);
            }
            foreach (var (id, key) in board.Keys)
                if (key != null)
                {
                    key.transform.rotation = Quaternion.Euler(0, Time.time * 90, 0);
                    key.transform.localPosition = new Vector3(0, 1.5f + Mathf.Sin(Time.time * 3) * 0.08f, key.transform.localPosition.z);
                    key.SetActive(Controller.Truck(id).BayIndex == null && !Controller.Truck(id).Departed);
                }
            // Trays warn: the last free one glows amber, and when all are full they all pulse red.
            var used = new bool[board.Trays.Count];
            foreach (var t in Controller.Trucks) if (t.BayIndex is int bi && bi < used.Length) used[bi] = true;
            var free = used.Count(u => !u);
            var pulse = 1 + Mathf.Sin(Time.time * 7) * 0.04f;
            for (var i = 0; i < used.Length; i++)
            {
                board.TrayAmber[i].SetActive(free == 1 && !used[i] && Controller.Phase == Phase.Playing);
                board.TrayRed[i].SetActive(free == 0 && Controller.Phase == Phase.Playing);
                board.TrayRed[i].transform.localScale = new Vector3(0.8f * pulse, 0.004f, 1.26f * pulse);
                board.BayLit[i].SetActive(used[i]); // a truck is filling here
            }
            if (free == 1 && lastFree > 1 && used.Length > 1 && board.Trays.Count > 0)
                hud.Float(board.Root.TransformPoint(board.TrayPos(System.Array.IndexOf(used, false), board.TraySlots)) + Vector3.up, "Last tray!");
            lastFree = free;
            foreach (var ((gx, gy), arm) in board.Gates) // open barriers swing up
                arm.localRotation = Quaternion.Slerp(arm.localRotation, Quaternion.Euler(0, 0, Controller.GateClosed(gx, gy) ? 0 : 80), Time.deltaTime * 6);
            foreach (var (id, tarp) in board.Tarps)
            {
                var hide = Controller.IsHidden(id);
                if (tarp == null || tarp.activeSelf == hide) continue;
                tarp.SetActive(hide); // undo can cover it again
                if (board.Bodies.TryGetValue(id, out var body)) foreach (var r in body) r.enabled = !hide;
                if (hide) continue;
                var at = tarp.transform.position + Vector3.up * 0.6f * board.S;
                for (var k = 0; k < 6; k++) Fx.Emit(at, Random.insideUnitSphere * 0.6f + Vector3.up * 0.5f, 0.22f * board.S, new Color(0.62f, 0.6f, 0.72f), 0.5f);
                Feel.Play("happy", 1.3f, 0.5f);
                if (board.Trucks.TryGetValue(id, out var shown)) StartCoroutine(Wiggle(shown));
            }
            // Tutorial hand on the first levels: after a short wait with no tap, point at the truck the hint would play.
            if (LevelId > GuideLevels || Busy || pressed != null || Controller.Phase != Phase.Playing || hud.Menus.Open) { Guide = null; idleAt = Time.time; }
            else if (Guide == null && Time.time - idleAt > (LevelId == 1 ? 0.6f : 4f))
            {
                Guide = Solver.HintLine(Controller, Crowd)?.FirstOrDefault() ?? "";
                // Where that truck will park: tap it on a copy of the game (it may fill and leave in the same step, so read the Park event).
                var park = Guide != "" ? Controller.Clone().TapTruck(Guide).Events.FirstOrDefault(e => e.Type == GameEventType.Park) : default;
                GuideTray = park.TruckId != null ? board.Root.TransformPoint(board.TrayPos(park.Bay, board.TraySlots)) : null;
            }
            hud.Refresh(this, cam, board, crowd);
        }

        const int GuideLevels = 3;
        float idleAt;
        /// <summary>Truck the tutorial hand points at; null while waiting, "" when there is nothing to show.</summary>
        public string Guide { get; private set; }
        /// <summary>World position of the tray the guided truck will park on, if it parks.</summary>
        public Vector3? GuideTray { get; private set; }
    }
}
