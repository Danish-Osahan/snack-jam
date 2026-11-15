# Food Truck Sandfall Jam — Phaser Prototype Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a browser-playable Phaser 3 + TypeScript prototype of the food-truck sandfall jam puzzle (15 levels, one Extra Bay booster, no ads) that freezes rules and JSON level schema for a later Unity rewrite.

**Architecture:** Keep all game rules in pure TypeScript modules (`src/game/**`) with Vitest coverage. Phaser scenes only render state and forward input. Levels are JSON matching the approved design schema. One discrete parking grid + column-based sand sim + bay/scoop loop.

**Tech Stack:** Phaser 3.80+, Vite 6, TypeScript 5, Vitest, Node 22+

**Spec:** `docs/superpowers/specs/2026-11-15-food-truck-sandfall-jam-design.md`

**Prototype root:** `prototype/snack-jam/`

---

## File structure

```
prototype/snack-jam/
  package.json
  tsconfig.json
  tsconfig.node.json
  vite.config.ts
  vitest.config.ts
  index.html
  README.md
  public/
    favicon.svg
  src/
    main.ts
    config.ts
    colors.ts
    game/
      types.ts
      sandSim.ts
      parkingGrid.ts
      bayManager.ts
      scoop.ts
      winLose.ts
      levelLoader.ts
      booster.ts
      gameController.ts
    levels/
      level-01.json … level-15.json
      index.ts
    scenes/
      BootScene.ts
      MenuScene.ts
      LevelSelectScene.ts
      GameScene.ts
      ResultScene.ts
    ui/
      HudView.ts
      TruckView.ts
      SandView.ts
      ParkingView.ts
  tests/
    sandSim.test.ts
    parkingGrid.test.ts
    scoop.test.ts
    bayManager.test.ts
    winLose.test.ts
    gameController.test.ts
    levelLoader.test.ts
    golden/
      level-01-clear.json
docs/
  playtest/
    2026-11-15-snack-jam-playtest-script.md
```

**Responsibility map**

| Path | Responsibility |
|------|----------------|
| `src/game/types.ts` | Shared types + level JSON shape |
| `src/game/sandSim.ts` | Fall gravity; column cells; no Phaser |
| `src/game/scoop.ts` | Bottom-run scoop matching truck color |
| `src/game/parkingGrid.ts` | Truck positions, facing, path clear, exit to bay queue |
| `src/game/bayManager.ts` | Bay slots, assign truck, free on depart |
| `src/game/winLose.ts` | Clear / fail detection |
| `src/game/booster.ts` | Extra Bay once per level |
| `src/game/gameController.ts` | Orchestrates one level: tap → move → settle → scoop → win/lose |
| `src/game/levelLoader.ts` | Validate + load JSON |
| `src/scenes/*` | Phaser only |
| `src/ui/*` | Draw helpers used by GameScene |
| `src/levels/*` | Authoring data |

**Prototype simplifications (intentional YAGNI)**

- Trucks occupy **1 cell** (not multi-length buses).
- Merge of same-color sand is **visual only** in UI (stacked taller look); simulation stores one color cell per unit.
- Scoop is **automatic** after each settle for every bay truck that can scoop (player still chooses which truck to deploy).
- Facing: `"N" | "E" | "S" | "W"`. Exit edge is the top of the parking grid (`y === 0` side), then into bay queue.
- **Art:** geometric placeholders only. Final look is Modly + orthographic fake-3D in Unity (design §7). Do not block this plan on Modly.

---

### Task 1: Scaffold project + git

**Files:**
- Create: `prototype/snack-jam/package.json`
- Create: `prototype/snack-jam/tsconfig.json`
- Create: `prototype/snack-jam/tsconfig.node.json`
- Create: `prototype/snack-jam/vite.config.ts`
- Create: `prototype/snack-jam/vitest.config.ts`
- Create: `prototype/snack-jam/index.html`
- Create: `prototype/snack-jam/src/main.ts`
- Create: `prototype/snack-jam/src/config.ts`
- Create: `prototype/snack-jam/public/favicon.svg`
- Create: `prototype/snack-jam/README.md`
- Create: `.gitignore` (repo root)

- [ ] **Step 1: Initialize git at workspace root**

```bash
cd "/Users/danishosahan/Personal/R&D/Mobile Games "
git init
```

Expected: `Initialized empty Git repository`

- [ ] **Step 2: Write root `.gitignore`**

```gitignore
node_modules/
dist/
.DS_Store
*.local
.vite/
coverage/
```

- [ ] **Step 3: Create `prototype/snack-jam/package.json`**

```json
{
  "name": "snack-jam",
  "private": true,
  "version": "0.1.0",
  "type": "module",
  "scripts": {
    "dev": "vite",
    "build": "tsc -p tsconfig.json --noEmit && vite build",
    "preview": "vite preview",
    "test": "vitest run",
    "test:watch": "vitest"
  },
  "dependencies": {
    "phaser": "^3.87.0"
  },
  "devDependencies": {
    "typescript": "^5.7.3",
    "vite": "^6.0.7",
    "vitest": "^3.0.5"
  }
}
```

- [ ] **Step 4: Create `prototype/snack-jam/tsconfig.json`**

```json
{
  "compilerOptions": {
    "target": "ES2022",
    "module": "ESNext",
    "moduleResolution": "Bundler",
    "strict": true,
    "skipLibCheck": true,
    "resolveJsonModule": true,
    "isolatedModules": true,
    "noEmit": true,
    "lib": ["ES2022", "DOM"],
    "types": ["vitest/globals"]
  },
  "include": ["src", "tests"]
}
```

- [ ] **Step 5: Create `prototype/snack-jam/tsconfig.node.json`**

```json
{
  "compilerOptions": {
    "composite": true,
    "module": "ESNext",
    "moduleResolution": "Bundler",
    "allowSyntheticDefaultImports": true,
    "strict": true,
    "noEmit": true
  },
  "include": ["vite.config.ts", "vitest.config.ts"]
}
```

- [ ] **Step 6: Create `prototype/snack-jam/vite.config.ts`**

```ts
import { defineConfig } from "vite";

export default defineConfig({
  base: "./",
  server: { port: 5173, open: true },
  build: { target: "es2022" },
});
```

- [ ] **Step 7: Create `prototype/snack-jam/vitest.config.ts`**

```ts
import { defineConfig } from "vitest/config";

export default defineConfig({
  test: {
    globals: true,
    environment: "node",
    include: ["tests/**/*.test.ts"],
  },
});
```

- [ ] **Step 8: Create `prototype/snack-jam/index.html`**

```html
<!doctype html>
<html lang="en">
  <head>
    <meta charset="UTF-8" />
    <meta
      name="viewport"
      content="width=device-width, initial-scale=1, maximum-scale=1, user-scalable=no"
    />
    <title>Snack Jam — Prototype</title>
    <style>
      html,
      body,
      #game {
        margin: 0;
        padding: 0;
        width: 100%;
        height: 100%;
        background: #1a1a2e;
        overflow: hidden;
        touch-action: none;
      }
    </style>
  </head>
  <body>
    <div id="game"></div>
    <script type="module" src="/src/main.ts"></script>
  </body>
</html>
```

- [ ] **Step 9: Create `prototype/snack-jam/src/config.ts`**

```ts
export const GAME_WIDTH = 390;
export const GAME_HEIGHT = 844;
export const CELL = 48;
```

- [ ] **Step 10: Create `prototype/snack-jam/src/main.ts` (placeholder boot)**

```ts
import Phaser from "phaser";
import { GAME_HEIGHT, GAME_WIDTH } from "./config";

class PlaceholderScene extends Phaser.Scene {
  constructor() {
    super("placeholder");
  }
  create() {
    this.add
      .text(GAME_WIDTH / 2, GAME_HEIGHT / 2, "Snack Jam", {
        fontFamily: "Arial",
        fontSize: "32px",
        color: "#ffffff",
      })
      .setOrigin(0.5);
  }
}

new Phaser.Game({
  type: Phaser.AUTO,
  parent: "game",
  width: GAME_WIDTH,
  height: GAME_HEIGHT,
  backgroundColor: "#1a1a2e",
  scale: {
    mode: Phaser.Scale.FIT,
    autoCenter: Phaser.Scale.CENTER_BOTH,
  },
  scene: [PlaceholderScene],
});
```

- [ ] **Step 11: Create minimal `public/favicon.svg` and `README.md`**

`public/favicon.svg`:

```svg
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64">
  <rect width="64" height="64" rx="12" fill="#ff6b35"/>
  <text x="32" y="42" text-anchor="middle" font-size="28" fill="white">SJ</text>
</svg>
```

`README.md`:

```md
# Snack Jam (Phaser prototype)

Food-truck sandfall parking jam. Spec: `../../docs/superpowers/specs/2026-11-15-food-truck-sandfall-jam-design.md`

## Commands

```bash
npm install
npm test
npm run dev
```

Open the URL Vite prints (default `http://localhost:5173`).
```

- [ ] **Step 12: Install and smoke-run**

```bash
cd "/Users/danishosahan/Personal/R&D/Mobile Games /prototype/snack-jam"
npm install
npm run dev
```

Expected: Vite serves the page; browser shows centered “Snack Jam” text.

- [ ] **Step 13: Commit**

```bash
cd "/Users/danishosahan/Personal/R&D/Mobile Games "
git add .gitignore prototype/snack-jam docs
git commit -m "chore: scaffold Snack Jam Phaser prototype"
```

---

### Task 2: Shared types + color palette

**Files:**
- Create: `prototype/snack-jam/src/game/types.ts`
- Create: `prototype/snack-jam/src/colors.ts`
- Create: `prototype/snack-jam/tests/types.smoke.test.ts`

- [ ] **Step 1: Write `src/game/types.ts`**

```ts
export type IngredientColor = "red" | "blue" | "green" | "yellow" | "purple";
export type Facing = "N" | "E" | "S" | "W";

export interface TruckDef {
  x: number;
  y: number;
  facing: Facing;
  color: IngredientColor;
  capacity: number;
}

export interface SandDef {
  /** Number of scoop columns; must equal columns.length */
  width: number;
  /**
   * Each column is bottom→top (index 0 = ground).
   * Example: ["red","blue"] means red on the ground, blue on top.
   */
  columns: IngredientColor[][];
}

