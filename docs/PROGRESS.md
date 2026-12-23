# Snack Jam — Progress log

Living list of what is done and what is still open. Update it at the end of every work session.
Read `AGENTS.md` first (commands, rules), then this file, then `docs/MASTER_PLAN.md` for the long plan.

**Last updated:** 2026-12-22 (ad fixes, tester bugs, level audit). Branch `rules-v2`, uncommitted changes since 2026-12-21, **not pushed**.

---

## Rules for whoever works on this

- Push only when the owner asks, only to the personal origin (`Danish-Osahan/snack-jam`) with the repo-local deploy key. Never the company account or email. Commit only when asked.
- Never commit `Assets/Resources/GameAnalytics/Settings.asset*` (secret key, gitignored).
- Design on the canvas artifact first, then match Unity to it. Keep the existing game UI system (no restyling).
- Download size budget: under 100 MB. Report size impact of every change.
- Android ships too (build later, keep code portable).
- Retention: crates from play only, never sell streak protection, no guilt notifications.
- Unity editor must be closed for headless runs; one Unity batch run at a time.
- Any change agreed or raised in a discussion gets a ticket in `docs/BOARD.md` before moving to another topic. Move it to Done when built.

---

## To do

The work list lives in **`docs/BOARD.md`** (tickets SJ-n: To do / In progress / Done). This file keeps the history.

---

## Done

### Core game (committed)
- Rules engine ported to C# (`Scripts/Rules`), EditMode tests.
- Podium queue, HUD, coin flight, win/lose screens. Tutorial hand on levels 1–3.
- Home screen, Journey map, new-player flow. Rewards, garage decals, ads with consent (test IDs).

### Worlds and levels
- Levels 1–60 curated (Night Market). Levels 61–2060 generated into `Resources/Packs/pack-01..20.txt` (100 per pack), best chain per level in `chains.txt`. All packs 4.5 MB raw, ~241 KB gzipped.
- Generator difficulty fixed: random-play win-rate bands easy ≥0.4, medium 0.15–0.4, hard 0.03–0.15; saw pattern 5 easy / 10 medium / 5 hard per 20 levels. Second mechanic never mixed on easy, 50% on medium, always on hard from lap 1; generator eases off when a level comes out too hard. Packs now 0–2 off-band each (was 57–71). Totals 508 easy / 994 medium / 498 hard.
- World mapping (`Generator.WorldOf`): 1–60 Night, 61–100 **Red Canyon**, 101+ cycles Night/Beach/Snow/Park every 20 levels.
- **Red Canyon world + locked trucks twist**: padlock on a truck until the truck carrying its key has left (`TruckDef.LockedBy`, `Board.ExitBlock` returns `Locked`, `GameController.IsLocked`, validator checks). Locks per level `min(3, 1 + tier/2 + hard)`, no second mechanic in the first 20 Canyon levels. Level 61 tutorial text. Tap on a locked truck wiggles it + "Locked! Free its key"; padlock pops off with "Unlocked!".
- Canyon look: warm sand palette, cactus / red rock / palm props, `kitchen_canyon`, `isle_desert` island, warm home sky (`UI/sky_desert.png`), padlock art on the level-intro twist card.
- Island designs for four new worlds (Blender `art/blender/island.py`, renders in `art/blender/renders/`): Canyon, Harbour, Blossom, Harvest. On canvas board 69.
- Home: chapter progress bar uses 10 segments for long worlds (was 40 dashes). Balloon on Canyon island moved clear of the text.
- Vehicles are themed per world: Night = food truck, Beach = surf van, Snow = snowcat, Park = tuk-tuk, **Canyon = desert jeep** (`vehicles.py` `jeep`, roof rack + fuel cans so it reads from above). Truck **colours stay the same in every world on purpose**: colour = which dish it carries, the core matching rule.
- Padlock and key are Blender models (`padlock.fbx`, `lockkey.fbx`, white "Tint" parts coloured per lock pair in `BoardView.Tint`). Jeeps + lock models add ~3.5 MB uncompressed to the build (~64 MB Data folder total).
- Customer queue sits `BoardView.CrowdDrop` (0.7) lower than the design spot, into the space above the tools; framing ignores the drop. Padlock floats over the roof and spins like its key.
- Camera: level framing widened so the ring road shows fully on both sides (`BoardView.ViewWidth`, `GridWidth*S + 3.6`). Board is ~15% smaller than before.

