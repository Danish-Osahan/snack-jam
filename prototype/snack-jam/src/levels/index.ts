import level01 from "./level-01.json";
import level02 from "./level-02.json";
import level03 from "./level-03.json";
import level04 from "./level-04.json";
import level05 from "./level-05.json";
import level06 from "./level-06.json";
import level07 from "./level-07.json";
import level08 from "./level-08.json";
import level09 from "./level-09.json";
import level10 from "./level-10.json";
import level11 from "./level-11.json";
import level12 from "./level-12.json";
import level13 from "./level-13.json";
import level14 from "./level-14.json";
import level15 from "./level-15.json";
import type { LevelDef } from "../game/types";
import { loadLevel } from "../game/levelLoader";

const RAW_LEVELS = [
  level01,
  level02,
  level03,
  level04,
  level05,
  level06,
  level07,
  level08,
  level09,
  level10,
  level11,
  level12,
  level13,
  level14,
  level15,
];

export const LEVELS: LevelDef[] = RAW_LEVELS.map((raw) => loadLevel(raw));

export function getLevelById(id: number): LevelDef {
  const level = LEVELS.find((l) => l.id === id);
  if (!level) throw new Error(`Missing level ${id}`);
  return level;
}
