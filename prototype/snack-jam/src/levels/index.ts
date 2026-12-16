import type { LevelDef } from "../game/types";
import { loadLevel } from "../game/levelLoader";

// Every level-NN.json in this folder is picked up automatically.
const files = import.meta.glob("./level-*.json", { eager: true, import: "default" });

export const LEVELS: LevelDef[] = Object.values(files)
  .map((raw) => loadLevel(raw))
  .sort((a, b) => a.id - b.id);

export function getLevelById(id: number): LevelDef {
  const level = LEVELS.find((l) => l.id === id);
  if (!level) throw new Error(`Missing level ${id}`);
  return level;
}
