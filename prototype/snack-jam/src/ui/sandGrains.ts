import type { IngredientColor } from "../game/types";

/**
 * Falling-sand simulation for one silo. View only: game rules never read it, so it may use Math.random.
 * Cells are row-major with row 0 at the floor. A cell holds -1 (empty) or the id of the sand unit it belongs to.
 * ponytail: full scans every frame; fine for a few silos of ~3k cells, track dirty rows if silos get much bigger.
 */
export class SiloSim {
  readonly cells: Int16Array;
  private shade: Uint8Array;
  /** Units still in the silo, bottom to top. */
  units: { id: number; color: IngredientColor }[];
  private colorOf = new Map<number, IngredientColor>();
  /** Units being poured out: id → grains left. */
  private draining = new Map<number, number>();
  /** False once nothing moves; the view skips repainting. */
  active = true;

  constructor(
    readonly cols: number,
    readonly rows: number,
    colors: IngredientColor[],
    rowsPerUnit: number,
    private rand: () => number = Math.random,
  ) {
    this.cells = new Int16Array(cols * rows).fill(-1);
    this.shade = new Uint8Array(cols * rows);
    this.units = colors.map((color, id) => ({ id, color }));
    for (const u of this.units) this.colorOf.set(u.id, u.color);
    // Layer boundaries wave a little so the strata look poured, not stacked.
    const phase = rand() * 6;
    for (let c = 0; c < cols; c++) {
      const wave = Math.round(Math.sin(c * 0.45 + phase) * 1.3);
      for (let r = 0; r < rows; r++) {
        const u = Math.max(0, Math.floor((r + wave) / rowsPerUnit));
        if (u >= colors.length) break;
        this.cells[r * cols + c] = u;
        this.shade[r * cols + c] = Math.floor(rand() * 256);
      }
    }
  }

  count(id: number): number {
    let n = 0;
    for (const v of this.cells) if (v === id) n++;
    return n;
  }

  /** Start pouring out the bottom `n` units. Returns their ids. */
  drain(n: number): number[] {
    const ids = this.units.splice(0, n).map((u) => u.id);
    for (const id of ids) this.draining.set(id, this.count(id));
    this.active = true;
    return ids;
  }

  /**
   * Remove up to `budget` draining grains (lowest row first, nearest the spout first), then let every
   * grain fall one cell, straight down or diagonally. Returns how many grains were removed.
   */
  step(budget: number): number {
    const { cols, rows, cells, shade } = this;
    let removed = 0;
    for (let r = 0; r < rows && removed < budget && this.draining.size > 0; r++) {
      const row: { c: number; k: number }[] = [];
      for (let c = 0; c < cols; c++) {
        if (this.draining.has(cells[r * cols + c])) row.push({ c, k: Math.abs(c - (cols - 1) / 2) + this.rand() * 3 });
      }
      row.sort((a, b) => a.k - b.k);
      for (const { c } of row) {
        if (removed >= budget) break;
        const id = cells[r * cols + c];
        cells[r * cols + c] = -1;
        removed++;
        const left = this.draining.get(id)! - 1;
        if (left > 0) this.draining.set(id, left);
        else this.draining.delete(id);
      }
    }

    let moved = false;
    for (let r = 1; r < rows; r++) {
      const ltr = (r & 1) === 0;
      for (let k = 0; k < cols; k++) {
        const c = ltr ? k : cols - 1 - k;
        const i = r * cols + c;
        if (cells[i] < 0) continue;
        const below = i - cols;
        let to = -1;
        if (cells[below] < 0) to = below;
        else {
          const d = this.rand() < 0.5 ? -1 : 1;
          if (c + d >= 0 && c + d < cols && cells[below + d] < 0) to = below + d;
          else if (c - d >= 0 && c - d < cols && cells[below - d] < 0) to = below - d;
        }
        if (to >= 0) {
          cells[to] = cells[i];
          shade[to] = shade[i];
          cells[i] = -1;
          moved = true;
        }
      }
    }
    this.active = moved || removed > 0 || this.draining.size > 0;
    return removed;
  }

  /** Write RGBA pixels, one per cell, top row first. */
  render(px: Uint8ClampedArray, rgb: (color: IngredientColor) => number): void {
    const { cols, rows, cells } = this;
    for (let r = 0; r < rows; r++) {
      for (let c = 0; c < cols; c++) {
        const i = r * cols + c;
        const p = ((rows - 1 - r) * cols + c) * 4;
        const id = cells[i];
        if (id < 0) {
          px[p + 3] = 0;
          continue;
        }
        const v = rgb(this.colorOf.get(id)!);
        const s = this.shade[i];
        const f = 0.84 + (s / 255) * 0.3;
        const glint = s > 245 ? 90 : 0;
        px[p] = ((v >> 16) & 255) * f + glint;
        px[p + 1] = ((v >> 8) & 255) * f + glint;
        px[p + 2] = (v & 255) * f + glint;
        px[p + 3] = 255;
      }
    }
  }

  /** Centre of each remaining unit, in cells, for its colorblind icon. */
  centroids(): { color: IngredientColor; x: number; y: number }[] {
    const sum = new Map<number, [number, number, number]>(this.units.map((u) => [u.id, [0, 0, 0]]));
    const { cols, cells } = this;
    for (let i = 0; i < cells.length; i++) {
      const s = sum.get(cells[i]);
      if (!s) continue;
      s[0] += i % cols;
      s[1] += Math.floor(i / cols);
      s[2]++;
    }
    return this.units.flatMap((u) => {
      const [x, y, n] = sum.get(u.id)!;
      return n ? [{ color: u.color, x: x / n, y: y / n }] : [];
    });
  }
}
