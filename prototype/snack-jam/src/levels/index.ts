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
