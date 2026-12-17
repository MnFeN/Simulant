using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.StatusDefs;
using Simulant.Content.U7a.Entities;
using Simulant.Content.U7a.Mechanics;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game.FFCS.Client.Game.UI;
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
    internal enum CrystalDebuff
    {
        [RandomEnum(RandomRed, RandomBlue)]
        Random,
        [RandomEnum(RedWind, RedIce)]
        RandomRed,
        [RandomEnum(BlueWater, BlueEarth, BlueDark, BlueIce)]
        RandomBlue,
        RedWind,
        RedIce,
        BlueWater,
        BlueEarth,
        BlueDark,
        BlueIce
    }

    internal enum CrystalWave
    {
        [RandomEnum(LeftUp, LeftDown, RightUp, RightDown)]
        Random,
        LeftUp,
        LeftDown,
        RightUp,
        RightDown
    }

    internal enum CrystalPurple
    {
        [RandomEnum(MainDiagonal, AntiDiagonal)]
        Random = -1,
        MainDiagonal = 0,
        AntiDiagonal
    }

    internal enum CrystalSolution
    {
        Knockback,
        YAntiKnockback
    }

    [PhaseSelectionOrder(4.2)]
    internal sealed class P42时间结晶 : U7aPreset
    {
        public override string Name => "P4-2 时间结晶";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 15);
        public override PhaseData Phase => Scene.P4;
        public override string Description => 
            "红色同点名按优先级，高左低右；\n" +
            "蓝色固定土水冰暗分别标记 1、2、3、4，面朝南侧从左至右吃白圈。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(Solution), "解法", CrystalSolution.YAntiKnockback,
                (CrystalSolution.Knockback, "正攻击退"),
                (CrystalSolution.YAntiKnockback, "Y 字防击退逃课")),
            Choice(nameof(RedPriority), "红组优先级", DefaultRedPriority,
                "红冰、红风各自比较优先级，高优先级去左，低优先级去右。",
                ("12345678", "MT-D4"),
                ("34125678", "H1 H2 MT ST D1-4（国服）"),
                ("43215678", "H2 H1 ST MT D1-4（美服）"),
                ("23184567", "H1 MT ST D1-4 H2（日服）")),
            Choice(nameof(InitialDebuff), "初始点名", CrystalDebuff.Random,
                (CrystalDebuff.Random, "全随机"),
                (CrystalDebuff.RandomRed, "随机红龙"),
                (CrystalDebuff.RandomBlue, "随机蓝龙"),
                (CrystalDebuff.RedWind, "红龙 + 黑暗暴风（风）"),
                (CrystalDebuff.RedIce, "红龙 + 黑暗冰封（冰）"),
                (CrystalDebuff.BlueWater, "蓝龙 + 黑暗狂水（水）"),
                (CrystalDebuff.BlueEarth, "蓝龙 + 黑暗神圣（土）"),
                (CrystalDebuff.BlueDark, "蓝龙 + 暗炎喷发（暗）"),
                (CrystalDebuff.BlueIce, "蓝龙 + 黑暗冰封（冰）")),
            Choice(nameof(Wave), "光波起始方向", CrystalWave.Random,
                (CrystalWave.Random, "随机"),
                (CrystalWave.LeftUp, "左 - 上"),
                (CrystalWave.LeftDown, "左 - 下"),
                (CrystalWave.RightUp, "右 - 上"),
                (CrystalWave.RightDown, "右 - 下")),
            Choice(nameof(Purple), "紫线方向", CrystalPurple.Random,
                (CrystalPurple.Random, "随机"),
                (CrystalPurple.MainDiagonal, "主斜向（＼）"),
                (CrystalPurple.AntiDiagonal, "副斜向（／）")),
            U7aExerciseOptions.FastOpeningOption()
        };

        internal CrystalSolution Solution { get; set; }
        internal CrystalDebuff InitialDebuff { get; set; }
        internal string RedPriority { get; set; } = DefaultRedPriority;
        internal CrystalWave Wave { get; set; }
        internal CrystalPurple Purple { get; set; }
        internal bool FastOpening { get; set; }

        // 为八个延迟点名、两组各四段光波、两只龙头和寂灭留出轮换余量。
        public P42时间结晶() : base(19)
        {
        }

        protected override double SceneReadyDelay => 3;
        protected override double OpeningLeadIn => FastOpening ? -9 : 0;

        private const double DefaultHoldUntil = 120;
        private readonly SimActor[] _sand = new SimActor[6], _heads = new SimActor[2];
        private readonly EventObject[] _puddles = new EventObject[4];
        private readonly double[] _puddleReadyAt = new double[4];
        private readonly Vector2[] _puddlePositions = new Vector2[4];
        private readonly ReturnPoint[] _returnPoints = new ReturnPoint[8];
        private readonly bool[] _cleansed = new bool[8], _taken = new bool[4];
        private readonly int[] _headHits = new int[2];
        private int[] _firstFront;

        protected override void PrepareExercise()
        {
            // 希瓦和盖娅的敌对列表编号为 V、W，沙漏和龙头顺延。
            Scene.StartEnemyListLettersAt('V');
            AssignPositions(Self, InitialDebuff, Wave, Purple, Random, RedPriority);
        }

        protected override SimActor PrepareBosses() => Scene.PrepareCrystallizeTime(_sand, Hourglass);

        protected override void BeforeMainTimeline()
        {
            // 双读条时南侧希瓦面朝南，中央暗之巫女面朝北。两者以自身为目标，保持各自朝向。
            Scene.Shiva.Entity.SetNetworkTarget(Scene.Shiva.Entity);
            Scene.Oracle.Entity.SetNetworkTarget(Scene.Oracle.Entity);
            Scene.Shiva.FaceNetwork(0);
            Scene.Oracle.FaceNetwork(πf);
            _host.LogSim($"[时间结晶] 你的职能为 {Roles[Self]}，点名为 {Label(Debuffs[Self])}。");
        }

        private void SpawnHeads()
        {
            // 沙漏连线后直接生成可见的龙头。
            for (var i = _heads.Length - 1; i >= 0; i--)
            {
                var index = i;
                Scene.SpawnMechanicActor(new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = 17836,
                    BNpcNameId = 9323,
                    LayoutId = 0xA55C03,
                    EnemyListVisibility = true,
                    Pos = new Vector3(i == 0 ? 98 : 102, 87, 0),
                    Heading = (i == 0 ? -90f : 90f).Deg()
                }, actor => _heads[index] = actor, timeoutSeconds: 3);
            }
        }

        private void Assign()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                var debuff = Debuffs[slot];
                Status(slot, DebuffStatus(debuff));
                Status(slot, debuff == CrystalDebuff.RedIce ? Statuses.圣龙爪.Duration(17) : DragonCurseStatus(slot));
                Status(slot, Statuses.延迟咏唱回返_时间结晶);
                // 头顶计时图标由无名状态独立控制，持续到碎灵一击之后。
                Status(slot, Statuses.延迟咏唱_计时.Duration(37));
            }

            foreach (var slot in Enumerable.Range(0, 8).OrderBy(_ => Random.Next()).Take(3))
                Status(slot, Statuses.延迟咏唱寂灭);

            for (var i = 0; i < 4; i++)
                MarkPartyMember(BlueOrder[i], (MarkerType)i);

            MoveAll(Initial, SandHits[0] - 1.2, DefaultHoldUntil);
        }

        protected override string FormatFailure(MechanicError error) => TimedFailure("时间结晶", error);
        protected override void SendFailure(string message, CheckResult result) => WarnWithEcho(message, result);

        private void HourglassFloor(ushort state)
        {
            for (uint i = 0x22; i <= 0x27; i++)
                Scene.PlayMapEffect(i, state);
        }

        private void ShowHourglasses()
        {
            foreach (var actor in _sand)
            {
                actor.EnableDraw();
                actor.SetEnemyListVisibility(true);
            }
            HourglassFloor(2);
            Scene.Crystal.Actor.CastUntargeted(Actions.忘却的此岸);
        }

        private void TetherHourglasses()
        {
            Scene.Oracle.SetTargetable(false);
            for (var i = 0; i < _sand.Length; i++)
            {
                var wave = HourglassWave(i);
                if (wave != 1)
                    _sand[i].TetherTo(Scene.Oracle, wave == 0 ? 134u : 133u);
            }
        }

        private void ResolveTethers()
        {
            for (var i = 0; i < _sand.Length; i++)
            {
                var wave = HourglassWave(i);
                if (wave == 1)
                    continue;
                _sand[i].CancelTether();
                Scene.NextDummy(Center).Execute(wave == 0 ? Actions.神速 : Actions.减速, _sand[i]);
            }
        }

        private void ResolveSand(int wave)
        {
            var name = $"第 {wave + 1} 组沙漏";
            Scene.Run(Enumerable.Range(0, _sand.Length).Where(i => HourglassWave(i) == wave)
                .Select(i => AvoidGround(name, Actions.巨漩涡, Hourglass(i),
                    caster: _sand[i], severity: MechanicFailureSeverity.Warning)));
        }

        private void ResolveWater()
        {
            var slot = Slot(CrystalDebuff.BlueWater);
            Scene.Run(延迟咏唱.DarkWater(this, "黑暗狂水四人分摊", slot, WaterGroup, MechanicFailureSeverity.Fatal));
        }

        private void ResolveEarth()
        {
            var slot = Slot(CrystalDebuff.BlueEarth);
            Scene.Run(延迟咏唱.DarkHoly(this, "黑暗神圣五人分摊", slot, EarthGroup));
        }

        private void ResolveIceWindDark()
        {
            foreach (var slot in WaterGroup.Where(i => !IsRed(i) && i != Self))
                Scene.Party[slot].StopMoving();

            var checks = new List<SimCheck>();

            for (var slot = 0; slot < 8; slot++)
            {
                var target = slot;
                var debuff = Debuffs[slot];

                if (debuff == CrystalDebuff.BlueWater || debuff == CrystalDebuff.BlueEarth)
                    continue;

                ClearStatus(slot, DebuffStatus(debuff));

                if (debuff == CrystalDebuff.BlueDark)
                    checks.Add(Targeted("暗炎喷发分散", Actions.暗炎喷发_结算, slot, new[] { slot }));
                else if (debuff == CrystalDebuff.RedWind)
                {
                    var expected = RedSide[slot] == -NorthSlowSide ? WaterGroup : new[] { slot };
                    var check = Targeted("黑暗暴风击退", Actions.黑暗暴风, slot, expected);
                    check.Visual += result => SimKnockback.Resolve(Scheduler, result.HitActors,
                        KnockbackEffect.Radial(Scene.Party[target].Pos, 30, 0.8f), exclude: Scene.Party[target], suspendFor: 0.9);
                    checks.Add(check);
                }
                else
                    checks.Add(延迟咏唱.DarkBlizzard(this, Roles[slot] + " 的黑暗冰封", target, MechanicFailureSeverity.Warning));
            }

            Scene.Run(checks);
        }

        private bool WatchHeads()
        {
            var time = Now;

            if (time > 50.8)
                return false;

            for (var index = 0; index < 2; index++)
            {
                if (_heads[index] == null || _headHits[index] >= 2)
                    continue;

                var side = index == 0 ? -1 : 1;
                var position = HeadPosition(side, time);
                _heads[index].ActorMove(new Vector3(position, 0), (float)position.HeadingTo(HeadPosition(side, time + 0.1)), 30);
                var radius = _headHits[index] == 0 ? 2f : 1f;
                var touched = FindContact(position, radius, slot => !(_cleansed[slot] && IsRed(slot)));

                if (touched.HasValue)
                    TouchHead(index, touched.Value, position);
            }

            for (var index = 0; index < 4; index++)
            {
                if (_puddles[index] == null || _taken[index] || time < _puddleReadyAt[index])
                    continue;

                var touched = FindContact(_puddlePositions[index], 1, slot => !_cleansed[slot] && !IsRed(slot));

                if (touched.HasValue)
                    TakePuddle(index, touched.Value);
            }

            return true;
        }

        private int? FindContact(Vector2 center, float radius, Func<int, bool> eligible)
            => Enumerable.Range(0, Scene.Party.Count).Where(eligible)
                .Select(slot => (Slot: slot, Position: Scene.Party[slot].JudgementPosition))
                .Where(member => Distance(member.Position, center) <= radius)
                .OrderBy(member => Vector2.DistanceSquared(member.Position, center))
                .Select(member => (int?)member.Slot).FirstOrDefault();

        private void TouchHead(int head, int slot, Vector2 center)
        {
            var side = head == 0 ? -1 : 1;
            var expected = Red(_headHits[head] == 0 ? CrystalDebuff.RedIce : CrystalDebuff.RedWind, side);
            var name = $"{Roles[slot]} 的第 {_headHits[head] + 1} 次龙头接触爆炸";

            var explosion = new AreaCheck(name, Actions.圣龙气息, center)
            {
                RequiredPlayers = 1,
                Rule = members => slot != expected ? "该龙头应由 " + Roles[expected] + " 接触。" : null,
                Failed = ReportExplosion,
                Succeeded = ResolveContact
            }.Untargeted(Scene.NextDummy(center));
            Scene.Run(ProtectCrystal(explosion, slot));

            void ReportExplosion(CheckResult result)
            {
                var extra = result.Participants.Where(m => m.Slot != slot).Select(m => m.Slot).ToArray();
                var wrongTarget = slot != expected;
                // 点名身份相符不等于处理正确；自身撞头波及假队员时，不能反过来归责受击者。
                var offenders = wrongTarget || slot == Self ? new[] { slot } : extra;
                var detail = wrongTarget ? "该次龙头应由 " + Roles[expected] + " 接触" :
                    Roles[slot] + " 接触了分配给自己的龙头，但本次处理失败";
                if (extra.Length != 0)
                    detail += "；接触爆炸波及 " + string.Join(" ", extra.Select(i => Roles[i]));

                var selfHint = slot != Self ? "自身未避开龙头爆炸" : wrongTarget ? "自身接触了其他队员应处理的龙头" :
                    "自身可能接触龙头过晚或接触位置不当，导致爆炸波及队友或水晶";

                Report(result.DescribeFailure(name, new[] { expected }, slot)
                    .WithDetail(detail)
                    .WithAttribution(offenders, selfHint), result);
            }

            void ResolveContact(CheckResult result)
            {
                CleanseDragonCurse(slot);
                _headHits[head]++;

                if (_headHits[head] == 2)
                {
                    _heads[head].ExecuteUntargeted(Actions.龙头_退场);
                    Scheduler.ScheduleAfter(0.7, () =>
                    {
                        _heads[head].Entity.DisableDraw();
                        _heads[head].SetEnemyListVisibility(false);
                    }, "龙头消失", finishOnMechanicFailure: true);
                    PlayRoute(slot, RedWindRoute(Scene.Party[slot].Pos, Now), "红风撞头后沿南侧撤离");
                }
                else
                {
                    _heads[head].ActorControl(Simulant.Game.ActorControlCategory.SetModelScale, 4);
                    PlayRoute(slot, RedIceRoute(side, Now), "红冰撞头后撤离");
                }

                var number = PuddleNumber(slot);
                Scheduler.ScheduleAfter(1, () => SpawnPuddle(number, center), "龙头留下白圈");
            }
        }

        private void SpawnPuddle(int number, Vector2 center)
        {
            var index = number - 1;
            _puddlePositions[index] = center;
            _puddles[index] = Scene.SpawnEObj(new EventObjectSpawnSpec
            {
                Index = (byte)index,
                BaseId = 0x1EBD41,
                TargetableFlags = 5,
                EventId = 0x800375BF,
                Pos = new Vector3(center, 0),
                SharedGroupState = (uint)(0x500003 + index * 0x10000)
            });
            // 从实际生成完成起计时，前两秒只显示白圈，不接受接触。
            _puddleReadyAt[index] = Now + 2;
        }

        private void TakePuddle(int index, int slot)
        {
            _taken[index] = true;
            CleanseDragonCurse(slot);
            Scene.RemoveEObj(_puddles[index], exitState: 7, duration: 2, name: "回收已消退的白圈");

            if (slot != BlueOrder[index])
                Fail(MechanicError.Targeted($"{index + 1} 号白圈", new[] { BlueOrder[index] }, new[] { slot }, slot,
                    "蓝色队员未按头标吃圈。").WithAttribution(new[] { slot }, "自身吃了其他编号的白圈"));

            if (slot != Self)
            {
                // 光波还未离开右侧时先等候，之后跨进已爆炸的条带；南侧圈要在纵向第一道前撤出。
                var leave = LeavePuddle(Scene.Party[slot].Pos, Now);
                PlayRoute(slot, new[] { leave }, "吃白圈后撤出下一道光波");
            }
        }

        private StatusDef DragonCurseStatus(int slot) => IsRed(slot) ? Statuses.圣龙爪 : Statuses.圣龙牙;

        private void CleanseDragonCurse(int slot)
        {
            _cleansed[slot] = true;
            ClearStatus(slot, DragonCurseStatus(slot));
        }

        private void CheckCleansed(IEnumerable<int> slots, string name)
        {
            var missing = slots.Where(slot => !_cleansed[slot]).ToArray();

            if (missing.Length == 0)
                return;

            Fail(MechanicError.Rule(name, missing, "倒计时结束前未解除龙咒。")
                .WithAttribution(missing, "自身没有及时撞龙头或吃白圈"));
        }

        private void BeginWing(int wave)
        {
            var hit = Scene.Shiva.ExecuteUntargeted(Actions.神圣之翼_击退);
            var positions = Enumerable.Range(0, Scene.Party.Count).Select(slot => hit.Snapshot.Get(slot).Position).ToArray();
            var order = FrontFour(positions, wave, wave == 0 ? FirstSide : SecondSide);
            var front = order.Take(4).ToArray();

            // 圣翼演出时锁定前排，命中时再施加易伤和击退。
            SimKnockback.Resolve(Scheduler, hit.HitActors, KnockbackEffect.DirectionalFromRow(WaveHeading(wave), 108),
                movementAt: Origin + (wave == 0 ? 54.625 : 59.065),
                beforeMovement: MarkFront,
                afterMovement: () => CheckWingOrder(wave, order, front), name: "圣翼命中与击退");

            foreach (var actor in hit.HitActors)
                actor.SuspendBehavior(wave == 0 ? 6.9 : 2.4);

            void MarkFront()
            {
                if (wave == 0)
                    _firstFront = front;
                foreach (var slot in front)
                    Status(slot, Statuses.魔法受伤加重.Duration(6));
            }
        }

        private void CheckWingOrder(int wave, int[] order, int[] front)
        {
            var tankCount = IsY && wave == 1 ? 2 : 1;
            var wrongTank = !WingTanksCorrect(order, wave);
            // Y 字的重复前排伤害按已有减伤处理，只检查第一次首位、第二次前两位的坦克。
            var repeated = wave == 0 || IsY ? Array.Empty<int>() : front.Intersect(_firstFront).ToArray();

            // 先提交全队击退动画，再报告排队错误。
            if (wrongTank || repeated.Length != 0)
            {
                var offenders = repeated.Concat(wrongTank ? order.Take(tankCount).Where(slot => slot >= 2) : Array.Empty<int>()).ToList();
                if (wrongTank && Self < 2 && !order.Take(tankCount).Contains(Self))
                    offenders.Add(Self);

                Fail(MechanicError.Rule($"第 {wave + 1} 次圣翼排队", front,
                    wrongTank ? (tankCount == 2 ? "最前两位必须都是坦克。" : "最前方必须是坦克。") : "两次击退的前四人应互补，重复进入前排会受到易伤伤害。")
                    .WithAttribution(offenders.Distinct(), "自身排队位置不正确"));
            }

            if (wave == 1)
                // 等击退落地及延迟的电网检查完成，避免尚未判定出界就先显示成功。
                Scheduler.ScheduleAfter(0.9 + Scene.Party[Self].JudgementAdvance, ShowWingResult, "两次圣翼击退完成提示");
        }

        private void ShowWingResult()
        {
            if (Mistakes == 0)
                MarkCorrect(Scene.Party[Self]);
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();

            AddHourglasses(timeline);
            AddWindAndWaves(timeline);
            AddRewindAndWings(timeline);
            AddFinalStacks(timeline);
            return timeline;
        }

        private void CastOpening()
        {
            Scene.PlayMapEffect(0x28, 0x20);
            var dark = Actions.时间结晶_暗;
            var light = Actions.时间结晶_光;
            if (FastOpening)
            {
                dark = dark.Duration(1);
                light = light.Duration(1);
            }
            Scene.Oracle.CastUntargeted(dark);
            Scene.Shiva.CastUntargeted(light);
        }

        private void AddHourglasses(SimTimeline timeline)
        {
            timeline.At(0, CastOpening, "暗之巫女与希瓦的时间结晶双读条");

            timeline.At(10.8, Assign, "施加随机点名与蓝色头标");

            timeline.At(11, ShowHourglasses, "沙漏与北侧水晶");
            timeline.At(13.1, () =>
            {
                Scene.Shiva.SetTargetable(false);
                Scene.Shiva.PlayTimeline(0x11E5);
            }, "希瓦离场");
            timeline.At(14.169, TetherHourglasses, "沙漏加减速连线");
            timeline.At(14.252, () =>
            {
                SpawnHeads();
                Scene.Oracle.CastUntargeted(Actions.限速);
            }, "龙头生成与时间加减速");
            timeline.At(15.903, () => HourglassFloor(0x20), "时间结晶地板连线");
            timeline.At(18.9, () => Poll(0.1, WatchHeads, "龙头与白圈接触检查"), "检查龙头与白圈接触");
            timeline.At(19.739, ResolveTethers, "沙漏速度变化");

            for (var i = 0; i < _sand.Length; i++)
            {
                var index = i;
                var wave = HourglassWave(i);
                timeline.At(SandCasts[wave], () => _sand[index].BeginCastUntargeted(Actions.巨漩涡), "沙漏预兆");
            }

            var fadeTimes = new[] { 20.372, 25.904, 31.076 };
            for (var wave = 0; wave < fadeTimes.Length; wave++)
            {
                var index = wave;
                timeline.At(SandHits[wave], () => ResolveSand(index), $"第 {wave + 1} 组沙漏判定");
                var firstSlot = wave == 0 ? 0x22u : (wave == 2) == (Purple == CrystalPurple.MainDiagonal) ? 0x24u : 0x23u;
                // 第三次预告与水分摊结算同时发生。
                timeline.At(22.888 - (2 - wave) * 2.023, () => FloorEffect(0x80), "地板时间线预告");
                timeline.At(fadeTimes[wave], () => FloorEffect(0x200), "地板时间线消退");

                void FloorEffect(ushort mask)
                {
                    Scene.PlayMapEffect(firstSlot, mask);
                    Scene.PlayMapEffect(firstSlot + 3, mask);
                }
            }
        }

        private void AddWindAndWaves(SimTimeline timeline)
        {
            foreach (var groupSide in new[] { -1, 1 })
            {
                var enter = SandHits[0] + Random.NextDouble();
                timeline.At(enter, () =>
                {
                    Move(Red(CrystalDebuff.RedWind, groupSide), Wind(groupSide), enter + 1, DefaultHoldUntil, urgent: true);

                    if (groupSide == -NorthSlowSide)
                        foreach (var slot in WaterGroup.Where(i => !IsRed(i)))
                            Move(slot, WindApproach, enter + 1, DefaultHoldUntil, urgent: true);
                }, "沙漏爆炸后红风与同组蓝色队员穿入");

                if (groupSide == -NorthSlowSide)
                    timeline.At(enter + 1, () =>
                    {
                        var wind = Scene.Party[Red(CrystalDebuff.RedWind, groupSide)];
                        foreach (var slot in WaterGroup.Where(i => !IsRed(i) && i != Self))
                            Scene.Party[slot].FollowForMechanic(() => WindRider(wind.Pos), Origin + 24.837);
                    }, "穿入一秒后蓝组持续对准红风");
            }

            timeline.At(22.888, ResolveWater, "黑暗狂水四人分摊");
            timeline.At(22.888, () => Scene.Oracle.PlayTimeline(4576), "暗之巫女隐藏");
            timeline.At(42.026, () => Scene.Oracle.PlayTimeline(4564), "暗之巫女显现");

            AddJump(timeline, Scene.Shiva, 26.986, 27.702, WaveStart(0), 27.985);
            AddJump(timeline, Scene.Shiva, 33.456, 34.173, WaveStart(1), 34.423);
            AddJump(timeline, Scene.Shiva, 45.309, 45.942, Center, 46.226);

            timeline.At(24.837, () =>
            {
                // 希瓦先在场中播放回场动作，之后再去场边释放光波。
                Scene.Shiva.ActorSetPos(new Vector3(Center, 0), 0);
                Scene.Shiva.PlayTimeline(0x1E43);
                ResolveIceWindDark();
            }, "希瓦显现与冰、风、暗同时结算");

            timeline.At(24.94, () =>
            {
                // 在击退期间提交目标，实体从完整落点规划，结束后自行开始跑步。
                foreach (var slot in BlueOrder)
                    Move(slot, StackFor(slot), 27.6, DefaultHoldUntil, urgent: true);
            }, "击退后五人分摊");

            timeline.At(25.8, () =>
            {
                foreach (var side in new[] { -1, 1 })
                    Move(Red(CrystalDebuff.RedWind, side), side == NorthSlowSide ? WindWait : RedHead(side), 27.2, DefaultHoldUntil, urgent: true);
            }, "红风等候撞头");

            timeline.At(27.5, MoveLateWind, "第二轮沙漏后红风撞头");
            timeline.At(27.7, () => CheckCleansed(Enumerable.Range(0, 8).Where(i => Debuffs[i] == CrystalDebuff.RedIce), "红冰龙头"), "红冰清除检查");
            timeline.At(27.885, ResolveEarth, "黑暗神圣五人分摊");

            timeline.At(27.98, () =>
            {
                foreach (var slot in BlueOrder)
                    Move(slot, NorthRest, 32.1, DefaultHoldUntil, urgent: true);
            }, "躲避最后一组沙漏与龙头爆炸");

            for (var wave = 0; wave < 2; wave++)
                timeline.At(WaveAt(wave), 光之巨浪.Build(this, WaveDir4(wave), wave));
            AddPuddleRoutes(timeline);
        }

        private void MoveLateWind()
        {
            var slot = Red(CrystalDebuff.RedWind, NorthSlowSide);
            Move(slot, RedHead(NorthSlowSide), 29.5, DefaultHoldUntil, urgent: true);
        }

        private void AddRewindAndWings(SimTimeline timeline)
        {
            timeline.At(41.875, () =>
            {
                for (var i = 0; i < 8; i++)
                    ClearStatus(i, Statuses.延迟咏唱寂灭);

                Scene.NextDummy(Center).ExecuteUntargeted(Actions.寂灭);
            }, "寂灭");

            timeline.At(RewindTime, SaveRewind, "记录回返位置");

            timeline.At(SpiritTakerAt, () => Scene.Oracle.ActorMove(new Vector3(Center + new Vector2(0, 5), 0), 0, 0), "暗之巫女准备碎灵一击");
            timeline.At(SpiritTakerAt, 碎灵一击.Build(this, jump: false));

            timeline.At(RewindTime, () => MoveAll(Spread, SpreadArrival, DefaultHoldUntil, urgent: true), "回返记录后分散");

            timeline.At(46.609, () =>
            {
                Scene.Shiva.FaceNetwork((float)(WaveDir4(0) + 2).Dir4ToRad());
                Scene.Shiva.CastUntargeted(Actions.神圣之翼_首段);
            }, "第一次圣翼读条");

            timeline.At(47.776, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    ClearStatus(slot, Statuses.延迟咏唱_计时);
            }, "移除回返头顶计时图标");
            if (IsY)
            {
                for (var slot = 0; slot < 8; slot++)
                {
                    if (slot == Self)
                        continue;

                    var member = slot;
                    timeline.At(ReturnDebuffEnd - 1 - Random.NextDouble() * 2,
                        () => Scene.Party[member].UseKnockbackImmunity(), "假队员使用防击退");
                }
            }

            timeline.At(ReturnDebuffEnd, PrepareReturn, "回返结束与眩晕");
            timeline.At(51.774, Return, "回返传送动画");
            timeline.At(52.758, () => WingCast(0), "第一次圣翼击退预备");
            timeline.At(53.241, () => BeginWing(0), "第一次圣翼演出与判定锁定");
            timeline.At(55.343, () => Scene.Shiva.CastUntargeted(Actions.神圣之翼_后续), "第二次圣翼读条");
            timeline.At(57.264, () => WingCast(1), "第二次圣翼击退预备");
            timeline.At(57.697, () => BeginWing(1), "第二次圣翼演出与判定锁定");
        }

        private void AddFinalStacks(SimTimeline timeline)
        {
            timeline.At(60.2, () =>
            {
                for (var i = 0; i < 8; i++)
                    ClearStatus(i, Statuses.眩晕);

                MoveAll(AkhMorn, 66.9, 71.5);
            }, "击退落地后左右分组");

            timeline.At(61.55, () =>
            {
                HourglassFloor(8);

                foreach (var actor in _sand)
                    actor.SetEnemyListVisibility(false);

                Scene.PlayMapEffect(0x28, 0x40);
            }, "回场前场地效果");

            AddJump(timeline, Scene.Shiva, 61.715, 62.483, Center + new Vector2(-3.54f, 0), 62.701);
            AddJump(timeline, Scene.Oracle, 61.715, 62.299, Center + new Vector2(3.54f, 0));

            timeline.At(63.018, () =>
            {
                Scene.Shiva.SetTargetable(true);
                Scene.Oracle.SetTargetable(true);
            }, "双 Boss 可选中");

            timeline.At(63.118, () =>
            {
                Scene.Shiva.Cast(Actions.死亡轮回_光读条, target: Scene.MT);
                Scene.Oracle.Cast(Actions.死亡轮回_暗读条, target: Scene.ST);
                Scene.Shiva.PlayVoice(0x7D34D9);
            }, "死亡轮回双读条");

            // 结尾只演出：死亡轮回分别点 MT、ST，无尽顿悟固定点 MT。
            for (var hit = 0; hit < 4; hit++)
                timeline.At(68.018 + hit * 1.1, () =>
                {
                    var snapshot = Scene.Snapshot();
                    Scene.TargetEffect(Actions.死亡轮回_光结算, 0, snapshot: snapshot);
                    Scene.TargetEffect(Actions.死亡轮回_暗结算, 1, snapshot: snapshot);
                }, $"死亡轮回第 {hit + 1} 次演出");

            timeline.At(71.418, () =>
            {
                Scene.Shiva.Cast(Actions.无尽顿悟_光读条, target: Scene.MT);
                Scene.Oracle.Cast(Actions.无尽顿悟_暗读条, target: Scene.MT);
                MoveAll(MornAfah, 75.8, 79);
            }, "无尽顿悟双读条与八人集合");

            timeline.At(78.318, () => Scene.TargetEffect(Actions.无尽顿悟_光结算, 0), "无尽顿悟演出");

            timeline.At(81, () =>
            {
                foreach (var actor in Scene.Party)
                    actor.SuspendBehavior(3600);

                _host.LogSim($"[时间结晶] 流程结束，记录 {Mistakes} 项失误。点击停止可回收实体、头标和场地标点。");
            }, "时间结晶流程结束");
        }

        private void AddJump(SimTimeline timeline, SimActor actor, double start, double landing,
            Vector2 destination, double? wyrmLanding = null)
        {
            var action = actor == Scene.Shiva ? Actions.跳跃_光 : Actions.跳跃_暗;
            var heading = 0f;
            timeline.At(start, () =>
            {
                heading = (float)actor.Pos.HeadingTo(destination);
                actor.StopCasting();
                actor.ExecuteAt(action, new Vector3(destination, 0), heading);
            }, "Boss 跳跃技能演出");
            timeline.At(landing, () => actor.ActorMove(new Vector3(destination, 0), heading, 90), "Boss 跳跃落点");
            if (wyrmLanding.HasValue)
                timeline.At(wyrmLanding.Value, () => Scene.Wyrm.ActorMove(new Vector3(destination, 0), heading, 60), "圣龙跟随落点");
        }

        private void PlayRoute(int slot, IEnumerable<RouteStep> steps, string name)
            => PlayFromOrigin(new SimTimeline().AtEach(steps, move => move.Start,
                move => Move(slot, move.Area, move.Arrival, DefaultHoldUntil, urgent: true), _ => name));

        private void AddPuddleRoutes(SimTimeline timeline)
        {
            timeline.At(32.46, () =>
            {
                var puddles = Enumerable.Range(0, 4).Select(i => _puddles[i] == null ? PuddleDefault(i + 1) : _puddlePositions[i]).ToArray();

                for (var slot = 0; slot < 8; slot++)
                    PlayRoute(slot, RewindRoute(slot, Scene.Party[slot].Pos, puddles), "光波、白圈与回返走位");
            }, "按白圈实际位置安排光波走位");
        }

        private void WingCast(int wave)
        {
            Scene.Shiva.ActorMove(new Vector3(WaveStart(wave), 0), WaveHeading(wave), 0);
            Scene.Shiva.BeginCastUntargeted(Actions.神圣之翼_击退);
        }

        private void SaveRewind()
        {
            CheckCleansed(Enumerable.Range(0, 8), "红蓝龙咒解除");

            for (var slot = 0; slot < 8; slot++)
            {
                _returnPoints[slot] = new ReturnPoint(Scene.Party[slot]);
                _returnPoints[slot].ShowTo(Scene.Party[Self]);
                ClearStatus(slot, Statuses.延迟咏唱回返_时间结晶);
                Status(slot, Statuses.回返.Duration(7));
            }
        }

        private void PrepareReturn()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                var actor = Scene.Party[slot];
                actor.SuspendBehavior(9.3);
                ClearStatus(slot, Statuses.回返);
                Status(slot, Statuses.眩晕.Duration(9));
            }

            ClearPartyMarks();
        }

        private void Return()
        {
            // 回返点在眩晕施加 1.015 秒后传送玩家。
            for (var slot = 0; slot < 8; slot++)
                _returnPoints[slot].Return(Scene.Party[slot]);
        }

        // 各位分别对应 MT、ST、H1、H2、D1–D4 的优先级，数值越小越靠左。
        internal const string DefaultRedPriority = "34125678";
        internal CrystalDebuff[] Debuffs;
        internal readonly int[] RedSide = new int[8];
        internal int NorthSlowSide, FirstSide, SecondSide;
        internal int[] BlueOrder;
        internal bool IsY => Solution == CrystalSolution.YAntiKnockback;
        internal const double RewindTime = 43.759;
        internal const double ReturnDebuffEnd = 50.759;
        internal const double SpiritTakerAt = 44.16;
        internal const double SpreadArrival = 47.25;

        internal void AssignPositions(int self, CrystalDebuff selected, CrystalWave wave, CrystalPurple purple, Random random,
            string redPriority = DefaultRedPriority)
        {
            if (self < 0 || self >= 8 || selected < CrystalDebuff.RedWind || selected > CrystalDebuff.BlueIce || wave == CrystalWave.Random || purple == CrystalPurple.Random)
                throw new ArgumentException("时间结晶的职能、点名或光波方向尚未确定。");

            if (redPriority == null || !redPriority.OrderBy(rank => rank).SequenceEqual("12345678"))
                throw new ArgumentException("红组优先级必须为 1–8 的不重复排列。", nameof(redPriority));

            var pool = new[]
            {
                CrystalDebuff.RedIce,
                CrystalDebuff.RedIce,
                CrystalDebuff.RedWind,
                CrystalDebuff.RedWind,
                CrystalDebuff.BlueWater,
                CrystalDebuff.BlueEarth,
                CrystalDebuff.BlueDark,
                CrystalDebuff.BlueIce
            }.ToList();
            pool.Remove(selected);
            Debuffs = new CrystalDebuff[8];

            for (var i = 0; i < 8; i++)
            {
                if (i == self)
                {
                    Debuffs[i] = selected;
                    continue;
                }

                var index = random.Next(pool.Count);
                Debuffs[i] = pool[index];
                pool.RemoveAt(index);
            }

            foreach (var kind in new[]
            {
                CrystalDebuff.RedIce,
                CrystalDebuff.RedWind
            })
            {
                var pair = Enumerable.Range(0, 8).Where(slot => Debuffs[slot] == kind).OrderBy(slot => redPriority[slot]).ToArray();
                RedSide[pair[0]] = -1;
                RedSide[pair[1]] = 1;
            }

            NorthSlowSide = purple == CrystalPurple.MainDiagonal ? -1 : 1;
            FirstSide = wave == CrystalWave.LeftUp || wave == CrystalWave.LeftDown ? -1 : 1;
            SecondSide = wave == CrystalWave.LeftUp || wave == CrystalWave.RightUp ? -1 : 1;
            BlueOrder = new[]
            {
                Slot(CrystalDebuff.BlueEarth),
                Slot(CrystalDebuff.BlueWater),
                Slot(CrystalDebuff.BlueIce),
                Slot(CrystalDebuff.BlueDark)
            };
        }

        internal int Slot(CrystalDebuff kind) => Array.IndexOf(Debuffs, kind);
        internal int Red(CrystalDebuff kind, int side) => Enumerable.Range(0, 8).Single(i => Debuffs[i] == kind && RedSide[i] == side);
        internal bool IsRed(int slot) => RedSide[slot] != 0;
        internal int[] WaterGroup => new[]
        {
            Slot(CrystalDebuff.BlueWater),
            Slot(CrystalDebuff.BlueEarth),
            Slot(CrystalDebuff.BlueIce),
            Red(CrystalDebuff.RedWind, -NorthSlowSide)
        };
        internal int[] EarthGroup => BlueOrder.Concat(new[]
        {
            Red(CrystalDebuff.RedIce, NorthSlowSide)
        }).ToArray();

        internal static StatusDef DebuffStatus(CrystalDebuff kind) => kind == CrystalDebuff.RedWind ? Statuses.延迟咏唱黑暗暴风 :
            kind == CrystalDebuff.BlueWater ? Statuses.延迟咏唱黑暗狂水.Duration(12) :
            kind == CrystalDebuff.BlueEarth ? Statuses.延迟咏唱黑暗神圣.Duration(17) :
            kind == CrystalDebuff.BlueDark ? Statuses.延迟咏唱暗炎喷发.Duration(14) : Statuses.延迟咏唱黑暗冰封.Duration(14);
        internal static string Label(CrystalDebuff kind) => kind == CrystalDebuff.RedWind ? "红风" : kind == CrystalDebuff.RedIce ? "红冰" :
            kind == CrystalDebuff.BlueWater ? "蓝水" : kind == CrystalDebuff.BlueEarth ? "蓝土" : kind == CrystalDebuff.BlueDark ? "蓝暗" : "蓝冰";
        internal static SimPosition Circle(Vector2 point, float tolerance = 1) => SimPosition.Ellipse(point, tolerance);
        private SimPosition StackArea(float radialTolerance, double angleTolerance)
            => SimPosition.AnnularSector(Center, 16, (135 * NorthSlowSide).Deg(), radialTolerance, angleTolerance.Deg());

        internal SimPosition Initial(int slot)
        {
            if (Debuffs[slot] == CrystalDebuff.RedIce)
                return Circle(Center + new Vector2(13 * RedSide[slot], 0), 0.8f);

            // 开场暗点名先避开第一轮沙漏；五人土分摊在沙漏结算后另行集合。
            if (Debuffs[slot] == CrystalDebuff.BlueDark)
                return Corner(180, -NorthSlowSide);
            return Corner(0, IsRed(slot) ? RedSide[slot] : -NorthSlowSide);
        }

        /// <summary>
        /// 沙漏与场地边缘的交点处的角落安全区，以交点前方指向开口的扇形定义。
        /// </summary>
        private static SimPosition Corner(double sandHeading, int openingSide)
        {
            // 以南侧沙漏右方为模板，从场边与沙漏边界的交点朝原站位前移 0.3 米作圆心。
            var origin = Center + Polar(16.904352f, sandHeading.Deg())
                + Polar(openingSide * 10.502559f, (sandHeading + 90).Deg());
            // 取 0–2.7 米与 ±13°，离场边和沙漏最近约为 0.064 米和 0.048 米。
            return SimPosition.AnnularSector(origin, 1.35f, (sandHeading + openingSide * 138).Deg(), 1.35f, 13.Deg());
        }
        internal SimPosition Stack => StackArea(3, 7);
        // 点名者缩小随机区；距水晶的最小距离约 11.15 米，与参与者最远相距 4.97 米。
        internal SimPosition StackFor(int slot) => Debuffs[slot] == CrystalDebuff.BlueEarth
            ? StackArea(1, 3) : Stack;
        // 跨线窗口不足一秒：等待区靠近中线，南北保留随机性，东西限制最大横移路程。
        internal SimPosition NorthRest => SimPosition.Ellipse(Center + new Vector2(-3 * NorthSlowSide, -6.5f), 0.9f, 0.35f);
        // 红风留在正南，先横向躲光波，不能从另一名红风的撞头位置穿回场中。
        internal SimPosition SouthRest => SimPosition.Ellipse(Canonical(-2, 18.5f), 0.4f, 0.25f);

        internal SimPosition Wind(int side) => Circle(Center + PolarDir12(19, 6 + side), 0.9f);
        internal SimPosition WindApproach => Circle(Center + PolarDir12(17.5, 6 - NorthSlowSide), 0.9f);
        internal SimPosition WindRider(Vector2 wind)
        {
            // 随实际红风位置平移，中轴固定朝场内，不随红风偏离预设中心而转向。
            return SimPosition.AnnularSector(wind, 2, π - (35 * NorthSlowSide).Deg(),
                0.9f, 15.Deg());
        }
        internal SimPosition RedAfterIce(int side)
        {
            if (side == NorthSlowSide)
                return Stack;

            return Corner(side * 120, -side);
        }

        internal SimPosition WindWait => Corner(NorthSlowSide * 60, -NorthSlowSide);
        internal SimPosition RedIceNorth => Circle(Center + new Vector2(0, -16));

        internal IEnumerable<RouteStep> RedIceRoute(int side, double contactTime)
        {
            // 第一撞成功就撤离；北侧先炸等沙漏结束，南侧先炸则先完成五人分摊。
            yield return new RouteStep(contactTime, 27.25, RedAfterIce(side));
            yield return new RouteStep(side == NorthSlowSide ? 27.98 : SandHits[1] + 0.08, 31.1, RedIceNorth);
        }
        internal IEnumerable<RouteStep> RedWindRoute(Vector2 position, double contactTime)
        {
            // 保持撞头时的横坐标，竖直向南撤到半径 19 米处，再沿南侧靠近中线。
            var x = position.X - Center.X;
            var edge = new Vector2(position.X, Center.Y + (float)Math.Sqrt(Math.Max(0, 19 * 19 - x * x)));
            var retreatEnd = contactTime + Distance(position, edge) / 6 + 0.2;
            yield return new RouteStep(contactTime, retreatEnd, SimPosition.Ellipse(edge, 0.25f, 0));
            yield return new RouteStep(retreatEnd, 32.1, SouthRest);
        }

        internal SimPosition RedHead(int side) => Circle(Center + Polar(13, (33 * side).Deg()), 0.9f);

        internal Vector2 Hourglass(int index) => Center + PolarDir6(11, 3 + index);
        internal int HourglassWave(int index) => Mod(NorthSlowSide * index, 3);

        internal static readonly double[] SandCasts =
        {
            20.472, 26.004, 31.191
        };
        internal static readonly double[] SandHits =
        {
            21.955,
            27.436,
            32.423
        };

        // 第一波从东或西向场中推进，第二波从南或北向场中推进。
        internal static double WaveAt(int wave) => wave == 0 ? 28.355 : 34.706;
        internal int WaveDir4(int wave) => wave == 0 ? FirstSide : 1 - SecondSide;
        internal float WaveHeading(int wave) => (float)WaveDir4(wave).Dir4ToRad();
        internal Vector2 WaveStart(int wave) => 光之巨浪.Position(WaveDir4(wave), 0);
        internal Vector2 HeadPosition(int side, double time)
            => Center + Polar(13, (side * (171 - Math.Max(0, time - 18.9) * 13)).Deg());
        internal Vector2 PuddleDefault(int number) => Center + Polar(13, (number == 1 ? 90 : number == 2 ? 33 : number == 3 ? -33 : -90).Deg());
        internal int PuddleNumber(int red) => Debuffs[red] == CrystalDebuff.RedIce ? (RedSide[red] > 0 ? 1 : 4) : (RedSide[red] > 0 ? 2 : 3);
        internal Vector2 Canonical(float x, float y) => Center + new Vector2(-FirstSide * x, y);
        // 南北向光波的起点为相对北；起点在南时整体旋转半圈，左右也随之交换。
        internal Vector2 RelativeNorth(float x, float y) => Center - SecondSide * new Vector2(x, y);

        internal readonly struct RouteStep
        {
            internal readonly double Start, Arrival;
            internal readonly SimPosition Area;
            internal RouteStep(double start, double arrival, SimPosition area)
            {
                Start = start;
                Arrival = arrival;
                Area = area;
            }
        }

        /// <summary>光波期间的转折点属于机制约束；沿途避开尚未爆炸的条带。</summary>
        internal IEnumerable<RouteStep> RewindRoute(int slot, Vector2 position, Vector2[] puddles)
        {
            // 最后一组沙漏结束后立即跨过中线，必须在下一道光波前完成，而非只赶在后续转向前。
            var redIce = Debuffs[slot] == CrystalDebuff.RedIce;
            // 红风仍在正南横向跨线；下一道横向光波结束后再进场内，此时最后的沙漏已经炸完。
            // 蓝色同样沿当前南北位置跨线，避免斜跑拖慢东西方向的避让。
            yield return new RouteStep(32.46, 33.05, SimPosition.Ellipse(Canonical(2, redIce ? -14 : position.Y - 100), 0.8f, 0.3f));

            if (IsRed(slot))
                yield return new RouteStep(33.48, 36.8, Circle(Canonical(-10, 7.5f)));
            else
            {
                var number = Array.IndexOf(BlueOrder, slot) + 1;
                var point = puddles[number - 1];
                var x = (point.X - 100) * -FirstSide;

                if ((number == 2 || number == 3) && x > 0)
                {
                    yield return new RouteStep(33.48, 35.15, Circle(Canonical(-1.1f, 6)));
                    yield return new RouteStep(35.5, 36.95, Circle(point, 0.9f));
                }
                else
                    yield return new RouteStep(33.48, x > 0 ? 35.05 : number == 2 || number == 3 ? 36.75 : 36.6, Circle(point, 0.9f));
            }

            var staging = Canonical(-10, SecondSide > 0 ? 13 : 5);
            if (IsY)
                staging.X = Rewind(slot).Midpoint().X;

            // 南侧起波时，跨场的队员要在第二道光波前跑出条带。
            var arrival = IsY || SecondSide > 0 ? WaveAt(1) + 光之巨浪.HitAt(1) : 41;
            yield return new RouteStep(37.8, arrival, Circle(staging));
            yield return new RouteStep(39.92, IsY ? 41.5 : 43.6, Rewind(slot));
        }

        internal RouteStep LeavePuddle(Vector2 position, double now)
        {
            var x = (position.X - 100) * -FirstSide;
            var arrival = SecondSide > 0 && position.Y > 109 ? 37.25 : 38.6;
            return new RouteStep(Math.Max(now, x > 10 ? 35.5 : now), arrival, Circle(Canonical(x > 0 ? 4 : -10, SecondSide > 0 ? 6 : 7.5f)));
        }

        internal SimPosition Rewind(int slot)
        {
            if (IsY)
            {
                // 通用斜向标点半径为 10 米；双 T 站在标点相对北侧 2 米，人群在相对北侧 4 米。
                var diagonal = 10 / (float)Math.Sqrt(2);
                return Circle(slot < 2 ? RelativeNorth(slot == 0 ? -diagonal : diagonal, -diagonal - 2) : RelativeNorth(0, -4), 2);
            }

            // 偶数下标为 MT、H1、D1、D3，奇数下标为另一组；两组都按坦、奶、近、远排列。
            var left = slot % 2 == 0;
            // 两列在两个坐标轴上的前后关系相反；各轴第一人是坦克，前四人互补。
            var firstGroup = (FirstSide == SecondSide) == left;
            var rank = slot / 2;
            var front = rank == 0 ? 14.5f : 11.5f + (rank - 1) * 0.2f;
            var back = rank == 0 ? 9 : 8.5f;
            return Circle(Center + new Vector2(FirstSide * (firstGroup ? front : back), SecondSide * (firstGroup ? back : front)));
        }

        internal SimPosition Spread(int slot)
        {
            if (IsY)
            {
                // 按示意图取对称站位，再为完整的 2 米容差留足电网、水晶和分散间距。
                var point = slot < 2 ? new Vector2(11, -14) : slot < 4 ? new Vector2(5, -1) :
                    slot < 6 ? new Vector2(13.5f, -5) : new Vector2(9, 9);
                return Circle(RelativeNorth(slot % 2 == 0 ? -point.X : point.X, point.Y), 2);
            }

            var firstGroup = (FirstSide == SecondSide) == (slot % 2 == 0);
            // 双 T 贴边，近战留在侧后，治疗略退，远程展开；两列按原回返分工就近散开。
            var position = slot < 2 ? (firstGroup ? new Vector2(16, 8) : new Vector2(11, 14)) :
                slot < 4 ? (firstGroup ? new Vector2(13, -4) : new Vector2(-7, 9)) :
                slot < 6 ? (firstGroup ? new Vector2(6, -2) : new Vector2(-5, 2)) :
                firstGroup ? new Vector2(10, -12) : new Vector2(-15, 5);
            return Circle(Center + new Vector2(FirstSide * position.X, SecondSide * position.Y), 1);
        }

        internal bool WingTanksCorrect(int[] order, int wave)
            => order.Take(IsY && wave == 1 ? 2 : 1).All(slot => slot < 2);

        internal static SimPosition AkhMorn(int slot) => Circle(Center + new Vector2(slot % 2 == 0 ? -5 : 5, 3));
        internal static SimPosition MornAfah => Circle(Center + new Vector2(0, 4));

        internal static int[] FrontFour(Vector2[] positions, int wave, int side)
            => Enumerable.Range(0, 8).OrderByDescending(i => side * (wave == 0 ? positions[i].X : positions[i].Y)).ToArray();
    }
}
