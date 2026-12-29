using Simulant.Content.U7b.Mechanics;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;
using static Simulant.Content.U7b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    internal sealed partial class P31一运
    {
        private static readonly int[] West = { 1, 2, 4, 5 };

        private static SimPosition InitialPosition(int slot)
            => SimPosition.Ellipse(Center + new Vector2(Array.IndexOf(West, slot) >= 0 ? -4 : 4, 0), 3);

        private void BuildMovement(SimTimeline timeline)
        {
            timeline.At(0, () => MoveAll(InitialPosition, (3, 8), 10.4), "决战前东西分组");
            timeline.At(10.4, () =>
            {
                Move(0, SimPosition.Ellipse(Center - Vector2.UnitX * 6.3f, 1), (13.5, 15.2), 16, straight: true);
                Move(1, SimPosition.Ellipse(Center + Vector2.UnitX * 8.5f, 1), (13.5, 15.2), 16, straight: true);
                for (var slot = 2; slot < 8; slot++)
                    Move(slot, SimPosition.Ellipse(Center, 4), (13, 19), 30);
            }, "双 T 交叉拉回场中");
            timeline.At(16, () =>
            {
                Move(0, SimPosition.Ellipse(Center + Vector2.UnitX * 3, 1.5f), (18, 22), 30);
                Move(1, SimPosition.Ellipse(Center - Vector2.UnitX * 3, 1.5f), (18, 22), 30);
            }, "双 T 回中");
            timeline.At(30.5, () =>
            {
                Move(0, SimPosition.Ellipse(Center + PolarDirN4(-17.8, _fireDirN4), 1), (34, 36.7), 41.8, straight: true);
                Move(1, SimPosition.Ellipse(Center + PolarDirN4(18.6, _fireDirN4), 1), (34, 36.7), 37.5, straight: true);
                for (var slot = 2; slot < 8; slot++)
                    Move(slot, ElementPosition(slot), (36.5, 46.6), 49.6);
            }, "MT 把艾拉到水侧，ST 把卡拉到火侧");
            timeline.At(37.5, () => Move(1, ElementPosition(1), (40, 46.8), 49.6, straight: true), "ST 就位");
            timeline.At(41.8, () => Move(0, ElementPosition(0), (46.8, 47.9), 49.6, straight: true), "钢铁锁位后 MT 回火侧");

            timeline.At(60.8, () =>
            {
                Move(0, SimPosition.Ellipse(Center + PolarDirN4(17.3, _fireDirN4), 1), (64.3, 65.5), 65.6, straight: true);
                FaceChaos();
            }, "艾拉至火阵，卡朝正方向");
            timeline.At(73.25, () => MoveAll(ElementPosition, (74.45, 75.0), 76.7, straight: true), "第二轮水火");

            timeline.At(76.7, () =>
            {
                Move(6, SimPosition.Ellipse(Center - PolarDirN4(18.5, _fireDirN4), 1), (82.9, 84.8), 85.9, straight: true);
                for (var slot = 0; slot < 8; slot++)
                    if (slot != 6)
                        Move(slot, SimPosition.Ellipse(Center + PolarDirN4(slot < 2 ? 9 : 6.5, _fireDirN4), 1.5f),
                            (80, 85.2), 85.9);
            }, "D3 去水侧引导超级跳");
            timeline.At(85.9, () =>
            {
                var heading = _exdeath.Pos.HeadingTo(Center);
                var origin = _exdeath.Pos + Polar(5, heading);
                var stack = SimPosition.Rectangle(origin, 1.5f, 0.35f, heading);
                foreach (var slot in AllSlots)
                    Move(slot, stack, (89.5, slot == 0 && Self >= 2 ? 90.7 : 93.0), 95, straight: true);
            }, "沿艾到场中的直线集合，准备击退");
            if (Self >= 2)
                timeline.At(91.0, () =>
                {
                    var mt = Scene.Party[0];
                    if (Scene.EntityManager.UsePartyLimitBreak(mt, 3))
                        mt.SuspendBehavior(3.86);
                }, "MT 开启坦克 LB3 覆盖龙卷风");
            timeline.At(93.35, FaceWind, "顺风背对艾，逆风面对艾");
            timeline.At(95.05, () => MoveAll(SimPosition.Ellipse(Center - PolarDirN4(4.5, _fireDirN4), 1.5f),
                (96.1, 97.05), 97.65, straight: true), "击退后集合分摊龙卷风");
        }

        // 以火法阵为北，两轮都由 TH 火在左、DPS 火在右，另外六人重叠在法阵外侧。
        private SimPosition ElementPosition(int slot)
        {
            if (_elements[slot] != Element.Fire)
                return SimPosition.Ellipse(Center + PolarDirN4(17, _fireDirN4), 1);
            var offset = new Vector2(slot < 4 ? -7 : 7, -5).RotateDir(_fireDirN4 * 2 + 1, 8);
            return SimPosition.Ellipse(Center + offset, 1.3f);
        }

        private void AddThunder(SimTimeline timeline, int round, double castAt, ThunderOrder order)
        {
            var first = order == ThunderOrder.MTMT || order == ThunderOrder.MTST ? 0 : 1;
            var second = order == ThunderOrder.MTMT || order == ThunderOrder.STMT ? 0 : 1;
            timeline.At(castAt, 暴雷.Build(this, _exdeath, round, first, second));

            if (round == 1)
            {
                timeline.At(49.6, PrepareFirst, "火点名归队，场中引导暴雷");
                if (first != second)
                    timeline.At(castAt + 5.3, () => PositionFirst(second, (castAt + 6.8, castAt + 7.5)), "场中暴雷换人");
            }
            else if (first != second)
            {
                timeline.At(110.15, PrepareSwap, "麻将结束，双 T 准备交接暴雷");
                timeline.At(castAt + 5.3, Swap, "暴雷换人，沿第二个 T 的方向进退");
            }
            else
                timeline.At(110.15, PrepareSecond, "麻将结束，双 T 去艾克斯迪司身边，其余人回中");

            if (first == second && first != Self)
                timeline.At(castAt + 4.05, () => Scene.Party[first].UseInvulnerability(), "开无敌连吃两发暴雷");

            void PrepareFirst()
            {
                PositionFirst(first, castAt, (53.5, 56.8));
                for (var slot = 2; slot < 8; slot++)
                    Move(slot, SimPosition.Ellipse(Center + PolarDirN4(16.6, _fireDirN4), 1.6f), (54, 59), 65.5);
            }

            void PositionFirst(int tank, ArrivalWindow arrive, ArrivalWindow? standby = null)
            {
                // 艾留在水侧，引导者开读前站在场中偏火侧。
                Move(tank, SimPosition.Ellipse(Center + PolarDirN4(1.5, _fireDirN4), 1), arrive, castAt + 8.3, straight: true);
                Move(1 - tank, SimPosition.Ellipse(Center + PolarDirN4(9.5, _fireDirN4), 1), standby ?? arrive, castAt + 8.3, straight: true);
            }

            void PrepareSecond()
            {
                // MT 的麻将点决定艾的位置。引导者贴艾外侧，另一人沿切线在靠 ST 的一侧等候。
                var center = _exdeath.Pos;
                var outward = Center.HeadingTo(center);
                var side = Polar(8, outward + π / 2);
                if (Vector2.Dot(side, Scene.ST.Pos - center) < 0)
                    side = -side;
                Move(first, SimPosition.Ellipse(center + Polar(1.5, outward), 1.5f), (113.3, 115.45), 119.05, straight: true);
                Move(1 - first, SimPosition.Ellipse(center + side, 1), (113.3, 115.45), 119.05, straight: true);
                for (var slot = 2; slot < 8; slot++)
                    Move(slot, SimPosition.Ellipse(Center, 3), (113.5, 115.4), 119.05, straight: true);
            }

            void PrepareSwap()
            {
                var center = _exdeath.Pos;
                var from = Scene.Party[second].Pos;
                SimPosition standby = from;
                if (Vector2.Distance(center, from) > 8.5f)
                    standby = SimPosition.Ellipse(center + Polar(7.5, center.HeadingTo(from)), 1);
                Move(first, SimPosition.Ellipse(center, 1), (113.3, 115.45), 116.15, straight: true);
                Move(second, standby, (113.3, 115.45), 116.15, straight: true);

                // 从各自麻将点往内收。首发落在艾脚下 1 米内，连同暴雷半径共留 6 米。
                for (var slot = 2; slot < 8; slot++)
                {
                    var heading = Center.HeadingTo(Scene.Party[slot].Pos);
                    var point = SimPosition.AnnularSector(Center, 7, heading, 5, π / 4).Sample(MovementRandom);
                    Move(slot, Dodge(point, center, 6), (113.5, 115.4), 119.05, straight: true);
                }
            }

            void Swap()
            {
                var center = _exdeath.Pos;
                var direction = center.HeadingTo(Scene.Party[second].Pos);
                var bait = center + Polar(2, direction);
                Move(second, bait, (117.65, 118.35), 119.05, straight: true);
                Move(first, center - Polar(5.8, direction), (117.65, 118.35), 119.05, straight: true);
                for (var slot = 2; slot < 8; slot++)
                    Move(slot, Dodge(Scene.Party[slot].Pos, bait, 5), (117.65, 118.35), 119.05, straight: true);
            }

            SimPosition Dodge(Vector2 point, Vector2 source, float radius)
            {
                if (Vector2.Distance(point, source) > radius)
                    return point;
                return SimPosition.Ellipse(source + Polar(radius + 1, source.HeadingTo(point)), 0.5f);
            }
        }

        private void FaceChaos()
        {
            // 以火阵为北，卡奥斯朝左后方。
            var offset = PolarDir4(-5, _fireDirN4);
            Move(1, SimPosition.Ellipse(_chaos.Pos + offset, 0.3f), (64.8, 65.05), 65.6, straight: true);
        }

        private void MoveForImplosion(Vector2 center, double axis)
        {
            // 以卡实际面向为准，先站在靠近最终点位的扇形边外，第一击后横跨这条边。
            var next = new SimPosition[8];
            foreach (var slot in AllSlots)
            {
                var offset = ElementPosition(slot).Pos - center;
                var forward = UnitVector(axis);
                var side = UnitVector(axis + π / 2);
                if (Vector2.Dot(offset, forward) < 0)
                    forward = -forward;
                if (Vector2.Dot(offset, side) < 0)
                    side = -side;
                var along = Vector2.Normalize(forward + side);
                var across = Vector2.Normalize(side - forward);
                var distance = Math.Max(4, Math.Min(7.5f, Vector2.Dot(offset, along)));
                var edge = center + along * distance;
                Move(slot, SimPosition.Ellipse(edge + across * 2, 1.2f), (68.4, 70.65), 71.25, straight: true);
                next[slot] = SimPosition.Ellipse(edge - across * 2, 1.2f);
            }
            Scheduler.ScheduleRelativeToNode(5.82, () => MoveAll(next, (72.25, 72.85), 73.25, straight: true),
                "横移躲避第二对冲击波");
        }

        private void MoveForMahjong(IReadOnlyList<int> slots, int firstDir8, int shotStep)
        {
            // 从分身正对面偏转 22.5°。「跟随」以第二轮发射的转向为准。
            var clockwise = BaitOffset == MahjongOffset.Follow ? shotStep < 0 : BaitOffset == MahjongOffset.Clockwise;
            for (var i = 0; i < slots.Count; i++)
            {
                var dirN8 = firstDir8 + shotStep * i + 4 - (clockwise ? 1 : 0);
                Move(slots[i], SimPosition.Ellipse(Center + PolarDirN8(18.6, dirN8), 1),
                    (102, 107.6), 110.2, straight: true);
            }
        }

        private void FaceWind()
        {
            foreach (var slot in AllSlots)
            {
                if (slot == Self)
                    continue;
                var actor = Scene.Party[slot];
                var heading = actor.Pos.HeadingTo(_exdeath.Pos);
                if (!_reverse[slot])
                    heading += π;
                actor.SuspendBehavior(1.5);
                actor.ActorMove(actor.Pos3D, (float)NormalizeRad(heading), 0);
            }
        }
    }
}
