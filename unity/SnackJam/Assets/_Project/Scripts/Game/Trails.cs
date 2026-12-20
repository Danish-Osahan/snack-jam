using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace SnackJam.Game
{
    /// <summary>
    /// Clean chain trails (canvas 65-68). Serve trucks straight to their customer and the chain grows. Each level has
    /// bronze, silver and gold chain targets set from the best chain its solver finds (Resources/chains.txt):
    /// from bronze the truck leaving throws its trail, silver pays x1.5 and gold x2. Each trail has one perk that helps
    /// the chain. A gold chain (on a level where gold is 5 or more) while wearing a trail turns it gold: earned, never sold.
    /// </summary>
    public static class Trails
    {
        public static readonly (string id, string name, int price, int ads, string perk)[] All =
        {
            ("puffs", "Puffs", 0, 0, "The classic. Yours to keep"),
            ("sprinkles", "Sprinkles", 1200, 5, "Chain survives one tray wait"),
            ("popcorn", "Popcorn", 1500, 5, "A silver chain fills a crate step"),
            ("stars", "Lucky Stars", 1800, 5, "A gold chain pays ×3, not ×2"),
        };

        public const string WornKey = "snackjam.trail.on";
        public static string OwnKey(string id) => $"snackjam.trail.{id}";
        public static string ProgressKey(string id) => $"snackjam.trail.{id}.n";
        public static string GoldKey(string id) => $"snackjam.trail.{id}.gold";
        public static string BestKey(int level) => $"snackjam.chain.{level}";

        static (string id, string name, int price, int ads, string perk) Of(string id) => All.First(t => t.id == id);
        public static string Name(string id) => Of(id).name;
        public static bool Owns(string id) => id == "puffs" || PlayerPrefs.GetInt(OwnKey(id)) == 1;
        public static int Progress(string id) => PlayerPrefs.GetInt(ProgressKey(id));
        public static bool Gold(string id) => PlayerPrefs.GetInt(GoldKey(id)) == 1;
        public static string Worn => PlayerPrefs.GetString(WornKey, "puffs");

        public static bool Wear(string id)
        {
            if (!Owns(id)) return false;
            PlayerPrefs.SetString(WornKey, id);
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>Buy with coins; the new trail goes on.</summary>
        public static bool Buy(string id)
        {
            var price = Of(id).price;
            if (price == 0 || Owns(id) || Wallet.Coins < price) return false;
            Wallet.Earn(-price);
            Unlock(id);
            Analytics.Coins(false, price, "trail", id);
            return true;
        }

        /// <summary>One rewarded ad towards a trail; true once that unlocks it (and puts it on).</summary>
        public static bool Step(string id)
        {
            var d = Of(id);
            if (Owns(id) || d.ads == 0) return false;
            var n = Progress(id) + 1;
            PlayerPrefs.SetInt(ProgressKey(id), n);
            if (n >= d.ads) Unlock(id); else PlayerPrefs.Save();
            return n >= d.ads;
        }

        static void Unlock(string id)
        {
            PlayerPrefs.SetInt(OwnKey(id), 1);
            PlayerPrefs.SetString(WornKey, id);
            PlayerPrefs.Save();
        }

        /// <summary>A gold chain reached wearing it: true the first time (it just turned gold).</summary>
        public static bool EarnGold(string id)
        {
            if (Gold(id)) return false;
            PlayerPrefs.SetInt(GoldKey(id), 1);
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>The coin multiplier at this chain: x1.5 from silver, x2 from gold (x3 wearing Lucky Stars). Never under 3.</summary>
        public static float Mult(int chain, int[] targets, string worn) =>
            chain < 3 ? 1 : chain >= targets[2] ? (worn == "stars" ? 3 : 2) : chain >= targets[1] ? 1.5f : 1;

        /// <summary>The smallest gold target that can turn a trail gold: tutorial levels are too short to count.</summary>
        public const int GoldFloor = 5;

        static Dictionary<int, int> bests;

        /// <summary>The best clean chain the solver found on a level (0 if the table has no line for it).</summary>
        public static int SolverBest(int level)
        {
            if (bests == null)
            {
                bests = new Dictionary<int, int>();
                var t = Resources.Load<TextAsset>("chains");
                foreach (var line in t ? t.text.Split('\n') : Array.Empty<string>())
                {
                    var p = line.Split(' ');
                    if (p.Length == 2 && int.TryParse(p[0], out var id) && int.TryParse(p[1], out var b)) bests[id] = b;
                }
            }
            return bests.TryGetValue(level, out var v) ? v : 0;
        }

        /// <summary>
        /// Bronze, silver and gold chain targets: gold is the level's best found chain (at most 7, so it never asks
        /// for perfection), silver about 70% of it and bronze about 45%, each below the next where the level allows.
        /// </summary>
        public static int[] Targets(int level, int trucks)
        {
            var best = SolverBest(level);
            var gold = Mathf.Clamp(best > 0 ? best : trucks, 1, 7);
            var silver = Mathf.Max(1, Mathf.RoundToInt(gold * 0.7f));
            if (gold > 1) silver = Mathf.Min(silver, gold - 1);
            var bronze = Mathf.Max(1, Mathf.RoundToInt(gold * 0.45f));
            if (silver > 1) bronze = Mathf.Min(bronze, silver - 1);
            return new[] { bronze, silver, gold };
        }

        public static int Best(int level) => PlayerPrefs.GetInt(BestKey(level));
        public static void SetBest(int level, int chain)
        {
            if (chain <= Best(level)) return;
            PlayerPrefs.SetInt(BestKey(level), chain);
            PlayerPrefs.Save();
        }

        // ---------- The bits a trail throws ----------

        static Mesh star;

        /// <summary>A puffy five-point star, 1 across, flat on z.</summary>
        static Mesh Star()
        {
            if (star != null) return star;
            var v = new List<Vector3>();
            var t = new List<int>();
            for (var side = 0; side < 2; side++)
            {
                var z = side == 0 ? -0.12f : 0.12f;
                var c = v.Count;
                v.Add(new Vector3(0, 0, z));
                for (var i = 0; i < 10; i++)
                {
                    var r = i % 2 == 0 ? 0.5f : 0.22f;
                    var a = Mathf.PI / 2 + i * Mathf.PI / 5;
                    v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z));
                }
                for (var i = 0; i < 10; i++)
                {
                    int a = c + 1 + i, b = c + 1 + (i + 1) % 10;
                    t.AddRange(side == 0 ? new[] { c, b, a } : new[] { c, a, b });
                }
            }
            for (var i = 0; i < 10; i++) // the rim
            {
                int a = 1 + i, b = 1 + (i + 1) % 10, a2 = 12 + i, b2 = 12 + (i + 1) % 10;
                t.AddRange(new[] { a, b, b2, a, b2, a2 });
            }
            star = new Mesh();
            star.SetVertices(v);
            star.SetTriangles(t, 0);
            star.RecalculateNormals();
            return star;
        }

        static readonly Color32 Gold32 = new(0xFF, 0xC9, 0x3C, 255);
        static readonly Color32[] SprinkleColours =
        {
            new(0xFF, 0x6F, 0xA8, 255), new(0xFF, 0xC9, 0x3C, 255), new(0x5C, 0xC8, 0xFF, 255),
            new(0x6B, 0xD6, 0x8A, 255), new(0xFF, 0xFF, 0xFF, 255), new(0xB9, 0x8A, 0xFF, 255),
        };

        /// <summary>One bit of trail id at a truck's rear, thrown back along drift. Heat 0..1 makes it bigger.</summary>
        public static void Throw(string id, bool gold, Vector3 at, Vector3 back, float s, float heat, int layer)
        {
            var up = Vector3.up;
            var side = Vector3.Cross(up, back).normalized;
            var jitter = side * UnityEngine.Random.Range(-0.35f, 0.35f) * s;
            switch (id)
            {
                case "sprinkles":
                    var c = gold ? Gold32 : SprinkleColours[UnityEngine.Random.Range(0, SprinkleColours.Length)];
                    Fx.Bit(PrimitiveType.Cube, null, at + jitter, (back * 1.6f + up * UnityEngine.Random.Range(0.2f, 0.9f) + jitter * 2) * s,
                        new Vector3(0.055f, 0.055f, 0.19f) * s * (1 + heat * 0.4f), c, 0.9f, layer, gold ? 0.6f : 0.15f, true);
                    break;
                case "popcorn":
                    var pc = gold ? Gold32 : UnityEngine.Random.value < 0.3f ? new Color32(0xFF, 0xD3, 0x6B, 255) : new Color32(0xFF, 0xF1, 0xCF, 255);
                    Fx.Bit(PrimitiveType.Sphere, null, at + jitter, (back * 1.3f + up * UnityEngine.Random.Range(0.6f, 1.3f) + jitter) * s,
                        Vector3.one * UnityEngine.Random.Range(0.12f, 0.18f) * s * (1 + heat * 0.4f), pc, 1f, layer, gold ? 0.6f : 0.15f, true, arc: true);
                    break;
                case "stars":
                    Fx.Bit(PrimitiveType.Quad, Star(), at + jitter, (back * 1.5f + up * UnityEngine.Random.Range(0.3f, 0.8f)) * s,
                        Vector3.one * UnityEngine.Random.Range(0.16f, 0.22f) * s * (1 + heat * 0.5f), gold ? Gold32 : new Color32(0xFF, 0xD1, 0x66, 255), 1f, layer, 0.6f, true);
                    break;
                default: // puffs
                    Fx.Bit(PrimitiveType.Sphere, null, at, (back * 1.2f + up * 0.35f + jitter) * s,
                        Vector3.one * (0.2f + heat * 0.12f) * s, gold ? Gold32 : new Color32(0xFF, 0xFF, 0xFF, 255), 0.9f, layer, gold ? 0.6f : 0.25f, false);
                    break;
            }
        }
    }

    /// <summary>
    /// A truck leaving on a clean chain throws its trail while it moves: from bronze a light trail, fuller as the chain
    /// nears gold, a blaze at gold. Treadmill drives a parked truck in the Shop preview: bits are thrown as if it were moving.
    /// </summary>
    public sealed class Trail : MonoBehaviour
    {
        public string Id = "puffs";
        public bool Gold;
        public float Heat = 1; // 0 at bronze, 1 at gold
        public bool Blaze; // gold chain: the bits ride on a light puff stream
        public int Length = 1;
        public bool Treadmill;
        float next;
        bool blaze;
        Vector3 last;

        void Start() => last = transform.position;

        void Update()
        {
            var moving = Treadmill || (transform.position - last).sqrMagnitude > 1e-6f;
            last = transform.position;
            if (!moving || Time.time < next) return;
            var heat = Treadmill ? Heat : Mathf.Lerp(0.35f, 1, Heat); // the lot is seen from far: start fuller
            next = Time.time + Mathf.Lerp(0.07f, 0.025f, heat);
            var s = transform.lossyScale.x * (Treadmill ? 1 : 1.8f); // bigger bits on the lot, read from the far camera
            var rear = transform.TransformPoint(new Vector3(0, 0.35f, -(Length - 1) - 0.55f));
            var back = -transform.forward * (Treadmill ? 2.2f : 0.6f);
            Trails.Throw(Id, Gold, rear, back, s, heat, gameObject.layer);
            if (Blaze && Id != "puffs" && (blaze = !blaze)) Trails.Throw("puffs", Gold, rear, back * 0.4f, s * 0.6f, 0, gameObject.layer); // the blaze rides on a light puff stream
        }
    }

    /// <summary>
    /// Live trail previews (canvas 66, 68): each trail gets a lane far below the lot, a red truck driving on a road
    /// with its wheels turning, road dashes sliding past and the trail streaming back, drawn by its own camera into a
    /// texture the Shop shows. Cameras draw only while their texture is on screen.
    /// </summary>
    public static class TrailShow
    {
        const int Layer = 31; // the turntable's layer: the game camera never draws it
        static readonly Dictionary<string, (Camera cam, RenderTexture rt)> lanes = new();
        static readonly Dictionary<string, Func<bool>> showing = new();

        /// <summary>Shows trail id's lane in el while visible() holds.</summary>
        public static void Attach(VisualElement el, string id, Func<bool> visible)
        {
            if (!lanes.ContainsKey(id)) Build(id, lanes.Count);
            el.style.backgroundImage = Background.FromRenderTexture(lanes[id].rt);
            showing[id] = visible;
            el.schedule.Execute(() => { if (lanes[id].cam) lanes[id].cam.enabled = showing[id](); }).Every(100);
        }

        static void Build(string id, int k)
        {
            var root = new GameObject($"TrailLane_{id}").transform;
            root.position = new Vector3(60 + k * 40, -600, 0);
            var road = Box(root, new Vector3(0, -0.02f, 3), new Vector3(1.9f, 0.04f, 16), new Color32(0x4A, 0x44, 0x58, 255));
            Box(root, new Vector3(-0.88f, 0.005f, 3), new Vector3(0.06f, 0.02f, 16), new Color32(0xFF, 0xD1, 0x66, 255));
            Box(root, new Vector3(0.88f, 0.005f, 3), new Vector3(0.06f, 0.02f, 16), new Color32(0xFF, 0xD1, 0x66, 255));
            var dashes = new List<Transform>();
            for (var j = 0; j < 14; j++)
                dashes.Add(Box(root, new Vector3(0, 0.005f, -3 + j * 0.9f), new Vector3(0.07f, 0.02f, 0.42f), new Color32(0xFF, 0xFF, 0xFF, 255)).transform);

            var truck = BoardView.Spawn("truck_red", root);
            truck.transform.localPosition = Vector3.zero;
            var wheels = Wheels(truck);
            foreach (var r in truck.GetComponentsInChildren<Transform>(true)) r.gameObject.layer = Layer;
            var trail = truck.AddComponent<Trail>();
            trail.Id = id;
            trail.Gold = Trails.Gold(id);
            trail.Blaze = true;
            trail.Treadmill = true;

            var rt = new RenderTexture(640, 360, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var cam = new GameObject("TrailCam").AddComponent<Camera>();
            cam.transform.SetParent(root, false);
            // Front three-quarter from above, the road running up to the right behind the truck (as the canvas clip).
            cam.transform.localPosition = Quaternion.Euler(0, -50, 0) * new Vector3(0, 0, 9) + Vector3.up * 8.5f;
            cam.transform.LookAt(root.TransformPoint(0, 0.3f, -1f)); // behind the truck: it sits lower left, its trail fills the rest
            cam.orthographic = true;
            cam.orthographicSize = 1.3f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0xEF, 0xE8, 0xFB, 255);
            cam.cullingMask = 1 << Layer;
            cam.targetTexture = rt;
            cam.enabled = false;
            if (Camera.main != null) Camera.main.cullingMask &= ~(1 << Layer);
            lanes[id] = (cam, rt);

            // The road slides back and the wheels turn at the same speed, so the truck reads as driving forward.
            var runner = root.gameObject.AddComponent<Lane>();
            runner.Tick = dt =>
            {
                if (!cam.enabled) return;
                const float speed = 3f;
                foreach (var d in dashes)
                {
                    var p = d.localPosition;
                    p.z -= speed * dt; // the truck faces +z: the road slides back past it
                    if (p.z < -3.5f) p.z += 14 * 0.9f;
                    d.localPosition = p;
                }
                foreach (var w in wheels) w.Rotate(truck.transform.right, speed / 0.14f * Mathf.Rad2Deg * dt, Space.World);
            };
            road.name = "Road";
        }

        sealed class Lane : MonoBehaviour
        {
            public Action<float> Tick;
            void Update() => Tick?.Invoke(Time.unscaledDeltaTime);
        }

        static GameObject Box(Transform parent, Vector3 at, Vector3 size, Color32 c)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            BoardView.Kill(b.GetComponent<Collider>());
            b.transform.SetParent(parent, false);
            b.transform.localPosition = at;
            b.transform.localScale = size;
            b.layer = Layer;
            b.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            BoardView.Paint(b, c, 0.1f);
            return b;
        }

        /// <summary>The truck model's wheels (exported as WheelN, pivoted at the axle).</summary>
        public static List<Transform> Wheels(GameObject truck) =>
            truck.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Wheel")).ToList();
    }
}
