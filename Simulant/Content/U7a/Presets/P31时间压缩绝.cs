using Simulant.Content.U7a.EntityDefs;
using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.StatusDefs;
using Simulant.Content.U7a.Entities;
using Simulant.Content.U7a.Mechanics;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
using static Simulant.Utils.Maths;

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
        protected override void PrepareBosses() => Scene.PrepareOracle();

        public override string Name => "P3-1 时间压缩·绝";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 16);
        public override PhaseData Phase => Scene.P3;
        public override string Description => null;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(Solution), "攻略解法", RelativitySolution.CN,
                (RelativitySolution.CN, "国服"),
                (RelativitySolution.CNHTDH, "国服（但改为 HTDH 优先级）"),
                (RelativitySolution.NA, "美服")),
            Choice(nameof(Initial), "初始点名", RelativityDebuff.Random,
                (RelativityDebuff.Random, "随机"),
                (RelativityDebuff.Ice, "冰"),
                (RelativityDebuff.ShortFire, "短火"),
                (RelativityDebuff.MediumFire, "中火"),
                (RelativityDebuff.LongFire, "长火")),
            U7aExerciseOptions.Direction(nameof(NorthDirection), "相对北"),
            U7aExerciseOptions.FastOpeningOption()
        };

        public RelativitySolution Solution { get; set; }
        public RelativityDebuff Initial { get; set; }
        public ExerciseDirection NorthDirection { get; set; }
        public bool FastOpening { get; set; }
        protected override int HelperCount => 11;
        protected override double OpeningLeadIn => FastOpening ? -8.7 : 0;
        private readonly SimActor[] _hourglasses = new SimActor[8];
        private readonly ReturnPoint[] _returnPoints = new ReturnPoint[8];

        protected override void PrepareExercise() => AssignPositions(Self, Initial, Solution, NorthDirection, Random);

        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            Solution = options.Read(nameof(Solution), RelativitySolution.CN);
            Initial = RelativityDebuff.Random;
            NorthDirection = ExerciseDirection.Random;
            PrepareExercise();
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = BuildOpening();
            timeline.At(0, BuildMechanic());
            timeline.At(59, Complete, "完成时间压缩练习");
            return timeline;
        }

        internal SimTimeline BuildOpening()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () => ShowDialogue(12, Scene.OracleP3), "ShowDialogue 暗之巫女：过去……现在……未来……");
            timeline.At(0, () => Scene.PlayMapEffect(0x28, 0x20), "切换时间压缩地板");
            return timeline;
        }

        internal SimTimeline BuildMechanic()
        {
            var timeline = new SimTimeline();
            var opening = Actions.时间压缩ꞏ绝;
            if (FastOpening)
                opening = opening.Duration(1);
            timeline.At(0, () => Scene.OracleP3.Cast(opening)
                .OnHit(_ => Scene.SystemLogMessage(0x2997)), "时间压缩·绝读条");
            timeline.At(4.94, () => ShowDialogue(13, Scene.OracleP3), "ShowDialogue 暗之巫女：无限的可能性，将在一点汇聚！");
            timeline.At(10.74, Assign, "时间压缩点名");
            timeline.At(10.774, () =>
            {
                // 无名状态 2459 单独控制头顶计时图标，不随回返状态的切换而移除。
                for (var i = 0; i < 8; i++)
                    Scene.Party[i].SetStatus(Statuses.延迟咏唱_计时.Duration(42), source: Scene.OracleP3);
            }, "显示回返头顶计时图标");
            timeline.At(10.81, () => HourglassMaps(2), "八方沙漏场地预兆");
            timeline.At(18.78, () => HourglassMaps(0x20), "沙漏场地效果进入等待阶段");
            timeline.At(11.22, SpawnHourglasses, "生成八座沙漏");
            timeline.At(14.06, () => Scene.OracleP3.Cast(Actions.限速), "限速读条");
            timeline.At(19.53, () =>
            {
                for (var relativeDir8 = 0; relativeDir8 < 8; relativeDir8++)
                    if (HourglassWave(relativeDir8) != 1)
                        _hourglasses[relativeDir8].CancelTether();
            }, "取消沙漏加减速连线");
            timeline.At(19.63, () =>
            {
                for (var i = 0; i < 8; i++)
                    if (HourglassWave(i) != 1)
                        _hourglasses[i].Execute(HourglassWave(i) == 0 ? Actions.神速 : Actions.减速);
            }, "沙漏加减速演出");

            var laserHits = new[] { 26.94, 36.94, 47.90 };
            double FireAt(int round) => 21.853 + 10.010 * round;
            for (var round = 0; round < 3; round++)
            {
                var wave = round;
                var hitAt = laserHits[wave];
                timeline.At(FireAt(round) + 0.2, () => MoveAll(i => Between(i, wave),
                    (hitAt - 2.8, hitAt - 0.65), hitAt + 0.15), "引导激光或记录回返");

                foreach (var dir8 in Enumerable.Range(0, _hourglasses.Length).Where(i => HourglassWave(i) == wave))
                {
                    timeline.At(20.798 + 5.005 * wave, () => Scene.PlayMapEffect(HourglassMapSlot(dir8), 0x80), "沙漏就绪场地效果");
                    timeline.At(hitAt - 4.13, () => MarkHourglass(dir8), "沙漏标记旋转方向");
                    timeline.At(hitAt - 4.00, () => _hourglasses[dir8].Cast(Actions.罪熔毁_读条), "沙漏罪熔毁读条");
                    timeline.At(hitAt, () => FireLaser(wave, dir8), "锁定最近玩家并引导激光");
                }

                // 第一段之后固定等两秒，再让下一轮分散者穿出；不检测激光是否已经离开。
                if (round < 2)
                {
                    var next = FireAt(wave + 1);
                    timeline.At(hitAt + 2.05, () => MoveAll(i => FirePosition(i, wave + 1), next - 0.45, next + 0.1, true),
                        "等待激光转过后再出去分散");
                }
            }

            timeline.At(26.77, () => RecordReturn(true), "第一组记录回返位置");
            timeline.At(36.73, () => RecordReturn(false), "第二组记录回返位置");
            timeline.At(50.74, () =>
            {
                for (var i = 0; i < 8; i++)
                {
                    Scene.Party[i].SetStatus(Statuses.眩晕.Duration(4), source: Scene.OracleP3);
                    if (i != Self)
                        Scene.Party[i].FaceNetwork((float)Center.HeadingTo(_returnPoints[i].GroundPosition));
                }
            }, "回返眩晕并调整假队友朝向");
            timeline.At(51.73, () =>
            {
                for (var i = 0; i < 8; i++)
                {
                    Scene.Party[i].RemoveStatus(Statuses.回返);
                    _returnPoints[i].Return(Scene.Party[i]);
                }
            }, "带动画返回记录点");
            timeline.At(52.708, () =>
            {
                for (var i = 0; i < 8; i++)
                    Scene.Party[i].RemoveStatus(Statuses.延迟咏唱_计时);
            }, "移除回返头顶计时图标");
            timeline.At(54.74, () =>
            {
                MoveAll(Spot(Center, 1), (55.8, 57), 58.2);
                Scene.OracleP3.Cast(Actions.破盾一击_读条);
            }, "眩晕结束，破盾一击读条");
            timeline.At(58.15, ResolveShockwave, "破盾一击判定");
            timeline.At(61.23, () =>
            {
                HourglassMaps(8);
                foreach (var hourglass in _hourglasses)
                    hourglass.SetEnemyListVisibility(false);
            }, "沙漏退场");
            timeline.At(61.452, () =>
            {
                foreach (var hourglass in _hourglasses)
                    hourglass.Despawn();
            }, "回收沙漏");
            return timeline;
        }

        private void ResolveShockwave()
        {
            var target = Random.Next(8);
            var oracle = Scene.OracleP3;
            var snapshot = Scene.Snapshot();
            var heading = (float)oracle.Pos.HeadingTo(snapshot.Get(target).Position);
            oracle.ActorMove(oracle.Pos3D, heading, 90);
            var check = new AreaCheck("破盾一击八人分摊", Actions.破盾一击_结算, centerSlot: target)
            {
                MinPlayers = 8,
                FailureSeverity = MechanicFailureSeverity.Warning
            }.From(oracle, Scene.Party[target], heading);
            Scene.Run(snapshot, CheckTarget(check, target, AllSlots));
        }

        private void Assign()
        {
            for (var i = 0; i < 8; i++)
            {
                var actor = Scene.Party[i];
                var kind = Kind(Codes[i]);
                actor.SetStatus(kind == 0
                    ? Statuses.延迟咏唱黑暗冰封.Duration(21.1f).OnExpire(ResolveBlizzard)
                    : Statuses.延迟咏唱黑暗爆炎.Duration(kind * 10 + 1.1f).OnExpire(ResolveFire), source: Scene.OracleP3);
                actor.SetStatus(Statuses.延迟咏唱回返_时间压缩.Duration(EarlyReturn(i) ? 16 : 26), source: Scene.OracleP3);
                if (Gaze(i))
                    actor.SetStatus(Statuses.延迟咏唱暗影之眼.OnExpire(ResolveGaze), source: Scene.OracleP3);
                else if (Water(i))
                    actor.SetStatus(Statuses.延迟咏唱黑暗狂水.Duration(43.1f).OnExpire(ResolveWater), source: Scene.OracleP3);
                else
                    actor.SetStatus(Statuses.延迟咏唱暗炎喷发.Duration(43.1f).OnExpire(ResolveEruption), source: Scene.OracleP3);
            }
            for (var wave = 0; wave < 3; wave++)
                Scene.Party[StackTargets[wave]].SetStatus(Statuses.延迟咏唱黑暗神圣.Duration(11.1f + wave * 10).OnExpire(ResolveHoly), source: Scene.OracleP3);
            MoveAll(i => FirePosition(i, 0), (15.7, 20.7), 22.05);
        }

        private void SpawnHourglasses()
        {
            var remaining = _hourglasses.Length;
            var tetherAt = TimelineOrigin + 13.98;
            for (var i = 0; i < _hourglasses.Length; i++)
            {
                var slot = i;
                var spec = Npcs.沙漏_P3.At(Hourglass(i), (float)(_northDir8 + i + 4).Dir8ToRad());
                Scene.EntityManager.SpawnNetworkBNpc(spec, Register);

                void Register(SimActor actor)
                {
                    _hourglasses[slot] = actor;
                    if (--remaining == 0)
                        Scheduler.Schedule(Math.Max(Scheduler.ElapsedSeconds, tetherAt), TetherHourglasses, "沙漏加减速连线");
                }
            }
        }

        private void HourglassMaps(ushort state)
        {
            for (var relativeDir8 = 0; relativeDir8 < _hourglasses.Length; relativeDir8++)
                Scene.PlayMapEffect(HourglassMapSlot(relativeDir8), state);
        }

        private void TetherHourglasses()
        {
            for (var i = 0; i < 8; i++)
                if (HourglassWave(i) != 1)
                    _hourglasses[i].TetherTo(Scene.OracleP3, HourglassWave(i) == 0 ? 134u : 133u);
        }

        private void ResolveFire(SimActor holder)
        {
            var slot = Scene.Party.IndexOf(holder);
            Scene.Run(Spread($"{Roles[slot]}的黑暗爆炎", slot, Actions.黑暗爆炎));
        }

        private void ResolveBlizzard(SimActor holder)
        {
            var slot = Scene.Party.IndexOf(holder);
            Scene.Run(延迟咏唱.DarkBlizzard(this, "黑暗冰封月环", slot, MechanicFailureSeverity.Fatal, innerRadius: 4));
        }

        private void ResolveHoly(SimActor holder)
        {
            var stack = Scene.Party.IndexOf(holder);
            var wave = Array.IndexOf(StackTargets, stack);
            var expected = Enumerable.Range(0, 8).Where(i => !HasFire(i, wave)).ToArray();
            Scene.Run(延迟咏唱.DarkHoly(this, Scene.OracleP3, $"第{wave + 1}轮黑暗神圣", stack, expected, minimum: 5));
        }

        private void MarkHourglass(int relativeDir8)
        {
            Scene.PlayMapEffect(HourglassMapSlot(relativeDir8), 0x200);
            _hourglasses[relativeDir8].SetStatus(Statuses.沙漏_旋转, (ushort)(Spins[relativeDir8] < 0 ? 0x15C : 0x10D));
        }

        private void FireLaser(int wave, int relativeDir8)
        {
            var dir8 = _northDir8 + relativeDir8;
            var (target, heading) = 罪熔毁.Fire(this, dir8, Spins[relativeDir8]);
            var angle = AngleBetween(dir8.Dir8ToRad(), heading).ToDeg();
            if (target == Self && angle < 70)
                Report(MechanicError.Rule("激光引导", new[] { Self },
                    FormattableString.Invariant($"自身激光引导过于偏向场外（{angle:0}°），应控制在 80° 附近。"))
                    .WithAttribution(new[] { Self }));

            if (wave == 2)
                Move(target, LastLaserRetreat(relativeDir8), 49.00, 54.74, true);
            else
                Move(target, Spot(Center, 0.7f), Now + 1.75, Now + 4.70, true);
        }

        private void RecordReturn(bool early)
        {
            for (var i = 0; i < 8; i++)
                if (EarlyReturn(i) == early)
                {
                    _returnPoints[i] = new ReturnPoint(Scene.Party[i]);
                    Scene.Party[i].RemoveStatus(Statuses.延迟咏唱回返_时间压缩);
                    Scene.Party[i].SetStatus(Statuses.回返.Duration(early ? 24 : 14), source: Scene.OracleP3);
                    _returnPoints[i].ShowTo(Scene.Party[Self]);
                }
        }

        private void ResolveGaze(SimActor holder)
        {
            const string name = "暗影之眼";
            var target = Scene.Party.IndexOf(holder);
            Scene.Run(new AreaCheck(Roles[target] + "的" + name, Actions.暗影之眼, centerSlot: target)
            {
                Exclude = holder,
                Rule = members => members.Count == 0 ? null : "面前 90° 范围内存在石化源。",
                Failed = ReportGaze
            }.FromDummy(Scene, holder));

            void ReportGaze(CheckResult result)
            {
                var offenders = result.Participants.Select(member => member.Slot).ToArray();
                Report(MechanicError.Rule(name, offenders, result.Reason).WithAttribution(offenders), result);
            }
        }

        private void ResolveWater(SimActor holder)
        {
            var group = Enumerable.Range(0, 8).Where(s => Gaze(s) || Water(s)).ToArray();
            Scene.Run(延迟咏唱.DarkWater(this, Scene.OracleP3, "回返黑暗狂水", Scene.Party.IndexOf(holder), group));
        }

        private void ResolveEruption(SimActor holder)
        {
            var slot = Scene.Party.IndexOf(holder);
            Scene.Run(Spread(Roles[slot] + "的回返暗炎喷发", slot, Actions.暗炎喷发_结算));
        }

        internal int[] Codes;
        internal int[] Spins;
        private int _northDir8;
        internal int[] StackTargets;
        private RelativitySolution _solution;

        internal void AssignPositions(int self, RelativityDebuff debuff, RelativitySolution solution, ExerciseDirection north, Random random)
        {
            _solution = solution;
            var initial = (int)debuff;
            _northDir8 = (int)north.ResolveRandom(random);
            var iceOnSupport = initial == 0 ? self < 4 : initial == 1 && self < 4 ? false :
                initial == 3 && self >= 4 ? true : random.Next(2) == 0;
            Codes = iceOnSupport ? new[] { 1, 2, 3, 3, 5, 5, 7, 8 } : new[] { 0, 2, 3, 3, 5, 5, 7, 9 };
            for (var start = 0; start < 8; start += 4)
            {
                var constrainSelf = initial >= 0 && self >= start && self < start + 4;
                var group = AssignmentRandom.EqualDraw(Codes.Skip(start).Take(4).ToArray(), random,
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
        internal int RelativeDir8(int slot)
        {
            var directions = _solution == RelativitySolution.NA ? new[] { 4, 4, 6, 3, 5, 1, 7, 2, 0, 0 } : new[] { 4, 4, 2, 3, 5, 1, 7, 6, 0, 0 };
            return directions[Codes[slot]];
        }

        internal int MemberDir8(int slot) => _northDir8 + RelativeDir8(slot);
        internal Vector2 Hourglass(int relativeDir8) => 罪熔毁.Origin(_northDir8 + relativeDir8);
        internal SimPosition LastLaserRetreat(int relativeDir8)
            => SimPosition.Ellipse(Center + PolarDir8(7, _northDir8 + relativeDir8), 0.5f);
        internal static int HourglassWave(int relativeDir8) => relativeDir8 == 0 || relativeDir8 == 3 || relativeDir8 == 5 ? 0 :
            relativeDir8 == 1 || relativeDir8 == 4 || relativeDir8 == 7 ? 1 : 2;
        internal uint HourglassMapSlot(int relativeDir8) => (uint)(0x1A + Mod(-(_northDir8 + relativeDir8), 8));

        internal int LaserWave(int slot) => new[] { 1, 1, 2, 0, 0, 1, 1, 2, 0, 0 }[Codes[slot]];

        internal Vector2 LaserPoint(int slot)
        {
            var relativeDir8 = RelativeDir8(slot);
            return Hourglass(relativeDir8) + Polar(1, (_northDir8 + relativeDir8).Dir8ToRad() - StepToRad(Spins[relativeDir8], 6));
        }

        internal SimPosition FirePosition(int slot, int round) => SimPosition.Ellipse(
            Center + PolarDir8(HasFire(slot, round) ? 13.5f : 0.7f, MemberDir8(slot)), HasFire(slot, round) ? 0.6f : 0.35f);

        internal SimPosition Between(int slot, int wave)
        {
            if (LaserWave(slot) == wave)
                return SimPosition.Ellipse(LaserPoint(slot), 0);
            var radius = wave == 0 ? (EarlyReturn(slot) && !Water(slot) ? 8.5f : 1f) : wave == 1 ? 1f : -1f;
            return SimPosition.Ellipse(Center + PolarDir8(radius, MemberDir8(slot)), radius > 2 ? 0.2f : 0.25f);
        }
    }
}
