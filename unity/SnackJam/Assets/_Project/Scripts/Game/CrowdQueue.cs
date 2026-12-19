using System.Collections;
using System.Collections.Generic;
using SnackJam.Rules;
using UnityEngine;

namespace SnackJam.Game
{
    /// <summary>The customer queue under the lot: 3D people in a line, front customer on the left. View only; the HUD draws their order bubbles.</summary>
    public sealed class CrowdQueue
    {
        const float Step = 0.67f;
        public const int Visible = 4;

        public sealed class Person
        {
            public Transform Root, Body;
            public Dish Order;
            public bool Vip;
            /// <summary>Body scale at the serving window; customers further back are a little smaller.</summary>
            public float Size;
        }

        readonly Transform root;
        readonly float z, x0;
        readonly string outfit;
        readonly MonoBehaviour host;
        readonly List<Person> people = new();
        int born;

        /// <summary>Customers in line, front first.</summary>
        public IReadOnlyList<Person> People => people;

        readonly int climate, window;
        const float StepOut = -1.0f; // served customers step a body clear of the line (and its podiums) toward the camera before walking off

        /// <summary>Height of the podiums the servable customers stand on.</summary>
        const float Podium = 0f;

        public CrowdQueue(MonoBehaviour host, Transform parent, float z, string outfit, int window, int climate)
        {
            this.climate = climate;
            this.window = window;
            this.outfit = outfit;
            this.host = host;
            this.z = z;
            x0 = -1.8f; // world2.py: line from x -1.8, booth at -2.55, tables at 1.35 and 2.45
            root = new GameObject("Crowd").transform;
            root.SetParent(parent, false);
            root.localPosition = new Vector3(0, 0, z);
            // world2.py: a pickup booth at the head of the line, a brass stanchion rope behind it, cocoa tables with
            // served customers eating past its end. No mats: the HUD's bright bubbles mark who can be served.
            var booth = BoardView.Spawn(outfit == "_snow" ? "booth_snow" : "booth", root).transform;
            booth.localPosition = new Vector3(-2.55f, 0, 0.2f);
            booth.localRotation = Quaternion.Euler(0, 180, 0);
            var brass = new Color32(0xD9, 0xA4, 0x41, 255);
            var rope = new Color32(0xEF, 0x47, 0x6F, 255);
            for (var i = 0; i < 4; i++)
            {
                var x = -2.05f + i * 0.85f;
                Bit(PrimitiveType.Cylinder, new Vector3(x, 0.25f, 0.62f), new Vector3(0.07f, 0.25f, 0.07f), brass, 0.6f);
                Bit(PrimitiveType.Sphere, new Vector3(x, 0.52f, 0.62f), Vector3.one * 0.11f, brass, 0.6f);
                Bit(PrimitiveType.Cylinder, new Vector3(x, 0.02f, 0.62f), new Vector3(0.22f, 0.02f, 0.22f), brass, 0.6f);
                if (i < 3) Bit(PrimitiveType.Cube, new Vector3(x + 0.425f, 0.43f, 0.62f), new Vector3(0.75f, 0.04f, 0.04f), rope, 0.4f);
            }
            foreach (var (tx, tz) in new[] { (1.35f, 0.3f), (2.45f, -0.25f) })
                BoardView.Spawn("cocoa_table", root).transform.localPosition = new Vector3(tx, 0, tz);
            var seats = new[] { (1.75f, 0.1f, -25f, true), (2.05f, -0.55f, 20f, false), (2.9f, -0.05f, 35f, true) };
            for (var i = 0; i < seats.Length; i++)
            {
                var (sx, sz, turn, eats) = seats[i];
                var h = new GameObject("Eater").transform;
                h.SetParent(root, false);
                h.localPosition = new Vector3(sx, 0, sz);
                var b = BoardView.Spawn($"person_{(i * 2 + 1) % 6}{outfit}", h).transform;
                b.localScale = Vector3.one * 1.2f;
                var al = b.gameObject.AddComponent<Alive>();
                al.Turn = turn;
                al.Arms = true;
                al.Climate = climate;
                if (eats) al.Eat(BoardView.DishModel(i == 0 ? Dish.Yellow : Dish.Red, h, true));
            }
        }

        /// <summary>Ground height under a customer at this local position: podium top on a serving spot, else 0.</summary>
        float Floor(Vector3 p)
        {
            for (var i = 0; i < window; i++)
                if (Mathf.Abs(p.x - Slot(i).x) < 0.36f && Mathf.Abs(p.z) < 0.36f) return Podium;
            return 0;
        }

