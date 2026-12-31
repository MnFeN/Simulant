using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Timeline;
using System;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    internal sealed partial class P32二运
    {
        private static readonly SimPosition HoleStandby = SimPosition.Ellipse(Center, 1.5f);

        private Vector2[] HolePositions(HoleRound round)
        {
            // 四个正点打乱后取前三个生成外洞，剩下的是缺口
            // 先数有线的黑洞，再从同一方向起数无线黑洞
            var outerDir4 = Random.Shuffled(0, 1, 2, 3);
            int startDir8;
            switch (HoleOrder)
            {
                case HoleSort.HolesClockwise:
                case HoleSort.HolesCounterclockwise:
                    startDir8 = 2 * outerDir4[3];
                    break;
                case HoleSort.BossClockwise:
                case HoleSort.BossCounterclockwise:
                    startDir8 = _kefkaDir8[round.Index] + 4;
                    break;
                default:
                    startDir8 = 0;
                    break;
            }

            var clockwise = HoleOrder == HoleSort.HolesClockwise || HoleOrder == HoleSort.BossClockwise ||
                HoleOrder == HoleSort.NorthClockwise;
            var outer = outerDir4.Take(3)
                .Select((dir4, i) => (Dir4: dir4, Active: round.Numbers[0][i] != 0))
                .OrderByDescending(p => p.Active)
                .ThenBy(p => Mod((startDir8 - 2 * p.Dir4) * (clockwise ? 1 : -1), 8))
                .Select(p => Center + PolarDir4(17, p.Dir4));

            var directions = Enumerable.Range(0, 4);
            return outer.Concat(directions.Select(i => Center + PolarDir16(13.5, 4 * i + round.MiddleDir16)))
                .Concat(directions.Select(i => Center + PolarDir8(9, 2 * i + round.InnerDir8))).ToArray();
        }

        private void BuildHoleMovement(SimTimeline timeline)
        {
            // 先在内圈汇合，为持线者让出沿径向接线的空间。
            timeline.At(36.18, () => MoveAll(HoleStandby, (37.9, 38.5), 50.6, straight: true), "第一轮黑洞回中");
            timeline.At(66.40, () => MoveAll(HoleStandby, (68.2, 68.8), 84.1, straight: true), "第二轮黑洞回中");
            timeline.At(98.0, () => MoveAll(HoleStandby, (99.9, 101.2), 118.25, straight: true), "第三轮黑洞回中");
            timeline.At(134.15, () => MoveAll(HoleStandby, (135.9, 136.4), 148.5, straight: true), "第四轮黑洞回中");
        }

        private void MoveForWave(HoleRound round, int beat)
        {
            var numbers = round.Numbers[beat];
            var final = round.Index == 3 && beat == 1;
            for (var hole = 0; hole < 3; hole++)
            {
                var previous = beat == 0 ? 0 : round.Numbers[beat - 1][hole];
                var number = numbers[hole];
                if (previous == number)
                    continue;

                if (number == 0)
                {
                    Move(_order[previous - 1], HoleStandby, round.Hits[beat - 1] + 1.6,
                        round.Hits.Last() + 0.1, straight: true);
                    continue;
                }

                if (previous != 0)
                    PassHole(round, hole, _order[previous - 1], _order[number - 1]);

                // 同拍共用出发时段，各自选起跑时刻。第三轮出洞前人群已回中。
                var source = hole;
                var delay = (beat == 0 && round.Index != 2 ? 1.8 : 1.1) + (MovementRandom.NextDouble() - 0.5) * 0.5;
                Scheduler.ScheduleRelativeToNode(delay, () => TakeHole(round, beat, source), $"黑洞 {number} 号接线");
            }

            if (final)
                Scheduler.ScheduleRelativeToNode(3.3, DodgeLastBeam, "八号单独引线，其余人在直条另一侧集合");

            void DodgeLastBeam()
            {
                var side = LastWaveSide(round.Positions[2]);
                var party = SimPosition.Ellipse(Center - 10.2f * side, 1);
                foreach (var slot in AllSlots)
                    if (slot != _order[7])
                        Move(slot, party, (146.6, 147.6), 148.5, straight: true);
            }
        }

        private void PassHole(HoleRound round, int hole, int slot, int receiver)
        {
            if (slot == Self)
                return;

            // 沿原引导方向向场中收 1 米，接手者实际拿到线后才回中。
            var actor = Scene.Party[slot];
            var point = actor.Pos;
            var wait = point + Polar(1, point.HeadingTo(Center));
            actor.FollowForMechanic(() => round.Targets[hole] == receiver ? HoleStandby : wait,
                TimelineOrigin + round.Hits.Last());
        }

        private void TakeHole(HoleRound round, int beat, int hole)
        {
            var slot = _order[round.Numbers[beat][hole] - 1];
            if (slot == Self)
                return;

            var actor = Scene.Party[slot];
            var source = round.Positions[hole];
            var last = beat;
            while (last + 1 < round.Numbers.Length && round.Numbers[last + 1][hole] == round.Numbers[beat][hole])
                last++;

            // 四正时顺时针偏 71.5°，四斜时偏 80°（留出接线空间），末拍单独避开直条。
            var final = round.Index == 3 && beat == 1;
            var axis = Center.HeadingTo(source);
            var turn = round.InnerDir8 == 0 ? 71.5 : 80;
            var side = final ? LastWaveSide(source) : UnitVector(axis - turn.Deg());
            var bait = final
                ? SimPosition.Ellipse(Center + 10.2f * side, 1)
                : SimPosition.Ellipse(Center + 6.5f * side, 0.5f);
            const float pickupRadius = 4;
            var pickup = Center + Polar(pickupRadius, axis);
            var relay = beat > 0 && round.Numbers[beat - 1][hole] != 0;
            var hit = round.Hits[beat];
            var pullAt = TimelineOrigin + hit - (relay ? 2 : 2.3 + 0.7 * MovementRandom.NextDouble());
            // 跟随期间约每 0.1 秒更新目的地。尚未接到自己的线时，按当前持线人的判定位置动态截线。
            actor.FollowForMechanic(Intercept, TimelineOrigin + round.Hits[last]);
            if (relay)
                Scheduler.Schedule(pullAt, PullRelay, "黑洞接力后拉线");

            void PullRelay()
            {
                // 已接线者在判定前 0.5–2 秒到位，给走位轮询和坐标同步留 0.3 秒。
                // 尚未接到时继续追线，转手后直接就位。
                if (round.Targets[hole] == slot)
                    Move(slot, bait, (hit - 2, hit - 0.8), round.Hits[last], straight: true);
            }

            SimPosition Intercept()
            {
                var holder = round.Targets[hole];
                if (holder != slot)
                {
                    // 若身上还带着分配顺序更靠前的线，先直奔自己外洞方向距中 4 米的待机点。
                    // 等前序队员截走那根线再追自己的线，避免互相带线时两人追着对方跑。
                    var carried = Array.IndexOf(round.Targets, slot);
                    if (carried >= 0 && carried < hole)
                        return pickup;

                    var target = Scene.Party[holder].JudgementPosition;
                    if (!relay)
                    {
                        // 初次截线点取持线人到外洞连线的 4/17 处。持线人在场中时，截线点正好距中 4 米。
                        var point = Vector2.Lerp(source, target, (17 - pickupRadius) / 17);
                        if (Distance(point, Center) <= 6.5)
                            return point;
                    }

                    // 初次截线点距中超过 6.5 米或中途换人时，改为沿线瞄准持线人身前 2.5 米。
                    // 进入接线范围就可能提前转手，给两人留约 2 米间距。
                    var near = target + Polar(2.5, target.HeadingTo(source));
                    // 内洞距中 9 米，留出 2 米碰撞半径和 0.2 米余量。
                    var offset = (near - Center).RotateDir(-round.InnerDir8, 8);
                    var limit = new Vector2(6.8f);
                    return Center + Vector2.Clamp(offset, -limit, limit).RotateDir(round.InnerDir8, 8);
                }

                // 接力先停在截线处，最后两秒再拉向引导点。
                if (relay)
                    return Scheduler.ElapsedSeconds < pullAt ? actor.Pos : bait;

                // 初次接线在判定前 2.3–3 秒开始拉线。提前接到的先在距中 4 米处待机。
                // 若仍带着其他线，等多余的线被截走再去引导点。
                if (Scheduler.ElapsedSeconds < pullAt || round.Targets.Count(target => target == slot) > 1)
                    return pickup;

                // 末拍需要穿过内圈，进入两洞之间的空隙后直接向外跑。
                if (final && Math.Abs(Vector2.Dot(actor.Pos - Center, new Vector2(-side.Y, side.X))) > 1.5f)
                    return Center + side * 4;
                return bait;
            }
        }

        private Vector2 LastWaveSide(Vector2 source)
        {
            // 从外洞同侧的四个空隙选一个能避开宽 16 米直条的点。两组反向走，均不横穿接线。
            var normal = UnitVector(_kefkaDir8[4].Dir8ToRad() + π / 2);
            return new[] { -3, -1, 3, 1 }.Select(step => UnitVector(Center.HeadingTo(source) + step * π / 8))
                .First(side => Math.Abs(Vector2.Dot(side, normal)) > 0.9);
        }
    }
}