export interface LevelDef {
  id: number;
  /** Starting bay count (Extra Bay booster can add +1 once). */
  bays: number;
  /** Parking grid width (cells). */
  gridWidth: number;
  /** Parking grid height (cells). */
  gridHeight: number;
  trucks: TruckDef[];
  blockers: { x: number; y: number }[];
  sand: SandDef;
  /** Optional tip shown once at level start. */
  tutorial: string | null;
}

export interface TruckState {
  id: string;
  x: number;
  y: number;
  facing: Facing;
  color: IngredientColor;
  capacity: number;
  filled: number;
  /** null = still in parking; number = bay index */
  bayIndex: number | null;
  departed: boolean;
}

export type GamePhase = "playing" | "won" | "lost";
```

- [ ] **Step 2: Write `src/colors.ts`**

```ts
import type { IngredientColor } from "./game/types";

/** Colorblind-friendly-ish saturated palette for prototype readability. */
export const INGREDIENT_HEX: Record<IngredientColor, string> = {
  red: "#e63946",
  blue: "#457b9d",
  green: "#2a9d8f",
  yellow: "#e9c46a",
  purple: "#9b5de5",
};

export const UI = {
  bg: "#1a1a2e",
  panel: "#16213e",
  text: "#f1faee",
  bayEmpty: "#4a5568",
  bayFilled: "#718096",
  gridLine: "#2d3748",
  truckBody: "#ffffff",
};
```

- [ ] **Step 3: Smoke test that types module imports**

Create `tests/types.smoke.test.ts`:

```ts
import { describe, expect, it } from "vitest";
import { INGREDIENT_HEX } from "../src/colors";

describe("palette", () => {
  it("defines five ingredient colors", () => {
    expect(Object.keys(INGREDIENT_HEX)).toHaveLength(5);
  });
});
```

- [ ] **Step 4: Run test**

```bash
cd "/Users/danishosahan/Personal/R&D/Mobile Games /prototype/snack-jam"
npm test
```

Expected: PASS

- [ ] **Step 5: Commit**

```bash
git add prototype/snack-jam/src/game/types.ts prototype/snack-jam/src/colors.ts prototype/snack-jam/tests/types.smoke.test.ts
git commit -m "feat: add level types and ingredient palette"
```

---

### Task 3: SandSim (fall gravity) — TDD

**Files:**
- Create: `prototype/snack-jam/src/game/sandSim.ts`
- Create: `prototype/snack-jam/tests/sandSim.test.ts`

- [ ] **Step 1: Write failing tests**

```ts
import { describe, expect, it } from "vitest";
import { SandSim } from "../src/game/sandSim";
import type { IngredientColor } from "../src/game/types";

describe("SandSim", () => {
  it("stores columns bottom→top", () => {
    const sim = SandSim.fromColumns([["red", "blue"]]);
    expect(sim.getColumn(0)).toEqual(["red", "blue"]);
  });

  it("falls unsupported cells down within a column", () => {
    // Represent a gap by allowing sparse construction via setCell then settle
    const sim = SandSim.fromColumns([[]]);
    sim.setCell(0, 2, "green");
    sim.settle();
    expect(sim.getColumn(0)).toEqual(["green"]);
  });

  it("settle is idempotent when already packed", () => {
    const sim = SandSim.fromColumns([["red", "blue", "green"]]);
    sim.settle();
    expect(sim.getColumn(0)).toEqual(["red", "blue", "green"]);
  });

  it("clone deep-copies columns", () => {
    const a = SandSim.fromColumns([["red"]]);
    const b = a.clone();
    b.setCell(0, 1, "blue");
    b.settle();
    expect(a.getColumn(0)).toEqual(["red"]);
    expect(b.getColumn(0)).toEqual(["red", "blue"]);
  });

  it("width matches column count", () => {
    const sim = SandSim.fromColumns([["red"], ["blue"], []]);
    expect(sim.width).toBe(3);
  });

  it("rejects out-of-range column access", () => {
    const sim = SandSim.fromColumns([["red"]]);
    expect(() => sim.getColumn(2)).toThrow();
  });
});
```

- [ ] **Step 2: Run tests — expect FAIL**

```bash
npm test
```

Expected: FAIL — `SandSim` not found / not a constructor

- [ ] **Step 3: Implement `src/game/sandSim.ts`**

```ts
import type { IngredientColor } from "./types";

export class SandSim {
  /** columns[x][y] with y=0 at ground */
  private columns: IngredientColor[][];

  private constructor(columns: IngredientColor[][]) {
    this.columns = columns.map((c) => [...c]);
  }

  static fromColumns(columns: IngredientColor[][]): SandSim {
    return new SandSim(columns);
  }

  get width(): number {
    return this.columns.length;
  }

  getColumn(x: number): IngredientColor[] {
    if (x < 0 || x >= this.columns.length) {
      throw new Error(`SandSim column ${x} out of range`);
    }
    return [...this.columns[x]];
  }

  /** Place a cell at absolute height y (0=ground). Grows column with holes compacted only on settle. */
  setCell(x: number, y: number, color: IngredientColor): void {
    if (x < 0 || x >= this.columns.length) {
      throw new Error(`SandSim column ${x} out of range`);
    }
    const col = this.columns[x];
    while (col.length <= y) {
      // temporary undefined holes encoded by skipping — use sparse marker via stretch then settle
      // For prototype: pad with a sentinel by storing only defined cells after settle.
      // Simpler approach: treat setCell as writing into a dense array with empty slots as nulls.
      (col as (IngredientColor | null)[]).push(null as unknown as IngredientColor);
    }
    // Re-implement with null-capable internal storage:
    throw new Error("replaced below");
  }

  settle(): void {
    // replaced below
  }

  clone(): SandSim {
    return new SandSim(this.columns);
  }
}
```

Replace the whole file with this complete implementation (null-padded settle):

```ts
import type { IngredientColor } from "./types";

type Cell = IngredientColor | null;

export class SandSim {
  /** columns[x][y], y=0 ground; null = empty hole before settle */
  private columns: Cell[][];

  private constructor(columns: Cell[][]) {
    this.columns = columns.map((c) => [...c]);
  }

  static fromColumns(columns: IngredientColor[][]): SandSim {
    return new SandSim(columns.map((c) => [...c]));
  }

  get width(): number {
    return this.columns.length;
  }

  getColumn(x: number): IngredientColor[] {
    if (x < 0 || x >= this.columns.length) {
      throw new Error(`SandSim column ${x} out of range`);
    }
    return this.columns[x].filter((c): c is IngredientColor => c !== null);
  }

  /**
   * Write color at height y. Expands with null holes; call settle() after edits.
   */
  setCell(x: number, y: number, color: IngredientColor): void {
    if (x < 0 || x >= this.columns.length) {
      throw new Error(`SandSim column ${x} out of range`);
    }
    const col = this.columns[x];
    while (col.length <= y) col.push(null);
    col[y] = color;
  }

  /** Compact each column so all non-null cells fall to the ground preserving order. */
  settle(): void {
    for (let x = 0; x < this.columns.length; x++) {
      const packed = this.columns[x].filter((c): c is IngredientColor => c !== null);
      this.columns[x] = packed;
    }
  }

  /** Remove `count` cells from the bottom of column x. Returns removed colors (bottom-first). */
  removeBottom(x: number, count: number): IngredientColor[] {
    if (x < 0 || x >= this.columns.length) {
      throw new Error(`SandSim column ${x} out of range`);
    }
    const col = this.columns[x];
    const removed = col.slice(0, count).filter((c): c is IngredientColor => c !== null);
    this.columns[x] = col.slice(removed.length);
    return removed;
  }

  peekBottom(x: number): IngredientColor | null {
    const col = this.getColumn(x);
    return col.length === 0 ? null : col[0];
  }

  height(x: number): number {
    return this.getColumn(x).length;
  }

  clone(): SandSim {
    return new SandSim(this.columns);
  }

  toColumns(): IngredientColor[][] {
    return this.columns.map((_, x) => this.getColumn(x));
  }
}
```

- [ ] **Step 4: Run tests — expect PASS**

```bash
npm test
```

Expected: all `SandSim` tests PASS

- [ ] **Step 5: Commit**

```bash
git add prototype/snack-jam/src/game/sandSim.ts prototype/snack-jam/tests/sandSim.test.ts
git commit -m "feat: add SandSim gravity settle"
```

---

### Task 4: Scoop resolver — TDD

**Files:**
- Create: `prototype/snack-jam/src/game/scoop.ts`
- Create: `prototype/snack-jam/tests/scoop.test.ts`

- [ ] **Step 1: Write failing tests**

```ts
import { describe, expect, it } from "vitest";
import { SandSim } from "../src/game/sandSim";
import { scoopFromColumn } from "../src/game/scoop";

describe("scoopFromColumn", () => {
  it("scoops contiguous bottom run matching truck color up to capacity", () => {
    const sand = SandSim.fromColumns([["red", "red", "blue"]]);
    const result = scoopFromColumn(sand, 0, "red", 2);
    expect(result.scooped).toBe(2);
    expect(sand.getColumn(0)).toEqual(["blue"]);
  });

  it("scoops only the matching bottom run, not through other colors", () => {
    const sand = SandSim.fromColumns([["red", "blue", "red"]]);
    const result = scoopFromColumn(sand, 0, "red", 3);
    expect(result.scooped).toBe(1);
    expect(sand.getColumn(0)).toEqual(["blue", "red"]);
  });

  it("scoops zero when bottom color mismatches", () => {
    const sand = SandSim.fromColumns([["blue", "red"]]);
    const result = scoopFromColumn(sand, 0, "red", 2);
    expect(result.scooped).toBe(0);
    expect(sand.getColumn(0)).toEqual(["blue", "red"]);
  });

  it("scoops zero on empty column", () => {
    const sand = SandSim.fromColumns([[]]);
    const result = scoopFromColumn(sand, 0, "red", 2);
    expect(result.scooped).toBe(0);
  });

  it("does not scoop more than capacityRemaining", () => {
    const sand = SandSim.fromColumns([["green", "green", "green"]]);
    const result = scoopFromColumn(sand, 0, "green", 1);
    expect(result.scooped).toBe(1);
    expect(sand.getColumn(0)).toEqual(["green", "green"]);
  });
});
```

- [ ] **Step 2: Run tests — expect FAIL**

```bash
npm test
```

Expected: FAIL — `scoopFromColumn` not found

- [ ] **Step 3: Implement `src/game/scoop.ts`**

```ts
import type { SandSim } from "./sandSim";
import type { IngredientColor } from "./types";

