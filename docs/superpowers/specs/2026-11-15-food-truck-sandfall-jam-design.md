# Design: Food Truck Sandfall Jam

**Date:** 2026-11-15  
**Status:** Approved, then partly superseded on 2026-11-16 by `docs/MASTER_PLAN.md`: the rules in §5, the bay rule in §5.4/§5.8 and the Unity-first route in §8/§13 no longer apply.  
**Working title:** TBD (candidates: *Snack Jam*, *Food Truck Fever*, *Bite Queue*, *Truck & Scoop*)

---

## 1. Goal

Ship a **fun-first** mobile casual puzzle inspired by Bus Fever Party, differentiated by:

1. **Theme:** Food trucks (not buses)  
2. **Mechanic twist:** Sand/merge-fall ingredient piles  
3. **Path:** Phaser prototype → Unity rewrite for commercial soft launch  

Success for the prototype: 10 playtesters say they would play another session; clear “aha” when sand + truck order interact.

---

## 2. Player fantasy

You run a chaotic street-food lot. Color-coded **food trucks** must pull out of a jammed parking grid, park in limited **service bays**, and scoop matching **ingredient piles** that tumble and merge like sand. Clear the lot without blocking every bay.

Tone: bright, snackable, slightly chaotic, satisfying clears. Age rating target: 4+ / Everyone.

---

## 3. Core loop

1. **Grid jam:** Trucks sit in a parking grid; each truck moves only along its facing (arrow).  
2. **Tap to deploy:** If the path is clear, the truck drives to an open **service bay**.  
3. **Sandfall ingredients:** Above or beside the bays, colored ingredient “sand” piles fall, stack, and merge with same-color neighbors (sandfall / merge rules).  
4. **Scoop:** A truck in a bay scoops only its color from the accessible face of the pile (exact scoop rules in §5).  
5. **Depart:** When the truck’s capacity is full (or order complete), it leaves; bay frees.  
6. **Win:** All trucks cleared / all orders filled.  
7. **Lose:** All bays occupied and no legal scoop/move (or optional move-limit — prototype uses bay lock only).

Session length target: **60–180 seconds** per level.

---

## 4. Prototype scope (Phaser, 1–2 weeks)

**In:**
- Top-down or 3/4 view 2D  
- Truck movement on a discrete grid with facing  
- 3–4 service bays  
- Sandfall pile(s) with merge-same-color  
- Color match scooping into truck capacity  
- **15 levels** (levels 1–3 tutorial, 4–10 intermediate, 11–15 introduce one extra rule)  
- **One booster:** “Extra Bay” (free once per level in prototype; no ads)  
- Level data as JSON  
- Desktop + mobile browser playable  

**Out (prototype):**
- Ads, IAP, accounts, live ops  
- Multiple boosters  
- Meta progression / seasons  
- Fancy VFX beyond readable juice (squash, particles light)  
- Native store build  

---

## 5. Sandfall rules (prototype lock)

These are the rules the Phaser build must implement so Unity can port 1:1.

1. Ingredients are cells in a **column-based grid** (like a simplified sand puzzle).  
2. Each cell has a **color**.  
3. Every tick / after each player action: unsupported cells **fall down**; same-color cells that touch after settling **merge into thicker stacks** (visual merge; capacity counts by cell units).  
4. A truck in a bay scoops from sand column **`bayIndex`** (bay `i` → column `i`).  
5. Scoop removes up to `truck.capacityRemaining` cells of **matching color** from the **bottom-accessible run** of that color in the scoop column (contiguous same color from the scoop point).  
6. If the bottom run is the wrong color, that truck **cannot scoop** until the pile changes or the truck leaves (booster / different truck).  
7. Merged stacks are still counted as individual capacity units for filling.  
8. **Bay assignment (approved prototype rule):** when a truck deploys, assign the lowest free bay whose sand column bottom matches the truck color; otherwise the lowest free bay.

**Open tuning knobs (data, not code forks):** fall speed feel, merge visual only vs gameplay merge, capacity sizes (2/3/4), bay count per level.

---

## 6. Level format (shared Phaser → Unity)

```json
{
  "id": 7,
  "bays": 3,
  "trucks": [
    { "x": 0, "y": 2, "facing": "E", "color": "red", "capacity": 3 }
  ],
  "blockers": [],
  "sand": {
    "width": 4,
    "columns": [
      ["red", "red", "blue"],
      ["blue"],
      ["green", "green", "green"],
      ["red"]
    ]
  },
  "tutorial": null
}
```

Phaser and Unity both consume this schema. Prototype owns the schema; Unity must not invent a parallel format without a migration.

---

## 7. Art direction (locked)

**Look:** Stylized toy **fake 3D** — chunky food trucks and ingredient piles that read as 3D (Bus Fever–adjacent), without a heavy real-time 3D production pipeline.

**Primary approach:** Orthographic (or very slight angle) Unity camera + low-poly props. Players perceive 3D; production cost stays casual-puzzle level.

