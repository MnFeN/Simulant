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
    [PhaseSelectionOrder(7.3)]
    internal sealed class P73十亿核爆剑 : U6aPreset
    {
        public override string Name => "P7-3 十亿核爆剑（核爆）";
        public override string Description => "练习钢铁或月环与三轮距离衰减，之后接两次三剑一体。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            BaitOrderOption()
        };

        public P73十亿核爆剑() : base(4)
        {
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            timeline.At(3, () => Play(Build(this, 1)), "第 1 轮十亿核爆剑");
            timeline.At(30.19 - 三剑一体.Lead, 三剑一体.Build(this, BaitOrder, 2));
            return Finish(timeline, 36);
        }

        internal static SimTimeline Build(U6aPreset preset, int occurrence)
        {
            var scene = preset.Scene;
            var front = scene.MainTankDirection;
            var heading = (float)front.Heading();
            var timeline = new SimTimeline();
            var ice = preset.Random.Next(2) == 0;
            var turn = preset.Random.Next(2) == 0 ? -1 : 1;
            var directions = P7SwordDirections(front);
            var first = preset.Random.Next(directions.Length);
            var name = $"第 {occurrence} 轮十亿核爆剑";
            var actions = new[] { Actions.十亿核爆剑_第一击, Actions.十亿核爆剑_第二击, Actions.十亿核爆剑_第三击 };
            timeline.At(0, () => scene.Thordan.BeginCast(Actions.十亿核爆剑_读条, heading), name + "本体读条");
            timeline.At(7.96, () => scene.Thordan.Execute(Actions.十亿核爆剑_读条, heading: heading), name + "读条结算");
            timeline.At(0, 阿斯卡隆冰焰.Build(preset, 9.12, ice, heading, name));
            for (var i = 0; i < 3; i++)
            {
                var round = i;
                var helper = Mod(first + round * turn, directions.Length);
                var direction = directions[helper];
                var impact = Center + direction * 14;
                var cast = actions[round];
                var hit = 8.99 + round * 4;
                var moveStart = round == 0 ? 0.95 : hit - (round == 1 ? 3.7 : 3.85);
                var safeRadius = round == 0 && ice ? 7.65f : 11;
                var safe = SimPosition.Ellipse(Center - direction * safeRadius, round == 0 && ice ? 0.15f : 0.35f);
                timeline.At(0, () => scene.CastAt(helper, cast, impact, 0), name + $"第 {round + 1} 颗核爆读条");
                timeline.At(moveStart, () => preset.MoveAll(safe, hit - 0.15, hit + 0.22, urgent: round != 0),
                    name + $"远离第 {round + 1} 颗核爆");
                timeline.At(hit, ResolveFlare, name + $"第 {round + 1} 颗核爆结算");

                void ResolveFlare()
                {
                    var result = scene.Helpers[helper].ExecuteFrom(cast, impact, 0);
                    // 核爆伤害在距落点 21 米处衰减至最低值。
                    var danger = ActionArea.Circle(21);
                    var tooClose = result.Hits.Where(member => danger.Contains(member.Position, impact, 0))
                        .Select(member => member.Slot).ToArray();
                    if (tooClose.Length > 0)
                        preset.Fail(MechanicError.Rule(name + $"／第 {round + 1} 颗核爆", tooClose, "距离爆点不足 21 米。")
                            .WithAttribution(tooClose));
                }
            }
            return timeline;
        }
    }
}
