using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace SnackJam.Game
{
    /// <summary>
    /// The Garage's truck: the real model on a pedestal, rendered by its own camera into the stage. It turns slowly;
    /// a drag spins it, and a flick coasts before easing back to the slow turn.
    /// </summary>
    public static class Turntable
    {
        const int Layer = 31; // only the turntable camera draws this layer
        const float Idle = 18; // degrees a second

        static Camera cam;
        static Transform spin;
        static GameObject truck;
        static RenderTexture rt;
        static float speed = Idle;
        static bool held;

        public static void Attach(VisualElement stage, string model, Func<bool> visible)
        {
            if (cam == null) Build();
            if (truck == null) Show(model);
            stage.style.backgroundImage = Background.FromRenderTexture(rt);
            float last = 0;
            stage.RegisterCallback<PointerDownEvent>(e => { held = true; last = e.position.x; speed = 0; stage.CapturePointer(e.pointerId); });
            stage.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (!held) return;
                var turn = -(e.position.x - last) * 0.9f; // drag right: the nose follows the finger
                last = e.position.x;
                spin.Rotate(0, turn, 0);
                speed = Mathf.Clamp(turn / Mathf.Max(Time.unscaledDeltaTime, 0.008f), -900, 900);
            });
            stage.RegisterCallback<PointerUpEvent>(e => { held = false; stage.ReleasePointer(e.pointerId); });
            stage.schedule.Execute(() =>
            {
                cam.enabled = visible();
                if (held || !cam.enabled) return;
                speed = Mathf.Lerp(speed, Idle, 1 - Mathf.Exp(-1.5f * Time.unscaledDeltaTime));
                spin.Rotate(0, speed * Time.unscaledDeltaTime, 0);
            }).Every(16);
        }

        /// <summary>Swaps the truck on the pedestal, keeping its heading.</summary>
        public static void Show(string model, string style = null)
        {
            if (truck != null) UnityEngine.Object.Destroy(truck);
            truck = BoardView.Spawn(model, spin);
            BoardView.Style(truck, style ?? Rewards.Worn, model);
            var bounds = new Bounds(truck.transform.position, Vector3.zero);
            foreach (var r in truck.GetComponentsInChildren<Renderer>())
            {
                bounds.Encapsulate(r.bounds);
                r.gameObject.layer = Layer;
            }
            var mid = spin.InverseTransformPoint(bounds.center);
            truck.transform.localPosition = new Vector3(-mid.x, 0, -mid.z); // long trucks turn about their middle
        }

        static void Build()
        {
            var root = new GameObject("Turntable").transform;
            root.position = new Vector3(0, -500, 0); // far below the lot, out of the game camera's view
            spin = new GameObject("Spin").transform;
            spin.SetParent(root, false);
            spin.localRotation = Quaternion.Euler(0, 25, 0); // starts on a three-quarter view from behind

            var disc = new GameObject("Pedestal", typeof(MeshFilter), typeof(MeshRenderer));
            disc.GetComponent<MeshFilter>().sharedMesh = Disc(1.05f, 0.1f, 72); // Unity's cylinder has 20 sides: they showed
            disc.transform.SetParent(root, false);
            disc.transform.localPosition = new Vector3(0, -0.1f, 0);
            BoardView.Paint(disc, new Color32(0xF4, 0xF7, 0xFB, 255), 0.2f);
            disc.layer = Layer;

            rt = new RenderTexture(1170, 570, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam = new GameObject("TurntableCam").AddComponent<Camera>();
            cam.transform.SetParent(root, false);
            cam.transform.localPosition = new Vector3(0, 1.7f, -4.1f);
            cam.transform.LookAt(root.TransformPoint(0, 0.22f, 0));
            cam.fieldOfView = 26;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.clear;
            cam.cullingMask = 1 << Layer;
            cam.targetTexture = rt;
            if (Camera.main != null) Camera.main.cullingMask &= ~(1 << Layer);
            RenderPipelineManager.beginCameraRendering += (_, c) => Studio(c, true);
            RenderPipelineManager.endCameraRendering += (_, c) => Studio(c, false);
        }

        /// <summary>A round pedestal: top cap and a rounded-looking side, radius r, height h, n sides.</summary>
        static Mesh Disc(float r, float h, int n)
        {
            var v = new System.Collections.Generic.List<Vector3> { new(0, h, 0) };
            var t = new System.Collections.Generic.List<int>();
            for (var i = 0; i < n; i++)
            {
                var a = Mathf.PI * 2 * i / n;
                var p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                v.Add(p + Vector3.up * h); // 1 + 3i: top rim
                v.Add(p + Vector3.up * h); // 2 + 3i: side top (own normal)
                v.Add(p);                  // 3 + 3i: side bottom
            }
            for (var i = 0; i < n; i++)
            {
                int k = 1 + 3 * i, m = 1 + 3 * ((i + 1) % n);
                t.AddRange(new[] { 0, m, k, k + 1, m + 1, m + 2, k + 1, m + 2, k + 2 });
            }
            var mesh = new Mesh();
            mesh.SetVertices(v);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        static Light sun;
        static (Color color, float intensity, Quaternion rotation, Color ambient) saved;

        /// <summary>The same studio light in every world: the night's moon would turn the truck muddy. Swapped in only while this camera draws.</summary>
        static void Studio(Camera c, bool on)
        {
            if (c != cam) return;
            if (on)
            {
                sun = null;
                foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l.type == LightType.Directional && l.isActiveAndEnabled) { sun = l; break; }
                saved = (sun ? sun.color : default, sun ? sun.intensity : 0, sun ? sun.transform.rotation : default, RenderSettings.ambientLight);
                RenderSettings.ambientLight = new Color(0.62f, 0.62f, 0.68f);
                if (!sun) return;
                sun.color = new Color(1f, 0.97f, 0.92f);
                sun.intensity = 1.6f;
                sun.transform.rotation = Quaternion.Euler(48, -35, 0); // high, from the front left
            }
            else
            {
                RenderSettings.ambientLight = saved.ambient;
                if (!sun) return;
                sun.color = saved.color;
                sun.intensity = saved.intensity;
                sun.transform.rotation = saved.rotation;
            }
        }
    }
}
