# Snack Jam — Progress log

Living list of what is done and what is still open. Update it at the end of every work session.
Read `AGENTS.md` first (commands, rules), then this file, then `docs/MASTER_PLAN.md` for the long plan.

**Last updated:** 2026-12-21. Branch `rules-v2`. Last commit `2662cdf`; everything below marked *(uncommitted)* is in the working tree only.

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

### Worlds and levels *(uncommitted)*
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

### Tests last run (2026-12-21)
- EditMode 214/214. PlayMode DesignMatch + MenuScreens + PackedLevelPlays 3/3. iOS simulator build OK.

---

## In progress
- Nothing mid-way. Awaiting owner review of Canyon jeeps + new padlock on the phone.

## Still to do

### Worlds
- Harbour, Blossom, Harvest in Unity: props, kitchen, vehicle, island export, twists (ferry, tied pairs, tractor).
- Remap to 40 levels per world for all worlds; variants of worlds after the first loop.
- Hand-pick/check levels 61–100.
- Music per world (Canyon borrows the beach loop).

### Game systems / QA
- QA: shop, garage, mystery crate opening, save/load.
- End-of-content handling, daily puzzle, win streak, hard-level labels and pay, festival check.
- Notifications (no guilt), cloud save, colour-blind shapes, Language / Restore purchases rows, thicker neon.

### Ship blockers
- Android build and test.
- Domain (privacy policy / support URL), real AdMob IDs, store listings, playtest with 10 people.
