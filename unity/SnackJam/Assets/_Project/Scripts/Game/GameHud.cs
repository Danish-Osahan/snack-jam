using System;
using System.Collections.Generic;
using System.Linq;
using SnackJam.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace SnackJam.Game
{
    /// <summary>
    /// Game screen HUD in UI Toolkit, matching the canvas design (Game.dc.html): top bar with level progress, mood
    /// hearts and tips, the mystery crate pill, the four tool buttons, order bubbles over the queue, fill meters on
    /// the trays, floating tips and the festival-rush combo. Styles live in Resources/UI/Game.uss.
    /// </summary>
    public sealed class GameHud
    {
        public readonly UIDocument Doc;
        readonly VisualElement root, shade, top, cr, tools;
        int tipLevel = -1;
        float tipAt;
        readonly Label level, served, tips, crate, combo, title, sub, tip;
        readonly VisualElement winView, loseView, winCard, loseCard, crateFill;
        readonly Label statTips, statServed, statRush, crateText, nextSub, loseSub, loseTip;
        readonly List<VisualElement> confetti = new();
        readonly VisualElement chainChip, goldCard, goldArt;
        readonly Label chainNum, chainMult, goldName, goldSub;
        readonly VisualElement[] chainSegs = new VisualElement[7];
        int chainLevel = -1;
        float overAt = -1;
        Label ghost;
        VisualElement hand, ripple;
        readonly List<Label> trayNums = new();
        readonly VisualElement fill;
        readonly VisualElement[] pips = new VisualElement[Rules.Crowd.MaxMood];
        readonly Label hintBadge, bayBadge, undoBadge, loseUndo, loseFoot;
        readonly VisualElement loseAd;
        public const int FreeUndos = 3, UndoPrice = 100; // each level: 3 free undos, then coins or an ad
        readonly VisualElement hintTool, bayTool;
        readonly List<VisualElement> bubbles = new();
        readonly List<VisualElement> meters = new();
        readonly List<Label> pins = new();
        readonly List<VisualElement> nexts = new();
        Label tide, ferry;
        readonly List<(Label label, Vector3 at, float born)> floats = new();
        float comboUntil;

        public Action OnUndo, OnHint, OnBay, OnRetry, OnCta, OnDouble, OnContinue;

        public GameHud(GameObject host)
        {
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(390, 844);
            settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            settings.match = 0; // match width, like the phone design
            settings.clearColor = false; // draw over the 3D view; clearing would wipe it on device
            Doc = host.AddComponent<UIDocument>();
            Doc.panelSettings = settings;
            root = Doc.rootVisualElement;
            root.styleSheets.Add(Resources.Load<StyleSheet>("UI/Game"));
            root.AddToClassList("root");
            root.pickingMode = PickingMode.Ignore;
            Press.Watch(root);

            top = Add(root, "row topbar");
            top.pickingMode = PickingMode.Ignore;
            var pause = Add(top, "chunk pause");
            Icon(pause, "pause");
            pause.OnTap(_ => Pause(true));
            var lb = Add(top, "chunk levelbox");
            var lr = Add(lb, "row");
            level = Text(lr, "", "bold");
            served = Text(lr, "", "bold");
            fill = Add(Add(lb, "track"), "fill");
            mb = Add(top, "chunk moodbox");
            var pr = Add(mb, "row");
            for (var i = 0; i < pips.Length; i++) pips[i] = Icon(pr, "heart_off", "pip");
            var tr = Add(mb, "row tips");
            tipsRow = tr;
            coinIcon = Add(tr, "coin");
            tips = Text(tr, "", "bold");

            tip = Text(root, "", "tutorial bold");
            tip.pickingMode = PickingMode.Ignore;

            // Clean chain (canvas 65): the count, a bar with the bronze, silver and gold marks, and the coin multiplier.
            chainChip = Add(top, "row chainchip");
            chainChip.pickingMode = PickingMode.Ignore;
            chainNum = Text(Add(chainChip, "chainflame"), "0", "chainnum");
            var ccol = Add(chainChip, "chaincol");
            Text(ccol, "CLEAN CHAIN", "lbl chainlbl");
            var segs = Add(ccol, "row chainsegs");
            for (var i = 0; i < chainSegs.Length; i++) chainSegs[i] = Add(segs, "cseg");
            chainMult = Text(chainChip, "", "chainmult");

            cr = Add(top, "row crate");
            Icon(cr, "crate");
            crate = Text(cr, "", "bold");

            tools = Add(root, "row tools");
            tools.pickingMode = PickingMode.Ignore;
            undoBadge = Tool(tools, "undo", "Undo", "3", () => OnUndo?.Invoke()).Q<Label>(className: "badge");
            hintTool = Tool(tools, "hint", "Hint", "3", () => OnHint?.Invoke());
            hintBadge = hintTool.Q<Label>(className: "badge");
            bayTool = Tool(tools, "bay", "+Tray", "1", () => OnBay?.Invoke());
            bayBadge = bayTool.Q<Label>(className: "badge");
            Tool(tools, "retry", "Restart", null, () => OnRetry?.Invoke()).AddToClassList("retry");

            combo = Text(root, "", "combo");
            combo.pickingMode = PickingMode.Ignore;

            // Win and lose screens (canvas GWin / GLose), at the artboards' coordinates, in one full-screen shade.
            shade = Add(root, "shade");
            winView = Add(shade, "frame");
            foreach (var (x, y, rot, col) in new[] { (30, 60, 20, "#EF476F"), (90, 20, -30, "#FFC93C"), (300, 40, 40, "#3FAE5A"),
                         (350, 150, -15, "#3A86FF"), (210, 24, 60, "#9B5DE5"), (150, 200, -50, "#FFC93C"), (40, 230, 10, "#3FAE5A"), (330, 250, 35, "#EF476F") })
            {
                var bit = Add(winView, "confetti");
                bit.style.left = x;
                bit.style.top = y;
                bit.style.rotate = new Rotate(rot);
                ColorUtility.TryParseHtmlString(col, out var cc);
                bit.style.backgroundColor = cc;
                confetti.Add(bit);
            }
            var wh = Add(winView, "winhead");
            sub = Text(wh, "", "lbl winkicker");
            title = Text(wh, "Order up!", "title wintitle");
            dishRow = Add(winView, "row dishrow");
            winCard = Add(winView, "card wincard");
            var stats = Add(winCard, "row");
            statTips = Stat(stats, "COINS", "");
            setTag = Text(statTips.parent, "SET +10%", "settag");
            Add(stats, "spacer");
            statServed = Stat(stats, "ORDERS SERVED", "right");
            var chips = Add(winCard, "row chips");
            var ch1 = Add(chips, "row chip2");
            Text(ch1, "Happy crowd", "chipkey");
            statMood = Text(ch1, "", "chipval");
            var ch2 = Add(chips, "row chip2");
            Text(ch2, "Clean chain", "chipkey");
            statRush = Text(ch2, "", "chipval");
            var crateBox = Add(winCard, "row cratebox");
            Icon(Add(crateBox, "cratesq"), "gift", "crateicon");
            var cc2 = Add(crateBox, "grow");
            Text(cc2, "Mystery crate", "cratetext");
            crateFill = Add(Add(cc2, "cratetrack"), "cratefill");
            crateText = Text(crateBox, "", "cratecount");
            crateBox.OnTap(_ => { if (Rewards.Crates > 0) Menus.ShowCrate(Menus.Hide); });
            doubleBtn = Add(winView, "row adbtn");
            Icon(doubleBtn, "ad", "adicon");
            Text(doubleBtn, "Double to", "adtext");
            Add(doubleBtn, "adcoin").style.backgroundImage = Resources.Load<Texture2D>("UI/icon_coins");
            doubleText = Text(doubleBtn, "", "adtext");
            Text(doubleBtn, "· watch an ad", "adnote");
            doubleBtn.OnTap(_ => OnDouble?.Invoke());
            // A trail turned gold this level (canvas 67): shown live, in the double-coins slot.
            goldCard = Add(winView, "row goldcard");
            goldArt = Add(goldCard, "goldart");
            var gcol = Add(goldCard, "grow");
            Text(gcol, "EARNED, NOT BOUGHT", "lbl gold");
            goldName = Text(gcol, "", "goldname");
            goldSub = Text(gcol, "", "goldsub");
            goldCard.style.display = DisplayStyle.None;
            var wf = Add(winView, "winfoot");
            nextSub = Text(wf, "", "bigbtn");
            nextSub.OnTap(_ => OnCta?.Invoke());
            Text(wf, "Back to Home", "endlink").OnTap(_ => Menus.ShowHome());

            loseView = Add(shade, "frame");
            var lh = Add(loseView, "losehead");
            Text(lh, "Lot jammed!", "title losetitle");
            loseSub = Text(lh, "", "losesub");
            loseCard = Add(loseView, "card losecard");
            var lrow = Add(loseCard, "row");
            Icon(Add(lrow, "tint blue big"), "undo2", "tinticon");
            var lt = Add(lrow, "grow");
            Text(lt, "Take back one move", "cardname big");
            loseTip = Text(lt, "", "cardsub");
            loseAd = Add(loseCard, "row adbtn grey"); // the continue: an ad takes back the last few moves
            Icon(loseAd, "ad", "adicon");
            Text(loseAd, $"Watch an ad · take back {SnackJamGame.ContinueMoves} moves", "adtext");
            loseAd.OnTap(_ => OnContinue?.Invoke());
            loseUndo = Text(loseCard, "Undo · free", "bigbtn");
            loseUndo.OnTap(_ => OnCta?.Invoke());
            loseFoot = Text(loseCard, "", "losefoot");
            var lb2 = Add(loseView, "row endbtns");
            var retry = Add(lb2, "row softbtn");
            Icon(retry, "retry2", "softicon");
            Text(retry, "Try again", "softtext");
            retry.OnTap(_ => OnRetry?.Invoke());
            var lhome = Add(lb2, "row softbtn");
            Icon(lhome, "home2", "softicon");
            Text(lhome, "Home", "softtext");
            lhome.OnTap(_ => Menus.ShowHome());
            shade.style.display = DisplayStyle.None;

            // Pause sheet (canvas GPause): the game stops underneath (timeScale 0).
            paused = Add(root, "shade veil");
            pauseFrame = Add(paused, "frame");
            var pc = Add(pauseFrame, "card pausecard");
            pauseLevel = Text(pc, "", "lbl center");
            Text(pc, "Paused", "pausetitle");
            var toggles = Add(pc, "toggles2");
            Menus.Setting(toggles, "Sound", () => Feel.SoundOn, v => Feel.SoundOn = v);
            Menus.Setting(toggles, "Music", () => Feel.MusicOn, v => Feel.MusicOn = v);
            Text(pc, "Resume", "bigbtn").OnTap(_ => Pause(false));
            var pb = Add(pc, "row endbtns2");
            var restart = Add(pb, "row softbtn grey");
            Icon(restart, "retry2", "softicon");
            Text(restart, "Restart", "softtext");
            restart.OnTap(_ => { Pause(false); OnRetry?.Invoke(); });
            var homeBtn = Add(pb, "row softbtn grey");
            Icon(homeBtn, "home2", "softicon");
            Text(homeBtn, "Home", "softtext");
            homeBtn.OnTap(_ => { Pause(false); Menus.ShowHome(); });
            paused.style.display = DisplayStyle.None;

            buying = Add(root, "shade veil");
            var bfr = Add(buying, "frame");
            buyCard = Add(bfr, "card pausecard");
            buying.style.display = DisplayStyle.None;

            Menus = new Menus(root, host.GetComponent<SnackJamGame>());
        }

        public readonly Menus Menus;

        readonly VisualElement paused, dishRow, pauseFrame, buying, buyCard, doubleBtn;
        readonly Label doubleText, setTag;

        /// <summary>The level's one booster from an ad (Master Plan §6.2); the game clears it on every load.</summary>
        public bool AdBoosterUsed;
        readonly Label pauseLevel, statMood;

        /// <summary>How many you own, or a + when you have none (a tap then offers one for coins).</summary>
        static void Badge(Label b, int owned)
        {
            b.text = owned > 0 ? $"{owned}" : "+";
            b.EnableInClassList("buy", owned == 0);
        }

        /// <summary>
        /// The buy sheet: one booster for coins or an ad, right in the level, then it is used straight away. item null is an
        /// undo past the level's free ones.
        /// </summary>
        public void OfferBuy(Wallet.Item? item, Action then, Action undoCredit = null)
        {
            var (name, ask, icon, tint, price, placement) = item switch
            {
                Wallet.Item.Tray => ("Extra tray", "You have none left. Open one more tray for this level?", "bay2", "green", Wallet.Price(Wallet.Item.Tray), "extra_tray"),
                Wallet.Item.Hint => ("Hint", "You have none left. Show the best truck to tap?", "hint2", "purple", Wallet.Price(Wallet.Item.Hint), "hint"),
                _ => ("Undo", $"Your {FreeUndos} free undos are used. Take back one more move?", "undo2", "blue", UndoPrice, "undo"),
            };
            void Give() { if (item is Wallet.Item it) Wallet.Give(it); else undoCredit?.Invoke(); }
            var can = Wallet.Coins >= price;
            buyCard.Clear();
            Icon(Add(Add(buyCard, "row centered"), $"tint {tint} big"), icon, "tinticon");
            Text(buyCard, name, "pausetitle");
            Text(buyCard, ask, "buysub");
            var b = Text(buyCard, can ? $"Buy · {price}" : $"Need {price - Wallet.Coins} more coins", can ? "bigbtn" : "bigbtn off");
            if (can) b.OnTap(_ =>
            {
                if (item is Wallet.Item it) { if (!Wallet.Buy(it)) return; }
                else { Wallet.Earn(-price); Analytics.Coins(false, price, "booster", "undo"); Give(); }
                Feel.Play("coin");
                Buy(false);
                then();
            });
            if (!AdBoosterUsed && Ads.RewardedReady)
            {
                var w = Add(buyCard, "row adbtn grey");
                Icon(w, "ad", "adicon");
                Text(w, "Watch an ad for one", "adtext");
                w.OnTap(_ => Ads.ShowRewarded(placement, ok =>
                {
                    Buy(false);
                    if (!ok) return;
                    AdBoosterUsed = true;
                    Give();
                    then();
                }));
            }
            Text(buyCard, (can ? $"You have {Wallet.Coins:N0} coins" : "Win levels to earn coins") + (AdBoosterUsed ? "" : " · one ad booster per level"), "losefoot");
            var no = Add(buyCard, "row softbtn grey nowbtn");
            Text(no, "Not now", "softtext");
            no.OnTap(_ => Buy(false));
            Buy(true);
        }

        public void Buy(bool on)
        {
            Time.timeScale = on ? 0 : 1;
            buying.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void Pause(bool on)
        {
            Time.timeScale = on ? 0 : 1;
            paused.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            pauseLevel.text = Menus.IsDaily ? "DAILY PUZZLE" : $"LEVEL {Menus.LevelId}";
        }

        /// <summary>True when a screen point (pixels, origin bottom-left) is on a HUD control, so taps there skip the board.</summary>
        public bool Blocks(Vector2 screen)
        {
            if (root.panel == null) return false;
            var p = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y));
            return root.panel.Pick(p) != null;
        }

        public void Refresh(SnackJamGame g, Camera cam, BoardView board, CrowdQueue crowd)
        {
            SafeArea();
            var menu = Menus.Open; // the game HUD hides behind Home and Journey
            foreach (var e in root.Children())
                if (!Menus.Owns(e)) e.style.visibility = menu ? Visibility.Hidden : StyleKeyword.Null;
            var mt = Time.time - moodAt;
            mb.style.translate = new Translate(moodLost && mt < 0.4f ? Mathf.Sin(mt * 60) * 6 * (1 - mt / 0.4f) : 0, 0);
            mb.style.scale = new Scale(Vector3.one * (!moodLost && mt < 0.3f ? 1 + Mathf.Sin(mt / 0.3f * Mathf.PI) * 0.12f : 1));
            if (moodLost && mt > 0.8f) mb.RemoveFromClassList("sad");
            var c = g.Controller;
            level.text = g.IsDaily ? "Daily puzzle" : $"Level {g.LevelId}";
            // The level's tip (a new rule or twist) until the first truck has left.
            var t0 = c.Level.Tutorial;
            // A toast over the queue: shown for 5 s per level, then fades so the crowd is visible.
            if (tipLevel != g.LevelId)
            {
                tipLevel = g.LevelId;
                tipAt = Time.time;
                foreach (var f in coins) f.e.RemoveFromHierarchy();
                coins.Clear();
                pendingTips = 0;
            }
            var ta = Mathf.Clamp01(5.5f - (Time.time - tipAt));
            tip.text = t0 ?? "";
            tip.style.opacity = ta;
            tip.style.display = t0 != null && ta > 0 && c.Exits == 0 && c.Phase == Phase.Playing ? DisplayStyle.Flex : DisplayStyle.None;
            var gone = 0;
            foreach (var t in c.Trucks) if (t.Departed) gone++;
            served.text = $"{gone} of {c.Trucks.Count} served";
            fill.style.width = Length.Percent(100f * gone / c.Trucks.Count);
            for (var i = 0; i < pips.Length; i++)
                pips[i].style.backgroundImage = Resources.Load<Texture2D>(i < g.Crowd.Mood ? "UI/icon_heart_on" : "UI/icon_heart_off");
            FlyCoins();
            tips.text = $"{g.Crowd.Tips - pendingTips}"; // the counter ticks up as each coin lands
            crate.text = $"{g.CrateProgress}/3";
            chainChip.style.display = c.Phase == Phase.Playing ? DisplayStyle.Flex : DisplayStyle.None;
            if (chainLevel != g.LevelId) // the medal marks sit on the bar at this level's targets
            {
                chainLevel = g.LevelId;
                var targets = g.Targets;
                string[] kinds = { "bronze", "silver", "gold" };
                for (var i = 0; i < chainSegs.Length; i++)
                {
                    chainSegs[i].Clear();
                    var mk = System.Array.IndexOf(targets, i + 1);
                    if (mk >= 0) Add(chainSegs[i], $"cmark {kinds[System.Array.LastIndexOf(targets, i + 1)]}");
                    chainSegs[i].style.display = i < targets[2] ? DisplayStyle.Flex : DisplayStyle.None;
                }
            }
            chainNum.text = $"{g.Chain}";
            for (var i = 0; i < chainSegs.Length; i++) chainSegs[i].EnableInClassList("on", i < g.Chain);
            var cm = Trails.Mult(g.Chain, g.Targets, Trails.Worn);
            chainMult.text = cm > 1 ? $"×{cm:0.#}" : "";
            chainMult.style.display = cm > 1 ? DisplayStyle.Flex : DisplayStyle.None;
            Badge(hintBadge, Wallet.Owned(Wallet.Item.Hint));
            Badge(bayBadge, Wallet.Owned(Wallet.Item.Tray));
            Badge(undoBadge, g.UndosLeft + g.UndoCredit);
            bayTool.EnableInClassList("off", !c.ExtraBayAvailable); // once per level

            // Order bubbles: one above every head, pointing down at it; the front customer's is bigger with NEXT.
            var people = crowd.People;
            var n = Mathf.Min(people.Count, CrowdQueue.Visible);
            while (bubbles.Count < n) bubbles.Add(MakeBubble());
            for (var i = 0; i < bubbles.Count; i++)
            {
                var b = bubbles[i];
                b.style.display = i < n ? DisplayStyle.Flex : DisplayStyle.None;
                if (i >= n) continue;
                var p = people[i];
                b.EnableInClassList("now", i == 0);
                // Serving window: only the first customers can be served; the rest of the line waits, dimmed.
                b.style.opacity = c.Level.Window > 0 && i >= c.Level.Window ? 0.45f : 1f;
                b.EnableInClassList("gold", p.Vip);
                b.Q(className: "tag").style.display = i == 0 ? DisplayStyle.Flex : DisplayStyle.None;
                b.Q(className: "mult").style.display = p.Vip ? DisplayStyle.Flex : DisplayStyle.None;
                b.Q(className: "dish").style.backgroundImage = BoardView.DishIcon(p.Order);
                var head = ToPanel(cam, p.Root.position + Vector3.up * (p.Body.lossyScale.x * 1.2f));
                var bob = Mathf.Sin(Time.time * 3.5f + i) * 1.5f;
                var shake = i == 0 && Time.time < shakeUntil ? Mathf.Sin(Time.time * 60) * 5 : 0; // skipped: the NEXT bubble shakes
                b.style.left = head.x + shake;
                b.style.top = head.y + bob;
            }

            // Twists: the tide clock under the lot, and how many more trucks must leave before a snowed-in truck digs out.
            tide ??= Pin("tide bold");
            var turns = c.TideTurnsIn;
            tide.style.display = turns != null && c.Phase == Phase.Playing ? DisplayStyle.Flex : DisplayStyle.None;
            if (turns != null)
            {
                tide.text = c.TideIn ? $"Tide out in {turns}" : $"Tide in after {turns}";
                var at = ToPanel(cam, new Vector3(0, 0, -board.RingZ));
                tide.style.left = at.x;
                tide.style.top = at.y;
            }
            // Harbour: how many trucks are aboard, or how many must leave by road before the ferry is back.
            ferry ??= Pin("tide bold");
            ferry.style.display = board.Ferry != null && c.Phase == Phase.Playing ? DisplayStyle.Flex : DisplayStyle.None;
            if (board.Ferry != null)
            {
                ferry.text = c.FerryBackIn > 0 ? $"Ferry back in {c.FerryBackIn}" : $"Ferry {c.FerryLoad}/{ParkingGrid.FerryHolds}";
                var at = ToPanel(cam, board.Root.TransformPoint(board.FerryDock + new Vector3(0, 0, -1.2f)));
                ferry.style.left = at.x;
                ferry.style.top = at.y;
            }
            var used = 0;
            foreach (var t in c.Trucks)
            {
                if (t.Departed || t.BayIndex != null || t.Frozen <= c.Exits || !board.Trucks.TryGetValue(t.Id, out var tr)) continue;
                if (used == pins.Count) pins.Add(Pin("pin bold"));
                var l = pins[used++];
                l.text = $"{t.Frozen - c.Exits}";
                var at = ToPanel(cam, tr.position + Vector3.up * board.S * 1.1f);
                l.style.left = at.x;
                l.style.top = at.y;
            }
            // Layout v3: a number on each tray, and a + on the Extra Bay slot.
            while (trayNums.Count < board.Trays.Count) { var tn = Text(root, "", "traynum bold"); tn.pickingMode = PickingMode.Ignore; tn.PlaceBehind(shade); trayNums.Add(tn); }
            for (var i = 0; i < trayNums.Count; i++)
            {
                var on = i < board.Trays.Count;
                foreach (var t in c.Trucks) on &= t.BayIndex != i; // the parked truck covers its tray's number
                trayNums[i].style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
                if (!on) continue;
                trayNums[i].text = $"{i + 1}";
                var at = ToPanel(cam, board.Root.TransformPoint(board.TrayPos(i, board.TraySlots) + new Vector3(0, 0.155f, 0.1f))); // on the pad's white disc
                trayNums[i].style.left = at.x;
                trayNums[i].style.top = at.y;
            }
            if (ghost == null) { ghost = Text(root, "+1", "ghostplus bold"); ghost.pickingMode = PickingMode.Ignore; ghost.PlaceBehind(shade); }
            ghost.style.display = board.ExtraSlot != null && c.ExtraBayAvailable ? DisplayStyle.Flex : DisplayStyle.None;
            if (board.ExtraSlot != null)
            {
                var at = ToPanel(cam, board.ExtraSlot.TransformPoint(new Vector3(0, 0.65f, -0.68f))); // on the padlock
                ghost.style.left = at.x;
                ghost.style.top = at.y;
            }
            // Tutorial hand (first levels): taps at the truck the hint would play next, with a ripple under the finger.
            if (hand == null)
            {
                ripple = Add(root, "ripple");
                hand = Add(root, "hand");
                hand.style.backgroundImage = Resources.Load<Texture2D>("UI/icon_hand");
                ripple.pickingMode = hand.pickingMode = PickingMode.Ignore;
                ripple.PlaceBehind(shade);
                hand.PlaceBehind(shade);
            }
            var guide = g.Guide != null && board.Trucks.TryGetValue(g.Guide, out var gt) ? gt : null;
            hand.style.display = ripple.style.display = guide != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (guide != null)
            {
                var at = ToPanel(cam, guide.position + Vector3.up * board.S * 0.4f);
                // One cycle: reach in, tap the truck, then (if it will park) glide up to its tray and fade.
                var to = g.GuideTray is Vector3 tw ? ToPanel(cam, tw) : at;
                var beat = Time.time / (g.GuideTray != null ? 2.4f : 0.85f) % 1;
                var reach = Mathf.Clamp01(1 - beat / 0.12f); // 1 = hovering off the truck
                var glide = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.25f, 0.65f, beat));
                var pos = Vector2.Lerp(at, to, glide);
                hand.style.left = pos.x + reach * 18;
                hand.style.top = pos.y + reach * 24;
                hand.style.scale = new Scale(Vector3.one * (beat is >= 0.12f and < 0.22f || g.GuideTray != null && beat is >= 0.65f and < 0.75f ? 0.9f : 1));
                hand.style.opacity = g.GuideTray != null ? Mathf.Clamp01((1 - beat) / 0.15f) : 1;
                var r = Mathf.InverseLerp(0.12f, g.GuideTray != null ? 0.5f : 1, beat);
                ripple.style.left = at.x;
                ripple.style.top = at.y;
                ripple.style.scale = new Scale(Vector3.one * (0.4f + r * 1.2f));
                ripple.style.opacity = beat < 0.12f ? 0 : 1 - r;
            }

            foreach (var gate in c.Level.Gates) // barrier: trucks still to leave before it lifts
            {
                if (gate.Opens <= c.Exits) continue;
                if (used == pins.Count) pins.Add(Pin("pin bold"));
                var l = pins[used++];
                l.text = $"{gate.Opens - c.Exits}";
                var at = ToPanel(cam, board.Root.TransformPoint(board.Cell(gate.X, gate.Y)) + Vector3.up * board.S * 1.0f);
                l.style.left = at.x;
                l.style.top = at.y;
            }
            foreach (var t in c.Trucks)
            {
                if (!c.IsHidden(t.Id) || !board.Trucks.TryGetValue(t.Id, out var tr)) continue;
                if (used == pins.Count) pins.Add(Pin("pin bold"));
                var l = pins[used++];
                l.text = "?";
                var at = ToPanel(cam, tr.position + Vector3.up * board.S * 1.1f);
                l.style.left = at.x;
                l.style.top = at.y;
            }
            for (var i = 0; i < pins.Count; i++) pins[i].style.display = i < used ? DisplayStyle.Flex : DisplayStyle.None;

            // Next-up chip under each stand: the dish a truck would scoop now, and how many in a row.
            var cols = g.Shown;
            while (nexts.Count < cols.Count)
            {
                var e = Add(root, "next");
                e.PlaceBehind(shade);
                e.pickingMode = PickingMode.Ignore;
                Add(e, "dish icon");
                Text(e, "", "count bold");
                e.style.translate = new Translate(Length.Percent(-50), 0);
                nexts.Add(e);
            }
            for (var j = 0; j < nexts.Count; j++)
            {
                var col = j < cols.Count ? cols[j] : null;
                // "+N" tag over the cloches: servings still waiting beyond the 4 on the belt.
                var more = col == null ? 0 : col.Count - BoardView.OnBelt;
                nexts[j].style.display = more > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                if (more <= 0) continue;
                nexts[j].Q(className: "dish").style.display = DisplayStyle.None;
                nexts[j].Q<Label>(className: "count").text = $"+{more}";
                var at = ToPanel(cam, board.Stands[j].TransformPoint(new Vector3(0.44f, 1.25f, -0.45f)));
                nexts[j].style.left = at.x;
                nexts[j].style.top = at.y;
            }

            // Load slots under trays with a truck: one circle per dish it carries, filled with the dish as it loads.
            var parked = new List<TruckState>();
            foreach (var t in c.Trucks) if (t.BayIndex != null && board.Trucks.ContainsKey(t.Id)) parked.Add(t);
            while (meters.Count < parked.Count)
            {
                var m = Add(root, "meter");
                m.PlaceBehind(shade);
                m.pickingMode = PickingMode.Ignore;
                meters.Add(m);
            }
            // Slots shrink to fit one tray's width on screen, so neighbouring trays' rows never overlap.
            var pitch = board.TraySlots > 1
                ? Mathf.Abs(ToPanel(cam, board.TrayPos(1, board.TraySlots)).x - ToPanel(cam, board.TrayPos(0, board.TraySlots)).x)
                : 999f;
            for (var i = 0; i < meters.Count; i++)
            {
                var size = i < parked.Count ? Mathf.Clamp(pitch * 0.88f / parked[i].Capacity - 2, 10, 20) : 20;
                meters[i].style.display = i < parked.Count ? DisplayStyle.Flex : DisplayStyle.None;
                if (i >= parked.Count) continue;
                var t = parked[i];
                var m = meters[i];
                while (m.childCount < t.Capacity) Add(m, "slot");
                var dish = BoardView.DishIcon(t.Color);
                for (var slot = 0; slot < m.childCount; slot++)
                {
                    var s = m[slot];
                    s.style.display = slot < t.Capacity ? DisplayStyle.Flex : DisplayStyle.None;
                    s.style.backgroundImage = slot < t.Filled ? dish : null;
                    s.EnableInClassList("full", slot < t.Filled);
                    s.style.width = s.style.height = size;
                    s.style.borderTopLeftRadius = s.style.borderTopRightRadius = s.style.borderBottomLeftRadius = s.style.borderBottomRightRadius = size / 2;
                }
                var at = ToPanel(cam, board.TrayPos(t.BayIndex.Value, board.TraySlots) + new Vector3(0, 0, -0.62f));
                m.style.left = at.x - t.Capacity * (size + 2) / 2;
                m.style.top = at.y;
            }

            // Floating texts rise and fade over 1.2 s.
            for (var i = floats.Count - 1; i >= 0; i--)
            {
                var (l, at, born) = floats[i];
                var age = (Time.time - born) / 1.2f;
                if (age >= 1)
                {
                    l.RemoveFromHierarchy();
                    floats.RemoveAt(i);
                    continue;
                }
                var p = ToPanel(cam, at);
                l.style.left = p.x;
                l.style.top = p.y - 26 * age;
                l.style.opacity = age < 0.8f ? 1 : (1 - age) / 0.2f;
            }
            combo.style.display = Time.time < comboUntil ? DisplayStyle.Flex : DisplayStyle.None;
            var k = 1 - Mathf.Clamp01((comboUntil - Time.time) / 1.4f);
            combo.style.scale = new Scale(Vector3.one * (k < 0.15f ? Mathf.Lerp(0.3f, 1.15f, k / 0.15f) : 1));

            var over = c.Phase != Phase.Playing && !g.Busy;
            shade.style.display = over ? DisplayStyle.Flex : DisplayStyle.None;
            var covered = over || paused.style.display == DisplayStyle.Flex || buying.style.display == DisplayStyle.Flex; // the design shows only the board under these
            top.style.visibility = tools.style.visibility = tip.style.visibility = covered ? Visibility.Hidden : Visibility.Visible;
            winView.style.top = loseView.style.top = pauseFrame.style.top = buyCard.parent.style.top = Menus.Shift;
            if (!over) overAt = -1;
            else
            {
                if (overAt < 0) overAt = Time.time;
                var won = c.Phase == Phase.Won;
                shade.EnableInClassList("won", won);
                winView.style.display = won ? DisplayStyle.Flex : DisplayStyle.None;
                loseView.style.display = won ? DisplayStyle.None : DisplayStyle.Flex;
                // The card pops in, and the confetti drifts and turns.
                var a = Mathf.Clamp01((Time.time - overAt) / 0.3f);
                var pop = a < 1 ? Mathf.Lerp(0.6f, 1.06f, a) : 1 + 0.06f * Mathf.Exp(-(Time.time - overAt - 0.3f) * 10);
                (won ? winCard : loseCard).style.scale = new Scale(Vector3.one * pop);
                (won ? winCard : loseCard).style.opacity = a;
                for (var i = 0; i < confetti.Count; i++)
                {
                    var tt = Time.time + i * 0.7f;
                    confetti[i].style.translate = new Translate(Mathf.Sin(tt * 1.3f) * 6, Mathf.Sin(tt * 0.9f) * 8);
                    confetti[i].style.rotate = new Rotate(Mathf.Sin(tt) * 40 + i * 25);
                }
                if (won)
                {
                    shade.style.backgroundImage = Resources.Load<Texture2D>($"UI/sky_{Menus.Worlds[Menus.World].Key}");
                    shade.EnableInClassList("dark", Menus.World == World.Night);
                    sub.text = g.IsDaily ? "DAILY PUZZLE SOLVED" : $"LEVEL {g.LevelId} CLEARED";
                    var banked = Rewards.WinCoins(g.Crowd.Tips + g.ChainBonus); // what the win banked, set bonus included
                    statTips.text = $"+{banked + (g.Doubled ? g.Crowd.Tips : 0)}";
                    setTag.style.display = banked > g.Crowd.Tips + g.ChainBonus ? DisplayStyle.Flex : DisplayStyle.None;
                    var gold = g.GoldNew != null;
                    doubleBtn.style.display = !gold && !g.Doubled && g.Crowd.Tips > 0 && Ads.RewardedReady ? DisplayStyle.Flex : DisplayStyle.None;
                    doubleText.text = $"{banked + g.Crowd.Tips}";
                    statServed.text = $"{c.Trucks.Count}";
                    var m = Trails.Mult(g.BestChain, g.Targets, Trails.Worn);
                    statRush.text = g.BestChain == 0 ? "–" : m > 1 ? $"{g.BestChain} ×{m:0.#}" : $"{g.BestChain}";
                    goldCard.style.display = gold ? DisplayStyle.Flex : DisplayStyle.None;
                    if (gold && goldName.text != $"Gold {Trails.Name(g.GoldNew)}")
                    {
                        goldName.text = $"Gold {Trails.Name(g.GoldNew)}";
                        goldSub.text = $"A gold chain with {Trails.Name(g.GoldNew)} did it";
                        TrailShow.Attach(goldArt, g.GoldNew, () => shade.style.display == DisplayStyle.Flex && goldCard.style.display == DisplayStyle.Flex);
                    }
                    statMood.text = $"{g.Crowd.Mood}/{Rules.Crowd.MaxMood}";
                    var crates = g.CrateProgress; // after this win: 0 means the crate just filled
                    crateText.text = Rewards.Crates > 0 ? "Open!" : $"{crates}/3";
                    crateFill.style.width = Length.Percent(Rewards.Crates > 0 ? 100 : 100f * crates / 3);
                    nextSub.text = g.IsDaily ? "Back to the journey" : g.HasNextLevel ? $"Next: Level {g.LevelId + 1}" : "Play again";
                    if (dishRow.childCount == 0) // chain medals (canvas 67): bronze, silver, gold; NEW on the ones this win earned
                    {
                        var targets = g.Targets;
                        var best = Trails.Best(g.LevelId);
                        string[] kinds = { "bronze", "silver", "gold" };
                        for (var i = 0; i < 3; i++)
                        {
                            var earned = best >= targets[i];
                            var col = Add(dishRow, "medalcol");
                            Text(Add(col, $"medal {kinds[i]}" + (earned ? " on" : "")), $"{targets[i]}", "medalnum");
                            Text(col, earned && i >= g.MedalsBefore ? "NEW" : char.ToUpper(kinds[i][0]) + kinds[i][1..], "medalname" + (earned && i >= g.MedalsBefore ? " new" : ""));
                        }
                    }
                }
                else
                {
                    shade.style.backgroundImage = StyleKeyword.None;
                    shade.RemoveFromClassList("dark");
                    var clogged = false;
                    foreach (var t in c.Trucks)
                    {
                        clogged |= t.BayIndex != null && t.Filled >= t.Capacity;
                    }
                    var trays = c.Level.Bays + (c.ExtraBayAvailable ? 0 : 1);
                    var ad = g.CanContinue && Ads.RewardedReady;
                    loseAd.style.display = ad ? DisplayStyle.Flex : DisplayStyle.None;
                    loseView.EnableInClassList("withad", ad); // the card grows by the ad row; the buttons below move down
                    loseUndo.text = g.UndosLeft > 0 ? "Undo · free" : $"Undo · {UndoPrice} coins";
                    loseFoot.text = g.UndosLeft > 0 ? $"{g.UndosLeft} free undos left this level" : "Or watch an ad for one";
                    loseSub.text = clogged ? $"All {trays} trays are full and no truck can move." : "No truck can reach a tray.";
                    loseTip.text = !clogged ? "Then clear a lane before you park more"
                        : c.Level.Window > 0 ? "Then serve the front of the line first" // only the window makes line order matter
                        : "Then park trucks whose dish is ready to take";
                }
            }
            if (!over) dishRow.Clear();
        }

        /// <summary>Keep the bars clear of the notch / Dynamic Island and the home indicator.</summary>
        void SafeArea()
        {
            var size = root.panel.visualTree.layout.size;
            if (float.IsNaN(size.y) || size.y <= 0) return;
            var px = size.y / Screen.height;
            var sa = Screen.safeArea;
            var topInset = (Screen.height - sa.yMax) * px;
            var bottomInset = sa.y * px;
            top.style.top = 10 + topInset;
            tip.style.top = 10 + topInset + 50; // under the top bar: over the kitchen for a few seconds, never over the queue's orders
            tip.style.bottom = StyleKeyword.Auto;
            tools.style.bottom = Mathf.Max(28, bottomInset + 16); // room for the labels under the buttons
            Menus.Inset(topInset, bottomInset);
        }

        /// <summary>A label pinned to a world point, centred on it, under the win / lose card.</summary>
        Label Pin(string classes)
        {
            var l = Text(root, "", classes);
            l.PlaceBehind(shade);
            l.pickingMode = PickingMode.Ignore;
            l.style.translate = new Translate(Length.Percent(-50), Length.Percent(-50));
            return l;
        }

        /// <summary>The hearts box shakes red (mood lost) or pops (mood gained).</summary>
        public void Mood(bool lost)
        {
            mb.EnableInClassList("sad", lost);
            moodAt = Time.time;
            moodLost = lost;
        }

        float shakeUntil;
        /// <summary>Someone behind the front customer was served: the NEXT bubble shakes for a moment.</summary>
        public void ShakeNext() => shakeUntil = Time.time + 0.5f;

        public void Float(Vector3 world, string text, string cls = null)
        {
            var l = Text(root, text, "float");
            if (cls != null) l.AddToClassList(cls);
            if (cls is "sad" or "love")
            {
                // The fonts have no heart glyph: a heart icon after the number.
                var h = new VisualElement();
                h.AddToClassList("fheart");
                h.style.backgroundImage = Resources.Load<Texture2D>("UI/icon_heart_on");
                l.Add(h);
            }
            l.PlaceBehind(shade); // under the win / lose card
            l.pickingMode = PickingMode.Ignore;
            l.style.translate = new Translate(Length.Percent(-50), 0);
            // Floats born together at one spot stack upward instead of printing over each other.
            var stack = 0;
            foreach (var (_, w, b) in floats) if (Time.time - b < 0.6f && (w - world).sqrMagnitude < 1.5f) stack++;
            world += Vector3.up * 0.42f * stack;
            floats.Add((l, world, Time.time));
        }

        VisualElement mb, tipsRow, coinIcon;
        readonly List<(VisualElement e, Vector2 from, float born, int value)> coins = new();
        int pendingTips;
        float coinPopAt = -10;

        /// <summary>The serve reward: a few coins arc from the customer up to the coin counter, which ticks and pops as they land.</summary>
        public void Coins(Camera cam, Vector3 world, int tip)
        {
            if (tip <= 0 || root.panel == null) return;
            var from = ToPanel(cam, world);
            var n = Mathf.Clamp(tip, 1, 6);
            for (var i = 0; i < n; i++)
            {
                var e = Add(root, "coinfly");
                e.pickingMode = PickingMode.Ignore;
                e.PlaceBehind(paused);
                e.style.display = DisplayStyle.None;
                var jitter = new Vector2(UnityEngine.Random.Range(-14f, 14f), UnityEngine.Random.Range(-8f, 8f));
                coins.Add((e, from + jitter, Time.time + i * 0.08f, tip / n + (i < tip % n ? 1 : 0)));
            }
            pendingTips += tip;
        }

        void FlyCoins()
        {
            var to = coinIcon.worldBound.center;
            for (var i = coins.Count - 1; i >= 0; i--)
            {
                var (e, from, born, value) = coins[i];
                var age = (Time.time - born) / 0.7f;
                if (age < 0) continue;
                if (age >= 1)
                {
                    e.RemoveFromHierarchy();
                    coins.RemoveAt(i);
                    pendingTips -= value;
                    coinPopAt = Time.time;
                    Feel.Play("coin", Feel.Pentatonic(coins.Count % 4), 0.7f);
                    continue;
                }
                e.style.display = DisplayStyle.Flex;
                var k = age * age * (3 - 2 * age); // ease in-out
                var p = Vector2.Lerp(from, to, k) + Vector2.down * (90 * 4 * age * (1 - age)); // arc up first
                e.style.left = p.x;
                e.style.top = p.y;
                e.style.scale = new Scale(Vector3.one * Mathf.Lerp(1.3f, 0.8f, age));
            }
            var pt = Time.time - coinPopAt;
            tipsRow.style.scale = new Scale(Vector3.one * (pt < 0.18f ? 1 + Mathf.Sin(pt / 0.18f * Mathf.PI) * 0.25f : 1));
        }
        float moodAt = -10;
        bool moodLost;

        public void Combo(string text)
        {
            combo.text = text;
            comboUntil = Time.time + 1.4f;
        }

        /// <summary>World point to HUD coordinates, via the viewport so it also holds when rendering into a texture.</summary>
        Vector2 ToPanel(Camera cam, Vector3 world)
        {
            var v = cam.WorldToViewportPoint(world);
            var size = root.panel.visualTree.layout.size;
            return new Vector2(v.x * size.x, (1 - v.y) * size.y);
        }

        VisualElement MakeBubble()
        {
            var b = Add(root, "order");
            b.PlaceBehind(shade);
            b.style.translate = new Translate(Length.Percent(-50), Length.Percent(-100));
            b.pickingMode = PickingMode.Ignore;
            Add(b, "tail");
            Add(b, "dish icon");
            Text(b, "NEXT", "tag bold");
            Text(b, "x3", "mult bold");
            foreach (var e in b.Children()) e.pickingMode = PickingMode.Ignore;
            return b;
        }

        static Label Stat(VisualElement parent, string key, string cls)
        {
            var box = Add(parent, $"stat {cls}");
            Text(box, key, "lbl");
            return Text(box, "", "statval");
        }

        VisualElement Tool(VisualElement parent, string icon, string text, string badge, Action click)
        {
            var t = Add(parent, $"chunk tool t-{icon}");
            Icon(t, icon);
            if (text != null) Text(t, text, "label bold");
            if (badge != null) Text(t, badge, "badge bold");
            t.OnTap(_ => click());
            return t;
        }

        internal static VisualElement Add(VisualElement parent, string classes)
        {
            var e = new VisualElement();
            foreach (var c in classes.Split(' ')) e.AddToClassList(c);
            parent.Add(e);
            return e;
        }

        internal static Label Text(VisualElement parent, string text, string classes)
        {
            var l = new Label(text);
            foreach (var c in classes.Split(' ')) l.AddToClassList(c);
            parent.Add(l);
            return l;
        }

        internal static VisualElement Icon(VisualElement parent, string name, string extra = null)
        {
            var e = Add(parent, extra == null ? "icon" : $"icon {extra}");
            e.style.backgroundImage = Resources.Load<Texture2D>($"UI/icon_{name}");
            e.pickingMode = PickingMode.Ignore;
            return e;
        }
    }

    /// <summary>
    /// Every tappable thing presses in like a chunky 3D button: while the finger is down its bottom lip sinks away and
    /// the face drops by the lip's height; buttons without a lip shrink a little. Dragging (scrolling) lets go.
    /// </summary>
    static class Press
    {
        static VisualElement down;
        static Vector2 at;

        public static void OnTap(this VisualElement e, EventCallback<ClickEvent> tap)
        {
            e.AddToClassList("btn");
            e.RegisterCallback<ClickEvent>(_ => Feel.Play("click")); // every button clicks
            e.RegisterCallback(tap);
        }

        public static void Watch(VisualElement root)
        {
            root.RegisterCallback<PointerDownEvent>(e =>
            {
                Up();
                for (var v = e.target as VisualElement; v != null; v = v.parent)
                    if (v.ClassListContains("btn")) { Down(v); at = e.position; return; }
            }, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerUpEvent>(_ => Up(), TrickleDown.TrickleDown);
            root.RegisterCallback<PointerCancelEvent>(_ => Up(), TrickleDown.TrickleDown);
            root.RegisterCallback<PointerMoveEvent>(e => { if (down != null && ((Vector2)e.position - at).sqrMagnitude > 100) Up(); }, TrickleDown.TrickleDown);
        }

        static void Down(VisualElement v)
        {
            down = v;
            var lip = v.resolvedStyle.borderBottomWidth;
            if (lip >= 2)
            {
                v.style.height = v.resolvedStyle.height - lip; // the bottom edge stays put; the face sinks onto it
                v.style.borderBottomWidth = 0;
                v.style.translate = new Translate(0, lip);
            }
            else v.style.scale = new Scale(new Vector2(0.94f, 0.94f));
            Feel.Haptic(Feel.Buzz.Light);
        }

        static void Up()
        {
            if (down == null) return;
            down.style.height = StyleKeyword.Null;
            down.style.borderBottomWidth = StyleKeyword.Null;
            down.style.translate = StyleKeyword.Null;
            down.style.scale = StyleKeyword.Null;
            down = null;
        }
    }
}
