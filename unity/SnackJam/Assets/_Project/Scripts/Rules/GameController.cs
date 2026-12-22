using System.Collections.Generic;
using System.Linq;

namespace SnackJam.Rules
{
    /// <summary>
    /// Rules v2 (docs/MASTER_PLAN.md §3), ported from prototype/snack-jam/src/game/gameController.ts.
    /// Must match the TypeScript step for step: Tests/EditMode/Golden/traces.json checks it.
    /// - Trays are a shared buffer; a parked truck takes its dish from the bottom of ANY stand.
    /// - A truck leaves the lot by driving straight along its facing off any grid edge.
    /// - Lost when no truck can be deployed and Extra Bay cannot change that.
    /// - Serving window (Level.Window &gt; 0): a full truck only leaves when its order is among the first Window
    ///   customers of the queue (Crowd.Start, seeded by the level id); otherwise it waits on its tray.
    /// </summary>
    public sealed class GameController
    {
        public const string ExtraBay = "+bay";

        LevelDef level;
        List<TruckState> trucks;
        ParkingGrid parking;
        Bays bays;
        Stands stands;
        bool boosterUsed;
        List<string> history = new();
        List<Dish> queue;

        public Phase Phase { get; private set; }
        public IReadOnlyList<TruckState> Trucks => trucks;
        public LevelDef Level => level;
        public int BayCapacity => bays.Capacity;
        public int BayOccupied => bays.Occupied;
        public bool ExtraBayAvailable => !boosterUsed;
        public bool CanUndo => history.Count > 0;
        public List<List<Dish>> StandColumns => stands.ToColumns();
        public bool TideIn => parking.TideIn;
        public int? TideTurnsIn => parking.TideTurnsIn;
        public bool IsFlooded(int x, int y) => parking.IsFlooded(x, y);
        /// <summary>Trucks that have left the lot so far; a truck is snowed in while Frozen &gt; Exits.</summary>
        public int Exits => parking.Exits;
        /// <summary>Orders still to serve, front first.</summary>
        public IReadOnlyList<Dish> Queue => queue;

        GameController() { }

        public static GameController FromLevel(LevelDef level)
        {
            var c = new GameController { level = level };
            c.trucks = level.Trucks.Select((t, i) => new TruckState
            {
                Id = $"truck-{i}",
                X = t.X,
                Y = t.Y,
                Facing = t.Facing,
                Color = t.Color,
                Capacity = t.Capacity,
                Length = t.Length,
                Frozen = t.Frozen,
                Hidden = t.Hidden,
                LockedBy = t.LockedBy,
                TiedTo = t.TiedTo,
            }).ToList();
            c.parking = new ParkingGrid(level.GridWidth, level.GridHeight, level.Blockers, c.trucks, level.TideRows, level.TidePeriod, level.Gates,
                level.Ferry, level.Tractors);
            c.bays = new Bays(level.Bays);
            c.stands = new Stands(level.Sand);
            c.queue = Crowd.Start(level.Trucks.Select(t => t.Color), level.Id).Queue;
            c.RefreshPhase();
            return c;
        }

        /// <summary>Independent copy, for search (solver, hints).</summary>
        public GameController Clone() => new()
        {
            level = level,
            trucks = trucks.Select(t => t.Clone()).ToList(),
            parking = parking.Clone(),
            bays = bays.Clone(),
            stands = stands.Clone(),
            boosterUsed = boosterUsed,
            history = new List<string>(history),
            queue = new List<Dish>(queue),
            Phase = Phase,
        };

        public TruckState Truck(string id) => trucks.Find(t => t.Id == id);

        /// <summary>A mystery truck shows its dish once nothing stands in its road (monotonic: trucks only leave, gates only open).</summary>
        public bool IsHidden(string id)
        {
            var t = Truck(id);
            if (t == null || !t.Hidden || t.Departed || t.BayIndex != null) return false;
            var b = parking.ExitBlock(id);
            return b == ParkingGrid.Block.Blocked || b == ParkingGrid.Block.Gated;
        }

        public bool GateClosed(int x, int y) => parking.GateClosed(x, y);

        /// <summary>Padlocked: its key truck is still on the lot.</summary>
        public bool IsLocked(string id)
        {
            var t = Truck(id);
            if (t == null || t.LockedBy == 0) return false;
            var key = Truck($"truck-{t.LockedBy - 1}");
            return !key.Departed && key.BayIndex == null;
        }

        /// <summary>Its ribbon mate, or null.</summary>
        public TruckState Mate(string id) => Truck(id) is { TiedTo: > 0 } t ? trucks[t.TiedTo - 1] : null;

        /// <summary>Trays a tap on this truck fills: two for a tied pair.</summary>
        int Need(string id) => Truck(id).TiedTo > 0 ? 2 : 1;

        public Facing? Ferry => parking.Ferry;
        public int FerryLoad => parking.FerryLoad;
        public int FerryBackIn => parking.FerryBackIn;
        public IReadOnlyList<(int X, int Y, Facing Facing)> Tractors => parking.Tractors;
        public bool IsOccupied(int x, int y, string ignore = null, string ignore2 = null) => parking.IsOccupied(x, y, ignore, ignore2);
        /// <summary>Whether this truck's own road is clear (a tied truck can still be held back by its mate's).</summary>
        public bool OwnRoadClear(string id) => parking.OwnBlock(id) == ParkingGrid.Block.None;

