using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Core;
using Simulant.Core.Environment;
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
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    internal enum ProgramLoopNumber
    {
        [RandomEnum(First, Second, Third, Fourth)]
        Random = -1,
        First, Second, Third, Fourth
    }

    /// <summary>四轮各有两座塔和两根连线，每轮一个序号踩塔，另一个序号接线放冲击波，同号两人按优先级分工。</summary>
    [PhaseSelectionOrder(1.1)]
    internal sealed class P11循环程序 : SimPresetBase<Scene>
    {
        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);

        public override int TerritoryId => 1122;
        public override string Name => "P1 循环程序";
        public override string Author => "Codaaaaaa, 阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 24);
        public override PhaseData Phase => Scene.P1;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override int Level => 90;
        public override string Description =>
            "严格遵守交规：\n开场在正南集合，非接线者在外侧，接线者在场中接线，延迟出圈以免拦路。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            // 按 MT、ST、H1、H2、D1～D4 顺序记录名次，数值越小越优先。
            Choice(nameof(Priority), "同点名优先级", "23184567",
                ("23184567", "国服：H1 MT ST D1–D4 H2"),
                ("12345678", "MT ST H1 H2 D1–D4"),
                ("45183627", "美服：H1 D3 D1 MT ST D2 D4 H2"),
                ("34125678", "H1 H2 MT ST D1–D4")),
            Choice(nameof(SelfNumber), "自身序号", ProgramLoopNumber.Random,
                (ProgramLoopNumber.Random, "随机"),
                (ProgramLoopNumber.First, "1 号"),
                (ProgramLoopNumber.Second, "2 号"),
                (ProgramLoopNumber.Third, "3 号"),
                (ProgramLoopNumber.Fourth, "4 号")),
            new CheckBoxOption(nameof(EqualGroups), "等概率练习高低优先级", true,
                "开启此选项后，会调整全队点名的生成算法，使玩家当前所选职能被分到两组的概率相等。优先级最高和最低的职能不受影响。")
        };

        internal string Priority { get; set; }
        internal ProgramLoopNumber SelfNumber { get; set; }
        internal bool EqualGroups { get; set; }

        // 每轮两座塔和两次冲击波各取一名木人。
        protected override int HelperCount => 4;

        private const double PullLead = 3.00;
        private static readonly double[] TowerSpawns = { 8.16, 17.38, 26.22, 35.42 };
        private static readonly StatusDef[] NumberStatuses = { Statuses.第一目标, Statuses.第二目标, Statuses.第三目标, Statuses.第四目标 };

        // 序号和轮次从 0 起，塔位按 dirN8 编号。每组两人、每轮两塔均按高低优先级排列。
        private int[] _number;
        private int[][] _pairs;
        private int[][] _towers;
        private readonly Dictionary<int, 记忆污染塔> _activeTowers = new Dictionary<int, 记忆污染塔>();

        private int _round;
        private readonly List<SimTether> _tethers = new List<SimTether>();
        internal IEnumerable<int> Holders => _tethers.Select(line => Scene.Party.IndexOf(line.Source));

        protected override string FormatFailure(MechanicError error) => TimedFailure("循环程序", error);

        protected override void OnStart()
        {
            PrepareParty();
            Scene.PrepareP1Omega();
            PositionParty(_ => SimPosition.Rectangle(Center + Polar(13, 0), 2, 0.25f), Center);
            // 进战后保持集合点，避免近战在起读前自行靠近首领。
            MoveAll(slot => Scene.Party[slot].Pos, Now, Now + StartDelay);
            StartCombat(Scene.StartP1Combat, StartMechanic);
        }

        private void StartMechanic()
        {
            BeginTimeline();
            QueueFromOrigin(BuildExercise(), "开始循环程序时间轴");
        }

        private void DrawAssignments()
        {
            var order = AllSlots.OrderBy(slot => Priority[slot]).ToArray();
            _number = AssignmentRandom.Draw(new[] { 0, 0, 1, 1, 2, 2, 3, 3 }, Random, Self,
                number => number == (int)SelfNumber, EqualGroups ? order : null);
            _pairs = order.GroupBy(slot => _number[slot]).OrderBy(pair => pair.Key).Select(pair => pair.ToArray()).ToArray();

            // 同奇偶的塔位两两相隔 90° 或 180°。每组随机配成两对，再打乱四轮顺序。
            var spots = Random.Shuffled(0, 2, 4, 6).Concat(Random.Shuffled(1, 3, 5, 7)).ToArray();
            _towers = Random.Shuffled(0, 2, 4, 6)
                .Select(i => new[] { spots[i], spots[i + 1] }.OrderBy(tower => Mod(-TowerDir4(tower), 4)).ToArray())
                .ToArray();
        }

        internal SimTimeline BuildExercise()
        {
            DrawAssignments();
            var rounds = Enumerable.Range(0, 4);
            var timeline = new SimTimeline();
            timeline.At(0.00, StartCast, "循环程序读条");
            timeline.At(4.72, AssignNumbers, "附加序号，3 号靠前");
            timeline.At(5.98, AutoAttack, "欧米茄第一次普攻");
            timeline.At(6.03, () => Scene.PlayMapEffect(9, 2), "开启北侧隧道");
            timeline.At(9.04, AutoAttack, "欧米茄第二次普攻");
            timeline.At(10.03, StartTethers, "起始连线和第一轮走位");
            timeline.At(10.17, () => Scene.OmegaP1.Cast(Actions.冲击波_读条), "冲击波读条");

            timeline.AtEach(rounds, round => TowerSpawns[round], SpawnTowers, round => $"第 {round + 1} 轮塔出现");
            timeline.AtEach(rounds, round => RoundEnd(round) - 5.00, round => MoveCarriers(round, 5.00), round => $"第 {round + 1} 轮持线人转向");
            timeline.AtEach(rounds, round => RoundEnd(round) - PullLead, round => MoveCarriers(round, PullLead), round => $"第 {round + 1} 轮外拉");
            timeline.AtEach(rounds, RoundEnd, ResolveTethers, round => $"第 {round + 1} 轮冲击波");
            timeline.AtEach(rounds, RoundEnd, round => ResolveTower(round, 0), round => $"第 {round + 1} 轮踩塔");
            timeline.AtEach(rounds.Skip(1), round => RoundEnd(round - 1) + 0.10, MoveParty, round => $"第 {round + 1} 轮走位");
            timeline.At(RoundEnd(3) + 1.00, Complete, "循环程序结束");
            return timeline;

            void StartCast()
            {
                var groups = _pairs.Select((pair, number) => $"#{number + 1} {Roles[pair[0]]} {Roles[pair[1]]}");
                _host.LogSim("[循环程序] " + string.Join("；", groups));
                MoveAll(slot => Position(slot), 0.00, RoundEnd(0));
                Scene.OmegaP1.Cast(Actions.循环程序);
                Scheduler.ScheduleAfter(Actions.循环程序.CastTime, CheckStack, "检查循环程序集合站位");
            }

            void CheckStack()
            {
                if (Math.Abs(Position(Self).X - Center.X) > 1)
                    GameChat.SendEcho("<se.11> 开场请严格集合（中轴线 1 米内）。");
            }

            void StartTethers()
            {
                var holders = Random.Shuffled(AllSlots).Take(2).ToArray();
                ConnectTethers(holders);
                var targets = holders.Select(slot => $"{Roles[slot]}（#{_number[slot] + 1}）");
                _host.LogSim("[循环程序] 起始连线：" + string.Join("、", targets));
                MoveParty(0);
            }
        }

        private static double RoundEnd(int round) => 18.17 + 9.00 * round;

        private void AutoAttack() => Scene.OmegaP1.Execute(Actions.AutoAttack_P1, Scene.OmegaP1.GetPartyEnmityOrder()[0]);

        private void AssignNumbers()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                var number = _number[slot];
                Scene.Party[slot].SetStatus(Statuses.循环程序.Duration(16.00f + 9.00f * number));
                Scene.Party[slot].SetStatus(NumberStatuses[number]);

                // 3 号在人群前方接线，高优先级靠东。
                if (number == 2)
                    Move(slot, Center + Polar(5, (Rank(slot) == 0 ? 4.5 : -4.5).Deg()), 7.00, RoundEnd(0));
            }
        }

        /// <summary>塔所属的正点，每个正点两侧各有一个塔位。</summary>
        private static int TowerDir4(int dirN8) => (dirN8 + 1) / 2 % 4;

        /// <summary>塔位离场中向前 12 米，偶数在所属正点的逆时针侧 3 米，奇数在顺时针侧 3 米。</summary>
        private static Vector2 TowerPosition(int dirN8)
            => Center + new Vector2(dirN8 % 2 == 0 ? -3 : 3, -12).RotateDir(TowerDir4(dirN8), 4);

        private void SpawnTowers(int round)
        {
            for (var i = 0; i < 2; i++)
            {
                var tower = _towers[round][i];
                // 下一轮的塔在本轮消失前出现，两组物件交替使用 24～31 号槽。
                var firstIndex = 24 + round % 2 * 4 + i * 2;
                _activeTowers[tower] = new 记忆污染塔(this, firstIndex, TowerPosition(tower), isDouble: false);
            }
        }

        private void ResolveTower(int round, int index)
        {
            var tower = _towers[round][index];
            var name = $"第 {round + 1} 轮{"北西南东"[TowerDir4(tower)]}塔";
            var expected = _pairs[round][index];
            var active = _activeTowers[tower];
            active.Remove();
            _activeTowers.Remove(tower);

            // 第一座塔结算并移除状态后，再读取第二座塔的踩塔资格。漏塔时仍按完整小队结算。
            var snapshot = Scene.Snapshot();
            var loopers = new PartySnapshot(snapshot.Members.Where(member => member.Actor.HasStatus(Statuses.循环程序)));
            var check = new AreaCheck(name, Actions.清除记忆污染, active.Position)
            {
                FailureSeverity = MechanicFailureSeverity.Warning,
                Visual = PlayTower
            }.RequireSlots(expected).ReportTo(this);
            if (index == 0)
                check.Resolved = _ => ResolveTower(round, 1);
            Scene.Run(loopers, check);

            void PlayTower(CheckResult result)
            {
                var helper = Scene.NextDummy(result.Center);
                if (result.Participants.Count == 0)
                {
                    helper.Execute(Actions.引爆记忆污染, snapshot: snapshot);
                    return;
                }

                helper.Execute(Actions.清除记忆污染, result: result);
                foreach (var member in result.Participants)
                {
                    member.Actor.RemoveStatus(NumberStatuses[_number[member.Slot]]);
                    member.Actor.RemoveStatus(Statuses.循环程序);
                    ApplyDoom(member.Actor, helper);
                }
            }
        }

        /// <summary>持线序号依次为 #3、#4、#1、#2。</summary>
        private static int LineNumber(int round) => (round + 2) % 4;

        /// <summary>线从队员连向欧米茄。公共轮询负责转移起点，转移后再按本轮序号检查接线人。</summary>
        internal void ConnectTethers(IEnumerable<int> holders)
        {
            foreach (var slot in holders)
                _tethers.Add(Scene.Party[slot].TetherTo(Scene.OmegaP1, 89)
                    .AllowPickup(TetherEnd.Source, onTransfer: OnTransfer));

            void OnTransfer(SimTether _, SimActor previous, SimActor current)
            {
                var former = Scene.Party.IndexOf(previous);
                var taker = Scene.Party.IndexOf(current);
                var number = LineNumber(_round);
                if (_number[taker] != number || _number[former] == number)
                    FailPickup(MechanicError.Rule($"第 {_round + 1} 轮接线", new[] { taker },
                        $"{Roles[taker]} 接走了 {Roles[former]} 的线，本轮应由 {number + 1} 号接线，已接好的线不能再转移。"));

                MoveMember(former);
                MoveMember(taker);
            }
        }

        private void FailPickup(MechanicError error)
        {
            // 团灭后保留当前连线，收尾期间不再交接。
            foreach (var line in _tethers)
                line.DisablePickup();
            Fail(error);
        }

        internal void CancelTethers()
        {
            foreach (var line in _tethers)
                line.Cancel();
            _tethers.Clear();
        }

        private void ResolveTethers(int round)
        {
            var holders = Holders.ToArray();
            var expected = _pairs[LineNumber(round)];
            var error = MechanicError.Fixed($"第 {round + 1} 轮连线（{LineNumber(round) + 1} 号接线）", expected, holders);
            if (error.Missing.Count != 0 && !Scheduler.HasFailed)
                FailPickup(error);

            // 前三轮保留原线供下一组接取。末轮消线后仍按消线前的持线人放圈。
            if (round == 3)
                CancelTethers();

            Scene.OmegaP1.Execute(round < 3 ? Actions.冲击波 : Actions.冲击波_末轮);
            foreach (var holder in holders)
                Scene.Run(Blast(round, holder));
        }

        private AreaCheck Blast(int round, int holder)
        {
            var name = $"第 {round + 1} 轮 {Roles[holder]} 的冲击波";
            var action = Actions.冲击波_连线;
            return new AreaCheck(name, action, centerSlot: holder)
            {
                FailureSeverity = MechanicFailureSeverity.Warning,
                Visual = PlayBlast
            }.RequireSlots(holder).ReportTo(this, holder);

            void PlayBlast(CheckResult result)
            {
                var heading = (float)Center.HeadingTo(result.Center);
                var helper = Scene.NextDummy(Center, heading);
                helper.Execute(action, Scene.Party[holder], heading, result: result);
                foreach (var actor in result.HitActors)
                    ApplyDoom(actor, helper);
            }
        }

        /// <summary>踩塔与冲击波共用破灭之印，11 秒内第二次受击时由本次施法者施加死亡宣告。</summary>
        internal static void ApplyDoom(SimActor actor, SimActor source)
        {
            if (actor.HasStatus(Statuses.破灭之印_贰))
            {
                actor.RemoveStatus(Statuses.破灭之印_贰);
                actor.SetStatus(Statuses.死亡宣告, source: source);
            }
            else
                actor.SetStatus(Statuses.破灭之印_贰, 1, source);
        }

        private int Rank(int slot) => Array.IndexOf(_pairs[_number[slot]], slot);

        private Vector2 Position(int slot) => Scene.Party[slot].Pos;

        private SimPosition Spot(int slot, int round, Vector2 from)
        {
            if (_number[slot] == LineNumber(round))
            {
                var freeDir4 = Enumerable.Range(0, 4).Select(dir4 => Mod(-dir4, 4))
                    .Except(_towers[round].Select(TowerDir4)).ElementAt(Rank(slot));
                return SimPosition.AnnularSector(Center, 14, freeDir4.Dir4ToRad(), 1, 5.Deg());
            }

            // 踩塔：塔内贴着横纵中轴线的圆形区域
            if (_number[slot] == round)
            {
                var tower = _towers[round][Rank(slot)];
                var offset = new Vector2(tower % 2 == 0 ? -1.08f : 1.08f, -12);
                return SimPosition.Ellipse(Center + offset.RotateDir(TowerDir4(tower), 4), 0.98f);
            }

            // 闲人：就近选有塔的正点
            var hasLooper = Scene.Party[slot].HasStatus(Statuses.循环程序);
            var radius = hasLooper ? 13.14 : 12.50;
            var nearestDir4 = _towers[round].Select(TowerDir4)
                .OrderBy(dir4 => Vector2.DistanceSquared(from, Center + PolarDir4(radius, dir4))).First();
            var point = Center + PolarDir4(radius, nearestDir4);

            // 循环程序已解除：正点随意站
            if (!hasLooper)
                return SimPosition.Ellipse(point, 2);

            // 仍有循环程序：在两座塔和近战范围所夹的曲边三角内
            return SimPosition.AnnularSector(point, 0.88f, nearestDir4.Dir4ToRad(), 0.88f, 35.70.Deg());
        }

        private void MoveParty(int round)
        {
            if (Scheduler.HasFailed)
                return;

            _round = round;
            foreach (var slot in AllSlots)
                MoveMember(slot);

            // 首轮南北塔东西拉线/后三轮塔任意情况时，检查是否玩家提前拉线。
            if (round > 0 || _towers[round].All(tower => TowerDir4(tower) % 2 == 0))
                Poll(0.10, () => WatchCarrier(round), "检查提前拉线");
        }

        /// <summary>只提醒本轮已接线的本人，跳过还在等待接线的上轮持线人。提醒一次后停止本轮检查。</summary>
        private bool WatchCarrier(int round)
        {
            var remaining = RoundEnd(round) - Now;
            if (Scheduler.HasFailed || remaining <= 4.00)
                return false;

            var limit = remaining > 6.00 ? 9 : 12;
            if (Holders.Contains(Self) && _number[Self] == LineNumber(round) && Distance(Position(Self), Center) > limit)
            {
                GameChat.SendEcho("接线后请保持靠近，避免出去拦路 <se.11>");
                return false;
            }
            return true;
        }

        private void MoveMember(int slot)
        {
            if (slot == Self)
                return;

            var from = Position(slot);
            var end = RoundEnd(_round);
            if (NextLine(slot) is int holder)
                MoveToLine(slot, holder, from, end);
            else if (_number[slot] == LineNumber(_round))
                Carry(slot, end - Now);
            else if (Holders.Contains(slot))
            {
                // 开场随机持线人原地等。后续各轮沿上轮放圈的实际方向退到 9.5 米等待接线。
                if (_round > 0)
                {
                    Center.MoveTowards(from, 9.50f, out _, out var wait);
                    Move(slot, wait, RoundEnd(_round - 1) + 2.00, end);
                }
            }
            else
            {
                var to = Spot(slot, _round, from).Sample(Random);
                var until = TimelineOrigin + end;
                Scene.Party[slot].MoveForMechanic(to, AroundBoss(from, to), until - 2.00, until, urgent: false);
            }
        }

        /// <summary>沿短弧绕开等待接线的队员。途经点距场中 10.5～11 米，每段至多 30°，相邻途经点间的弦也在 10 米外。</summary>
        private Vector2[] AroundBoss(Vector2 from, Vector2 to)
        {
            var start = Center.HeadingTo(from);
            var turn = start.RelAngleTo(Center.HeadingTo(to));
            var steps = Math.Max(1, (int)Math.Ceiling(Math.Abs(turn) / 30.Deg()));
            var radius = 10.50 + 0.50 * Random.NextDouble();
            return Enumerable.Range(0, steps + 1).Select(i => Center + Polar(radius, start + turn * i / steps)).ToArray();
        }

        private void MoveToLine(int slot, int holder, Vector2 from, double end)
        {
            var startDir4 = Center.HeadingTo(from).RadToDir4();
            var lineDir4 = Center.HeadingTo(Position(holder)).RadToDir4();
            Vector2? via = null;
            if (Mod(lineDir4 - startDir4, 4) == 2)
            {
                // 对面接线时先从没有另一根线的一侧绕过场中，途经点只选一次。
                var other = Holders.First(otherSlot => otherSlot != holder);
                var otherDir4 = Center.HeadingTo(Position(other)).RadToDir4();
                var viaDir4 = Mod(startDir4 + 1, 4) == otherDir4 ? startDir4 - 1 : startDir4 + 1;
                via = SimPosition.AnnularSector(Center, 3, viaDir4.Dir4ToRad(), 0.5f, 5.Deg()).Sample(Random);
            }

            Scene.Party[slot].FollowForMechanic(NextPoint, TimelineOrigin + end);

            SimPosition NextPoint()
            {
                if (via is Vector2 point)
                {
                    if (Distance(Position(slot), point) > SimMovementController.NetworkArrivalTolerance)
                        return point;
                    via = null;
                }

                // 跟随持线人的实时方向，接到线后由转移回调安排下一段走位。
                return SimPosition.Ellipse(Center + Polar(5, Center.HeadingTo(Position(holder))), 0.40f);
            }
        }

        private void MoveCarriers(int round, double remaining)
        {
            if (Scheduler.HasFailed)
                return;

            foreach (var slot in _pairs[LineNumber(round)])
                if (slot != Self && Holders.Contains(slot))
                    Carry(slot, remaining);
        }

        /// <summary>接线后先回场中让路，倒数 5 秒向拉线方向走到距场中 5 米处，倒数 3 秒开始外拉。</summary>
        private void Carry(int slot, double remaining)
        {
            var end = RoundEnd(_round);
            if (remaining > 5.00)
            {
                Move(slot, SimPosition.Ellipse(Center, 2), end - 5.00, end);
                return;
            }

            var spot = Spot(slot, _round, Position(slot));
            if (remaining > PullLead)
            {
                var stage = SimPosition.AnnularSector(Center, 5, spot.Heading, 0.5f, 5.Deg());
                Move(slot, stage, end - PullLead, end);
            }
            else
                Move(slot, spot, end, end);
        }

        /// <summary>从西北起逆时针，低优先级接第一根，高优先级接最后一根。</summary>
        private int? NextLine(int slot)
        {
            if (_number[slot] != LineNumber(_round) || Holders.Contains(slot))
                return null;
            var lines = Holders.Where(holder => _number[holder] != _number[slot])
                .OrderBy(holder => Mod(Center.HeadingTo(Position(holder)) - 1.Dir8ToRad(), π2));
            return Rank(slot) == 0 ? lines.Last() : lines.First();
        }
    }
}
