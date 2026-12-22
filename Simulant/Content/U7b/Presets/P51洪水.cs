using Simulant.Content.U7b.ActionDefs;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(5.1)]
    internal sealed class P51洪水 : U7bPreset
    {
        public override string Name => "P5-1 洪水（四连水波）";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option()
        };

        public P51洪水() : base(7)
        {
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = Build(this);
            timeline.At(11, Complete, "洪水结束");
            return timeline;
        }

        internal static SimTimeline Build(U7bPreset preset)
        {
            var scene = preset.Scene;
            var timeline = new SimTimeline();
            const float diagonal = 0.70710678f;
            var rotation = preset.Random.Next(4);
            var handedness = preset.Random.Next(2) == 0 ? 1 : -1;
            var normalA = (new Vector2(diagonal, -diagonal) * handedness).RotateDir(-rotation, 4);
            var normalB = (new Vector2(diagonal, diagonal) * handedness).RotateDir(-rotation, 4);
            if (handedness < 0)
                (normalA, normalB) = (normalB, normalA);

            var stacks = AllSlots.OrderBy(_ => preset.Random.Next()).Take(4).ToArray();
            var first = Center - 5 * (normalA + normalB);
            var middle = first + 10 * normalA;
            var last = middle + 10 * normalB;
            timeline.At(0, () =>
            {
                scene.Kefka.BeginCast(Actions.洪水_读条);
                scene.PlayKefkaVoice(19494, 8206499);
                preset.MoveParty(first, 5.75, 9.25, 0.35f);
            }, "洪水读条与四连水波起跑");
            timeline.At(4.98, () => scene.Kefka.Execute(Actions.洪水_读条), "洪水本体结算");

            for (var wave = 0; wave < 4; wave++)
            {
                var normal = wave % 2 == 0 ? normalA : normalB;
                if (wave >= 2)
                    normal = -normal;
                var forward = normal.RotateDir(-1, 4);
                if (forward.Y < 0)
                    forward = -forward;
                var heading = (float)forward.Heading();
                var positions = new[] { Center + 5 * normal, Center - 15 * normal };
                // 施法者在中段，读条落点和判定矩形从后缘起算。
                var startOffset = forward * 20;

                var name = $"第 {wave + 1} 组水波";
                var stack = $"第 {wave + 1} 次混沌洪水";
                var target = stacks[wave];
                var omen = 0.1 + wave * 1.01;
                var hit = 6.10 + wave * 1.02;
                // 第四组预兆复用第一组的两名施法者。
                var helper = wave % 3 * 2;
                timeline.At(omen, () =>
                {
                    for (var i = 0; i < positions.Length; i++)
                        scene.CastAt(helper + i, Actions.洪水_水波预兆, positions[i], heading, omenPosition: positions[i] - startOffset);
                }, name + "预兆");
                timeline.At(omen + 1.47, () =>
                {
                    for (var i = 0; i < positions.Length; i++)
                        scene.Helpers[helper + i].Execute(Actions.洪水_水波预兆, heading: heading);
                }, name + "显示");
                timeline.At(hit - 0.09, ResolveStack, stack + "分摊");
                timeline.At(hit, () => scene.Run(new[] { Wave(0, "内侧"), Wave(1, "外侧") }), name + "结算");

                void ResolveStack()
                {
                    var caster = scene.PlaceHelper(6, Center, scene.Kefka.Heading);
                    scene.Run(preset.Targeted(stack, Actions.混沌洪水_分摊, target, AllSlots, caster: caster));
                }

                AreaCheck Wave(int index, string side)
                {
                    var position = positions[index];
                    var label = $"{name}（{side}）";
                    var caster = scene.PlaceHelper(helper + index, position, heading);
                    return preset.AvoidArea(label, Actions.洪水_水波, position - startOffset, heading, MechanicFailureSeverity.Warning)
                        .From(caster, heading: heading);
                }
            }

            timeline.At(6.23, () => preset.MoveParty(middle, 7.91, 9.25, 0.32f, urgent: true), "穿过第一组水波");
            timeline.At(7.25, () => preset.MoveParty(last, 8.96, 9.35, 0.32f, urgent: true), "穿过第二组水波");
            return timeline;
        }
    }
}
