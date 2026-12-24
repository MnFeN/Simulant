using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Presets.SigmaPlan;
using static Simulant.Content.U6b.Presets.SigmaClock;

namespace Simulant.Content.U6b.Presets
{
    [PhaseSelectionOrder(5.02)]
    internal class P52二运 : SimPresetBase, IRerollOnRetry
    {
        public override int TerritoryId => 1122;
        public override string Name => "P5-2 二运";
        public override string Author => "DSH";
        public override DateTime LastUpdated => new DateTime(2026,12,22);
        public override PhaseData Phase => U6b.P5;
        public override WaymarkLayout Waymarks => U6b.Waymarks;
        public override int Level => 90;
        public override Type SimLogicType => typeof(U6b52_二运Logic);
        public override string Description =>
            "西格玛独立练习 v0.41-Sigma｜按14场实战日志对照校准。本人手动，场中 F 强制径向击退，自机与 AI 均从实际位置起飞。普通重开重抽，选项不变时 Shift 点主面板重开复用种子。\n" +
            "M 为北斜米八方，攻击1/链1引手。踩塔按实际过本：少塔侧与 M 同向、反向对应不同的首标分塔表。模拟日志显示当前首标与实战落塔坐标。\n" +
            "远线五塔落地向外补一步；中线六塔留塔。距场中约4米沿目标塔径向起飞，击退途中换标，踩塔仍按首标。所有相位只模拟机制参数，分塔按日志。后半以 F 为北，禁止1/2、攻击1去 F 侧，其余去对侧。\n" +
            "失误提示不强制团灭。独立模拟一运六人潜能量。F 形态默认随机：腿刀打两侧，持杖打十字。塔位、旋转角度、判定宽度及特效为训练近似，待客户端核实。";
        private static ComboBoxOption<int> Choice(string key,string title,params string[] names)
        {
            var map=new Map<int>{[-1]="随机"};
            for (int i=0;i<names.Length;i++) map[i]=names[i];
            return new ComboBoxOption<int>(key,title,-1,map);
        }
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            P5Practice.RoleOption(nameof(U6b52_二运Logic.PlayerSlot)),
            Choice(nameof(U6b52_二运Logic.Focus),"首轮分工",First),
            Choice(nameof(U6b52_二运Logic.Fault),"故障与塔","中线六塔","远线五塔"),
            Choice(nameof(U6b52_二运Logic.Blade),"F 攻击形态","持杖·十字（等）","腿刀·两侧（进中）"),
            Choice(nameof(U6b52_二运Logic.Spin),"背环旋向","顺时针","逆时针"),
            Choice(nameof(U6b52_二运Logic.Male),"M 方向",Compass),
            Choice(nameof(U6b52_二运Logic.Sparse),"塔少侧方向",Compass),
            Choice(nameof(U6b52_二运Logic.Female),"F 方向",Compass)
        };
    }

    internal partial class U6b52_二运Logic : SimLogicBase
    {
        [SimOption] internal int PlayerSlot { get; set; }
        [SimOption(Optional=true)] internal int Focus { get; set; } = -1;
        [SimOption(Optional=true)] internal int Fault { get; set; } = -1;
        [SimOption(Optional=true)] internal int Blade { get; set; } = -1;
        [SimOption(Optional=true)] internal int Spin { get; set; } = -1;
        [SimOption(Optional=true)] internal int Male { get; set; } = -1;
        [SimOption(Optional=true)] internal int Sparse { get; set; } = -1;
        [SimOption(Optional=true)] internal int Female { get; set; } = -1;
        private int Self => PlayerSlot-1;
        private static readonly string[] Roles={"MT","ST","H1","H2","D1","D2","D3","D4"};
        private static readonly MarkerType[] FirstMarkers={MarkerType.Attack1,MarkerType.Attack2,MarkerType.Attack3,
            MarkerType.Attack4,MarkerType.Bind1,MarkerType.Bind2,MarkerType.Bind3,MarkerType.Circle};
        private static readonly MarkerType[] SecondMarkers={MarkerType.Bind1,MarkerType.Bind2,MarkerType.Stop1,
            MarkerType.Stop2,MarkerType.Attack1,MarkerType.Attack2,MarkerType.Attack3,MarkerType.Attack4};
        private readonly HashSet<MarkerType> _owned=new HashSet<MarkerType>();
        private readonly Dictionary<SimActor,uint> _links=new Dictionary<SimActor,uint>();
        private readonly HashSet<SimActor> _actors=new HashSet<SimActor>();
        private readonly SimActor[] _helpers=new SimActor[6], _hands=new SimActor[2];
        private SimActor _male, _form, _tail, _head, _bug;
        private SigmaPlan _plan;
        private int[] _energy;
        private double _origin;
        private int _errors, _generation;
        private bool _stopped, _omenError, _faultActive, _looperActive, _worldActive;
        private Action<int[],SimActor> _complete;

        public U6b52_二运Logic(PluginHost host,SimPresetBase preset) : base(host,preset) { }
        protected override void BuildTimeline(SimTimeline timeline)
        {
            InitPlan(null);
            timeline.At(0,()=>GeneratePartyMembers(PlayerSlot,PrepareActors),"生成二运模拟小队");
        }
        private void InitPlan(int[] inherited)
        {
            PlayerSlot=PracticeRoleOption.Fixed(PlayerSlot);
            _plan=new SigmaPlan(Random,Self,Focus,Fault,Blade,Spin,Male,Sparse,Female,inherited);
            if(Sparse>=0 && Sparse!=_plan.TowerNorth)
                Note("M 与少塔侧只能同向或反向。当前选项冲突，本局按 M 方向（"+Compass[_plan.M]+"）同向出塔。");
            _energy=(int[])_plan.Initial.Clone();
        }
        // The parent owns the scheduler, existing party, and eventual session teardown.
        internal void StartContinuation(int playerSlot,int[] potentialBySlot,Action<int[],SimActor> complete)
        {
            if(_plan!=null || _stopped || Party.Count!=8 || Party.Any(a=>!a.IsActive))
                throw new InvalidOperationException("P5 全程二运需要已就绪的原班小队，不能重复启动。");
            if(potentialBySlot==null) throw new ArgumentNullException(nameof(potentialBySlot));
            _complete=complete??throw new ArgumentNullException(nameof(complete));
            PlayerSlot=playerSlot;
            InitPlan(potentialBySlot);
            PrepareActors();
        }
        internal void StopContinuation() => Cleanup();
        private double Local(double sigma) => _complete==null ? At(sigma) : sigma;
        private static Vector3 V(Vector2 p) => new Vector3(p.X,p.Y,0);
        private void Note(string text) => _host.LogSim("[二运 v0.41-Sigma] "+text);
        private void Error(string text)
        {
            _errors++;
            _host.LogWarning(FormattableString.Invariant($"[二运判定 Σ{Scheduler.ElapsedSeconds-_origin-Local(0):+0.00;-0.00;0.00}s] {text}"));
        }
        private static string Names(IEnumerable<int> slots) => string.Join("、",slots.Select(i=>Roles[i]));
        private static string XY(Vector2 p) => FormattableString.Invariant($"({p.X:0.0}, {p.Y:0.0})");
        private static Vector2 Opening(int slot) => Center+(slot<2 ? new Vector2(slot==0 ? -5 : 5,-6) : new Vector2(slot-4.5f,5));
        private void PrepareActors()
        {
            for(int i=0;i<8;i++)
            {
                if(i==Self) continue;
                // Only standalone arranges the spawn positions. In the full run continue from the actual Delta landing.
                if(_complete==null) { Party[i].Pos=Opening(i); Party[i].Heading=Aim(Opening(i),Center); }
                Party[i].ConfigureBehavior(new SimActorBehaviorOptions{AttackTarget=false,DelayArrival=false,IdleRadius=0,RouteAngleDegrees=0});
            }
            var ready=WhenAllActorsReady(_helpers.Length+1,()=>Scheduler.ScheduleAfter(_complete==null ? 3 : 0,Begin,"二运准备完成"));
            Spawn(15720,12257,Center,a=>{_male=a;ready();},true);
            for(int i=0;i<_helpers.Length;i++)
            {
                int index=i;
                Spawn(9020,7636,Center,a=>{_helpers[index]=a;ready();}, level:100);
            }
        }
        private void Spawn(uint npc,uint name,Vector2 pos,Action<SimActor> accept,bool targetable=false,byte state=0,byte level=90,ushort? model=null)
        {
            int generation=_generation;
            EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec{BNpcBaseId=npc,BNpcNameId=name,Level=level,ModelState=state,ModelCharaId=model,
                MaxHealthPoints=model==OmegaOpening.FemaleModel ? 13707136u : 10000u,
                Pos=V(pos),Heading=pos==Center ? (float)Math.PI : Aim(pos,Center),Targetable=targetable,
                EnemyListVisibility=targetable ? (bool?)null : false},actor=>
            {
                if(_stopped || generation!=_generation) { Delete(actor); return; }
                actor.FollowTopEnmity=EnmityFollowMode.Disabled;
                _actors.Add(actor);
                accept(actor);
            });
        }
        private void Delete(SimActor actor)
        {
            if(actor==null) return;
            if(actor.IsActive) EntityManager.Delete(actor);
            _actors.Remove(actor);
        }
        private static void Place(SimActor actor,Vector2 pos,float heading) => actor.ActorSetPos(V(pos),heading);
        private SimActor Helper(int index,Vector2 pos,float heading=0)
        {
            var a=_helpers[index]; Place(a,pos,heading); return a;
        }
        private void Move(int slot,Vector2 destination,double arrival,double hold)
        {
            if(slot==Self || !Party[slot].IsActive) return;
            Party[slot].MoveForMechanic(SimPosition.Ellipse(destination,0),_origin+Local(arrival),_origin+Local(hold),urgent:true);
        }
        private Vector2[] Snapshot() => Party.Select(a=>a.JudgementPosition).ToArray();
        private void Schedule(SimTimeline t,double sigma,Action action,string label) => t.At(Local(sigma),()=>{if(!_stopped) action();},label);
        private void Begin()
        {
            if(_stopped) return;
            _origin=Scheduler.ElapsedSeconds;
            var t=new SimTimeline();
            Schedule(t,_complete==null ? -Offset : 0,()=>
            {
                EntityManager.SetPartyEnmity(_male,100,90,30,30,50,50,50,50);
                for(int i=0;i<8;i++) if(_energy[i]>0) Party[i].SetStatus(0xD74,0,(ushort)_energy[i]);
                Note("本局 "+Roles[Self]+"，起始潜能量（MT→D4）："+string.Join("/",_energy)+
                    (_complete==null ? "。双T分开北侧接线，其余南侧。" : "（继承一运实际判定）。"));
            },"二运可选中");
            // P5 full run has already played Delta's closing Solar Ray.
            if(_complete==null)
            {
                Schedule(t,-Offset,()=>_male.FollowTopEnmity=EnmityFollowMode.MoveAndFace,"M 跟随一仇");
                Schedule(t,-16.622,()=>Solar(0x81AC),"81AC 太阳射线");
                Schedule(t,-11.628,()=>SolarHit(0,0x81AC),"第一击");
                Schedule(t,-8.375,()=>{
                    SolarHit(1,0x7B01);
                    _male.FollowTopEnmity=EnmityFollowMode.MoveAndFace;
                },"第二击");
                Schedule(t,-1.203,()=>{
                    _male.FollowTopEnmity=EnmityFollowMode.Disabled;
                    _male.ExecuteActionEffect(0x7B42,_male);
                    if(Vector2.DistanceSquared(_male.Pos,Center)>.01f) Place(_male,Center,(float)Math.PI);
                },"7B42");
            }
            Schedule(t,0,()=>_male.Cast(0x8014u,castTime:4.7f,executeOnFinish:false),"8014 西格玛");
            Schedule(t,4.986,()=>
            {
                _male.ExecuteActionEffect(0x8014,_male,hitTargets:Party,packetTargetCapacity:8);
                _male.SetTargetable(false); EntityManager.SetCombatTarget(null);
                for(int i=0;i<8;i++) Move(i,Center+Unit(i*45)*2,7.7,18.4);
            },"8014 结算");
            FrontTimeline(t);
            BackTimeline(t);
            OmegaOpening.Schedule((dt,run,label)=>Schedule(t,End+dt,run,label),()=>_form,Party,Self,Roles,
                boss=>EntityManager.GetPartyEnmityOrder(boss).FirstOrDefault(),EntityManager.UseInvulnerability,Note,Error);
            // 全程给三运留出就绪窗口，避免把生成实体的耗时叠在 8015 之前。
            Schedule(t,_complete==null ? End : End-OmegaOpening.HandoffLead,()=>
            {
                var complete=_complete;
                var openingBoss=_form;
                // 全程移交 F；此后即使重复停止二运，也不会回收三运持有的主实体。
                if(complete!=null) { _actors.Remove(openingBoss); _form=null; }
                Cleanup();
                Note("二运结束，记录 "+_errors+" 项提示，终局潜能量（MT→D4）："+string.Join("/",_energy));
                if(complete!=null) complete((int[])_energy.Clone(),openingBoss);
                else FinishTimeline();
            },"二运结束");
            Play(t);
        }
        private void Solar(uint id)
        {
            Party[0].ActorControl(ActorControlCategory.TargetIcon,0x157,Party[0].Id);
            _male.FollowTopEnmity=EnmityFollowMode.Disabled;
            _male.FaceNetwork(Aim(_male.Pos,Party[0].Pos));
            _male.Cast(id,target:Party[0],castTime:4.7f,executeOnFinish:false);
            Note("太阳射线：MT → ST，分开5米。");
        }
        private void SolarHit(int slot,uint id)
        {
            var target=Party[slot]; var hits=Party.Where(a=>Vector2.Distance(a.Pos,target.Pos)<=5).ToArray();
            _male.ExecuteActionEffect(id,target,hitTargets:hits,packetTargetCapacity:8);
            if(hits.Length!=1) Error("太阳射线 "+Roles[slot]+" 波及 "+Names(hits.Where(a=>a!=target).Select(a=>Party.IndexOf(a))));
        }
        private void Mark(MarkerType[] types,int[] order)
        {
            ClearMarks();
            for(int i=0;i<8;i++) { EntityManager.Mark(types[i],Party[order[i]].Id); _owned.Add(types[i]); }
        }
        private void ClearMarks()
        {
            foreach(var type in _owned.ToArray())
                try { EntityManager.Mark(type,SimCombatLog.NoTarget); _owned.Remove(type); }
                catch(Exception ex) { Error("头标回收："+ex.Message); }
        }
        private void Link(SimActor a,SimActor target,uint type)
        {
            Unlink(a); a.TetherTo(target,type); _links.Add(a,type);
        }
        private void Unlink(SimActor a)
        {
            if(a==null || !_links.TryGetValue(a,out uint type)) return;
            try { if(a.IsActive) a.CancelTether(0,type); _links.Remove(a); }
            catch(Exception ex) { Error("连线回收："+ex.Message); }
        }
        private void Omen(string name,Vector2 start,float angle,float x,float y,double duration,Vector4 color)
        {
            try { VfxManager.ShowOmen(name,V(start),angle,new Vector3(x,y,1),duration,this,color); }
            catch(Exception ex) { if(!_omenError) Error("辅助预兆不可用，请看坐标提示："+ex.Message); _omenError=true; }
        }
        private void ClearOmens()
        {
            try { VfxManager.Remove(this); } catch(Exception ex) { Error("辅助预兆回收："+ex.Message); }
        }
        private void Cleanup()
        {
            _stopped=true;
            if(_male?.IsActive==true) _male.FollowTopEnmity=EnmityFollowMode.Disabled;
            if(_form?.IsActive==true) _form.FollowTopEnmity=EnmityFollowMode.Disabled;
            foreach(var actor in _links.Keys.ToArray()) Unlink(actor);
            ClearFrontStatuses(); ClearWorldStatuses();
            ClearTowers(); ClearMarks(); ClearOmens();
            // Standalone and full-run Sigma own these NPCs; neither path owns party actors here.
            foreach(var actor in _actors.ToArray()) Delete(actor);
        }
        protected override void OnStop() => Cleanup();
    }
}
