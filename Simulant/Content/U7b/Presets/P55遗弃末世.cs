using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(5.5)]
    internal sealed class P55遗弃末世 : P5Preset
    {
        public override string Name => "P5-5 遗弃末世（软狂暴）";
        public override Type SimLogicType => typeof(P5遗弃末世Logic);
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            PlayerOption()
        };
    }

    internal sealed class P5遗弃末世Logic : P5ExerciseLogic
    {
        protected override Vector2 InitialPartyPosition(int slot) => Center + new Vector2(0, -12);

        public P5遗弃末世Logic(PluginHost host, SimPresetBase preset) : base(host, preset, 4)
        {
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new ForsakenRound(this, 0, completePhase: false).Build();
            Finish(timeline, 43);
            return timeline;
        }
    }

    internal abstract partial class P5ExerciseLogic
    {
        protected sealed class ForsakenRound
        {
            private readonly P5ExerciseLogic _fight;
            private readonly double _offset;
            private readonly bool _completePhase;

            internal ForsakenRound(P5ExerciseLogic fight, double offset, bool completePhase)
            {
                _fight = fight;
                _offset = offset;
                _completePhase = completePhase;
            }

            internal SimTimeline Build()
            {
                var timeline = new SimTimeline();
                // 11 月 19 日回放与 11 月 17 日 ACT 日志中的地面组合。两处紫圈在结算后变为持续危险区。
                var ground = _fight.Random.Next(2) == 0 ? new[]
                {
                    (First: new Vector2(0, 0), Second: new Vector2(-13.5f, -13.5f), FirstSlot: 0x14u, SecondSlot: 0x1Bu, Orange: new Vector2(-7, 6.75f), Safe: new Vector2(12, -12)),
                    (First: new Vector2(13.5f, -13.5f), Second: new Vector2(-13.5f, 13.5f), FirstSlot: 0x1Au, SecondSlot: 0x1Cu, Orange: new Vector2(-6.75f, -6.75f), Safe: new Vector2(12, 12)),
                    (First: new Vector2(13.5f, 13.5f), Second: new Vector2(0, -13.5f), FirstSlot: 0x19u, SecondSlot: 0x16u, Orange: new Vector2(7, -6.75f), Safe: new Vector2(-7, 11.5f)),
                    (First: new Vector2(13.5f, 0), Second: new Vector2(-13.5f, 0), FirstSlot: 0x15u, SecondSlot: 0x17u, Orange: new Vector2(6.75f, 6.75f), Safe: new Vector2(0, 15))
                } : new[]
                {
                    (First: new Vector2(0, 0), Second: new Vector2(-13.5f, 13.5f), FirstSlot: 0x14u, SecondSlot: 0x1Cu, Orange: new Vector2(-7, 6.75f), Safe: new Vector2(8, -12)),
                    (First: new Vector2(13.5f, -13.5f), Second: new Vector2(-13.5f, -13.5f), FirstSlot: 0x1Au, SecondSlot: 0x1Bu, Orange: new Vector2(-6.75f, -6.75f), Safe: new Vector2(12, -3)),
                    (First: new Vector2(13.5f, 0), Second: new Vector2(13.5f, 13.5f), FirstSlot: 0x15u, SecondSlot: 0x19u, Orange: new Vector2(7, -6.75f), Safe: new Vector2(6, -15.5f)),
                    (First: new Vector2(-13.5f, 0), Second: new Vector2(0, 13.5f), FirstSlot: 0x17u, SecondSlot: 0x18u, Orange: new Vector2(6.75f, 6.75f), Safe: new Vector2(0, -15))
                };
                var stackTargets = AllSlots.OrderBy(_ => _fight.Random.Next()).Take(4).ToArray();
                var holes = new List<Vector2>();
                var holeArea = ActionArea.FromAction(ActionId.遗弃末地);
                var orangeArea = ActionArea.FromAction(ActionId.遗弃末世_橙圈);
                // 紫色读条预兆半径是 8 米。读条结束后，持续的黑洞根据场地陷落边缘判定。
                var persistentHole = ActionArea.Circle(5);
                const double holeCheckStart = 15.75;
                const double holeCheckInterval = 0.15;
                var holeChecks = _completePhase ? 317 : 180;
                // 后续轮次会替换移动意图，持续黑洞判定期间保持在已验证的集合区。
                var holdUntil = _offset + holeCheckStart + holeChecks * holeCheckInterval;

                timeline.At(0, () =>
                {
                    _fight.CastBoss(ActionId.遗弃末世_读条, 9.7f);
                    _fight.Helper(3, Center, _fight.Boss.Heading);
                    _fight.MoveParty(Center + new Vector2(0, -12), _offset + 9.55, _offset + 10.05);
                }, "遗弃末世读条与集合");
                timeline.At(9.99, () => _fight.BossEffect(ActionId.遗弃末世_读条, _fight.Party), "遗弃末世首次全屏");
                for (var i = 0; i < ground.Length; i++)
                {
                    var round = i;
                    var pattern = ground[i];
                    var first = Center + pattern.First;
                    var second = Center + pattern.Second;
                    var orange = Center + pattern.Orange;
                    var safe = Center + pattern.Safe;
                    var target = stackTargets[i];
                    var appear = 10.04 + i * 8.16;
                    var hit = appear + 5;
                    timeline.At(appear - 0.06, () =>
                    {
                        _fight.Party[target].ActorControl(ActorControlCategory.TargetIcon, 0xA1, _fight.Party[target].Id);
                        _fight.MoveParty(safe, _offset + hit - 0.2, holdUntil, 0.35f, urgent: true);
                    }, $"遗弃末世第 {round + 1} 轮分摊点名");
                    timeline.At(appear, () =>
                    {
                        _fight.CastAt(0, ActionId.遗弃末地, first, 0, 4.7f);
                        _fight.CastAt(1, ActionId.遗弃末地, second, 0, 4.7f);
                        _fight.CastAt(2, ActionId.遗弃末世_橙圈, orange, 0, 4.7f);
                    }, $"遗弃末世第 {round + 1} 轮地面预兆");
                    timeline.At(appear + 1.92, () => _fight.PlayMapEffect((uint)(0x1D + round), 0x20, 0x10), "瓦砾之塔变色");
                    timeline.At(hit + 0.01, () =>
                    {
                        _fight.Resolve(new[]
                        {
                            _fight.Ground($"遗弃末世第 {round + 1} 轮／遗弃末地（紫圈）", ActionId.遗弃末地, 0, first, area: holeArea),
                            _fight.Ground($"遗弃末世第 {round + 1} 轮／遗弃末地（紫圈）", ActionId.遗弃末地, 1, second, area: holeArea),
                            _fight.Ground($"遗弃末世第 {round + 1} 轮／橙圈", ActionId.遗弃末世_橙圈, 2, orange, area: orangeArea),
                            _fight.Targeted(PartySnapshot.Capture(_fight.Party), $"遗弃末世第 {round + 1} 轮／遗弃末狱（分摊）", ActionId.遗弃末狱, 3, target, AllSlots)
                        });
                    }, $"遗弃末世第 {round + 1} 轮地面与分摊结算");
                    timeline.At(hit + 0.60, () =>
                    {
                        _fight.PlayMapEffect(pattern.FirstSlot, 0x20, 0x10);
                        _fight.PlayMapEffect(pattern.SecondSlot, 0x20, 0x10);
                        holes.Add(first);
                        holes.Add(second);
                    }, "紫圈变为黑洞");
                    if (round < 3)
                        timeline.At(hit + 3.1, () => _fight.BossEffect(ActionId.遗弃末世_追加全屏, _fight.Party), "遗弃末世追加全屏");
                }
                timeline.Repeat(holeCheckStart, holeCheckInterval, holeChecks, _ =>
                {
                    var snapshot = PartySnapshot.Capture(_fight.Party);
                    var fallen = snapshot.Members.Where(member => holes.Any(hole =>
                        (hole == Center ? holeArea : persistentHole).Contains(member.Position, hole, 0))).Select(member => member.Slot).ToArray();
                    if (fallen.Length == 0)
                        return;
                    _fight.Report(MechanicError.Rule("遗弃末世／黑洞", fallen, "角色进入已形成的黑洞。").WithAttribution(fallen));
                    throw new SimMechanicFailedException("遗弃末世／黑洞", null, true);
                }, "检查持续黑洞");
                if (_completePhase)
                {
                    timeline.At(45.47, () =>
                    {
                        for (uint slot = 0x1D; slot <= 0x20; slot++)
                            _fight.PlayMapEffect(slot, 8, 4);
                        _fight.PlayMapEffect(0x21, 0x10, 8);
                    }, "软狂暴瓦砾之塔切换至最终演出");
                }
                return timeline;
            }
        }
    }
}
