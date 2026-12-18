using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Core.Entity;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Scene;
using static Simulant.Simulation.SimPresetBase;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Mechanics
{
    /// <summary>四轮各有两座塔和两根连线，每轮一个序号踩塔，另一个序号接线放冲击波，同号两人按优先级分工。</summary>
    internal sealed class 循环程序
    {
        private const uint TetherId = 89;
        // AI队友绕线时比 1 米的接线判定多留半米。
        private const float Clearance = 1.5f;
        private static readonly double[] TowerSpawns = { 8.2, 17.421, 26.223, 35.31 };
        private static readonly double[] Hits = { 18.203, 27.183, 36.178, 45.14 };
        internal static readonly double End = Hits[3] + 1;
        private static readonly StatusDef[] NumberStatuses = { Statuses.第一目标, Statuses.第二目标, Statuses.第三目标, Statuses.第四目标 };
        // 塔和无塔的正点都从正北起顺时针分配，高优先级取靠前的。
        private static readonly int[] Dir4Priority = { 0, 3, 2, 1 };

        private readonly SimPresetBase<Scene> _preset;
        private Scene Scene => _preset.Scene;
        // 序号和轮次从 0 起，塔位按 dirN8 编号。_pairs 为每个序号的两名队员，高优先级在前，_towers 为每轮的两个塔位，_towerBySlot 为每人要踩的塔位。
        private readonly int[] _number, _towerBySlot;
        private readonly int[][] _pairs, _towers;
        private int[] _holders = Array.Empty<int>();
        // 队友带线时是否顺时针转，每次接到线时重新定。
        private readonly bool?[] _clockwise = new bool?[8];
        private readonly Dictionary<int, EventObject[]> _towerObjects = new Dictionary<int, EventObject[]>();
        private readonly HashSet<int> _litTowers = new HashSet<int>();
        // _round 随走位指令切换，_stolenRound 为玩家最近一次抢线的轮次。
        private int _round;
        private int? _stolenRound;

        private 循环程序(SimPresetBase<Scene> preset, string priority, int selfNumber)
        {
            _preset = preset;
            var random = preset.Random;
            _number = AssignmentRandom.Draw(new[] { 0, 0, 1, 1, 2, 2, 3, 3 }, random, preset.Self,
                number => selfNumber == 0 || number == selfNumber - 1);
            _pairs = AllSlots.OrderBy(slot => priority[slot]).GroupBy(slot => _number[slot])
                .OrderBy(pair => pair.Key).Select(pair => pair.ToArray()).ToArray();

            // 同为偶数（或奇数）的塔位两两相隔 90° 或 180°，各自打乱后两两配对，再打乱四对的轮次。
            var spots = AssignmentRandom.Draw(new[] { 0, 2, 4, 6 }, random).Concat(AssignmentRandom.Draw(new[] { 1, 3, 5, 7 }, random)).ToArray();
            _towers = AssignmentRandom.Draw(new[] { 0, 2, 4, 6 }, random).Select(i => new[] { spots[i], spots[i + 1] }).ToArray();
            _towerBySlot = AllSlots.Select(slot => _towers[_number[slot]]
                .OrderBy(tower => Array.IndexOf(Dir4Priority, TowerDir4(tower))).ElementAt(Rank(slot))).ToArray();
        }

        internal static SimTimeline Build(SimPresetBase<Scene> preset, string priority, int selfNumber = 0)
        {
            var program = new 循环程序(preset, priority, selfNumber);
            var rounds = Enumerable.Range(0, 4);
            var timeline = new SimTimeline();
            timeline.At(0, program.StartCast, "循环程序读条");
            timeline.At(4.71, program.AssignNumbers, "附加序号，#3 靠前");
            timeline.At(TowerSpawns[0], () => preset.Poll(0.1, program.WatchArena, "检查塔和连线"), "开始检查塔和连线");
            timeline.At(10.025, program.StartTethers, "随机两人出现连线，第 1 轮走位");
            timeline.At(10.105, () => preset.Scene.Omega.Cast(Actions.冲击波_读条), "冲击波读条");
            timeline.AtEach(rounds, round => TowerSpawns[round], program.SpawnTowers, round => $"第 {round + 1} 轮塔出现");
            timeline.AtEach(rounds, round => Hits[round], program.Resolve, round => $"第 {round + 1} 轮塔和冲击波判定");
            return timeline;
        }

        private void StartCast()
        {
            Scene.LogSim("[循环程序] " + string.Join("；", _pairs.Select((pair, number) => $"#{number + 1} {Roles[pair[0]]} {Roles[pair[1]]}")));
            // 没有机制站位时近战会回 Boss 身边，所以每次走位都保持到本轮判定。
            _preset.MoveAll(slot => Position(slot), 0, Hits[0], urgent: true);
            Scene.Omega.Cast(Actions.循环程序);
        }

        private void AssignNumbers()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                var number = _number[slot];
                Scene.Party[slot].SetStatus(NumberStatuses[number], source: Scene.Omega);
                Scene.Party[slot].SetStatus(Statuses.循环程序.Duration(16 + 9 * number), source: Scene.Omega);
                // #3 站到最前，无论起始连线连到谁都能马上接走。高优先级靠东，接线后两根线不会交叉。
                if (number == 2)
                    _preset.Move(slot, Center + Polar(5, (Rank(slot) == 0 ? 4.5 : -4.5).Deg()), 7, Hits[0], urgent: true);
            }
        }

        private void SpawnTowers(int round)
        {
            for (var i = 0; i < 2; i++)
            {
                var tower = _towers[round][i];
                var first = 24 + (round * 2 + i) % 4 * 2;
                // 每座塔由两个物件组成，第一个在有人踩时点亮。
                _towerObjects[tower] = new[] { Spawn(first, 2013245, 0x8), Spawn(first + 1, 2013244, 0x2) };

                EventObject Spawn(int index, uint baseId, ushort timelineState)
                    => Scene.SpawnEObj(new EventObjectSpawnSpec
                    {
                        Index = (byte)index,
                        BaseId = baseId,
                        SharedTimelineState = timelineState,
                        Pos = new Vector3(TowerPosition(tower), 0)
                    });
            }
        }

        private void StartTethers()
        {
            _holders = AssignmentRandom.Draw(AllSlots, _preset.Random).Take(2).ToArray();
            Scene.LogSim("[循环程序] 起始连线：" + string.Join("、", _holders.Select(slot => $"{Roles[slot]}（#{_number[slot] + 1}）")));
            foreach (var slot in _holders)
                Scene.Party[slot].TetherTo(Scene.Omega, TetherId);
            MoveParty(0);
        }

        private bool WatchArena()
        {
            if (_preset.Now >= Hits[3])
                return false;

            var snapshot = Scene.Snapshot();
            foreach (var tower in _towerObjects)
            {
                var lit = snapshot.InArea(Actions.清除记忆污染.Area, TowerPosition(tower.Key)).Any(HasLooper);
                if (lit ? _litTowers.Add(tower.Key) : _litTowers.Remove(tower.Key))
                    tower.Value[0].SetSharedTimelineState((ushort)(lit ? 0x10 : 0x8));
            }
            UpdateTethers(snapshot, _round);
            return true;
        }

        /// <summary>按快照里的站位换线。轮询和判定共用，上次轮询之后才接到的线在判定时也算数。</summary>
        private void UpdateTethers(PartySnapshot snapshot, int round)
        {
            for (var i = 0; i < _holders.Length; i++)
            {
                var holder = _holders[i];
                var end = snapshot.Get(holder).Position;
                // 玩家可以接走任何线，队友只接自己该接的线。几人都在线上时由离 Boss 最近的接走。
                var taker = snapshot.Nearest(Center, 8).FirstOrDefault(member => !_holders.Contains(member.Slot) && OnTether(member.Position, end)
                    && (member.Slot == _preset.Self || NextLine(member.Slot, round, slot => snapshot.Get(slot).Position) == holder));
                if (taker.Actor == null)
                    continue;

                Scene.Party[holder].CancelTether();
                taker.Actor.TetherTo(Scene.Omega, TetherId);
                _holders[i] = taker.Slot;
                _clockwise[taker.Slot] = null;
                // 本轮不该接线，或接走了正确持线人的线，都是抢线，队友不会这样做。
                if (_number[taker.Slot] != LineNumber(round) || _number[holder] == LineNumber(round))
                    _stolenRound = round;
            }
        }

        private void Resolve(int round)
        {
            var snapshot = Scene.Snapshot();
            UpdateTethers(snapshot, round);
            var holders = _holders.ToArray();

            var error = MechanicError.Fixed($"第 {round + 1} 轮连线", _pairs[LineNumber(round)], holders);
            if (error.Missing.Count != 0)
                ReportSelf(error, _stolenRound == round, "自身接走了别人的线");

            if (round == 3)
            {
                foreach (var holder in holders)
                    Scene.Party[holder].CancelTether();
                _holders = Array.Empty<int>();
            }

            Scene.Omega.Execute(round < 3 ? Actions.冲击波 : Actions.冲击波_末轮);
            var loopers = new PartySnapshot(snapshot.Members.Where(HasLooper));
            Scene.Run(snapshot, _towers[round].Select(tower => ResolveTower(snapshot, loopers, round, tower))
                .Concat(holders.Select(holder => ResolveBlast(snapshot, round, holder))));
            if (round < 3)
                MoveParty(round + 1);
        }

        /// <summary>队友只照分工走，出错都是被牵连的，所以只在确认是玩家的错时画叉，否则只报名单。</summary>
        private void ReportSelf(MechanicError error, bool responsible, string hint = null)
            => _preset.Report(responsible ? error.WithAttribution(new[] { _preset.Self }, hint) : error);

        private AreaCheck ResolveTower(PartySnapshot snapshot, PartySnapshot loopers, int round, int tower)
        {
            var name = $"第 {round + 1} 轮{"北西南东"[TowerDir4(tower)]}塔";
            var expected = AllSlots.Where(slot => _towerBySlot[slot] == tower).ToArray();
            foreach (var obj in _towerObjects[tower])
                Scene.RemoveEObj(obj);
            _towerObjects.Remove(tower);

            return new AreaCheck(name, Actions.清除记忆污染, TowerPosition(tower))
            {
                LockedSnapshot = loopers,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Visual = PlayTower,
                Failed = ReportTower
            }.RequireSlots(expected);

            void PlayTower(CheckResult result)
            {
                var helper = Scene.NextDummy(result.Center);
                // 漏塔的爆炸打全队，包括已经没有循环程序的人。
                if (result.Participants.Count == 0)
                    helper.Execute(Actions.引爆记忆污染, snapshot: snapshot);
                else
                    result.Apply(helper, Actions.清除记忆污染);

                foreach (var member in result.Participants)
                {
                    member.Actor.RemoveStatus(NumberStatuses[_number[member.Slot]], Scene.Omega);
                    member.Actor.RemoveStatus(Statuses.循环程序, Scene.Omega);
                    member.Actor.SetStatus(Statuses.破灭之印_贰, 1, helper);
                }
            }

            void ReportTower(CheckResult result)
            {
                var error = result.DescribeFailure(name, expected);
                var hasLooper = result.Snapshot.Members.Any(member => member.Slot == _preset.Self);
                ReportSelf(error, error.IsMismatch(_preset.Self), hasLooper ? null : "自身踩过别的塔，已经没有循环程序");
            }
        }

        private AreaCheck ResolveBlast(PartySnapshot snapshot, int round, int holder)
        {
            var name = $"第 {round + 1} 轮 {Roles[holder]} 的冲击波";
            var action = Actions.冲击波_连线;
            return new AreaCheck(name, action, centerSlot: holder)
            {
                MaxPlayers = 1,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Visual = PlayBlast,
                Failed = ReportBlast
            };

            void PlayBlast(CheckResult result)
            {
                var heading = (float)Center.HeadingTo(result.Center);
                var helper = Scene.NextDummy(Center, heading);
                result.Apply(helper, action, Scene.Party[holder], heading);
                foreach (var actor in result.HitActors)
                {
                    actor.SetStatus(Statuses.破灭之印_贰, 1, helper);
                    actor.SetStatus(Statuses.体力衰减, source: helper);
                }
            }

            void ReportBlast(CheckResult result)
            {
                var actual = snapshot.Members.Select(member => member.Position).ToArray();
                var reference = actual.Select((position, slot) => Spot(slot, round, position).Midpoint()).ToArray();
                var offenders = Scene.FindOffenders(actual, reference,
                    positions => Scene.Hits(positions, action.Area, positions[holder]).Length == 1);
                _preset.Report(result.DescribeFailure(name, new[] { holder }, holder)
                    .WithAttribution(offenders.Where(slot => slot == _preset.Self && result.Contains(slot))));
            }
        }

        /// <summary>持线序号依次为 #3、#4、#1、#2。</summary>
        private static int LineNumber(int round) => (round + 2) % 4;
        private int Rank(int slot) => Array.IndexOf(_pairs[_number[slot]], slot);
        private Vector2 Position(int slot) => Scene.Party[slot].Pos;

        /// <summary>塔所属的正点，每个正点两侧各有一个塔位。</summary>
        private static int TowerDir4(int dirN8) => (dirN8 + 1) / 2 % 4;

        /// <summary>塔位离场中向前 12 米，偶数在所属正点的逆时针侧 3 米，奇数在顺时针侧 3 米。</summary>
        private static Vector2 TowerPosition(int dirN8)
            => Center + new Vector2(dirN8 % 2 == 0 ? -3 : 3, -12).RotateDir(TowerDir4(dirN8), 4);

        /// <summary>塔只认身上还有循环程序的人。</summary>
        private static bool HasLooper(PartyMemberSnapshot member) => member.Actor.HasStatus(Statuses.循环程序);

        /// <summary>点在线段上的投影位置（起点处为 0，终点处为 1）和到线段的最短距离，超出两端时算到端点。</summary>
        private static (float Ratio, float Distance) ProjectToSegment(Vector2 point, Vector2 start, Vector2 end)
        {
            var line = end - start;
            var ratio = line == Vector2.Zero ? 0 : Vector2.Dot(point - start, line) / line.LengthSquared();
            return (ratio, Distance(point, start + line * Math.Max(0, Math.Min(1, ratio))));
        }

        /// <summary>线段 ab 和 cd 的最短距离，相交时为 0，否则最近处总有一方是端点。</summary>
        private static float SegmentDistance(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            return Side(a, b, c) * Side(a, b, d) < 0 && Side(c, d, a) * Side(c, d, b) < 0 ? 0
                : Math.Min(Math.Min(ToSegment(a, c, d), ToSegment(b, c, d)), Math.Min(ToSegment(c, a, b), ToSegment(d, a, b)));

            double Side(Vector2 start, Vector2 end, Vector2 point) => (point - start).Project(start.HeadingTo(end)).Right;
            float ToSegment(Vector2 point, Vector2 start, Vector2 end) => ProjectToSegment(point, start, end).Distance;
        }

        private static bool OnTether(Vector2 point, Vector2 end)
        {
            var (ratio, distance) = ProjectToSegment(point, Center, end);
            return ratio > 0 && ratio < 1 && distance < 1;
        }

        private static bool NearTether(Vector2 point, Vector2 end) => ProjectToSegment(point, Center, end).Distance < Clearance;

        /// <summary>本轮的站位区域。闲人站在塔的另一侧，有两处可站，取离 from 较近的一处。</summary>
        private SimPosition Spot(int slot, int round, Vector2 from)
        {
            // 区域内任取一点，踩塔的人离持线人至少 15.2 米，闲人离塔心至少 4 米。
            if (_number[slot] == round)
                return SimPosition.Ellipse(TowerPosition(_towerBySlot[slot]), 1.4f);
            if (_number[slot] == LineNumber(round))
            {
                var dir4 = Dir4Priority.Except(_towers[round].Select(TowerDir4)).ElementAt(Rank(slot));
                return SimPosition.AnnularSector(Center, 15.5f, dir4.Dir4ToRad(), 0.5f, 2.Deg());
            }
            return _towers[round].Select(tower => SimPosition.AnnularSector(Center, 15,
                    TowerDir4(tower).Dir4ToRad() + (tower % 2 == 0 ? -6 : 6).Deg(), 1, 4.Deg()))
                .OrderBy(area => Vector2.DistanceSquared(area.Midpoint(), from)).First();
        }

        private void MoveParty(int round)
        {
            _round = round;
            var destinations = AllSlots.Select(slot => Spot(slot, round, Position(slot)).Sample(_preset.Random)).ToArray();
            var lineSpots = _pairs[LineNumber(round)].Select(slot => destinations[slot]).ToArray();
            foreach (var slot in AllSlots.Where(slot => slot != _preset.Self))
                Scene.Party[slot].FollowForMechanic(() => NextPoint(slot, round, destinations[slot], lineSpots), _preset.TimelineOrigin + Hits[round]);
        }

        /// <summary>移动时反复取下一个点：该接线的去接线，不持线的绕线去站位，不该拿线的等人接走，本轮持线人带线去站位。</summary>
        private SimPosition NextPoint(int slot, int round, Vector2 destination, Vector2[] lineSpots)
        {
            var position = Position(slot);
            if (NextLine(slot, round, Position) is int line)
            {
                // 离 Boss 4 米处接线，持线人离 Boss 很近时再往里。另一根线压在接线点上时避不开，不算。
                var end = Position(line) - Center;
                var take = Center + end * Math.Min(0.5f, 4 / end.Length());
                var others = _holders.Where(holder => holder != line && _number[holder] != _number[slot]).Select(Position)
                    .Where(other => !NearTether(take, other));
                return Route(position, take, others, Math.Min(3, Distance(take, Center) * 0.9f));
            }

            // 线将要拉到的位置也绕开，已经站在旁边时不算。
            if (!_holders.Contains(slot))
                return Route(position, destination, _holders.Select(Position).Concat(lineSpots.Where(end => !NearTether(position, end))), 5.5f);
            if (_number[slot] != LineNumber(round))
                return position;

            // 贴着 Boss 转到站位方向再出去。正常最多转半圈，线被接乱后可能要转更多，这时改从西北抄近路。方向在接到线时定好，中途不换。
            var turn = FromNorthwest(destination) - FromNorthwest(position);
            if (_clockwise[slot] == null)
                _clockwise[slot] = Math.Abs(turn) > 225.Deg() ? turn > 0 : turn < 0;
            turn = Mod(turn, π2, _clockwise[slot] == true ? -270.Deg() : -90.Deg());
            return Math.Abs(turn) < 3.Deg() ? destination
                : Center + Polar(4, Center.HeadingTo(position) + Math.Max(-40.Deg(), Math.Min(40.Deg(), turn)));
        }

        /// <summary>队友本轮要接的线，返回其持线人。低优先级接从西北起逆时针第一根，高优先级接最后一根。</summary>
        private int? NextLine(int slot, int round, Func<int, Vector2> position)
        {
            if (_number[slot] != LineNumber(round) || _holders.Contains(slot))
                return null;
            var lines = _holders.Where(holder => _number[holder] != _number[slot])
                .OrderBy(holder => FromNorthwest(position(holder))).Cast<int?>();
            return Rank(slot) == 0 ? lines.LastOrDefault() : lines.FirstOrDefault();
        }

        private static double FromNorthwest(Vector2 point) => Mod(Center.HeadingTo(point) - 1.Dir8ToRad(), π2);

        /// <summary>绕开连线和场中 inner 米内，返回下一个能直接走到的点，没有路时留在原地。</summary>
        private static Vector2 Route(Vector2 from, Vector2 to, IEnumerable<Vector2> tethers, float inner)
        {
            // 停在途经点时会差这么多，绕线时多留一点，免得再出发时被线挡住。
            const float slack = SimMovementController.NetworkArrivalTolerance;
            var ends = tethers.ToArray();
            // 终点被连线压着时，先在线旁离终点近的一侧等。
            var goal = ends.Where(end => NearTether(to, end)).SelectMany(end => Beside(end, Distance(to, Center)))
                .Where(point => !ends.Any(end => NearTether(point, end))).OrderBy(point => Distance(point, to)).DefaultIfEmpty(to).First();

            var detours = ends.SelectMany(end => Beside(end, Math.Min(19, Distance(end, Center) + Clearance + 1)))
                .Concat(Enumerable.Range(0, 12).Select(dir12 => Center + PolarDir12(inner + Clearance, dir12 + 6)));
            var left = new[] { (Point: goal, Cost: 0d) }
                .Concat(detours.Select(point => (Point: point, Cost: double.PositiveInfinity))).ToList();

            // A* 从终点往回找：每次取途经它的总路程最短的点，一样长时取离终点近的。能直接走到它就是答案，否则更新其他点到终点的路程。
            while (left.Any(node => !double.IsInfinity(node.Cost)))
            {
                var next = left.OrderBy(node => node.Cost + Distance(from, node.Point)).ThenBy(node => node.Cost).First();
                if (IsClear(from, next.Point, slack))
                    return next.Point;

                left.Remove(next);
                for (var i = 0; i < left.Count; i++)
                {
                    var (point, cost) = left[i];
                    var detour = next.Cost + Distance(next.Point, point);
                    if (detour < cost && IsClear(point, next.Point))
                        left[i] = (point, detour);
                }
            }
            return from;

            IEnumerable<Vector2> Beside(Vector2 point, float radius)
                => new[] { -1, 1 }.Select(side => Center + new Vector2(side * (Clearance + slack), radius).Rotate(Center.HeadingTo(point)));

            // 出发时已经离得更近的，只要不再靠近。
            bool IsClear(Vector2 start, Vector2 stop, float margin = 0)
                => ProjectToSegment(Center, start, stop).Distance >= Math.Min(inner, Distance(start, Center)) - margin
                    && ends.All(end => SegmentDistance(start, stop, Center, end)
                        >= Math.Min(Clearance, ProjectToSegment(start, Center, end).Distance) - margin);
        }
    }
}
