# Next world twists — decided 2026-12-21 (owner: "use your picks")

Canvas board 69 named the twists for Harbour, Blossom and Harvest. Before building, each needs exact rules. Below is one
proposal per world, plus a simpler fallback. Pick one per world (or rewrite), then they get built like Canyon's padlocks:
rule in `Scripts/Rules`, generator support, tests, look, a teaching level.

Existing mechanics, so the new ones don't repeat them: snowed-in (waits for N departures), gates (open after N),
mystery (hidden dish), blockers (fixed obstacles), tide (bottom rows flood on a timer), padlocks (wait for a specific truck).

## Harbour — Ferry

**Proposal:** one side of the ring road ends at a ferry slip instead of a road. Trucks whose way out is that side drive
onto the ferry, which holds 2. When it is full it sails, and comes back after 2 more trucks have left by road. While it
is away that exit is closed. A ferry-side truck then has to wait, so the order of exits matters.
- Shown: a boat at the slip with 2 deck spots, and a little "back in 2" bubble while it sails.
- Why it's new: the player manages a shared capacity at the exit, not on the board.

**Fallback:** a drawbridge on one side that lifts after every 3 departures and drops after 2. Simpler, but close to gates.

## Blossom — Tied pairs

**Proposal:** two trucks are tied with a ribbon. Tapping either one drives **both** out, so both roads must be clear,
and both dishes go to the stands together.
- Shown: a pink ribbon between their roofs with a bow in the middle.
- Why it's new: one tap, two trucks. Plan two roads at once, and make sure the stands can take both dishes.

**Fallback:** tied trucks must leave one right after the other (the second is the only legal tap after the first).
Easier to build, but it reads like a lock.

## Harvest — Tractor

**Proposal:** a tractor sits in the lot and can't be tapped. After every departure it moves one cell forward along its
row, if that cell is free, and stops at the edge. It closes roads that were open and opens others.
- Shown: a green tractor with a "next move" arrow on the cell ahead of it.
- Why it's new: the board changes because of what the player does. Leaving a truck early can trap the tractor where it hurts.

**Fallback:** hay bales: blockers that disappear after N departures (gates on the lot instead of the road).

## Decision (built)
All three proposals, as below, with one change: the tractor **turns round at the edge** instead of stopping there for
good (a tractor parked forever is just a blocker). World order after Canyon: Blossom (ties, 101-140), Harbour (ferry,
141-180), Harvest (tractor, 181-220), then 40-level visits to all eight worlds in turn.

## My recommendation (original)
Ferry (proposal), Tied pairs (proposal), Tractor (proposal). Each is a different kind of thinking: shared exit capacity,
two roads at once, a moving obstacle. Build order: Tied pairs first (smallest rule change, the strongest "new" feel),
then Ferry, then Tractor (needs the solver to model a moving piece).
