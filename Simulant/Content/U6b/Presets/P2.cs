using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Presets.P2Plan;

namespace Simulant.Content.U6b.Presets
{
    [PhaseSelectionOrder(2)]
    internal sealed class P2 : SimPresetBase, IRerollOnRetry
    {
        public override int TerritoryId => 1122;
        public override string Name => "P2 双体协作（全段）";
        public override string Author => "Simulant / P2练习";
        public override DateTime LastUpdated => new DateTime(2026, 12, 21);
        public override PhaseData Phase => U6b.P2;
        public override WaymarkLayout Waymarks => U6b.Waymarks;
        public override int Level => 90;
        public override Type SimLogicType => typeof(P2Logic);
        public override string Description =>
            "防御程序起，宇宙记忆后保留退场间隔，P3 前结束。重开换种子，Shift 点重开复盘。本人全程手动，七名队友自动。查看模拟日志中的分工、坐标和失误。\n" +
            "开场西 MT/H1/H2/D3，东 ST/D1/D2/D4。排队 H1 MT ST D1 D2 D3 D4 H2。以眼为北，同标前者左，远线右列反排；聚光灯同侧换靠后的一对。以第二变形 M 为北，中线左后、远线左右。放出前站好方向，击退后手动微调。\n" +
            "LB 双坦北侧接线，MT 北 ST 南拉开，双坦靠盾引导，吃盾离开七人分摊。接线宽容度为练习参数。注意减伤和治疗，激光骤雨前需将双体各打至 1 HP。无敌仅保命，不跳过输出检查。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            new PracticeRoleOption(nameof(P2Logic.PlayerSlot)),
            new ComboBoxOption<int>(nameof(P2Logic.Line), "故障", -1, new Map<int> { [-1]="随机", [0]="中", [1]="远" }),
            new ComboBoxOption<int>(nameof(P2Logic.Forms), "第一变形", -1, new Map<int> {
                [-1]="随机", [0]="剑击 + 剑连击B", [1]="盾 + 剑连击B", [2]="剑击 + 冰封", [3]="盾 + 冰封" }),
            new ComboBoxOption<int>(nameof(P2Logic.Eye), "PT 眼方位", -1, new Map<int> {
                [-1]="随机", [0]="北", [1]="东北", [2]="东", [3]="东南", [4]="南", [5]="西南", [6]="西", [7]="西北" }),
            new ComboBoxOption<int>(nameof(P2Logic.Immortal), "无敌", 0, new Map<int> { [0]="关闭", [1]="全队保命" })
        };
    }

    internal sealed partial class P2Logic : SimLogicBase
    {
        [SimOption] internal int PlayerSlot { get; set; }
        [SimOption] internal int Line { get; set; } = -1;
        [SimOption] internal int Forms { get; set; } = -1;
        [SimOption] internal int Eye { get; set; } = -1;
        [SimOption] internal int Immortal { get; set; }
        internal P2Plan Plan { get; private set; }
        private int Self => Plan.Self;
        private readonly SimActor[] _twins = new SimActor[2], _helper = new SimActor[9];
        private readonly int[] _owners = { -1, -1 };
        private readonly bool[] _linked = new bool[8];
        private int _mistakes, _victim;
        private double _origin;
        private static Vector3 V(Vector2 p) => new Vector3(p.X, p.Y, 0);
        private static readonly int[] All = Enumerable.Range(0, 8).ToArray();
        private Vector2[] Positions() => Party.Select(a => a.JudgementPosition).ToArray();
        private static string XY(Vector2 p) => FormattableString.Invariant($"({p.X:F1},{p.Y:F1})");
        private void Note(string text) => _host.LogSim("[P2] " + text);
        private void Check(string error)
        {
            if (error == null) return;
            _mistakes++;
            _host.LogWarning(FormattableString.Invariant($"[P2 +{Scheduler.ElapsedSeconds - _origin:F2}s] {error}"));
        }
        private void Move(Func<int,Vector2> dest, double arrival, double hold)
        {
            for (int i = 0; i < 8; i++)
                if (i != Self && Party[i].IsActive)
                    Party[i].MoveForMechanic(SimPosition.Ellipse(dest(i), 0.05f), _origin + arrival, _origin + hold, urgent:true);
        }
        private static void Place(SimActor actor, Vector2 p, Vector2 aim)
            => actor.ActorSetPos(V(p), Aim(aim - p));
        private SimActor Helper(int index, Vector2 p)
        {
            Place(_helper[index], p, Center);
            return _helper[index];
        }
        private void Icon(int slot, uint icon) => Party[slot].ActorControl(ActorControlCategory.TargetIcon, icon, Party[slot].Id);
        private static void Cast(SimActor actor, uint id, float seconds, SimActor target = null, float? heading = null)
            => actor.Cast(id, target:target, omenHeading:heading, castTime:seconds, executeOnFinish:false);
        private bool Alive(int slot) => Party[slot].IsActive && Party[slot].Entity.HP != 0;
        private void Hit(SimActor actor, uint id, int slot, IEnumerable<int> targets, float? heading = null, int capacity = 8)
        {
            var slots = targets.Where(Alive).ToArray();
            actor.ExecuteActionEffect(id, Party[slot], heading, hitTargets:slots.Select(i => Party[i]).ToArray(), packetTargetCapacity:capacity);
            if (slots.Length != 0) _battle.Hit(id, slots);
        }
        private void Ground(SimActor actor, uint id, Vector2 pos, IEnumerable<int> targets, float? heading = null)
        {
            var slots = targets.Where(Alive).ToArray();
            actor.ExecuteActionEffectAt(id, V(pos), heading ?? Aim(Center - pos), hitTargets:slots.Select(i => Party[i]).ToArray(), packetTargetCapacity:8);
            if (slots.Length != 0) _battle.Hit(id, slots);
        }
        private void TwinAction(uint id, bool reverse = false)
        {
            for (int i = 0; i < 2; i++) _twins[i].ExecuteActionEffect(id + (uint)(reverse ? 1-i : i), _twins[i]);
        }
        public P2Logic(PluginHost host, SimPresetBase preset) : base(host, preset) { }
        protected override void BuildTimeline(SimTimeline timeline)
        {
            Plan = new P2Plan(Random, PlayerSlot, Line, Forms, Eye);
            Note("本场 " + Roles[Self] + "，手动开场去" + (Side(Self) < 0 ? "西" : "东") + XY(Opening(Self)));
            timeline.At(0, () => GeneratePartyMembers(Self + 1, PrepareParty), "P2 组队");
        }
        private void PrepareParty()
        {
            for (int i = 0; i < 8; i++)
            {
                if (i == Self) continue;
                Party[i].Pos = Opening(i);
                Party[i].ConfigureBehavior(new SimActorBehaviorOptions { AttackTarget=false, DelayArrival=false, IdleRadius=0, RouteAngleDegrees=0 });
            }
            var ready = WhenAllActorsReady(2 + _helper.Length, () => Scheduler.ScheduleAfter(0.5, StartPhase, "双体就绪"));
            for (int i = 0; i < 2; i++)
            {
                int slot = i;
                // 仅双体使用现有 NPC 映射，朝向各自开场坦位。
                EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec {
                    BNpcBaseId=i == 0 ? 15712u : 15713u, BNpcNameId=7635, Level=90, Heading=(float)Math.PI,
                    // Generic twin base rows default to the opposite appearance from their PT/LB actions.
                    // Keep the observed caster IDs, render the corresponding named F/M projection model.
                    ModelCharaId=(ushort)(i == 0 ? 3773 : 3772),
                    Pos=V(Center + new Vector2(i == 0 ? -3 : 3, 0)), Targetable=false, MaxHealthPoints=RaidBattle.P2Max
                }, actor => { actor.FollowTopEnmity = EnmityFollowMode.Disabled; _twins[slot]=actor; ready(); });
            }
            SpawnHelpers(_helper, V(Center), ready);
        }
        private void StartPhase()
        {
            const double pullLead = 1.2; // 7B40 开读为零点，可在负时间起手。
            _origin = Scheduler.ElapsedSeconds + pullLead;
            foreach (var twin in _twins) twin.SetTargetable(true);
            EntityManager.SetPartyEnmity(_twins[0], 100,90,30,30,50,50,50,50);
            EntityManager.SetSecondaryBossEnmity(_twins[1]);
            StartBattle();
            var t = new SimTimeline();
            Follow(true);
            Formation();
            ScheduleAutos(t, _battle.Sample);
            t.At(0, () => { Cast(_twins[0],0x7B40,2.7f); Cast(_twins[1],0x7B41,2.7f); }, "防御程序");
            t.At(DefenseHit, () => {
                var p = Positions(); Check(Defense(p));
                var west = All.OrderBy(i => p[i].X).Take(4).ToArray();
                foreach (int j in new[] { 0, 1 }) {
                    var hit = j == 1 ? west : All.Except(west).ToArray();
                    Hit(_twins[j], (uint)(0x7B40 + j), hit[0], hit);
                    foreach (int i in hit.Where(Alive)) Party[i].SetStatus((ushort)(0xDAB + j), 76.635f);
                }
            }, "防御程序分组");
            for (int i = 0; i < 2; i++)
            {
                int boss = i, slot = -1;
                uint action = (uint)(0x7E6A + i);
                t.At(6.153 + 0.045 * i, () => {
                    var target = Top(_twins[boss]);
                    if (target == null) return;
                    slot = Party.IndexOf(target);
                    Icon(slot,0x157);
                    Cast(_twins[boss], action,4.7f,target);
                }, "太阳射线锁定当前一仇");
                t.At(11.140 + 0.045 * i, () => {
                    if (slot < 0 || !Alive(slot)) return;
                    var p = Positions(); Check(Arena(p) ?? Solar(p,slot));
                    Hit(_twins[boss],action,slot,Circle(p,p[slot],5));
                }, "双坦独立命中");
            }
            AddPT(t);
            AddLB(t);
            AddMemory(t);
            Play(new SimTimeline().At(pullLead, t));
        }
        private void Follow(bool enabled)
        {
            foreach (var boss in _twins)
                boss.FollowTopEnmity = enabled ? EnmityFollowMode.MoveAndFace : EnmityFollowMode.Disabled;
        }
        private SimActor Top(SimActor boss) => EntityManager.GetPartyEnmityOrder(boss).FirstOrDefault(a => a.IsActive && a.Entity.HP != 0);
        private void Swing(int twin, uint id)
        {
            var boss = _twins[twin];
            if (!boss.IsActive || !boss.Entity.IsTargetable || boss.Entity.CastingActionId != 0 ||
                boss.FollowTopEnmity == EnmityFollowMode.Disabled) return;
            var target = Top(boss);
            if (target == null) return;
            int slot = Party.IndexOf(target);
            if (slot < 0) return;
            var facing = Aim(target.Pos - boss.Pos);
            boss.FaceNetwork(facing);
            Hit(boss, id, slot, new[] { slot }, facing, 1);
        }
        protected override void OnStop()
        {
            _battle?.Stop();
            ClearSideOmens();
            ClearMarks();
            ReleasePairs();
            ReleaseBlades();
        }
    }
}