export interface ScoopResult {
  scooped: number;
}

/**
 * Spec §5: remove up to capacityRemaining cells of matching color from the
 * bottom-accessible contiguous run in the scoop column.
 * Mutates sand in place.
 */
export function scoopFromColumn(
  sand: SandSim,
  column: number,
  color: IngredientColor,
  capacityRemaining: number,
): ScoopResult {
  if (capacityRemaining <= 0) return { scooped: 0 };
  const col = sand.getColumn(column);
  if (col.length === 0 || col[0] !== color) return { scooped: 0 };

  let run = 0;
  while (run < col.length && col[run] === color) run++;
  const take = Math.min(run, capacityRemaining);
  sand.removeBottom(column, take);
  return { scooped: take };
}
```

- [ ] **Step 4: Run tests — expect PASS**

```bash
npm test
```

Expected: PASS

- [ ] **Step 5: Commit**

```bash
git add prototype/snack-jam/src/game/scoop.ts prototype/snack-jam/tests/scoop.test.ts
git commit -m "feat: add bottom-run scoop resolver"
```

---

### Task 5: Parking grid movement — TDD

**Files:**
- Create: `prototype/snack-jam/src/game/parkingGrid.ts`
- Create: `prototype/snack-jam/tests/parkingGrid.test.ts`

**Rules for prototype**

- Truck occupies one cell `(x,y)`.
- Facing `N` decreases `y`, `S` increases `y`, `W` decreases `x`, `E` increases `x`.
- A truck may be selected if the ray in its facing direction is clear of other trucks/blockers until it leaves the grid through the **north edge** (`y < 0`), which means “can exit to bay queue”.
- For prototype, **only trucks facing a clear path off the north edge OR clear path that reaches y=-1** can deploy. To keep levels authorable, prefer facing `N` toward exit, or clear corridor that turns — **simplest lock:** truck can exit only if every cell from its position stepping along `facing` is empty until it steps past the grid bounds **on the north side** (`y < 0`). If facing would exit east/west/south, it cannot deploy (author levels with north-facing exit lanes / clear north paths).

Actually for a jam puzzle, trucks need to move into vacated cells too (multi-step). Spec: “Tap to deploy: If the path is clear, the truck drives to an open service bay.” So one tap = attempt full exit to bay, not step-by-step. Path must be clear along facing until off-grid north.

Extended rule for playability: when stepping along facing, if the next cell is out of bounds:
- out via `y < 0` → exit OK
- any other out-of-bounds → blocked (cannot deploy)

- [ ] **Step 1: Write failing tests**

```ts
import { describe, expect, it } from "vitest";
import { ParkingGrid } from "../src/game/parkingGrid";
import type { TruckState } from "../src/game/types";

function truck(partial: Partial<TruckState> & Pick<TruckState, "id" | "x" | "y" | "facing">): TruckState {
  return {
    color: "red",
    capacity: 2,
    filled: 0,
    bayIndex: null,
    departed: false,
    ...partial,
  };
}

describe("ParkingGrid", () => {
  it("reports canExit when north-facing path is clear to top", () => {
    const grid = new ParkingGrid(3, 3, [], [
      truck({ id: "a", x: 1, y: 2, facing: "N" }),
    ]);
    expect(grid.canExitToBay("a")).toBe(true);
  });

  it("blocks exit when another truck is on the path", () => {
    const grid = new ParkingGrid(3, 3, [], [
      truck({ id: "a", x: 1, y: 2, facing: "N" }),
      truck({ id: "b", x: 1, y: 0, facing: "E", color: "blue" }),
    ]);
    expect(grid.canExitToBay("a")).toBe(false);
  });

  it("blocks exit when a blocker is on the path", () => {
    const grid = new ParkingGrid(3, 3, [{ x: 1, y: 1 }], [
      truck({ id: "a", x: 1, y: 2, facing: "N" }),
    ]);
    expect(grid.canExitToBay("a")).toBe(false);
  });

  it("rejects non-north exits off grid", () => {
    const grid = new ParkingGrid(3, 3, [], [
      truck({ id: "a", x: 2, y: 1, facing: "E" }),
    ]);
    expect(grid.canExitToBay("a")).toBe(false);
  });

  it("removeTruck frees the cell", () => {
    const grid = new ParkingGrid(3, 3, [], [
      truck({ id: "a", x: 1, y: 2, facing: "N" }),
      truck({ id: "b", x: 1, y: 1, facing: "N", color: "blue" }),
    ]);
    expect(grid.canExitToBay("b")).toBe(false);
    grid.removeTruck("a");
    expect(grid.canExitToBay("b")).toBe(true);
  });
});
```

- [ ] **Step 2: Run tests — expect FAIL**

```bash
npm test
```

Expected: FAIL — `ParkingGrid` not found

- [ ] **Step 3: Implement `src/game/parkingGrid.ts`**

```ts
import type { Facing, TruckState } from "./types";

const DELTA: Record<Facing, { dx: number; dy: number }> = {
  N: { dx: 0, dy: -1 },
  S: { dx: 0, dy: 1 },
  E: { dx: 1, dy: 0 },
  W: { dx: -1, dy: 0 },
};

export class ParkingGrid {
  readonly width: number;
  readonly height: number;
  private blockers: Set<string>;
  private trucks: Map<string, TruckState>;

  constructor(
    width: number,
    height: number,
    blockers: { x: number; y: number }[],
    trucks: TruckState[],
  ) {
    this.width = width;
    this.height = height;
    this.blockers = new Set(blockers.map((b) => key(b.x, b.y)));
    this.trucks = new Map(trucks.map((t) => [t.id, { ...t }]));
  }

  getTruck(id: string): TruckState | undefined {
    return this.trucks.get(id);
  }

  listParkingTrucks(): TruckState[] {
    return [...this.trucks.values()].filter((t) => t.bayIndex === null && !t.departed);
  }

  /** True if stepping along facing stays in-bounds on empty cells until exiting north (y < 0). */
  canExitToBay(id: string): boolean {
    const t = this.trucks.get(id);
    if (!t || t.bayIndex !== null || t.departed) return false;
    const { dx, dy } = DELTA[t.facing];
    let x = t.x + dx;
    let y = t.y + dy;
    for (let i = 0; i < this.width * this.height + 2; i++) {
      if (y < 0 && dx === 0 && dy === -1) return true; // exited north
      if (y < 0 || y >= this.height || x < 0 || x >= this.width) return false;
      if (this.isOccupied(x, y, id)) return false;
      x += dx;
      y += dy;
    }
    return false;
  }

  removeTruck(id: string): void {
    this.trucks.delete(id);
  }

  private isOccupied(x: number, y: number, ignoreId?: string): boolean {
    if (this.blockers.has(key(x, y))) return true;
    for (const t of this.trucks.values()) {
      if (ignoreId && t.id === ignoreId) continue;
      if (t.bayIndex !== null || t.departed) continue;
      if (t.x === x && t.y === y) return true;
    }
    return false;
  }
}

function key(x: number, y: number): string {
  return `${x},${y}`;
}
```

- [ ] **Step 4: Fix north-exit detection in the loop**

The first cell stepped onto might already be `y < 0` when truck is on `y === 0` facing `N`. Update `canExitToBay` so the check happens at the start of each loop iteration before bounds reject:

```ts
  canExitToBay(id: string): boolean {
    const t = this.trucks.get(id);
    if (!t || t.bayIndex !== null || t.departed) return false;
    const { dx, dy } = DELTA[t.facing];
    let x = t.x + dx;
    let y = t.y + dy;
    for (let i = 0; i < this.width * this.height + 2; i++) {
      // Successful exit: crossed north border while traveling north
      if (y < 0) {
        return dy === -1 && dx === 0;
      }
      if (y >= this.height || x < 0 || x >= this.width) return false;
      if (this.isOccupied(x, y, id)) return false;
      x += dx;
      y += dy;
    }
    return false;
  }
```

- [ ] **Step 5: Run tests — expect PASS**

```bash
npm test
```

Expected: PASS

- [ ] **Step 6: Commit**

```bash
git add prototype/snack-jam/src/game/parkingGrid.ts prototype/snack-jam/tests/parkingGrid.test.ts
git commit -m "feat: add parking grid exit path checks"
```

---

### Task 6: Bay manager + win/lose — TDD

**Files:**
- Create: `prototype/snack-jam/src/game/bayManager.ts`
- Create: `prototype/snack-jam/src/game/winLose.ts`
- Create: `prototype/snack-jam/tests/bayManager.test.ts`
- Create: `prototype/snack-jam/tests/winLose.test.ts`

- [ ] **Step 1: Write bay manager tests**

```ts
import { describe, expect, it } from "vitest";
import { BayManager } from "../src/game/bayManager";

describe("BayManager", () => {
  it("assigns truck to first free bay", () => {
    const bays = new BayManager(2);
    expect(bays.tryAssign("t1")).toBe(0);
    expect(bays.tryAssign("t2")).toBe(1);
    expect(bays.tryAssign("t3")).toBe(null);
  });

  it("frees bay on release", () => {
    const bays = new BayManager(1);
    expect(bays.tryAssign("t1")).toBe(0);
    bays.release(0);
    expect(bays.tryAssign("t2")).toBe(0);
  });

  it("addBay increases capacity (Extra Bay booster)", () => {
    const bays = new BayManager(1);
    bays.tryAssign("t1");
    expect(bays.tryAssign("t2")).toBe(null);
    bays.addBay();
    expect(bays.tryAssign("t2")).toBe(1);
  });

  it("occupiedCount and capacity expose state", () => {
    const bays = new BayManager(3);
    bays.tryAssign("a");
    expect(bays.capacity).toBe(3);
    expect(bays.occupiedCount()).toBe(1);
    expect(bays.isFull()).toBe(false);
  });
});
```

- [ ] **Step 2: Implement `src/game/bayManager.ts`**

```ts
export class BayManager {
  private slots: (string | null)[];

  constructor(initialBays: number) {
    this.slots = Array.from({ length: initialBays }, () => null);
  }

  get capacity(): number {
    return this.slots.length;
  }

  occupiedCount(): number {
    return this.slots.filter((s) => s !== null).length;
  }

  isFull(): boolean {
    return this.occupiedCount() === this.capacity;
  }

  tryAssign(truckId: string): number | null {
    const idx = this.slots.findIndex((s) => s === null);
    if (idx === -1) return null;
    this.slots[idx] = truckId;
    return idx;
  }

