# Snack Jam (Phaser prototype)

Food-truck jam puzzle. Plan: `../../docs/MASTER_PLAN.md`. Agent handoff: `../../AGENTS.md`.

## Commands

```bash
npm install
npm test                  # rules, solver, every level solvable and in its difficulty band
npm run build             # typecheck + production build
npm run dev               # http://localhost:5173
npm run levels            # regenerate src/levels/ from the specs in scripts/levels.ts
npm run levels -- report  # print measured difficulty of the levels on disk
```

## Rules v2 (port contract — do not break)

- A truck drives straight along its facing. If nothing is in the way before a grid edge (any edge), a tap sends it to the lowest free bay.
- Trucks are 1 or 2 cells long. `(x, y)` is the front cell; the body trails behind.
- Bays are a shared buffer. They are not tied to piles.
- Piles are columns, **bottom → top** (index 0 = ground). Only the bottom of a pile can be taken.
- After every accepted tap, repeat until nothing changes: each parked truck, in bay order, takes its color from pile bottoms left to right, up to its remaining capacity. A full truck departs and frees its bay.
- Won: every truck has departed. Lost: no truck can be deployed and Extra Bay cannot change that.
- Extra Bay: one more bay, once per level.
- Every level must be solvable with no booster (`tests/levelsSolvable.test.ts`).

## Level JSON (schema 2)

```json
{
  "schema": 2,
  "id": 7,
  "band": "medium",
  "bays": 3,
  "gridWidth": 4,
  "gridHeight": 4,
  "trucks": [{ "x": 0, "y": 2, "facing": "E", "color": "red", "capacity": 3, "length": 2 }],
  "blockers": [{ "x": 1, "y": 1 }],
  "sand": { "width": 2, "columns": [["red", "red", "blue"], ["blue"]] },
  "tutorial": null,
  "meta": { "source": "generated", "seed": 70012 }
}
```

`length` (default 1), `band` and `meta` are optional. `band` is display only.

## Difficulty

`src/game/difficulty.ts` plays a level with random legal taps and reports the win rate.
Bands: tutorial ≥ 0.80, easy 0.40–0.80, medium 0.15–0.40, hard 0.03–0.15.
