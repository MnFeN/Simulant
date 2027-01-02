using Simulant.Content.U6a.ActionDefs;
using Simulant.Content.U6a.Mechanics;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6a.Presets
{
    [PhaseSelectionOrder(7.1)]
    internal sealed class P71百京核爆剑 : U6aPreset
    {
        public override PhaseData Phase => Scene.P7;
        public override string Name => "P7-1 百京核爆剑（地火）";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 21);
        public override string Description => "练习三向地火、钢铁月环和两次接刀。单独练习此阶段时，按所选职能分配仇恨。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            BaitPairOption(nameof(FirstBait), Role8.D1)
        };

        public Role8 FirstBait { get; set; }

        // 九路地火和三剑一体首刀的三个施法者可能同时占用。
        protected override int HelperCount => 12;

        protected override void OnStart() => StartP7();

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () => MoveAll(slot => Scene.Party[slot].Pos, 0, 3), "保持地火起始站位");
            timeline.At(3, () => Play(BuildMechanic(0, 15.17)), "第 1 轮百京核爆剑");
            timeline.At(24, Complete, "百京核爆剑结束");
            return timeline;
        }

        internal static (Vector2 Point, float Heading)[][] Blasts(Vector2 front, int[] fireDir8)
        {
            var centers = P7SwordDirections(front).Select(SwordCenter).ToArray();
            var northHeading = (-front).Heading();
            double Heading(int dir8) => dir8.Dir8ToRad().ToWorldHeading(northHeading);
            var results = new (Vector2 Point, float Heading)[6][];
            results[0] = centers.Select((point, index) => (point, (float)Heading(fireDir8[index]))).ToArray();
            for (var step = 1; step < results.Length; step++)
            {
                var blasts = new (Vector2 Point, float Heading)[9];
                for (var source = 0; source < centers.Length; source++)
                {
                    for (var ray = 0; ray < 3; ray++)
                    {
                        var heading = Heading(fireDir8[source] + (ray - 1) * 2);
                        var movement = Polar(7 * step, heading);
                        // 先结算三处左转 90° 的地火，再按起点结算右转和直行两路。
                        var index = ray == 2 ? source : centers.Length + source * 2 + ray;
                        blasts[index] = (centers[source] + movement, (float)heading);
                    }
                }
                results[step] = blasts;
            }
            return results;
        }

        private static bool InRange(Vector2 point) => Vector2.DistanceSquared(Center, point) <= 32 * 32;

        internal static (SimPosition Start, SimPosition Cross, SimPosition Exit)[] Routes(Vector2 front, int rearDir8, bool ice)
        {
            var right = front.RotateDir(-1, 4);
            var leftRoute = Melee(-right);
            var rightRoute = Melee(right);
            // 背后两步火的两个圆分别位于距中 8 米和 12.72 米处（数据源：宝宝椅触发器）。
            var ranged = (
                SimPosition.Ellipse(Center - (ice ? 1 : 15) * front, 0.9f),
                SimPosition.Ellipse(Center - 8 * front, 0.9f),
                SimPosition.Ellipse(Center - 12.72f * front, 1.4f));

            // MT、D1 走左火，ST、D2 走右火。换仇只影响接刀站位。
            return new[] { leftRoute, rightRoute, ranged, ranged, leftRoute, rightRoute, ranged, ranged };

            (SimPosition Start, SimPosition Cross, SimPosition Exit) Melee(Vector2 side)
            {
                // 各点取所有火向下都安全的圆，扣除坐标误差后半径向下取到 0.1 米。
                var start = ice ? Center + 4.8f * side - 2.6f * front : Center + 10 * side - 2.23f * front;
                var cross = Center + 7 * side + 4 * front;
                // 后方地火斜向推进时两侧都要进中，两个圆分居中线两侧。
                var exit = rearDir8 % 2 != 0
                    ? SimPosition.Ellipse(Center + 0.94f * side + 0.74f * front, 0.9f)
                    : SimPosition.Ellipse(Center + 9.29f * side - 2.72f * front, 1);
                return (SimPosition.Ellipse(start, 0.9f), SimPosition.Ellipse(cross, 0.9f), exit);
            }
        }

        private void MoveInside(Vector2 front, double fourthWave)
        {
            var (first, second) = Scene.EnmitySlots();
            var bait = (int)FirstBait - 1;
            foreach (var slot in AllSlots)
            {
                double heading;
                if (slot == first)
                    heading = front.Heading();
                else if (slot == second)
                    heading = OffTankHeading(front, Scene.Party[slot].Pos);
                else if (IsMelee(slot))
                    // 向背后多留 4°，让半径 0.4 米的整个圆都在背后 120° 内。
                    heading = slot == bait ? (-front).Heading() : front.Heading() + (slot == 4 ? 124 : -124).Deg();
                else
                    continue;

                // 第四波火心最近距场中 3 × 7 - 8 = 13 米，六米火圈内沿距场中七米。
                var inside = SimPosition.Ellipse(Center + Polar(6.5, heading), 0.4f);
                Move(slot, inside, fourthWave - 0.12, fourthWave, urgent: true);
            }
        }

        internal SimTimeline BuildMechanic(int group, double firstHit)
        {
            var heading = Scene.龙威骑神托尔丹.Heading;
            var front = UnitVector(heading);
            var timeline = new SimTimeline();
            var ice = Random.Next(2) == 0;
            var fireDir8 = Enumerable.Range(0, 3).Select(_ => Random.Next(8)).ToArray();
            var volleys = Blasts(front, fireDir8);
            // 第四波的三路左转地火都在场中 32 米内，取这三个落点作为接刀演出的代表位置。
            var swordOrigins = volleys[3].Take(3).ToArray();
            var routes = Routes(front, fireDir8[2], ice);
            var name = $"第 {group / 3 + 1} 轮百京核爆剑";
            timeline.At(0, () =>
            {
                Scene.龙威骑神托尔丹.Cast(Actions.百京核爆剑_读条, heading: heading);
                foreach (var blast in volleys[0])
                    Scene.NextDummy(blast.Point, blast.Heading).BeginCast(Actions.百京核爆剑_初始地火);
            }, name + "本体与三向地火读条");
            timeline.At(0.95, () => MoveAll(slot => routes[slot].Start, (2.9, 6.4), 7.18),
                name + "准备钢铁或月环并等候地火");
            timeline.At(0, 阿斯卡隆冰焰.Build(this, 7.12, ice, heading, name));
            timeline.At(7.18, () => MoveAll(slot => routes[slot].Cross, 8.65, 8.90, urgent: true),
                name + "穿过已结算的地火");
            // 远程保持第二步落点，轮到自己接刀时再进场中。
            timeline.At(8.90, () => MoveAll(slot => routes[slot].Exit, 10.52,
                firstHit + TrinityInterval + 0.12, urgent: true), name + "两步火转移至末次安全区");

            for (var wave = 0; wave < volleys.Length; wave++)
            {
                var beat = wave;
                timeline.At(HitAt(beat), () => FlareWave(beat), name + $"第 {beat + 1} 次地火结算");
            }

            // 同刻先结算地火，再按当前仇恨移动。
            timeline.At(HitAt(2), () => MoveInside(front, HitAt(3)), name + "双坦和近战进入目标圈");
            // 第一刀的最近引导从场中发出，沿用读条时的朝向。除双坦和接刀者外，只有近战重新就位。
            timeline.At(HitAt(3), BuildTrinity(group, FirstBait, swordOrigins, firstHit - HitAt(3),
                (Center, heading), moveOutside: IsMelee));
            return timeline;

            double HitAt(int beat) => beat == 0 ? 6.90 : 6.94 + beat * 1.87;

            void FlareWave(int beat)
            {
                var action = beat == 0 ? Actions.百京核爆剑_初始地火 : Actions.百京核爆剑_后续地火;
                var label = $"{name}／第 {beat + 1} 次地火";
                foreach (var blast in volleys[beat])
                {
                    if (!InRange(blast.Point))
                        continue;
                    Scene.Run(beat == 0
                        ? Avoid(label, action, blast.Point, blast.Heading)
                        : AvoidGround(label, action, blast.Point, blast.Heading));
                }
            }
        }
    }
}
