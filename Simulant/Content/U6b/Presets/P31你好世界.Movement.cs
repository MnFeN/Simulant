using Simulant.Content.U6b.ActionDefs;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P31你好世界 : U6bPreset
    {
        // MT、ST、H1、H2、D1、D2、D3、D4 分别对齐 A、B、D、C、3、2、4、1。
        private static readonly int[] OpeningDir8 = { 0, 6, 2, 4, 3, 5, 1, 7 };

        protected override bool KeepPlayerPosition => true;

        /// <summary>单练入场时，假队员各自在距场中 10 米以内随机取点。</summary>
        internal override SimPosition InitialPartyPosition(int slot)
            => SimPosition.Ellipse(Center, 10);

        /// <summary>你好世界起读后按职能分散到八方，距场中 6～14 米，方向允许左右各偏 6 度。</summary>
        private static SimPosition OpeningSpread(int slot)
            => SimPosition.AnnularSector(Center, 10, OpeningDir8[slot].Dir8ToRad(), 4, 6.Deg());

        /// <summary>以每轮塔判定为基准，安排持毒者绕圈、拉线队员预站和塔后的交接。</summary>
        private void BuildMovement(SimTimeline timeline)
        {
            timeline.At(0, () => MoveAll(OpeningSpread, (2, 4.4), 8.2), "你好世界八方分散");
            foreach (var round in Enumerable.Range(0, RoundCount - 1))
            {
                var hit = TowerAt(round);
                timeline.At(round == 0 ? 8.2 : hit - 14.5, () => StagePoisons(round), "大圈去目标圈外，分摊去目标圈上");
                timeline.At(round == 0 ? 10.6 : hit - 10.5, () => GatherLinks(round), "近远线进场中让路");

                // 本轮分边只改变走位和接毒顺序，保留连线两端及后续轮次的原始分组。
                var near = Members(round, Group.近线).ToArray();
                var far = Members(round, Group.远线).ToArray();
                BuildTowerMovement(timeline, round, Group.大圈, near);
                BuildTowerMovement(timeline, round, Group.分摊, far);
                BuildLinkMovement(timeline, round, Group.远线, far);
                BuildLinkMovement(timeline, round, Group.近线, near);

                // 两组补丁须间隔至少 1 秒，接毒结束后立即向各自的断线点移动。
                timeline.At(hit + 2.3, () => SeparateFarLink(round, far), "远线接毒后拉开");
                timeline.At(hit + 3.3, () => CloseNearLink(round, near), "近线接毒后靠近");
            }
            BuildLastMovement(timeline);
        }

        /// <summary>末轮已有疫苗保护，出塔时四组按直线距离分边，直接去踩塔或三人分摊。</summary>
        private void BuildLastMovement(SimTimeline timeline)
        {
            const int round = RoundCount - 1;
            var hit = TowerAt(round);
            var far = Members(round, Group.远线).ToArray();
            timeline.At(hit - 10, MoveToSpots, "末轮全员就近分边，直接就位");
            // 近线在分摊点激活即断，分摊后回中。远线沿用分摊时的左右分工拉开。
            timeline.At(hit + 0.6, ClearLastStack, "近线回场中避开毒");
            timeline.At(hit + 2.5, () => SeparateFarLink(round, far), "末轮分摊后拉断远线");
            timeline.At(hit + 10.5, () => MoveAll(SimPosition.Ellipse(Center, 3), hit + 12.5, hit + 21.5), "末轮炸毒后集合");

            void MoveToSpots()
            {
                foreach (var group in new[] { Group.大圈, Group.分摊, Group.近线, Group.远线 })
                {
                    var pair = group == Group.远线 ? far : Members(round, group).ToArray();
                    var spots = group == Group.大圈 || group == Group.分摊
                        ? new[] { TowerSpot(round, group, 0), TowerSpot(round, group, 1) }
                        : new[] { LinkSpot(round, group, 0), LinkSpot(round, group, 1) };
                    MoveToNearestSides(pair, spots, (hit - 7, hit - 3.5), hit + 10.5);
                }
            }
        }

        /// <summary>按本轮分工选择绕圈半径。大圈走目标圈外 2.75 米，分摊走圈内 1 米。</summary>
        private float TravelRadius(Group group)
            => Scene.OmegaP34.Entity.HitboxRadius + (group == Group.大圈 ? 2.75f : -1f);

        /// <summary>持毒者沿各自当前方位径向移动，先分开两组路线，再绕向塔位。</summary>
        private void StagePoisons(int round)
        {
            // 首轮先让持毒者离开内圈。后两轮上轮持毒者还要炸毒，接毒者径向直走，避免绕回毒爆范围。
            var arrive = round == 0 ? 10.4 : TowerAt(round) - 10.5;
            foreach (var group in new[] { Group.大圈, Group.分摊 })
            {
                var radius = TravelRadius(group);
                foreach (var slot in Members(round, group))
                {
                    var heading = Center.HeadingTo(Scene.Party[slot].Pos);
                    Move(slot, Center + Polar(radius, heading), arrive, TowerAt(round) - 10, straight: round != 0);
                }
            }
        }

        /// <summary>从场中朝队员当前所在方向取 6 米处为圆心，回中落点在半径 3 米的圆内。</summary>
        private SimPosition LinkGatherArea(int slot)
            => SimPosition.Ellipse(Center + Polar(6, Center.HeadingTo(Scene.Party[slot].Pos)), 3);

        /// <summary>两组连线沿各自所在方向回中，给持毒者让出绕圈路线。</summary>
        private void GatherLinks(int round)
        {
            var hit = TowerAt(round);
            foreach (var slot in Members(round, Group.近线).Concat(Members(round, Group.远线)))
            {
                // 第二、三轮炸毒后距预站只剩 1.5 秒。
                if (round == 0)
                    Move(slot, LinkGatherArea(slot), (14.8, 18.3), hit - 9);
                else
                    Move(slot, LinkGatherArea(slot), hit - 9.3, hit - 9, urgent: true);
            }
        }

        /// <summary>以两座大圈塔中间为北，先按 X 坐标镜像出左右两点，再转到本轮方向。</summary>
        private Vector2 SidePoint(int round, int side, float x, float y)
            => Center + new Vector2(side == 0 ? -x : x, y).RotateDir(_大圈Dir8s[round], 8);

        /// <summary>大圈踩塔外侧，分摊踩塔内侧。绕圈和进塔共用实际踩塔点的方位（数据源：宝宝椅触发器）。</summary>
        private SimPosition TowerSpot(int round, Group group, int side)
            => group == Group.大圈
                ? SimPosition.Ellipse(SidePoint(round, side, 11.36f, -10.05f), 1)
                : SimPosition.Ellipse(SidePoint(round, side, 5.16f, 11.49f), 0.9f);

        /// <summary>
        /// 前三轮分塔按绕场中的最短转角计算，连线预站和末轮分边按直线距离计算。
        /// 选择两人转角或距离的立方和较小的方案，同分时保留小队顺序。
        /// </summary>
        private void AssignSides(int[] pair, SimPosition[] spots, Func<Vector2, Vector2, double> cost)
        {
            var first = Scene.Party[pair[0]].Pos;
            var second = Scene.Party[pair[1]].Pos;
            if (Score(second, first) < Score(first, second))
                Array.Reverse(pair);

            // 只看总和容易让一人原地、另一人绕半圈。只看最长一段又可能为省几厘米让搭档横穿场地。
            // 取立方让较长的一段对分边影响更大，同时计入搭档的路程。
            // 同一圆上，一人走直径、另一人不动，与两人各走一条 90° 弦的距离平方和相等，立方和会选后者。
            double Score(Vector2 left, Vector2 right)
            {
                var a = cost(left, spots[0].Pos);
                var b = cost(right, spots[1].Pos);
                return a * a * a + b * b * b;
            }
        }

        /// <summary>按到两个落点的直线距离分边，保留本次分配供后续交接或断线使用。</summary>
        private void MoveToNearestSides(int[] pair, SimPosition[] spots, ArrivalWindow arrive, double hold)
        {
            AssignSides(pair, spots, (from, to) => Vector2.Distance(from, to));
            for (var side = 0; side < pair.Length; side++)
                Move(pair[side], spots[side], arrive, hold);
        }

        /// <summary>出塔时按绕圈转角分配左右，沿用到进塔、回标点和同侧接毒结束。</summary>
        private void BuildTowerMovement(SimTimeline timeline, int round, Group group, int[] receivers)
        {
            var hit = TowerAt(round);
            var pair = Members(round, group).ToArray();
            var spots = new[] { TowerSpot(round, group, 0), TowerSpot(round, group, 1) };
            timeline.At(hit - 10, CircleToTowers, $"{group}就近分塔，沿圆弧绕向塔位");
            timeline.At(hit - 3.1, EnterTowers, $"{group}进入各自的塔");

            if (group == Group.大圈)
            {
                timeline.At(hit + 0.5, () => WaitAtWaymarks(round, pair), "大圈回标点等待传毒");
                timeline.At(hit + 1.1, () => TakePoison(round, receivers, pair, 3.3), "近线接大圈的毒");
            }
            else
                timeline.At(hit + 1.25, () => TakePoison(round, receivers, pair, 2.3), "远线接分摊的毒");

            void CircleToTowers()
            {
                // 沿短弧绕圈，跨过正北时仍按较短方向计。
                AssignSides(pair, spots, (from, to) => AngleBetween(Center.HeadingTo(from), Center.HeadingTo(to)));

                // 实体接收整场的绝对时刻。圆弧终点在绕圈半径上，最后一段由进塔节点安排。
                var towerHit = TimelineOrigin + hit;
                for (var side = 0; side < pair.Length; side++)
                {
                    if (pair[side] == Self)
                        continue;
                    var actor = Scene.Party[pair[side]];
                    var arc = SimPath.ArcWaypoints(Center, actor.Pos, spots[side].Pos, TravelRadius(group));
                    actor.MoveForMechanic(arc.Last(), arc.Take(arc.Count - 1).ToArray(),
                        (towerHit - 6, towerHit - 3.8), towerHit - 3.1, urgent: false);
                }
            }

            void EnterTowers()
            {
                for (var side = 0; side < pair.Length; side++)
                    Move(pair[side], spots[side], hit - 2, hit + 10.5);
            }
        }

        /// <summary>两组连线均站在塔外。末轮每侧的近线和远线站在一起，与持毒者三人分摊（数据源：宝宝椅触发器）。</summary>
        private SimPosition LinkSpot(int round, Group group, int side)
        {
            // 近线距塔边约 1 米，和分摊踩塔点一样留出 0.1 米余量。
            if (group == Group.近线 && round < RoundCount - 1)
                return SimPosition.Ellipse(SidePoint(round, side, 10.60f, -2.93f), 0.9f);

            // 与分摊持毒者相距约 3 米。双方各自取点后仍在 5 米分摊内，且不会提前靠近到 1 米传毒。
            return SimPosition.Ellipse(SidePoint(round, side, 2.40f, 10.33f), 1);
        }

        /// <summary>近远线各自按到预站点的直线距离分边，随后沿原方向向外就位。</summary>
        private void BuildLinkMovement(SimTimeline timeline, int round, Group group, int[] pair)
        {
            var hit = TowerAt(round);
            var spots = new[] { LinkSpot(round, group, 0), LinkSpot(round, group, 1) };
            timeline.At(hit - 9, StageLinks, $"{group}就近分边，在就位方向预站");
            timeline.At(hit - 2.9, PositionLinks, $"{group}向外就位");

            void StageLinks()
            {
                var radius = Scene.OmegaP34.Entity.HitboxRadius - 5;
                var staging = spots.Select(spot => SimPosition.Ellipse(Center + Polar(radius, Center.HeadingTo(spot.Pos)), 1)).ToArray();
                MoveToNearestSides(pair, staging, hit - 7.2, hit - 2.9);
            }

            void PositionLinks()
            {
                for (var side = 0; side < pair.Length; side++)
                    Move(pair[side], spots[side], hit - 1.6, hit + (group == Group.远线 ? 2.3 : 1.1));
            }
        }

        /// <summary>大圈炸完后回到同侧 13 米标点，等近线贴近接毒。原持有者仍保留红毒或蓝毒。</summary>
        private void WaitAtWaymarks(int round, int[] pair)
        {
            for (var side = 0; side < 2; side++)
            {
                var dir8 = _大圈Dir8s[round] + (side == 0 ? 1 : -1);
                Move(pair[side], SimPosition.Ellipse(Center + PolarDir8(13, dir8), 1),
                    TowerAt(round) + 1.2, TowerAt(round) + 10.5, urgent: true);
            }
        }

        /// <summary>接毒者跟随同侧持毒者至塔判定后指定秒数。是否传毒由 1 米接触轮询决定。</summary>
        private void TakePoison(int round, int[] receivers, int[] carriers, double leaveAfter)
        {
            for (var side = 0; side < 2; side++)
            {
                var slot = receivers[side];
                if (slot == Self)
                    continue;
                var holder = Scene.Party[carriers[side]];
                Scene.Party[slot].FollowForMechanic(() => holder.JudgementPosition, TimelineOrigin + TowerAt(round) + leaveAfter);
            }
        }

        /// <summary>远线先向两侧拉开到至少 9 米，触发第一组补丁。末轮在近线之后断开。</summary>
        private void SeparateFarLink(int round, int[] pair)
        {
            for (var side = 0; side < 2; side++)
                Move(pair[side], SimPosition.Ellipse(SidePoint(round, side, 11.5f, 5), 1),
                    TowerAt(round) + 4.5, TowerAt(round) + 10.5, urgent: round < RoundCount - 1);
        }

        /// <summary>前三轮近线比远线晚 1 秒出发，靠近到不足 9 米才断线。保持到下轮出发。</summary>
        private void CloseNearLink(int round, int[] pair)
        {
            for (var side = 0; side < 2; side++)
                Move(pair[side], SimPosition.Ellipse(SidePoint(round, side, 2, -11), 1),
                    TowerAt(round) + 5, TowerAt(round + 1) - 10, urgent: true);
        }

        /// <summary>末轮近线参加三人分摊后回到场中，避开稍后的红蓝毒爆炸。</summary>
        private void ClearLastStack()
        {
            var round = RoundCount - 1;
            var hit = TowerAt(round);
            var blast = (IsRed大圈 ? Actions.严重错误_性能 : Actions.严重错误_下溢).Area;
            var stacks = Members(round, Group.分摊).Select(slot => Scene.Party[slot].Pos).ToArray();
            foreach (var slot in Members(round, Group.近线))
            {
                // 分摊持毒者的 5 米毒爆可能覆盖回中圆的边缘，取点时给网络移动的到达误差留出余量。
                var area = LinkGatherArea(slot);
                Vector2 point;
                do
                {
                    point = area.Sample(MovementRandom);
                }
                while (stacks.Any(stack => blast.IntersectsCircle(point, SimMovementController.NetworkArrivalTolerance, stack)));
                Move(slot, point, hit + 4, hit + 10.5);
            }
        }
    }
}
