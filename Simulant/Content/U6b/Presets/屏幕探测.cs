using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;

namespace Simulant.Content.U6b.Presets
{
    [PhaseSelectionOrder(3)]
    internal sealed class P3全程 : P3Preset
    {
        public override string Name => "P3 全程";
        public override string Description => "转场两组扩散环、巨能爆散与分散分摊 → 你好世界四轮 → 严重错误 → 小电视。\n" + Help;
    }

    [PhaseSelectionOrder(3.1)]
    internal sealed class 屏幕探测 : P3Preset
    {
        public override string Name => "P3 屏幕探测（小电视单练）";
        public override string Description => "竖排准备 4 秒，使用与全程完全相同的小电视分工、朝向和判定。\n" + Help;
    }

    internal abstract class P3Preset : SimPresetBase, IRerollOnRetry
    {
        protected static readonly string Help = "自机手动走位、转向；其余七人自动。重开重抽，Shift+重开复用种子。\n" +
            "固定式小电视：从北到南 " + P3Plan.LineupText + "。有屏按此顺序标锁链 1–3，无屏标攻击 1–5。\n" +
            "锁链 2、3 固定西侧，攻击 2、3 固定东侧，其余站首领屏幕的反侧。个人左屏向自身左侧发射，右屏反之。每源两人，每人只吃一次。\n" +
            "按日志校准的训练方案；看模拟日志中的自机坐标和错误。范围、路线和判定窗为近似，不模拟伤害。";
        public override int TerritoryId => 1122;
        public override string Author => "Simulant / P3练习";
        public override DateTime LastUpdated => new DateTime(2026,12,24);
        public override PhaseData Phase => U6b.P3;
        public override WaymarkLayout Waymarks => U6b.Waymarks;
        public override int Level => 90;
        public override Type SimLogicType => typeof(U6b3_屏幕探测Logic);
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            new PracticeRoleOption(nameof(U6b3_屏幕探测Logic.PlayerSlot)),
            new ComboBoxOption<int>(nameof(U6b3_屏幕探测Logic.Focus),"自己的电视",0,
                new Map<int> { [0]="随机",[1]="左屏",[2]="右屏",[3]="无屏" }),
            new ComboBoxOption<int>(nameof(U6b3_屏幕探测Logic.Side),"首领探测侧",0,
                new Map<int> { [0]="随机",[1]="左屏（西）7B6C",[2]="右屏（东）7B6B" }),
            new ComboBoxOption<int>(nameof(U6b3_屏幕探测Logic.Hints),"位置提示",1,
                new Map<int> { [0]="只提示分工",[1]="分工与坐标" })
        };
    }

    internal sealed partial class U6b3_屏幕探测Logic : SimLogicBase
    {
        [SimOption] internal int PlayerSlot { get; set; }
        [SimOption] internal int Focus { get; set; }
        [SimOption] internal int Side { get; set; }
        [SimOption] internal int Hints { get; set; }
        private int Self => PlayerSlot - 1;
        private static readonly Vector2 Center = new Vector2(100,100);
        private readonly SimActor[] _actors = new SimActor[11];
        private SimActor Boss { get; set; }
        private int _errors;
        private double _start;
        private P3Plan _plan;
        private P3History _history;
        private P3TV Tv => _plan.Tv;
        private bool OnlyTV => _preset is 屏幕探测;
        public U6b3_屏幕探测Logic(PluginHost host, SimPresetBase preset) : base(host,preset) { }

        protected override void BuildTimeline(SimTimeline timeline)
        {
            PlayerSlot = PracticeRoleOption.Fixed(PlayerSlot);
            _plan = new P3Plan(Random, Self, Focus, Side);
            _history = new P3History(_plan.Rounds[0]);
            timeline.At(0, () => GeneratePartyMembers(PlayerSlot, PrepareP3), "准备 P3 小队");
        }
        private void Note(string message) => _host.LogSim("[P3] " + message);
        private void Check(string error)
        {
            if (error == null) return;
            _errors++;
            _host.LogWarning(FormattableString.Invariant($"[P3 +{Scheduler.ElapsedSeconds-_start:F2}s] {error}"));
        }
        private string At(Vector2 point) => Hints == 0 ? "" :
            FormattableString.Invariant($" ({100+point.X:F1}, {100+point.Y:F1})");
        private Vector2[] Positions() => Party.Select(actor => actor.JudgementPosition - Center).ToArray();
        private void Move(Vector2[] local, double arrive, double hold, Func<int,bool> include = null, bool avoidPoison = false)
        {
            var now = avoidPoison ? Party.Select(a => a.Pos-Center).ToArray() : null;
            for (int i = 0; i < 8; i++)
            {
                if (i == Self || !Party[i].IsActive || (include != null && !include(i))) continue;
                var area = SimPosition.Ellipse(Center+local[i],0.025f);
                var via = avoidPoison && _history.Carry[i]
                    ? P3PoisonRoute.Plan(i,now,local,_history.Carry,Self,_start+arrive-Scheduler.ElapsedSeconds)
                    : Array.Empty<Vector2>();
                if (via.Length == 0) Party[i].MoveForMechanic(area,_start+arrive,_start+hold,urgent:true);
                else Party[i].MoveForMechanic(area,via.Select(p=>Center+p).ToArray(),_start+arrive,_start+hold);
            }
        }
        private SimActor Source(int index, Vector2 offset)
        {
            var source = _actors[index];
            source.ActorSetPos(new Vector3(Center+offset,0), (float)Math.Atan2(-offset.X,-offset.Y));
            return source;
        }
        private void PrepareP3()
        {
            for (int i = 0; i < 8; i++)
            {
                if (i == Self) continue;
                Party[i].Pos = Center + (OnlyTV ? P3Plan.Lineup(i) : _plan.Wait[i]*9);
                Party[i].ConfigureBehavior(new SimActorBehaviorOptions
                    { AttackTarget = false, DelayArrival = false, IdleRadius = 0, RouteAngleDegrees = 0 });
            }
            // Source 会移动辅助发射器，场中首领不能与它们复用。
            var ready = WhenAllActorsReady(_actors.Length + 1 + (OnlyTV ? 0 : _openingHands.Length), Begin);
            EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 15717, BNpcNameId = 7636, Level = 90, Pos = new Vector3(Center,0),
                Heading = (float)Math.PI, Targetable = true
            }, actor => { actor.FollowTopEnmity = EnmityFollowMode.Disabled; Boss = actor; ready(); });
            for (int i = 0; i < _actors.Length; i++)
            {
                int index = i;
                Dummy(new Vector3(Center,0),0,actor => { _actors[index] = actor; ready(); },7636);
            }
            if (!OnlyTV) PrepareOpeningHands(ready);
        }
        private void Begin()
        {
            _start = Scheduler.ElapsedSeconds;
            Boss.FaceNetwork((float)Math.PI);
            Note("自机 " + P3Plan.Roles[Self] + "，手动走位和朝向；坐标按场地 X/Y（中心 100,100）。");
            var t = new SimTimeline();
            if (!OnlyTV) { Entrance(t); HelloWorld(t); }
            Television(t, OnlyTV ? 4 : P3Plan.Screen);
            Play(t);
        }
        private static char Cardinal(float heading) => "南东北西"[(4+(int)Math.Round(heading*2/Math.PI))%4];
        private void Television(SimTimeline t, double cast)
        {
            t.At(cast-4, () => {
                Move(Enumerable.Range(0,8).Select(P3Plan.Lineup).ToArray(), cast-0.4, cast);
                Note("固定式小电视竖排（北→南）：" + P3Plan.LineupText + "。" + At(P3Plan.Lineup(Self)));
            }, "电视集合");
            t.At(cast-0.089, () => {
                foreach (int s in Tv.Order.Take(3)) Party[s].SetStatus((ushort)Tv.Status[s],10.1f);
                MarkGroup(Tv.Order, ScreenMarks);
                Note("有屏：" + string.Join("，", Tv.Order.Take(3).Select((s,i) =>
                    "锁链" + (i+1) + " " + P3Plan.Roles[s] + (Tv.Status[s] == 0xD7D ? "左屏" : "右屏"))) +
                    "；无屏：" + string.Join("，", Tv.Order.Skip(3).Select((s,i) => "攻击" + (i+1) + " " + P3Plan.Roles[s])) + "。");
            }, "三人左右屏");
            t.At(cast, () => {
                Boss.Cast(Tv.Cast,castTime:9.7f,executeOnFinish:false);
                Move(Tv.Spot,cast+8,cast+10.2);
                int n = Array.IndexOf(Tv.Order,Self);
                string desc = n < 3 ? "锁链" + (n+1) + (Tv.Status[Self] == 0xD7D ? "（左屏）" : "（右屏）")
                    : "攻击" + (n-2) + "（无屏）";
                if (n < 3 && Hints != 0)
                    desc += "，面朝" + Cardinal(Tv.Face[Self]) + "，屏向" + Cardinal(Tv.Shot(n)) + "发射";
                Note("首领扫" + (Tv.West ? "西（左屏）" : "东（右屏）") + "，你是" + desc + At(Tv.Spot[Self]));
            }, "探测式波动炮");
            t.At(cast+8.7, () => {
                foreach (int s in Tv.Order.Take(3)) if (s != Self) Party[s].FaceNetwork(Tv.Face[s]);
            }, "AI 电视定向");
            t.At(cast+9.992, SnapshotTV, "电视锁定");
            t.At(cast+10.082, FireTV, "探测命中");
            t.At(cast+10.2, ClearMarks, "电视收标");
            t.At(cast+13.957, () => {
                if (!OnlyTV) Boss.ExecuteActionEffect(0x7B47u,Boss);
                Note((OnlyTV ? "小电视" : "P3 全程") + "结束，练习错误 " + _errors + " 项。");
                FinishTimeline();
            }, "P3 结束");
        }
        private Vector2[] _snapshot;
        private float[] _facing;
        private void SnapshotTV()
        {
            _snapshot = Positions();
            _facing = Party.Select(actor=>actor.Heading).ToArray();
            Boss.ExecuteActionEffect(Tv.Cast,Boss);
            foreach (int s in Tv.Order.Take(3)) Party[s].RemoveStatus((ushort)Tv.Status[s]);
        }
        private void FireTV()
        {
            string error = Tv.Judge(_snapshot,_facing);
            if (error == null) Note("小电视通过：四组各两人，无重复、漏人或溅射。");
            else Check(error);
            for (int n = -1; n < 3; n++)
            {
                var origin = n < 0 ? Vector2.Zero : _snapshot[Tv.Order[n]];
                var victims = Enumerable.Range(0,8).Where(i => Tv.Projection(n,i,_snapshot,_facing)>0)
                    .OrderBy(i => Vector2.DistanceSquared(origin,_snapshot[i])).Take(2);
                int j = 0;
                foreach (int i in victims)
                {
                    var struck = Party.Where((actor,s)=>Vector2.Distance(_snapshot[s],_snapshot[i]) <= P3TV.Splash).ToArray();
                    Source((n+1)*2+j++,origin).ExecuteActionEffect(0x7B6Du,Party[i],hitTargets:struck,packetTargetCapacity:8);
                }
            }
        }
    }
}
