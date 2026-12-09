using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(5.4)]
    internal sealed class P54混沌末世 : U7bPreset
    {
        public override string Name => "P5-4 混沌末世（地火）";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            PlayerOption(),
            AuxiliaryLinesOption(),
            ExaflareOrderOption(nameof(LeftExaFlareOrder), "左上"),
            ExaflareOrderOption(nameof(RightExaFlareOrder), "右上"),
            new CheckBoxOption(nameof(UseSpreadDummies), "生成模拟小队", true)
        };

        internal static CheckBoxOption AuxiliaryLinesOption()
            => new CheckBoxOption(nameof(EnableAuxiliaryLines), "开启斜向辅助线", true);

        internal static ComboBoxOption<ExaFlareOrder> ExaflareOrderOption(string property, string direction)
            => new ComboBoxOption<ExaFlareOrder>(property, direction + "三轮地火出现顺序（面向源头）",
                ExaFlareOrder.Random, new Map<ExaFlareOrder>
                {
                    [ExaFlareOrder.Random] = "随机",
                    [ExaFlareOrder.Line14_25_36] = "1/4列 - 2/5列 - 3/6列",
                    [ExaFlareOrder.Line14_36_25] = "1/4列 - 3/6列 - 2/5列",
                    [ExaFlareOrder.Line25_14_36] = "2/5列 - 1/4列 - 3/6列",
                    [ExaFlareOrder.Line25_36_14] = "2/5列 - 3/6列 - 1/4列",
                    [ExaFlareOrder.Line36_14_25] = "3/6列 - 1/4列 - 2/5列",
                    [ExaFlareOrder.Line36_25_14] = "3/6列 - 2/5列 - 1/4列"
                });

        private static readonly (ExaFlareOrder Order, (int First, int Second)[] Rounds)[] Patterns =
        {
            (ExaFlareOrder.Line14_25_36, new[] { (1, 4), (2, 5), (3, 6) }),
            (ExaFlareOrder.Line14_36_25, new[] { (1, 4), (3, 6), (2, 5) }),
            (ExaFlareOrder.Line25_14_36, new[] { (2, 5), (1, 4), (3, 6) }),
            (ExaFlareOrder.Line25_36_14, new[] { (2, 5), (3, 6), (1, 4) }),
            (ExaFlareOrder.Line36_14_25, new[] { (3, 6), (1, 4), (2, 5) }),
            (ExaFlareOrder.Line36_25_14, new[] { (3, 6), (2, 5), (1, 4) }),
        };

        internal static (int First, int Second)[] RoundsFor(ExaFlareOrder order)
            => Patterns.FirstOrDefault(pattern => pattern.Order == order).Rounds
                ?? throw new ArgumentException("地火列顺序无效：" + order);

        [SimOption] public ExaFlareOrder LeftExaFlareOrder { get; set; }
        [SimOption] public ExaFlareOrder RightExaFlareOrder { get; set; }
        [SimOption] public bool EnableAuxiliaryLines { get; set; }
        [SimOption] public bool UseSpreadDummies { get; set; } = true;

        internal override bool Solo => !UseSpreadDummies;

        public P54混沌末世() : base(12)
        {
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new Round(this, 0, LeftExaFlareOrder, RightExaFlareOrder, EnableAuxiliaryLines).Build();
            Finish(timeline, 24);
            return timeline;
        }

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

        private static void CreateAuxiliaryLines(U7bPreset fight)
        {
            var scale = new Vector3(0.03f, 35 * (float)Math.Sqrt(2), 0.05f);
            var color = new Vector4(1, 1, 1, 0.5f);
            for (var line = 1; line <= 6; line++)
            {
                VfxManager.ShowOmen("m131om_setu0f", new Vector3(LineStart(line, true), 0),
                    (float)(Math.PI / 4), scale, 22, fight, color);
                VfxManager.ShowOmen("m131om_setu0f", new Vector3(LineStart(line, false), 0),
                    (float)(-Math.PI / 4), scale, 22, fight, color);
            }
        }

        internal sealed class Round
        {
            private static readonly Vector2[] PartyOffsets =
            {
                Vector2.Zero, Vector2.Zero, new Vector2(-10, 0), new Vector2(10, 0),
                Vector2.Zero, Vector2.Zero, new Vector2(0, -10), new Vector2(0, 10)
            };

            private readonly U7bPreset _fight;
            private readonly double _offset;
            private readonly ExaFlareOrder _leftOrder;
            private readonly ExaFlareOrder _rightOrder;
            private readonly bool _enableAuxiliaryLines;

            internal Round(U7bPreset fight, double offset,
                ExaFlareOrder leftOrder, ExaFlareOrder rightOrder, bool enableAuxiliaryLines)
            {
                _fight = fight;
                _offset = offset;
                _leftOrder = leftOrder;
                _rightOrder = rightOrder;
                _enableAuxiliaryLines = enableAuxiliaryLines;
            }

            internal SimTimeline Build()
            {
                var timeline = new SimTimeline();
                var blasts = new List<ExaflareBlast>();
                var left = P54混沌末世.RoundsFor(_leftOrder);
                var right = P54混沌末世.RoundsFor(_rightOrder);
                timeline.At(0, () =>
                {
                    _fight.CastBoss(ActionId.混沌末世_读条, 3.7f);
                    if (_enableAuxiliaryLines)
                        CreateAuxiliaryLines(_fight);
                }, "混沌末世读条与地火辅助线");
                timeline.At(3.97, () => _fight.BossEffect(ActionId.混沌末世_读条), "混沌末世本体结算");

                for (var i = 0; i < 6; i++)
                {
                    var wave = i;
                    var isLeft = wave % 2 == 0;
                    var pair = (isLeft ? left : right)[wave / 2];
                    var heading = (float)(isLeft ? Math.PI / 4 : -Math.PI / 4);
                    var offset = new Vector2(isLeft ? 5 : -5, 5);
                    var lineA = LineStart(pair.First, isLeft);
                    var lineB = LineStart(pair.Second, isLeft);
                    var at = WaveInterval * wave;
                    var helper = wave * 2;
                    timeline.At(at, () =>
                    {
                        _fight.CastAt(helper, ActionId.混沌末世_地火预兆, lineA, heading, 3.7f);
                        _fight.CastAt(helper + 1, ActionId.混沌末世_地火预兆, lineB, heading, 3.7f);
                    }, $"第 {wave + 1} 组地火预兆");
                    for (var j = 0; j < 7; j++)
                    {
                        var step = j;
                        var time = BlastAt(wave, step);
                        var originA = lineA + step * offset;
                        var originB = lineB + step * offset;
                        var action = step == 0 ? ActionId.混沌末世_地火预兆 : ActionId.混沌末世_地火;
                        var effectHeading = step == 0 ? heading : 0;
                        // 最后一组地火的后四跳留在原地，八个施法者接混沌涡旋。
                        var source = wave == 5 && step >= 3 ? (step - 3) * 2 : helper;
                        blasts.Add(new ExaflareBlast(time, originA));
                        blasts.Add(new ExaflareBlast(time, originB));
                        timeline.At(time, () => _fight.Resolve(new[]
                        {
                            _fight.Ground($"地火第 {wave + 1} 组第 {step + 1} 次（{pair.First} 列）", action, source, originA, effectHeading),
                            _fight.Ground($"地火第 {wave + 1} 组第 {step + 1} 次（{pair.Second} 列）", action, source + 1, originB, effectHeading)
                        }), $"第 {wave + 1} 组第 {step + 1} 次地火结算");
                    }
                }

                if (!_fight.Solo)
                {
                    foreach (var slot in AllSlots.Where(i => i != _fight.LocalSlot))
                    {
                        var member = slot;
                        var preferred = Center + PartyOffsets[member];
                        var spread = ExaflareSpread(member);
                        var route = Find(blasts, preferred, spread, _fight.Random);
                        var first = route[0];
                        timeline.At(0, () => _fight.Move(member, first.Position, _offset + 3.66, _offset + first.Arrival, 0.14f),
                            "假队员进入各职能地火安全区");
                        for (var i = 1; i < route.Count; i++)
                        {
                            var leg = route[i];
                            var until = i + 1 < route.Count ? route[i + 1].Start : 21.97;
                            timeline.At(leg.Start, () => _fight.Move(member, leg.Position, _offset + leg.Arrival, _offset + until,
                                0.14f, urgent: leg.Arrival - leg.Start < 2.2), "假队员转移到下一处安全区");
                        }
                    }
                }

                timeline.At(16.16, () =>
                {
                    _fight.CastBoss(ActionId.混沌涡旋_读条, 4.7f);
                    _fight.Arena.PlayKefkaVoice(19495, 8206500);
                }, "混沌涡旋读条");
                timeline.At(21.12, () => _fight.BossEffect(ActionId.混沌涡旋_读条), "混沌涡旋起手");
                timeline.At(22.02, () =>
                {
                    var snapshot = PartySnapshot.Capture(_fight.Arena.Party);
                    _fight.Resolve(_fight.Slots.Select(slot => _fight.Targeted(snapshot, "混沌涡旋／八方分散", ActionId.混沌涡旋_分散, slot, slot, new[] { slot })));
                    VfxManager.Remove(_fight);
                }, "混沌涡旋结算");
                return timeline;
            }

            private static Vector2 ExaflareSpread(int slot)
            {
                switch (slot)
                {
                    case 0:
                        return Center + new Vector2(0, -4.4f);
                    case 1:
                        return Center + new Vector2(0, 4.4f);
                    case 4:
                        return Center + new Vector2(-4.4f, 0);
                    case 5:
                        return Center + new Vector2(4.4f, 0);
                    default:
                        return Center + PartyOffsets[slot] * 1.35f;
                }
            }
        }
    }

    internal enum ExaFlareOrder
    {
        [RandomEnum(Line14_25_36, Line14_36_25, Line25_14_36, Line25_36_14, Line36_14_25, Line36_25_14)]
        Random,
        Line14_25_36,
        Line14_36_25,
        Line25_14_36,
        Line25_36_14,
        Line36_14_25,
        Line36_25_14
    }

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
}
