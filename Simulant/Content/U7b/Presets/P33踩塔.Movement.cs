using Simulant.Simulation.Geometry;
using Simulant.Simulation.Timeline;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    internal sealed partial class P33踩塔
    {
        private static bool Left(Route route) => route == Route.FrontLeft || route == Route.BackLeft;

        private void AddTowersAndMovement(SimTimeline timeline, bool thFirst, int northDir8)
        {
            Pair(MTH1, 0, 2, thFirst);
            Pair(STH2, 1, 3, thFirst);
            Pair(D1D3, 4, 6, !thFirst);
            Pair(D2D4, 5, 7, !thFirst);

            // 背后为相对北，面前为相对南。凯夫卡右手在图左，先落第 1、3 塔。
            Vector2 Point(float x, float y) => Center + new Vector2(x, y).RotateDir(northDir8, 8);

            void Pair(Route route, int a, int b, bool stackFirst)
            {
                var pair = new[] { a, b };
                var left = Left(route);
                var side = left ? 1 : -1;
                var front = route == Route.FrontLeft || route == Route.FrontRight ? 1 : -1;
                var tower = Point(side * 10, 0);
                var round = (stackFirst ? 3 : 1) + (left ? 1 : 0);
                var castAt = new[] { 11.27, 12.60, 13.88, 15.22 }[round - 1];
                timeline.At(castAt, () => CastTower(round, tower, pair), $"第 {round} 塔");

                var centerStart = StartAt == StartPosition.Center;
                var start = centerStart ? Center : Point(0, front * 7);
                var bait = centerStart ? Point(0, front * 9) : Point(side * 8.25f, front * 8.6f);
                var soak = SimPosition.Ellipse(tower, 1.5f);
                var stack = SimPosition.Ellipse(Center, 1.5f);
                var swap = left ? 14.22 : 12.90;
                foreach (var slot in pair)
                {
                    if (slot == Self)
                        continue;

                    var runAt = 20.05 + MovementRandom.NextDouble() * 0.30;
                    timeline.At(0, () => Move(slot, SimPosition.Ellipse(start, 1), (3.6, 6.6), 7.25), "第一批黄圈集合");
                    timeline.At(7.27, () => Move(slot, SimPosition.Ellipse(bait, 1), (9.1, 9.9), 10.27, straight: true), "引导第二批黄圈");
                    timeline.At(10.29, () => Move(slot, stackFirst ? stack : soak, (11.9, 12.4), swap, straight: true), "首次分摊与踩塔");
                    timeline.At(swap, () => Move(slot, stackFirst ? soak : stack, (swap + 1.5, swap + 2.1), runAt, straight: true), "同侧交换分摊与踩塔");
                    if (!stackFirst)
                        timeline.At(18.26, () => Move(slot, SimPosition.AnnularSector(Center, 10, 0, 1, π), runAt, runAt, urgent: true), "第二次分摊后随机向外撤");
                    timeline.At(runAt, () => CircleCenter(slot), "冰封绕场中移动");
                }
            }
        }

        private void CircleCenter(int slot)
        {
            // 各自从当前位置随机顺逆时针绕行，经过 45° 处，避免直穿场中的顶起范围。
            var actor = Scene.Party[slot];
            var offset = actor.Pos - Center;
            var turn = MovementRandom.Next(2) == 0 ? -1 : 1;
            var via = new[] { Center + offset.RotateDir(turn, 8) };
            actor.MoveForMechanic(Center + offset.RotateDir(turn * 2, 8), via, TimelineOrigin + UpliftAt);
        }
    }
}
