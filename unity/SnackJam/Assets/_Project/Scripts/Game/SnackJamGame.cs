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
        const string TipsKey = "snackjam.tips";

        public int LevelId { get; private set; }
        public GameController Controller { get; private set; }
        public CrowdState Crowd { get; private set; }
        public bool Busy => running > 0;
        public int TotalTips => PlayerPrefs.GetInt(TipsKey);
        public int CrateProgress => PlayerPrefs.GetInt(WinsKey) % 3;
        public bool HasNextLevel => LevelId < Levels.All()[^1];
        public GameHud Hud => hud;
        const string WinsKey = "snackjam.wins";
        const int HintsPerLevel = 3;
        GameHud hud;
        Light pool, queueLight, moon;
        ColorAdjustments grade;
        WhiteBalance balance;
        readonly HashSet<Transform> bumping = new(); // trucks mid-bump ignore more blocked taps
        Bloom bloomFx;
        Vignette vignette;
        int hintsLeft;

        Camera cam;
        BoardView board;
        CrowdQueue crowd;
        CrowdState crowdStart;
        readonly List<List<Dish>> departures = new();
        readonly HashSet<string> gone = new();
        readonly HashSet<string> waiting = new();
        int running;
        bool tipsBanked;

        void Start()
        {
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
                OnRetry = () => Load(LevelId),
                OnCta = () =>
                {
                    if (Controller.Phase == Phase.Lost) Undo();
                    else Load(HasNextLevel ? LevelId + 1 : LevelId);
                },
            };
            if (!PlayerPrefs.HasKey(BestKey)) PlayerPrefs.SetInt(BestKey, Best); // keep progress from saves made before Best existed
            Load(Best);
            // New players go straight into level 1; once the tutorial levels are beaten the app opens on Home.
            if (Best > Menus.TutorialLevels) hud.Menus.ShowHome();
        }

        /// <summary>Highest unlocked level: the one after the best win (older saves: the last level played).</summary>
        public int Best
        {
            get
            {
                var ids = Levels.All();
                return Mathf.Clamp(PlayerPrefs.GetInt(BestKey, PlayerPrefs.GetInt(LevelKey, ids[0])), ids[0], ids[^1]);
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
            StopAllCoroutines();
            running = 0;
            LevelId = id;
            PlayerPrefs.SetInt(LevelKey, id);
            hud.Menus.Hide();
            var level = Levels.Load(id);
            Controller = GameController.FromLevel(level);
            crowdStart = Rules.Crowd.Start(level.Trucks.Select(t => t.Color), level.Id);
            Crowd = crowdStart;
            departures.Clear();
            tipsBanked = false;
            hintsLeft = HintsPerLevel;
            Rebuild();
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
                board.W.World switch { World.Snow => 1, World.Beach => 2, _ => board.W.Day ? 0 : 3 });
            // Blender: area light 7 up, 1.4 in front of the trays; scale with the board so big levels stay lit.
            var reach = Mathf.Max(7f, board.ViewWidth * 1.15f);
            pool.transform.position = new Vector3(0, reach, board.TrayZ - 1.2f);
            var day = board.W.Day;
            pool.intensity = (day ? 0.3f : 1.05f) * reach * reach; // URP lights fall off with distance squared
            // Day worlds: a real sun with shadows and a bright sky instead of the night's moon and lamp pool.
            cam.backgroundColor = board.W.Sky;
            // Day: a warm low sun from the upper left with firm soft shadows, cool sky light filling the shadows, so
            // things separate from the ground and read as a lit toy diorama rather than a flat white plane.
            moon.color = day ? new Color(1f, 0.88f, 0.72f) : new Color(0.78f, 0.84f, 1f);
            moon.intensity = day ? 1.2f : 0.35f;
            moon.shadows = day ? LightShadows.Soft : LightShadows.None;
            moon.shadowStrength = 0.8f;
            moon.transform.rotation = day ? Quaternion.Euler(48, 145, 0) : Quaternion.Euler(52, 150, 0);
            if (day)
            {
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = board.W.World == World.Snow ? new Color(0.5f, 0.6f, 0.82f) : new Color(0.62f, 0.66f, 0.8f);
                RenderSettings.ambientEquatorColor = new Color(0.52f, 0.5f, 0.55f);
                RenderSettings.ambientGroundColor = new Color(0.32f, 0.3f, 0.36f);
            }
            else
            {
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.36f, 0.33f, 0.44f); // night: lifted a little so the lot and queue read
            }
            grade.postExposure.Override(board.W.World switch { World.Snow => -0.55f, World.Beach => -0.4f, World.Park => -0.3f, _ => 0.55f });
            bloomFx.threshold.Override(day ? 1.4f : 1.0f);
            grade.saturation.Override(day ? 14f : 4f);
            grade.contrast.Override(day ? 14f : 4f);
            balance.temperature.Override(board.W.World switch { World.Beach => 2f, World.Snow => 4f, _ => 0f });
            if (board.W.World == World.Beach) grade.saturation.Override(4f); // sand and sun are warm already
            vignette.intensity.Override(day ? 0.3f : 0.32f);
            queueLight.transform.position = new Vector3(0, 5, board.CrowdZ - 1.8f);
            queueLight.intensity = (day ? 0.45f : 0.8f) * 30f;
            crowd.Reset(Crowd);
            Feel.Music(board.W.World switch { World.Snow => 1, World.Beach => 2, _ => board.W.Day ? 3 : 0 });
            // Customers keep one on-screen size: frame, measure how tall a metre at the queue is on screen, grow the
            // queue to the target (capped so the line still fits the width), then frame again around it.
            crowdScale = 1;
            crowd.SetScale(1);
            Frame();
            var q = board.Root.TransformPoint(new Vector3(0, 0, board.CrowdZ));
            var metre = (cam.WorldToScreenPoint(q + Vector3.up).y - cam.WorldToScreenPoint(q).y) / cam.pixelHeight;
            // The queue is nearer the camera than the lot, so less ground is visible across there: measure it, and keep
            // the line plus the NEXT bubble on the left and the last order bubble on the right inside the screen.
            var ground = new Plane(Vector3.up, board.Root.position);
            var sy = cam.WorldToViewportPoint(q).y;
            var l = cam.ViewportPointToRay(new Vector3(0, sy, 0));
            var rr = cam.ViewportPointToRay(new Vector3(1, sy, 0));
            var across = ground.Raycast(l, out var dl) && ground.Raycast(rr, out var dr) ? Vector3.Distance(l.GetPoint(dl), rr.GetPoint(dr)) : board.ViewWidth;
            crowdScale = Mathf.Clamp(QueueMetre / Mathf.Max(metre, 0.01f), 1, Mathf.Min(1.6f, (across - 2.6f) / CrowdQueue.Span));
            crowd.SetScale(crowdScale);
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
        /// Perspective framing: back the camera off until the lot, kitchen and queue fit the band between the HUD bars,
        /// then slide it so that content is centred in the band.
        /// </summary>
        void FramePerspective()
        {
            // The band between the HUD bars, in viewport units, from the real safe area (notch, home bar).
            // Camera pixels, not Screen: captures render into a texture of their own size.
            float pw = cam.pixelWidth, ph = cam.pixelHeight;
            var u = pw / 390f; // HUD reference units to pixels
            var sa = cam.targetTexture == null ? Screen.safeArea : new Rect(0, 0, pw, ph);
            var bandTop = 1 - ((ph - sa.yMax) + 10 * u + 40 * u) / ph;
            var bandBottom = (Mathf.Max(18 * u, sa.y + 4 * u) + 58 * u) / ph;
            cam.fieldOfView = Fov;
            // The lot and its road fill the width; the conveyors' far ends and the queue's feet bound the height.
            var pts = new[]
            {
                new Vector3(0, 0.5f, board.StandZ + 1.45f), new Vector3(0, 1.3f, board.StandZ + 1.8f), // conveyor ends, stall roofs
                new Vector3(-2.2f * crowdScale, 0, board.CrowdZ - 0.75f * crowdScale), new Vector3(2.2f * crowdScale, 0, board.CrowdZ - 0.75f * crowdScale),
                new Vector3(0, 1.35f * crowdScale, board.CrowdZ), // queue rope and feet, heads
                // the whole ring road, and the row of conveyors
                new Vector3(-board.RingX - 0.4f, 0, board.LotBottom - BoardView.Ring), new Vector3(board.RingX + 0.4f, 0, board.LotBottom - BoardView.Ring),
                new Vector3(-board.RingX - 0.4f, 0, board.RingZ), new Vector3(board.RingX + 0.4f, 0, board.RingZ),
                board.Stands[0].position + new Vector3(-0.45f, 0, 0), board.Stands[^1].position + new Vector3(0.45f, 0, 0),
            };
            // Tilt: start at Pitch (truck sides show) and steepen a degree at a time until the scene fills the band's
            // height. The lot is bound by the screen width, so at a low tilt the spare height would be empty bands;
            // steeper, the lot and kitchen stand taller on screen and use it.
            var band = bandTop - bandBottom;
            for (var pitch = Pitch; pitch <= 64; pitch += 1)
            {
                cam.transform.rotation = Quaternion.Euler(pitch, Yaw, 0);
                if (Fit(pts, bandTop, bandBottom) >= band * 0.97f) break;
            }
        }

        /// <summary>Backs the camera off until <paramref name="pts"/> fit the band, centred; returns their height (viewport).</summary>
        float Fit(Vector3[] pts, float bandTop, float bandBottom)
        {
            var centre = Vector3.zero;
            foreach (var p in pts) centre += p / pts.Length;
            var f = cam.transform.forward;
            float lo = 2, hi = 200;
            for (var it = 0; it < 30; it++)
            {
                var d = (lo + hi) / 2;
                cam.transform.position = centre - f * d;
                // re-centre within the band at this distance
                for (var k = 0; k < 3; k++)
                {
                    float x0 = 1, x1 = 0, y0 = 1, y1 = 0;
                    foreach (var p in pts)
                    {
                        var v = cam.WorldToViewportPoint(p);
                        x0 = Mathf.Min(x0, v.x); x1 = Mathf.Max(x1, v.x); y0 = Mathf.Min(y0, v.y); y1 = Mathf.Max(y1, v.y);
                    }
                    var dx = (0.5f - (x0 + x1) / 2) * 2 * d * Mathf.Tan(Fov * Mathf.Deg2Rad / 2) * cam.aspect;
                    var dy = ((bandTop + bandBottom) / 2 - (y0 + y1) / 2) * 2 * d * Mathf.Tan(Fov * Mathf.Deg2Rad / 2);
                    cam.transform.position -= cam.transform.right * dx + cam.transform.up * dy;
                }
                var fits = true;
                foreach (var p in pts)
                {
                    var v = cam.WorldToViewportPoint(p);
                    fits &= v.x >= 0.01f && v.x <= 0.99f && v.y >= bandBottom && v.y <= bandTop;
                }
                if (fits) hi = d; else lo = d;
            }
            cam.transform.position = centre - f * hi;
            float lo0 = 1, hi0 = 0;
            for (var k = 0; k < 3; k++)
            {
                float x0 = 1, x1 = 0, y0 = 1, y1 = 0;
                foreach (var p in pts)
                {
                    var v = cam.WorldToViewportPoint(p);
                    x0 = Mathf.Min(x0, v.x); x1 = Mathf.Max(x1, v.x); y0 = Mathf.Min(y0, v.y); y1 = Mathf.Max(y1, v.y);
                }
                var t = 2 * hi * Mathf.Tan(Fov * Mathf.Deg2Rad / 2);
                cam.transform.position -= cam.transform.right * ((0.5f - (x0 + x1) / 2) * t * cam.aspect) + cam.transform.up * (((bandTop + bandBottom) / 2 - (y0 + y1) / 2) * t);
                lo0 = y0; hi0 = y1;
            }
            return hi0 - lo0;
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
                var stop = Controller.Trucks.Any(o => o.Id != id && !o.Departed && o.BayIndex == null && ParkingGrid.Cells(o.X, o.Y, o.Facing, o.Length).Contains((x, y)))
                    || Controller.Level.Blockers.Contains((x, y)) || Controller.GateClosed(x, y);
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

        float lastAspect, crowdScale = 1;
        int lastFree = 99;
        /// <summary>On-screen height of one metre at the queue, as a fraction of the screen, on the roomiest levels.</summary>
        const float QueueMetre = 0.052f;

        /// <summary>Tap a truck by id, exactly as a finger would.</summary>
        public TapResult Tap(string id)
        {
            if (Busy) return new TapResult { Reason = "busy" };
            var r = Controller.TapTruck(id);
            if (!r.Ok)
            {
                if (r.Reason != "busy") { Feel.Play("blocked"); Feel.Haptic(Feel.Buzz.Medium); }
                if (r.Reason is "path_blocked" or "gate_closed" && board.Trucks.TryGetValue(id, out var t) && bumping.Add(t))
                {
                    ShowBlocked(t, Controller.Truck(id));
                }
                if (r.Reason == "bays_full" && board.Trucks.TryGetValue(id, out var f)) hud.Float(f.position + Vector3.up, "Trays full!");
                if (r.Reason is "snowed_in" or "flooded" && board.Trucks.TryGetValue(id, out var w))
                {
                    StartCoroutine(Wiggle(w));
                    hud.Float(w.position + Vector3.up, r.Reason == "flooded" ? "Tide is in!" : "Snowed in!");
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
                        Feel.Play("depart");
                        Feel.Play(served[s].Match ? "happy" : "sad", 1, 0.8f);
                        Feel.Haptic(served[s].Match ? Feel.Buzz.Light : Feel.Buzz.Medium);
                        if (served[s].Index > 0 && crowd.People.Count > 0)
                        {
                            // Someone was served before the front customer: they sulk and the crowd's mood drops.
                            crowd.Sulk();
                            hud.Float(crowd.People[0].Root.position + new Vector3(-0.75f, 1.3f, 0), served[s].SkippedVip ? "-2" : "-1", "sad");
                            hud.Mood(true);
                        }
                        else if (served[s].Match) hud.Mood(false);
                        hud.Float(t.position + Vector3.up * 1.2f, served[s].IsVip && served[s].Match ? $"VIP +{served[s].Tip}" : $"+{served[s].Tip}");
                        if (served[s].Match && Crowd.Streak >= 2) { hud.Combo($"Festival rush x{Crowd.Streak}!"); Feel.Play("combo"); }
                        s++;
                        board.Trucks.Remove(e.TruckId);
                        gone.Add(e.TruckId);
                        StartCoroutine(DriveOff(t));
                        yield return new WaitForSeconds(0.15f);
                        break;
                }
            }
            running--;
            // Serving window: a full truck whose customer is not at the counter yet waits on its tray.
            foreach (var t in Controller.Trucks)
                if (t.BayIndex != null && t.Filled >= t.Capacity && waiting.Add(t.Id) && board.Trucks.TryGetValue(t.Id, out var tr))
                    hud.Float(tr.position + Vector3.up * 2.2f, "Waiting for its customer");
            if (Controller.Phase == Phase.Won && !tipsBanked)
            {
                tipsBanked = true;
                PlayerPrefs.SetInt(TipsKey, PlayerPrefs.GetInt(TipsKey) + Crowd.Tips);
                PlayerPrefs.SetInt(WinsKey, PlayerPrefs.GetInt(WinsKey) + 1);
                if (HasNextLevel) PlayerPrefs.SetInt(BestKey, Mathf.Max(Best, LevelId + 1));
                crowd.Cheer();
                Feel.Play("win");
                Feel.Haptic(Feel.Buzz.Success);
            }
            if (Controller.Phase == Phase.Lost) { Feel.Play("lose"); Feel.Haptic(Feel.Buzz.Error); }
        }

        /// <summary>The stands as the player sees them: the rules scoop at once, this only when the truck reaches the stand.</summary>
        public List<List<Dish>> Shown { get; private set; } = new();

        readonly Dictionary<string, int> fill = new();

        const float DriveSpeed = 7.5f;
        float lastDepart = -10;

        /// <summary>
        /// Drive out of the lot along the truck's facing onto the ring road, round the ring to the top road, along it to
        /// the tray, and in. Corners are rounded so the truck steers through them.
        /// </summary>
        IEnumerator DriveToTray(Transform t, TruckState truck, int bay)
        {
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
            while (d < total && t != null)
            {
                var dt = Time.deltaTime;
                v = Mathf.MoveTowards(v, Mathf.Min(speed, Mathf.Sqrt(2 * accel * (total - d)) + 0.6f), accel * dt);
                d = Mathf.Min(total, d + v * dt);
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
                dishes[i].gameObject.SetActive(i < BoardView.OnBelt);
                StartCoroutine(Tween.Move(dishes[i], dishes[i].parent.InverseTransformPoint(board.StepPos(pile, i)), 0.35f));
            }
            yield return new WaitForSeconds(0.3f + take.Count * 0.06f);
            if (truck != null) hud.Float(truck.position + Vector3.up * 0.8f, $"+{take.Count}");
            foreach (var c in board.Chefs) { c.Hop(); c.Present(); }
            StartCoroutine(Tween.Hop(truck, 0.15f, 0.15f));
        }

        IEnumerator FlyIn(Transform d, Transform truck, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (truck == null) { Destroy(d.gameObject); yield break; }
            yield return Tween.Move(d, truck.position + Vector3.up * 0.9f, 0.3f, 0.8f);
            Destroy(d.gameObject);
            Feel.Play("clink", 1 + (fill.TryGetValue(truck != null ? truck.name : "", out var f0) ? f0 : 0) * 0.12f, 0.7f);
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
            foreach (var g in Controller.Level.Gates)
                if (Controller.GateClosed(g.X, g.Y)) taken[(g.X, g.Y)] = null;
            foreach (var o in Controller.Trucks)
                if (o.Id != truck.Id && !o.Departed && o.BayIndex == null)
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

        public void Undo()
        {
            if (Busy || !Controller.Undo()) return;
            departures.RemoveAt(departures.Count - 1);
            Crowd = Rules.Crowd.Replay(crowdStart, departures.SelectMany(d => d));
            Rebuild();
        }

        public void ExtraTray()
        {
            if (Busy || !Controller.UseExtraBay()) return;
            departures.Add(new List<Dish>());
            Rebuild();
        }

        public void Hint()
        {
            if (Busy || hintsLeft == 0) return;
            var line = Solver.HintLine(Controller, Crowd);
            if (line == null || line.Count == 0) return;
            hintsLeft--;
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
            // Trays warn: the last free one glows amber, and when all are full they all pulse red.
            var used = new bool[board.Trays.Count];
            foreach (var t in Controller.Trucks) if (t.BayIndex is int bi && bi < used.Length) used[bi] = true;
            var free = used.Count(u => !u);
            var pulse = 1 + Mathf.Sin(Time.time * 7) * 0.04f;
            for (var i = 0; i < used.Length; i++)
            {
                board.TrayAmber[i].SetActive(free == 1 && !used[i] && Controller.Phase == Phase.Playing);
                board.TrayRed[i].SetActive(free == 0 && Controller.Phase == Phase.Playing);
                board.TrayRed[i].transform.localScale = new Vector3(0.98f * pulse, 0.003f, 1.04f * pulse);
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
            hud.Refresh(this, cam, board, crowd, hintsLeft);
        }

        const int GuideLevels = 3;
        float idleAt;
        /// <summary>Truck the tutorial hand points at; null while waiting, "" when there is nothing to show.</summary>
        public string Guide { get; private set; }
        /// <summary>World position of the tray the guided truck will park on, if it parks.</summary>
        public Vector3? GuideTray { get; private set; }
    }
}
