using Simulant.Content.U7a.Abilities;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
using static Simulant.Utils.Maths.Angles;

namespace Simulant.Content.U7a.Presets
{
    internal enum RelativitySolution
    {
        CN, CNHTDH, NA
    }

    internal enum RelativityDebuff
    {
        // 全随机随八人合法点名一起生成，各职能的短火、长火概率不同。
        Random = -1,
        Ice, ShortFire, MediumFire, LongFire
    }

    [PhaseSelectionOrder(3.1)]
    internal sealed class P31时间压缩绝 : U7aPreset
    {
        protected override void PrepareBosses(Action<SimActor> ready) => Eden.PrepareOracle(ready);

        public override string Name => "P3-1 时间压缩·绝";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 16);
        public override PhaseData Phase => Scene.P3;
        public override string Description => "";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            U7aExerciseOptions.Player(),
            new ComboBoxOption<RelativitySolution>(nameof(Solution), "攻略解法", RelativitySolution.CN, new Map<RelativitySolution>
            {
                [RelativitySolution.CN] = "国服",
                [RelativitySolution.CNHTDH] = "国服（但改为 HTDH 优先级）",
                [RelativitySolution.NA] = "美服"
            }),
            new ComboBoxOption<RelativityDebuff>(nameof(Initial), "初始点名", RelativityDebuff.Random, new Map<RelativityDebuff>
            {
                [RelativityDebuff.Random] = "随机", 
                [RelativityDebuff.Ice] = "冰", 
                [RelativityDebuff.ShortFire] = "短火",
                [RelativityDebuff.MediumFire] = "中火", 
                [RelativityDebuff.LongFire] = "长火"
            }),
            U7aExerciseOptions.Direction(nameof(NorthDirection), "相对北"),
            U7aExerciseOptions.FastOpeningOption()
        };

        [SimOption] public RelativitySolution Solution { get; set; }
        [SimOption] public RelativityDebuff Initial { get; set; }
        [SimOption] public ExerciseDirection NorthDirection { get; set; }
        [SimOption] public bool FastOpening { get; set; }
        protected override double OpeningAdvance => FastOpening ? 8.7 : 0;
        private readonly SimActor[] _hourglasses = new SimActor[8];
        private readonly ReturnPoint[] _returnPoints = new ReturnPoint[8];

        protected override void PrepareExercise() => AssignPositions(Self, Initial, Solution, NorthDirection, Random);

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () => Map(0x28, 0x20), "切换时间压缩地板");
            timeline.At(0, () => Eden.Oracle.Cast(ActionId.时间压缩ꞏ绝, target: Eden.Oracle, castTime: FastOpening ? 1 : 9.7f), "时间压缩·绝读条");
            timeline.At(10.74, Assign, "时间压缩点名");
            timeline.At(10.774, () =>
            {
                // 无名状态 2459 单独控制头顶计时图标，不随回返状态的切换而移除。
                for (var i = 0; i < 8; i++)
                    Status(i, StatusId.延迟咏唱_计时, 42);
            }, "显示回返头顶计时图标");
            timeline.At(10.81, () => HourglassMaps(2), "八方沙漏场地预兆");
            timeline.At(18.78, () => HourglassMaps(0x20), "沙漏场地效果进入等待阶段");
            timeline.At(11.22, SpawnHourglasses, "生成八座沙漏");
            timeline.At(14.06, () => Eden.Oracle.Cast(ActionId.限速, target: Eden.Oracle), "限速读条");
            timeline.At(19.53, () =>
            {
                for (var direction = 0; direction < 8; direction++)
                    if (HourglassWave(direction) != 1)
                        _hourglasses[direction].CancelTether();
            }, "取消沙漏加减速连线");
            timeline.At(19.63, () =>
            {
                for (var i = 0; i < 8; i++)
                    if (HourglassWave(i) != 1)
                        _hourglasses[i].ExecuteActionEffect(HourglassWave(i) == 0 ? ActionId.神速 : ActionId.减速, _hourglasses[i]);
            }, "沙漏加减速演出");

            double FireAt(int round) => 21.853 + 10.010 * round;
            var casts = new[] { 22.95, 32.94, 43.90 };
            var hits = new[] { 26.94, 36.94, 47.90 };
            for (var round = 0; round < 3; round++)
            {
                var wave = round;
                timeline.At(FireAt(round), () => ResolveFire(wave), $"第 {round + 1} 次火与分摊");
                timeline.At(FireAt(round) + 0.2, () => MoveAll(i => Between(i, wave), hits[wave] - 0.65, hits[wave] + 0.15), "引导激光或记录回返");
                timeline.At(20.798 + 5.005 * round, () => HourglassMaps(0x80, wave), "沙漏就绪场地效果");
                timeline.At(casts[round] - 0.13, () =>
                {
                    for (var direction = 0; direction < 8; direction++)
                        if (HourglassWave(direction) == wave)
                        {
                            var actor = _hourglasses[direction];
                            Map(HourglassMapSlot(direction), 0x200);
                            actor.SetStatus(StatusId.沙漏_旋转, 0, (ushort)(Spins[direction] < 0 ? 0x15C : 0x10D));
                        }
                }, "沙漏旋转方向与读条");
                timeline.At(casts[round], () =>
                {
                    for (var direction = 0; direction < 8; direction++)
                        if (HourglassWave(direction) == wave)
                            _hourglasses[direction].Cast(ActionId.罪熔毁_读条, target: _hourglasses[direction], castTime: 3.7f);
                }, "沙漏罪熔毁读条");
                timeline.At(new[] { 26.85, 36.81, 47.88 }[round], () =>
                {
                    // 2970 是常驻旋转标记，按回放的移除包主动结束。
                    for (var direction = 0; direction < 8; direction++)
                        if (HourglassWave(direction) == wave)
                            _hourglasses[direction].RemoveStatus(StatusId.沙漏_旋转);
                }, "移除沙漏旋转方向标记");
                timeline.At(hits[round], () => LockLasers(wave), "锁定最近玩家并引导激光");
                // 第一段之后固定等两秒，再让下一轮分散者穿出；不检测激光是否已经离开。
                if (round < 2)
                    timeline.At(hits[round] + 2.05, () => MoveAll(i => FirePosition(i, wave + 1), FireAt(wave + 1) - 0.45, FireAt(wave + 1) + 0.1, true), "等待激光转过后再出去分散");
            }

            timeline.At(26.77, () => RecordReturn(true), "第一组记录回返位置");
            timeline.At(36.73, () => RecordReturn(false), "第二组记录回返位置");
            timeline.At(50.74, () =>
            {
                for (var i = 0; i < 8; i++)
                {
                    Status(i, StatusId.眩晕, 4);
                    if (i != Self)
                        Eden.Party[i].FaceNetwork(Heading(_returnPoints[i].GroundPosition - Center));
                }
            }, "回返眩晕并调整假队友朝向");
            timeline.At(51.73, () =>
            {
                for (var i = 0; i < 8; i++)
                {
                    ClearStatus(i, StatusId.回返);
                    _returnPoints[i].Return(Eden.Party[i]);
                }
            }, "带动画返回记录点");
            timeline.At(52.708, () =>
            {
                for (var i = 0; i < 8; i++)
                    ClearStatus(i, StatusId.延迟咏唱_计时);
            }, "移除回返头顶计时图标");
            timeline.At(53.88, ResolveRewinds, "回返后的分散、分摊和石化");
            timeline.At(54.74, () =>
            {
                MoveAll(_ => Spot(Center, 1), 57.0, 58.2, true);
                Eden.Oracle.Cast(ActionId.破盾一击_读条, executeOnFinish: false);
            }, "眩晕结束，破盾一击读条");
            timeline.At(57.78, () => Eden.Oracle.ExecuteActionEffect(ActionId.破盾一击_读条, Eden.Oracle), "破盾一击读条结束演出");
            timeline.At(58.15, () => Run(Stack("破盾一击八人分摊", Random.Next(8), 8, Enumerable.Range(0, 8), ActionId.破盾一击_结算)), "破盾一击判定");
            timeline.At(59, Complete, "完成时间压缩练习");
            timeline.At(61.23, () =>
            {
                HourglassMaps(8);
                foreach (var hourglass in _hourglasses)
                    Eden.EntityManager.SetEnemyListVisibility(hourglass, false);
            }, "沙漏退场");
            return timeline;
        }

        private void Assign()
        {
            for (var i = 0; i < 8; i++)
            {
                var kind = Kind(Codes[i]);
                Status(i, kind == 0 ? StatusId.延迟咏唱黑暗冰封 : StatusId.延迟咏唱黑暗爆炎, kind == 0 ? 21.1f : kind * 10 + 1.1f);
                Status(i, StatusId.延迟咏唱回返_时间压缩, EarlyReturn(i) ? 16 : 26);
                Status(i, Gaze(i) ? StatusId.延迟咏唱暗影之眼 : Water(i) ? StatusId.延迟咏唱黑暗狂水 : StatusId.延迟咏唱暗炎喷发, 43.1f);
            }
            for (var wave = 0; wave < 3; wave++)
                Status(StackTargets[wave], StatusId.延迟咏唱黑暗神圣, 11.1f + wave * 10);
            MoveAll(i => FirePosition(i, 0), 20.7, 22.05);
        }

        private void SpawnHourglasses()
        {
            var actorReady = SimScene.WhenAllActorsReady(_hourglasses.Length, () =>
                Scheduler.Schedule(Math.Max(Origin + 13.98, Scheduler.ElapsedSeconds), TetherHourglasses, "沙漏加减速连线"));
            for (var i = 0; i < _hourglasses.Length; i++)
            {
                var slot = i;
                var position = Hourglass(i);
                Eden.EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = 17832,
                    BNpcNameId = 9825,
                    LayoutId = 0xA55C00,
                    Level = 100,
                    MaxHealthPoints = 188300,
                    Pos = new Vector3(position, 0),
                    Heading = Heading(Center - position),
                    Targetable = false,
                    EnemyListVisibility = true
                }, actor =>
                {
                    _hourglasses[slot] = actor;
                    actorReady();
                });
            }
        }

        private void HourglassMaps(ushort state, int? wave = null)
        {
            for (var direction = 0; direction < 8; direction++)
                if (!wave.HasValue || HourglassWave(direction) == wave.Value)
                    Map(HourglassMapSlot(direction), state);
        }

        private void TetherHourglasses()
        {
            for (var i = 0; i < 8; i++)
                if (HourglassWave(i) != 1)
                    _hourglasses[i].TetherTo(Eden.Oracle, HourglassWave(i) == 0 ? 134u : 133u);
        }

        private void ResolveFire(int wave)
        {
            var mechanics = new List<SimMechanic>();
            for (var i = 0; i < 8; i++)
            {
                if (HasFire(i, wave))
                {
                    ClearStatus(i, StatusId.延迟咏唱黑暗爆炎);
                    mechanics.Add(Spread($"{Roles[i]}的黑暗爆炎", i, ActionId.黑暗爆炎));
                }
                else if (wave == 1 && Kind(Codes[i]) == 0)
                {
                    ClearStatus(i, StatusId.延迟咏唱黑暗冰封);
                    var target = i;
                    mechanics.Add(new AreaMechanic("黑暗冰封月环", ActionArea.Donut(4, 12), centerSlot: target)
                    {
                        MaxPlayers = 0,
                        Visual = result => TargetEffect(target, ActionId.黑暗冰封, target, result.HitActors),
                        Failed = result => Report(result.DescribeFailure("黑暗冰封月环", Array.Empty<int>())
                            .WithAttribution(result.Participants.Select(p => p.Slot)), result)
                    });
                }
            }
            var stack = StackTargets[wave];
            ClearStatus(stack, StatusId.延迟咏唱黑暗神圣);
            mechanics.Add(Stack($"第{wave + 1}轮黑暗神圣", stack, 5,
                Enumerable.Range(0, 8).Where(i => !HasFire(i, wave)), ActionId.黑暗神圣));
            Run(mechanics);
        }

        private void LockLasers(int wave)
        {
            var snapshot = PartySnapshot.Capture(Eden.Party);
            var directions = Enumerable.Range(0, 8).Where(i => HourglassWave(i) == wave).ToArray();
            var headings = new float[8];
            var firstLasers = new List<SimMechanic>();
            foreach (var direction in directions)
            {
                var center = Hourglass(direction);
                var target = snapshot.Nearest(center).Value;
                var heading = Heading(target.Position - center);
                var outward = North + Deg(direction * 45);
                var angle = ToDegrees(Math.Abs(Math.Atan2(Math.Sin(heading - outward), Math.Cos(heading - outward))));
                if (target.Slot == Self && angle < 70)
                    Report(MechanicError.Rule("激光引导", new[] { Self },
                        FormattableString.Invariant($"自身激光引导过于偏向场外（{angle:0}°），应控制在 80° 附近。"))
                        .WithAttribution(new[] { Self }));
                var first = Avoid("沙漏初始激光", ActionId.罪熔毁_初始, center, direction, ActionArea.Rectangle(60, 5), heading);
                first.LockedSnapshot = snapshot;
                first.MaxPlayers = 1;
                first.Failed = result => Report(result.DescribeFailure("沙漏初始激光", new[] { target.Slot }, target.Slot)
                    .WithAttribution(target.Slot == Self || result.Participants.Any(p => p.Slot == Self)
                        ? new[] { Self } : Array.Empty<int>(), "可能是自身站歪了"), result);
                firstLasers.Add(first);
                headings[direction] = heading;
                if (wave == 2)
                    Move(target.Slot, LastLaserRetreat(direction), 49.0, 54.74, true);
                else
                    Move(target.Slot, Spot(Center, 0.7f), Now + 1.75, Now + 4.7, true);
            }

            // 同一轮先播放全部激光，再报告失败，避免第一道出错就取消其余演出。
            Run(firstLasers);
            for (var step = 1; step <= 9; step++)
            {
                var rotationStep = step;
                Scheduler.ScheduleAfter(2.1 + (step - 1) * 1.067, () =>
                {
                    var lasers = directions.Select(direction => Avoid("沙漏旋转激光", ActionId.罪熔毁_旋转, Hourglass(direction), direction,
                        ActionArea.Rectangle(50, 5), headings[direction] + (float)Deg(Spins[direction] * rotationStep * 15)));
                    Run(lasers);
                }, "旋转激光判定");
            }
        }

        private void RecordReturn(bool early)
        {
            for (var i = 0; i < 8; i++)
                if (EarlyReturn(i) == early)
                {
                    _returnPoints[i] = new ReturnPoint(Eden.Party[i]);
                    ClearStatus(i, StatusId.延迟咏唱回返_时间压缩);
                    Status(i, StatusId.回返, early ? 24 : 14);
                    _returnPoints[i].ShowTo(Eden.Party[Self]);
                }
        }

        private void ResolveRewinds()
        {
            var mechanics = new List<SimMechanic>();
            for (var i = 0; i < 8; i++)
            {
                var target = i;
                if (Gaze(i))
                {
                    ClearStatus(i, StatusId.延迟咏唱暗影之眼);
                    var gaze = new AreaMechanic(Roles[i] + "的暗影之眼", ActionArea.Circle(100), centerSlot: target)
                    {
                        Visual = result => TargetEffect(target, ActionId.暗影之眼, target, result.HitActors),
                        Check = members => members.Any(p => p.Slot != target && FacingGaze(p.Actor, p.Position, Eden.Party[target].JudgementPosition))
                            ? "面前 90° 范围内存在石化源。" : null,
                        Failed = result => Report(MechanicError.Rule("暗影之眼", result.Participants.Where(p => p.Slot != target &&
                            FacingGaze(p.Actor, p.Position, result.Center)).Select(p => p.Slot), result.Reason)
                            .WithAttribution(result.Participants.Where(p => p.Slot != target && FacingGaze(p.Actor, p.Position, result.Center)).Select(p => p.Slot)), result)
                    };
                    mechanics.Add(gaze);
                }
                else if (Water(i))
                    mechanics.Add(DarkWaterStack("回返黑暗狂水", i, Enumerable.Range(0, 8).Where(s => Gaze(s) || Water(s))));
                else
                {
                    ClearStatus(i, StatusId.延迟咏唱暗炎喷发);
                    mechanics.Add(Spread(Roles[i] + "的回返暗炎喷发", i));
                }
            }
            Run(mechanics);
        }

        internal static bool FacingGaze(SimActor actor, Vector2 position, Vector2 source)
            => ActionArea.Cone(100, 90).Contains(source, position, actor.JudgementHeading);

        internal int[] Codes;
        internal int[] Spins;
        internal double North;
        internal int[] StackTargets;
        private RelativitySolution _solution;

        internal void AssignPositions(int self, RelativityDebuff debuff, RelativitySolution solution, ExerciseDirection north, Random random)
        {
            _solution = solution;
            var initial = (int)debuff;
            North = Math.PI + Deg((int)north.ResolveRandom(random) * 45);
            var iceOnSupport = initial == 0 ? self < 4 : initial == 1 && self < 4 ? false :
                initial == 3 && self >= 4 ? true : random.Next(2) == 0;
            Codes = iceOnSupport ? new[] { 1, 2, 3, 3, 5, 5, 7, 8 } : new[] { 0, 2, 3, 3, 5, 5, 7, 9 };
            for (var start = 0; start < 8; start += 4)
            {
                var constrainSelf = initial >= 0 && self >= start && self < start + 4;
                var group = AssignmentRandom.Draw(Codes.Skip(start).Take(4).ToArray(), random,
                    constrainSelf ? self - start : -1, constrainSelf ? (Predicate<int>)(code => Kind(code) == initial) : null);
                Array.Copy(group, 0, Codes, start, 4);
            }
            var priority = solution == RelativitySolution.CNHTDH ? new[] { 2, 0, 1, 4, 5, 6, 7, 3 } :
                solution == RelativitySolution.NA ? new[] { 1, 0, 2, 3, 5, 4, 6, 7 } : Enumerable.Range(0, 8).ToArray();
            Codes[priority.Last(i => Codes[i] == 3)] = 4;
            Codes[priority.Last(i => Codes[i] == 5)] = 6;
            Spins = Enumerable.Range(0, 8).Select(_ => random.Next(2) == 0 ? -1 : 1).ToArray();
            StackTargets = new int[3];
            for (var round = 0; round < 3; round++)
                StackTargets[round] = Enumerable.Range(0, 8).Where(i => !HasFire(i, round) && !StackTargets.Take(round).Contains(i))
                    .OrderBy(_ => random.Next()).First();
        }

        internal static int Kind(int code) => code == 1 || code == 9 ? 0 : code == 0 || code == 5 || code == 6 ? 1 : code == 2 || code == 7 ? 2 : 3;
        internal bool HasFire(int slot, int round) => Kind(Codes[slot]) == round + 1;
        internal bool EarlyReturn(int slot) => Codes[slot] != 3 && Codes[slot] != 4 && Codes[slot] != 8 && Codes[slot] != 9;
        internal bool Water(int slot) => Codes[slot] == 7;
        internal bool Gaze(int slot) => !EarlyReturn(slot);
        internal int DirectionIndex(int slot)
        {
            var directions = _solution == RelativitySolution.NA ? new[] { 4, 4, 6, 3, 5, 1, 7, 2, 0, 0 } : new[] { 4, 4, 2, 3, 5, 1, 7, 6, 0, 0 };
            return directions[Codes[slot]];
        }

        internal double Angle(int slot) => North + Deg(DirectionIndex(slot) * 45);
        internal Vector2 Hourglass(int direction) => Center + 9.5f * Direction(North + Deg(direction * 45));
        internal SimPosition LastLaserRetreat(int direction)
            => SimPosition.Ellipse(Center + 7 * Direction(North + Deg(direction * 45)), 0.5f);
        internal static int HourglassWave(int direction) => direction == 0 || direction == 3 || direction == 5 ? 0 :
            direction == 1 || direction == 4 || direction == 7 ? 1 : 2;
        internal uint HourglassMapSlot(int direction)
        {
            var absolute = (int)Math.Round(ToDegrees(North - Math.PI) / 45) + direction;
            return (uint)(0x1A + (8 - absolute % 8) % 8);
        }

        internal int LaserWave(int slot) => new[] { 1, 1, 2, 0, 0, 1, 1, 2, 0, 0 }[Codes[slot]];

        internal Vector2 LaserPoint(int slot)
        {
            var direction = DirectionIndex(slot);
            return Hourglass(direction) + Direction(Angle(slot) - Deg(Spins[direction] * 60));
        }

        internal SimPosition FirePosition(int slot, int round) => SimPosition.Ellipse(
            Center + (HasFire(slot, round) ? 13.5f : 0.7f) * Direction(Angle(slot)), HasFire(slot, round) ? 0.6f : 0.35f);

        internal SimPosition Between(int slot, int wave)
        {
            if (LaserWave(slot) == wave)
                return SimPosition.Ellipse(LaserPoint(slot), 0);
            var radius = wave == 0 ? (EarlyReturn(slot) && !Water(slot) ? 8.5f : 1f) : wave == 1 ? 1f : -1f;
            return SimPosition.Ellipse(Center + radius * Direction(Angle(slot)), radius > 2 ? 0.2f : 0.25f);
        }
    }
}