        /// <summary>Hides the part of a joined model that uses the named material, by emptying that submesh.</summary>
        static void HidePart(Transform model, string material)
        {
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (var i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || !mats[i].name.StartsWith(material)) continue;
                    if (mats.Length == 1) { r.enabled = false; break; }
                    var mf = r.GetComponent<MeshFilter>();
                    var sk = r as SkinnedMeshRenderer;
                    var mesh = Object.Instantiate(mf != null ? mf.sharedMesh : sk.sharedMesh);
                    mesh.SetTriangles(new int[0], i);
                    if (mf != null) mf.sharedMesh = mesh; else sk.sharedMesh = mesh;
                }
            }
        }

        void Bit(PrimitiveType type, Vector3 at, Vector3 size, Color32 c, float smooth)
        {
            var go = GameObject.CreatePrimitive(type);
            BoardView.Kill(go.GetComponent<Collider>());
            go.transform.SetParent(root, false);
            go.transform.localPosition = at;
            go.transform.localScale = size;
            BoardView.Paint(go, c, smooth);
        }

        Vector3 Slot(int i) => new(x0 + i * Step, 0, 0);



        float SizeAt(float size, int slot) => size; // render: everyone in line the same size

        public void Reset(CrowdState s)
        {
            foreach (var p in people) Object.Destroy(p.Root.gameObject);
            people.Clear();
            for (var i = 0; i < s.Queue.Count; i++) people.Add(Make(s.Queue[i], s.Vip[i], i));
        }

        Person Make(Dish order, bool vip, int slot)
        {
            var k = born++;
            var r = new GameObject("Customer").transform;
            r.SetParent(root, false);
            r.localPosition = Slot(slot);
            var body = BoardView.Spawn(vip ? "person_vip" : $"person_{k % 6}{outfit}", r).transform;
            var tall = false;
            foreach (var rr in body.GetComponentsInChildren<Renderer>()) tall |= rr.bounds.max.y - r.position.y > 0.7f;
            var size = tall || vip ? 1.2f : 0.96f; // render: people at 1.2
            body.localScale = Vector3.one * SizeAt(size, slot);
            // VIPs are marked by their gold bubble, x3 tag, star and outfit; the model's baked ground glow would read as a podium.
            if (vip) HidePart(body, "VipGlow");
            r.gameObject.AddComponent<Walker>().Target = Slot(slot);
            var alive = body.gameObject.AddComponent<Alive>();
            alive.Floor = Floor;
            alive.Turn = Mathf.Max(30, 75 - 20 * slot); // render: the head of the line faces the booth, the rest turn less
            alive.Excited = slot == 0;
            alive.Arms = !vip;
            alive.Climate = climate;
            alive.WaitingSince = Time.time;
            var hit = r.gameObject.AddComponent<CapsuleCollider>(); // tap a customer: they wave
            hit.center = Vector3.up * 0.45f;
            hit.radius = 0.32f;
            hit.height = 1f;
            r.gameObject.SetActive(slot < Visible);
            return new Person { Root = r, Body = body, Order = order, Vip = vip, Size = size };
        }

        /// <summary>
        /// A truck drove off and served someone: they cheer and walk away, the rest walk up. Each customer has one
        /// Walker that heads for its latest spot, so several departures in a row never fight over the same person.
        /// </summary>
        public void Serve(ServeResult r)
        {
            if (r.Index < 0 || r.Index >= people.Count) return;
            var p = people[r.Index];
            people.RemoveAt(r.Index);
            p.Root.gameObject.SetActive(true);
            host.StartCoroutine(Leave(p, r.Match ? (r.IsVip ? 3 : 2) : 1, r.Match));
            if (people.Count > 0) people[0].Body.GetComponent<Alive>().Excited = true;
            for (var i = r.Index; i < people.Count; i++)
            {
                people[i].Root.gameObject.SetActive(i < Visible);
                var al = people[i].Body.GetComponent<Alive>(); // stepping up to the window: full size
                if (al != null) al.Size = SizeAt(people[i].Size, i);
                var w = people[i].Root.GetComponent<Walker>();
                w.Target = Slot(i);
                w.HoldUntil = Mathf.Max(w.HoldUntil, Time.time + 0.45f); // let the served customer step out first
            }
        }

        /// <summary>Step out of the line toward the camera, cheer there, then walk off to the left.</summary>
        /// <summary>The first customer waiting for <paramref name="dish"/> points at their truck as it pulls in.</summary>
        public void Watch(Dish dish, Vector3 tray)
        {
            for (var i = 0; i < people.Count && i < Visible; i++)
                if (people[i].Order == dish) { people[i].Body.GetComponent<Alive>()?.Point(tray); return; }
        }

        /// <summary>Visible customers glance at what the player tapped (not all of them, so it never looks drilled).</summary>
        public void LookAt(Vector3 world)
        {
            for (var i = 0; i < people.Count && i < Visible; i++)
                if (Random.value < 0.6f) people[i].Body.GetComponent<Alive>()?.LookAt(world);
        }

        /// <summary>A truck bumped another: one or two customers flinch.</summary>
        public void Gasp()
        {
            var n = Mathf.Min(people.Count, Visible);
            for (var j = 0; j < 2 && n > 0; j++) people[Random.Range(0, n)].Body.GetComponent<Alive>()?.Gasp();
        }

        /// <summary>The front customer was skipped: they shake their head.</summary>
        public void Sulk()
        {
            if (people.Count > 0) people[0].Body.GetComponent<Alive>()?.Shake();
        }

        IEnumerator Leave(Person p, int jumps, bool match)
        {
            var hud = (host as SnackJamGame)?.Hud;
            var w = p.Root.GetComponent<Walker>();
            var here = p.Root.localPosition;
            w.HoldUntil = 0;
            w.Target = new Vector3(here.x, 0, StepOut);
            yield return null;
            while (p.Root != null && !w.Arrived) yield return null;
            var al = p.Body.GetComponent<Alive>();
            if (jumps > 1) al?.Spin(); // served their own order: a happy twirl, arms up
            else al?.Cheer(0.6f);
            for (var j = 0; j < jumps && p.Root != null; j++) yield return Tween.Hop(p.Root, 0.35f, 0.22f);
            if (p.Root == null) yield break;
            if (p.Vip && hud != null)
            {
                hud.Float(p.Root.position + Vector3.up * 1.5f, match ? "Delicious!" : "Hmm... okay"); // the critic's verdict
                Feel.Play(match ? "yum" : "hmm");
            }
            Feel.Play("munch", Random.Range(0.95f, 1.1f), 0.6f);
            // Walk off with their food, taking bites, a few hearts popping up.
            al?.Eat(BoardView.DishModel(p.Order, p.Root, true));
            w.Target = new Vector3(-x0 + 6, 0, StepOut); // off past the cocoa table
            w.Speed = 1.1f;
            w.DieOnArrive = true;
            for (var h = 0; h < 3 && p.Root != null && hud != null && match; h++)
            {
                yield return new WaitForSeconds(0.7f);
                if (p.Root != null) hud.Float(p.Root.position + Vector3.up * 1.2f, "", "love");
            }
        }

        /// <summary>Everyone left cheers (level won).</summary>
        public void Cheer()
        {
            foreach (var p in people)
            {
                p.Body.GetComponent<Alive>()?.Cheer(2.5f);
                host.StartCoroutine(Tween.Hop(p.Root, 0.3f, 0.3f, 4));
            }
        }
    }

    /// <summary>
    /// Makes a person feel alive. Models come as jointed toy parts: body, Head (neck pivot), ArmL/ArmR (shoulder) with
    /// ForeL/ForeR (elbow) under them, LegL/LegR (hip). Each frame the active behaviours set a target pose and every
    /// joint eases toward it, so switching behaviour never snaps.
    /// Layers, low to high: idle (breathe, sway, glance) / walk cycle / habits (chat, wave, hands on hips, watch check,
    /// sigh, world idles: rub hands, fan, phone) / reactions (look at a tap, point at their truck, gasp, cheer,
    /// head shake) / carrying their food away and eating it. Waiting long makes them slump and fidget more.
    /// Sits on the body; the parent is the holder that others move.
    /// </summary>
    public sealed class Alive : MonoBehaviour
    {
        public float Turn;
        public bool Wander, Excited;
        /// <summary>Animate the arms (only for models whose arms hang in the idle pose).</summary>
        public bool Arms;
        /// <summary>World idles: 0 none, 1 snow (rub hands, breath steam), 2 beach (fan), 3 night (phone glow).</summary>
        public int Climate;
        /// <summary>A chef: cooks non-stop (stir, toss the pan, chop) and presents each dish that is scooped.</summary>
        public bool Chef;
        /// <summary>When this person started waiting (Time.time); long waits slump and fidget.</summary>
        public float WaitingSince;

        /// <summary>A target pose: arm swing (forward) and raise (sideways), elbow bend, head, body lean, degrees.</summary>
        struct Pose
        {
            public float swL, swR, rsL, rsR, elL, elR, wagR, hYaw, hPitch, lean;
        }

        Transform holder, legL, legR, armL, armR, foreL, foreR, head;
        Quaternion legRest, armLRest, armRRest, foreLRest, foreRRest, headRest;
        float sideL = -1, sideR = 1;
        Pose cur;
        float stride;
        Vector3 last, scale0, home;
        /// <summary>Base body scale; set it instead of localScale (breathing animates localScale around it).</summary>
        public float Size { set => scale0 = Vector3.one * value; }
        /// <summary>Ground height at the customer's spot (podiums), stepped up and down smoothly.</summary>
        public System.Func<Vector3, float> Floor;
        float lift;
        Vector3? goal;
        float seed, heading, speed, hop = -1, nextHop, nextWalk, lookYaw, nextLook, nextBreath;
        /// <summary>Habit: 0 none, 1 chat, 3 shift weight, 4 hands on hips, 5 wave, 6 check watch, 7 sigh, 8 phone, 9 rub hands, 10 fan.</summary>
        int habit;
        float habitEnd, nextHabit, spin = -1, cheerUntil, shakeAt = -9, gaspAt = -9, pointUntil, lookUntil, lookFrom;
        Vector3 pointAt, lookAt;
        Transform carry, glow, pendingEat;
        float presentUntil;
        bool eating;

        void Start()
        {
            holder = transform.parent;
            legL = transform.Find("LegL");
            legR = transform.Find("LegR");
            armL = transform.Find("ArmL");
            armR = transform.Find("ArmR");
            foreL = armL != null ? armL.Find("ForeL") : null;
            foreR = armR != null ? armR.Find("ForeR") : null;
            head = transform.Find("Head");
            if (legL != null) legRest = legL.localRotation;
            if (armL != null) { armLRest = armL.localRotation; sideL = Mathf.Sign(armL.localPosition.x); }
            if (armR != null) { armRRest = armR.localRotation; sideR = Mathf.Sign(armR.localPosition.x); }
            if (foreL != null) foreLRest = foreL.localRotation;
            if (foreR != null) foreRRest = foreR.localRotation;
            if (head != null) headRest = head.localRotation;
            last = holder.position;
            home = holder.localPosition;
            scale0 = transform.localScale;
            seed = Random.value * 10;
            heading = Turn;
            var now = Time.time;
            if (WaitingSince == 0) WaitingSince = now;
            nextLook = now + Random.Range(0.5f, 3f);
            nextHop = now + Random.Range(3f, 8f);
            nextWalk = now + Random.Range(1f, 5f);
            nextHabit = now + Random.Range(1.5f, 6f);
            nextBreath = now + Random.Range(1f, 4f);
            if (pendingEat != null) Eat(pendingEat);
        }

        /// <summary>Chef: hold the dish out (it was just scooped onto a truck).</summary>
        public void Present()
        {
            presentUntil = Time.time + 0.6f;
            habit = 0;
        }

        public void Hop() => hop = 0;

        /// <summary>Their truck just pulled in: point at it and hop.</summary>
        public void Point(Vector3 world)
        {
            pointAt = world;
            pointUntil = Time.time + 1.6f;
            habit = 0;
            hop = 0;
        }

        /// <summary>Glance at something the player tapped, after a short, per-person delay.</summary>
        public void LookAt(Vector3 world)
        {
            lookAt = world;
            lookFrom = Time.time + Random.Range(0f, 0.25f);
            lookUntil = lookFrom + Random.Range(0.9f, 1.5f);
        }

        /// <summary>Flinch back with hands up (a truck bumped another).</summary>
        public void Gasp() => gaspAt = Time.time + Random.Range(0f, 0.15f);

        /// <summary>A happy twirl with both arms up (served).</summary>
        public void Spin()
        {
            spin = 0;
            cheerUntil = Time.time + 1.2f;
        }

        /// <summary>Both arms up for a while (served, level won).</summary>
        public void Cheer(float seconds = 1.2f) => cheerUntil = Time.time + seconds;

        /// <summary>Shake the head no (skipped).</summary>
        public void Shake() => shakeAt = Time.time;

        /// <summary>The player tapped this person: a wave and a hop.</summary>
        public void Greet()
        {
            habit = 5;
            habitEnd = Time.time + 1.4f;
            hop = 0;
        }

        /// <summary>Carry <paramref name="dish"/> in the right hand and take bites while walking off.</summary>
        public void Eat(Transform dish)
        {
            if (holder == null) { pendingEat = dish; return; } // not started yet
            pendingEat = null;
            if (foreR == null) { Object.Destroy(dish.gameObject); return; }
            carry = dish;
            dish.SetParent(foreR, false);
            dish.localPosition = Hand(foreR) + new Vector3(0, 0.02f, -0.06f);
            dish.localScale = Vector3.one * 0.32f / Mathf.Max(0.01f, foreR.lossyScale.x);
            eating = true;
            habit = 0;
        }

        /// <summary>Where the hand is on a forearm part: the bottom of its mesh.</summary>
        static Vector3 Hand(Transform fore)
        {
            var mf = fore.GetComponent<MeshFilter>();
            if (mf == null) return Vector3.down * 0.15f;
            var b = mf.sharedMesh.bounds;
            return new Vector3(b.center.x, b.min.y + 0.03f, b.center.z);
        }

        void Update()
        {
            var dt = Time.deltaTime;
            if (dt <= 0) return;
            var now = Time.time;
            if (Wander)
            {
                if (goal == null && now > nextWalk) goal = home + new Vector3(Random.Range(-0.6f, 0.6f), 0, Random.Range(-0.25f, 0.25f));
                if (goal is Vector3 g)
                {
                    holder.localPosition = Vector3.MoveTowards(holder.localPosition, g, 0.55f * dt);
                    if ((holder.localPosition - g).sqrMagnitude < 1e-4f)
                    {
                        goal = null;
                        nextWalk = now + Random.Range(2.5f, 7f);
                    }
                }
            }
            var d = holder.position - last;
            d.y = 0;
            last = holder.position;
            speed = Mathf.Lerp(speed, d.magnitude / dt, 1 - Mathf.Exp(-12 * dt));
            var walking = speed > 0.2f;
            var cheering = now < cheerUntil;
            var pointing = now < pointUntil;
            var looking = now > lookFrom && now < lookUntil;
            var gasp = now - gaspAt;
            var gasping = gasp > 0 && gasp < 0.7f;
            var bored = Chef || Wander ? 0 : Mathf.Clamp01((now - WaitingSince - 18) / 40); // impatience grows after ~18 s in line

            // Habits, so a waiting crowd never looks like a row of statues.
            if ((walking && habit != 5) || pointing || cheering || eating && !Wander) habit = 0;
            if (!walking && !pointing && !cheering && !eating && habit == 0 && now > nextHabit) PickHabit(now, bored);
            if (habit != 0 && now > habitEnd)
            {
                habit = 0;
                nextHabit = now + (Chef ? Random.Range(0.3f, 1f) : (Excited ? Random.Range(2f, 4f) : Random.Range(3f, 7f)) * (1 - bored * 0.5f));
            }

            // Body heading: where they walk, else the camera, a little toward what they look or point at.
            float target = Turn;
            if (d.magnitude / dt > 0.2f) target = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - 180;
            else if (pointing) target = Turn + Mathf.Clamp(YawTo(pointAt), -40, 40) * 0.3f;
            else if (looking) target = Turn + Mathf.Clamp(YawTo(lookAt), -50, 50) * 0.3f;
            heading = Mathf.LerpAngle(heading, target, 1 - Mathf.Exp(-(walking ? 9 : 5) * dt));

            if (now > nextLook)
            {
                lookYaw = Random.value < 0.45f ? 0 : Random.Range(-40f, 40f);
                nextLook = now + Random.Range(1.5f, 4f);
            }

            // Target pose, layer by layer.
            var t = now * (walking ? 11 : 1) + seed;
            var sway = Mathf.Sin(now * 1.6f + seed) * 3;
            var p = new Pose { rsL = 6, rsR = 6, swL = sway, swR = -sway, elL = 10, elR = 10, hYaw = lookYaw, lean = -6 * bored, hPitch = -10 * bored };
            if (walking)
            {
                p.swL = -Mathf.Sin(t) * 28; p.swR = Mathf.Sin(t) * 28;
                p.elL = 25 + Mathf.Max(0, Mathf.Sin(t)) * 20; p.elR = 25 + Mathf.Max(0, -Mathf.Sin(t)) * 20;
                p.hYaw = 0; p.lean = -4;
            }
            switch (habit)
            {
                case 1: // chat: head to a neighbour, nodding, one hand talking
                    p.hYaw = seed > 5 ? 45 : -45; p.hPitch = Mathf.Sin(now * 7) * 6;
                    p.swR = 30; p.elR = 70 + Mathf.Sin(now * 6) * 20; p.rsR = 14;
                    break;
                case 3: break; // weight shift: body roll below
                case 4: // hands on hips
                    p.rsL = p.rsR = 38; p.swL = p.swR = -22; p.elL = p.elR = 95; p.hPitch = -4;
                    break;
                case 5: // wave at the camera
                    p.rsR = 150; p.swR = 10; p.elR = 20; p.wagR = Mathf.Sin(now * 13) * 30; p.hYaw = 0; p.hPitch = 6;
                    break;
                case 6: // check the watch: left wrist up in front, head down to it
                    p.swL = 55; p.elL = 100; p.rsL = 2; p.swR = 35; p.elR = 50; p.hPitch = -26; p.hYaw = -12;
                    break;
                case 7: // sigh: drop the shoulders and head, then breathe out
                    var k = Mathf.Sin(Mathf.Clamp01((habitEnd - now) / 1.6f) * Mathf.PI);
                    p.lean = -10 * k; p.hPitch = -18 * k; p.rsL = p.rsR = 2;
                    break;
                case 8: // phone: screen up in front of the face
                    p.swR = 50; p.elR = 105; p.rsR = 4; p.hPitch = -24;
                    break;
                case 9: // rub cold hands together
                    p.swL = p.swR = 48 + Mathf.Sin(now * 16) * 6; p.elL = p.elR = 88; p.rsL = p.rsR = -6; p.hPitch = -8;
                    break;
                case 10: // fan the face in the heat
                    p.rsR = 55; p.swR = 45; p.elR = 125; p.wagR = Mathf.Sin(now * 18) * 25; p.hPitch = 8;
                    break;
                case 11: // chef: stir a pot, hand going round
                    p.swL = 40; p.elL = 85; p.rsL = 4;
                    p.swR = 42 + Mathf.Sin(now * 6) * 12; p.rsR = 8 + Mathf.Cos(now * 6) * 10; p.elR = 85; p.hPitch = -18;
                    break;
                case 12: // chef: toss the pan
                    var toss = Mathf.Pow(Mathf.Max(0, Mathf.Sin(now * 6)), 6);
                    p.swR = 40 + toss * 35; p.elR = 80 - toss * 30; p.rsR = 6; p.swL = 15; p.elL = 40; p.hPitch = -8 + toss * 15;
                    break;
                case 13: // chef: chop
                    p.swL = 40; p.elL = 80; p.swR = 45; p.elR = 70 + Mathf.Abs(Mathf.Sin(now * 14)) * 30; p.hPitch = -22;
                    break;
            }
            if (now < presentUntil) { p.swL = p.swR = 80; p.elL = p.elR = 12; p.rsL = p.rsR = 4; p.hPitch = 4; }
            if (eating)
            {
                var bite = Mathf.Pow(Mathf.Max(0, Mathf.Sin(now * 4 + seed)), 6); // a bite every ~1.5 s
                p.swR = 40 + bite * 25; p.elR = 80 + bite * 45; p.rsR = 8; p.hPitch = -10 - bite * 12; p.hYaw = 0;
            }
            if (looking) { p.hYaw = Mathf.Clamp(YawTo(lookAt), -60, 60) * 0.7f; p.hPitch = Mathf.Max(p.hPitch, 8); }
            if (pointing)
            {
// their truck is behind them, up at the trays: an arm thrown up high on that side, "that's mine!"
                var right = YawTo(pointAt) * sideR < 0;
                if (right) { p.rsR = 150; p.swR = -5; p.elR = 5; } else { p.rsL = 150; p.swL = -5; p.elL = 5; }
                p.hYaw = Mathf.Clamp(YawTo(pointAt), -60, 60) * 0.5f; p.hPitch = 16;
            }
            if (gasping) { p.lean = 9; p.swL = p.swR = 30; p.elL = p.elR = 85; p.rsL = p.rsR = 25; p.hPitch = 6; }
            if (cheering) { p.rsL = 142 + Mathf.Sin(now * 14) * 10; p.rsR = 142 - Mathf.Sin(now * 14) * 10; p.swL = p.swR = 0; p.elL = p.elR = 15; p.hPitch = 14; }
            var shake = now - shakeAt < 0.7f ? Mathf.Sin((now - shakeAt) * 22) * 28 * (1 - (now - shakeAt) / 0.7f) : 0;
            if (now - shakeAt < 1.6f) { p.lean = Mathf.Min(p.lean, -8); p.hPitch = Mathf.Min(p.hPitch, -14); } // shoulders drop when skipped
            if (!Arms && !eating) { p.swL = p.swR = p.rsL = p.rsR = p.elL = p.elR = 0; p.wagR = 0; }

            // Ease every joint toward the target.
            var e = 1 - Mathf.Exp(-12 * dt);
            cur.swL = Mathf.Lerp(cur.swL, p.swL, e); cur.swR = Mathf.Lerp(cur.swR, p.swR, e);
            cur.rsL = Mathf.Lerp(cur.rsL, p.rsL, e); cur.rsR = Mathf.Lerp(cur.rsR, p.rsR, e);
            cur.elL = Mathf.Lerp(cur.elL, p.elL, e); cur.elR = Mathf.Lerp(cur.elR, p.elR, e);
            cur.wagR = Mathf.Lerp(cur.wagR, p.wagR, e);
            cur.hYaw = Mathf.LerpAngle(cur.hYaw, p.hYaw, 1 - Mathf.Exp(-7 * dt));
            cur.hPitch = Mathf.Lerp(cur.hPitch, p.hPitch, 1 - Mathf.Exp(-8 * dt));
            cur.lean = Mathf.Lerp(cur.lean, p.lean, 1 - Mathf.Exp(-8 * dt));

            // Model fronts face local +Z: a positive x-rotation tips forward, so pitch (up +) and swing/bend (forward +) flip.
            if (head != null) head.localRotation = headRest * Quaternion.Euler(-cur.hPitch, cur.hYaw + shake, 0);
            stride = Mathf.Lerp(stride, walking ? 32 : 0, 1 - Mathf.Exp(-10 * dt));
            if (legL != null && legR != null)
            {
                legL.localRotation = legRest * Quaternion.Euler(Mathf.Sin(t) * stride, 0, 0);
                legR.localRotation = legRest * Quaternion.Euler(-Mathf.Sin(t) * stride, 0, 0);
            }
            if ((Arms || eating) && armL != null && armR != null)
            {
                armL.localRotation = armLRest * Quaternion.Euler(-cur.swL, 0, sideL * cur.rsL);
                armR.localRotation = armRRest * Quaternion.Euler(-cur.swR, 0, sideR * cur.rsR);
                if (foreL != null) foreL.localRotation = foreLRest * Quaternion.Euler(-cur.elL, 0, 0);
                if (foreR != null) foreR.localRotation = foreRRest * Quaternion.Euler(-cur.elR, 0, sideR * cur.wagR);
            }

            // Props: phone glow while on the phone; the carried dish stays level.
            if (habit == 8 && glow == null && foreR != null)
            {
                glow = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                Object.Destroy(glow.GetComponent<Collider>());
                glow.SetParent(foreR, false);
                glow.localPosition = Hand(foreR) + new Vector3(0, 0.03f, -0.03f);
                glow.localScale = new Vector3(0.05f, 0.085f, 0.012f) / Mathf.Max(0.01f, foreR.lossyScale.x) * transform.lossyScale.x;
                BoardView.Paint(glow.gameObject, new Color32(0x9F, 0xE6, 0xFF, 255), 0.6f, 1.6f);
            }
            if (glow != null) glow.gameObject.SetActive(habit == 8);
            if (carry != null) carry.rotation = transform.rotation;

            // Breath: a puff of steam in the cold, and with every sigh.
            if (head != null && !walking && (Climate == 1 && now > nextBreath || habit == 7 && now > habitEnd - 0.6f && now > nextBreath))
            {
                nextBreath = now + Random.Range(2.5f, 4.5f);
                var sc = transform.lossyScale.x;
                Fx.Emit(head.TransformPoint(new Vector3(0, 0.05f, 0.2f)), (head.forward * 0.25f + Vector3.up * 0.3f) * sc, 0.12f * sc, new Color32(0xFF, 0xFF, 0xFF, 255), 0.9f);
            }

            // Body: gentle weight shift and breathing; hops only now and then, mostly for the excited front customer.
            var roll = walking ? Mathf.Sin(t) * 3 : Mathf.Sin(now * 1.1f + seed) * 2;
            if (habit == 3) roll = Mathf.Sin(now * 2.2f + seed) * 5;
            var bob = walking ? Mathf.Abs(Mathf.Sin(t)) * 0.05f : 0;
            if (habit == 4 || habit == 6 && bored > 0.3f) bob = Mathf.Abs(Mathf.Sin(now * 10)) * 0.015f; // tapping a foot
            var breathe = walking ? 0 : Mathf.Sin(now * 2.1f + seed) * 0.018f;
            if (!walking && Excited && habit == 0 && !eating && now > nextHop)
            {
                hop = 0;
                nextHop = now + Random.Range(3f, 6f);
            }
            if (hop >= 0)
            {
                hop += dt / 0.34f;
                bob += hop < 1 ? 0.1f * 4 * hop * (1 - hop) : 0;
                if (hop >= 1) hop = -1;
            }
            if (Floor != null) lift = Mathf.MoveTowards(lift, Floor(transform.parent.localPosition), dt * 0.9f);
            transform.localPosition = new Vector3(0, bob + lift, 0);
            var twirl = 0f;
            if (spin >= 0)
            {
                spin += dt / 0.6f;
                twirl = Mathf.SmoothStep(0, 360, Mathf.Min(1, spin));
                if (spin >= 1) spin = -1;
            }
            transform.localRotation = BoardView.FaceCamera(heading + twirl) * Quaternion.Euler(-cur.lean, 0, roll);
            transform.localScale = new Vector3(scale0.x * (1 - breathe * 0.5f), scale0.y * (1 + breathe), scale0.z * (1 - breathe * 0.5f));
        }

        void PickHabit(float now, float bored)
        {
            if (Chef)
            {
                habit = new[] { 11, 11, 12, 13, 13, 5 }[Random.Range(0, 6)];
                habitEnd = now + Random.Range(2f, 4f);
                return;
            }
            var pool = new List<int> { 1, 3, 1, 3 };
            if (Arms)
            {
                pool.AddRange(new[] { 4, 5 });
                if (Climate == 1) pool.AddRange(new[] { 9, 9 });
                if (Climate == 2) pool.AddRange(new[] { 10, 10 });
                if (Climate == 3) pool.AddRange(new[] { 8, 8 });
                if (bored > 0.2f) pool.AddRange(new[] { 6, 6, 7, 4 }); // waiting long: watch, sigh, hands on hips
            }
            habit = pool[Random.Range(0, pool.Count)];
            habitEnd = now + (habit == 7 ? 1.6f : Random.Range(1.6f, 2.8f));
        }

        /// <summary>Yaw (degrees, relative to facing the camera) from this person toward a world point.</summary>
        float YawTo(Vector3 world)
        {
            var d = world - transform.position;
            return Mathf.DeltaAngle(Turn, Mathf.Atan2(-d.x, -d.z) * Mathf.Rad2Deg);
        }
    }

    /// <summary>Walks its object (x and z only) toward Target at walking pace; y is left free for hops.</summary>
    public sealed class Walker : MonoBehaviour
    {
        public Vector3 Target;
        public float Speed = 1.7f;
        public bool DieOnArrive;
        /// <summary>Stand still until this time (Time.time).</summary>
        public float HoldUntil;
        public bool Arrived { get; private set; }

        void Update()
        {
            if (Time.time < HoldUntil) return;
            var p = transform.localPosition;
            var t = new Vector3(Target.x, p.y, Target.z);
            transform.localPosition = Vector3.MoveTowards(p, t, Speed * Time.deltaTime);
            Arrived = (transform.localPosition - t).sqrMagnitude < 1e-4f;
            if (Arrived && DieOnArrive) Destroy(gameObject);
        }
    }

    /// <summary>Tiny coroutine tweens. ponytail: hand-rolled, swap for DOTween/LitMotion if animation grows.</summary>
    public static class Tween
    {
        public static float Ease(float t) => 1 - (1 - t) * (1 - t);

        public static IEnumerator Move(Transform t, Vector3 to, float dur, float arc = 0)
        {
            var from = t.localPosition;
            for (float e = 0; e < dur; e += Time.deltaTime)
            {
                var k = Ease(e / dur);
                t.localPosition = Vector3.Lerp(from, to, k) + Vector3.up * (arc * 4 * k * (1 - k));
                yield return null;
            }
            t.localPosition = to;
        }

        public static IEnumerator Turn(Transform t, Quaternion to, float dur)
        {
            var from = t.localRotation;
            for (float e = 0; e < dur; e += Time.deltaTime)
            {
                t.localRotation = Quaternion.Slerp(from, to, Ease(e / dur));
                yield return null;
            }
            t.localRotation = to;
        }

        public static IEnumerator Hop(Transform t, float height, float dur, int times = 1)
        {
            var y0 = t.localPosition.y;
            for (var n = 0; n < times; n++)
            for (float e = 0; e < dur; e += Time.deltaTime)
            {
                var k = e / dur;
                var p = t.localPosition;
                t.localPosition = new Vector3(p.x, y0 + height * 4 * k * (1 - k), p.z);
                yield return null;
            }
            var q = t.localPosition;
            t.localPosition = new Vector3(q.x, y0, q.z);
        }
    }
}
