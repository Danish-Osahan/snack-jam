# R&D: Mobile Bus-Jam Puzzle (inspired by Bus Fever Party)

**Date:** 2026-11-15  
**Goal:** Assess whether a Bus Fever–style mobile game is buildable and monetizable for a small / AI-assisted team, and recommend stack + plan.

---

## 1. What Bus Fever Party actually is

**Genre:** Casual hybrid puzzle — parking-lot traffic jam (Rush Hour–style) + color-matched passenger boarding.

**Core loop (1–3 min levels):**
1. Parking lot packed with buses; each moves only along its arrow.
2. Tap a bus that has a clear path → it moves to a limited waiting bay.
3. Color-matched passengers from a queue board that bus.
4. Full bus departs; clear all buses without filling every bay → win.
5. Fail states push boosters (VIP / Arrange / Jumble) via coins or rewarded ads.

**Product facts (as of late 2026):**
| Signal | Value |
|--------|--------|
| Publisher | Lumi Games / Faith Mobile Limited |
| Platforms | iOS + Android |
| Model | Free + ads + IAP |
| App Store | ~4.7★, #4 Casual (US), ~29K ratings |
| Scale | ~51M downloads (Bus Fever Party); peer Bus Traffic Fever ~62M |
| IAP packs | Coins, boosters, Ad-Free Pass/Bundle (~$2–$32) |
| Live ops | New levels ~biweekly, limited challenges, leaderboards |

**Competitor monetization lesson (Gamigion analysis):**
| Title | Downloads | Lifetime IAP | Design posture |
|-------|-----------|--------------|----------------|
| Bus Traffic Fever (GOODROID) | ~62M | ~$19M | Harder, pay-to-solve, high RPD |
| Bus Fever Party (Lumi) | ~51M | ~$1.5M | Softer, feel-good clears, ads carry more |

Same genre, ~13× IAP gap. Difficulty curve and booster necessity drive IAP more than download volume.

**Category status:** Saturated. Store “You Might Also Like” is full of near-clones (Bus Crowd, Color Puzzle Jam, Jam Bus: Sandfall, Bus Master, etc.). A straight clone fights UA costs and clone noise.

---

## 2. Feasibility verdict

| Question | Answer |
|----------|--------|
| Can we build a playable MVP? | **Yes.** Mechanics are 2D grid / discrete moves, data-driven levels, no netcode required for v1. |
| Solo / tiny team + AI tools? | **Yes** for prototype → soft launch. Harder for polished live ops + UA. |
| Can it generate revenue? | **Yes in principle** (genre is proven F2P). **Hard in practice** without differentiation + UA budget or organic niche. |
| Clone the exact game? | **Technically easy, commercially weak.** Risk of takedown/policy noise is low for mechanic clones; risk of zero installs is high. |
| Realistic first revenue target | Soft launch → prove D1/D7 retention + ARPDAU on small UA; treat “App Store hit” as optional upside. |

**Build difficulty (rough):**
- Core puzzle + 50 hand-authored levels: **2–6 weeks** with Unity/Godot + AI assist
- 200+ levels, boosters, ads, IAP, analytics, ASO: **+4–10 weeks**
- Soft launch polish + live ops cadence: **ongoing**

---

## 3. How your linked tools map

