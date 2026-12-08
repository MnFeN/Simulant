using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7b.Presets
{
    internal readonly struct ExaflareBlast
    {
        internal readonly double At;
        internal readonly Vector2 Position;

        internal ExaflareBlast(double at, Vector2 position)
        {
            At = at;
            Position = position;
        }
    }

    internal readonly struct ExaflareLeg
    {
        internal readonly double Start;
        internal readonly double Arrival;
        internal readonly Vector2 Position;

        internal ExaflareLeg(double start, double arrival, Vector2 position)
        {
            Start = start;
            Arrival = arrival;
            Position = position;
        }
    }

    internal static class P54混沌末世Plan
    {
        private const double Interval = 0.25;
        private const int LastTick = 87;
        private const int Span = 8;
        private const float RadiusWithMargin = 6.35f;
        internal const double WaveInterval = 2.5;

        internal static double BlastAt(int wave, int step)
            => wave * WaveInterval + (step == 0 ? 3.97 : 4.069 + step * 0.513);

        internal static Vector2 LineStart(int line, bool left)
        {
            var offset = 5 * line;
            return left ? new Vector2(65 + offset, 100 - offset) : new Vector2(100 + offset, 65 + offset);
        }

        internal static IReadOnlyList<ExaflareLeg> Find(IReadOnlyList<ExaflareBlast> blasts, Vector2 preference, Vector2 spread, Random random)
        {
            // 随机扰动整组候选点。保证完整取样区安全后，只向队员提交目的范围和截止时间。
            var center = new Vector2(100, 100);
            var offset = new Vector2((float)(random.NextDouble() - 0.5), (float)(random.NextDouble() - 0.5)) * 0.4f;
            var positions = (from x in Enumerable.Range(-3, 7)
                             from y in Enumerable.Range(-3, 7)
                             let point = center + new Vector2(5 * x, 5 * y) + offset
                             where Vector2.DistanceSquared(center, point) < 19.5f * 19.5f
                             select point).Append(spread).ToArray();
            var end = positions.Length - 1;
            var cost = new float[LastTick + 1, positions.Length];
            var predecessor = new (int Time, int Point)[LastTick + 1, positions.Length];
            for (var tick = 0; tick <= LastTick; tick++)
                for (var point = 0; point < positions.Length; point++)
                    cost[tick, point] = float.PositiveInfinity;

            var nearbyBlasts = Enumerable.Range(0, LastTick + 1)
                .Select(tick => blasts.Where(blast => blast.At >= tick * Interval && blast.At <= (tick + Span) * Interval)
                    .OrderBy(blast => blast.At).ToArray())
                .ToArray();
            const int initialTick = 15;
            for (var point = 0; point < end; point++)
            {
                cost[initialTick, point] = Vector2.Distance(positions[point], preference) * 0.4f;
                predecessor[initialTick, point] = (-1, -1);
            }

            for (var tick = initialTick; tick < LastTick; tick++)
            {
                var start = tick * Interval;
                for (var from = 0; from < positions.Length; from++)
                {
                    if (float.IsPositiveInfinity(cost[tick, from]))
                        continue;
                    var source = positions[from];
                    for (var to = 0; to < positions.Length; to++)
                    {
                        var target = positions[to];
                        var length = Vector2.Distance(source, target);
                        var steps = from == to ? 1 : (int)Math.Ceiling((length / 6 + 0.22) / Interval);
                        if (steps > Span || tick + steps > LastTick)
                            continue;

                        var arrival = tick + steps;
                        var distanceCost = arrival < 73 ? Vector2.Distance(target, preference) * 0.025f * steps : 0;
                        var nextCost = cost[tick, from] + distanceCost + (from == to ? 0 : 0.8f + length * 0.08f);
                        if (nextCost >= cost[arrival, to] || !SafeDuring(nearbyBlasts[tick], source, target, start, arrival * Interval))
                            continue;
                        cost[arrival, to] = nextCost;
                        predecessor[arrival, to] = (tick, from);
                    }
                }
            }

            if (float.IsPositiveInfinity(cost[LastTick, end]))
                throw new InvalidOperationException("无法为模拟队员找到可在混沌涡旋结算前到达的地火安全路线。");

            var route = new List<ExaflareLeg>();
            var endTick = LastTick;
            var endPoint = end;
            while (true)
            {
                var previous = predecessor[endTick, endPoint];
                if (previous.Time < 0)
                    break;
                if (previous.Point != endPoint)
                    route.Add(new ExaflareLeg(previous.Time * Interval, endTick * Interval, positions[endPoint]));
                endTick = previous.Time;
                endPoint = previous.Point;
            }
            route.Add(new ExaflareLeg(0, route.Count == 0 ? LastTick * Interval : route[route.Count - 1].Start, positions[endPoint]));
            route.Reverse();
            return route;
        }

        private static bool SafeDuring(ExaflareBlast[] blasts, Vector2 source, Vector2 target, double start, double end)
        {
            var vector = target - source;
            var length = vector.Length();
            foreach (var blast in blasts)
            {
                if (blast.At > end)
                    break;

                var closest = source;
                if (length > 0)
                {
                    // 以普通跑动至冲刺的进度区间检查，涵盖位置同步和移动启动的余量。
                    var elapsed = blast.At - start;
                    var low = Math.Max(0, Math.Min(1, (elapsed - 0.22) * 6 / length));
                    var high = Math.Max(low, Math.Min(1, (elapsed + 0.08) * 7.8 / length));
                    var projection = Vector2.Dot(blast.Position - source, vector) / (length * length);
                    closest += vector * (float)Math.Max(low, Math.Min(high, projection));
                }
                if (Vector2.DistanceSquared(blast.Position, closest) <= RadiusWithMargin * RadiusWithMargin)
                    return false;
            }
            return true;
        }
    }
}
