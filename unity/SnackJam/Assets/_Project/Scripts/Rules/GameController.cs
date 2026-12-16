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

        public Phase Phase { get; private set; }
        public IReadOnlyList<TruckState> Trucks => trucks;
        public LevelDef Level => level;
        public int BayCapacity => bays.Capacity;
        public int BayOccupied => bays.Occupied;
        public bool ExtraBayAvailable => !boosterUsed;
        public bool CanUndo => history.Count > 0;
        public List<List<Dish>> StandColumns => stands.ToColumns();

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
            }).ToList();
            c.parking = new ParkingGrid(level.GridWidth, level.GridHeight, level.Blockers, c.trucks);
            c.bays = new Bays(level.Bays);
            c.stands = new Stands(level.Sand);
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
            Phase = Phase,
        };

        public TruckState Truck(string id) => trucks.Find(t => t.Id == id);

        /// <summary>Truck ids a tap would accept right now.</summary>
        public List<string> LegalTaps() => Phase != Phase.Playing || bays.IsFull ? new List<string>() : parking.Movable();

        /// <summary>Compact identity of the position, identical to the TypeScript stateKey().</summary>
        public string StateKey()
        {
            var t = string.Join(",", trucks.Select(x => x.Departed ? "D" : x.BayIndex == null ? "P" : $"B{x.BayIndex}.{x.Filled}"));
            var s = string.Join("|", stands.ToColumns().Select(c => string.Concat(c.Select(d => d.Name()[0]))));
            return $"{t}/{bays.Capacity}/{s}";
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
            if (!parking.CanExit(id)) return Fail("path_blocked");
            var bay = bays.TryAssign(id);
            if (bay == null) return Fail("bays_full");

            truck.BayIndex = bay;
            parking.Remove(id);
            r.Events.Add(new GameEvent(GameEventType.Park, id, bay.Value));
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
            var anyCanExit = parking.Movable().Count > 0;
            var canDeploy = anyCanExit && !bays.IsFull;
            var canUseExtraBay = !boosterUsed && anyCanExit && bays.IsFull;
            Phase = canDeploy || canUseExtraBay ? Phase.Playing : Phase.Lost;
        }
    }
}
