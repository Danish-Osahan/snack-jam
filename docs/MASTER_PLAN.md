# Snack Jam — Master Plan

**Date:** 2026-11-16
**Status:** Proposed. Sections marked **DECISION** need the owner's sign-off before work starts.
**Audience:** the owner, and any coding agent picking this project up cold. Read `AGENTS.md` at the repo root first for commands and code conventions.

This document supersedes the roadmap parts of the two earlier docs where they conflict:

- `docs/rnd/2026-11-15-bus-jam-puzzle-rnd.md` — market research (still valid)
- `docs/superpowers/specs/2026-11-15-food-truck-sandfall-jam-design.md` — design spec v1 (rules in §5 are changed by §3 below)

---

## 0. Where we are

| Item | State on 2026-11-16 |
|---|---|
| Playable build | Phaser 3 + TypeScript + Vite browser prototype in `prototype/snack-jam/` |
| Content | 30 levels (JSON): 4 hand-written tutorials, 26 generated |
| Rules engine | Pure TypeScript in `src/game/`, no engine dependency, 105 passing tests |
| Look | Portrait layout, code-drawn trucks and ingredients, animations, undo. No real art, no sound |
| Mobile app | None |
| Ads / IAP / analytics | None |
| Known problem | Under Rules v1 the game was too easy (see §3). **Rules v2, the solver, hints, the difficulty bot, the generator and 30 levels were built on 2026-11-16** (phase 1). Not yet playtested |

---

## 1. How we are different

### 1.1 The market, honestly

The genre is "parking jam + color match": tap vehicles out of a jammed lot into a few waiting bays, fill them with matching-color things, clear the lot. It is proven and crowded.

Listings checked on the US App Store on 2026-11-16:

| Game | Ratings | Notes |
|---|---|---|
| Bus Escape: Traffic Jam | 4.6, 142K | Most ad complaints |
| Bus Traffic Fever | 4.7, 92K | Harder, IAP-heavy, timed levels |
| Bus Fever Party | 4.7, 29K | ~220 levels, +20 per update |
| Color Puzzle Jam | 4.9, 13K | Seasonal events |
| **Jam Bus: Sandfall** | 4.5, 11K | **Buses collect layered colored sand. Same idea as our "sand" twist.** |
| Bus Crowd | 4.8, 919 | Route pass, daily login |

**Consequence:** "sand piles" is not a unique selling point. Jam Bus: Sandfall shipped it. Our original spec assumed it was. The difference has to come from elsewhere.

### 1.2 What players complain about in every one of these games

1. Ads required to pass levels (extra slot behind a 30–90 s ad; one reviewer watched 7 ads on one level).
2. A difficulty wall around level 35–40 that forces boosters.
3. Ads that freeze, cannot be closed, or lose progress.
4. Colors too similar (red/pink, green/teal). No colorblind support in any listing.
5. No undo. Players ask for it.
6. Timed levels.
7. Crashes (Jam Bus: Sandfall specifically).

### 1.3 Our position: "the fair jam puzzle"

| Pillar | What it means in the product | Status |
|---|---|---|
| **Fair** | Free undo. Free hints (limited per level, more via optional ad). No level ever requires an ad or purchase to beat — the solver proves every level is beatable with zero boosters. No timers | Undo built. Hints and proof pipeline planned |
| **Readable** | Every color has its own shape. Works in greyscale | Built |
| **A real choice each move** | Several piles visible at once. The player chooses which pile to dig, not just which vehicle to release (bus games have one fixed passenger queue) | Needs Rules v2 (§3) |
| **Own identity** | Food trucks and ingredients, not buses and stick people. Orders, recipes, kitchens as the theme for events and cosmetics | Theme set, art pending |
| **Stable** | Small download (target < 60 MB vs 240–600 MB for competitors), works offline, no ad freezes | Design constraint |

Store one-liner: *"The food-truck jam puzzle with undo, hints and no ad walls."*

What we deliberately copy: the core loop, booster economy shape, remove-ads purchase, seasonal events, biweekly level drops. These are genre conventions, not anyone's property. We do not copy any specific game's levels, art, names, or UI.

---

## 2. Decisions needed

