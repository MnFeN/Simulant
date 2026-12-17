using Simulant.Content.U6a.ActionDefs;
using Simulant.Content.U6a.Mechanics;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6a.Presets
{
    [PhaseSelectionOrder(7.1)]
    internal sealed class P71百京核爆剑 : U6aPreset
    {
        internal const ExaflareStrategy DefaultFireStrategy = ExaflareStrategy.OneThenMelee;

        public override string Name => "P7-1 百京核爆剑（地火）";
        public override string Description => "练习三向地火、钢铁月环、两次接刀。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(FireStrategy), "地火解法", DefaultFireStrategy,
                (ExaflareStrategy.OneThenMelee, "优先一步，备选近战两步"),
                (ExaflareStrategy.OneThenRanged, "优先一步，备选远程两步"),
                (ExaflareStrategy.MeleeTwo, "近战两步火"),
                (ExaflareStrategy.RangedTwo, "远程两步火")),
            BaitOrderOption()
        };

        public ExaflareStrategy FireStrategy { get; set; }

        public P71百京核爆剑() : base(10)
        {
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            timeline.At(3, () => Play(Build(this, 1, FireStrategy)), "第 1 轮百京核爆剑");
            timeline.At(15.75, 三剑一体.Build(this, BaitOrder, 0, firstHit: 2.42));
            return Finish(timeline, 24);
        }

        private const float Clearance = 6.26f;

        internal static (Vector2 Point, float Heading)[][] Blasts(Vector2 front, int[] fireDir8)
        {
            var centers = P7SwordDirections(front).Select(SwordCenter).ToArray();
            var northHeading = (-front).Heading();
            double Heading(int dir8) => dir8.Dir8ToRad().ToWorldHeading(northHeading);
            var results = new (Vector2 Point, float Heading)[6][];
            results[0] = centers.Select((point, index) => (point, (float)Heading(fireDir8[index]))).ToArray();
            for (var step = 1; step < results.Length; step++)
            {
                var blasts = new (Vector2 Point, float Heading)[9];
                for (var source = 0; source < centers.Length; source++)
                {
                    for (var ray = 0; ray < 3; ray++)
                    {
                        var heading = Heading(fireDir8[source] + (ray - 1) * 2);
                        var movement = Polar(7 * step, heading);
                        // 初始施法者沿左转 90° 的地火前进，另外两路由独立实体接手。
                        var index = ray == 2 ? source : centers.Length + source * 2 + ray;
                        blasts[index] = (centers[source] + movement, (float)heading);
                    }
                }
                results[step] = blasts;
            }
            return results;
        }

        internal static (Vector2 Start, Vector2 Cross, Vector2? Exit) Find(Vector2 front, int[] fireDir8,
            bool ice, ExaflareStrategy strategy, (Vector2 Point, float Heading)[][] blasts)
        {
            var right = front.RotateDir(-1, 4);
            var centers = blasts[0].Select(blast => blast.Point).ToArray();
            var near = strategy == ExaflareStrategy.OneThenMelee || strategy == ExaflareStrategy.MeleeTwo;
            var preferOne = strategy == ExaflareStrategy.OneThenMelee || strategy == ExaflareStrategy.OneThenRanged;
            var priority = near ? new[] { 0, 1, 2 } : new[] { 2, 0, 1 };
            var safeStarts = Grid(front, right, Center, 15, 0.5f).Where(point =>
            {
                var radius = Distance(point, Center);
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

            var twoStep = priority.Take(near ? 2 : 1);
            foreach (var index in twoStep)
            {
                var point = centers[index];
                var exit = index == 2 ? Center - 12.72f * front : fireDir8[2] % 2 != 0 ? Center + 1.13f * front :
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
            var crossCandidates = twoStep.SelectMany(index => Grid(front, right, centers[index], 3, 0.5f))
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

        internal static SimTimeline Build(U6aPreset preset, int occurrence, ExaflareStrategy strategy)
        {
            var scene = preset.Scene;
            var front = scene.MainTankDirection;
            var heading = (float)front.Heading();
            var timeline = new SimTimeline();
            var ice = preset.Random.Next(2) == 0;
            var fireDir8 = Enumerable.Range(0, 3).Select(_ => preset.Random.Next(8)).ToArray();
            var volleys = Blasts(front, fireDir8);
            var route = Find(front, fireDir8, ice, strategy, volleys);
            var name = $"第 {occurrence} 轮百京核爆剑";
            timeline.At(0, () =>
            {
                scene.Thordan.BeginCast(Actions.百京核爆剑_读条, heading);
                for (var i = 0; i < 3; i++)
                {
                    var blast = volleys[0][i];
                    scene.CastAt(i, Actions.百京核爆剑_初始地火, blast.Point, blast.Heading);
                }
            }, name + "本体与三向地火读条");
            timeline.At(0.95, () => preset.MoveAll(SimPosition.Ellipse(route.Start, 0.18f), 6.68, 7.16),
                name + "准备钢铁或月环并等候地火");
            timeline.At(5.96, () => scene.Thordan.Execute(Actions.百京核爆剑_读条, heading: heading), name + "本体结算");
            timeline.At(0, 阿斯卡隆冰焰.Build(preset, 7.12, ice, heading, name));
            timeline.At(7.18, () => preset.MoveAll(SimPosition.Ellipse(route.Cross, 0.16f),
                8.65, route.Exit.HasValue ? 8.86 : 12.65, urgent: true),
                name + "穿过已结算的地火");
            if (route.Exit.HasValue)
            {
                var destination = route.Exit.Value;
                timeline.At(8.9, () => preset.MoveAll(SimPosition.Ellipse(destination, 0.16f),
                    10.52, 12.65, urgent: true),
                    name + "两步火转移至末次安全区");
            }

            for (var wave = 0; wave < volleys.Length; wave++)
            {
                var beat = wave;
                var hit = beat == 0 ? 6.90 : 6.94 + beat * 1.87;
                timeline.At(hit, () => scene.Run(FlareWave(beat)), name + $"第 {beat + 1} 次地火结算");
            }
            return timeline;

            IEnumerable<SimCheck> FlareWave(int beat)
            {
                var action = beat == 0 ? Actions.百京核爆剑_初始地火 : Actions.百京核爆剑_后续地火;
                var label = $"{name}／第 {beat + 1} 次地火";
                for (var i = 0; i < volleys[beat].Length; i++)
                {
                    var blast = volleys[beat][i];
                    // 只结算落点距场心 32 米以内的地火。
                    if (Vector2.DistanceSquared(Center, blast.Point) > 32 * 32)
                        continue;
                    // 3 号假人留在场中，负责钢铁或月环。
                    var helper = i < 3 ? i : i + 1;
                    yield return beat == 0
                        ? preset.Avoid(label, action, blast.Point, blast.Heading, scene.Helpers[helper])
                        : preset.AvoidGround(label, action, blast.Point, blast.Heading, scene.PlaceHelper(helper, blast.Point, blast.Heading));
                }
            }
        }
    }

    internal enum ExaflareStrategy
    {
        OneThenMelee,
        OneThenRanged,
        MeleeTwo,
        RangedTwo
    }
}
