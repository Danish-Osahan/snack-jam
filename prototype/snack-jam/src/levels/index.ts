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