| # | Decision | Recommendation | Why |
|---|---|---|---|
| D1 | Approve Rules v2 (§3) | Yes | The game cannot be made hard under v1 rules |
| D2 | Route to the stores (§4) | **Decided 2026-12-16: Unity now** (Unity 6.7 LTS, URP). The web prototype stays as the design lab | The game is going 3D (Blender trucks, stands, people), which the Capacitor/Phaser route cannot carry. Earlier recommendation was Capacitor first |
| D3 | Final name | Check "Snack Jam" for store and trademark conflicts before art is made | Renaming after assets exist is expensive |
| D4 | First platform | Android first | Cheaper account, faster review, easier soft launch |
| D5 | Art style (§7) | 2D pre-rendered sprites with a chunky toy look | Fits Phaser, small download, cheap to produce |

---

## 3. Gameplay: Rules v2 (making it hard)

### 3.1 Why v1 is easy

1. The game picks the bay for the player (auto-assign to the matching pile).
2. Bay `i` can only scoop pile `i`, so trucks never compete for anything.
3. Every truck faces north and can usually leave immediately. The lot is not a puzzle.
4. Truck capacity always equals its color run exactly, so a truck never waits in a bay.
5. Levels have 2–5 trucks.

### 3.2 Rule changes

| Rule | v1 | v2 |
|---|---|---|
| Bay ↔ pile | Bay `i` scoops only pile `i` | Bays are a shared buffer. A parked truck scoops its color from the **bottom of any pile** |
| Bay assignment | Prefers matching pile | Lowest free bay. Position has no gameplay meaning |
| Scoop order | n/a | After every action, repeat until nothing changes: for each parked truck in bay order, take matching cells from pile bottoms, left to right |
| Exits | Only off the north edge | Truck drives in its facing direction; leaving the grid on **any** edge counts as an exit |
| Truck size | 1 cell | 1 or 2 cells long (length along its facing) |
| Lose | No deploy, no scoop, no useful Extra Bay | Same |
| Extra Bay | Only while bays < pile count | Always allowed once per level (bays no longer map to piles) |

Three pressures now pull against each other: few bays, colors buried under other colors, and needed trucks stuck behind others.

### 3.3 Mechanics introduced over time

One new mechanic about every 10–15 levels, each with its own tutorial level.

| Level | Mechanic |
|---|---|
| 1 | Tap a truck, it fills and leaves |
| 4 | Buried colors, bays as buffer |
| 8 | Trucks facing all four directions |
| 15 | Long (2-cell) trucks |
| 25 | Mystery ingredients (hidden until they reach the pile bottom) |
| 40 | Frozen ingredient (thaws when the cell below it is scooped) |
| 55 | Garage (spawns queued trucks one at a time into a cell) |
| 70 | Locked truck and key truck |
| 85 | Mystery trucks (color hidden until path is clear) |

No timers. No move limits.

### 3.4 Measuring difficulty

Difficulty is measured, not guessed. A script plays each level 1,000 times with random legal taps and records the win rate. The existing solver (`tests/levelsSolvable.test.ts`) proves a zero-booster solution exists.

| Band | Random-play win rate | Use |
|---|---|---|
| Tutorial | 80–100% | New mechanic introductions |
| Easy | 40–80% | Relief levels |
| Medium | 15–40% | Default |
| Hard | 3–15% | Every 5th level, marked "Hard" in the UI |
| Rejected | 0% unsolvable, or solver finds no path | Never ships |

Curve shape is a sawtooth: three or four medium, one hard, one easy.

---

## 4. Getting to the App Store and Play Store

### 4.1 Recommended route (D2)

**Stage A — Capacitor.** Wrap the existing web build in a native shell.

- `npm run build` produces `dist/`; Capacitor copies it into Android and iOS projects.
- Plugins: `@capacitor-community/admob` (ads), RevenueCat's Capacitor SDK (purchases), `@capacitor/haptics`, `@capacitor/preferences` (save data), Firebase Analytics.
- Ships in weeks. The rules engine, levels and UI are reused as they are.

**Stage B — Unity rewrite, only if earned.** Trigger: soft launch shows D1 ≥ 35% and D7 ≥ 12%, and the web build is the thing limiting growth (frame rate on low-end Android, ad mediation yield, or a need for real 3D). The level JSON and written rules port directly; `tests/golden/` replays guard against drift.

| | Capacitor now | Unity now |
|---|---|---|
| Time to store | 2–4 weeks | 2–3 months |
| Code reuse | All | Rules and levels only |
| Coding-agent fit | Strong (TypeScript) | Weaker (editor-driven work) |
| Ad mediation | AdMob, basic mediation | Best in class (LevelPlay, MAX) |
| Look | 2D sprites | Real or fake 3D |
| Risk | May need a rewrite later | Months spent before knowing if anyone stays |