  release(bayIndex: number): void {
    if (bayIndex < 0 || bayIndex >= this.slots.length) return;
    this.slots[bayIndex] = null;
  }

  addBay(): void {
    this.slots.push(null);
  }

  listOccupied(): { bayIndex: number; truckId: string }[] {
    const out: { bayIndex: number; truckId: string }[] = [];
    this.slots.forEach((id, bayIndex) => {
      if (id) out.push({ bayIndex, truckId: id });
    });
    return out;
  }
}
```

- [ ] **Step 3: Write win/lose tests**

```ts
import { describe, expect, it } from "vitest";
import { evaluatePhase } from "../src/game/winLose";
import type { TruckState } from "../src/game/types";

function t(p: Partial<TruckState> & { id: string }): TruckState {
  return {
    x: 0,
    y: 0,
    facing: "N",
    color: "red",
    capacity: 2,
    filled: 0,
    bayIndex: null,
    departed: false,
    ...p,
  };
}

describe("evaluatePhase", () => {
  it("wins when every truck departed", () => {
    const trucks = [t({ id: "a", departed: true }), t({ id: "b", departed: true })];
    expect(evaluatePhase({ trucks, baysFull: true, anyParkingCanExit: false, anyBayCanScoop: false })).toBe(
      "won",
    );
  });

  it("stays playing when someone can exit", () => {
    const trucks = [t({ id: "a" })];
    expect(
      evaluatePhase({ trucks, baysFull: false, anyParkingCanExit: true, anyBayCanScoop: false }),
    ).toBe("playing");
  });

  it("loses when bays full, nobody can scoop, nobody can exit, trucks remain", () => {
    const trucks = [t({ id: "a", bayIndex: 0 }), t({ id: "b", bayIndex: 1 })];
    expect(
      evaluatePhase({ trucks, baysFull: true, anyParkingCanExit: false, anyBayCanScoop: false }),
    ).toBe("lost");
  });
});
```

- [ ] **Step 4: Implement `src/game/winLose.ts`**

```ts
import type { GamePhase, TruckState } from "./types";

export interface PhaseInput {
  trucks: TruckState[];
  baysFull: boolean;
  anyParkingCanExit: boolean;
  anyBayCanScoop: boolean;
}

export function evaluatePhase(input: PhaseInput): GamePhase {
  const remaining = input.trucks.filter((t) => !t.departed);
  if (remaining.length === 0) return "won";
  if (input.anyParkingCanExit || input.anyBayCanScoop) return "playing";
  // No moves: if parking still has trucks but cannot exit and bays cannot scoop —
  // also lose when bays are full OR when nothing can progress.
  if (!input.anyParkingCanExit && !input.anyBayCanScoop) {
    // If there is an empty bay and a truck that somehow cannot exit, still lost.
    return "lost";
  }
  if (input.baysFull) return "lost";
  return "playing";
}
```

Simplify to match tests exactly:

```ts
import type { GamePhase, TruckState } from "./types";

export interface PhaseInput {
  trucks: TruckState[];
  baysFull: boolean;
  anyParkingCanExit: boolean;
  anyBayCanScoop: boolean;
}

export function evaluatePhase(input: PhaseInput): GamePhase {
  if (input.trucks.every((t) => t.departed)) return "won";
  if (input.anyParkingCanExit || input.anyBayCanScoop) return "playing";
  return "lost";
}
```

- [ ] **Step 5: Run tests — expect PASS**

```bash
npm test
```

Expected: PASS

- [ ] **Step 6: Commit**

```bash
git add prototype/snack-jam/src/game/bayManager.ts prototype/snack-jam/src/game/winLose.ts prototype/snack-jam/tests/bayManager.test.ts prototype/snack-jam/tests/winLose.test.ts
git commit -m "feat: add bay manager and win/lose evaluation"
```

---

### Task 7: Extra Bay booster — TDD

**Files:**
- Create: `prototype/snack-jam/src/game/booster.ts`
- Create: `prototype/snack-jam/tests/booster.test.ts`

- [ ] **Step 1: Write failing tests**

```ts
import { describe, expect, it } from "vitest";
import { ExtraBayBooster } from "../src/game/booster";
import { BayManager } from "../src/game/bayManager";

describe("ExtraBayBooster", () => {
  it("can be used once", () => {
    const bays = new BayManager(2);
    const booster = new ExtraBayBooster();
    expect(booster.canUse()).toBe(true);
    expect(booster.use(bays)).toBe(true);
    expect(bays.capacity).toBe(3);
    expect(booster.canUse()).toBe(false);
    expect(booster.use(bays)).toBe(false);
    expect(bays.capacity).toBe(3);
  });
});
```

- [ ] **Step 2: Implement `src/game/booster.ts`**

```ts
import type { BayManager } from "./bayManager";

export class ExtraBayBooster {
  private used = false;

  canUse(): boolean {
    return !this.used;
  }

  use(bays: BayManager): boolean {
    if (this.used) return false;
    bays.addBay();
    this.used = true;
    return true;
  }
}
```

- [ ] **Step 3: Run tests — expect PASS**

```bash
npm test
```

- [ ] **Step 4: Commit**

```bash
git add prototype/snack-jam/src/game/booster.ts prototype/snack-jam/tests/booster.test.ts
git commit -m "feat: add Extra Bay booster"
```

---

### Task 8: Level loader + schema validation — TDD

**Files:**
- Create: `prototype/snack-jam/src/game/levelLoader.ts`
- Create: `prototype/snack-jam/tests/levelLoader.test.ts`
- Create: `prototype/snack-jam/src/levels/level-01.json`

- [ ] **Step 1: Create `src/levels/level-01.json` (tutorial)**

```json
{
  "id": 1,
  "bays": 2,
  "gridWidth": 3,
  "gridHeight": 3,
  "trucks": [
    { "x": 1, "y": 2, "facing": "N", "color": "red", "capacity": 2 }
  ],
  "blockers": [],
  "sand": {
    "width": 2,
    "columns": [["red", "red"], []]
  },
  "tutorial": "Tap the red truck. It scoops matching ingredients from the pile."
}
```

- [ ] **Step 2: Write loader tests**

```ts
import { describe, expect, it } from "vitest";
import { loadLevel } from "../src/game/levelLoader";
import level01 from "../src/levels/level-01.json";

describe("loadLevel", () => {
  it("accepts level 01", () => {
    const level = loadLevel(level01);
    expect(level.id).toBe(1);
    expect(level.sand.width).toBe(2);
  });

  it("rejects sand width mismatch", () => {
    expect(() =>
      loadLevel({
        ...level01,
        sand: { width: 3, columns: [["red"], []] },
      }),
    ).toThrow(/sand\.width/);
  });

  it("rejects truck outside grid", () => {
    expect(() =>
      loadLevel({
        ...level01,
        trucks: [{ x: 9, y: 0, facing: "N", color: "red", capacity: 1 }],
      }),
    ).toThrow(/outside grid/);
  });
});
```

- [ ] **Step 3: Implement `src/game/levelLoader.ts`**

```ts
import type { Facing, IngredientColor, LevelDef, TruckDef } from "./types";

const COLORS = new Set(["red", "blue", "green", "yellow", "purple"]);
const FACINGS = new Set(["N", "E", "S", "W"]);

export function loadLevel(raw: unknown): LevelDef {
  if (!raw || typeof raw !== "object") throw new Error("level must be an object");
  const o = raw as Record<string, unknown>;

  const id = num(o.id, "id");
  const bays = num(o.bays, "bays");
  const gridWidth = num(o.gridWidth, "gridWidth");
  const gridHeight = num(o.gridHeight, "gridHeight");
  if (bays < 1) throw new Error("bays must be >= 1");

  if (!Array.isArray(o.trucks)) throw new Error("trucks must be an array");
  const trucks: TruckDef[] = o.trucks.map((t, i) => parseTruck(t, i, gridWidth, gridHeight));

  const blockers = Array.isArray(o.blockers)
    ? o.blockers.map((b, i) => parseBlocker(b, i, gridWidth, gridHeight))
    : [];

  const sandRaw = o.sand as Record<string, unknown>;
  if (!sandRaw || typeof sandRaw !== "object") throw new Error("sand required");
  const width = num(sandRaw.width, "sand.width");
  if (!Array.isArray(sandRaw.columns)) throw new Error("sand.columns must be an array");
  if (sandRaw.columns.length !== width) {
    throw new Error(`sand.width ${width} !== columns.length ${sandRaw.columns.length}`);
  }
  const columns = sandRaw.columns.map((col, i) => parseColumn(col, i));

  const tutorial = o.tutorial === null || o.tutorial === undefined ? null : String(o.tutorial);

  return {
    id,
    bays,
    gridWidth,
    gridHeight,
    trucks,
    blockers,
    sand: { width, columns },
    tutorial,
  };
}

function parseTruck(raw: unknown, index: number, gw: number, gh: number): TruckDef {
  if (!raw || typeof raw !== "object") throw new Error(`trucks[${index}] invalid`);
  const t = raw as Record<string, unknown>;
  const x = num(t.x, `trucks[${index}].x`);
  const y = num(t.y, `trucks[${index}].y`);
  if (x < 0 || y < 0 || x >= gw || y >= gh) {
    throw new Error(`trucks[${index}] outside grid`);
  }
  const facing = String(t.facing);
  if (!FACINGS.has(facing)) throw new Error(`trucks[${index}].facing invalid`);
  const color = String(t.color);
  if (!COLORS.has(color)) throw new Error(`trucks[${index}].color invalid`);
  const capacity = num(t.capacity, `trucks[${index}].capacity`);
  if (capacity < 1) throw new Error(`trucks[${index}].capacity must be >= 1`);
  return {
    x,
    y,
    facing: facing as Facing,
    color: color as IngredientColor,
    capacity,
  };
}

function parseBlocker(raw: unknown, index: number, gw: number, gh: number): { x: number; y: number } {
  if (!raw || typeof raw !== "object") throw new Error(`blockers[${index}] invalid`);
  const b = raw as Record<string, unknown>;
  const x = num(b.x, `blockers[${index}].x`);
  const y = num(b.y, `blockers[${index}].y`);
  if (x < 0 || y < 0 || x >= gw || y >= gh) throw new Error(`blockers[${index}] outside grid`);
  return { x, y };
}

