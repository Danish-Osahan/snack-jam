using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SnackJam.Game
{
    /// <summary>
    /// The Home island as a live 3D diorama (art/blender/island.py fbx mode) instead of a 72-frame loop:
    /// terrain + water from Models/isle_{world}, trucks/stalls/people/lamps reused from the game's own models
    /// at the @marks, a truck driving the #path laps, people hopping, river and waterfall flowing.
    /// Rendered far from the board by its own camera into a texture the UI shows. ~0.4 MB per world vs 18 MB of frames.
    /// </summary>
    public sealed class Isle3D : MonoBehaviour
    {
        static readonly Vector3 Away = new(1000, 0, 0);
        static Isle3D live;
        public static RenderTexture Texture { get; private set; }

        string key;
        Camera cam;
        Light sun;
        Transform lap;
        readonly SortedList<string, Vector3> path = new();
        readonly List<Transform> hoppers = new();
        Material water;
        Transform boat, wheel, ducks, gondola;
        Vector3 cableA, cableB, hang;

        /// <summary>The texture for this world's island, or null if there is no 3D model (the frames are used then).</summary>
        public static RenderTexture For(string world)
        {
            if (live != null && live.key == world) return Texture;
            var model = Resources.Load<GameObject>($"Models/isle_{world}");
            if (model == null) return null;
            if (live != null) Destroy(live.gameObject);
            if (Texture == null) Texture = new RenderTexture(700, 820, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            live = new GameObject("Isle3D").AddComponent<Isle3D>();
            live.Build(world, model);
            return Texture;
        }

        /// <summary>Only draw while an island is on screen.</summary>
        public static void Showing(bool on) { if (live != null) live.cam.enabled = live.sun.enabled = on; }

        void Build(string world, GameObject model)
        {
            key = world;
            transform.position = Away;
            var isle = Instantiate(model, transform, false).transform;
            foreach (var m in isle.GetComponentsInChildren<Transform>(true).ToArray())
            {
                if (m.name.StartsWith("#path")) path[m.name] = m.localPosition;
                if (!m.name.StartsWith("@")) continue;
                var name = m.name.Substring(1).Split('.')[0];
                var isLap = name.StartsWith("lap_");
                var go = BoardView.Spawn(isLap ? name.Substring(4) : name, m);
                if (isLap) { lap = go.transform; go.transform.SetParent(isle, true); }
                else if (name.StartsWith("person_")) hoppers.Add(go.transform);
            }
            var parts = isle.GetComponentsInChildren<Transform>();
            boat = parts.FirstOrDefault(t => t.name.StartsWith("Boat"));
            wheel = parts.FirstOrDefault(t => t.name.StartsWith("Wheel"));
            ducks = parts.FirstOrDefault(t => t.name.StartsWith("Ducks"));
            gondola = parts.FirstOrDefault(t => t.name.StartsWith("Gondola"));
            var a = parts.FirstOrDefault(t => t.name.StartsWith("#cableA")); var b = parts.FirstOrDefault(t => t.name.StartsWith("#cableB"));
            if (gondola != null && a != null && b != null) { cableA = a.localPosition; cableB = b.localPosition; hang = gondola.localPosition - cableA; }
            else gondola = null;
            var flow = isle.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.name.StartsWith("Flow"));
            if (flow != null)
            {
                water = flow.material;
                water.SetTexture("_BaseMap", Streaks());
                water.SetTextureScale("_BaseMap", new Vector2(1, 1.5f));
                water.SetFloat("_Cull", 0); // the waterfall ribbon is seen from its back
            }
            // Turned 35 degrees and framed as the Blender camera (ortho 15 tall, 34 degrees down, aimed 2 below the top).
            isle.localRotation = Quaternion.Euler(0, 145, 0);
            cam = new GameObject("IsleCam").AddComponent<Camera>();
            cam.transform.SetParent(transform, false);
            cam.orthographic = true;
            cam.orthographicSize = 7.5f;
            cam.transform.localRotation = Quaternion.Euler(34, 0, 0);
            cam.transform.localPosition = new Vector3(0, -2, 0) - cam.transform.forward * 30;
            cam.nearClipPlane = 1; cam.farClipPlane = 60;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.clear;
            cam.targetTexture = Texture;
            // Its own warm key light, as in the design render; on only while a menu shows the island.
            sun = new GameObject("IsleKey").AddComponent<Light>();
            sun.type = LightType.Directional; sun.color = new Color(1, 0.93f, 0.82f); sun.intensity = 1.1f;
            sun.transform.rotation = Quaternion.Euler(50, -30, 0);
        }

        /// <summary>White streaks on water blue, scrolled downstream.</summary>
        static Texture2D Streaks()
        {
            var t = new Texture2D(8, 32) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            for (var y = 0; y < 32; y++)
                for (var x = 0; x < 8; x++)
                {
                    var on = (y + x * 5) % 16 < 3;
                    t.SetPixel(x, y, on ? new Color(1.25f, 1.25f, 1.25f) : Color.white);
                }
            t.Apply();
            return t;
        }

        void Update()
        {
            if (!cam.enabled) return;
            var t = Time.unscaledTime;
            if (boat != null) boat.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 4, boat.localEulerAngles.y, Mathf.Sin(t * 0.9f) * 5); // rocking on the lagoon
            if (gondola != null) gondola.localPosition = Vector3.Lerp(cableA, cableB, Mathf.SmoothStep(0, 1, Mathf.PingPong(t / 9, 1))) + hang; // down and back up, 9 s each way
            if (wheel != null) wheel.Rotate(Vector3.forward, 12 * Time.unscaledDeltaTime, Space.Self); // Ferris wheel, one turn in 30 s
            if (ducks != null) ducks.Rotate(Vector3.up, 9 * Time.unscaledDeltaTime, Space.Self);       // ducks paddle round the pond
            if (water != null) water.SetTextureOffset("_BaseMap", new Vector2(0, -t * 0.8f));
            for (var i = 0; i < hoppers.Count; i++)
            {
                var ph = (t / 3 * 3 + i / 3f) % 1; // three hops per 3 s, staggered, as in the old loop
                var p = hoppers[i].localPosition;
                hoppers[i].localPosition = new Vector3(p.x, 0.16f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(ph * 2 * Mathf.PI)), 1.5f), p.z);
            }
            if (lap != null && path.Count > 1)
            {
                var path = this.path.Values;
                float total = 0;
                for (var i = 0; i < path.Count; i++) total += Vector3.Distance(path[i], path[(i + 1) % path.Count]);
                var d = (t * 1.4f) % total;
                for (var i = 0; i < path.Count; i++)
                {
                    var a = path[i]; var b = path[(i + 1) % path.Count]; var L = Vector3.Distance(a, b);
                    if (d > L) { d -= L; continue; }
                    lap.localPosition = Vector3.Lerp(a, b, d / L);
                    lap.localRotation = Quaternion.LookRotation(b - a);
                    break;
                }
            }
        }
    }
}
