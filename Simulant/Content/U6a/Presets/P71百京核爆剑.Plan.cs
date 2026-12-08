using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U6a.Presets
{
    internal enum ExaflareStrategy
    {
        OneThenMelee,
        OneThenRanged,
        MeleeTwo,
        RangedTwo
    }

    internal static class P71百京核爆剑Plan
    {
        private static readonly Vector2 Center = new Vector2(100, 100);
        private const float Clearance = 6.26f;

        internal static (Vector2 Point, float Heading)[][] Blasts(Vector2 front, int[] directions)
        {
            var right = new Vector2(-front.Y, front.X);
            var centers = new[] { Center + 4 * front - 6.928203f * right, Center + 4 * front + 6.928203f * right, Center - 8 * front };
            var angle = Math.Atan2(front.X, front.Y);
            var results = new (Vector2 Point, float Heading)[6][];
            results[0] = centers.Select((point, index) => (point, (float)(angle + Math.PI + directions[index] * Math.PI / 4))).ToArray();
            for (var step = 1; step < results.Length; step++)
            {
                var blasts = new (Vector2 Point, float Heading)[9];
                for (var source = 0; source < centers.Length; source++)
                {
                    for (var ray = 0; ray < 3; ray++)
                    {
                        var heading = results[0][source].Heading + (ray - 1) * Math.PI / 2;
                        var movement = new Vector2((float)Math.Sin(heading), (float)Math.Cos(heading)) * 7 * step;
                        // 初始施法者沿右转 90° 的地火前进，另外两路由独立实体接手。
                        var index = ray == 2 ? source : centers.Length + source * 2 + ray;
                        blasts[index] = (centers[source] + movement, (float)heading);
                    }
                }
                results[step] = blasts;
            }
            return results;
        }

        internal static (Vector2 Start, Vector2 Cross, Vector2? Exit) Find(Vector2 front, int[] directions,
            bool ice, ExaflareStrategy strategy, (Vector2 Point, float Heading)[][] blasts)
        {
            var right = new Vector2(-front.Y, front.X);
            var centers = blasts[0].Select(blast => blast.Point).ToArray();
            var near = strategy == ExaflareStrategy.OneThenMelee || strategy == ExaflareStrategy.MeleeTwo;
            var preferOne = strategy == ExaflareStrategy.OneThenMelee || strategy == ExaflareStrategy.OneThenRanged;
            var priority = near ? new[] { 0, 1, 2 } : new[] { 2, 0, 1 };
            var safeStarts = Grid(front, right, Center, 15, 0.5f).Where(point =>
            {
                var radius = Vector2.Distance(point, Center);
                return (ice ? radius < 7.7f : radius > 8.3f) && Safe(point, blasts[0]);
            }).ToArray();
            var later = blasts.Skip(2).SelectMany(row => row).ToArray();

            if (preferOne)
            {
                foreach (var index in priority)
                {
                    var point = centers[index];
                    if (Safe(point, blasts[1]) && Safe(point, later) && Approach(point, safeStarts, out var start))
                        return (start, point, null);
                }
            }

            foreach (var index in priority.Where(index => near ? index != 2 : index == 2))
            {
                var point = centers[index];
                var exit = index == 2 ? Center - 12.72f * front : directions[2] % 2 != 0 ? Center + 1.13f * front :
                    Center - 2.72f * front + (index == 1 ? 9.29f : -9.29f) * right;
                foreach (var cross in Grid(front, right, point, 1, 0.5f).OrderBy(p => Vector2.DistanceSquared(point, p)))
                {
                    if (!Safe(cross, blasts[1]) || !Approach(cross, safeStarts, out var start))
                        continue;
                    var destination = Grid(front, right, exit, 2, 0.5f).Where(p =>
                        Vector2.DistanceSquared(p, cross) < 9.3f * 9.3f && Safe(p, later))
                        .OrderBy(p => Vector2.DistanceSquared(exit, p)).FirstOrDefault();
                    if (destination != Vector2.Zero)
                        return (start, cross, destination);
                }
            }

            // 靠近判定边界的组合，仍按同一侧的两步思路，在实际安全区内选取落点。
            var crossCandidates = priority.Where(index => near ? index != 2 : index == 2)
                .SelectMany(index => Grid(front, right, centers[index], 3, 0.5f))
                .Where(point => Safe(point, blasts[1]));
            foreach (var cross in crossCandidates)
            {
                if (!Approach(cross, safeStarts, out var start))
                    continue;
                var destination = Grid(front, right, cross, 8.5f, 0.5f)
                    .Where(point => Vector2.DistanceSquared(point, cross) < 9.3f * 9.3f && Safe(point, later))
                    .OrderBy(point => Vector2.DistanceSquared(point, Center)).FirstOrDefault();
                if (destination != Vector2.Zero)
                    return (start, cross, destination);
            }
            throw new InvalidOperationException("无法按当前解法找到绝龙诗 P7 地火的安全走位。");
        }

        private static bool Approach(Vector2 point, Vector2[] candidates, out Vector2 start)
        {
            start = candidates.OrderBy(p => Vector2.DistanceSquared(p, point)).FirstOrDefault();
            return start != Vector2.Zero && Vector2.DistanceSquared(start, point) < 9.15f * 9.15f;
        }

        private static IEnumerable<Vector2> Grid(Vector2 front, Vector2 right, Vector2 point, float radius, float spacing)
        {
            var count = (int)(radius / spacing);
            for (var x = -count; x <= count; x++)
            {
                for (var y = -count; y <= count; y++)
                {
                    var candidate = point + spacing * (right * x + front * y);
                    if (Vector2.DistanceSquared(candidate, Center) < 19.4f * 19.4f)
                        yield return candidate;
                }
            }
        }

        private static bool Safe(Vector2 point, IEnumerable<(Vector2 Point, float Heading)> wave)
            => wave.All(blast => Vector2.DistanceSquared(point, blast.Point) > Clearance * Clearance);
    }
}