### 4.2 Store checklist

Costs and policies must be re-verified at submission time; store rules change.

- [ ] Google Play developer account ($25 once). New personal accounts must run a closed test with a minimum number of testers for 14 days before production access — start this early.
- [ ] Apple Developer Program ($99/year). Needs a Mac with Xcode (available).
- [ ] App ID / bundle ID, signing keys stored outside the repo.
- [ ] Privacy policy URL and support URL (a free static page is enough).
- [ ] `app-ads.txt` hosted on the developer website listed in the store.
- [ ] Consent: Google UMP for GDPR regions; App Tracking Transparency prompt on iOS.
- [ ] Play Data Safety form and Apple privacy nutrition labels (ads + analytics SDK data).
- [ ] Audience: content is suitable for all ages, but **target audience is 13+**. Do not enroll in family/kids programs; they restrict ad SDKs.
- [ ] Store assets: icon, 6–8 screenshots, feature graphic, 15–30 s gameplay video.
- [ ] Save data survives app updates; game works fully offline.

---

### 4.3 Unity project (started 2026-12-16)

- Project: `unity/SnackJam` (Unity 6000.7.0f1, URP, portrait). Code in `Assets/_Project/`.
- `Scripts/Rules` (`SnackJam.Rules`): the rules engine, crowd, VIP and solver ported to pure C#, no Unity dependency.
- `Scripts/Game` (`SnackJam.Game`): Unity-side code; for now the level loader.
- Levels and golden traces come from the web prototype: `npm run export:unity` writes `Resources/Levels/level-NN.json` and `Tests/EditMode/Golden/traces.json`. Edit levels and rules in TypeScript first, re-export, then make the C# match.
- Parity: the EditMode tests replay a solver win and a seeded random game (illegal taps, undo, extra bay, losses) on all 30 levels and compare every step's events, position, phase and crowd tips with the TypeScript. They also check the solver and hint return identical taps.
- Run the tests headless: `Unity -batchmode -nographics -projectPath unity/SnackJam -runTests -testPlatform EditMode -testResults unity/test-results.xml`.
- Not yet installed: the iOS and Android build modules.

## 5. Levels

| Milestone | Levels | Mechanics live |
|---|---|---|
| Rules v2 playtest | 30 | First 4 |
| Soft launch | 100 | First 8 |
| Global launch | 200 | All 9 |
| Live | +20 every two weeks | Rotating, plus event levels |

For reference, Bus Fever Party is at about 220 levels and adds 20 per update.

Hand-writing 200 levels is not realistic. The pipeline:

1. **Generator** — script builds a level from parameters (grid size, truck count, colors, bay count, pile depth, mechanics allowed) by working backwards from a solved state.
2. **Solver** — rejects anything without a zero-booster solution.
3. **Difficulty bot** — assigns the band from §3.4.
4. **Human pass** — play it, keep or discard, adjust. Roughly one in three generated levels should survive.
5. **Order** — arrange survivors into the sawtooth curve.

Levels stay as JSON in `src/levels/`. Schema changes for v2: optional `length` on trucks, optional `hidden`/`frozen` flags on ingredients, optional `garages`, `locks`. Bump a top-level `schema` number when the format changes.

After level 200, players get the daily puzzle and event levels while new packs are built.

---

## 6. Ads and purchases

### 6.1 Rules we hold ourselves to

- No ad is ever required to finish a level.
- No ad during a level. No ad after a loss.
- No interstitial before level 15.
- Extra Bay is free once per level. Further uses cost coins or an optional rewarded ad.

### 6.2 Placements

| Type | Where | Limit |
|---|---|---|
| Rewarded (opt-in) | Extra hint beyond the free ones; second Extra Bay; double coins on the win card; daily bonus | Player-initiated only |
| Interstitial | After a win, before the next level | From level 15; at most one per 3 levels and one per 120 s |
| Banner | None | Banners earn little and cover the board |

### 6.3 Purchases

| Product | Price guide |
|---|---|
| Remove Ads (interstitials off, rewarded stay optional) | $4.99–$6.99 |
| Starter pack (coins + boosters, one-time) | $1.99 |
| Coin packs | $1.99 / $4.99 / $9.99 |
| Truck skin packs (cosmetic) | $1.99–$3.99 |