function parseColumn(raw: unknown, index: number): IngredientColor[] {
  if (!Array.isArray(raw)) throw new Error(`sand.columns[${index}] must be an array`);
  return raw.map((c, j) => {
    const color = String(c);
    if (!COLORS.has(color)) throw new Error(`sand.columns[${index}][${j}] invalid color`);
    return color as IngredientColor;
  });
}

function num(v: unknown, label: string): number {
  if (typeof v !== "number" || !Number.isFinite(v)) throw new Error(`${label} must be a number`);
  return v;
}
```

- [ ] **Step 4: Run tests — expect PASS**

```bash
npm test
```

- [ ] **Step 5: Commit**

```bash
git add prototype/snack-jam/src/game/levelLoader.ts prototype/snack-jam/src/levels/level-01.json prototype/snack-jam/tests/levelLoader.test.ts
git commit -m "feat: validate and load level JSON schema"
```

---

### Task 9: GameController orchestration — TDD

**Files:**
- Create: `prototype/snack-jam/src/game/gameController.ts`
- Create: `prototype/snack-jam/tests/gameController.test.ts`

**API**

```ts
class GameController {
  static fromLevel(level: LevelDef): GameController
  tapTruck(id: string): { ok: boolean; reason?: string }
  useExtraBay(): boolean
  getSnapshot(): PublicSnapshot
}
```

Flow on `tapTruck`:
1. If not playing → reject  
2. If truck not in parking → reject  
3. If `!canExitToBay` → reject  
4. If no free bay → reject (`reason: "bays_full"`)  
5. Remove from parking, assign bay, set `bayIndex`  
6. `autoScoopAll()` — each bay truck scoops from **its bayIndex mapped to sand column** (`column = bayIndex % sand.width` for prototype; document in README)  
7. Any truck with `filled >= capacity` departs: release bay, `departed = true`  
8. After scoops, `sand.settle()` (already packed)  
9. Re-evaluate phase  

Mapping lock for Unity port: **bay `i` scoops sand column `i`**. Levels must set `sand.width >= bays` (including after Extra Bay). Loader should enforce `sand.width >= bays` — add that check in this task.

- [ ] **Step 1: Extend loader test + enforce `sand.width >= bays`**

In `levelLoader.ts` after parsing sand:

```ts
  if (width < bays) {
    throw new Error(`sand.width ${width} must be >= bays ${bays}`);
  }
```

Update `level-01.json` so `sand.width` is `2` with `bays: 2` (already true).

- [ ] **Step 2: Write gameController tests**

```ts
import { describe, expect, it } from "vitest";
import { GameController } from "../src/game/gameController";
import { loadLevel } from "../src/game/levelLoader";
import level01 from "../src/levels/level-01.json";

describe("GameController", () => {
  it("clears level 01 in one tap", () => {
    const c = GameController.fromLevel(loadLevel(level01));
    const truckId = c.getSnapshot().trucks[0].id;
    const res = c.tapTruck(truckId);
    expect(res.ok).toBe(true);
    const snap = c.getSnapshot();
    expect(snap.phase).toBe("won");
    expect(snap.trucks[0].departed).toBe(true);
    expect(snap.sand[0]).toEqual([]);
  });

  it("rejects tap when bays are full", () => {
    const level = loadLevel({
      id: 99,
      bays: 1,
      gridWidth: 2,
      gridHeight: 2,
      trucks: [
        { x: 0, y: 1, facing: "N", color: "red", capacity: 3 },
        { x: 1, y: 1, facing: "N", color: "blue", capacity: 1 },
      ],
      blockers: [],
      sand: { width: 1, columns: [["green"]] },
      tutorial: null,
    });
    const c = GameController.fromLevel(level);
    const ids = c.getSnapshot().trucks.map((t) => t.id);
    expect(c.tapTruck(ids[0]).ok).toBe(true);
    // red capacity 3 but only green sand → cannot scoop, still in bay
    expect(c.tapTruck(ids[1]).ok).toBe(false);
    expect(c.tapTruck(ids[1]).reason).toBe("bays_full");
  });

  it("extra bay allows another deploy", () => {
    const level = loadLevel({
      id: 98,
      bays: 1,
      gridWidth: 2,
      gridHeight: 2,
      trucks: [
        { x: 0, y: 1, facing: "N", color: "red", capacity: 3 },
        { x: 1, y: 1, facing: "N", color: "blue", capacity: 1 },
      ],
      blockers: [],
      sand: {
        width: 2,
        columns: [["green"], ["blue"]],
      },
      tutorial: null,
    });
    const c = GameController.fromLevel(level);
    const ids = c.getSnapshot().trucks.map((t) => t.id);
    expect(c.tapTruck(ids[0]).ok).toBe(true);
    expect(c.useExtraBay()).toBe(true);
    expect(c.tapTruck(ids[1]).ok).toBe(true);
  });
});
```

- [ ] **Step 3: Implement `src/game/gameController.ts`**

```ts
import { BayManager } from "./bayManager";
import { ExtraBayBooster } from "./booster";
import { ParkingGrid } from "./parkingGrid";
import { SandSim } from "./sandSim";
import { scoopFromColumn } from "./scoop";
import { evaluatePhase } from "./winLose";
import type { GamePhase, LevelDef, TruckState } from "./types";

export interface PublicSnapshot {
  phase: GamePhase;
  trucks: TruckState[];
  sand: ReturnType<SandSim["toColumns"]>;
  bayCapacity: number;
  bayOccupied: number;
  extraBayAvailable: boolean;
  tutorial: string | null;
  gridWidth: number;
  gridHeight: number;
  blockers: { x: number; y: number }[];
}

export class GameController {
  private level: LevelDef;
  private trucks: TruckState[];
  private parking: ParkingGrid;
  private bays: BayManager;
  private sand: SandSim;
  private booster: ExtraBayBooster;
  private phase: GamePhase = "playing";

  private constructor(level: LevelDef) {
    this.level = level;
    this.trucks = level.trucks.map((t, i) => ({
      id: `truck-${i}`,
      x: t.x,
      y: t.y,
      facing: t.facing,
      color: t.color,
      capacity: t.capacity,
      filled: 0,
      bayIndex: null,
      departed: false,
    }));
    this.parking = new ParkingGrid(level.gridWidth, level.gridHeight, level.blockers, this.trucks);
    this.bays = new BayManager(level.bays);
    this.sand = SandSim.fromColumns(level.sand.columns);
    this.booster = new ExtraBayBooster();
    this.refreshPhase();
  }

  static fromLevel(level: LevelDef): GameController {
    return new GameController(level);
  }

  tapTruck(id: string): { ok: boolean; reason?: string } {
    if (this.phase !== "playing") return { ok: false, reason: "not_playing" };
    const truck = this.trucks.find((t) => t.id === id);
    if (!truck || truck.departed || truck.bayIndex !== null) {
      return { ok: false, reason: "invalid_truck" };
    }
    if (!this.parking.canExitToBay(id)) return { ok: false, reason: "path_blocked" };
    const bay = this.bays.tryAssign(id);
    if (bay === null) return { ok: false, reason: "bays_full" };

    truck.bayIndex = bay;
    this.parking.removeTruck(id);
    this.autoScoopAll();
    this.refreshPhase();
    return { ok: true };
  }

  useExtraBay(): boolean {
    if (this.phase !== "playing") return false;
    const ok = this.booster.use(this.bays);
    if (ok) this.refreshPhase();
    return ok;
  }

  getSnapshot(): PublicSnapshot {
    return {
      phase: this.phase,
      trucks: this.trucks.map((t) => ({ ...t })),
      sand: this.sand.toColumns(),
      bayCapacity: this.bays.capacity,
      bayOccupied: this.bays.occupiedCount(),
      extraBayAvailable: this.booster.canUse(),
      tutorial: this.level.tutorial,
      gridWidth: this.level.gridWidth,
      gridHeight: this.level.gridHeight,
      blockers: [...this.level.blockers],
    };
  }

  private autoScoopAll(): void {
    let progressed = true;
    while (progressed) {
      progressed = false;
      for (const truck of this.trucks) {
        if (truck.departed || truck.bayIndex === null) continue;
        const remaining = truck.capacity - truck.filled;
        if (remaining <= 0) continue;
        const column = truck.bayIndex; // bay i → column i
        if (column >= this.sand.width) continue;
        const { scooped } = scoopFromColumn(this.sand, column, truck.color, remaining);
        if (scooped > 0) {
          truck.filled += scooped;
          progressed = true;
        }
        if (truck.filled >= truck.capacity) {
          this.bays.release(truck.bayIndex);
          truck.bayIndex = null;
          truck.departed = true;
          progressed = true;
        }
      }
      this.sand.settle();
    }
  }

  private refreshPhase(): void {
    const anyParkingCanExit = this.trucks.some(
      (t) => t.bayIndex === null && !t.departed && this.parking.canExitToBay(t.id),
    );
    const anyBayCanScoop = this.trucks.some((t) => {
      if (t.departed || t.bayIndex === null) return false;
      const remaining = t.capacity - t.filled;
      if (remaining <= 0) return false;
      if (t.bayIndex >= this.sand.width) return false;
      return this.sand.peekBottom(t.bayIndex) === t.color;
    });
    this.phase = evaluatePhase({
      trucks: this.trucks,
      baysFull: this.bays.isFull(),
      anyParkingCanExit,
      anyBayCanScoop,
    });
  }
}
```

**Bug fix note:** after `removeTruck`, `ParkingGrid` no longer has the truck object used by `canExitToBay` for others — remaining trucks stay in the map. Ensure `ParkingGrid` constructor copied trucks by value; `removeTruck` deletes by id. For trucks still in parking, the controller’s `this.trucks` is source of truth for bay state, but `canExitToBay` reads grid map. After assign, deleted from grid — good.

When checking `anyParkingCanExit`, trucks still need to exist in `parking` map. Controllers must **not** delete truck state from `this.trucks`; only from parking map. Good.

- [ ] **Step 4: Run tests — expect PASS**

```bash
npm test
```

If level 01 fails because scoop column mapping / capacity: fix level JSON so one truck capacity 2 and column 0 has two reds (already). Bay 0 → column 0.

- [ ] **Step 5: Commit**

```bash
git add prototype/snack-jam/src/game/gameController.ts prototype/snack-jam/src/game/levelLoader.ts prototype/snack-jam/tests/gameController.test.ts prototype/snack-jam/src/levels/level-01.json
git commit -m "feat: orchestrate level play in GameController"
```

---

### Task 10: Phaser scenes shell (Boot → Menu → LevelSelect → Game → Result)

**Files:**
- Create: `prototype/snack-jam/src/scenes/BootScene.ts`
- Create: `prototype/snack-jam/src/scenes/MenuScene.ts`
- Create: `prototype/snack-jam/src/scenes/LevelSelectScene.ts`
- Create: `prototype/snack-jam/src/scenes/GameScene.ts` (stub)
- Create: `prototype/snack-jam/src/scenes/ResultScene.ts`
- Modify: `prototype/snack-jam/src/main.ts`
- Create: `prototype/snack-jam/src/levels/index.ts`

- [ ] **Step 1: Create `src/levels/index.ts`**

```ts
import level01 from "./level-01.json";
import type { LevelDef } from "../game/types";
import { loadLevel } from "../game/levelLoader";

