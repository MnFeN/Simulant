using Simulant.Content.U7a.Abilities;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game.FFCS.Client.Game.UI;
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
    internal sealed class P42时间结晶 : SimPresetBase
    {
        public override int TerritoryId => 1238;
        public override string Name => "P4-2 时间结晶";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 15);
        public override PhaseData Phase => Scene.P4;
        public override int Level => 100;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override string Description => 
            "红色同点名按优先级，高左低右；\n" +
            "蓝色固定土水冰暗分别标记 1、2、3、4，面朝南侧从左至右吃白圈。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            new ComboBoxOption<int>(nameof(PlayerSlot), "自身职能", 1,
                new Map<int>
            {
                [1] = "MT", [2] = "ST", [3] = "H1", [4] = "H2", [5] = "D1", [6] = "D2", [7] = "D3", [8] = "D4"
            }),
            new ComboBoxOption<CrystalSolution>(nameof(Solution), "解法", CrystalSolution.YAntiKnockback,
                new Map<CrystalSolution>
            {
                [CrystalSolution.Knockback] = "正攻击退", [CrystalSolution.YAntiKnockback] = "Y 字防击退逃课"
            }),
            new ComboBoxOption<string>(nameof(RedPriority), "红组优先级", DefaultRedPriority,
                new Map<string>
                {
                    ["12345678"] = "MT-D4", 
                    ["34125678"] = "H1 H2 MT ST D1-4（国服）",
                    ["43215678"] = "H2 H1 ST MT D1-4（美服）", 
                    ["23184567"] = "H1 MT ST D1-4 H2（日服）"
                },
                "红冰、红风各自比较优先级，高优先级去左，低优先级去右。"),
            new ComboBoxOption<CrystalDebuff>(nameof(InitialDebuff), "初始点名", CrystalDebuff.Random,
                new Map<CrystalDebuff> {
                    [CrystalDebuff.Random] = "全随机",
                    [CrystalDebuff.RandomRed] = "随机红龙",
                    [CrystalDebuff.RandomBlue] = "随机蓝龙",
                    [CrystalDebuff.RedWind] = "红龙 + 黑暗暴风（风）",
                    [CrystalDebuff.RedIce] = "红龙 + 黑暗冰封（冰）",
                    [CrystalDebuff.BlueWater] = "蓝龙 + 黑暗狂水（水）",
                    [CrystalDebuff.BlueEarth] = "蓝龙 + 黑暗神圣（土）",
                    [CrystalDebuff.BlueDark] = "蓝龙 + 暗炎喷发（暗）",
                    [CrystalDebuff.BlueIce] = "蓝龙 + 黑暗冰封（冰）"
                }),
            new ComboBoxOption<CrystalWave>(nameof(Wave), "光波起始方向", CrystalWave.Random,
                new Map<CrystalWave>
                {
                    [CrystalWave.Random] = "随机", 
                    [CrystalWave.LeftUp] = "左 - 上", 
                    [CrystalWave.LeftDown] = "左 - 下",
                    [CrystalWave.RightUp] = "右 - 上", 
                    [CrystalWave.RightDown] = "右 - 下"
                }),
            new ComboBoxOption<CrystalPurple>(nameof(Purple), "紫线方向", CrystalPurple.Random,
                new Map<CrystalPurple>
                {
                    [CrystalPurple.Random] = "随机", 
                    [CrystalPurple.MainDiagonal] = "主斜向（＼）", 
                    [CrystalPurple.AntiDiagonal] = "副斜向（／）"
                }),
            new CheckBoxOption(nameof(FastOpening), "开场读条加速", false,
                "开场咏唱缩短为 1 秒，后续机制同步提前。")
        };

        [SimOption]
        internal int PlayerSlot { get; set; }

        [SimOption]
        internal CrystalSolution Solution { get; set; }

        [SimOption]
        internal CrystalDebuff InitialDebuff { get; set; }

        [SimOption]
        internal string RedPriority { get; set; } = DefaultRedPriority;

        [SimOption]
        internal CrystalWave Wave { get; set; }

        [SimOption]
        internal CrystalPurple Purple { get; set; }

        [SimOption]
        internal bool FastOpening { get; set; }

        private int Self => PlayerSlot - 1;

        internal override SimScene CreateScene(SimEntityManager entities) => new Scene(_host, entities);
        private Scene Eden => (Scene)CurrentScene;
        private readonly SimActor[] _sand = new SimActor[6], _heads = new SimActor[2], _helpers = new SimActor[19];
        private readonly EventObject[] _puddles = new EventObject[4];
        private readonly Vector2[] _puddlePositions = new Vector2[4];
        private readonly ReturnPoint[] _returnPoints = new ReturnPoint[8];
        private readonly bool[] _cleansed = new bool[8], _taken = new bool[4];
        private readonly int[] _headHits = new int[2];
        private readonly HashSet<int> _marked = new HashSet<int>();
        private int[] _firstFront;
        private bool _markersOwned;
        private int _mistakes;
        private double _origin;
        private double Now => Scheduler.ElapsedSeconds - _origin;

        protected override void BuildTimeline(SimTimeline timeline)
        {
            // 双读条参考回放里，希瓦和盖娅已用到 V、W，后续沙漏和龙头接着分配。
            Eden.EntityManager.StartEnemyListLettersAt('V');
            AssignPositions(Self, InitialDebuff, Wave, Purple, Random, RedPriority);
            timeline.At(0, () => Eden.GeneratePartyMembers(PlayerSlot, PrepareActors), "准备时间结晶小队");
        }

        private void PrepareActors()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                Eden.Party[slot].Pos = Circle(Center, 5).Sample(Random);
                Eden.Party[slot].Heading = (float)Math.PI;
            }

            var actorReady = SimScene.WhenAllActorsReady(1 + _sand.Length + _helpers.Length, () =>
                Scheduler.ScheduleAfter(3, BeginEncounter, "开始时间结晶双读条"));

            Eden.PrepareCrystallizeTime(actorReady);

            for (var i = _sand.Length - 1; i >= 0; i--)
            {
                var index = i;
                Eden.EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = 17837,
                    BNpcNameId = 9823,
                    LayoutId = 0xA55C04,
                    Pos = new Vector3(Hourglass(i), 0),
                    Heading = (float)Math.PI,
                    Level = 100,
                    Targetable = false
                }, actor =>
                {
                    _sand[index] = actor;
                    actor.Entity.DisableDraw();
                    actorReady();
                });
            }

            Eden.SpawnHelpers(_helpers, new Vector3(Center, 0), actorReady);
        }

        private void BeginEncounter()
        {
            var start = Scheduler.ElapsedSeconds;
            // 保留回放的相对时间，统一提前节点、走位期限与龙头轨迹。
            _origin = start - (FastOpening ? 9 : 0);
            Eden.EntityManager.SetCombatTarget(Eden.Shiva);
            // 回放双读条时：南侧希瓦朝南，中央暗之巫女朝北；目标不再驱动模型转向。
            Eden.Shiva.Entity.SetNetworkTarget(Eden.Shiva.Entity);
            Eden.Oracle.Entity.SetNetworkTarget(Eden.Oracle.Entity);
            Eden.Shiva.FaceNetwork(0);
            Eden.Oracle.FaceNetwork((float)Math.PI);
            Map(0x2E, 2);
            _host.LogSim($"[时间结晶] 你的职能为 {Roles[Self]}，点名为 {Label(Debuffs[Self])}。");
            Scheduler.PlayAt(BuildMechanicTimeline(), _origin, notBefore: start);

            CheckArena();
        }

        private void SpawnHeads()
        {
            // 回放在连线后 0.083 秒直接生成龙头，没有提前生成后的额外显现控制。
            for (var i = _heads.Length - 1; i >= 0; i--)
            {
                var index = i;
                Eden.EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = 17836,
                    BNpcNameId = 9323,
                    LayoutId = 0xA55C03,
                    Level = 100,
                    Targetable = false,
                    EnemyListVisibility = true,
                    Pos = new Vector3(i == 0 ? 98 : 102, 87, 0),
                    Heading = (float)Deg(i == 0 ? -90 : 90)
                }, actor => _heads[index] = actor, timeoutSeconds: 3);
            }
        }

        private void Move(int slot, SimPosition area, double arrival, double hold = 120, bool urgent = false)
        {
            if (slot == Self)
                return;

            Eden.Party[slot].MoveForMechanic(area, _origin + arrival, _origin + hold, urgent);
        }

        private void MoveAll(Func<int, SimPosition> area, double arrival, double hold = 120, bool urgent = false)
        {
            for (var slot = 0; slot < 8; slot++)
                Move(slot, area(slot), arrival, hold, urgent);
        }

        private SimActor Helper(int index, Vector2 position, float heading = 0)
        {
            var actor = _helpers[index];
            actor.ActorMove(new Vector3(position, 0), heading, 0);
            return actor;
        }

        private static float Heading(Vector2 direction) => (float)Math.Atan2(direction.X, direction.Y);
        private void Effect(int helper, ActionId action, int target, IEnumerable<SimActor> hitTargets = null)
            => Helper(helper, Eden.Party[target].Pos).ExecuteActionEffect(action, Eden.Party[target], hitTargets: hitTargets);
        private void Status(int slot, StatusId id, float seconds) => Eden.Party[slot].SetStatus(id, seconds, 0, Eden.Oracle);
        private void ClearStatus(int slot, StatusId id) => Eden.Party[slot].RemoveStatus(id);

        private void Assign()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                var debuff = Debuffs[slot];
                Status(slot, DebuffStatus(debuff), debuff == CrystalDebuff.BlueWater ? 12 : debuff == CrystalDebuff.BlueEarth ? 17 : 14);
                Status(slot, DragonCurseStatus(slot), debuff == CrystalDebuff.RedIce ? 17 : 40);
                Status(slot, StatusId.延迟咏唱回返_时间结晶, 33);
                // 头顶计时图标由无名状态独立控制，持续到碎灵一击之后。
                Status(slot, StatusId.延迟咏唱_计时, 37);
            }

            foreach (var slot in Enumerable.Range(0, 8).OrderBy(_ => Random.Next()).Take(3))
                Status(slot, StatusId.延迟咏唱寂灭, 31);

            _markersOwned = true;

            for (var i = 0; i < 4; i++)
                Mark(i + 1, Eden.Party[BlueOrder[i]].Id);

            MoveAll(Initial, SandHits[0] - 1.2);
        }

        private void Mark(int number, uint id)
            => Eden.EntityManager.Mark((MarkerType)(number - 1), id);

        private void Map(uint index, ushort animation)
            => Eden.PlayMapEffect(index, animation);

        protected override void OnStop()
        {
            if (!_markersOwned || Eden.Oracle == null || !Eden.Oracle.IsActive)
                return;

            var failures = new List<Exception>();
            for (var i = 1; i <= 4; i++)
                try
                {
                    Eden.EntityManager.Mark((MarkerType)(i - 1), SimCombatLog.NoTarget);
                }
                catch (Exception ex)
                {
                    failures.Add(ex);
                }

            if (failures.Count != 0)
                throw new AggregateException("时间结晶标记清除失败。", failures);

            _markersOwned = false;
        }

        private void Report(MechanicError error, MechanicResult result = null)
        {
            _mistakes++;

            foreach (var slot in error.Offenders)
                if (_marked.Add(slot))
                    VfxManager.ShowLockOn(Eden.Party[slot].Address, "m0489trg_b0c");

            var message = FormattableString.Invariant($"[时间结晶] {Now:0.000} 秒：") + error.Format(Self, slot => Roles[slot]);
            _host.LogWarning(message);

            try
            {
                GameChat.SendEcho(message, playSound: true);
                if (result != null)
                    result.FailureReported = true;
            }
            catch (Exception ex)
            {
                _host.LogWarning("[时间结晶] 默语提示发送失败：" + ex.Message);
            }
        }

        private readonly double[] _puddleReadyAt = new double[4];

        private AreaMechanic Targeted(string name, ActionId action, int target, int[] expected, int helper,
            ActionArea? area = null, Action<MechanicResult> visual = null)
        {
            var mechanic = new AreaMechanic(name, area ?? ActionArea.FromAction(action), centerSlot: target)
            {
                RequiredPlayers = expected.Length,
                Check = members => AreaMechanic.CheckPartyAssignment(members, expected)
            };
            return WithTargetEffects(mechanic, action, target, expected, helper, visual);
        }

        private AreaMechanic WithTargetEffects(AreaMechanic mechanic, ActionId action, int target, int[] expected, int helper,
            Action<MechanicResult> visual = null)
        {
            mechanic.Visual = result =>
            {
                if (action == ActionId.黑暗狂水_分摊 || action == ActionId.黑暗神圣)
                    死亡刻印.ApplyIfUnderfilled(result, expected.Length, Eden.Oracle);
                if (visual != null)
                    visual(result);
                else
                    Effect(helper, action, target, result.HitActors);
            };
            mechanic.Failed = result => Report(result.DescribeFailure(mechanic.Name, expected, target)
                .WithAttribution(Responsible(result, expected, target), target == Self ? "可能是自身站歪了" : null), result);
            return ProtectCrystal(mechanic, target);
        }

        private AreaMechanic ProtectCrystal(AreaMechanic mechanic, int target)
            => Eden.Crystal.Protect(mechanic, target, Self, Report);

        private int[] Responsible(MechanicResult result, int[] expected, int target)
        {
            var actual = result.Participants.Select(m => m.Slot).ToArray();

            // 固定假队员作为参照；只有实际漏参与、多参与或自身点名覆盖错误时才归因给玩家。
            if (expected.Contains(Self) != actual.Contains(Self) || target == Self)
                return new[]
                {
                    Self
                };

            return Array.Empty<int>();
        }

        private AreaMechanic Avoid(string name, ActionArea area, Vector2 center, float heading = 0, int? target = null)
            => new AreaMechanic(name, area, center)
            {
                Heading = heading,
                MaxPlayers = 0,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Failed = result => Report(result.DescribeFailure(name, Array.Empty<int>(), target)
                        .WithAttribution(result.Participants.Select(m => m.Slot), "自身进入伤害范围"), result)
            };

        private void ResolveSand(int wave)
        {
            Eden.EntityManager.RunMechanic(new MechanicGroup(Enumerable.Range(0, 6).Where(i => HourglassWave(i) == wave)
                .Select(i => Avoid($"第 {wave + 1} 组沙漏", ActionArea.FromAction(ActionId.巨漩涡), Hourglass(i))))
            {
                Name = "沙漏范围判定"
            });
        }

        private void ResolveWave(int wave, int step) => Eden.EntityManager.RunMechanic(Avoid($"第 {wave + 1} 组光波第 {step + 1} 次",
            ActionArea.FromAction(step == 0 ? ActionId.光之巨浪_首段 : ActionId.光之巨浪_后续), WavePosition(wave, step), Heading(WaveDirection(wave))));
        private void ResolveWater()
        {
            var slot = Slot(CrystalDebuff.BlueWater);
            var expected = WaterGroup;
            var water = 黑暗狂水.CreateStack(Eden.EntityManager, "黑暗狂水四人分摊", slot, expected);
            Eden.EntityManager.RunMechanic(WithTargetEffects(water, ActionId.黑暗狂水_分摊, slot, expected, 0));
        }

        private void ResolveEarth()
        {
            var slot = Slot(CrystalDebuff.BlueEarth);
            ClearStatus(slot, StatusId.延迟咏唱黑暗神圣);
            Eden.EntityManager.RunMechanic(Targeted("黑暗神圣五人分摊", ActionId.黑暗神圣, slot, EarthGroup, 0));
        }

        private void ResolveIceWindDark()
        {
            foreach (var slot in WaterGroup.Where(i => !IsRed(i) && i != Self))
                Eden.Party[slot].StopMoving();

            var mechanics = new List<SimMechanic>();

            for (var slot = 0; slot < 8; slot++)
            {
                var target = slot;
                var debuff = Debuffs[slot];

                if (debuff == CrystalDebuff.BlueWater || debuff == CrystalDebuff.BlueEarth)
                    continue;

                ClearStatus(slot, DebuffStatus(debuff));

                if (debuff == CrystalDebuff.BlueDark)
                    mechanics.Add(Targeted("暗炎喷发分散", ActionId.暗炎喷发_结算, slot, new[]
                    {
                    slot
                    }, slot));
                else if (debuff == CrystalDebuff.RedWind)
                {
                    var expected = RedSide[slot] == -NorthSlowSide ? WaterGroup : new[]
                    {
                        slot
                    };
                    var mechanic = Targeted("黑暗暴风击退", ActionId.黑暗暴风, slot, expected, slot, ActionArea.Circle(15));
                    var visual = mechanic.Visual;

                    mechanic.Visual = result =>
                    {
                        var center = Eden.Party[target].Pos;
                        visual(result);
                        SimKnockback.Resolve(Scheduler, result.HitActors, KnockbackEffect.Radial(center, 30, 0.8f),
                            exclude: Eden.Party[target], suspendFor: 0.9);
                    };

                    mechanics.Add(mechanic);
                }
                else
                {
                    // 该动作没有预兆行；内圈按上游机制定义取 3 米，外圈仍读取技能表。
                    var mechanic = Avoid(Roles[slot] + " 的黑暗冰封", ActionArea.FromAction(ActionId.黑暗冰封, innerRadius: 3), Eden.Party[slot].JudgementPosition, target: slot);
                    mechanic.Visual = result => Effect(target, ActionId.黑暗冰封, target, result.HitActors);
                    mechanics.Add(ProtectCrystal(mechanic, slot));
                }
            }

            Eden.EntityManager.RunMechanic(new MechanicGroup(mechanics)
            {
                Name = "冰风暗同时结算"
            });
        }

        private void WatchHeads()
        {
            var time = Now;

            if (time > 50.8)
                return;

            for (var index = 0; index < 2; index++)
            {
                if (_heads[index] == null || _headHits[index] >= 2)
                    continue;

                var side = index == 0 ? -1 : 1;
                var position = HeadPosition(side, time);
                _heads[index].ActorMove(new Vector3(position, 0), Heading(HeadPosition(side, time + 0.1) - position), 30);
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

            Scheduler.ScheduleAfter(0.1, WatchHeads, "龙头与白圈接触检查");
        }

        private int? FindContact(Vector2 center, float radius, Func<int, bool> eligible)
            => Enumerable.Range(0, Eden.Party.Count).Where(eligible)
                .Select(slot => (Slot: slot, Position: Eden.Party[slot].JudgementPosition))
                .Where(member => Vector2.Distance(member.Position, center) <= radius)
                .OrderBy(member => Vector2.DistanceSquared(member.Position, center))
                .Select(member => (int?)member.Slot).FirstOrDefault();

        private void TouchHead(int head, int slot, Vector2 center)
        {
            var side = head == 0 ? -1 : 1;
            var expected = Red(_headHits[head] == 0 ? CrystalDebuff.RedIce : CrystalDebuff.RedWind, side);
            var area = ActionArea.FromAction(ActionId.圣龙气息);
            var name = $"{Roles[slot]} 的第 {_headHits[head] + 1} 次龙头接触爆炸";

            Eden.EntityManager.RunMechanic(ProtectCrystal(new AreaMechanic(name, area, center)
            {
                RequiredPlayers = 1,
                Check = members => slot != expected ? "该龙头应由 " + Roles[expected] + " 接触。" : null,
                Visual = result =>
                {
                    var helper = _helpers[16 + head];
                    // 辅助施法者立即定位到本次碰撞处；ActorMove 的插值尚未结束时不能播放原地特效。
                    helper.ActorSetPos(new Vector3(center, 0), 0);
                    // 实战的圣龙气息用 ActionEffect8，单人命中也记录 16 行。
                    helper.Execute(ActionId.圣龙气息, result.HitActors, packetTargetCapacity: 8);
                },
                Failed = result =>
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
                },
                Succeeded = result =>
                {
                    CleanseDragonCurse(slot);
                    _headHits[head]++;

                    if (_headHits[head] == 2)
                    {
                        _heads[head].Execute(ActionId.龙头_退场);
                        Scheduler.ScheduleAfter(0.7, () =>
                        {
                            _heads[head].Entity.DisableDraw();
                            Eden.EntityManager.SetEnemyListVisibility(_heads[head], false);
                        }, "龙头消失", finishOnMechanicFailure: true);
                        foreach (var move in RedWindRoute(Eden.Party[slot].Pos, Now))
                            Scheduler.Schedule(_origin + move.Start, () => Move(slot, move.Area, move.Arrival, urgent: true), "红风撞头后沿南侧撤离");
                    }
                    else
                    {
                        _heads[head].ActorControl(Simulant.Game.ActorControlCategory.SetModelScale, 4);
                        foreach (var move in RedIceRoute(side, Now))
                            Scheduler.Schedule(_origin + move.Start, () => Move(slot, move.Area, move.Arrival, urgent: true), "红冰撞头后撤离");
                    }

                    var number = PuddleNumber(slot);
                    Scheduler.ScheduleAfter(1, () => SpawnPuddle(number, center), "龙头留下白圈");
                }
            }, slot));
        }

        private void SpawnPuddle(int number, Vector2 center)
        {
            var index = number - 1;
            _puddlePositions[index] = center;
            _puddles[index] = Eden.EntityManager.SpawnEObj(new EventObjectSpawnSpec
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
            var puddle = _puddles[index];
            puddle.SetEventState(7);
            // 先让已吃掉的白圈消退；停止模拟时也由实体管理器回收，不遗留 EObj 槽位。
            Scheduler.ScheduleAfter(2, () => Eden.EntityManager.Delete(puddle), "回收已消退的白圈");

            if (slot != BlueOrder[index])
            {
                Report(MechanicError.Targeted($"{index + 1} 号白圈", new[]
                {
                    BlueOrder[index]
                }, new[]
                {
                    slot
                }, slot)
                    .WithAttribution(new[]
                {
                    slot
                }, "自身吃了其他编号的白圈"));
                throw new SimMechanicFailedException("白圈分配", "蓝色队员未按头标吃圈。");
            }

            if (slot != Self)
            {
                // 光波还未离开右侧时先等候，之后跨进已爆炸的条带；南侧圈要在纵向第一道前撤出。
                var leave = LeavePuddle(Eden.Party[slot].Pos, Now);
                Scheduler.Schedule(_origin + leave.Start, () => Move(slot, leave.Area, leave.Arrival, urgent: true), "吃白圈后撤出下一道光波");
            }
        }

        private StatusId DragonCurseStatus(int slot) => IsRed(slot) ? StatusId.圣龙爪 : StatusId.圣龙牙;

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

            Report(MechanicError.Rule(name, missing, "倒计时结束前未解除龙咒。")
                .WithAttribution(missing, "自身没有及时撞龙头或吃白圈"));
            throw new SimMechanicFailedException(name, "龙咒尚未解除。");
        }

        private void CheckArena()
        {
            var outside = Enumerable.Range(0, 8).Where(i => Vector2.DistanceSquared(Eden.Party[i].JudgementPosition, Center) > 400).ToArray();
            if (outside.Length != 0)
            {
                foreach (var slot in outside)
                    Report(MechanicError.Boundary("电网", slot));

                throw new SimMechanicFailedException("电网即死", "有人触碰场外电网。", alreadyReported: true);
            }

            Scheduler.ScheduleAfter(0.1, CheckArena, "电网即死检查");
        }

        private void PlayStackHit(ActionId action, int target, PartySnapshot snapshot)
        {
            var hits = snapshot.InArea(ActionArea.FromAction(action), snapshot.Get(target).Position);
            Effect(target, action, target, hits.Select(member => member.Actor));
        }

        private void ResolveSpiritTaker()
        {
            var hit = new 碎灵一击(Eden.EntityManager, Self, Eden.Crystal, Random);
            var target = hit.Target;
            var mechanic = Targeted(碎灵一击.Name, ActionId.碎灵一击_结算, target.Slot, new[] { target.Slot }, 0,
                hit.Area, hit.KnockbackFrom(target.Actor.Pos));
            mechanic.Started = _ => Eden.Oracle.ExecuteActionEffect(ActionId.碎灵一击_结算, target.Actor);
            hit.Resolve(mechanic);
        }

        private void BeginWing(int wave)
        {
            var positions = Eden.Party.Select(actor => actor.JudgementPosition).ToArray();
            var order = FrontFour(positions, wave, wave == 0 ? FirstSide : SecondSide);
            var front = order.Take(4).ToArray();

            // 回放：ActionEffect 为 53.241 / 57.697 秒，击退移动从 54.625 / 59.065 秒开始。
            SimKnockback.Resolve(Scheduler, Eden.Party, KnockbackEffect.DirectionalFromRow(Heading(WaveDirection(wave)), 108),
                movementAt: _origin + (wave == 0 ? 54.625 : 59.065),
                beforeMovement: () =>
                {
                    if (wave == 0)
                        _firstFront = front;
                    foreach (var slot in front)
                        Status(slot, StatusId.魔法受伤加重, 6);
                },
                afterMovement: () => CheckWingOrder(wave, order, front), name: "圣翼命中与击退");
            Eden.Shiva.Execute(ActionId.神圣之翼_击退);

            foreach (var actor in Eden.Party)
                actor.SuspendBehavior(wave == 0 ? 6.9 : 2.4);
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

                Report(MechanicError.Rule($"第 {wave + 1} 次圣翼排队", front,
                    wrongTank ? (tankCount == 2 ? "最前两位必须都是坦克。" : "最前方必须是坦克。") : "两次击退的前四人应互补，重复进入前排会受到易伤伤害。")
                    .WithAttribution(offenders.Distinct(), "自身排队位置不正确"));
                throw new SimMechanicFailedException("圣翼排队", "坦克或前四人顺序错误。");
            }

            if (wave == 1)
                // 等击退落地及延迟的电网检查完成，避免尚未判定出界就先显示成功。
                Scheduler.ScheduleAfter(0.9 + Eden.EntityManager.SelfJudgementAdvance, () =>
                {
                    if (_mistakes != 0 || !Eden.Party[Self].IsActive)
                        return;

                    try
                    {
                        VfxManager.ShowLockOn(Eden.Party[Self].Address, "m0489trg_a0c");
                    }
                    catch (Exception ex)
                    {
                        _host.LogWarning("[时间结晶] 成功提示特效显示失败：" + ex.Message);
                    }
                }, "两次圣翼击退完成提示");
        }

        private SimTimeline BuildMechanicTimeline()
        {
            var timeline = new SimTimeline();

            timeline.At(0, () =>
            {
                Map(0x28, 0x20);
                float? castTime = FastOpening ? 1f : (float?)null;
                Eden.Oracle.Cast(ActionId.时间结晶_暗, castTime: castTime);
                Eden.Shiva.Cast(ActionId.时间结晶_光, castTime: castTime);
            }, "暗之巫女与希瓦的时间结晶双读条");

            timeline.At(10.8, Assign, "施加随机点名与蓝色头标");

            timeline.At(11, () =>
            {
                foreach (var actor in _sand)
                {
                    actor.EnableDraw();
                    Eden.EntityManager.SetEnemyListVisibility(actor, true);
                }

                for (uint i = 0x22; i <= 0x27; i++)
                    Map(i, 2);

                Eden.Crystal.Actor.Cast(ActionId.忘却的此岸);
            }, "沙漏与北侧水晶");

            timeline.At(13.1, () =>
            {
                Eden.Shiva.SetTargetable(false);
                // 回放通过隐藏时间轴离场，不能只关闭当前绘制对象。
                Eden.Shiva.ActorControl(ActorControlCategory.PlayActionTimeline, 0x11E5);
            }, "希瓦离场");

            timeline.At(14.169, () =>
            {
                Eden.Oracle.SetTargetable(false);

                for (var i = 0; i < 6; i++)
                {
                    var wave = HourglassWave(i);

                    if (wave != 1)
                        _sand[i].TetherTo(Eden.Oracle, wave == 0 ? 134u : 133u);
                }
            }, "沙漏加减速连线");

            timeline.At(14.252, () =>
            {
                SpawnHeads();
                Eden.Oracle.Cast(ActionId.限速);
            }, "龙头生成与时间加减速");

            timeline.At(15.903, () =>
            {
                for (uint i = 0x22; i <= 0x27; i++)
                    Map(i, 0x20);
            }, "时间结晶地板连线");

            timeline.At(18.9, WatchHeads, "检查龙头与白圈接触");

            timeline.At(19.739, () =>
            {
                for (var i = 0; i < 6; i++)
                {
                    var wave = HourglassWave(i);

                    if (wave == 1)
                        continue;

                    _sand[i].CancelTether();
                    _helpers[i].ExecuteActionEffect(wave == 0 ? ActionId.神速 : ActionId.减速, _sand[i]);
                }
            }, "沙漏速度变化");

            for (var i = 0; i < 6; i++)
            {
                var index = i;
                var wave = HourglassWave(i);
                var start = SandCasts[wave];
                var delay = (float)(SandHits[wave] - start - 1.2);
                timeline.At(start, () => _sand[index].Cast(ActionId.巨漩涡, castTime: 1.2f, effectDelay: delay), "沙漏预兆");
            }

            for (var wave = 0; wave < 3; wave++)
            {
                var index = wave;
                timeline.At(SandHits[wave], () => ResolveSand(index), $"第 {wave + 1} 组沙漏判定");
                var slots = wave == 0 ? new uint[]
                {
                    0x22,
                    0x25
                }

                : (wave == 2) == (Purple == CrystalPurple.MainDiagonal) ? new uint[]
                {
                    0x24,
                    0x27
                }

                : new uint[]
                {
                    0x23,
                    0x26
                };

                // 第三次预告与水分摊结算同时发生。
                timeline.At(22.888 - (2 - wave) * 2.023, () =>
                {
                    foreach (var slot in slots)
                        Map(slot, 0x80);
                }, "地板时间线预告");

                timeline.At(new[]
                {
                    20.372,
                    25.904,
                    31.076
                }[wave], () =>
                {
                    foreach (var slot in slots)
                        Map(slot, 0x200);
                }, "地板时间线消退");
            }

            foreach (var side in new[]
            {
                -1,
                1
            })
            {
                var groupSide = side;
                var enter = SandHits[0] + Random.NextDouble();
                timeline.At(enter, () =>
                {
                    Move(Red(CrystalDebuff.RedWind, groupSide), Wind(groupSide), enter + 1, urgent: true);

                    if (groupSide == -NorthSlowSide)
                        foreach (var slot in WaterGroup.Where(i => !IsRed(i)))
                            Move(slot, WindApproach, enter + 1, urgent: true);
                }, "沙漏爆炸后红风与同组蓝色队员穿入");

                if (groupSide == -NorthSlowSide)
                    timeline.At(enter + 1, () =>
                    {
                        var wind = Eden.Party[Red(CrystalDebuff.RedWind, groupSide)];
                        foreach (var slot in WaterGroup.Where(i => !IsRed(i) && i != Self))
                            Eden.Party[slot].FollowForMechanic(() => WindRider(wind.Pos), _origin + 24.837);
                    }, "穿入一秒后蓝组持续对准红风");
            }

            timeline.At(22.888, ResolveWater, "黑暗狂水四人分摊");
            timeline.At(22.888, () => Eden.Oracle.ActorControl(ActorControlCategory.PlayActionTimeline, 4576), "暗之巫女隐藏");
            timeline.At(42.026, () => Eden.Oracle.ActorControl(ActorControlCategory.PlayActionTimeline, 4564), "暗之巫女显现");

            AddJump(timeline, Eden.Shiva, ActionId.跳跃_光, 26.986, 27.702, WaveStart(0), 27.985);
            AddJump(timeline, Eden.Shiva, ActionId.跳跃_光, 33.456, 34.173, WaveStart(1), 34.423);
            AddJump(timeline, Eden.Shiva, ActionId.跳跃_光, 45.309, 45.942, Center, 46.226);

            timeline.At(24.837, () =>
            {
                // 回放先将希瓦放回场中，再播放 warp/warp_end，随后才到场边释放光波。
                Eden.Shiva.ActorSetPos(new Vector3(Center, 0), 0);
                Eden.Shiva.ActorControl(ActorControlCategory.PlayActionTimeline, 0x1E43);
                ResolveIceWindDark();
            }, "希瓦显现与冰、风、暗同时结算");

            timeline.At(24.94, () =>
            {
                // 在击退期间提交目标，实体从完整落点规划，结束后自行开始跑步。
                foreach (var slot in BlueOrder)
                    Move(slot, StackFor(slot), 27.6, urgent: true);
            }, "击退后五人分摊");

            timeline.At(25.8, () =>
            {
                foreach (var side in new[]
                {
                    -1,
                    1
                }

                )
                    Move(Red(CrystalDebuff.RedWind, side), side == NorthSlowSide ? WindWait : RedHead(side), 27.2, urgent: true);
            }, "红风等候撞头");

            timeline.At(27.5, () => Move(Red(CrystalDebuff.RedWind, NorthSlowSide), RedHead(NorthSlowSide), 29.5, urgent: true), "第二轮沙漏后红风撞头");
            timeline.At(27.7, () => CheckCleansed(Enumerable.Range(0, 8).Where(i => Debuffs[i] == CrystalDebuff.RedIce), "红冰龙头"), "红冰清除检查");
            timeline.At(27.885, ResolveEarth, "黑暗神圣五人分摊");

            timeline.At(27.98, () =>
            {
                foreach (var slot in BlueOrder)
                    Move(slot, NorthRest, 32.1, urgent: true);
            }, "躲避最后一组沙漏与龙头爆炸");

            AddWaveTimeline(timeline);
            AddPuddleRoutes(timeline);

            timeline.At(41.875, () =>
            {
                for (var i = 0; i < 8; i++)
                    ClearStatus(i, StatusId.延迟咏唱寂灭);

                Helper(18, Center).Execute(ActionId.寂灭);
            }, "寂灭");

            timeline.At(RewindTime, SaveRewind, "记录回返位置");

            timeline.At(44.16, () =>
            {
                Eden.Oracle.ActorMove(new Vector3(Center + new Vector2(0, 5), 0), 0, 0);
                Eden.Oracle.Cast(ActionId.碎灵一击_读条, castTime: 2.7f, effectDelay: 0.282f);
            }, "碎灵一击读条");

            timeline.At(RewindTime, () => MoveAll(Spread, SpreadArrival, urgent: true), "回返记录后分散");

            timeline.At(46.609, () =>
            {
                Eden.Shiva.FaceNetwork(Heading(WaveStart(0) - Center));
                Eden.Shiva.Cast(ActionId.神圣之翼_首段, castTime: 4.4f, effectDelay: 0.283f);
            }, "第一次圣翼读条");

            timeline.At(47.375, ResolveSpiritTaker, "碎灵一击选人与跳跃判定");
            timeline.At(47.776, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    ClearStatus(slot, StatusId.延迟咏唱_计时);
            }, "移除回返头顶计时图标");
            if (IsY)
            {
                for (var slot = 0; slot < 8; slot++)
                {
                    if (slot == Self)
                        continue;

                    var member = slot;
                    timeline.At(ReturnDebuffEnd - 1 - Random.NextDouble() * 2,
                        () => Eden.EntityManager.UseKnockbackImmunity(Eden.Party[member]), "假队员使用防击退");
                }
            }

            timeline.At(ReturnDebuffEnd, PrepareReturn, "回返结束与眩晕");
            timeline.At(51.774, Return, "回返传送动画");
            timeline.At(52.758, () => WingCast(0), "第一次圣翼击退预备");
            timeline.At(53.241, () => BeginWing(0), "第一次圣翼演出与判定锁定");
            timeline.At(55.343, () => Eden.Shiva.Cast(ActionId.神圣之翼_后续, castTime: 0.2f, effectDelay: 0.25f), "第二次圣翼读条");
            timeline.At(57.264, () => WingCast(1), "第二次圣翼击退预备");
            timeline.At(57.697, () => BeginWing(1), "第二次圣翼演出与判定锁定");

            timeline.At(60.2, () =>
            {
                for (var i = 0; i < 8; i++)
                    ClearStatus(i, StatusId.眩晕);

                MoveAll(AkhMorn, 66.9, 71.5);
            }, "击退落地后左右分组");

            timeline.At(61.55, () =>
            {
                for (uint i = 0x22; i <= 0x27; i++)
                    Map(i, 8);

                foreach (var actor in _sand)
                    Eden.EntityManager.SetEnemyListVisibility(actor, false);

                Map(0x28, 0x40);
            }, "回场前场地效果");

            AddJump(timeline, Eden.Shiva, ActionId.跳跃_光, 61.715, 62.483, Center + new Vector2(-3.54f, 0), 62.701);
            AddJump(timeline, Eden.Oracle, ActionId.跳跃_暗, 61.715, 62.299, Center + new Vector2(3.54f, 0));

            timeline.At(63.018, () =>
            {
                Eden.Shiva.SetTargetable(true);
                Eden.Oracle.SetTargetable(true);
            }, "双 Boss 可选中");

            timeline.At(63.118, () =>
            {
                Eden.Shiva.Cast(ActionId.死亡轮回_光读条, target: Eden.MT);
                Eden.Oracle.Cast(ActionId.死亡轮回_暗读条, target: Eden.ST);
                Eden.Shiva.ActorControl(ActorControlCategory.PlayVoiceLine, 0x7D34D9);
            }, "死亡轮回双读条");

            // 结尾只演出：死亡轮回分别点 MT、ST，无尽顿悟固定点 MT。
            for (var hit = 0; hit < 4; hit++)
                timeline.At(68.018 + hit * 1.1, () =>
                {
                    var snapshot = PartySnapshot.Capture(Eden.Party);
                    PlayStackHit(ActionId.死亡轮回_光结算, 0, snapshot);
                    PlayStackHit(ActionId.死亡轮回_暗结算, 1, snapshot);
                }, $"死亡轮回第 {hit + 1} 次演出");

            timeline.At(71.418, () =>
            {
                Eden.Shiva.Cast(ActionId.无尽顿悟_光读条, target: Eden.MT);
                Eden.Oracle.Cast(ActionId.无尽顿悟_暗读条, target: Eden.MT);
                MoveAll(_ => MornAfah, 75.8, 79);
            }, "无尽顿悟双读条与八人集合");

            timeline.At(78.318, () => PlayStackHit(ActionId.无尽顿悟_光结算, 0, PartySnapshot.Capture(Eden.Party)), "无尽顿悟演出");

            timeline.At(81, () =>
            {
                foreach (var actor in Eden.Party)
                    actor.SuspendBehavior(3600);

                _host.LogSim($"[时间结晶] 流程结束，记录 {_mistakes} 项失误。点击停止可回收实体、头标和场地标点。");
            }, "时间结晶流程结束");

            return timeline;
        }

        private void AddJump(SimTimeline timeline, SimActor actor, ActionId action, double start, double landing,
            Vector2 destination, double? wyrmLanding = null)
        {
            var heading = 0f;
            timeline.At(start, () =>
            {
                heading = Heading(destination - actor.Pos);
                actor.StopCasting();
                actor.ExecuteActionEffectAt(action, new Vector3(destination, 0), heading, 1.1f);
            }, "Boss 跳跃技能演出");
            timeline.At(landing, () => actor.ActorMove(new Vector3(destination, 0), heading, 90), "Boss 跳跃落点");
            if (wyrmLanding.HasValue)
                timeline.At(wyrmLanding.Value, () => Eden.Wyrm.ActorMove(new Vector3(destination, 0), heading, 60), "圣龙跟随落点");
        }

        private void AddWaveTimeline(SimTimeline timeline)
        {
            for (var wave = 0; wave < 2; wave++)
                for (var step = 0; step < 4; step++)
                {
                    var w = wave;
                    var s = step;
                    var hit = WaveHits[w][s];

                    var start = WaveCasts[w][s];
                    var duration = step == 0 ? 2.7f : 1.7f;
                    var delay = (float)(hit - start - duration);
                    timeline.At(start, () =>
                    {
                        var pos = WavePosition(w, s);
                        var heading = Heading(WaveDirection(w));

                        if (s == 0)
                        {
                            Eden.Shiva.FaceNetwork(heading);
                            Eden.Shiva.Cast(ActionId.光之巨浪_读条, omenPosition: new Vector3(pos, 0), omenHeading: heading,
                                castTime: duration, effectDelay: delay);
                            Eden.Party[Self].Entity.PlayPositionVfx(2269, new Vector3(pos, 0));
                        }

                        Helper(8 + w * 4 + s, pos, heading).Cast(s == 0 ? ActionId.光之巨浪_首段 : ActionId.光之巨浪_后续,
                            omenPosition: new Vector3(pos, 0), omenHeading: heading, castTime: duration, effectDelay: delay);
                    }, "光波预兆与读条");

                    timeline.At(hit, () => ResolveWave(w, s), $"第 {w + 1} 组光波第 {s + 1} 次");
                }
        }

        private void AddPuddleRoutes(SimTimeline timeline)
        {
            timeline.At(32.46, () =>
            {
                var puddles = Enumerable.Range(0, 4).Select(i => _puddles[i] == null ? PuddleDefault(i + 1) : _puddlePositions[i]).ToArray();

                for (var slot = 0; slot < 8; slot++)
                {
                    var member = slot;

                    foreach (var move in RewindRoute(slot, Eden.Party[slot].Pos, puddles))
                        Scheduler.Schedule(_origin + move.Start, () => Move(member, move.Area, move.Arrival, urgent: true), "光波、白圈与回返走位");
                }
            }, "按白圈实际位置安排光波走位");
        }

        private void WingCast(int wave)
        {
            Eden.Shiva.ActorMove(new Vector3(WaveStart(wave), 0), Heading(WaveDirection(wave)), 0);
            Eden.Shiva.Cast(ActionId.神圣之翼_击退);
        }

        private void SaveRewind()
        {
            CheckCleansed(Enumerable.Range(0, 8), "红蓝龙咒解除");

            for (var slot = 0; slot < 8; slot++)
            {
                _returnPoints[slot] = new ReturnPoint(Eden.Party[slot]);
                _returnPoints[slot].ShowTo(Eden.Party[Self]);
                ClearStatus(slot, StatusId.延迟咏唱回返_时间结晶);
                Status(slot, StatusId.回返, 7);
            }
        }

        private void PrepareReturn()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                var actor = Eden.Party[slot];
                actor.SuspendBehavior(9.3);
                ClearStatus(slot, StatusId.回返);
                Status(slot, StatusId.眩晕, 9);
            }

            for (var number = 1; number <= 4; number++)
                Mark(number, 0xE0000000);
            _markersOwned = false;
        }

        private void Return()
        {
            // 回放在眩晕后 1.015 秒传送。
            for (var slot = 0; slot < 8; slot++)
                _returnPoints[slot].Return(Eden.Party[slot]);
        }

        private static Vector2 Center => Scene.Center;
        internal static readonly string[] Roles =
        {
            "MT",
            "ST",
            "H1",
            "H2",
            "D1",
            "D2",
            "D3",
            "D4"
        };
        internal static readonly int[] LeftParty =
        {
            0,
            2,
            4,
            6
        };
        internal static readonly int[] RightParty =
        {
            1,
            3,
            5,
            7
        };
        // 各位分别对应 MT、ST、H1、H2、D1–D4 的优先级，数值越小越靠左。
        internal const string DefaultRedPriority = "34125678";
        internal CrystalDebuff[] Debuffs;
        internal readonly int[] RedSide = new int[8];
        internal int NorthSlowSide, FirstSide, SecondSide;
        internal int[] BlueOrder;
        internal bool IsY => Solution == CrystalSolution.YAntiKnockback;
        internal const double RewindTime = 43.759;
        internal const double ReturnDebuffEnd = 50.759;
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

        internal static StatusId DebuffStatus(CrystalDebuff kind) => kind == CrystalDebuff.RedWind ? StatusId.延迟咏唱黑暗暴风 :
            kind == CrystalDebuff.BlueWater ? StatusId.延迟咏唱黑暗狂水 : kind == CrystalDebuff.BlueEarth ? StatusId.延迟咏唱黑暗神圣 :
            kind == CrystalDebuff.BlueDark ? StatusId.延迟咏唱暗炎喷发 : StatusId.延迟咏唱黑暗冰封;
        internal static string Label(CrystalDebuff kind) => kind == CrystalDebuff.RedWind ? "红风" : kind == CrystalDebuff.RedIce ? "红冰" :
            kind == CrystalDebuff.BlueWater ? "蓝水" : kind == CrystalDebuff.BlueEarth ? "蓝土" : kind == CrystalDebuff.BlueDark ? "蓝暗" : "蓝冰";
        internal static Vector2 Polar(float radius, double degrees) => Center + Direction(degrees) * radius;
        internal static Vector2 Direction(double degrees) => new Vector2((float)Math.Sin(Deg(degrees)), (float)Math.Cos(Deg(degrees)));
        internal static SimPosition Circle(Vector2 point, float tolerance = 1) => SimPosition.Ellipse(point, tolerance);
        internal static SimPosition Sector(float radius, double degrees, float dr = 0.3f, double dtheta = 0.6)
            => SimPosition.AnnularSector(Center, radius, Deg(degrees), dr, Deg(dtheta));

        internal SimPosition Initial(int slot)
        {
            if (Debuffs[slot] == CrystalDebuff.RedIce)
                return Circle(Polar(13, 90 * RedSide[slot]), 0.8f);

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
            var origin = Center + 16.904352f * Direction(sandHeading)
                + (openingSide * 10.502559f) * Direction(sandHeading + 90);
            // 取 0–2.7 米与 ±13°，离场边和沙漏最近约为 0.064 米和 0.048 米。
            return SimPosition.AnnularSector(origin, 1.35f, Deg(sandHeading + openingSide * 138), 1.35f, Deg(13));
        }
        internal SimPosition Stack => Sector(16, 135 * NorthSlowSide, 3, 7);
        // 点名者缩小随机区；距水晶的最小距离约 11.15 米，与参与者最远相距 4.97 米。
        internal SimPosition StackFor(int slot) => Debuffs[slot] == CrystalDebuff.BlueEarth
            ? Sector(16, 135 * NorthSlowSide, 1, 3) : Stack;
        // 跨线窗口不足一秒：等待区靠近中线，南北保留随机性，东西限制最大横移路程。
        internal SimPosition NorthRest => SimPosition.Ellipse(Center + new Vector2(-3 * NorthSlowSide, -6.5f), 0.9f, 0.35f);
        // 红风留在正南，先横向躲光波，不能从另一名红风的撞头位置穿回场中。
        internal SimPosition SouthRest => SimPosition.Ellipse(Canonical(-2, 18.5f), 0.4f, 0.25f);

        internal SimPosition Wind(int side) => Circle(Polar(19, 30 * side), 0.9f);
        internal SimPosition WindApproach => Circle(Polar(17.5f, -30 * NorthSlowSide), 0.9f);
        internal SimPosition WindRider(Vector2 wind)
        {
            // 随实际红风位置平移，中轴固定朝场内，不随红风偏离预设中心而转向。
            return SimPosition.AnnularSector(wind, 2, Math.PI - Deg(35 * NorthSlowSide),
                0.9f, Deg(15));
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
            var retreatEnd = contactTime + Vector2.Distance(position, edge) / 6 + 0.2;
            yield return new RouteStep(contactTime, retreatEnd, SimPosition.Ellipse(edge, 0.25f, 0));
            yield return new RouteStep(retreatEnd, 32.1, SouthRest);
        }

        internal SimPosition RedHead(int side) => Circle(Polar(13, 33 * side), 0.9f);

        internal Vector2 Hourglass(int index) => Polar(11, index * 60);
        internal int HourglassWave(int index)
        {
            if (index == 0 || index == 3)
                return 0;

            var point = Hourglass(index) - Center;
            return Math.Sign(point.X) == Math.Sign(-point.Y) * NorthSlowSide ? 2 : 1;
        }

        internal static readonly double[] SandCasts =
        {
            20.472, 26.004, 31.191
        };
        internal static readonly double[][] WaveCasts =
        {
            new[]
            {
                28.355, 31.391, 33.456, 35.507
            },
            new[]
            {
                34.706, 37.790, 39.858, 41.942
            }
        };

        internal static readonly double[] SandHits =
        {
            21.955,
            27.436,
            32.423
        };
        internal static readonly double[][] WaveHits =
        {
            new[]
            {
                31.324,
                33.373,
                35.423,
                37.507
            },
            new[]
            {
                37.723,
                39.791,
                41.826,
                43.842
            }
        };
        internal Vector2 WaveStart(int wave) => Center + (wave == 0 ? new Vector2(FirstSide * 20, 0) : new Vector2(0, SecondSide * 20));
        internal Vector2 WaveDirection(int wave) => wave == 0 ? new Vector2(-FirstSide, 0) : new Vector2(0, -SecondSide);
        internal Vector2 WavePosition(int wave, int step) => WaveStart(wave) + WaveDirection(wave) * (step * 10);
        internal Vector2 HeadPosition(int side, double time) => Polar(13, side * (171 - Math.Max(0, time - 18.9) * 13));
        internal Vector2 PuddleDefault(int number) => number == 1 ? Polar(13, 90) : number == 2 ? Polar(13, 33) : number == 3 ? Polar(13, -33) : Polar(13, -90);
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

            yield return new RouteStep(37.8, IsY ? 39.7 : 41, Circle(staging));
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

            var left = LeftParty.Contains(slot);
            // 两列在两个坐标轴上的前后关系相反；各轴第一人是坦克，前四人互补。
            var firstGroup = (FirstSide == SecondSide) == left;
            var rank = Array.IndexOf(left ? LeftParty : RightParty, slot);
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

            var firstGroup = (FirstSide == SecondSide) == LeftParty.Contains(slot);
            // 双 T 贴边，近战留在侧后，治疗略退，远程展开；两列按原回返分工就近散开。
            var position = slot < 2 ? (firstGroup ? new Vector2(16, 8) : new Vector2(11, 14)) :
                slot < 4 ? (firstGroup ? new Vector2(13, -4) : new Vector2(-7, 9)) :
                slot < 6 ? (firstGroup ? new Vector2(6, -2) : new Vector2(-5, 2)) :
                firstGroup ? new Vector2(10, -12) : new Vector2(-15, 5);
            return Circle(Center + new Vector2(FirstSide * position.X, SecondSide * position.Y), 1);
        }

        internal bool WingTanksCorrect(int[] order, int wave)
            => order.Take(IsY && wave == 1 ? 2 : 1).All(slot => slot < 2);

        internal static SimPosition AkhMorn(int slot) => Circle(Center + new Vector2(LeftParty.Contains(slot) ? -5 : 5, 3));
        internal static SimPosition MornAfah => Circle(Center + new Vector2(0, 4));

        internal static int[] FrontFour(Vector2[] positions, int wave, int side)
            => Enumerable.Range(0, 8).OrderByDescending(i => side * (wave == 0 ? positions[i].X : positions[i].Y)).ToArray();
    }
}