        /// <summary>Truck ids a tap would accept right now.</summary>
        public List<string> LegalTaps() => Phase != Phase.Playing ? new List<string>()
            : parking.Movable().Where(id => Need(id) <= bays.Capacity - bays.Occupied).ToList();

        /// <summary>Compact identity of the position, identical to the TypeScript stateKey().</summary>
        public string StateKey()
        {
            var t = string.Join(",", trucks.Select(x => x.Departed ? "D" : x.BayIndex == null ? "P" : $"B{x.BayIndex}.{x.Filled}"));
            var s = string.Join("|", stands.ToColumns().Select(c => string.Concat(c.Select(d => d.Name()[0]))));
            return $"{t}/{bays.Capacity}/{s}{parking.Key()}";
        }

        public TapResult TapTruck(string id)
        {
            var r = new TapResult();
            TapResult Fail(string reason)
            {
                r.Reason = reason;
                return r;
            }
            if (Phase != Phase.Playing) return Fail("not_playing");
            var truck = Truck(id);
            if (truck == null || truck.Departed || truck.BayIndex != null) return Fail("invalid_truck");
            switch (parking.ExitBlock(id))
            {
                case ParkingGrid.Block.Blocked: return Fail("path_blocked");
                case ParkingGrid.Block.Frozen: return Fail("snowed_in");
                case ParkingGrid.Block.Locked: return Fail("locked");
                case ParkingGrid.Block.Flooded: return Fail("flooded");
                case ParkingGrid.Block.Gated: return Fail("gate_closed");
                case ParkingGrid.Block.Ferry: return Fail("ferry_away");
            }
            if (Need(id) > bays.Capacity - bays.Occupied) return Fail("bays_full");

            foreach (var t in Mate(id) is { } m ? new[] { truck, m } : new[] { truck })
            {
                var bay = bays.TryAssign(t.Id).Value;
                t.BayIndex = bay;
                parking.Remove(t.Id);
                r.Events.Add(new GameEvent(GameEventType.Park, t.Id, bay));
            }
            ScoopAll(r.Events);
            RefreshPhase();
            history.Add(id);
            r.Ok = true;
            return r;
        }

        /// <summary>Step back one accepted action, including out of a lost state. Rules are deterministic, so this replays history.</summary>
        public bool Undo()
        {
            if (history.Count == 0) return false;
            var fresh = FromLevel(level);
            foreach (var a in history.Take(history.Count - 1))
            {
                if (a == ExtraBay) fresh.UseExtraBay();
                else fresh.TapTruck(a);
            }
            trucks = fresh.trucks;
            parking = fresh.parking;
            bays = fresh.bays;
            stands = fresh.stands;
            boosterUsed = fresh.boosterUsed;
            history = fresh.history;
            queue = fresh.queue;
            Phase = fresh.Phase;
            return true;
        }

        /// <summary>Once per level: one more tray.</summary>
        public bool UseExtraBay()
        {
            if (Phase != Phase.Playing || boosterUsed) return false;
            bays.Add();
            boosterUsed = true;
            RefreshPhase();
            history.Add(ExtraBay);
            return true;
        }

        /// <summary>Until nothing changes: each parked truck, in tray order, takes its dish from stand bottoms left to right; a full truck departs.</summary>
        void ScoopAll(List<GameEvent> events)
        {
            var progressed = true;
            while (progressed)
            {
                progressed = false;
                foreach (var (bay, truckId) in bays.ListOccupied())
                {
                    var truck = Truck(truckId);
                    for (var pile = 0; pile < stands.Width && truck.Filled < truck.Capacity; pile++)
                    {
                        var n = stands.Scoop(pile, truck.Color, truck.Capacity - truck.Filled);
                        if (n <= 0) continue;
                        truck.Filled += n;
                        events.Add(new GameEvent(GameEventType.Scoop, truckId, bay, pile, n));
                        progressed = true;
                    }
                    if (truck.Filled >= truck.Capacity)
                    {
                        var order = queue.IndexOf(truck.Color);
                        if (level.Window > 0 && (order < 0 || order >= level.Window)) continue; // waits for its customer
                        if (order >= 0) queue.RemoveAt(order);
                        bays.Release(bay);
                        truck.BayIndex = null;
                        truck.Departed = true;
                        events.Add(new GameEvent(GameEventType.Depart, truckId, bay));
                        progressed = true;
                    }
                }
            }
        }

        void RefreshPhase()
        {
            if (trucks.All(t => t.Departed))
            {
                Phase = Phase.Won;
                return;
            }
            var free = bays.Capacity - bays.Occupied;
            var needs = parking.Movable().Select(Need).ToList();
            var canDeploy = needs.Any(n => n <= free);
            var canUseExtraBay = !boosterUsed && needs.Any(n => n <= free + 1);
            Phase = canDeploy || canUseExtraBay ? Phase.Playing : Phase.Lost;
        }
    }
}
