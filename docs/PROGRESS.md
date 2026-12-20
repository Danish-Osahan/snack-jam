# Snack Jam — Progress log

Living list of what is done and what is still open. Update it at the end of every work session.
Read `AGENTS.md` first (commands, rules), then this file, then `docs/MASTER_PLAN.md` for the long plan.

**Last updated:** 2026-12-21 (overnight run). Branch `rules-v2`, committed locally, **not pushed**.

---

## Rules for whoever works on this

- Push only when the owner asks, only to the personal origin (`Danish-Osahan/snack-jam`) with the repo-local deploy key. Never the company account or email. Commit only when asked.
- Never commit `Assets/Resources/GameAnalytics/Settings.asset*` (secret key, gitignored).
- Design on the canvas artifact first, then match Unity to it. Keep the existing game UI system (no restyling).
- Download size budget: under 100 MB. Report size impact of every change.
- Android ships too (build later, keep code portable).
- Retention: crates from play only, never sell streak protection, no guilt notifications.
- Unity editor must be closed for headless runs; one Unity batch run at a time.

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

### Tests last run (2026-12-21)
- EditMode 215/215. PlayMode 20/20 (AllLevelsLook now covers levels 1–64; generated levels are covered by LevelAudit). iOS simulator build OK, installed.

---

## In progress
- Nothing mid-way.
- **Owner decision needed:** rules for the next three twists, see `docs/ideas/next-world-twists.md`.

## Still to do

### Worlds
- Harbour, Blossom, Harvest in Unity: props, kitchen, vehicle, island export, twists (ferry, tied pairs, tractor). Blocked on the twist decision above.
- Remap to 40 levels per world for all worlds; variants of worlds after the first loop.

### Game systems / QA
- QA still manual-only: real-money purchase on a device (sandbox account), rewarded ads with real AdMob IDs, Trails shop flow on device.
- End-of-content handling, daily puzzle, win streak, hard-level labels and pay, festival check.
- Notifications (no guilt), cloud save, colour-blind shapes, Language / Restore purchases rows, thicker neon.

### Ship blockers
- Android build and test.
- Domain (privacy policy / support URL), real AdMob IDs, store listings, playtest with 10 people.