### Overnight 2026-12-21
- **Save bug fixed**: a win's coins, crate step and unlocked level were never flushed to disk (`PlayerPrefs.Save`), and nothing saved when the app went to the background. Mobile OSes kill suspended apps without a quit, so progress could be lost. Now saved on every win and on pause.
- **Economy QA through the real screens** (`Tests/PlayMode/EconomyJourneyTests.cs`): from an empty save, clicks the actual buttons: Shop hint purchase, Garage style buy + wear, can't-afford case, wins a level (coins, crate fills, next level unlocks), reloads the app (everything kept), opens the crate from Home (prize paid), daily treat once a day. Passes.
- **Levels 61–100 audited and regenerated** (`Editor/LevelAudit.cs`, report in `docs/levels/audit-61-100.md`). Found 6 levels where the padlock changed nothing. Generator now rejects decorative locks (`Generator.LockMatters`: removing the locks must raise random-play wins by ≥0.06), measures with 600 runs. Result: 0 decorative locks; 4 band-edge levels relabelled to their measured band. Band split 61–100: 10 easy / 18 medium / 12 hard. Regenerate a range: `ONLY=61-100 ... -executeMethod LevelPacks.Write`.
- **Red Canyon music**: own loop (twangy E-minor cowboy line, loping bass, woodblock hoofbeats), synthesized in `Feel.cs` like the others, 0 bytes of download.

