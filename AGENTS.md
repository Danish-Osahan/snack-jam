# AGENTS.md — handoff for any coding agent

Snack Jam is a mobile puzzle game: tap food trucks out of a jammed parking lot into a few bays, where they fill up with matching-color ingredients from piles and drive off.

**Read next:** `docs/MASTER_PLAN.md` (what we are building, in what order, and which decisions are still open).

## Repo map

| Path | What |
|---|---|
| `docs/BOARD.md` | Work board: tickets SJ-n in To do / In progress / Done. Update as you work |
| `docs/PROGRESS.md` | History of what was done. Update every session |
| `docs/MASTER_PLAN.md` | Current plan. Source of truth for roadmap and Rules v2 |
| `docs/superpowers/specs/…design.md` | Design spec v1. Rules in §5 are being replaced by Master Plan §3 |
| `docs/rnd/…rnd.md` | Market research |
| `docs/playtest/…md` | Playtest script |
| `prototype/snack-jam/` | The game (Phaser 3, TypeScript, Vite, Vitest) |

Note: the repo folder name ends with a space (`Mobile Games `). Quote paths exactly or use relative paths.

## Commands

Run from `prototype/snack-jam/`:

```bash
npm install
npm test          # vitest, must stay green
npm run build     # tsc --noEmit + vite build
npm run dev       # http://localhost:5173
```

## Unity port

`unity/SnackJam` is the real game (Unity 6.7 LTS). Its rules in `Assets/_Project/Scripts/Rules` must match `src/game/` step for step. After changing rules or levels here, run `npm run export:unity`, then the Unity EditMode tests (see MASTER_PLAN §4.3).

## Code layout

```
src/game/      Pure rules. No Phaser imports. Fully unit-tested.
  gameController.ts  Orchestrates a level: tapTruck(), useExtraBay(), undo(), getSnapshot()
  sandSim.ts         Ingredient piles (columns are bottom → top, index 0 = ground)
  scoop.ts           Take a matching run from a pile bottom
  parkingGrid.ts     Can a truck drive out? Which cells does it occupy?
  solver.ts          Booster-free solution search (hints, level validation)
  difficulty.ts      Random-play win rate, seeded RNG
  bayManager.ts      Bay slots
  winLose.ts         Phase: playing / won / lost
  levelLoader.ts     Validates level JSON
  crowd.ts           Customer queue, tips and mood. Scores only, never decides win/lose
src/levels/    level-NN.json + index.ts
src/scenes/    Phaser scenes: Boot → Menu → LevelSelect → Game
src/ui/        BoardView.ts (board drawing + animation), kit.ts (label, button, scene setup)
               sfx.ts (synthesised sound + vibration; no audio files yet)
               sandGrains.ts (falling-sand silo simulation, view only)
               CrowdView.ts (animated customers: orders, reactions; lives outside the redrawn layer)
scripts/       levels.ts: level generator + difficulty report (run with `npm run levels`)
tests/         One test file per rules module, level solvability + bands, golden replay
```

## Rules for changing things

1. **Game rules live only in `src/game/`.** Scenes and views render snapshots and forward taps. Never put a rule in a scene.
2. **Views animate from events.** `tapTruck()` returns `events` (`park`, `scoop`, `depart`). Add a new event type when a new rule needs animating; do not make the view re-derive what happened.
3. **Undo works by replaying action history**, so rules must stay deterministic. No randomness inside `src/game/` without a seed stored in the level.
4. **Every level must be solvable with no boosters.** `tests/levelsSolvable.test.ts` enforces it. Any `src/levels/level-NN.json` is loaded automatically. Generated levels are changed by editing `SPECS` in `scripts/levels.ts` and re-running `npm run levels`, not by hand (hand edits are overwritten).
5. **Level JSON is a contract** (it will outlive this codebase). Additive, optional fields only; bump a `schema` number for anything else.
6. **Layout uses logical units** of 390 × 844. `RES` in `src/config.ts` scales the canvas; call `setupScene()` first in every scene and use `label()` / `button()` from `ui/kit.ts`.
7. **Drawing is isolated**: `makeTruck()` in `BoardView.ts` draws trucks; `ui/sandGrains.ts` (`SiloSim`) simulates and paints sand grains. Both are view only: rules never read them. Real art replaces those.
8. **Ads, purchases, analytics go behind `src/services/*` modules** with no-op browser implementations (not built yet; see Master Plan §6.4).
9. **Assets need a row in `assets/MANIFEST.md`** (source, license). Never use assets taken from another game. Never copy another game's levels, names or UI.
10. Tests first for any rules change. Keep `npm test` and `npm run build` green.
11. **The canvas design is the visual source of truth.** The Unity game's colours, materials and lighting must match the design renders (`art/blender/renders/`, shown on the canvas design artifact). Design first, then build. After any visual change in Unity, capture the same view (PlayMode captures in `unity/captures/` or the iOS simulator) and compare it side by side with the matching render; fix differences in colour, brightness, contrast and light before calling it done. If the game must differ, change the design first.
12. **Download size is a main constraint.** Every feature and asset is judged on what it adds to the iOS and Android download (target under 100 MB). Prefer live 3D and procedural effects over pre-rendered frames, reuse existing models instead of copies, compress textures per platform, and state the size impact of each change.

## Current state (2026-12-19)

- **Rules v2 are implemented** (Master Plan §3.2): shared bays, exits on any edge, long trucks. Contract is in `prototype/snack-jam/README.md`.
- 60 levels in four worlds (night 1–10, beach 11–20, snow 21–30, park 31–60), generated by `scripts/levels.ts` (`npm run levels`) except hand-written tutorials 1, 2, 4, 8. Each level is proven solvable and sits in a measured difficulty band.
- `src/game/solver.ts` finds a booster-free solution; the Hint button shows its first tap.
- `src/game/difficulty.ts` is the random-play difficulty bot.
- Master Plan phase 1 is done except its exit gate needs a human look at the curve. **Next: phase 2, playtest** with 10 people (`docs/playtest/`; that script still describes Rules v1 and needs a refresh).
- Twists built in both ports (one per world): serving window (5), tide (11), snowed-in trucks (21), gates (31), mystery trucks (36). Not built: mystery or frozen ingredients, garages, locks. Levels 41–60 add nothing new.
- Feel pass done: grain pour, truck fill level, exhaust, honk, combo popup, synth sound. No mute button yet; no iOS haptics (needs Capacitor).
- Unity economy: coins wallet with hint and tray boosters (`Wallet.cs`), IAP coin packs (`Store.cs`), daily treats (7-day calendar; a missed day pauses it) and mystery crates every 3 wins (`Rewards.cs`), Garage decals bought with coins and worn one per truck colour on the back wall and side plates. Crates and treats come from play only, never sold.
- Unity ads (`Ads.cs`, `docs/ads/README.md`): optional rewarded ads (double win coins, one booster per level) and an interstitial after wins from level 15. Consent first (Google UMP, then Apple's tracking prompt), after the tutorial. Test IDs until the owner creates the AdMob app.
- The design spec's §5 (v1 rules) is superseded; do not implement from it.

## Owner preferences

- Smallest change that works. No speculative abstractions, no new dependency for what a few lines can do.
- Commit only when asked. Branch off `main` first.
