# Snack Jam

A 3D mobile puzzle game for iOS and Android. Tap food trucks out of a jammed parking lot, park them on serving trays, let them scoop their dish from the kitchen stands, and drive off to feed the crowd.

Built solo in Unity, with all 3D art generated from Python scripts in Blender.

<p align="center">
  <img src="docs/screenshots/play.jpg" width="240" alt="A level in Blossom Garden: trucks in the lot, kitchen stands above, customers queued below">
  <img src="docs/screenshots/home.jpg" width="240" alt="Home screen with the current world's floating island">
  <img src="docs/screenshots/journey.jpg" width="240" alt="Journey map of worlds">
</p>
<p align="center">
  <img src="docs/screenshots/intro.jpg" width="240" alt="Level intro sheet over a blurred board">
  <img src="docs/screenshots/garage.jpg" width="240" alt="Garage with world truck styles">
</p>

## How it plays

- **Tap a truck.** It drives the way it points. If another truck is in the way, it can't leave.
- **It parks on a free tray** and takes its dish from the front of any kitchen stand. Dishes stacked behind others have to wait until the front is cleared.
- **Full trucks drive off** and serve a customer. Serve the customer marked NEXT for bigger tips and a longer chain.
- **Run out of trays and you're stuck.** Undo, Hint and an extra tray help, but every level can be won without them.

Each world adds one new twist: a serving window, tides that flood the lot, snowed-in trucks, gates, mystery trucks and more.

## What's in it

- **2,060 levels across 8 worlds** (Night Market, Beach, Winter, Park, Red Canyon, Blossom Garden, Harbour, Harvest), each with its own palette, dishes, vehicles and music.
- **Every level is proven solvable** by a solver and placed in a difficulty band (easy / medium / hard) by a bot that plays it 1,000 times at random.
- **Hint** runs the solver on a worker thread from the current board and points at the next truck.
- **Daily puzzle** generated on the phone from the date, with day and win streaks.
- **Garage:** one style set per world, fitted to that world's vehicle and earned with coins, ads or crate parts.
- **Economy:** coins, mystery crates, daily treats, a weekly festival track, world trails. Optional rewarded ads only; no energy or timers.

## How it's built

| Part | Tech |
|---|---|
| Game | Unity 6.7, URP, C#, UI Toolkit |
| Rules | Pure C# with no Unity dependencies, deterministic, undo by replaying history. Ported from a TypeScript prototype and checked against it with golden traces |
| Levels | Procedural generator + solver + random-play difficulty bot |
| Art | Blender driven by Python (`art/blender/*.py`): trucks, dishes, people, islands, style kits. One white model per vehicle, tinted per world to keep the download small |
| Tests | 230+ EditMode tests (rules, economy, generator) and PlayMode tests that play real levels |
| Services | Google AdMob (rewarded + interstitial, consent first), GameAnalytics |

Download size is a hard limit: the game targets under 100 MB on both stores.

## Repo layout

| Path | What |
|---|---|
| `unity/SnackJam` | The game |
| `art/blender` | Scripts that generate every 3D model, icon and render |
| `prototype/snack-jam` | Original TypeScript / Phaser prototype, used as the rules reference |
| `docs/` | Plan, work board, playtest script, level audits |

## Status

In development. Next up: an external playtest, then the Android build and store release.

---

© All rights reserved. Code and art are shared to show the work; they are not licensed for reuse.