| Repo | Role | Fit for this game |
|------|------|-------------------|
| [Unity MCP](https://github.com/CoplayDev/unity-mcp) | AI ↔ Unity Editor (scenes, scripts, tests) | **High** if Unity is the engine |
| [Modly](https://github.com/lightningpixel/modly) | Local image→3D mesh | **Medium** — cute 3D buses/props; overkill if you ship flat 2.5D |
| [3AGameFactory](https://github.com/OpenDCAI/GameFactory-3A) | Agent skills + asset/code gen across UE/Unity/Godot/three.js | **Medium** — asset/pipeline ideas; too heavy as the product spine for a casual jam puzzle |
| [Claude Code Game Studios](https://github.com/Donchitos/Claude-Code-Game-Studios) | Brief → browser prototype → grow | **High for week-1 prototype** of rules & feel |
| [sprite-sheet-creator](https://github.com/blendi-remade/sprite-sheet-creator) | fal.ai 2D sprite sheets | **High** if pixel/hand-drawn 2D look |
| [PlayCanvas engine](https://github.com/playcanvas/engine) | WebGL engine, mobile web / wrapped apps | **Viable** for web-first or lightweight 3D |
| [awesome-gamedev-agent-skills](https://github.com/gamedev-skills/awesome-gamedev-agent-skills) | 79 engine/genre skills + router | **High** — install for whichever engine you pick |

**Bottom line:** Treat these as a **production toolchain**, not the game itself. The product is levels + feel + monetization + distribution.

---

## 4. Stack options (3 approaches)

### A — Unity mobile F2P (recommended for revenue path)
**Engine:** Unity 6 LTS  
**AI:** Unity MCP + gamedev-agent-skills (Unity bundle)  
**Art:** Stylized 2.5D or simple 3D (Modly / store packs / Imagine)  
**Monetization:** Unity IAP + LevelPlay / AdMob mediation  
**Analytics:** Unity Analytics or GameAnalytics + Adjust/AppsFlyer later  
**Why:** Mature mobile ads/IAP, soft-launch tooling, easiest path to store revenue experiments.

### B — Godot 4 (recommended for cost / ownership)
**Engine:** Godot 4  
**AI:** gamedev-agent-skills (Godot) + optional Claude Game Studios process  
**Export:** Android + iOS  
**Ads/IAP:** AdMob / AppLovin plugins + Godot IAP plugins  
**Why:** Zero engine royalty, great 2D, fast iteration. Slightly more DIY for mediation and UA tooling.

### C — Web prototype first, then port
**Week 1–2:** Claude Code Game Studios / Phaser or PlayCanvas browser prototype  
**Then:** Port proven rules to Unity or Godot for store + ads  
**Why:** Cheapest way to validate “is the twist fun?” before store setup.

**Recommendation:** **C for validation → A for commercial ship** if revenue is the primary goal. Pure B if you want max ownership and lower tooling cost.

---

## 5. Product strategy (do not ship a clone)

Pick **one twist** so ASO and ads have a story:

1. **Theme twist** — food trucks, school buses, airport tugs, cargo drones (same rules, different fantasy).
2. **Mechanic twist** — conveyor passengers, timed waves, dual queues, sandfall merge (like Jam Bus: Sandfall).
3. **Mode twist** — daily seed puzzles + shareable solutions; async “send a jam” to friends.
4. **Monetization twist** — fairer difficulty than Party (fewer forced ads mid-level); sell cosmetics / season themes instead of pure paywalls (harder to hit Party-scale IAP, better reviews).

**Suggested positioning for a first product:**  
“Color-match parking jam” with a **distinct theme + fair booster economy + strong early levels**, soft-launched in 1–2 countries.

---

## 6. Monetization model (hybrid)

Proven in this genre:

| Lever | When | Notes |
|-------|------|--------|
| Rewarded ads | Extra bay, revive, free booster | Highest voluntary intent |
| Interstitials | After clear / fail (capped) | Don’t spam mid-solve if you want ratings |
| Soft currency | Level rewards, daily | Fuels booster packs |
| IAP packs | Coins, booster bundles | Price ladder ~$2–$20 |
| Remove ads | One-time or bundle | Strong whale-light conversion |
| Battle pass / season | After retention exists | Don’t build day 1 |

**Design choice that decides revenue:**
- **Soft curve (Party-like):** more downloads/feel-good, lower IAP, lean on IAA.
- **Tight curve (Traffic Fever-like):** higher IAP, more 1★ “paywall” reviews, needs careful fairness.

For a new indie: start **mildly tight** (boosters helpful, rarely mandatory before ~level 40), measure, then tune.

---

## 7. 90-day plan

### Phase 0 — Decide (this week)
- Theme + one mechanic twist
- Engine path (C→A or B)
- Success metrics: D1 ≥ 35%, D7 ≥ 12%, ARPDAU target after soft launch

### Phase 1 — Prototype (weeks 1–2)
- Browser or Unity vertical slice: move → bay → board → depart
- 15 levels proving tutorial → first fail → first booster
- Playtest with 5–10 people; kill or pivot twist

### Phase 2 — MVP (weeks 3–6)
- 80–120 levels (data JSON / ScriptableObjects)
- 3 boosters, coins, fail/retry UX
- Ads + IAP sandbox
- Analytics events: start, clear, fail, booster, ad, purchase
- Art pass: readable colors (colorblind-safe palette)

### Phase 3 — Soft launch (weeks 7–10)
- Ship Android (and/or iOS) in 1–2 geos (e.g. CA, AU, or PH/IN for volume)
- Small UA budget ($20–50/day) or organic TikTok creatives
- Tune difficulty + ad frequency from funnel

### Phase 4 — Scale or stop (weeks 11–13)
- Scale if LTV > CPI with headroom
- Else: theme reskin / mechanic pivot / shelf the project cheaply

---

## 8. Cost sketch (indie)

| Item | Low | Realistic |
|------|-----|-----------|
| Dev time | Your time + AI | 1–3 months calendar |
| Art/SFX | AI + free packs | $0–$1.5k |
| Accounts (Apple/Google) | $99 + $25 | same |
| Soft launch UA | $0 | $500–$3k |
| Mediation / MMP | free tiers | scale later |

---

## 9. Risks

1. **Saturation** — “bus jam” creatives are everywhere; UA CPIs can spike.
2. **Clone perception** — reviews and ASO may call you a copy; theme/twist matter.
3. **Ad fatigue** — mid-level forced ads destroy retention (Party reviews show this).
4. **Level authorship** — 200+ good levels is the real content cost; need a level editor + solvability checker.
5. **Store policy / privacy** — ATT, Play Data Safety, ad SDK compliance from day one.

---

## 10. Recommended toolchain (concrete)

If shipping for revenue:

```
Prototype:  Claude Game Studios / Phaser OR Unity blank scene
Production: Unity 6 + Unity MCP + awesome-gamedev-agent-skills (unity)
Art:        Stylized low-poly OR flat 2D (sprite-sheet-creator / Imagine)
3D props:   Modly only if 3D buses are the look
Levels:     JSON/ScriptableObject + automated “is solvable” solver
Live ops:   Remote config (Unity Remote Config / Firebase)
Ads/IAP:    LevelPlay + Unity IAP
```

Skip 3AGameFactory as the spine for v1; revisit later for asset batching if you expand themes.

---

## 11. Decisions locked (2026-11-15)

| Decision | Choice |
|----------|--------|
| Priority | Validate fun first |
| Twist | Sand / merge-fall ingredients |
| Theme | Food trucks |
| Path | Phaser prototype → Unity rewrite for commercial |
| Art | Fake 3D (orthographic) + Modly hero props; Phaser stays geometric |
| Domain | Not required for prototype or Capacitor; Unity path planned |
| Design spec | `docs/superpowers/specs/2026-11-15-food-truck-sandfall-jam-design.md` (§7 art) |
| Phaser plan | `docs/superpowers/plans/2026-11-15-phaser-food-truck-sandfall-prototype.md` |

### Still open
1. Final game title  
2. Soft vs tight monetization (tune after soft launch)  
3. Soft-launch UA budget  