Competitors charge $7–13 to remove ads and sell packs up to $40. We price below them on purpose; it supports the "fair" position.

### 6.4 Technical integration

- One module, `src/services/ads.ts`, exposing `showRewarded(placement): Promise<boolean>` and `maybeShowInterstitial(context)`. Game code never touches the SDK directly. A no-op implementation is used in the browser and in tests.
- Same pattern for `src/services/purchases.ts` and `src/services/analytics.ts`.
- Frequency caps and placement on/off switches come from Firebase Remote Config so they can be tuned without a release.
- Start with AdMob alone. Add mediation (AppLovin MAX or LevelPlay) once daily users justify it.
- Use test ad unit IDs in development. Real IDs live in environment config, not in the repo.

### 6.5 Analytics events (minimum)

`level_start`, `level_win`, `level_fail` (with trucks remaining), `undo_used`, `hint_used`, `booster_used`, `ad_offered`, `ad_watched`, `ad_failed`, `purchase`, `session_start`, `tutorial_step`. These produce the level funnel, which is the main tool for fixing difficulty spikes.

---

## 7. Real assets

### 7.1 What is needed

| Group | Items |
|---|---|
| Trucks | 1 base truck × 5 colors, 1 long truck × 5 colors, 4 facings each (or one sprite rotated), mystery truck, locked truck |
| Ingredients | 5 types (one per color and shape), mystery, frozen |
| Board | Lot surface, parking cell, bay, hopper, blocker crate, garage, lane markings |
| UI | Buttons, panels, icons (undo, hint, retry, settings, coin), level map tiles, win/lose cards |
| Effects | Scoop puff, fill sparkle, confetti, truck exhaust |
| Audio | Tap, engine start, scoop tick (pitch rises per cell), bay full, win jingle, lose sting, one music loop. Plus haptics |
| Store | Icon, screenshots, feature graphic, video |

### 7.2 Style (D5)

Chunky toy look, thick shapes, flat shading with one highlight and a soft shadow, top-down with a slight tilt. Each ingredient keeps its shape from the prototype: tomato (circle), blueberry cube (diamond), lettuce (triangle), cheese (square), onion (star). Colors stay those in `src/colors.ts`.

### 7.3 Production

1. **Style sheet first.** One truck and one ingredient taken to final quality, approved, then used as the reference for everything else.
2. **Source.** Either: model in Modly (image → 3D mesh, local, free) and render fixed-angle sprites in Blender; or generate 2D sprites directly. Both end as PNGs. The Modly route gives matching angles and easy recolors, and the meshes are reusable if Unity happens later.
3. **Pack.** Sprites into one texture atlas (Free Texture Packer or TexturePacker) at 3× logical size to match `RES` in `src/config.ts`.
4. **Audio.** CC0 packs (Kenney, Freesound CC0) to start. Convert to `.m4a` + `.ogg`.
5. **Ledger.** Every file gets a row in `assets/MANIFEST.md`: file, source, tool or prompt, date, license. Nothing ships without a row. Never use assets extracted from another game.

### 7.4 Where assets plug into the code

The prototype was built so this is a contained change:

- `src/scenes/BootScene.ts` — add `preload()` for the atlas, audio and fonts.
- `src/ui/BoardView.ts` — `makeTruck()` and `makeSandCell()` are the only places trucks and ingredients are drawn. Replace the `Graphics` calls with atlas sprites; keep the function signatures. The static board (hoppers, bays, cells, blockers) is drawn in the `BoardView` constructor.
- `src/ui/kit.ts` — `button()` and `label()` are the only UI primitives. Swap to nine-slice sprites and a bundled font there.
- `BoardView.play()` — add sound and haptic calls next to each animation step.

---

## 8. Engagement

### 8.1 Inside a level (seconds)

- Every tap gives motion, sound and a haptic tick.
- Scoop sound pitch rises with each cell; a full truck gets a bigger payoff.
- Trucks that can currently move have a subtle idle bounce, so the board is readable.
- Losses show how close the player was ("2 trucks left") and offer Undo first, Retry second.

### 8.2 Across a session (minutes)

- Sawtooth difficulty (§3.4). Hard levels are labelled and pay more coins.
- A new mechanic roughly every 10–15 levels.
- Win streak counter with a small escalating coin bonus. Losing the streak costs nothing else.
- Level map showing progress and what unlocks next.