/** Add levels here as they are authored (Tasks 12–13). */
const RAW_LEVELS = [level01];

export const LEVELS: LevelDef[] = RAW_LEVELS.map((raw) => loadLevel(raw));

export function getLevelById(id: number): LevelDef {
  const level = LEVELS.find((l) => l.id === id);
  if (!level) throw new Error(`Missing level ${id}`);
  return level;
}
```

- [ ] **Step 2: Write scenes**

`BootScene.ts`:

```ts
import Phaser from "phaser";

export class BootScene extends Phaser.Scene {
  constructor() {
    super("boot");
  }
  create() {
    this.scene.start("menu");
  }
}
```

`MenuScene.ts`:

```ts
import Phaser from "phaser";
import { GAME_HEIGHT, GAME_WIDTH } from "../config";
import { UI } from "../colors";

export class MenuScene extends Phaser.Scene {
  constructor() {
    super("menu");
  }
  create() {
    this.add
      .text(GAME_WIDTH / 2, GAME_HEIGHT * 0.35, "Snack Jam", {
        fontFamily: "Arial",
        fontSize: "42px",
        color: UI.text,
      })
      .setOrigin(0.5);
    this.add
      .text(GAME_WIDTH / 2, GAME_HEIGHT * 0.45, "Food trucks × sandfall scoop", {
        fontFamily: "Arial",
        fontSize: "16px",
        color: "#a0aec0",
      })
      .setOrigin(0.5);

    const play = this.add
      .text(GAME_WIDTH / 2, GAME_HEIGHT * 0.6, "Play", {
        fontFamily: "Arial",
        fontSize: "28px",
        color: UI.text,
        backgroundColor: "#ff6b35",
        padding: { x: 24, y: 12 },
      })
      .setOrigin(0.5)
      .setInteractive({ useHandCursor: true });

    play.on("pointerup", () => this.scene.start("levelSelect"));
  }
}
```

`LevelSelectScene.ts`:

```ts
import Phaser from "phaser";
import { GAME_WIDTH } from "../config";
import { UI } from "../colors";
import { LEVELS } from "../levels";

export class LevelSelectScene extends Phaser.Scene {
  constructor() {
    super("levelSelect");
  }
  create() {
    this.add
      .text(GAME_WIDTH / 2, 48, "Levels", {
        fontFamily: "Arial",
        fontSize: "28px",
        color: UI.text,
      })
      .setOrigin(0.5);

    LEVELS.forEach((level, i) => {
      const y = 120 + i * 56;
      const btn = this.add
        .text(GAME_WIDTH / 2, y, `Level ${level.id}`, {
          fontFamily: "Arial",
          fontSize: "22px",
          color: UI.text,
          backgroundColor: "#2d3748",
          padding: { x: 20, y: 10 },
        })
        .setOrigin(0.5)
        .setInteractive({ useHandCursor: true });
      btn.on("pointerup", () => this.scene.start("game", { levelId: level.id }));
    });
  }
}
```

`GameScene.ts` stub:

```ts
import Phaser from "phaser";
import { GAME_WIDTH } from "../config";
import { UI } from "../colors";
import { getLevelById } from "../levels";
import { GameController } from "../game/gameController";

export class GameScene extends Phaser.Scene {
  private controller!: GameController;
  private statusText!: Phaser.GameObjects.Text;

  constructor() {
    super("game");
  }

  init(data: { levelId: number }) {
    const level = getLevelById(data.levelId);
    this.controller = GameController.fromLevel(level);
  }

  create() {
    this.statusText = this.add
      .text(GAME_WIDTH / 2, 40, "", {
        fontFamily: "Arial",
        fontSize: "16px",
        color: UI.text,
        align: "center",
      })
      .setOrigin(0.5);
    this.redraw();
  }

  private redraw() {
    const snap = this.controller.getSnapshot();
    this.statusText.setText(
      `Level playing — trucks ${snap.trucks.filter((t) => !t.departed).length} left\n(full UI in next task)`,
    );
    if (snap.phase === "won" || snap.phase === "lost") {
      this.scene.start("result", { phase: snap.phase, levelId: snap.trucks.length /* replaced below */ });
    }
  }
}
```

Fix result transition to pass `levelId` properly — store `private levelId` in `init`:

```ts
  private levelId = 1;
  init(data: { levelId: number }) {
    this.levelId = data.levelId;
    this.controller = GameController.fromLevel(getLevelById(data.levelId));
  }
```

And result start:

```ts
this.scene.start("result", { phase: snap.phase, levelId: this.levelId });
```

`ResultScene.ts`:

```ts
import Phaser from "phaser";
import { GAME_HEIGHT, GAME_WIDTH } from "../config";
import { UI } from "../colors";
import type { GamePhase } from "../game/types";

export class ResultScene extends Phaser.Scene {
  constructor() {
    super("result");
  }
  create(data: { phase: GamePhase; levelId: number }) {
    const title = data.phase === "won" ? "Cleared!" : "Jam Locked";
    this.add
      .text(GAME_WIDTH / 2, GAME_HEIGHT * 0.4, title, {
        fontFamily: "Arial",
        fontSize: "36px",
        color: UI.text,
      })
      .setOrigin(0.5);

    const again = this.add
      .text(GAME_WIDTH / 2, GAME_HEIGHT * 0.55, "Retry", {
        fontFamily: "Arial",
        fontSize: "24px",
        color: UI.text,
        backgroundColor: "#ff6b35",
        padding: { x: 20, y: 10 },
      })
      .setOrigin(0.5)
      .setInteractive({ useHandCursor: true });
    again.on("pointerup", () => this.scene.start("game", { levelId: data.levelId }));

    const menu = this.add
      .text(GAME_WIDTH / 2, GAME_HEIGHT * 0.65, "Levels", {
        fontFamily: "Arial",
        fontSize: "20px",
        color: "#a0aec0",
      })
      .setOrigin(0.5)
      .setInteractive({ useHandCursor: true });
    menu.on("pointerup", () => this.scene.start("levelSelect"));
  }
}
```

- [ ] **Step 3: Wire `main.ts`**

```ts
import Phaser from "phaser";
import { GAME_HEIGHT, GAME_WIDTH } from "./config";
import { BootScene } from "./scenes/BootScene";
import { MenuScene } from "./scenes/MenuScene";
import { LevelSelectScene } from "./scenes/LevelSelectScene";
import { GameScene } from "./scenes/GameScene";
import { ResultScene } from "./scenes/ResultScene";

new Phaser.Game({
  type: Phaser.AUTO,
  parent: "game",
  width: GAME_WIDTH,
  height: GAME_HEIGHT,
  backgroundColor: "#1a1a2e",
  scale: {
    mode: Phaser.Scale.FIT,
    autoCenter: Phaser.Scale.CENTER_BOTH,
  },
  scene: [BootScene, MenuScene, LevelSelectScene, GameScene, ResultScene],
});
```

- [ ] **Step 4: Manual smoke**

```bash
npm run dev
```

Expected: Menu → Levels → Level 1 stub text → (may jump to result if auto-win logic wrongly runs — stub should not auto-tap; only shows status).

- [ ] **Step 5: Commit**

```bash
git add prototype/snack-jam/src/scenes prototype/snack-jam/src/main.ts prototype/snack-jam/src/levels/index.ts
git commit -m "feat: add Phaser scene flow shell"
```

---

### Task 11: Game UI — parking, sand, bays, tap, booster

**Files:**
- Create: `prototype/snack-jam/src/ui/ParkingView.ts`
- Create: `prototype/snack-jam/src/ui/SandView.ts`
- Create: `prototype/snack-jam/src/ui/HudView.ts`
- Modify: `prototype/snack-jam/src/scenes/GameScene.ts`

- [ ] **Step 1: Implement view helpers (graphics only)**

`ParkingView.ts`:

```ts
import Phaser from "phaser";
import { CELL } from "../config";
import { INGREDIENT_HEX, UI } from "../colors";
import type { PublicSnapshot } from "../game/gameController";

export class ParkingView {
  constructor(
    private scene: Phaser.Scene,
    private originX: number,
    private originY: number,
  ) {}

  draw(snap: PublicSnapshot, onTapTruck: (id: string) => void): void {
    // caller destroys previous container; this method returns a new container
  }

  build(snap: PublicSnapshot, onTapTruck: (id: string) => void): Phaser.GameObjects.Container {
    const root = this.scene.add.container(this.originX, this.originY);
    for (let y = 0; y < snap.gridHeight; y++) {
      for (let x = 0; x < snap.gridWidth; x++) {
        const rect = this.scene.add
          .rectangle(x * CELL + CELL / 2, y * CELL + CELL / 2, CELL - 2, CELL - 2, 0x2d3748)
          .setStrokeStyle(1, 0x4a5568);
        root.add(rect);
      }
    }
    for (const b of snap.blockers) {
      root.add(
        this.scene.add
          .rectangle(b.x * CELL + CELL / 2, b.y * CELL + CELL / 2, CELL - 8, CELL - 8, 0x1a202c),
      );
    }
    for (const t of snap.trucks) {
      if (t.departed || t.bayIndex !== null) continue;
      const color = Phaser.Display.Color.HexStringToColor(INGREDIENT_HEX[t.color]).color;
      const body = this.scene.add
        .rectangle(t.x * CELL + CELL / 2, t.y * CELL + CELL / 2, CELL - 10, CELL - 10, color)
        .setInteractive({ useHandCursor: true });
      body.on("pointerup", () => onTapTruck(t.id));
      const arrow = this.scene.add
        .text(t.x * CELL + CELL / 2, t.y * CELL + CELL / 2, t.facing, {
          fontSize: "14px",
          color: UI.truckBody,
        })
        .setOrigin(0.5);
      root.add(body);
      root.add(arrow);
    }
    return root;
  }
}
```

`SandView.ts`:

```ts
import Phaser from "phaser";
import { CELL } from "../config";
import { INGREDIENT_HEX } from "../colors";
import type { PublicSnapshot } from "../game/gameController";

