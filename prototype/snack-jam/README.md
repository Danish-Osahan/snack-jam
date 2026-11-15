# Snack Jam (Phaser prototype)

Food-truck sandfall parking jam. Spec: `../../docs/superpowers/specs/2026-11-15-food-truck-sandfall-jam-design.md`

## Commands

```bash
npm install
npm test
npm run dev
```

Open the URL Vite prints (default `http://localhost:5173`).

## Unity port contract (do not break)

- Level JSON schema as loaded by `src/game/levelLoader.ts`
- Sand columns are **bottom → top** (index 0 = ground)
- Bay index `i` scoops sand column `i`
- Scoop = contiguous bottom run of matching color, up to remaining capacity
- Trucks are 1-cell; exit only via clear north-facing path
- Extra Bay booster adds one bay once per level
- **Bay assignment prefers a free bay whose sand column bottom matches truck color; else lowest free bay** (approved deviation)

## Scripts

- `npm test` — unit + golden
- `npm run dev` — local play