### 8.3 Across days

| Feature | Phase |
|---|---|
| Daily puzzle: one seeded level for everyone, share result as emoji grid | Soft launch |
| Daily login reward | Soft launch |
| Truck skins and lot themes earned by play or bought | Soft launch (few), expand later |
| Weekly event: themed level pack with a cosmetic reward | Global launch |
| Leaderboard for the daily puzzle (fewest moves) | Global launch |
| Push notifications: daily puzzle ready, streak about to lapse (opt-in, max 1/day) | Global launch |

Not planned for v1: multiplayer, battle pass, lives/energy system. An energy system conflicts with the "fair" position.

### 8.4 Retention rules (agreed 2026-12-16)

Theme is **Street Food Festival** (screen preview: https://claude.ai/artifact/XdNnymDou49AkwQEhaKKtE). Core feeling: boredom plus the itch for a small, tidy win. Core action: play one level. Goal is habit-forming but fair.

| Step | Rule | Build |
|---|---|---|
| 1. Trigger | Notification copy names a reward, never guilt: "Your Night Market crowd is lining up: 3 trucks waiting", "Today's daily puzzle is ready", "Your Lanterns stall is 1 level away". Opt-in, max 1/day, timed to the player's usual play hours. Ask permission after the first win, never at launch | `src/services/notifications.ts` (store phase) |
| 2. One tap | Play continues the next unbeaten level: 1 tap from Home. Biggest button, bottom, thumb reach. Streak counts after one level or the daily puzzle | Home, `save` module |
| 3. Defaults | First launch drops straight into level 1, no menu. Sound, music, vibration and colour-blind shapes default on | Boot / Home |
| 4. Variable reward | The reward is the festival growing. Coins vary per win; occasional surprise-customer tip; a mystery crate every few levels (paint, decoration, truck); bigger payouts on hard levels | Win card, save |
| 5. No dead ends | Win: biggest button is Next level. Lose: Undo first. After the last level: daily puzzle, tap-count replays of hard levels, countdown to the next pack. Never an "it's over" screen | Win, Lose, level end |
| 6. Stored value | Everything persists: progress, festival stalls, truck garage, stats, streak, daily history. Local save first, cloud save in the store build | `save` module |

Lines we do not cross: guilt notifications; paid randomness (crates come from play only, never bought); selling streak protection or punishing a lost streak; auto-starting a level without a tap; rigged near-misses to sell boosters.

Prototype gaps found on 2026-12-16: nothing is saved (a refresh loses progress); Play takes 3 taps; the last level ends on "All levels done".

### 8.5 Theme v3: kitchen, not sand (agreed 2026-12-16)

The rules stay the same. Only the fiction and the art change. Sand silos become **serving stands of dishes** and the lot becomes a festival picnic cloth.

| Rules term (code) | Player-facing name | Look |
|---|---|---|
| Silo | Stand | Stepped serving stand; front step is served first |
| Unit / layer of a colour | Dish | Coloured plate: red pizza, green salad, blue blueberry pie, yellow burger, purple ube donut |
| Spill | Chef's shuffle | A chef moves the back dish to a stand 2+ dishes shorter |
| Hidden layer | Covered dish | Silver lid, revealed at the front step (Winter Fair) |
| Truck | Food truck | One shape per dish (`truck3`): pizza oven van, salad pickup, retro pie van, burger diner, donut parlour. Same five in every level so players learn them; variety comes from length (1 or 2 cells), paint skins from the Garage, and chapter extras. |
| Bay | Serving tray | Wooden tray in front of the stands |

People matter as much as the board: customers queue and react (cheer, wave, eat, impatient, sad), and chefs work the stands. Art lives in `art/blender/snackjam_v2.py` (`dish`, `tiered_stand`, `person2`, `market`). 
**Crowd (built in the prototype, 2026-12-16; `src/game/crowd.ts`, `src/ui/CrowdView.ts`).** One customer per truck, queued in a fixed per-level order (seeded by level id). The front customer shows their order. Every truck that drives off serves one customer:
- If it's the front customer's order (a match), the tip is 2 + mood and mood goes up 1. At full mood (5) tips double: the "festival rush".
- Otherwise the first customer who ordered that dish is served for a tip of 1, the skipped front customer grumbles, and mood drops 1.

The crowd never changes win or lose, so the solver and level generator are unaffected. It is an optional skill layer for players who want high tips. Undo rewinds it. Reactions: idle bob, gasp on a blocked tap, jump and hearts on a match, hands on hips when skipped, fidgeting after 7 s idle, and cheering or sad at the end.

Retention ideas shown on the preview canvas (2026-12-16):
- Play goes straight to the board in one tap; the Level intro only appears when a level brings something new.
- The gameplay header shows crowd mood and tips plus a mystery-crate counter.
- A gold VIP customer sometimes asks for triple tips.
- The win screen shows variable tips, opens a crate every few levels, shows progress to the next stall, has a big "Next level" button with the next level's name, and a default-on "ping me for tomorrow's special" toggle.

**VIP food critic (built in the prototype, 2026-12-16).** Levels with 5+ trucks hide one VIP in the queue, at a fixed spot per level (3rd to 5th in line). The VIP wears gold with a beret and shades, has a spinning star overhead and a gold "x3" order bubble that shows before they reach the front, so players can plan. If the VIP's order is served while they're at the front, the tip is tripled, with confetti and a screen shake. Skipping them while they're at the front costs 2 mood instead of 1.

People v4 (`person3` in `art/blender/snackjam_v2.py`, renders `people_v4.png` and `reactions_v4.png`): tapered torsos, outfits, hands with thumbs, noses, iris colours, body types (kid, tall, round, elder), accessories, and the VIP critic.

Order bubbles show every visible customer's dish as a rendered picture (`art/blender/renders/dish_*.png`, copied to `prototype/snack-jam/public/dishes/`); the front one is bigger with a NEXT tag. When the last order is served, a few customers walk back in to cheer. Lifetime tips are kept in localStorage until the real save system exists.

Hints follow orders: `hintLine` in `solver.ts` runs an order-aware search (it tries moves that serve the front customer first, with a VIP counting triple) next to the plain search, and keeps whichever line earns more tips. Across all 30 levels the order-aware search alone gets 115 front-of-queue serves against 106, and 844 tips against 737. It's greedy, not an optimal-tips search.

---

## 9. Roadmap

Each phase has an exit gate. Do not start the next phase until the gate passes.

| Phase | Work | Exit gate |
|---|---|---|
| **1. Rules v2** | Implement §3.2. Difficulty bot. Generator v1. 30 levels. Hints | Bot shows the intended curve; 45+ tests pass |
| **2. Playtest** | 10 people, script in `docs/playtest/` | ≥ 7 of 10 want another session; nobody confused after level 3; at least half fail a level and retry |
| **3. Art and audio** | Style sheet, full asset set, atlas, sound, haptics | Looks like a store game in a screenshot |
| **4. App shell** | Capacitor, save data, settings, level map, analytics, ads and purchases behind service modules with test IDs | Installs and runs offline on a real Android phone and an iPhone |
| **5. Content** | Mechanics to level 70, 100 levels, daily puzzle, login reward | 100 levels pass solver and bot |
| **6. Soft launch** | Android, 1–2 countries, small ad spend or organic short video | D1 ≥ 35%, D7 ≥ 12%, crash-free ≥ 99% |
| **7. Decide** | Scale, fix, or stop. Unity question (§4.1 Stage B) answered here | Written decision with the numbers |
| **8. Global** | iOS, 200 levels, events, leaderboard, biweekly level drops | — |

Kill criteria: playtesters say "just another bus game" after Rules v2; or D1 < 25% after two tuning rounds in soft launch.

---

## 10. Risks

| Risk | Mitigation |
|---|---|
| Seen as a clone | Lead store page and ads with undo/no-ad-walls and the food theme, not with "jam" |
| "Fair" earns less per player | Accept lower revenue per user for better retention and ratings; verify in soft launch; ad caps are remote-configurable |
| Level production stalls | Generator + bot before any hand-authoring at scale |
| WebView performance on cheap Android phones | Test on a low-end device in phase 4; atlas and object pooling; Unity is the fallback |
| Store rejection or account delay | Start developer accounts and Play closed testing during phase 3 |
| Name conflict | D3 before art |

---

## 11. Budget (rough)

| Item | Cost |
|---|---|
| Google Play account | $25 once |
| Apple Developer Program | $99 / year |
| Art and audio | $0–$300 (free tools and CC0 first) |
| Static site for privacy policy and app-ads.txt | $0 |
| Soft launch user acquisition | $0–$1,500 |
| Firebase, AdMob, RevenueCat | Free tiers at this scale |
