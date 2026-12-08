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
    [PhaseSelectionOrder(7.2)]
    internal sealed class P72死亡轮回剑 : P7Preset
    {
        public override string Name => "P7-2 死亡轮回剑（三塔）";
        public override string Description => "练习钢铁或月环中进入三塔，保持站位分摊连击，之后接两次三剑一体。";
        public override Type SimLogicType => typeof(死亡轮回剑Logic);
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            PlayerOption(),
            TowerGroupsOption(),
            new ComboBoxOption<int>(nameof(死亡轮回剑Logic.TowerOccurrence), "死亡轮回剑轮次", 1,
                new Map<int>
                {
                    [1] = "第一轮（5 击）",
                    [2] = "第二轮（6 击）",
                    [3] = "第三轮（7 击）"
                }),
            BaitOrderOption()
        };

        internal static ComboBoxOption<AkhMornGroups> TowerGroupsOption()
            => new ComboBoxOption<AkhMornGroups>(nameof(死亡轮回剑Logic.TowerGroups), "三塔分摊",
                AkhMornGroups.FirstSharedThenSolo, new Map<AkhMornGroups>
                {
                    [AkhMornGroups.FirstSharedThenSolo] = "首轮 3/3/2，之后 6/1/1",
                    [AkhMornGroups.ThreeThreeTwo] = "每轮 3/3/2",
                    [AkhMornGroups.SixOneOne] = "每轮 6/1/1"
                }, "3/3/2 由双坦踩蓝塔。6/1/1 由双坦按轮次轮流单踩蓝塔。");
    }

    internal enum AkhMornGroups
    {
        FirstSharedThenSolo,
        ThreeThreeTwo,
        SixOneOne
    }

    internal sealed class 死亡轮回剑Logic : P7ExerciseLogic
    {
        [SimOption] public AkhMornGroups TowerGroups { get; set; }
        [SimOption] public int TowerOccurrence { get; set; } = 1;

        public 死亡轮回剑Logic(PluginHost host, SimPresetBase preset) : base(host, preset, 6)
        {
        }

        protected override SimTimeline BuildExercise()
        {
            const double start = 3;
            var timeline = new SimTimeline();
            timeline.At(start, () => Play(new TowerRound(this, start, TowerOccurrence, MainTankDirection, TowerGroups).Build()),
                $"第 {TowerOccurrence} 轮死亡轮回剑");
            var firstTrinity = 21.49 + (TowerOccurrence - 1) * 1.073;
            AddTrinity(timeline, 1 + (TowerOccurrence - 1) * 3, firstTrinity);
            Finish(timeline, firstTrinity + 5.81);
            return timeline;
        }
    }

    internal abstract partial class P7ExerciseLogic
    {
        protected static Vector2[] TowerCenters(Vector2 front) => new[]
        {
            Relative(front, -6.928203f, 4), Relative(front, 6.928203f, 4), Relative(front, 0, -8)
        };

        protected sealed class TowerRound
        {
            private readonly P7ExerciseLogic _fight;
            private readonly double _offset;
            private readonly int _occurrence;
            private readonly Vector2 _front;
            private readonly AkhMornGroups _groups;

            internal TowerRound(P7ExerciseLogic fight, double offset, int occurrence, Vector2 front, AkhMornGroups groups)
            {
                _fight = fight;
                _offset = offset;
                _occurrence = occurrence;
                _front = front;
                _groups = groups;
            }

            internal SimTimeline Build()
            {
                var timeline = new SimTimeline();
                var ice = _fight.Ice();
                var centers = TowerCenters(_front);
                var shared = _groups == AkhMornGroups.ThreeThreeTwo ||
                    _groups == AkhMornGroups.FirstSharedThenSolo && _occurrence == 1;
                var blueTank = _groups == AkhMornGroups.FirstSharedThenSolo
                    ? (_occurrence == 2 ? 1 : 0) : _occurrence % 2;
                var assignments = shared ? new[]
                {
                    new[] { 2, 4, 6 }, new[] { 3, 5, 7 }, new[] { 0, 1 }
                } : new[]
                {
                    new[] { 2, 3, 4, 5, 6, 7 }, new[] { 1 - blueTank }, new[] { blueTank }
                };
                var casts = new[] { ActionId.死亡轮回剑_左红塔, ActionId.死亡轮回剑_右红塔, ActionId.死亡轮回剑_蓝塔 };
                var name = $"第 {_occurrence} 轮死亡轮回剑";
                var count = 4 + _occurrence;
                timeline.At(0, () =>
                {
                    _fight.CastBoss(ActionId.死亡轮回剑_读条, 5.7f, _front);
                    for (var i = 0; i < centers.Length; i++)
                        _fight.CastAt(i, casts[i], centers[i], 0, 6.4f);
                }, name + "本体与三塔读条");
                timeline.At(0.94, () =>
                {
                    for (var i = 0; i < centers.Length; i++)
                    {
                        var direction = Vector2.Normalize(centers[i] - Center);
                        var safe = centers[i] + (ice ? -1.35f : 1.35f) * direction;
                        foreach (var slot in assignments[i])
                            _fight.Move(slot, safe, _offset + 6.47, _offset + 6.75 + count * 1.07, 0.45f);
                    }
                }, name + "分组进入安全半侧塔");
                timeline.At(5.99, () => _fight.BossEffect(ActionId.死亡轮回剑_读条, _front), name + "读条结算");
                if (!shared)
                {
                    timeline.At(6.2, () =>
                    {
                        if (blueTank != _fight._self)
                            _fight.EntityManager.UseInvulnerability(_fight.Party[blueTank]);
                    }, "假队员蓝塔坦使用无敌");
                }
                timeline.At(6.67, () => ResolveTowers(name, centers, assignments, casts), name + "三塔首次结算");
                _fight.InOut(timeline, 0.933, 6.79, ice, _front, name);
                for (var i = 1; i < count; i++)
                {
                    var pulse = i;
                    var hit = 6.67 + 2.18 + (i - 1) * 1.073;
                    timeline.At(hit - 0.80, () => _fight.BossEffect(pulse == count - 1 ? ActionId.死亡轮回剑_最后一击 : ActionId.死亡轮回剑_挥剑), name + "连续挥剑");
                    timeline.At(hit, () => ResolveTowers($"{name}／第 {pulse + 1} 击", centers, assignments,
                        new[] { ActionId.死亡轮回剑_红塔连击, ActionId.死亡轮回剑_红塔连击, ActionId.死亡轮回剑_蓝塔连击 },
                        alternate: pulse % 2 == 0), name + "连续分摊");
                }
                return timeline;
            }

            private void ResolveTowers(string name, Vector2[] centers, int[][] assignments, ActionId[] actions, bool alternate = false)
            {
                // 另一组的蓝塔由刚刚演出钢铁或月环的实体负责。
                var helpers = alternate ? new[] { 5, 4, 3 } : new[] { 0, 1, 2 };
                _fight.Resolve(centers.Select((point, index) =>
                {
                    var expected = assignments[index];
                    var label = name + (index == 0 ? "／左红塔" : index == 1 ? "／右红塔" : "／蓝塔");
                    return new AreaMechanic(label, ActionArea.FromAction(actions[index]), point)
                    {
                        RequiredPlayers = expected.Length,
                        Check = participants => AreaMechanic.CheckPartyAssignment(participants, expected),
                        Visual = result => _fight.PointEffect(helpers[index], result.Participants.Count == 0 ? ActionId.死亡轮回剑_漏塔 : actions[index],
                            point, result.Participants.Count == 0 ? _fight.Party : result.HitActors),
                        Failed = result => _fight.Report(result.DescribeFailure(label, expected), result)
                    };
                }));
            }
        }
    }
}