**Hero asset source:** [Modly](https://github.com/lightningpixel/modly) (local image/prompt → GLB on device GPU). Optional light Unity Asset Store fill only if Modly throughput is too slow.

**Secondary option:** Render Modly meshes once to fixed-angle sprites (“pre-rendered fake 3D”) for Phaser polish or Unity 2D — same source art, two presentations.

### Staging

| Stage | Art | Budget target |
|-------|-----|----------------|
| Phaser prototype | Code-drawn shapes + fixed palette (`red/blue/green/yellow/purple`) | **$0** |
| Playtest | Same geometric art (no Modly required) | **$0** |
| Unity vertical slice | 1 Modly truck + 2 ingredient meshes (or rendered sprites), orthographic | **$0** (+ cleanup time) |
| Soft launch | ~5 truck color variants, 5 ingredient blobs, 1 blocker; recolor materials | **$0–$40** (Modly free; optional small store pack) |

### Style rules

- Toy plastic / snackable, high readability, colorblind-safe solid colors matching ingredient ids.  
- Low polycounts; no PBR film realism.  
- One **style sheet** (prompt + 3 reference shots) before batching Modly assets so trucks match.  
- Asset ledger: `assets/MANIFEST.md` (source, prompt, date, license) for Phaser/Unity parity.  
- Never rip competitor APK meshes/textures.

### Explicit art non-goals (v1)

- Full custom hand-sculpted hero set before playtest pass  
- Photoreal materials / complex rigs  
- 3AGameFactory as art factory spine  
- Paying for Meshy/Tripo subscriptions unless Modly cannot deliver usable meshes  

---

## 8. Commercial path (after fun is proven)

1. Freeze rules + level schema from playtests.  
2. **Rewrite** gameplay in **Unity 6** (URP, orthographic fake-3D), import JSON levels.  
3. Add: 80–120 levels, 3 boosters, coins, rewarded ads, interstitial caps, IAP packs, remove-ads, analytics.  
4. Soft launch Android (1–2 geos) → tune difficulty/ARPDAU → iOS.  
5. Tooling: Unity MCP + gamedev-agent-skills; **art per §7** (Modly + fake 3D).

**Not in v1 commercial:** multiplayer, UGC, battle pass (add only if D7 retention supports it).

---

## 9. Monetization posture (Unity phase)

- Hybrid IAA + IAP  
- Mildly tight curve: boosters helpful; avoid mandatory ads before ~level 40  
- Rewarded: extra bay, rearrange sand column, scramble colors  
- IAP: coin packs, booster bundles, ad-free  
- Copy lesson from Bus Fever peers: difficulty calibration drives IAP more than download vanity  

---

## 10. Architecture

### Prototype
- **Engine:** Phaser 3 (or 4 if stable for template) + Vite + TypeScript  
- **Scenes:** Boot → Menu → LevelSelect → Game → Result  
- **Systems:** GridMovement, SandSim, BayManager, ScoopResolver, LevelLoader, HUD  
- **Art:** Geometric placeholders only (see §7)  
- **Host:** localhost; optional free Vercel/itch for playtest links (no domain required)

### Production
- **Engine:** Unity 6 LTS (URP, orthographic fake-3D)  
- **Parity:** Same JSON levels + same sand rules  
- **Art:** Modly GLB (and/or pre-rendered sprites) per §7  
- **SDKs:** Unity IAP, mediation (LevelPlay/AdMob), analytics  

---

## 11. Success metrics

| Gate | Metric |
|------|--------|
| Prototype pass | ≥7/10 playtesters want “one more level”; no rule confusion after level 3 |
| Soft launch interest | D1 ≥ 35%, D7 ≥ 12% (directional) |
| Kill / pivot | Playtesters bounce on sand rules, or “feels like every bus game” with no scoop satisfaction |

---

## 12. Risks & mitigations

| Risk | Mitigation |
|------|------------|
| Sand + truck order too hard to read | Strong colorblind palette; scoop preview highlight |
| Feels like Bus Fever clone | Food truck fantasy + sandfall always visible in first screenshot/video |
| Phaser work thrown away | Keep JSON levels + written rules; only engine code is disposable |
| Port drift | Golden replay tests: same level seed → same win/lose |
| Modly mesh cleanup tax | Style sheet + poly budget; fall back to one small Asset Store pack |

---

## 13. Explicit non-goals (v1)

- Exact Bus Fever Party level clones  
- Capacitor wrap as the long-term store client (allowed later only as experiment; plan is Unity)  
- 3AGameFactory as production spine  
- Domain purchase before soft launch  
- Paid cloud 3D subscriptions as default (Modly first)  
- Final art during Phaser prototype  

---

## 14. Next steps

1. **Done:** Phaser prototype plan — `docs/superpowers/plans/2026-11-15-phaser-food-truck-sandfall-prototype.md`  
2. **Execute** that plan (geometry art only).  
3. After playtest pass: Unity slice + Modly fake-3D art pass per §7.  
