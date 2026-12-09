using Simulant.Content.U6a.Abilities;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U6a.Presets
{
    [PhaseSelectionOrder(7.1)]
    internal sealed class P71百京核爆剑 : U6aPreset
    {
        public override string Name => "P7-1 百京核爆剑（地火）";
        public override string Description => "练习三向地火、钢铁月环、两次接刀。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            PlayerOption(),
            FireStrategyOption(),
            BaitOrderOption()
        };

        internal static ComboBoxOption<ExaflareStrategy> FireStrategyOption()
            => new ComboBoxOption<ExaflareStrategy>(nameof(FireStrategy), "地火解法",
                ExaflareStrategy.OneThenMelee, new Map<ExaflareStrategy>
                {
                    [ExaflareStrategy.OneThenMelee] = "优先一步，备选近战两步",
                    [ExaflareStrategy.OneThenRanged] = "优先一步，备选远程两步",
                    [ExaflareStrategy.MeleeTwo] = "近战两步火",
                    [ExaflareStrategy.RangedTwo] = "远程两步火"
                });

        [SimOption] public ExaflareStrategy FireStrategy { get; set; }

        public P71百京核爆剑() : base(10)
        {
        }

        protected override SimTimeline BuildExercise()
        {
            const double start = 3;
            var timeline = new SimTimeline();
            timeline.At(start, () => Play(new Round(this, start, 1, MainTankDirection, FireStrategy).Build()), "第 1 轮百京核爆剑");
            Trinity.Add(timeline, 0, 18.17, 15.75);
            Finish(timeline, 24);
            return timeline;
        }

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

        internal sealed class Round
        {
            private readonly U6aPreset _fight;
            private readonly double _offset;
            private readonly int _occurrence;
            private readonly Vector2 _front;
            private readonly ExaflareStrategy _strategy;

            internal Round(U6aPreset fight, double offset, int occurrence, Vector2 front, ExaflareStrategy strategy)
            {
                _fight = fight;
                _offset = offset;
                _occurrence = occurrence;
                _front = front;
                _strategy = strategy;
            }

            internal SimTimeline Build()
            {
                var timeline = new SimTimeline();
                var ice = _fight.Random.Next(2) == 0;
                var directions = Enumerable.Range(0, 3).Select(_ => _fight.Random.Next(8)).ToArray();
                var volleys = Blasts(_front, directions);
                var route = Find(_front, directions, ice, _strategy, volleys);
                var name = $"第 {_occurrence} 轮百京核爆剑";
                timeline.At(0, () =>
                {
                    _fight.CastBoss(ActionId.百京核爆剑_读条, 5.7f, _front);
                    for (var i = 0; i < 3; i++)
                    {
                        var blast = volleys[0][i];
                        _fight.CastAt(i, ActionId.百京核爆剑_初始地火, blast.Point, blast.Heading, 6.6f);
                    }
                }, name + "本体与三向地火读条");
                timeline.At(0.95, () =>
                {
                    foreach (var slot in Slots)
                        _fight.Move(slot, route.Start, _offset + 6.68, _offset + 7.16, 0.18f);
                }, name + "准备钢铁或月环并等候地火");
                timeline.At(5.96, () => _fight.BossEffect(ActionId.百京核爆剑_读条, _front), name + "本体结算");
                阿斯卡隆冰焰.Add(timeline, _fight, 0.933, 7.12, ice, _front, name);
                timeline.At(7.18, () =>
                {
                    foreach (var slot in Slots)
                        _fight.Move(slot, route.Cross, _offset + 8.65, _offset + (route.Exit.HasValue ? 8.86 : 12.65), 0.16f, urgent: true);
                }, name + "穿过已结算的地火");
                if (route.Exit.HasValue)
                {
                    var destination = route.Exit.Value;
                    timeline.At(8.9, () =>
                    {
                        foreach (var slot in Slots)
                            _fight.Move(slot, destination, _offset + 10.52, _offset + 12.65, 0.16f, urgent: true);
                    }, name + "两步火转移至末次安全区");
                }

                for (var wave = 0; wave < volleys.Length; wave++)
                {
                    var beat = wave;
                    timeline.At(beat == 0 ? 6.90 : 6.94 + beat * 1.87, () =>
                    {
                        var action = beat == 0 ? ActionId.百京核爆剑_初始地火 : ActionId.百京核爆剑_后续地火;
                        var area = ActionArea.FromAction(action);
                        var mechanics = new List<SimMechanic>();
                        for (var i = 0; i < volleys[beat].Length; i++)
                        {
                            var blast = volleys[beat][i];
                            // 回放最远结算点离场心 31.77 米，最近的省略落点离场心 32.74 米。
                            if (Vector2.DistanceSquared(Center, blast.Point) > 32 * 32)
                                continue;
                            var helper = i < 3 ? i : i + 1;
                            mechanics.Add(_fight.Avoid($"{name}／第 {beat + 1} 次地火", area, blast.Point, result =>
                            {
                                if (beat == 0)
                                    _fight.PointEffect(helper, action, blast.Point, result.HitActors, blast.Heading);
                                else
                                {
                                    var caster = _fight.Helper(helper, blast.Point, blast.Heading);
                                    caster.ExecuteActionEffectAt(action, new Vector3(blast.Point, 0), blast.Heading,
                                        hitTargets: result.HitActors, packetTargetCapacity: 8);
                                }
                            }));
                        }
                        if (mechanics.Count != 0)
                            _fight.Resolve(mechanics);
                    }, name + $"第 {beat + 1} 次地火结算");
                }
                return timeline;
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