### Three more worlds (2026-12-21, day) — owner said "use your picks"
- **World order**: 1–60 Night (curated), 61–100 Red Canyon, 101–140 **Blossom Garden**, 141–180 **Harbour**, 181–220 **Harvest Farm**, then 40-level visits to all eight worlds in turn (`Generator.WorldOf`, `Generator.FirstOf`). Each new world's first 20 levels use its twist alone; its first level is the lesson (tutorial text + twist card).
- **Blossom — tied trucks** (`TruckDef.TiedTo`, both name each other): tapping either drives both out; both roads must be clear (each ignores the other's body) and two trays must be free. Pink ribbon with a bow between their roofs. Blocked tap: the one whose road is blocked bumps, "Tied! Clear both roads"; "Tied pair needs 2 trays!".
- **Harbour — ferry** (`LevelDef.Ferry` = W or E): trucks leaving that side board it; at 2 aboard it sails and is back after 2 more exits (`ParkingGrid.FerryHolds/FerryAwayFor`). While away that side's trucks get `ferry_away`. Water + slip beside the ring road, ferry model sails off and returns, "Ferry 1/2" / "Ferry back in N" label.
- **Harvest — tractor** (`LevelDef.Tractors`): after every truck leaves, each tractor rolls one cell along its facing if free; at the edge it **turns round** (changed from the proposal's "stops": a stopped tractor is just a blocker). No mystery trucks with tractors (a tractor can re-block a revealed road).
- Ferry load/return and tractor positions depend on leaving order, so they are in `StateKey` (only when present: golden traces unchanged).
- Generator: `TwistMatters` (was LockMatters) rejects any twist that does not lower random-play wins by ≥0.06. Ribbon pairs are chosen so the generator's own leaving order works (earlier truck's road clear of everything placed between them, fronts ≤3 cells apart). Ferry side = the side more trucks face, needs ≥3. Tractors on empty cells on the most roads.
- Faster generation: candidates are screened with 150 random runs and only near-band ones measured with the full count; `LevelPacks` generates on every core (plain threads).
- Art (Blender, `world_v2.py -- blossom harbour harvest newvehicles`): vehicles **kei** mini truck (Blossom), **portvan** fish van (Harbour), **farmtruck** pickup (Harvest), each 5 colours × 3 lengths, body colour on top so colours read from above; kitchens; props cherry, stone_lantern, crates, bollard, hay_bale, pumpkins; twist models bow, ferry, tractor. Islands exported (`isle_blossom/harbor/autumn`), home skies, splash colours, twist-card art, music loops (koto pentatonic, sea shanty, hoedown; 0 bytes).
- Levels 101–220 regenerated (300 attempts, 600 runs, twist must matter): 6 of 120 landed off their saw band and are labelled with what they measure. Generation took ~80 min on 8 cores (tractor levels slowest).
- Ferry levels frame 2.8 wider so the water and ferry fit beside the ring road.
- **Size**: iOS Data folder 64 → 78 MB (+13 MB: 45 vehicles, 3 kitchens, props, 3 islands). Still under 100 MB, but tinting vehicles (below) is now worth doing.

### Tests last run (2026-12-21)
- EditMode 222/222 (new: tied pair, tied pair needs 2 trays, ferry sails and returns, tractor rolls and turns, new worlds bring their twists, music 0–7). PlayMode 21/21 (new `NewWorldsPlay`: lesson twist card, board, mid-play and a win for 101/124/141/164/181/204; captures in `unity/captures`). iOS simulator build OK, installed; Blossom splash checked.

---

- **Softer sounds** (`Feel.cs`): truck sets off = marimba bop, arrives = felt thump, dish loads = kalimba pluck that climbs a pentatonic scale as the truck fills, coins = soft bell stepping up the same scale, truck leaves = low-passed whoosh plus two soft bells. No hiss, no high clicks; every clip fades to zero. Pitch wobble cut to ±1% so scales stay in tune. 0 MB (synthesised at runtime).
- **Recorded music and truck/button sounds** (picked by ear, 2026-12-21): free Pixabay tracks (licence allows use inside a game, not standalone resale), cut to ≤80 s with fades and loudness-matched, in `Resources/Audio/` as `music0..8.mp3` (0 night Good Night Lofi, 1 snow Let it Snow Music Box, 2 beach Coconut Island, 3 park Happy Ukulele, 4 canyon Cowboy Riding, 5 blossom Relaxing Koto, 6 harbour Seven Seas Shanty, 7 harvest Upbeat Country, 8 menu theme Children Ukulele Upbeat), `drive.wav` (drive-by whoosh when a truck pulls away), `click.wav` (every button). `Feel` loads a recorded clip by name first and falls back to the synth. `Editor/AudioImport.cs` streams music as mono Vorbis q0.4, effects as mono ADPCM. Size +4.8 MB (Data 77.7 → 82.4 MB). Every menu page plays the menu theme; levels play their world's track. Candidates kept locally in `audio-candidates/` (git-excluded). The synth engine hum was dropped (too buzzy).
- **Levels 221–2060 regenerated** for the new world order (finished 2026-12-21, ~10 h for packs 6–20). 52 of 1500 off their saw band, labelled with what they measure. EditMode 222/222 after.
- **All 2060 levels audited** (`AUDIT_FROM=1 AUDIT_TO=2060 … LevelAudit.Run`, parallel, ~2 h; report `docs/levels/audit-1-2060.md`; `AUDIT_IDS=a,b` audits a list). 0 unsolvable. Found 133 twists that did nothing: the pack run screened with 120 plays, so across 150–300 candidates a dud passed by luck, and the off-band fallback skipped the check. Fix: `TwistMatters` now confirms on 2400 fresh plays each way (≥0.05), fallback must pass it too. Regenerated 161 levels (duds, ≥0.06 off band, 1913's one-move start; `ONLY=` takes lists now, ~6 h). Re-audit: last dud (761) confirmed at 5000 plays and regenerated with 109; now +0.22 / +0.12. Left on purpose: ~230 levels within 0.06 of a band edge (noise), lesson levels 141/181 (twist alone), hand-made 1 and 4. Audit's own twist test (1000 plays, <0.02) can false-flag; verify at 5000 before regenerating.
- **Tie is a rope** (`BoardView.Rope`): 12 verlet points pinned to both roofs, so it sags, swings when trucks hop or bump, follows them to the trays, goes taut and snaps when they pull apart. Bow rides the middle.

- **Ad fixes (2026-12-22):** lose screen has a continue: a rewarded ad (`continue` placement) takes back the last 3 moves, free, once a level (`SnackJamGame.Continue`, PlayMode `LoseThenContinue`). Shop "Free" boosters capped at 3 a day (`Rewards.FreeBooster`, EditMode test). Undo logic shared via `TakeBack()`.
- **Simulator ad check (2026-12-22):** Google test ads play; gift paid +100 (141→241, 3→2 left), shop free hint 5→6 with "2 left", Sprinkles unlocked at 5/5 ads and auto-worn. Close-before-reward can't be forced with test ads (they only show X after the reward); code pays only on the reward callback. Fixed: shop ad buttons stayed grey after the next ad loaded (`Menus.LightWhenReady`). Trail during play not caught on the simulator (screen capture blocked while the panel is attached); PlayMode `chain_level` capture covers it.
- **Tester bugs fixed (2026-12-22):** buy sheet "Not now" collapsed to 0 height (untappable) → `.nowbtn` flex-basis auto. Bought undo was spent instantly with no visible sign → now waits on the Undo button (badge counts it), next tap uses it. Worn trail only showed during a clean chain → now on every departure, chain heats it. Rope dragged behind a leaving truck until 2.5× stretch → `Rope.Cut` on departure.
- **Tester bugs, round 2 (2026-12-22):** close X on Daily / level / trail sheets sat under the sheet title (first child, absolute) → `Menus.CloseX` keeps it on top. New PlayMode guard `AllButtonsTappable` runs on every capture: each shown button must receive a tap at its centre. Worn trail now also on the drive out of the lot (`SnackJamGame.Wear`). Tied pair: rope cut when it sets off, second truck 0.6 s behind (was 0.25, overlapped). Home: gear removed (it opened Profile, same as the avatar; Settings live in Profile); world title shrinks to fit between Daily and Crate rails. Daily Day 7 crate tile redone in the other tiles' shape.
- **Vehicle tint switch (2026-12-22):** one white model per vehicle and length (24 FBX, 5.3 MB) instead of 120 baked colour models (40.7 MB). `snackjam_v2.export_white` exports them with `*_white` paint and no dish, plus `Models/mounts.txt` (roof-dish spot). `BoardView.Spawn("jeep_red_long")` falls back to `Vehicle()`: tints the paint at the bake's exact shade, adds `dish_red` on the roof. All callers (lot, garage, trail preview, island) unchanged. Captures match the old bake pixel for pixel. PlayMode 22/22, EditMode 223/223. **iOS Data 83 → 62 MB (−21 MB).**
- **Per-world dishes (SJ-1, 2026-12-22):** 35 new dishes, one set per world, in Unity; see BOARD SJ-1. HUD icons per world too (SJ-2); Blossom palette strengthened, plates less pale, bigger front serving (SJ-34/35).
- **Open: only 3 trails.** Once all are owned the shop row has nothing left to earn but gold versions. Needs new trails designed on canvas first.

## In progress
- Nothing mid-way.

## Still to do

### Later (agreed 2026-12-22, after the ad fixes)
- **Levels:** lesson levels 141 (ferry) and 181 (tractor) audit as twist-does-nothing (the generator exempts lessons); redo so the lesson twist matters. Hand-made 4 shares 2's layout. ~230 levels sit within 0.06 of a band edge (noise, leave).
- **End of content:** nothing happens after 2060.
- **Daily puzzle and win streak** (no streak protection for sale).
- **Hard-level badge and pay:** "Hard" before the level, bigger payout after.
- **World variants** on later laps; thicker neon; festival check.
- **IAP is off for now** (ads only): hide the shop's coin packs so no dead store buttons reach review. Restore purchases not needed (coin packs are consumable).
- **Save data:** local `PlayerPrefs` only, no auth. Device backups carry it (iCloud / Android Auto Backup). Cross-device later via iCloud key-value store + Play Games Saved Games, no own backend.
- **Ad pacing:** interstitial from level 15, every 3 levels and 120 s, about a third of the genre's rate. Tighten after retention data.
- **Device checks:** watch each rewarded ad to the end and skip it (reward only when finished); trails and decals show after buying.

### Worlds
- Variants of worlds after the first loop (same look each visit now).

### Game systems / QA
- QA still manual-only: real-money purchase on a device (sandbox account), rewarded ads with real AdMob IDs, Trails shop flow on device.
- End-of-content handling, daily puzzle, win streak, hard-level labels and pay, festival check.
- Notifications (no guilt), cloud save, colour-blind shapes, Language / Restore purchases rows, thicker neon.

### Ship blockers
- Android build and test.
- Domain (privacy policy / support URL), real AdMob IDs, store listings, playtest with 10 people.

- **2026-12-22 (later)**: SJ-38 teach 'serve NEXT first' (level-3 tip, skip popup + NEXT shake, honest lose tip); commit `119b8e6` pushed to personal origin; SJ-5 already true; SJ-37 world dishes on Home and Festival; SJ-3 seven world trails earned by finishing each world (shop section, chapter-screen line). See docs/BOARD.md.
- **2026-12-22 (eve)**: SJ-10 daily puzzle + day streak + win streak built (Daily.cs, Generator.DailyLevel/AddTwist); EditMode 228/228, PlayMode 23/23. Size impact: code only, ~0 KB.
- **2026-12-22 (night)**: SJ-40 per-world dish on level-sheet truck, SJ-8 level 4 layout, SJ-7 lesson twists matter (141/181 regenerated), SJ-13 thicker neon, SJ-14 Festival stops pay. EditMode 229/229, PlayMode 23/23, web 189/189. Size: −720 KB unused truck PNGs, +200 KB two plain truck PNGs.
- **2026-12-22 (sim)**: simulator check found and fixed: puzzle keys collided with treats (claiming a treat marked the puzzle solved); pause/win showed 'LEVEL 900355' for dailies; Festival payout didn't refresh coins (now refreshes + 'Prize collected' line). Verified on sim: daily card + board, Blossom dish on level sheet, Festival paid +150, neon tubes.
- **2026-12-22 (late)**: SJ-41 darker sheet veil (0.8), SJ-42 lavender store bg kept; canvas Shop/Garage/Festival updated; bg_warm.png deleted (−24 KB).
