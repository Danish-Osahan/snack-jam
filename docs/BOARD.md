# Snack Jam board

One ticket per line: `SJ-n · title · notes`. Move the line between columns; never reuse a number.
Anything agreed or raised in chat gets a ticket here before the topic changes. Newest done on top.
Long history stays in `docs/PROGRESS.md`; this file is the work list.

**Next number:** SJ-39

## In progress

- (none)

## To do

### Now (next up, in order)
- SJ-3 · **More trails: one per world** · petals (Blossom), snowflakes (Winter), bubbles (Harbour), leaves (Harvest)… Shop never runs dry. Canvas design first. Procedural, ~0 MB.
- SJ-4 · **Device check: world palettes** · dusty Canyon and amber Harvest trucks sit close to their warm ground; check on a phone in daylight.
- SJ-5 · **Hide shop coin packs while IAP is off** · no dead store buttons at review.
- SJ-37 · Home bubbles and banner art show Night's dishes · use the current chapter world's icons (small).
- SJ-6 · **Commit current work** · worlds, rope, audio, 2060 levels, audit, ad fixes, tester bugs, tint switch, palettes. Owner says when; never push.

### Levels
- SJ-7 · Lesson levels 141 (ferry) and 181 (tractor): make the lesson twist matter.
- SJ-8 · Hand-made level 4 shares level 2's layout.
- SJ-9 · End of content after level 2060.

### Game systems
- SJ-10 · Daily puzzle and win streak (no streak protection for sale).
- SJ-11 · Hard-level badge and bigger payout.
- SJ-12 · World variants on later laps.
- SJ-13 · Thicker neon (Night).
- SJ-14 · Festival tab check.
- SJ-15 · Notifications (no guilt).
- SJ-16 · Cloud save: iCloud key-value + Play Games Saved Games, no own backend.
- SJ-17 · Settings rows: Language, Restore purchases.
- SJ-18 · Colour-blind mode (symbol on trucks) · only if playtesters ask.
- SJ-19 · Night palette colour-blind tune (gap 7.5 → ~20) · optional, changes the canvas look.
- SJ-20 · Garage turntable / island trucks use last-played world's colours · fix if it looks wrong.
- SJ-21 · Ad pacing review after retention data (interstitial from 15, every 3 levels / 120 s).

### QA (device)
- SJ-22 · Rewarded ads: watch to the end and skip; reward only when finished.
- SJ-23 · Trails and decals show after buying.
- SJ-24 · Real-money purchase on device (sandbox account) · when IAP returns.
- SJ-25 · Rewarded ads with real AdMob IDs.
- SJ-26 · Full simulator retest of tester bug round 2 (X buttons, trail on lot exit, tied pair, Home header, Day 7).

### Ship blockers
- SJ-27 · Android build and test.
- SJ-28 · Domain: privacy policy and support URL.
- SJ-29 · Real AdMob IDs.
- SJ-30 · Store listings.
- SJ-31 · Playtest with 10 people (`docs/playtest/`, script needs Rules v2 refresh).

## Done

- SJ-38 · Teach 'serve NEXT first' (2026-12-22) · level 3 tutorial line (via `SPECS`, regenerated + exported; only level 3 changed); skip float reads 'Skipped the line -1/-2' and the NEXT bubble shakes 0.5 s; lose tip names line order only on window levels, else 'park trucks whose dish is ready to take'. Web 189/189, EditMode 223/223, PlayMode 23/23. Size: 0.
- SJ-36 · ×3 badge covered NEXT (2026-12-22) · `.mult` moved to the bubble's bottom-right.
- SJ-35 · Bigger 'now serving' dish (2026-12-22) · pickup serving 2.0 → 2.4×, its lit plate wider and brighter. Kitchen size unchanged (lot keeps its room).
- SJ-34 · Stronger Blossom palette, less pale plates (2026-12-22) · Blossom E8577E FFD447 3F6FD8 7CC45E BD8CEA (lightness spread; colour-blind gap 18.5, was 10). Plate whitening 45% → 25% in every world (Night too).
- SJ-2 · World dish icons (2026-12-22) · 40 icons at 128 px from `dishes.py -- icons`; `BoardView.DishIcon` feeds the queue bubbles and truck meters. Menu art (Home bubbles, banner) still Night's. All four: iOS data +0.36 MB. EditMode 223/223, PlayMode 23/23.
- SJ-1 · Per-world dishes (2026-12-22) · 35 dishes, `art/blender/dishes.py` (`-- unity` exports `dish_<world>_<slot>`, `-- sheet` renders board 71). `BoardView.Spawn` swaps `dish_red` for the world's set (`DishWorld`); `Recolour` paints it in the world palette. Tuned for the game camera (tilted watermelon and ice pop, no glass in URP). iOS data +3.8 MB (62 → 66). EditMode 223/223, PlayMode 23/23.
- SJ-33 · World palettes, bold themes (approved 2026-12-22) · `Look.Palette` per world tints vehicles and 3D dishes (`BoardView.Recolour`). Colour-blind gap 10+ in every world. Canvas board 70.
- SJ-32 · Vehicle tint switch (2026-12-22) · one white model per vehicle and length; iOS data 83 → 62 MB.
- Earlier work: see `docs/PROGRESS.md` → Done.