export class SandView {
  constructor(
    private scene: Phaser.Scene,
    private originX: number,
    private originY: number,
  ) {}

  build(snap: PublicSnapshot): Phaser.GameObjects.Container {
    const root = this.scene.add.container(this.originX, this.originY);
    const maxH = Math.max(4, ...snap.sand.map((c) => c.length));
    snap.sand.forEach((col, x) => {
      col.forEach((color, y) => {
        // y=0 ground at bottom of view
        const px = x * CELL + CELL / 2;
        const py = (maxH - 1 - y) * (CELL * 0.55) + CELL * 0.3;
        const hex = Phaser.Display.Color.HexStringToColor(INGREDIENT_HEX[color]).color;
        root.add(this.scene.add.rectangle(px, py, CELL - 12, CELL * 0.5, hex));
      });
      // bay label
      root.add(
        this.scene.add
          .text(x * CELL + CELL / 2, maxH * (CELL * 0.55) + 8, `Bay ${x}`, {
            fontSize: "12px",
            color: "#a0aec0",
          })
          .setOrigin(0.5, 0),
      );
    });
    // trucks in bays
    for (const t of snap.trucks) {
      if (t.bayIndex === null || t.departed) continue;
      const hex = Phaser.Display.Color.HexStringToColor(INGREDIENT_HEX[t.color]).color;
      const px = t.bayIndex * CELL + CELL / 2;
      const py = maxH * (CELL * 0.55) + 40;
      root.add(this.scene.add.rectangle(px, py, CELL - 10, CELL - 14, hex));
      root.add(
        this.scene.add
          .text(px, py, `${t.filled}/${t.capacity}`, { fontSize: "12px", color: "#fff" })
          .setOrigin(0.5),
      );
    }
    return root;
  }
}
```

`HudView.ts`:

```ts
import Phaser from "phaser";
import { GAME_WIDTH } from "../config";
import { UI } from "../colors";
import type { PublicSnapshot } from "../game/gameController";

export class HudView {
  constructor(private scene: Phaser.Scene) {}

  build(
    snap: PublicSnapshot,
    handlers: { onExtraBay: () => void; onRetry: () => void },
  ): Phaser.GameObjects.Container {
    const root = this.scene.add.container(0, 0);
    if (snap.tutorial) {
      root.add(
        this.scene.add
          .text(GAME_WIDTH / 2, 24, snap.tutorial, {
            fontFamily: "Arial",
            fontSize: "14px",
            color: UI.text,
            wordWrap: { width: GAME_WIDTH - 32 },
            align: "center",
          })
          .setOrigin(0.5, 0),
      );
    }
    root.add(
      this.scene.add.text(16, 72, `Bays ${snap.bayOccupied}/${snap.bayCapacity}`, {
        fontSize: "14px",
        color: UI.text,
      }),
    );
    if (snap.extraBayAvailable) {
      const btn = this.scene.add
        .text(GAME_WIDTH - 16, 72, "+Bay", {
          fontSize: "16px",
          color: UI.text,
          backgroundColor: "#2a9d8f",
          padding: { x: 10, y: 6 },
        })
        .setOrigin(1, 0)
        .setInteractive({ useHandCursor: true });
      btn.on("pointerup", handlers.onExtraBay);
      root.add(btn);
    }
    const retry = this.scene.add
      .text(GAME_WIDTH - 16, 110, "Retry", {
        fontSize: "14px",
        color: "#a0aec0",
      })
      .setOrigin(1, 0)
      .setInteractive({ useHandCursor: true });
    retry.on("pointerup", handlers.onRetry);
    root.add(retry);
    return root;
  }
}
```

- [ ] **Step 2: Rewrite `GameScene.ts` to compose views**

```ts
import Phaser from "phaser";
import { getLevelById } from "../levels";
import { GameController } from "../game/gameController";
import { ParkingView } from "../ui/ParkingView";
import { SandView } from "../ui/SandView";
import { HudView } from "../ui/HudView";

export class GameScene extends Phaser.Scene {
  private controller!: GameController;
  private levelId = 1;
  private layer?: Phaser.GameObjects.Container;

  constructor() {
    super("game");
  }

  init(data: { levelId: number }) {
    this.levelId = data.levelId;
    this.controller = GameController.fromLevel(getLevelById(data.levelId));
  }

  create() {
    this.renderAll();
  }

  private renderAll() {
    this.layer?.destroy(true);
    this.layer = this.add.container(0, 0);
    const snap = this.controller.getSnapshot();

    const hud = new HudView(this).build(snap, {
      onExtraBay: () => {
        this.controller.useExtraBay();
        this.afterAction();
      },
      onRetry: () => this.scene.restart({ levelId: this.levelId }),
    });
    this.layer.add(hud);

    const parking = new ParkingView(this, 40, 160).build(snap, (id) => {
      this.controller.tapTruck(id);
      this.afterAction();
    });
    this.layer.add(parking);

    const sand = new SandView(this, 40, 420).build(snap);
    this.layer.add(sand);
  }

  private afterAction() {
    const snap = this.controller.getSnapshot();
    if (snap.phase === "won" || snap.phase === "lost") {
      this.scene.start("result", { phase: snap.phase, levelId: this.levelId });
      return;
    }
    this.renderAll();
  }
}
```

- [ ] **Step 3: Manual playtest level 01**

```bash
npm run dev
```

Expected: Tap red truck → scoops → Cleared! result screen.

- [ ] **Step 4: Commit**

```bash
git add prototype/snack-jam/src/ui prototype/snack-jam/src/scenes/GameScene.ts
git commit -m "feat: render parking, sand, HUD and wire taps"
```

---

### Task 12: Author levels 02–08 (tutorial → intermediate)

**Files:**
- Create: `prototype/snack-jam/src/levels/level-02.json` … `level-08.json`
- Modify: `prototype/snack-jam/src/levels/index.ts`

**Design goals**

| Level | Teaches |
|-------|---------|
| 02 | Two trucks, same color order matters |
| 03 | Wrong bottom color blocks scoop — deploy order |
| 04 | Blocker in path |
| 05 | Three bays / three columns |
| 06 | Capacity 3 stacks |
| 07 | Full bays need Extra Bay |
| 08 | Mixed colors multi-column |

- [ ] **Step 1: Author JSON files** (each must pass `loadLevel`)

`level-02.json`:

```json
{
  "id": 2,
  "bays": 2,
  "gridWidth": 3,
  "gridHeight": 3,
  "trucks": [
    { "x": 0, "y": 2, "facing": "N", "color": "blue", "capacity": 2 },
    { "x": 2, "y": 2, "facing": "N", "color": "red", "capacity": 1 }
  ],
  "blockers": [],
  "sand": {
    "width": 2,
    "columns": [["blue", "blue"], ["red"]]
  },
  "tutorial": "Clear both trucks. Match bay columns: bay 0 scoops column 0."
}
```

`level-03.json`:

```json
{
  "id": 3,
  "bays": 2,
  "gridWidth": 3,
  "gridHeight": 3,
  "trucks": [
    { "x": 1, "y": 2, "facing": "N", "color": "red", "capacity": 2 },
    { "x": 2, "y": 1, "facing": "N", "color": "green", "capacity": 1 }
  ],
  "blockers": [],
  "sand": {
    "width": 2,
    "columns": [["green", "red", "red"], ["green"]]
  },
  "tutorial": "Bottom color blocks the scoop. Send the green truck first."
}
```

`level-04.json`:

```json
{
  "id": 4,
  "bays": 2,
  "gridWidth": 3,
  "gridHeight": 3,
  "trucks": [
    { "x": 0, "y": 2, "facing": "N", "color": "yellow", "capacity": 2 },
    { "x": 2, "y": 2, "facing": "N", "color": "yellow", "capacity": 1 }
  ],
  "blockers": [{ "x": 0, "y": 1 }],
  "sand": {
    "width": 2,
    "columns": [["yellow", "yellow"], ["yellow"]]
  },
  "tutorial": "A crate blocks the left lane. Free the open path first."
}
```

`level-05.json`:

```json
{
  "id": 5,
  "bays": 3,
  "gridWidth": 4,
  "gridHeight": 3,
  "trucks": [
    { "x": 0, "y": 2, "facing": "N", "color": "red", "capacity": 1 },
    { "x": 1, "y": 2, "facing": "N", "color": "blue", "capacity": 1 },
    { "x": 3, "y": 2, "facing": "N", "color": "green", "capacity": 2 }
  ],
  "blockers": [],
  "sand": {
    "width": 3,
    "columns": [["red"], ["blue"], ["green", "green"]]
  },
  "tutorial": null
}
```

`level-06.json`:

```json
{
  "id": 6,
  "bays": 2,
  "gridWidth": 3,
  "gridHeight": 4,
  "trucks": [
    { "x": 1, "y": 3, "facing": "N", "color": "purple", "capacity": 3 },
    { "x": 2, "y": 3, "facing": "N", "color": "blue", "capacity": 2 }
  ],
  "blockers": [],
  "sand": {
    "width": 2,
    "columns": [["purple", "purple", "purple"], ["blue", "blue"]]
  },
  "tutorial": null
}
```

`level-07.json`:

```json
{
  "id": 7,
  "bays": 1,
  "gridWidth": 3,
  "gridHeight": 3,
  "trucks": [
    { "x": 0, "y": 2, "facing": "N", "color": "red", "capacity": 2 },
    { "x": 2, "y": 2, "facing": "N", "color": "blue", "capacity": 2 }
  ],
  "blockers": [],
  "sand": {
    "width": 2,
    "columns": [["red", "red"], ["blue", "blue"]]
  },
  "tutorial": "Only one bay. Use +Bay once, then clear both."
}
```

`level-08.json`:

```json
{
  "id": 8,
  "bays": 3,
  "gridWidth": 4,
  "gridHeight": 3,
  "trucks": [
    { "x": 0, "y": 2, "facing": "N", "color": "red", "capacity": 2 },
    { "x": 1, "y": 2, "facing": "N", "color": "green", "capacity": 1 },
    { "x": 3, "y": 1, "facing": "N", "color": "blue", "capacity": 2 }
  ],
  "blockers": [{ "x": 3, "y": 0 }],
  "sand": {
    "width": 3,
    "columns": [
      ["blue", "red", "red"],
      ["green"],
      ["blue"]
    ]
  },
  "tutorial": null
}
```

Note: level 08 may need tuning if path/blocker makes blue truck unable to exit — if north path blocked at (3,0), truck at (3,1) facing N cannot exit. Move blocker or truck. Use this corrected version:

```json
{
  "id": 8,
  "bays": 3,
  "gridWidth": 4,
  "gridHeight": 3,
  "trucks": [
    { "x": 0, "y": 2, "facing": "N", "color": "red", "capacity": 2 },
    { "x": 1, "y": 2, "facing": "N", "color": "green", "capacity": 1 },
    { "x": 3, "y": 2, "facing": "N", "color": "blue", "capacity": 2 }
  ],
  "blockers": [{ "x": 2, "y": 1 }],
  "sand": {
    "width": 3,
    "columns": [
      ["blue", "red", "red"],
      ["green"],
      ["blue"]
    ]
  },
  "tutorial": null
}
```

- [ ] **Step 2: Update `src/levels/index.ts` imports**

```ts
import level01 from "./level-01.json";
import level02 from "./level-02.json";
import level03 from "./level-03.json";
import level04 from "./level-04.json";
import level05 from "./level-05.json";
import level06 from "./level-06.json";
import level07 from "./level-07.json";
import level08 from "./level-08.json";
import type { LevelDef } from "../game/types";
import { loadLevel } from "../game/levelLoader";

