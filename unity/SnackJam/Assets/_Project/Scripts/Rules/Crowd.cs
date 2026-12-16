using System;
using System.Collections.Generic;
using System.Linq;

namespace SnackJam.Rules
{
    public sealed class CrowdState
    {
        public List<Dish> Queue = new();
        /// <summary>Parallel to Queue: true for the VIP.</summary>
        public List<bool> Vip = new();
        public int Mood;
        public int Tips;
        public int Streak;
    }

    public readonly struct ServeResult
    {
        public readonly bool Match;
        public readonly int Index;
        public readonly int Tip;
        public readonly bool IsVip;
        public readonly bool SkippedVip;

        public ServeResult(bool match, int index, int tip, bool vip, bool skippedVip)
        {
            Match = match;
            Index = index;
            Tip = tip;
            IsVip = vip;
            SkippedVip = skippedVip;
        }
    }

    /// <summary>
    /// The festival crowd, ported from prototype/snack-jam/src/game/crowd.ts.
    /// One customer per truck, queued in a fixed order per level. Serving the front order is a "match":
    /// bigger tip, mood up, full mood tips double. Levels with 5+ trucks hide one VIP (triple tips on a match,
    /// skipping them at the front costs 2 mood). Scores only: never decides win or lose.
    /// </summary>
    public static class Crowd
    {
        public const int MaxMood = 5;
        public const int VipMult = 3;

        /// <summary>mulberry32, bit-for-bit the same as the JavaScript, so queues match the web build.</summary>
        static Func<double> Mulberry32(int seed) => () =>
        {
            unchecked
            {
                seed += 0x6d2b79f5;
                var t = (seed ^ (int)((uint)seed >> 15)) * (1 | seed);
                t = (t + (t ^ (int)((uint)t >> 7)) * (61 | t)) ^ t;
                return (uint)(t ^ (int)((uint)t >> 14)) / 4294967296.0;
            }
        };

        public static CrowdState Start(IEnumerable<Dish> truckColors, int seed)
        {
            var queue = truckColors.ToList();
            var rand = Mulberry32(seed);
            for (var i = queue.Count - 1; i > 0; i--)
            {
                var j = (int)Math.Floor(rand() * (i + 1));
                (queue[i], queue[j]) = (queue[j], queue[i]);
            }
            var vip = queue.Select(_ => false).ToList();
            if (queue.Count >= 5) vip[2 + (int)Math.Floor(rand() * Math.Min(3, queue.Count - 2))] = true;
            return new CrowdState { Queue = queue, Vip = vip, Mood = 2 };
        }

        /// <summary>A truck of <paramref name="dish"/> drove off: serve the first customer who ordered it.</summary>
        public static (CrowdState state, ServeResult result) Serve(CrowdState s, Dish dish)
        {
            var index = s.Queue.IndexOf(dish);
            if (index < 0) return (s, new ServeResult(false, -1, 0, false, false));
            var match = index == 0;
            var isVip = s.Vip[index];
            var skippedVip = !match && s.Vip[0];
            var mood = Math.Max(0, Math.Min(MaxMood, s.Mood + (match ? 1 : skippedVip ? -2 : -1)));
            var tip = match ? (2 + mood) * (mood == MaxMood ? 2 : 1) * (isVip ? VipMult : 1) : 1;
            var queue = new List<Dish>(s.Queue);
            var vip = new List<bool>(s.Vip);
            queue.RemoveAt(index);
            vip.RemoveAt(index);
            var next = new CrowdState { Queue = queue, Vip = vip, Mood = mood, Tips = s.Tips + tip, Streak = match ? s.Streak + 1 : 0 };
            return (next, new ServeResult(match, index, tip, isVip, skippedVip));
        }

        /// <summary>Rebuild from the departures so far (after undo).</summary>
        public static CrowdState Replay(CrowdState start, IEnumerable<Dish> departed) =>
            departed.Aggregate(start, (s, d) => Serve(s, d).state);
    }
}
