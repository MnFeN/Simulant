using Simulant.Content.U7a.Abilities;
using Simulant.Content.U7a.Entities;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths.Angles;

namespace Simulant.Content.U7a.Presets
{
    [PhaseSelectionOrder(4.2)]
    internal sealed class P42时间结晶 : SimPresetBase
    {
        public override int TerritoryId => 1238;
        public override string Name => "P4-2 时间结晶";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 15);
        public override PhaseData Phase => U7a.P4;
        public override int Level => 100;
        public override Type SimLogicType => typeof(CrystallizeTimeLogic);
        public override WaymarkLayout Waymarks => U7a.Waymarks;
        public override string Description => 
            "红色同点名按优先级，高左低右；\n" +
            "蓝色固定土水冰暗分别标记 1、2、3、4，面朝南侧从左至右吃白圈。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            new ComboBoxOption<int>(nameof(CrystallizeTimeLogic.PlayerSlot), "自身职能", 1,
                new Map<int>
            {
                [1] = "MT", [2] = "ST", [3] = "H1", [4] = "H2", [5] = "D1", [6] = "D2", [7] = "D3", [8] = "D4"
            }),
            new ComboBoxOption<CrystalSolution>(nameof(CrystallizeTimeLogic.Solution), "解法", CrystalSolution.YAntiKnockback,
                new Map<CrystalSolution>
            {
                [CrystalSolution.Knockback] = "正攻击退", [CrystalSolution.YAntiKnockback] = "Y 字防击退逃课"
            }),
            new ComboBoxOption<string>(nameof(CrystallizeTimeLogic.RedPriority), "红组优先级", P42时间结晶Plan.DefaultRedPriority,
                new Map<string>
                {
                    ["12345678"] = "MT-D4", 
                    ["34125678"] = "H1 H2 MT ST D1-4（国服）",
                    ["43215678"] = "H2 H1 ST MT D1-4（美服）", 
                    ["23184567"] = "H1 MT ST D1-4 H2（日服）"
                },
                "红冰、红风各自比较优先级，高优先级去左，低优先级去右。"),
            new ComboBoxOption<CrystalDebuff>(nameof(CrystallizeTimeLogic.InitialDebuff), "初始点名", CrystalDebuff.Random,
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
            new ComboBoxOption<CrystalWave>(nameof(CrystallizeTimeLogic.Wave), "光波起始方向", CrystalWave.Random,
                new Map<CrystalWave>
                {
                    [CrystalWave.Random] = "随机", 
                    [CrystalWave.LeftUp] = "左 - 上", 
                    [CrystalWave.LeftDown] = "左 - 下",
                    [CrystalWave.RightUp] = "右 - 上", 
                    [CrystalWave.RightDown] = "右 - 下"
                }),
            new ComboBoxOption<CrystalPurple>(nameof(CrystallizeTimeLogic.Purple), "紫线方向", CrystalPurple.Random,
                new Map<CrystalPurple>
                {
                    [CrystalPurple.Random] = "随机", 
                    [CrystalPurple.MainDiagonal] = "主斜向（＼）", 
                    [CrystalPurple.AntiDiagonal] = "副斜向（／）"
                }),
            new CheckBoxOption(nameof(CrystallizeTimeLogic.FastOpening), "开场读条加速", false,
                "开场咏唱缩短为 1 秒，后续机制同步提前。")
        };
    }

    internal sealed partial class CrystallizeTimeLogic : SimLogicBase
    {
        [SimOption]
        internal int PlayerSlot { get; set; }

        [SimOption]
        internal CrystalSolution Solution { get; set; }

        [SimOption]
        internal CrystalDebuff InitialDebuff { get; set; }

        [SimOption]
        internal string RedPriority { get; set; } = P42时间结晶Plan.DefaultRedPriority;

        [SimOption]
        internal CrystalWave Wave { get; set; }

        [SimOption]
        internal CrystalPurple Purple { get; set; }

        [SimOption]
        internal bool FastOpening { get; set; }

        private int Self => PlayerSlot - 1;

        private P42时间结晶Plan _plan;
        private SimActor _shiva, _gaia, _wyrm;
        private 未来的碎片 _crystal;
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
        internal P4场景 BorrowedScene { get; set; }
        internal Action<Action<double>> StageSceneReady { get; set; }
        private double Now => Scheduler.ElapsedSeconds - _origin;
        private static Vector2 Center => P42时间结晶Plan.Center;

        /// <summary>双 Boss、圣龙及北侧水晶场景由转场接管。</summary>
        internal SimActor[] RetainedActors => new[]
        {
            _shiva, _gaia, _wyrm, _crystal?.Actor, BorrowedScene?.Gaia, BorrowedScene?.Ryne
        }.Where(actor => actor != null).ToArray();
        /// <summary>播放希瓦在阶段交界的动作。</summary>
        internal void PlayExitAction() => _shiva.ExecuteActionEffect(ActionId.希瓦转场, _shiva);
        internal void HideJunctionCrystal() => _crystal?.Actor.Entity.DisableDraw();
        /// <summary>本阶段已报告的失误次数。</summary>
        internal int Mistakes => _mistakes;

        public CrystallizeTimeLogic(PluginHost host, SimPresetBase preset) : base(host, preset)
        {
        }

        protected override void BuildTimeline(SimTimeline timeline)
        {
            // 双读条参考回放里，希瓦和盖娅已用到 V、W，后续沙漏和龙头接着分配。
            if (BorrowedScene == null)
                EntityManager.StartEnemyListLettersAt('V');
            _outsideArena = Array.Empty<int>();
            _plan = new P42时间结晶Plan(Self, InitialDebuff, Wave, Purple, Random, RedPriority, Solution);
            timeline.At(0, () => GeneratePartyMembers(PlayerSlot, PrepareActors), "准备时间结晶小队");
        }

        private void PrepareActors()
        {
            for (var slot = 0; BorrowedScene == null && slot < 8; slot++)
            {
                Party[slot].Pos = P42时间结晶Plan.Circle(Center, 5).Sample(Random);
                Party[slot].Heading = (float)Math.PI;
            }

            var countdown = StageOpeningCountdown;
            var actorReady = WhenAllActorsReady((BorrowedScene == null ? 6 : 0) + (IsStage ? 0 : _sand.Length) + _helpers.Length, () =>
            {
                if (countdown != null)
                {
                    countdown(() =>
                    {
                        _shiva.SetTargetable(true);
                        _gaia.SetTargetable(true);
                        EntityManager.SetEnemyListVisibility(_shiva, true);
                        EntityManager.SetEnemyListVisibility(_gaia, true);
                        SetShivaEnmity();
                        SetGaiaEnmity();
                        ApplyReplayOpening();
                        BeginEncounter();
                    });
                }
                else if (BorrowedScene == null)
                {
                    if (IsStage)
                        Scheduler.ScheduleAfter(3 - ReplayWeatherLead, ApplyReplayOpening, "时间结晶前天气与地板");
                    Scheduler.ScheduleAfter(3, () => BeginEncounter(), "开始时间结晶双读条");
                }
                else
                    StageSceneReady(origin => BeginEncounter(origin));
            });

            void SetShivaEnmity()
                => EntityManager.SetPartyEnmity(_shiva, alsoSetCombatTarget: false, 100, 40, 6, 6, 7, 7, 7, 7);

            void SetGaiaEnmity()
                => EntityManager.SetPartyEnmity(_gaia, alsoSetCombatTarget: false, 63, 100, 5, 5, 10, 10, 10, 10);

            void Spawn(uint id, uint name, Vector2 pos, Action<SimActor> accept, bool hidden = false, uint layout = 0, float heading = (float)Math.PI,
                ushort? modelCharaId = null, bool targetable = true)
                => EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = id,
                    BNpcNameId = name,
                    ModelCharaId = modelCharaId,
                    LayoutId = layout,
                    Pos = new Vector3(pos, 0),
                    Heading = heading,
                    Level = 100,
                    Targetable = !hidden && targetable,
                    EnemyListVisibility = targetable ? (bool?)null : false
                }, actor =>
                {
                    accept(actor);

                    if (hidden)
                        actor.Entity.DisableDraw();

                    actorReady();
                });

            if (BorrowedScene == null)
            {
                // Boss 就绪时登记回放开场仇恨，依次为 MT、ST、H1、H2、D1 至 D4。
                // 直接使用 Transformation 547 对应的圣龙模型，跳过 StanceChange 45 的变身动画。
                Spawn(17833, 12809, Center + new Vector2(0, 5), actor =>
                {
                    _shiva = actor;
                    if (countdown == null)
                        SetShivaEnmity();
                }, layout: 0xA55C01, heading: 0, modelCharaId: 4376, targetable: countdown == null);
                Spawn(17835, 9832, Center, actor =>
                {
                    _gaia = actor;
                    if (countdown == null)
                        SetGaiaEnmity();
                }, layout: 0xA55C02, targetable: countdown == null);

                未来的碎片.Spawn(EntityManager, Scheduler, UseCrystal, actorReady);

                Spawn(17834, 9324, Center + new Vector2(0, 5), actor =>
                {
                    _wyrm = actor;
                    actor.SetTargetable(false);
                }, heading: 0);
            }
            else
            {
                _shiva = BorrowedScene.Shiva;
                _gaia = BorrowedScene.Oracle;
                _wyrm = BorrowedScene.Wyrm;
                UseCrystal(BorrowedScene.Crystal);
            }

            if (!IsStage)
            {
                for (var i = _sand.Length - 1; i >= 0; i--)
                {
                    var index = i;
                    Spawn(17837, 9823, _plan.Hourglass(i), actor => _sand[index] = actor, true, 0xA55C04);
                }
            }

            SpawnHelpers(_helpers, new Vector3(Center, 0), actorReady);
        }

        private void SpawnReplayHourglasses()
        {
            for (var i = 0; i < _sand.Length; i++)
            {
                var index = i;
                var position = _plan.Hourglass(i);
                var inward = Center - position;
                EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = 17837, BNpcNameId = 9823, LayoutId = 0xA55C04, ModelCharaId = 476,
                    EventId = _host.ZoneService.ContentDirectorId, Level = 100, MaxHealthPoints = 188300,
                    Pos = new Vector3(position, 0), Heading = (float)Math.Atan2(inward.X, inward.Y),
                    Targetable = false, EnemyListVisibility = true
                }, actor => _sand[index] = actor);
            }
        }

        private void UseCrystal(SimActor actor)
            => _crystal = new 未来的碎片(actor, Map, message => _host.LogVerbose("[时间结晶] " + message));

        internal const double ReplayWeatherLead = 0.082;

        internal void ApplyReplayOpening()
        {
            PlayMapEffect(0x28, 0x20, 0x10);
            SetPhaseWeather(106, 0);
            ShowGaiaDialogue(14); // R2 #114471，双读条前 0.082 秒。
        }

        private void ShowGaiaDialogue(uint textIndex)
            => U7aExerciseLogic.ShowDialogue(Party[Self], _host.ZoneService.ContentDirectorId, textIndex, 9832, _gaia);

        private void BeginEncounter(double? origin = null)
        {
            var start = Scheduler.ElapsedSeconds;
            // 保留回放的相对时间，统一提前节点、走位期限与龙头轨迹。
            _origin = (origin ?? start) - (FastOpening ? 9 : 0);
            if (BorrowedScene != null)
            {
                EntityManager.StartEnemyListLettersAt('V');
                EntityManager.EnsurePartyEnmity(_shiva, 100, 40, 6, 6, 7, 7, 7, 7);
                EntityManager.EnsurePartyEnmity(_gaia, 63, 100, 5, 5, 10, 10, 10, 10);
            }
            EntityManager.SetCombatTarget(_shiva);
            // 回放双读条时：南侧希瓦朝南，中央暗之巫女朝北；目标不再驱动模型转向。
            _shiva.Entity.SetNetworkTarget(_shiva.Entity);
            _gaia.Entity.SetNetworkTarget(_gaia.Entity);
            _shiva.FaceNetwork(0);
            _gaia.FaceNetwork((float)Math.PI);
            if (BorrowedScene == null)
                Map(0x2E, 2);
            _host.LogSim($"[时间结晶] 你的职能为 {P42时间结晶Plan.Roles[Self]}，点名为 {P42时间结晶Plan.Label(_plan.Debuffs[Self])}。");
            Scheduler.PlayAt(BuildMechanicTimeline(), _origin, notBefore: start);

            CheckArena();
            if (IsStage)
                Signal(SimStageSignal.Engaged);
        }

        private void SpawnHeads()
        {
            // 回放直接生成龙头，没有提前生成后的额外显现控制。
            for (var i = _heads.Length - 1; i >= 0; i--)
            {
                var index = i;
                EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = 17836,
                    BNpcNameId = 9323,
                    LayoutId = 0xA55C03,
                    EventId = IsStage ? _host.ZoneService.ContentDirectorId : 0,
                    MaxHealthPoints = IsStage ? 188300u : 10000u,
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

            Party[slot].MoveForMechanic(area, _origin + arrival, _origin + hold, urgent);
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
            => Helper(helper, Party[target].Pos).ExecuteActionEffect(action, Party[target], hitTargets: hitTargets);
        private void Status(int slot, StatusId id, float seconds) => Party[slot].SetStatus(id, seconds, 0, _gaia);
        private void ClearStatus(int slot, StatusId id) => Party[slot].RemoveStatus(id);

        private void Assign()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                var debuff = _plan.Debuffs[slot];
                Status(slot, P42时间结晶Plan.Status(debuff), debuff == CrystalDebuff.BlueWater ? 12 : debuff == CrystalDebuff.BlueEarth ? 17 : 14);
                Status(slot, DragonCurseStatus(slot), debuff == CrystalDebuff.RedIce ? 17 : 40);
                Status(slot, StatusId.延迟咏唱回返_时间结晶, 33);
                // 头顶计时图标由无名状态独立控制，持续到碎灵一击之后。
                Status(slot, StatusId.延迟咏唱_计时, 37);
            }

            foreach (var slot in Enumerable.Range(0, 8).OrderBy(_ => Random.Next()).Take(3))
                Status(slot, StatusId.延迟咏唱寂灭, 31);

            _markersOwned = true;

            for (var i = 0; i < 4; i++)
                Mark(i + 1, Party[_plan.BlueOrder[i]].Id);

            MoveAll(_plan.Initial, P42时间结晶Plan.SandHits[0] - 1.2);
        }

        private void Mark(int number, uint id)
            => EntityManager.Mark((MarkerType)(number - 1), id);

        private void Map(uint index, ushort animation)
            => PlayMapEffect(index, animation);

        protected override void OnStop()
        {
            if (IsStage)
            {
                EntityManager.ClearStageMarkers();
                _markersOwned = false;
                return;
            }

            if (!_markersOwned || _gaia == null || !_gaia.IsActive)
                return;

            var failures = new List<Exception>();
            for (var i = 1; i <= 4; i++)
                try
                {
                    EntityManager.Mark((MarkerType)(i - 1), SimCombatLog.NoTarget);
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
                    VfxManager.ShowLockOn(Party[slot].Address, "m0489trg_b0c");

            var message = FormattableString.Invariant($"[时间结晶] {Now:0.000} 秒：") + error.Format(Self, slot => P42时间结晶Plan.Roles[slot]);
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
    }
}
