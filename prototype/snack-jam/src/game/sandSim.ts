import type { IngredientColor } from "./types";

type Cell = IngredientColor | null;

export class SandSim {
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

  setCell(x: number, y: number, color: IngredientColor): void {
    if (x < 0 || x >= this.columns.length) {
      throw new Error(`SandSim column ${x} out of range`);
    }
    const col = this.columns[x];
    while (col.length <= y) col.push(null);
    col[y] = color;
  }

  settle(): void {
    for (let x = 0; x < this.columns.length; x++) {
      const packed = this.columns[x].filter((c): c is IngredientColor => c !== null);
      this.columns[x] = packed;
    }
  }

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
