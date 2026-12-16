import { truckCells } from "./parkingGrid";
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

  const taken = new Set(blockers.map((b) => `${b.x},${b.y}`));
  trucks.forEach((t, i) => {
    for (const c of truckCells({ ...t, length: t.length ?? 1 })) {
      if (c.x < 0 || c.y < 0 || c.x >= gridWidth || c.y >= gridHeight) {
        throw new Error(`trucks[${i}] outside grid`);
      }
      const key = `${c.x},${c.y}`;
      if (taken.has(key)) throw new Error(`trucks[${i}] overlaps another object at ${key}`);
      taken.add(key);
    }
  });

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
    band: typeof o.band === "string" ? o.band : undefined,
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
  const length = t.length === undefined ? 1 : num(t.length, `trucks[${index}].length`);
  if (length !== 1 && length !== 2) throw new Error(`trucks[${index}].length must be 1 or 2`);
  return {
    x,
    y,
    facing: facing as Facing,
    color: color as IngredientColor,
    capacity,
    length,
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
