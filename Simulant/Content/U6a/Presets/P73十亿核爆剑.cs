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
            RoleOption<Role8>(nameof(PlayerSlot)),
            BaitOrderOption()
        };

        public P73十亿核爆剑() : base(4)
        {
        }

        protected override SimTimeline BuildExercise()
        {
            const double start = 3;
            var timeline = new SimTimeline();
            timeline.At(start, () => Play(BuildRound(this, start, 1, scene.MainTankDirection)), "第 1 轮十亿核爆剑");
            Trinity.Add(timeline, 2, 30.19);
            Finish(timeline, 36);
            return timeline;
        }

        internal static SimTimeline BuildRound(U6aPreset preset, double offset, int occurrence, Vector2 front)
        {
            var scene = preset.scene;
            var timeline = new SimTimeline();
            var ice = preset.Random.Next(2) == 0;
            var turn = preset.Random.Next(2) == 0 ? -1 : 1;
            var directions = P7SwordDirections(front);
            var first = preset.Random.Next(directions.Length);
            var name = $"第 {occurrence} 轮十亿核爆剑";
            var actions = new[] { ActionId.十亿核爆剑_第一击, ActionId.十亿核爆剑_第二击, ActionId.十亿核爆剑_第三击 };
            timeline.At(0, () => scene.CastBoss(ActionId.十亿核爆剑_读条, 7.7f, front), name + "本体读条");
            timeline.At(7.96, () => scene.BossEffect(ActionId.十亿核爆剑_读条, front), name + "读条结算");
            阿斯卡隆冰焰.Add(timeline, preset, 0.933, 9.12, ice, front, name);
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
                var safe = Center - direction * safeRadius;
                timeline.At(0, () => scene.CastAt(helper, cast, impact, 0, 8.7f + round * 4), name + $"第 {round + 1} 颗核爆读条");
                timeline.At(moveStart, () =>
                {
                    foreach (var slot in Slots)
                        preset.Move(slot, safe, offset + hit - 0.15, offset + hit + 0.22, round == 0 && ice ? 0.15f : 0.35f, urgent: round != 0);
                }, name + $"远离第 {round + 1} 颗核爆");
                timeline.At(hit, () =>
                {
                    var snapshot = PartySnapshot.Capture(scene.Party);
                    scene.PointEffect(helper, cast, impact, snapshot.Members.Select(member => member.Actor));
                    // 核爆伤害在距落点 21 米处衰减至最低值。
                    var unsafeArea = ActionArea.Circle(21);
                    var tooClose = snapshot.InArea(unsafeArea, impact).Select(member => member.Slot).ToArray();
                    if (tooClose.Length == 0)
                        return;
                    var label = name + $"／第 {round + 1} 颗核爆";
                    preset.Report(MechanicError.Rule(label, tooClose, "距离爆点不足 21 米。").WithAttribution(tooClose));
                    throw new SimMechanicFailedException(label, null, true);
                }, name + $"第 {round + 1} 颗核爆结算");
            }
            return timeline;
        }
    }
}
