using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;

using Simulant.Simulation;
using T = Simulant.Content.U6b.Presets.OmegaClock;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U6b.Presets
{
    [PhaseSelectionOrder(5.03)]
    internal class P53三运 : SimPresetBase, IRerollOnRetry
    {
        public override int TerritoryId => 1122;
        public override string Name => "P5-3 三运";
        public override string Author => "Simulant / P5维护";
        public override DateTime LastUpdated => new DateTime(2026,12,24);
        public override PhaseData Phase => U6b.P5;
        public override WaymarkLayout Waymarks => U6b.Waymarks;
        public override int Level => 90;
        public override Type SimLogicType => typeof(U6b53_三运Logic);
        public override string Description =>
            "P5 三运 · 独立练习 0.42。普通重开重抽，选项不变按 Shift 点主面板重开复盘。本人手动移动，失误看日志。" +
            "两组男女分身依次出现，按实战样本随机方位、姿态和扩散起手。看剑盾定方向、腿刀近冰封远；转场提示为练习点。" +
            "两轮均以提示方向为北（先危险半场，再场边本体）。锁1左内、攻1左边、攻2右边；锁2下标左下、攻3下标右上、攻4下标右下。" +
            "第二轮冲击波自动连到禁止1、2，无需接线。以本体为北，禁止1去左上、禁止2去右上场边。按实际传递累计潜能，目标全员三层。不判DPS。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            P5Practice.RoleOption(nameof(U6b53_三运Logic.PlayerSlot)),
            new ComboBoxOption<int>(nameof(U6b53_三运Logic.Focus),"本人世界点名",-1,
                new Map<int>{[-1]="随机（含无点名）",[0]="一号远",[1]="一号近",[2]="二号远",[3]="二号近"}),
            new ComboBoxOption<int>(nameof(U6b53_三运Logic.Sample),"点名初始层（远/近）",-1,
                new Map<int>{[-1]="随机样本",[0]="日志 1/2 → 2/2",[1]="攻略 2/1 → 1/2"}),
            new ComboBoxOption<int>(nameof(U6b53_三运Logic.MonitorSide),"危险半场",-1,
                new Map<int>{[-1]="随机东西",[1]="B 东",[3]="D 西"}),
            new ComboBoxOption<int>(nameof(U6b53_三运Logic.BugSide),"场边本体",-1,
                new Map<int>{[-1]="随机正点",[0]="A 北",[1]="B 东",[2]="C 南",[3]="D 西"}),
        };
    }

    internal partial class U6b53_三运Logic : SimLogicBase
    {
        [SimOption] internal int PlayerSlot { get; set; }
        [SimOption(Optional=true)] internal int Focus { get; set; } = -1;
        [SimOption(Optional=true)] internal int Sample { get; set; } = -1;
        [SimOption(Optional=true)] internal int MonitorSide { get; set; } = -1;
        [SimOption(Optional=true)] internal int BugSide { get; set; } = -1;
        private int Self => PlayerSlot-1;
        private static readonly string[] Roles={"MT","ST","H1","H2","D1","D2","D3","D4"};
        private static Vector2 Center => OmegaPlan.Center;
        private OmegaPlan _plan;
        private SimActor _boss, _omega, _bug;
        private readonly SimActor[] _copies=new SimActor[4], _helpers=new SimActor[6];
        private readonly OmegaAoe[] _copyAoes=new OmegaAoe[3], _spreadAoes=new OmegaAoe[2];
        private double _zero;
        private int _mistakes, _generation;
        private bool _continuing, _stopped;
        private uint MonitorAction => _plan.Quarter[0]==3 ? 0x7B97u : 0x7B96u;
        public U6b53_三运Logic(PluginHost host, SimPresetBase preset) : base(host,preset) { }

        protected override void BuildTimeline(SimTimeline timeline)
        {
            ResetPhase();
            _continuing=false;
            PlayerSlot=PracticeRoleOption.Fixed(PlayerSlot);
            _plan=OmegaPlan.Draw(Random,Self,Focus,Sample,MonitorSide,BugSide);
            timeline.At(0,()=>GeneratePartyMembers(PlayerSlot,PrepareActors),"准备三运小队");
        }
        // The parent already staged the party, has resolved Sigma's last tankbuster, and owns the session.
        internal void StartContinuation(int playerSlot,int[] potentialBySlot,SimActor openingBoss=null)
        {
            if(_plan!=null || _stopped || Party.Count!=8 || Party.Any(a=>!a.IsActive))
                throw new InvalidOperationException("三运续接需要已就绪的原班八人小队，不能重复启动。");
            if(playerSlot<1 || playerSlot>8) throw new ArgumentOutOfRangeException(nameof(playerSlot));
            if(potentialBySlot==null || potentialBySlot.Length!=8 || potentialBySlot.Any(v=>v<0))
                throw new ArgumentException("三运续接需要按 MT 至 D4 排列的八项实际层数。",nameof(potentialBySlot));
            ResetPhase();
            _boss=openingBoss;
            _continuing=true;
            PlayerSlot=playerSlot;
            Array.Copy(potentialBySlot,_potential,8);
            _plan=OmegaPlan.DrawContinuation(Random,_potential,out bool valid);
            if(!valid) _host.LogWarning("[三运] 二运实际层数不是四人1层、四人2层；保留实际层数、不补层，三运仍按训练分工继续。实际："+string.Join(" / ",_potential));
            PrepareActors();
        }
        internal void StopContinuation() => OnStop();

        private void ResetPhase()
        {
            _generation++;
            _stopped=false;
            _boss=null;
            _missedRally=false;
            _mistakes=0;
        }
        private void Note(string msg) => _host.LogSim("[三运] "+msg);
        private void Error(string msg)
        {
            _mistakes++;
            _host.LogWarning($"[三运 {Scheduler.ElapsedSeconds-_zero:+0.00;-0.00;0.00}s] {msg}");
        }
        private static Vector3 V(Vector2 p) => new Vector3(p.X,p.Y,0);
        private static float Aim(Vector2 a,Vector2 b) => (float)Math.Atan2(b.X-a.X,b.Y-a.Y);
        private static Vector2 Formation(int i) => i==0 ? new Vector2(100,94.5f) : i==1 ? new Vector2(93,98) : new Vector2(100+(i-4.5f)*.8f,106);
        private void Move(int slot,Vector2 pos,double by,double until)
        {
            if(slot==Self || !Party[slot].IsActive) return;
            Party[slot].MoveForMechanic(SimPosition.Ellipse(pos,.10f),_zero+by,_zero+until,urgent:true);
        }
        private void Spawn(uint id,uint name,Vector2 p,float heading,Action<SimActor> ready,byte state=0)
        {
            int generation=_generation;
            EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec {
                BNpcBaseId=id, BNpcNameId=name, Level=90, Pos=V(p), Heading=heading, ModelState=state,
                ModelCharaId=id==15720 ? (ushort?)OmegaOpening.FemaleModel : null,
                Targetable=id==15720, EnemyListVisibility=id==15720?(bool?)null:false,
                AnimationState=(byte)(id==15724?0x10:0), MaxHealthPoints=id==15720?13707136u:10380000u
            },actor=>{
                if(_stopped || generation!=_generation){EntityManager.Delete(actor);return;}
                actor.FollowTopEnmity=EnmityFollowMode.Disabled; ready(actor);
            });
        }
        private void PrepareActors()
        {
            for(int i=0;i<8;i++)
            {
                if(i==Self) continue;
                if(!_continuing){Party[i].Pos=Formation(i); Party[i].Heading=Aim(Party[i].Pos,Center);}
                Party[i].ConfigureBehavior(new SimActorBehaviorOptions { AttackTarget=false, DelayArrival=false, IdleRadius=0, RouteAngleDegrees=0 });
            }
            int generation=_generation;
            double handoff=Scheduler.ElapsedSeconds+OmegaOpening.HandoffLead;
            var ready=WhenAllActorsReady(1+_helpers.Length,()=>Scheduler.ScheduleAfter(
                _continuing ? Math.Max(0,handoff-Scheduler.ElapsedSeconds) : .3,()=>{
                if(!_stopped && generation==_generation)StartMechanic();
            },"开始三运"));
            // 全程沿用刚放完太阳射线的 F，已在场中且可选中。三运接管其回收责任。
            if(_boss!=null) { Require(_boss); ready(); }
            else Spawn(15720,OmegaOpening.FemaleName,Center,(float)Math.PI,a=>{
                _boss=a;
                a.ActorControl(ActorControlCategory.SetModelAttributes,0x32u);
                ready();
            },11);
            for(int i=0;i<_helpers.Length;i++)
            {
                int slot=i;
                Dummy(V(Center),0,actor=>{
                    if(_stopped || generation!=_generation){EntityManager.Delete(actor);return;}
                    _helpers[slot]=actor; ready();
                },OmegaOpening.FemaleName);
            }
        }
        private void StartMechanic()
        {
            double lead=_continuing?0:T.Lead;
            _zero=Scheduler.ElapsedSeconds+lead;
            EntityManager.SetPartyEnmity(_boss,100,90,30,30,50,50,50,50);
            // 全程已在二运末段完成第一次死刑；接入时马上读 8015，不再追击。
            _boss.FollowTopEnmity=_continuing ? EnmityFollowMode.Disabled : EnmityFollowMode.MoveAndFace;
            for(int i=0;i<8;i++){
                if(!_continuing){_potential[i]=_plan.Initial[i]; Party[i].SetStatus(0xD74,0,(ushort)_potential[i]);}
                Move(i,Formation(i),_continuing?4.9:-21,10);
            }
            Note($"本人 {Roles[Self]}，潜能 {_potential[Self]} 层。手动走位；"+(_continuing?"承接二运层数。":"首组按读条目标无敌双吃，其他人避开。")+"模板："+(_plan.Sample==0?"日志":"攻略"));
            var t=new SimTimeline();
            int generation=_generation;
            void At(double dt,Action run,string label)
            {
                if(lead+dt<0)return;
                t.At(lead+dt,()=>{if(!_stopped && generation==_generation)run();},label);
            }
            if(!_continuing)
                OmegaOpening.Schedule(At,()=>_boss,Party,Self,Roles,boss=>EntityManager.GetPartyEnmityOrder(boss).FirstOrDefault(),
                    EntityManager.UseInvulnerability,Note,Error);
            foreach(double auto in new[]{5.655,8.689,11.717,14.744,17.773,20.801,23.830,26.862,29.892,78.821,81.851})
                At(auto,()=>{
                    var target=EntityManager.GetPartyEnmityOrder(_boss).FirstOrDefault(a=>a.IsActive);
                    if(target!=null) _boss.ExecuteActionEffect(0x7C02,target);
                },"F 普攻");
            At(0,()=>_boss.Cast(0x8015u,castTime:4.7f,executeOnFinish:false),"8015 代码：能（欧米茄）");
            // 8015 是 F 的 100 米团伤，和后续分身、扩散分开结算；命中不等同于实际扣血。
            At(4.987,()=>{
                _boss.ExecuteActionEffect(0x8015,_boss,hitTargets:Party.Where(a=>a.IsActive &&
                    Vector2.DistanceSquared(a.JudgementPosition,_boss.Pos)<=100*100).ToArray(),packetTargetCapacity:8);
                // 只有主 F 在普攻期追击一仇。近身只转向，起步和停步距离由运行时处理。
                _boss.FollowTopEnmity=EnmityFollowMode.MoveAndFace;
            },"代码团伤");
            At(T.Debuffs,AssignStatuses,"一号与二号世界");
            At(14.299,()=>{
                Require(_omega).Cast(_plan.SpreadAction,castTime:7.7f,executeOnFinish:false);
                Rally(0);
            },"扩散波动炮与首落位");
            At(22.271,()=>_omega.ExecuteActionEffect(_plan.SpreadAction,_omega),"扩散发动");
            At(26.371,()=>_omega.ExecuteActionEffect(_plan.TurnAction,_omega),"扩散转向");
            for(int k=0;k<2;k++)
            {
                int r=k;
                At(T.Appear[r],()=>SpawnCopies(r),"分身就位");
                At(T.Copies[r],()=>Copies(r,false),"分身读条");
                At(T.Spread[r],()=>Spread(r,false),"扩散读条");
                At(T.CopyHit[r],()=>Copies(r,true),"分身结算");
                At(T.SpreadHit[r],()=>Spread(r,true),"扩散与落位检查");
                At(T.SpreadHit[r]+1,()=>{EntityManager.Delete(_copies[2*r]);EntityManager.Delete(_copies[2*r+1]);},"回收分身");
                for(int j=0;j<3;j++){
                    int step=j;
                    At(T.World[r,step],()=>ResolveWorld(r,step),$"世界 {r+1} 第 {step+1} 跳");
                }
            }
            At(23.55,()=>Rally(1),"切换第二落点");
            At(30.05,()=>{
                _boss.FollowTopEnmity=EnmityFollowMode.Disabled;
                _boss.SetTargetable(false); EntityManager.SetEnemyListVisibility(_boss,false);
                _boss.ActorControl(ActorControlCategory.PlayActionTimeline,0x1E39);
                EntityManager.SetCombatTarget(null);
            },"F退场");
            At(T.Monitor,()=>{_omega.Cast(MonitorAction,castTime:9.7f,executeOnFinish:false);MarkRound(0);},"探测与第一轮头标");
            At(40.508,()=>_omega.ExecuteActionEffect(MonitorAction,_omega),"探测发动");
            At(T.MonitorHit,ResolveMonitor,"双探测判定");
            At(42.4,()=>{
                EntityManager.Delete(_omega);
                var p=_plan.Point(1,0,-20);
                Spawn(15724,7695,p,Aim(p,Center),a=>_bug=a);
                MarkRound(1);
            },"重标与场边本体");
            At(T.Lines,StartLines,"冲击波双线");
            At(T.Shock,()=>Require(_bug).Cast(0x7E76u,castTime:11.6f,executeOnFinish:false),"冲击波读条");
            At(56.218,()=>_bug.ExecuteActionEffect(0x7E76,_bug),"冲击波发动");
            At(56.439,()=>_bug.ExecuteActionEffect(0x7B99,_bug),"冲击波追击");
            At(T.ShockHit,ResolveShock,"黑圈判定");
            At(60.65,ReturnParty,"回场");
            // 入场动画期间先让坦克从世界点回位，再允许拉动，避免追到旧站位。
            At(62.65,()=>_boss.FollowTopEnmity=EnmityFollowMode.MoveAndFace,"返场 F 跟随一仇");
            At(66.557,SolarCast,"返场太阳射线");
            At(71.548,()=>SolarHit(0,0x81AD),"返场 MT");
            At(74.761,()=>{
                SolarHit(1,0x7B02);
                _boss.FollowTopEnmity=EnmityFollowMode.MoveAndFace;
            },"返场 ST");
            At(82.521,()=>{
                _boss.FollowTopEnmity=EnmityFollowMode.Disabled;
                _boss.ExecuteActionEffect(0x7B43,_boss);
            },"收尾");
            At(83.951,()=>{
                _boss.ActorSetPos(V(Center),(float)Math.PI);
                _boss.Cast(0x7B87u,castTime:9.7f,executeOnFinish:false);
                Note("盲信：C点集合面向A，保留LB。仅演出，不判血量与击退。");
                for(int i=0;i<8;i++) Move(i,new Vector2(100+(i-3.5f)*.35f,113),91,96);
            },"盲信读条");
            At(93.941,()=>_boss.ExecuteActionEffect(0x7B87,_boss),"盲信");
            At(94.030,()=>{
                _helpers[0].ActorSetPos(V(Center),0);
                _helpers[0].Cast(0x7F72u,castTime:.9f,executeOnFinish:false);
            },"末段读条");
            At(T.End,()=>_helpers[0].ExecuteActionEffect(0x7F72,_helpers[0],hitTargets:Party,packetTargetCapacity:8),"末段效果");
            At(T.End+1,()=>{
                Note($"练习结束：{_potential.Count(v=>v==3)}/8 人三层，{_mistakes} 条失误提示。");
                if(_continuing)StopContinuation();
                FinishTimeline();
            },"结束三运");
            Play(t);
        }
        private static SimActor Require(SimActor a)
        {
            if(a==null || !a.IsActive) throw new InvalidOperationException("三运演出实体未就绪，请重开练习。");
            return a;
        }
        private void SolarCast()
        {
            _boss.FollowTopEnmity=EnmityFollowMode.Disabled;
            Party[0].ActorControl(ActorControlCategory.TargetIcon,0x157,Party[0].Id);
            _boss.FaceNetwork(Aim(_boss.Pos,Party[0].Pos));
            _boss.Cast(0x81ADu,target:Party[0],castTime:4.7f,executeOnFinish:false);
        }
        private void SolarHit(int tank,uint action)
        {
            var hit=OmegaPlan.Splash(Snapshot(),tank,5);
            _boss.ExecuteActionEffect(action,Party[tank],hitTargets:hit.Select(i=>Party[i]),packetTargetCapacity:8);
            if(hit.Length!=1) Error(Roles[tank]+" 太阳射线波及 "+Names(hit.Where(i=>i!=tank))+"，远离死刑目标。");
        }
        private void SpawnCopies(int r)
        {
            if(r==0) Spawn(14669,7636,Center,(float)Math.PI,a=>_omega=a);
            var pair=_plan.Pairs[r];
            for(int k=0;k<2;k++){
                int i=2*r+k; bool female=k==0;
                var p=female ? pair.Female : pair.Male;
                bool armed=female ? pair.Leg : pair.Shield;
                Spawn(female?15722u:15721u,female?12258u:12257u,p,Aim(p,Center),a=>{
                    _copies[i]=a;
                    // 腿刀、盾均为 0031:31 + 003F:4。先切部件再播放入场，姿态与实际技能一致。
                    a.ActorControl(ActorControlCategory.SetModelAttributes,armed ? 0x31u : 0x32u);
                    a.ActorControl(ActorControlCategory.PlayActionTimeline,0x1E43);
                },(byte)(armed ? 4 : 0));
            }
        }
        private void Rally(int r)
        {
            var pair=_plan.Pairs[r];
            Note($"第{r+1}组：F {(pair.Leg?"腿刀":"冰封")}、M {(pair.Shield?"盾":"剑")}，扩散打{(pair.FanEW?"东西":"南北")}，"+
                $"去 {pair.Destination}（{pair.Rally.X:F1}, {pair.Rally.Y:F1}）。"+(r==0 ? "下一组："+_plan.Pairs[1].Destination+"。" : ""));
            for(int i=0;i<8;i++)Move(i,pair.Rally,T.CopyHit[r]-.6,T.SpreadHit[r]+.1);
        }
        private void Copies(int r,bool resolve)
        {
            var pair=_plan.Pairs[r];
            var female=Require(_copies[2*r]);
            var male=Require(_copies[2*r+1]);
            if(!resolve)
            {
                var femalePos=female.Pos; var femaleHeading=female.Heading;
                var malePos=male.Pos; var maleHeading=male.Heading;
                female.Cast(pair.FemaleAction,omenPosition:V(femalePos),omenHeading:femaleHeading,castTime:1.2f,executeOnFinish:false);
                male.Cast(pair.MaleAction,omenPosition:V(malePos),omenHeading:maleHeading,castTime:1.2f,executeOnFinish:false);
                _copyAoes[0]=pair.Leg ? OmegaAoe.Leg(femalePos,femaleHeading,true) : OmegaAoe.Ice(femalePos,femaleHeading);
                _copyAoes[1]=OmegaAoe.Male(malePos,maleHeading,pair.Shield);
                // 保留原生分身读条和两侧判定，不再额外铺两块 36×80 的训练色块。
                if(pair.Leg) _copyAoes[2]=OmegaAoe.Leg(femalePos,femaleHeading,false);
                return;
            }
            var pos=Snapshot();
            if(pair.Leg)
            {
                // The parent cast is animation only; the two offset hitboxes belong to the same female actor.
                female.ExecuteActionEffect(pair.FemaleAction,female,hitTargets:Array.Empty<SimActor>());
                ResolveAoE(female,_copyAoes[0],pos,"剑连击 B");
                ResolveAoE(female,_copyAoes[2],pos,"剑连击 B");
            }
            else ResolveAoE(female,_copyAoes[0],pos,"冰封");
            ResolveAoE(male,_copyAoes[1],pos,pair.Shield?"盾连击":"剑击");
            CheckRally(r);
        }
        private bool _missedRally;
        private void CheckRally(int r)
        {
            var pair=_plan.Pairs[r];
            if(!_missedRally && Vector2.Distance(Party[Self].JudgementPosition,pair.Rally)>2.3f){
                _missedRally=true;
                Error($"分身第{r+1}次：偏离本轮集合点 {pair.Destination}（训练半径2.3米，伤害范围另判）。");
            }
        }
        private void Spread(int r,bool resolve)
        {
            if(!resolve)
            {
                var origin=Require(_omega).Pos;
                for(int i=0;i<2;i++)
                {
                    _spreadAoes[i]=OmegaAoe.Spread(origin,_plan.Pairs[r].FanEW,i);
                    _helpers[i].ActorSetPos(V(origin),_spreadAoes[i].Heading);
                    // 保留扩散本体演出，助手只锁定朝向并结算，避免扇形填色盖住分身。
                }
                return;
            }
            var pos=Snapshot();
            for(int i=0;i<2;i++)ResolveAoE(_helpers[i],_spreadAoes[i],pos,"扩散波动炮");
            CheckRally(r);
            _missedRally=false;
        }
        private void ResolveAoE(SimActor caster,OmegaAoe aoe,Vector2[] pos,string label)
        {
            var hit=Enumerable.Range(0,pos.Length).Where(i=>aoe.Contains(pos[i])).ToArray();
            caster.ExecuteActionEffectAt(aoe.Action,V(aoe.Origin),aoe.Heading,hitTargets:hit.Select(i=>Party[i]).ToArray(),packetTargetCapacity:8);
            if(hit.Length>0) Error(label+"命中 "+Names(hit)+"，请检查分身姿态和扩散方向。");
        }
        private void ReturnParty()
        {
            ClearMarks(); EntityManager.Delete(_bug);
            _boss.ActorSetPos(V(Center),(float)Math.PI);
            _boss.ActorControl(ActorControlCategory.PlayActionTimeline,0x1E43);
            _boss.ActorControl(ActorControlCategory.SetModelState,11);
            _boss.ActorControl(ActorControlCategory.SetModelAttributes,0x32u);
            _boss.SetTargetable(true);
            EntityManager.SetEnemyListVisibility(_boss,true);
            for(int i=0;i<8;i++)Move(i,Formation(i),65.9,83.9);
            Note("返场双击 MT → ST。两坦分开，其余人南侧集合。");
        }
    }
}
