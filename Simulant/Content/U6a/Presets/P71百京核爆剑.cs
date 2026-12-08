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
    internal sealed class P71百京核爆剑 : P7Preset
    {
        public override string Name => "P7-1 百京核爆剑（地火）";
        public override string Description => "练习三向地火、钢铁月环、两次接刀。";
        public override Type SimLogicType => typeof(百京核爆剑Logic);
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            PlayerOption(),
            FireStrategyOption(),
            BaitOrderOption()
        };

        internal static ComboBoxOption<ExaflareStrategy> FireStrategyOption()
            => new ComboBoxOption<ExaflareStrategy>(nameof(百京核爆剑Logic.FireStrategy), "地火解法",
                ExaflareStrategy.OneThenMelee, new Map<ExaflareStrategy>
                {
                    [ExaflareStrategy.OneThenMelee] = "优先一步，备选近战两步",
                    [ExaflareStrategy.OneThenRanged] = "优先一步，备选远程两步",
                    [ExaflareStrategy.MeleeTwo] = "近战两步火",
                    [ExaflareStrategy.RangedTwo] = "远程两步火"
                });
    }

    internal sealed class 百京核爆剑Logic : P7ExerciseLogic
    {
        [SimOption] public ExaflareStrategy FireStrategy { get; set; }

        public 百京核爆剑Logic(PluginHost host, SimPresetBase preset) : base(host, preset, 10)
        {
        }

        protected override SimTimeline BuildExercise()
        {
            const double start = 3;
            var timeline = new SimTimeline();
            timeline.At(start, () => Play(new ExaflareRound(this, start, 1, MainTankDirection, FireStrategy).Build()), "第 1 轮百京核爆剑");
            AddTrinity(timeline, 0, 18.17, 15.75);
            Finish(timeline, 24);
            return timeline;
        }
    }

    internal abstract partial class P7ExerciseLogic
    {
        protected sealed class ExaflareRound
        {
            private readonly P7ExerciseLogic _fight;
            private readonly double _offset;
            private readonly int _occurrence;
            private readonly Vector2 _front;
            private readonly ExaflareStrategy _strategy;

            internal ExaflareRound(P7ExerciseLogic fight, double offset, int occurrence, Vector2 front, ExaflareStrategy strategy)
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
                var ice = _fight.Ice();
                var directions = Enumerable.Range(0, 3).Select(_ => _fight.Random.Next(8)).ToArray();
                var volleys = P71百京核爆剑Plan.Blasts(_front, directions);
                var route = P71百京核爆剑Plan.Find(_front, directions, ice, _strategy, volleys);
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
                _fight.InOut(timeline, 0.933, 7.12, ice, _front, name);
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
}
