using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    [PhaseSelectionOrder(1)]
    internal sealed class 循环程序 : SimPresetBase<Scene>
    {
        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);

        public override int TerritoryId => 1122;
        public override string Name => "P1 循环程序";
        public override string Author => "Codaaaaaa";
        public override DateTime LastUpdated => new DateTime(2026, 12, 17);
        public override PhaseData Phase => Scene.P1;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override int Level => 90;
        public override string Description =>
            "读条时到 Boss 背后集合，点名后 #3 站到最前，接走随机两人身上的起始连线。同号两人按设置里的优先级分高低。\n\n" +
            "踩塔：从正北起顺时针，高优先级踩第一座，低优先级踩第二座。\n" +
            "接线：高优先级站从正北起顺时针第一个无塔的正点，低优先级站从正西起逆时针第一个，离场中 15 米。第 2 轮起从上一轮同优先级的持线人手中接线。\n" +
            "闲人：站较近的有塔正点，离场中 14 米。\n\n" +
            "每轮随机出现两座塔，相隔 90° 或 180°，八个塔位各出现一次。队友只接自己该接的线；玩家走进任何连线都会接走它，该接这根线的队友会回来接。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            // 各位分别对应 MT、ST、H1、H2、D1–D4 的优先级，数值越小越优先。
            Choice(nameof(Priority), "优先级", "23184567",
                ("23184567", "国服打法：H1 MT ST D1-4 H2"),
                ("12345678", "MT ST H1 H2 D1-4"),
                ("34125678", "H1 H2 MT ST D1-4")),
            Choice(nameof(SelfNumber), "自己的点名", 0,
                (0, "随机"), (1, "#1"), (2, "#2"), (3, "#3"), (4, "#4")),
            new CheckBoxOption(nameof(HeadMarks), "头顶标点", false,
                "模拟指挥用触发器给小队标点：每轮踩塔的两人标攻击 1、2，接线的两人标禁止 1、2，高优先级为 1。")
        };

        internal string Priority { get; set; }
        internal int SelfNumber { get; set; }
        internal bool HeadMarks { get; set; }

        private const uint TetherId = 89;
        // AI队友绕线时比 1 米的接线判定多留半米。
        private const float Clearance = 1.5f;
        private static readonly Vector2 Center = new Vector2(100, 100);
        private static readonly double[] TowerSpawns = { 8.2, 17.421, 26.223, 35.31 };
        private static readonly double[] Hits = { 18.203, 27.183, 36.178, 45.14 };
        private static readonly double[] MarkTimes = { 7, 17, 26, 36 };
        private static readonly double End = Hits[3] + 1;
        private static readonly StatusDef[] NumberStatuses = { Statuses.第一目标, Statuses.第二目标, Statuses.第三目标, Statuses.第四目标 };
        private static readonly MarkerType[] MarkTypes = { MarkerType.Attack1, MarkerType.Attack2, MarkerType.Stop1, MarkerType.Stop2 };
        // 八个塔位从正北偏西起顺时针排列，下标除以 2 即所在正点。
        private static readonly Vector2[] TowerSpots =
        {
            new Vector2(97, 88), new Vector2(103, 88), new Vector2(112, 97), new Vector2(112, 103),
            new Vector2(103, 112), new Vector2(97, 112), new Vector2(88, 103), new Vector2(88, 97)
        };
        private static readonly uint[] TowerLayouts = { 9558331, 9558332, 9558333, 9558334, 9558336, 9558337, 9558338, 9558339 };

        // 序号和轮次从 0 起。_pairs 为每个序号的两名队员，高优先级在前，_towers 为每轮的两个塔位。
        private int[] _number;
        private int[][] _pairs, _towers;
        private int[] _holders = Array.Empty<int>();
        private readonly Dictionary<int, EventObject[]> _towerObjects = new Dictionary<int, EventObject[]>();
        private readonly HashSet<int> _litTowers = new HashSet<int>();
        private int _round;

        protected override void OnStart()
        {
            PrepareParty();
            PlaceParty(_ => SimPosition.AnnularSector(Center, 12, 0, 1, 6.Deg()), Center);
            Scene.PrepareP1Omega();
            // 每轮两座塔和两个冲击波各用一个假人。
            Scene.SpawnHelpers(4, new Vector3(Center, 0), Scene.HelperNameId);
            Scheduler.ScheduleAfter(3, StartMechanic, "实体就绪后开始循环程序");
        }

        private void StartMechanic()
        {
            BeginTimeline();
            _number = AssignmentRandom.Draw(new[] { 0, 0, 1, 1, 2, 2, 3, 3 }, Random, Self,
                number => SelfNumber == 0 || number == SelfNumber - 1);
            _pairs = Enumerable.Range(0, 8).OrderBy(slot => Priority[slot]).GroupBy(slot => _number[slot])
                .OrderBy(pair => pair.Key).Select(pair => pair.ToArray()).ToArray();

            // 同为偶数（或奇数）的塔位两两相隔 90° 或 180°，各自打乱后两两配对，再打乱四对的轮次。
            var spots = AssignmentRandom.Draw(new[] { 0, 2, 4, 6 }, Random).Concat(AssignmentRandom.Draw(new[] { 1, 3, 5, 7 }, Random)).ToArray();
            _towers = AssignmentRandom.Draw(new[] { 0, 2, 4, 6 }, Random).Select(i => new[] { spots[i], spots[i + 1] }).ToArray();

            Scene.StartOmegaCombat();
            _host.LogSim("[循环程序] " + string.Join("；", _pairs.Select((pair, number) => $"#{number + 1} {Roles[pair[0]]} {Roles[pair[1]]}")));

            // 没有机制站位时近战会回 Boss 身边，所以每次走位都保持到流程结束。
            MoveAll(slot => Position(slot), 0, End, urgent: true);

            var rounds = Enumerable.Range(0, 4);
            var timeline = new SimTimeline();
            timeline.At(0, () => Scene.Omega.Cast(Actions.循环程序), "循环程序读条");
            timeline.At(4.71, AssignNumbers, "附加序号，#3 靠前");
            timeline.At(TowerSpawns[0], () => Poll(0.1, WatchArena, "检查塔和连线"), "开始检查塔和连线");
            timeline.At(10.025, StartTethers, "随机两人出现连线，第 1 轮走位");
            timeline.At(10.105, () => Scene.Omega.Cast(Actions.冲击波_读条), "冲击波读条");
            timeline.AtEach(rounds, round => TowerSpawns[round], SpawnTowers, round => $"第 {round + 1} 轮塔出现");
            timeline.AtEach(rounds, round => Hits[round], Resolve, round => $"第 {round + 1} 轮塔和冲击波判定");
            timeline.AtEach(rounds.Skip(1), round => Hits[round - 1] + 0.1, MoveParty, round => $"第 {round + 1} 轮走位");
            if (HeadMarks)
                timeline.AtEach(rounds, round => MarkTimes[round], MarkParty, round => $"第 {round + 1} 轮头顶标点");

            timeline.At(End, () =>
            {
                if (Mistakes == 0)
                    MarkCorrect(Scene.Party[Self]);
                _host.LogSim($"[循环程序] 流程结束，共 {Mistakes} 项失误，3 秒后回收模拟实体。");
            }, "循环程序结果提示");
            timeline.At(End + 3, FinishTimeline, "回收循环程序模拟小队");
            QueueFromOrigin(timeline, "开始循环程序时间轴");
        }

        protected override string FormatFailure(MechanicError error) => TimedFailure("循环程序", error);
        protected override void SendFailure(string message, CheckResult result) => WarnWithEcho(message, result);

        private void AssignNumbers()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                var number = _number[slot];
                Scene.Party[slot].SetStatus(NumberStatuses[number], source: Scene.Omega);
                Scene.Party[slot].SetStatus(Statuses.循环程序.Duration(16 + 9 * number), source: Scene.Omega);
                // #3 站到最前，无论起始连线连到谁都能马上接走。高优先级靠东，接线后两根线不会交叉。
                if (number == 2)
                    Move(slot, Center + Polar(5, (Rank(slot) == 0 ? 4.5 : -4.5).Deg()), 7, End, urgent: true);
            }
        }

        private void MarkParty(int round)
        {
            var slots = _pairs[round].Concat(_pairs[LineNumber(round)]).ToArray();
            for (var i = 0; i < 4; i++)
                Scene.Mark(MarkTypes[i], Scene.Party[slots[i]]);
        }

        protected override void OnStop()
        {
            // 切地图后实体已失效，不必再清除。
            if (HeadMarks && Scene.Omega?.IsActive == true)
                foreach (var mark in MarkTypes)
                    Scene.ClearMark(mark);
        }

        private void SpawnTowers(int round)
        {
            for (var i = 0; i < 2; i++)
            {
                var tower = _towers[round][i];
                var order = round * 2 + i;
                // 每座塔由两个物件组成，第一个在有人踩时点亮。
                _towerObjects[tower] = new[] { Spawn(0, 2013245, 0x8, 0x480003), Spawn(1, 2013244, 0x2, 0x400003) };

                EventObject Spawn(int part, uint baseId, ushort timelineState, uint groupState)
                    => Scene.SpawnEObj(new EventObjectSpawnSpec
                    {
                        Index = (byte)(24 + order % 4 * 2 + part),
                        BaseId = baseId,
                        LayoutId = TowerLayouts[tower],
                        EventId = _host.ZoneService.ContentDirectorId,
                        SharedTimelineState = timelineState,
                        SharedGroupState = groupState + ((uint)order << 16),
                        Pos = new Vector3(TowerSpots[tower], 0)
                    });
            }
        }

        private void StartTethers()
        {
            _holders = AssignmentRandom.Draw(Enumerable.Range(0, 8).ToArray(), Random).Take(2).ToArray();
            _host.LogSim("[循环程序] 起始连线：" + string.Join("、", _holders.Select(slot => $"{Roles[slot]}（#{_number[slot] + 1}）")));
            foreach (var slot in _holders)
                Scene.Party[slot].TetherTo(Scene.Omega, TetherId);
            MoveParty(0);
        }

        private bool WatchArena()
        {
            if (_round > 3)
                return false;

            var snapshot = Scene.Snapshot();
            foreach (var tower in _towerObjects)
            {
                var lit = snapshot.AnyInArea(Actions.清除记忆污染.Area, TowerSpots[tower.Key]);
                var lit = snapshot.InArea(Actions.清除记忆污染.Area, TowerSpots[tower.Key]).Any(HasLooper);
                if (lit ? _litTowers.Add(tower.Key) : _litTowers.Remove(tower.Key))
                    tower.Value[0].SetSharedTimelineState((ushort)(lit ? 0x10 : 0x8));
            }

            for (var i = 0; i < _holders.Length; i++)
            {
                var holder = _holders[i];
                var end = snapshot.Get(holder).Position;
                // 玩家可以接走任何线，队友只接自己该接的线。几人都在线上时由离 Boss 最近的接走。
                var taker = snapshot.Nearest(Center, 8).FirstOrDefault(member => !_holders.Contains(member.Slot)
                    && (member.Slot == Self || NextLine(member.Slot) == holder) && OnTether(member.Position, end));
                if (taker.Actor == null)
                    continue;

                Scene.Party[holder].CancelTether();
                taker.Actor.TetherTo(Scene.Omega, TetherId);
                _holders[i] = taker.Slot;
            }
            return true;
        }

        private static bool OnTether(Vector2 point, Vector2 end)
        {
            var line = end - Center;
            var t = Vector2.Dot(point - Center, line) / line.LengthSquared();
            return t > 0 && t < 1 && Distance(point, Center + line * t) < 1;
        }

        private void Resolve(int round)
        {
            var snapshot = Scene.Snapshot();
            var holders = _holders.ToArray();
            _round++;

            var error = MechanicError.Fixed($"第 {round + 1} 轮连线", _pairs[LineNumber(round)], holders);
            if (error.Missing.Count != 0)
                ReportMismatch(error, "自身该接线时没有接到，或接走了别人的线");

            if (round == 3)
            {
                foreach (var holder in holders)
                    Scene.Party[holder].CancelTether();
                _holders = Array.Empty<int>();
            }

            Scene.Omega.Execute(round < 3 ? Actions.冲击波 : Actions.冲击波_末轮);
            foreach (var tower in _towers[round])
                ResolveTower(snapshot, round, tower);
            foreach (var holder in holders)
                ResolveBlast(snapshot, round, holders, holder);
        }

        private void ReportMismatch(MechanicError error, string hint)
            => Report(error.WithAttribution(error.Missing.Concat(error.Extra), hint));

        private void ResolveTower(PartySnapshot snapshot, int round, int tower)
        {
            var name = $"第 {round + 1} 轮{"北东南西"[tower / 2]}塔";
            var expected = _pairs[round].Where(slot => Spot(slot, round, Center) == TowerSpots[tower]).ToArray();
            foreach (var obj in _towerObjects[tower])
                Scene.RemoveEObj(obj);
            _towerObjects.Remove(tower);

            Scene.Run(new PartySnapshot(snapshot.Members.Where(HasLooper)), new AreaCheck(name, Actions.清除记忆污染, TowerSpots[tower])
            {
                FailureSeverity = MechanicFailureSeverity.Warning,
                Rule = members => AreaCheck.CheckPartyAssignment(members, expected),
                Visual = PlayTower,
                Failed = result => ReportMismatch(result.DescribeFailure(name, expected), "自身没有踩自己的塔，或踩了别人的塔")
            });

            void PlayTower(CheckResult result)
            {
                var helper = Scene.NextDummy(result.Center);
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
        }

        private void ResolveBlast(PartySnapshot snapshot, int round, int[] holders, int holder)
        {
            var name = $"第 {round + 1} 轮 {Roles[holder]} 的冲击波";
            var action = Actions.冲击波_连线;
            Scene.Run(snapshot, new AreaCheck(name, action, centerSlot: holder)
            {
                MaxPlayers = 1,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Visual = PlayBlast,
                Failed = ReportBlast
            });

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
                var reference = actual.Select((position, slot) => Spot(slot, round, position)).ToArray();
                var offenders = 宇宙天箭.FindOffenders(actual, reference,
                    positions => holders.All(target => 宇宙天箭.Hits(positions, action.Area, positions[target]).Length == 1));
                Report(result.DescribeFailure(name, new[] { holder }, holder).WithAttribution(offenders, "自身站位让冲击波打到了别人"));
            }
        }

        /// <summary>持线序号依次为 #3、#4、#1、#2。</summary>
        private static int LineNumber(int round) => (round + 2) % 4;
        private int Rank(int slot) => Array.IndexOf(_pairs[_number[slot]], slot);
        private Vector2 Position(int slot) => Scene.Party[slot].Pos;

        /// <summary>塔只认身上还有循环程序的人，踩过塔的人站进去不会点亮，不算踩塔，也不会挨打。</summary>
        private static bool HasLooper(PartyMemberSnapshot member) => member.Actor.HasStatus(Statuses.循环程序);

        /// <summary>本轮的标准站位。闲人有两处可站，取离 from 较近的一处。</summary>
        private Vector2 Spot(int slot, int round, Vector2 from)
        {
            if (_number[slot] == round)
                return TowerSpots[_towers[round].OrderBy(tower => tower).ElementAt(Rank(slot))];
            var directions = _towers[round].Select(tower => tower / 2);
            if (_number[slot] == LineNumber(round))
                return Center + PolarDir4(15, -Enumerable.Range(0, 4).Except(directions).ElementAt(Rank(slot)));
            return directions.Select(direction => Center + PolarDir4(14, -direction))
                .OrderBy(point => Vector2.DistanceSquared(point, from)).First();
        }

        private void MoveParty(int round)
        {
            var lineSpots = _pairs[LineNumber(round)].Select(slot => Spot(slot, round, Center)).ToArray();
            foreach (var slot in Enumerable.Range(0, 8).Where(slot => slot != Self))
            {
                var destination = Spot(slot, round, Position(slot));
                Scene.Party[slot].FollowForMechanic(() => NextPoint(slot, destination, lineSpots), Origin + End);
            }
        }

        /// <summary>移动时反复取下一个点：该接线的去接线，不持线的绕线去站位，不该拿线的等人接走，本轮持线人带线去站位。</summary>
        private SimPosition NextPoint(int slot, Vector2 destination, Vector2[] lineSpots)
        {
            var position = Position(slot);
            if (NextLine(slot) is int line)
            {
                // 离 Boss 4 米处接线，持线人离 Boss 很近时再往里。另一根线压在接线点上时避不开，不算。
                var end = Position(line) - Center;
                var take = Center + end * Math.Min(0.5f, 4 / end.Length());
                var others = _holders.Where(holder => holder != line && _number[holder] != _number[slot]).Select(Position)
                    .Where(other => !NearTether(take, other));
                return Route(position, take, others, Math.Min(3, Distance(take, Center) * 0.9f));
            }

            if (!_holders.Contains(slot))
                return Route(position, destination, _holders.Select(Position).Concat(lineSpots), 5.5f);
            if (_number[slot] != LineNumber(_round))
                return position;

            // 贴着 Boss 转到站位方向再出去。正常最多转半圈，线被接乱后可能要转更多，这时改从西北抄近路。
            var turn = FromNorthwest(destination) - FromNorthwest(position);
            if (Math.Abs(turn) > 225.Deg())
                turn -= Math.Sign(turn) * π2;
            return Math.Abs(turn) < 3.Deg() ? destination
                : Center + Polar(4, Center.HeadingTo(position) + Math.Max(-40.Deg(), Math.Min(40.Deg(), turn)));
        }

        /// <summary>队友本轮要接的线，返回其持线人。低优先级接从西北起逆时针第一根，高优先级接最后一根。</summary>
        private int? NextLine(int slot)
        {
            if (_number[slot] != LineNumber(_round) || _holders.Contains(slot))
                return null;
            var lines = _holders.Where(holder => _number[holder] != _number[slot])
                .OrderBy(holder => FromNorthwest(Position(holder))).Cast<int?>();
            return Rank(slot) == 0 ? lines.LastOrDefault() : lines.FirstOrDefault();
        }

        private static double FromNorthwest(Vector2 point) => Mod(Center.HeadingTo(point) + 135.Deg(), π2);

        /// <summary>绕开连线和场中 inner 米内，返回下一个能直接走到的点，没有路时留在原地。</summary>
        private static Vector2 Route(Vector2 from, Vector2 to, IEnumerable<Vector2> tethers, float inner)
        {
            // 已经在线上或靠近场中时先离开，不再往里走。终点被连线压着时先到线旁边等。
            var ends = tethers.Where(end => !NearTether(from, end)).ToArray();
            inner = Math.Min(inner, Distance(from, Center) - 0.1f);
            var goals = ends.Any(end => NearTether(to, end)) ? Beside(to, Distance(to, Center)) : new[] { to };

            // 绕行点取各线端外侧两点（不出场地）和场中外圈每 30° 一点。
            var detours = ends.SelectMany(end => Beside(end, Math.Min(19, Distance(end, Center) + Clearance + 1)))
                .Concat(Enumerable.Range(0, 12).Select(i => Center + Polar(inner + Clearance, i * 30.Deg())));
            var left = goals.Select(point => (Point: point, Cost: 0d))
                .Concat(detours.Select(point => (Point: point, Cost: double.PositiveInfinity))).ToList();

            // A* 从终点往回找：每次取途经它的总路程最短的点，一样长时取离终点近的。能直接走到它就是答案，否则更新其他点到终点的路程。
            while (left.Any(node => !double.IsInfinity(node.Cost)))
            {
                var next = left.OrderBy(node => node.Cost + Distance(from, node.Point)).ThenBy(node => node.Cost).First();
                if (IsClear(from, next.Point))
                    return next.Point;

                left.Remove(next);
                for (var i = 0; i < left.Count; i++)
                {
                    var (point, cost) = left[i];
                    var detour = next.Cost + Distance(next.Point, point);
                    if (detour < cost && IsClear(next.Point, point))
                        left[i] = (point, detour);
                }
            }
            return from;

            IEnumerable<Vector2> Beside(Vector2 point, float radius)
                => new[] { -8, 8 }.Select(angle => Center + Polar(radius, Center.HeadingTo(point) + angle.Deg()));

            bool IsClear(Vector2 start, Vector2 stop)
            {
                var count = Math.Max(1, (int)Math.Ceiling(Distance(start, stop) * 2));
                return Enumerable.Range(0, count + 1).Select(i => Vector2.Lerp(start, stop, (float)i / count))
                    .All(point => Distance(point, Center) >= inner && !ends.Any(end => NearTether(point, end)));
            }
        }

        private static bool NearTether(Vector2 point, Vector2 end)
        {
            var line = end - Center;
            var t = Math.Max(0, Math.Min(1, Vector2.Dot(point - Center, line) / line.LengthSquared()));
            return Distance(point, Center + line * t) < Clearance;
        }
    }
}
