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
    [PhaseSelectionOrder(5.1)]
    internal sealed class P51洪水 : P5Preset
    {
        public override string Name => "P5-1 洪水（四连水波）";
        public override Type SimLogicType => typeof(洪水Logic);
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            PlayerOption()
        };
    }

    internal sealed class 洪水Logic : P5ExerciseLogic
    {
        public 洪水Logic(PluginHost host, SimPresetBase preset) : base(host, preset, 7)
        {
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = BuildFlood(0);
            Finish(timeline, 11);
            return timeline;
        }
    }

    internal abstract partial class P5ExerciseLogic
    {
        protected SimTimeline BuildFlood(double offset)
        {
            var timeline = new SimTimeline();
            const float diagonal = 0.70710678f;
            var rotation = Random.Next(4);
            var handedness = Random.Next(2) == 0 ? 1 : -1;
            var normalA = Rotate(new Vector2(diagonal, -diagonal) * handedness, rotation);
            var normalB = Rotate(new Vector2(diagonal, diagonal) * handedness, rotation);
            if (handedness < 0)
                (normalA, normalB) = (normalB, normalA);

            var stacks = AllSlots.OrderBy(_ => Random.Next()).Take(4).ToArray();
            var first = Center - 5 * (normalA + normalB);
            var middle = first + 10 * normalA;
            var last = middle + 10 * normalB;
            timeline.At(0, () =>
            {
                CastBoss(ActionId.洪水_读条, 4.7f);
                PlayBossVoiceLine(19494, 8206499);
                MoveParty(first, offset + 5.75, offset + 9.25, 0.35f);
            }, "洪水读条与四连水波起跑");
            timeline.At(4.98, () => BossEffect(ActionId.洪水_读条), "洪水本体结算");

            for (var wave = 0; wave < 4; wave++)
            {
                var normal = wave % 2 == 0 ? normalA : normalB;
                if (wave >= 2)
                    normal = -normal;
                var forward = new Vector2(-normal.Y, normal.X);
                if (forward.Y < 0)
                    forward = -forward;
                var heading = Heading(forward);
                var positions = new[] { Center + 5 * normal, Center - 15 * normal };
                // 施法者在中段，读条落点和判定矩形从后缘起算。
                var startOffset = forward * 20;

                var name = $"第 {wave + 1} 组水波";
                var stack = $"第 {wave + 1} 次混沌洪水";
                var target = stacks[wave];
                var omen = 0.1 + wave * 1.01;
                var hit = 6.10 + wave * 1.02;
                // 回放第四组预兆复用第一组的两名施法者。
                var helper = wave % 3 * 2;
                timeline.At(omen, () =>
                {
                    for (var i = 0; i < positions.Length; i++)
                        CastAt(helper + i, ActionId.洪水_水波预兆, positions[i], heading, 1.2f, omenPosition: positions[i] - startOffset);
                }, name + "预兆");
                timeline.At(omen + 1.47, () =>
                {
                    for (var i = 0; i < positions.Length; i++)
                    {
                        var caster = Helpers[helper + i];
                        caster.ExecuteActionEffect(ActionId.洪水_水波预兆, caster, heading);
                    }
                }, name + "显示");
                timeline.At(hit - 0.09, () => Resolve(new[]
                {
                    Targeted(PartySnapshot.Capture(Party), stack, ActionId.混沌洪水_分摊, 6, target, AllSlots)
                }), stack + "分摊");
                timeline.At(hit, () => Resolve(positions.Select((position, i) =>
                    Ground(name + (i == 0 ? "（内侧）" : "（外侧）"), ActionId.洪水_水波, helper + i, position - startOffset, heading,
                        severity: MechanicFailureSeverity.Warning, casterPosition: position))), name + "结算");
            }

            timeline.At(6.23, () => MoveParty(middle, offset + 7.91, offset + 9.25, 0.32f, urgent: true), "穿过第一组水波");
            timeline.At(7.25, () => MoveParty(last, offset + 8.96, offset + 9.35, 0.32f, urgent: true), "穿过第二组水波");
            return timeline;
        }

        private static Vector2 Rotate(Vector2 offset, int quarters)
        {
            for (var i = 0; i < quarters; i++)
                offset = new Vector2(-offset.Y, offset.X);
            return offset;
        }
    }
}