const RAW_LEVELS = [level01, level02, level03, level04, level05, level06, level07, level08];

export const LEVELS: LevelDef[] = RAW_LEVELS.map((raw) => loadLevel(raw));

export function getLevelById(id: number): LevelDef {
  const level = LEVELS.find((l) => l.id === id);
  if (!level) throw new Error(`Missing level ${id}`);
  return level;
}
```

- [ ] **Step 3: Add solvability smoke test**

Create `tests/levelsSolvable.test.ts` that for levels 1–2 auto-plays known tap orders (manual sequences):

```ts
import { describe, expect, it } from "vitest";
import { GameController } from "../src/game/gameController";
import { getLevelById, LEVELS } from "../src/levels";

describe("authored levels load", () => {
  it("loads levels 1-8 without throw", () => {
    expect(LEVELS.length).toBeGreaterThanOrEqual(8);
    for (const l of LEVELS) {
      expect(getLevelById(l.id).id).toBe(l.id);
    }
  });
});

describe("known clears", () => {
  it("level 1", () => {
    const c = GameController.fromLevel(getLevelById(1));
    expect(c.tapTruck("truck-0").ok).toBe(true);
    expect(c.getSnapshot().phase).toBe("won");
  });

  it("level 7 needs extra bay", () => {
    const c = GameController.fromLevel(getLevelById(7));
    expect(c.tapTruck("truck-0").ok).toBe(true);
    expect(c.tapTruck("truck-1").ok).toBe(false);
    expect(c.useExtraBay()).toBe(true);
    expect(c.tapTruck("truck-1").ok).toBe(true);
    expect(c.getSnapshot().phase).toBe("won");
  });
});
```

- [ ] **Step 4: Run tests; manually play 3–6 and fix JSON if stuck**

```bash
npm test
npm run dev
```

- [ ] **Step 5: Commit**

```bash
git add prototype/snack-jam/src/levels prototype/snack-jam/tests/levelsSolvable.test.ts
git commit -m "feat: author levels 1-8 with load smoke tests"
```

---

### Task 13: Author levels 09–15 (spice)

**Files:**
- Create: `level-09.json` … `level-15.json`
- Modify: `index.ts`
- Extend: `tests/levelsSolvable.test.ts`

**Spice rules (still same code — data only)**

| Level | Idea |
|-------|------|
| 09 | Four colors, 3 bays |
| 10 | Deep stack wrong bottoms |
| 11 | Tight parking 4×4 with 2 blockers |
| 12 | Extra Bay required mid-solve |
| 13 | High capacity 4 |
| 14 | Almost full fail trap (teach planning) |
| 15 | Showcase mix (playtest boss) |

- [ ] **Step 1: Author each JSON with `sand.width >= bays`, all trucks north-exitable in some order, and at least one intended clear sequence written as a comment in the playtest doc (not in JSON).**

Example `level-09.json`:

```json
{
  "id": 9,
  "bays": 3,
  "gridWidth": 4,
  "gridHeight": 3,
  "trucks": [
    { "x": 0, "y": 2, "facing": "N", "color": "red", "capacity": 2 },
    { "x": 1, "y": 2, "facing": "N", "color": "yellow", "capacity": 1 },
    { "x": 2, "y": 2, "facing": "N", "color": "blue", "capacity": 2 },
    { "x": 3, "y": 2, "facing": "N", "color": "green", "capacity": 1 }
  ],
  "blockers": [],
  "sand": {
    "width": 3,
    "columns": [
      ["green", "red", "red"],
      ["yellow"],
      ["blue", "blue"]
    ]
  },
  "tutorial": null
}
```

Continue similarly for 10–15. Each level must:
1. Pass `loadLevel`
2. Be clearable in ≤ 12 taps during your manual play
3. Use only north-facing trucks for this prototype (keeps path rules honest)

- [ ] **Step 2: Register all 15 in `index.ts`**

- [ ] **Step 3: Assert `LEVELS.length === 15` in tests**

```ts
it("has 15 levels", () => {
  expect(LEVELS).toHaveLength(15);
});
```

- [ ] **Step 4: Play every level once; fix unwinnable layouts**

- [ ] **Step 5: Commit**

```bash
git add prototype/snack-jam/src/levels prototype/snack-jam/tests/levelsSolvable.test.ts
git commit -m "feat: complete 15 prototype levels"
```

---

### Task 14: Golden replay fixture + README port notes

**Files:**
- Create: `prototype/snack-jam/tests/golden/level-01-clear.json`
- Create: `prototype/snack-jam/tests/goldenReplay.test.ts`
- Modify: `prototype/snack-jam/README.md`

- [ ] **Step 1: Write golden file**

```json
{
  "levelId": 1,
  "actions": [{ "type": "tap", "truckId": "truck-0" }],
  "expectPhase": "won"
}
```

- [ ] **Step 2: Replay test**

```ts
import { describe, expect, it } from "vitest";
import { GameController } from "../src/game/gameController";
import { getLevelById } from "../src/levels";
import golden from "./golden/level-01-clear.json";

describe("golden replay", () => {
  it("replays level 01", () => {
    const c = GameController.fromLevel(getLevelById(golden.levelId));
    for (const action of golden.actions) {
      if (action.type === "tap") {
        expect(c.tapTruck(action.truckId).ok).toBe(true);
      }
    }
    expect(c.getSnapshot().phase).toBe(golden.expectPhase);
  });
});
```

- [ ] **Step 3: Expand README with Unity port contract**

Append:

```md
## Unity port contract (do not break)

- Level JSON schema as loaded by `src/game/levelLoader.ts`
- Sand columns are **bottom → top** (index 0 = ground)
- Bay index `i` scoops sand column `i`
- Scoop = contiguous bottom run of matching color, up to remaining capacity
- Trucks are 1-cell; exit only via clear north-facing path
- Extra Bay booster adds one bay once per level

## Scripts

- `npm test` — unit + golden
- `npm run dev` — local play
```

- [ ] **Step 4: Run full test + build**

```bash
npm test
npm run build
```

Expected: tests PASS; `dist/` emitted

- [ ] **Step 5: Commit**

```bash
git add prototype/snack-jam/tests/golden prototype/snack-jam/tests/goldenReplay.test.ts prototype/snack-jam/README.md
git commit -m "test: add golden replay and Unity port notes"
```

---

### Task 15: Playtest script + handoff

**Files:**
- Create: `docs/playtest/2026-11-15-snack-jam-playtest-script.md`

- [ ] **Step 1: Write playtest script**

```md
# Snack Jam playtest script

**Build:** `prototype/snack-jam` via `npm run dev`  
**Goal:** ≥7/10 would play another session; rules clear by level 3

## Setup
1. Deploy or screenshare localhost.
2. Do not explain sand rules up front — only “tap trucks, fill matching food.”

## Tasks for tester
1. Complete levels 1–3 without help if possible.
2. Try level 7 (Extra Bay).
3. Play until stuck or through level 10.

## Questions (score 1–5)
1. Did scooping feel satisfying?
2. Was it clear why a truck could not scoop?
3. Did food trucks feel different from “another bus jam”?
4. Would you play another session tomorrow?

## Kill / pivot signals
- Confusion after level 3
- “Just a bus game”
- Sand ignored / unreadability
```

- [ ] **Step 2: Commit**

```bash
cd "/Users/danishosahan/Personal/R&D/Mobile Games "
git add docs/playtest
git commit -m "docs: add Snack Jam playtest script"
```

- [ ] **Step 3: Stop — prototype plan complete**

Do not start Unity rewrite in this plan.

---

## Spec coverage self-review

| Spec requirement | Task |
|------------------|------|
| Food truck theme / fantasy | Tasks 10–11 UI copy + colors |
| Grid jam + facing exit | Task 5 |
| Service bays | Task 6 |
| Sandfall columns bottom-run | Tasks 3–4 |
| Auto scoop matching color | Task 9 |
| Depart when full | Task 9 |
| Win all departed / lose no moves | Tasks 6, 9 |
| 15 levels | Tasks 12–13 |
| Extra Bay once | Task 7 |
| JSON schema shared | Tasks 2, 8, 14 |
| Phaser + Vite + TS scenes | Tasks 1, 10–11 |
| Desktop + mobile browser | Task 1 viewport + Scale.FIT |
| No ads/IAP | Honored (out of scope) |
| Playtest gate | Task 15 |
| Unity port freeze | Task 14 README + golden |

**Placeholders:** none intentional.  
**Type consistency:** `TruckState`, `LevelDef`, `GamePhase`, bay→column `i→i` locked in Task 9.

---

## Execution handoff

Plan complete and saved to `docs/superpowers/plans/2026-11-15-phaser-food-truck-sandfall-prototype.md`.

**Two execution options:**

1. **Subagent-Driven (recommended)** — Fresh subagent per task, review between tasks, fast iteration  
2. **Inline Execution** — Execute tasks in this session with checkpoints  

Which approach?
