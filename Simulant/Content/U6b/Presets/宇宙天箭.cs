using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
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

namespace Simulant.Content.U6b.Presets
{
    [PhaseSelectionOrder(6)]
    internal class 宇宙天箭 : SimPresetBase
    {
        public override int TerritoryId => 1122;
        public override string Name => "P6 宇宙天箭";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 21);
        public override PhaseData Phase => U6b.P6;
        public override WaymarkLayout Waymarks => U6b.Waymarks;
        public override int Level => 90;
        public override Type SimLogicType => typeof(U6b6_宇宙天箭Logic);
        public override string Description =>
            "模式可选全程或两次天箭单练。全程：宇宙记忆、五组平A、天箭与限制解除各两轮、流星、双魔数、狂暴。\n" +
            "自机手动；提示见模拟日志。LB按分工演练，不模拟团血、减伤数值或DPS门槛。\n" +
            "第一次：T 按第二次路径，其余人左下起步；治疗按第二次路径走位到正点，最后回左下分摊。\n\n" +
            "第二次：TH 正点、DPS 斜点分散，两组波动炮后人群在 C 点集合，双 T 站在场中与 C 点之间挡枪。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            new ComboBoxOption<int>(nameof(U6b6_宇宙天箭Logic.PlayerSlot), "自己的职能", 1,
                new Map<int>
            {
                [1] = "MT", [2] = "ST", [3] = "H1", [4] = "H2",
                    [5] = "D1", [6] = "D2", [7] = "D3", [8] = "D4"
            }),
            new ComboBoxOption<ArrowOccurrence>(nameof(U6b6_宇宙天箭Logic.Occurrence), "练习模式", ArrowOccurrence.First,
                new Map<ArrowOccurrence>
            {
                [ArrowOccurrence.First] = "第一次：宇宙龙炎",
                    [ArrowOccurrence.Second] = "第二次：波动炮",
                    [ArrowOccurrence.Full] = "P6 全程（含平A）"
            }),
            new ComboBoxOption<ArrowMode>(nameof(U6b6_宇宙天箭Logic.ArrowMode), "宇宙天箭模式", ArrowMode.Random,
                new Map<ArrowMode>
            {
                [ArrowMode.Random] = "随机",
                    [ArrowMode.OutsideFirst] = "先外侧",
                    [ArrowMode.InsideFirst] = "先内侧"
            }),
        };
    }

    internal partial class U6b6_宇宙天箭Logic : SimLogicBase
    {
        [SimOption]
        internal int PlayerSlot { get; set; }

        [SimOption]
        internal ArrowMode ArrowMode { get; set; }

        [SimOption]
        internal ArrowOccurrence Occurrence { get; set; }

        private ArrowMode _pattern;
        private ArrowOccurrence _arrow;
        private SimActor _boss;
        private readonly SimActor[] _helpers = new SimActor[20];
        private readonly HashSet<int> _marked = new HashSet<int>();
        private int[] _beamOrder;
        private int _chargeTarget, _mistakes;
        private double _origin;
        private int SelfSlot => PlayerSlot - 1;

        public U6b6_宇宙天箭Logic(PluginHost host, SimPresetBase preset) : base(host, preset)
        {
        }

        protected override void BuildTimeline(SimTimeline timeline)
        {
            if (SelfSlot < 0 || SelfSlot >= 8)
                throw new InvalidOperationException("宇宙天箭的职能必须在 MT 至 D4 范围内。");

            // 原单练的随机枚举在小队生成前抽一次；全程则每轮各抽一次。
            if (Occurrence != ArrowOccurrence.Full && ArrowMode == ArrowMode.Random)
                ArrowMode = Random.Next(2)==0 ? ArrowMode.OutsideFirst : ArrowMode.InsideFirst;
            _mistakes = 0;
            _marked.Clear();
            timeline.At(0, () => GeneratePartyMembers(PlayerSlot, PrepareActors), "生成天箭模拟小队");
        }

        private void PrepareActors()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                var spawn = CosmoArrowPlan.SpawnArea.Sample(Random);
                if (Occurrence == ArrowOccurrence.Full)
                {
                    if (slot == SelfSlot) continue;
                    Party[slot].ConfigureBehavior(new SimActorBehaviorOptions {
                        AttackTarget=false, DelayArrival=false, IdleRadius=0, RouteAngleDegrees=0 });
                }
                Party[slot].Pos = spawn;
                Party[slot].Heading = Heading(CosmoArrowPlan.Center - Party[slot].Pos);
            }

            var actorReady = WhenAllActorsReady(1 + _helpers.Length, () =>
                Scheduler.ScheduleAfter(3, StartMechanic, "实体就绪后开始宇宙天箭"));

            EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 15725,
                BNpcNameId = 12256, MaxHealthPoints = Occurrence == ArrowOccurrence.Full ? 99999999u : 10000u,
                Level = 90,
                Pos = new Vector3(100, 100, 0),
                Heading = (float)Math.PI,
            }, actor =>
            {
                _boss = actor;
                if (Occurrence == ArrowOccurrence.Full) actor.FollowTopEnmity = EnmityFollowMode.Disabled;
                actorReady();
            });

            SpawnHelpers(_helpers, new Vector3(100, 100, 0), actorReady);
        }

        private void StartMechanic()
        {
            _origin = Scheduler.ElapsedSeconds;
            EntityManager.SetPartyEnmity(_boss, 100, 90, 30, 30, 50, 50, 50, 50);
            var timeline = new SimTimeline();
            if (Occurrence == ArrowOccurrence.Full) FullCourse(timeline);
            else
            {
                AddArrow(timeline, 0, Occurrence);
                EndCourse(timeline, CosmoArrowPlan.FollowupHit(Occurrence));
            }
            Play(timeline);
        }

        private void AddArrow(SimTimeline parent, double start, ArrowOccurrence which)
        {
            var timeline = new SimTimeline();
            var mode = ArrowMode == ArrowMode.Random ? (ArrowMode)Random.Next(1,3) : ArrowMode;
            var finish = CosmoArrowPlan.FollowupHit(which);
            var beams = P6Plan.Shuffle(Random);
            var target = Random.Next(8);
            timeline.At(0, () => {
                _arrow=which; _pattern=mode; _beamOrder=beams; _chargeTarget=target;
                _marked.Clear();
                if (Occurrence == ArrowOccurrence.Full) _boss.FaceNetwork((float)Math.PI);
                Note($"{CosmoArrowPlan.Roles[SelfSlot]}：{(which == ArrowOccurrence.First ? "第一次，后接宇宙龙炎" : "第二次，后接波动炮")}；{(mode == ArrowMode.InsideFirst ? "先内侧" : "先外侧")}。起点 " + XY(CosmoArrowPlan.InitialPosition(which,SelfSlot)));
                _boss.Cast(ActionId.宇宙天箭_读条);
            }, "宇宙天箭读条");
            var nextHelper = 0;

            for (var set = 0; set < 2; set++)
            {
                var lines = CosmoArrowPlan.InitialLines((mode == ArrowMode.InsideFirst) == (set == 0));

                foreach (var shot in lines)
                {
                    var index = nextHelper++;

                    timeline.At(set * CosmoArrowPlan.Interval, () =>
                    {
                        PlaceHelper(index, shot.Position, shot.Heading).Cast(ActionId.宇宙天箭_首段);
                        PlaceHelper(index + 6, shot.Position, shot.Heading).Cast(ActionId.宇宙天箭_预兆);
                    }, "天箭宽直条预兆");
                }
            }

            for (var wave = 0; wave < 8; wave++)
            {
                var index = wave;
                var shots = CosmoArrowPlan.Wave(mode, wave);

                if (shots.Length != 0)
                    timeline.At(CosmoArrowPlan.Hit(wave), () => ResolveArrows(index, shots), $"第 {wave + 1} 次天箭判定");
            }

            for (var slot = 0; slot < 8; slot++)
            {
                if (slot == SelfSlot)
                    continue;

                var actor = Party[slot];

                timeline.AtEach(CosmoArrowPlan.Route(mode, which, slot), move => move.Start,
                    move => actor.MoveForMechanic(move.Area, _origin + start + move.Arrival, _origin + start + finish + 1, urgent: move.Start > 0),
                    _ => $"{CosmoArrowPlan.Roles[slot]} 天箭走位");
            }

            timeline.At(CosmoArrowPlan.FollowupCast(which), () => _boss.Cast(which == ArrowOccurrence.First ? ActionId.宇宙龙炎_读条 : ActionId.波动炮_读条), "天箭后续读条");

            if (which == ArrowOccurrence.Second)
                timeline.AtEach(Enumerable.Range(0, 2), CosmoArrowPlan.BeamHit, ResolveBeams, wave => $"第 {wave + 1} 组四人波动炮");

            timeline.At(finish, () =>
            {
                if (which == ArrowOccurrence.First)
                    ResolveDive();
                else
                    ResolveCharge();
            }, "天箭后续分摊判定");

            parent.At(start, timeline);
        }

        private void EndCourse(SimTimeline timeline, double finish)
        {
            timeline.At(finish + 1, () => {
                if (_mistakes == 0) ShowMarker(SelfSlot, "m0489trg_a0c");
                Note($"流程结束，共 {_mistakes} 项失误，3 秒后回收模拟实体。");
            }, "P6 结果提示");
            timeline.At(finish + 4, () => FinishTimeline(), "回收 P6 小队");
        }

        private SimActor PlaceHelper(int index, Vector2 position, float heading)
        {
            var actor = _helpers[index];
            actor.Pos = position;
            actor.Heading = heading;
            return actor;
        }

        private void Report(MechanicError error)
        {
            _mistakes++;

            foreach (var slot in error.Offenders)
                if (_marked.Add(slot))
                    ShowMarker(slot, "m0489trg_b0c");

            var message = FormattableString.Invariant($"[P6] {Scheduler.ElapsedSeconds - _origin:0.000} 秒：") + error.Format(SelfSlot, slot => CosmoArrowPlan.Roles[slot]);
            _host.LogWarning(message);

            try
            {
                GameChat.SendEcho(message, playSound: true);
            }
            catch (Exception errorSending)
            {
                _host.LogWarning("[宇宙天箭] 默语提示发送失败：" + errorSending.Message);
            }
        }

        private void ShowMarker(int slot, string marker)
        {
            try
            {
                VfxManager.ShowLockOn(Party[slot].Address, marker);
            }
            catch (Exception error)
            {
                _host.LogWarning("[宇宙天箭] 结果提示特效显示失败：" + error.Message);
            }
        }

        private static float Heading(Vector2 direction) => (float)Math.Atan2(direction.X, direction.Y);
    }
}
