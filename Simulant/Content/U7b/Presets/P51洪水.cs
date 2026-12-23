using Simulant.Content.U7b.ActionDefs;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(5.1)]
    internal sealed class P51洪水 : U7bPreset
    {
        public override string Name => "P5-1 洪水（四连水波）";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 23);
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option()
        };

        // 两组水波起读期间还会显示上一组的两条预兆。
        protected override int HelperCount => 6;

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
            // 随机选中间的正点和旋向。例如中点为北、顺时针时，依次走西、北、东。
            var middleDir4 = -preset.Random.Next(4);
            var turn = preset.Random.Next(2) == 0 ? -1 : 1;
            var first = Step(middleDir4 - turn);
            var middle = Step(middleDir4);
            var last = Step(middleDir4 + turn);
            timeline.At(0, () =>
            {
                scene.Kefka.BeginCast(Actions.洪水_读条);
                scene.Kefka.NpcYell(19494);
                scene.Kefka.PlayVoice(8206499);
                preset.MoveAll(first, 5.75, 9.25);
            }, "洪水读条与四连水波起跑");
            timeline.At(4.98, () => scene.Kefka.Execute(Actions.洪水_读条), "洪水本体结算");

            for (var wave = 0; wave < 4; wave++)
            {
                // 内侧水波从中间正点沿走位旋向偏 45° 开始，每组再转 90°。外侧在对面。
                var innerDir8 = middleDir4 * 2 + turn * (1 + wave * 2);
                var normal = PolarDir8(1, innerDir8);
                // 水波垂直于两条矩形的中心连线，统一从北侧边缘朝南侧释放。
                var forward = normal.RotateDir(-1, 4);
                if (forward.Y < 0)
                    forward = -forward;
                var heading = (float)forward.Heading();
                var inner = Center + 5 * normal;
                var outer = Center - 15 * normal;
                // 施法者在中段，读条落点和判定矩形从后缘起算。
                var startOffset = forward * 20;

                var name = $"第 {wave + 1} 组水波";
                var stack = $"第 {wave + 1} 次混沌洪水";
                // 每次从治疗和输出中独立点名，可以连续点到同一人。
                var target = preset.Random.Next(2, 8);
                var omen = 0.1 + wave * 1.01;
                var hit = 6.10 + wave * 1.02;
                timeline.At(omen, () =>
                {
                    CastWave(inner);
                    CastWave(outer);
                }, name + "预兆");
                timeline.At(omen + 1.47, () =>
                {
                    scene.NextDummy(inner, heading).Execute(Actions.洪水_水波预兆, heading: heading);
                    scene.NextDummy(outer, heading).Execute(Actions.洪水_水波预兆, heading: heading);
                }, name + "显示");
                timeline.At(hit - 0.09, () => scene.Run(preset.Targeted(stack, Actions.混沌洪水_分摊, target, AllSlots)), stack + "分摊");
                timeline.At(hit, () => scene.Run(new[] { Wave(inner, "内侧"), Wave(outer, "外侧") }), name + "结算");

                void CastWave(Vector2 position)
                    => scene.NextDummy(position, heading).BeginCast(Actions.洪水_水波预兆, heading: heading,
                        omenPosition: new Vector3(position - startOffset, 0));

                AreaCheck Wave(Vector2 position, string side)
                    => preset.AvoidArea($"{name}（{side}）", Actions.洪水_水波, position - startOffset, heading,
                        MechanicFailureSeverity.Warning).FromDummy(scene, position: position);
            }

            timeline.At(6.23, () => preset.MoveAll(middle, 7.91, 9.25, urgent: true), "穿过第一组水波");
            timeline.At(7.25, () => preset.MoveAll(last, 8.96, 9.35, urgent: true), "穿过第二组水波");
            return timeline;
        }

        private static SimPosition Step(int dir4)
            => SimPosition.AnnularSector(Center + PolarDir4(0.5, dir4), 1.5f, dir4.Dir4ToRad(), 1.5f, π / 4);
    }
}
