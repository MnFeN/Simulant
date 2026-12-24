using Simulant.Core.Entity;
using Simulant.Game;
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
    internal partial class U6b52_二运Logic
    {
        private readonly int[] _tracking={-1,-1};
        private readonly bool[] _vulnerable=new bool[8];
        private ushort FaultId => _plan.Far ? (ushort)0xD64 : (ushort)0xD63;
        private void FrontTimeline(SimTimeline t)
        {
            Schedule(t,8.062,AssignPairs,"世界、故障、四对连线");
            Schedule(t,8.772,()=>SpawnArms(false),"第一轮激光手");
            Schedule(t,12,()=>
            {
                var m=Point(_plan.M,0,20); Place(_male,m,Aim(m,Center));
                Spawn(15724,7695,Point(_plan.M,180,20),a=>_bug=a);
                Note("M在"+Compass[_plan.M]+"，作为12点；准备斜米八方。");
            },"M 与对侧欧米茄");
            Schedule(t,16.5,()=>Spawn(14669,7636,Center,a=>_head=a),"波动炮源");
            Schedule(t,18.255,()=>
            {
                for(int i=0;i<8;i++) if(Cannon(i))
                {
                    var a=Party[_plan.Front[i]]; a.ActorControl(ActorControlCategory.TargetIcon,0xF4,a.Id);
                }
            },"波动炮六人");
            Schedule(t,WaveCast,()=> (_head??Helper(0,Center)).Cast(0x7B73u,castTime:7.7f,executeOnFinish:false),"7B73 开读");
            Schedule(t,18.433,SpreadParty,"首轮标记与分散");
            // 8014 的主实体在 M 侧依次变身 493、492；对侧 7B98 仍由独立欧米茄释放。
            Schedule(t,InsectForm,()=>
            {
                _male.SetTargetable(false);
                EntityManager.SetEnemyListVisibility(_male,false);
                _male.ActorControl(ActorControlCategory.SetRenderVisibility,0);
                ChangeForm(7635,2323,6,InsectIdle);
            },"493 形态");
            Schedule(t,23.824,()=>_bug?.ExecuteActionEffect(0x7B98,_bug),"循环程序");
            Schedule(t,24.588,()=>{ _looperActive=true; foreach(var actor in Party) actor.SetStatus(0xD80,18); },"循环程序状态");
            Schedule(t,InsectIdle,SetFormIdle,"493 状态 6→11");
            Schedule(t,26.326,()=>_head?.ExecuteActionEffect(0x7B73,_head),"7B73 效果");
            Schedule(t,Arms,()=>ResolveArms(false),"7B72 第一轮最远引导");
            Schedule(t,WaveHit,ResolveWave,"7B74 扇形判定");
            Schedule(t,TowerPrep,PrepareTowers,"回收首轮实体，准备击退走位");
            Schedule(t,TowerShow,ShowTowers,"显示单人、双人塔");
            Schedule(t,FemaleForm,()=>ChangeForm(OmegaOpening.FemaleName,OmegaOpening.FemaleModel,5,FemaleIdle),"492 形态，仍在场边");
            Schedule(t,FemaleIdle,SetFormIdle,"492 状态 5→11");
            Schedule(t,34.797,()=>Note("面向少塔侧，距场中约"+LaunchRange+"米对准"+_plan.TowerCall(_plan.FrontOf(Self))+"。击退时换标，仍按首标踩塔。"),"击退准备");
            Schedule(t,BossCenter,()=>{ if(_form!=null) Place(_form,Center,PushHeading); },"F 沿 M 侧朝向到场中");
            Schedule(t,Push,Knockback,"7B2E 径向击退");
            // 二标在击退途中出现，踩塔和故障距离仍使用首轮分工。
            Schedule(t,SecondMark,()=>Mark(SecondMarkers,_plan.Back),"击退途中换第二轮头标");
            Schedule(t,36.85,CheckLanding,"检查强制击退实际落点后再微调");
            Schedule(t,39.019,()=>_form?.ActorControl(ActorControlCategory.PlayActionTimeline,0x1E39),"场中 F 退场");
            Schedule(t,Towers,ResolveTowers,"7B04/05 踩塔");
            for(double time=8.162;time<Towers;time+=0.1)
                Schedule(t,time,()=>UpdateLines(Snapshot()),"固定搭档故障距离");
            TrackArms(t,8.772,Arms);
        }
        private void AssignPairs()
        {
            _faultActive=_worldActive=true;
            Party[_plan.Back[0]].SetStatus(0xD73,56);
            Party[_plan.Back[1]].SetStatus(0xD72,56);
            for(int i=0;i<8;i++)
            {
                var a=Party[_plan.Front[i]];
                a.ActorControl(ActorControlCategory.TargetIcon,(uint)(0x1A0+_plan.Symbol(i)),a.Id);
                a.SetStatus(FaultId,32);
                if(i<4) Link(a,Party[_plan.Front[Pair(i)]],0xDE);
            }
            UpdateLines(Snapshot());
            Note("索尼线固定搭档，不能截线。激光手各连距该手最远的人，走得更远即可接线，命中前可再转移。");
            Note((_plan.Far ? "远线≥34" : "中线20–26")+"，你的搭档："+Roles[_plan.Front[Pair(_plan.FrontOf(Self))]]+"；移动时可暂时有易伤，分散和塔结算时检查。");
        }
        private void ClearFrontStatuses()
        {
            if(!_faultActive && !_looperActive) return;
            for(int i=0;i<Party.Count;i++) if(Party[i].IsActive)
            {
                SetVulnerability(i,false);
                if(_faultActive) Party[i].RemoveStatus(FaultId);
                if(_looperActive) Party[i].RemoveStatus(0xD80);
            }
            _faultActive=_looperActive=false;
        }
        private void ClearWorldStatuses()
        {
            if(!_worldActive) return;
            for(int i=0;i<2;i++)
            {
                var holder=Party[_plan.Back[i]];
                if(holder.IsActive) holder.RemoveStatus((ushort)(i==0 ? 0xD73 : 0xD72));
            }
            _worldActive=false;
        }
        private void SetVulnerability(int slot,bool bad)
        {
            if(_vulnerable[slot]==bad) return;
            _vulnerable[slot]=bad;
            if(bad) Party[slot].SetStatus(0xD26,33); else Party[slot].RemoveStatus(0xD26);
        }
        private void UpdateLines(Vector2[] pos,string check=null)
        {
            for(int i=0;i<4;i++)
            {
                int a=_plan.Front[i], b=_plan.Front[Pair(i)];
                float d=Vector2.Distance(pos[a],pos[b]);
                bool bad=!_plan.LineOK(d);
                SetVulnerability(a,bad); SetVulnerability(b,bad);
                if(bad && check!=null) Error(check+"："+Roles[a]+" 与 "+Roles[b]+" 距离 "+d.ToString("0.0")+(_plan.Far ? "，远线至少34。" : "，中线应在20–26。"));
            }
        }
        private void SpreadParty()
        {
            Mark(FirstMarkers,_plan.Front);
            for(int i=0;i<8;i++) Move(_plan.Front[i],_plan.Spread(i),25.8,27.6);
            int seat=_plan.FrontOf(Self);
            Note("M在"+Compass[_plan.M]+"，你是"+First[seat]+(Cannon(seat) ? "，扇形别重叠" : "，稍靠外引最远手")+"，目标"+XY(_plan.Spread(seat)));
        }
        private void SpawnArms(bool last)
        {
            for(int i=0;i<2;i++)
            {
                int arm=i;
                Spawn(15719,7638,_plan.Arm(i,last),a=>{ _hands[arm]=a; a.ActorControl(ActorControlCategory.PlayActionTimeline,0x1E43); });
            }
        }
        private Vector2[] Live() => Party.Select(a=>a.Pos).ToArray();
        private void TrackArms(SimTimeline t,double appear,double hit)
        {
            // Use live positions, not the optional delayed damage snapshot, for the visible hand-off.
            for(double time=appear+0.05;time<hit;time+=0.05)
                Schedule(t,time,()=>Track(Live()),"激光手实时最远连线");
        }
        // Each hand owns its own farthest line. Keep a stable tie by party slot.
        private int TrackHand(int i,SimActor hand,Vector2 source,Vector2[] pos)
        {
            int target=SigmaPlan.Select(pos,source,true);
            if(_tracking[i]!=target || !_links.ContainsKey(hand))
            {
                Link(hand,Party[target],0x11);
                _tracking[i]=target;
            }
            return target;
        }
        private void Track(Vector2[] pos)
        {
            for(int i=0;i<2;i++)
            {
                var hand=_hands[i]; if(hand==null || !hand.IsActive) continue;
                TrackHand(i,hand,hand.Pos,pos);
            }
        }
        private void ResolveArms(bool last)
        {
            var pos=Live();
            for(int i=0;i<2;i++)
            {
                // Final refresh and hit share one snapshot even if the player moved after the last tick.
                var hand=_hands[i];
                if(hand==null || !hand.IsActive) hand=Helper(i,_plan.Arm(i,last));
                var source=hand.Pos;
                int target=TrackHand(i,hand,source,pos);
                var hit=Enumerable.Range(0,8).Where(s=>InShot(source,pos[target],pos[s],false)).ToArray();
                float heading=Aim(source,pos[target]); hand.FaceNetwork(heading);
                hand.ExecuteActionEffect(0x7B72,Party[target],heading,hit.Select(s=>Party[s]),8);
                Note((last?"后半":"前半")+"激光手"+(i+1)+" 最远接线 → "+Roles[target]+(target==Self ? "（本人）" : ""));
                Unlink(hand); _tracking[i]=-1;
                if(target!=_plan.Bait(i,last) || hit.Length!=1)
                    Error((last?"后半":"前半")+"激光手"+(i+1)+" 应由 "+Roles[_plan.Bait(i,last)]+" 单引，实际最远 "+Roles[target]+"，命中 "+Names(hit));
            }
        }
        private void ReleaseArms()
        {
            ++_generation;
            for(int i=0;i<2;i++) { Unlink(_hands[i]); Delete(_hands[i]); _hands[i]=null; _tracking[i]=-1; }
        }
        private void ResolveWave()
        {
            var pos=Snapshot(); int helper=0;
            UpdateLines(pos,"波动炮");
            for(int i=0;i<8;i++)
            {
                int slot=_plan.Front[i];
                if(Vector2.Distance(pos[slot],_plan.Spread(i))>4 || Vector2.Distance(pos[slot],Center)>=20)
                    Error("八方 "+Roles[slot]+"（"+First[i]+"）偏位，应在 "+XY(_plan.Spread(i)));
                if(!Cannon(i)) continue;
                float h=Aim(Center,pos[slot]);
                var hit=Enumerable.Range(0,8).Where(s=>s==slot || InShot(Center,pos[slot],pos[s],true)).ToArray();
                Helper(helper++,Center,h).ExecuteActionEffect(0x7B74,Party[slot],h,hit.Select(s=>Party[s]),8);
                if(hit.Length!=1) Error("波动炮 "+Roles[slot]+" 扇形重叠："+Names(hit));
            }
        }
        private Vector2 FormOrigin => Point(_plan.M,0,20);
        private float PushHeading => Aim(FormOrigin,Center);
        private void SetFormIdle() => _form?.ActorControl(ActorControlCategory.SetModelState,11);
        private void ChangeForm(uint name,ushort model,byte state,double idleAt)
        {
            // 变身阶段不可选中；世界结束后 492 形态转为可选中的三运开场施法者。
            Delete(_form); _form=null;
            Spawn(15720,name,FormOrigin,a=>
            {
                _form=a;
                // ModelChara 直生不继承原生变身的初始腿部属性；十字分支先显式收刀。
                // 7B2A 两侧分支只在 LegBlades(true) 展开双刀。
                if(model==OmegaOpening.FemaleModel) a.ActorControl(ActorControlCategory.SetModelAttributes,0x32u);
                double now=Scheduler.ElapsedSeconds-_origin-Local(0);
                if(now>=idleAt) SetFormIdle();
                if(now>=BossCenter) Place(a,Center,PushHeading);
            },targetable:false,state:state,model:model);
        }
        // Local EObj indices are 0..39; leave the low scenery slots alone.
        private readonly List<EventObject> _towers=new List<EventObject>();
        private void ClearTowers()
        {
            for(int i=_towers.Count-1;i>=0;i--)
            {
                try { EntityManager.Delete(_towers[i]); _towers.RemoveAt(i); }
                catch(Exception ex) { _host.LogWarning("[二运] 塔回收失败："+ex.Message); }
            }
        }
        private void PrepareTowers()
        {
            ReleaseArms(); Delete(_head); Delete(_bug);
            // 分散结束先回中，塔出现后才按首标找少塔侧，避免 AI 提前泄露方向。
            for(int i=0;i<8;i++) Move(_plan.Front[i],Center,32,Push);
        }
        private void ShowTowers()
        {
            // 先给所有 D/E 地面塔分配槽位；落球只用剩余空位，不能挤掉后面的塔。
            var balls=new List<(Vector2 Pos,uint GroupState)>();
            const int eventStart=449;
            int next=24;
            byte FreeSlot()
            {
                while(next<40 && _host.EntityRegistry.Get((ushort)(eventStart+next))!=null) ++next;
                if(next>=40) throw new InvalidOperationException("没有空闲场地对象槽位");
                return (byte)next++;
            }
            bool warned=false;
            foreach(var group in _plan.Groups)
            {
                bool two=group.Count()==2;
                var tower=_plan.Tower(group.First());
                try
                {
                    uint floorGroup=_plan.TowerSharedGroupState(group.Key);
                    // b2726、b2727 的 SGB 均将 floor_on 定义为时间轴 1，与塔位组号独立。
                    _towers.Add(EntityManager.SpawnEObj(new EventObjectSpawnSpec
                    {
                        Index=FreeSlot(), BaseId=two ? 0x1EB83Eu : 0x1EB83Du, Pos=V(tower),
                        SharedTimelineState=1, SharedGroupState=floorGroup
                    }) ?? throw new InvalidOperationException("未生成塔对象"));
                    // 261：同坐标一塔一球，C 的高字比 D/E 小 8，低字均为 3。
                    balls.Add((tower,floorGroup-(8u<<16)));
                }
                catch(Exception ex)
                {
                    if(!warned) _host.LogWarning("[二运] 部分塔对象不可用，以金圈和白点标示塔位及人数："+ex.Message);
                    warned=true;
                }
                // 对象注册成功不代表已渲染，每个判定中心始终只画一组塔圈和人数点。
                double duration=Towers-TowerShow;
                Omen("general_1bf",tower,0,TowerRadius,TowerRadius,duration,new Vector4(1,0.73f,0.15f,0.45f));
                var tangent=Unit(_plan.TowerNorth*45+group.Key+90);
                for(int dot=0;dot<group.Count();dot++)
                    Omen("general_1bf",tower+tangent*(two ? (dot==0 ? -TowerDotOffset : TowerDotOffset) : 0),0,
                        0.45f,0.45f,duration,new Vector4(1,1,1,0.9f));
            }
            bool ballWarned=false;
            foreach(var ball in balls)
            {
                try
                {
                    // b2724 第一档映射到 fall_on（内部 ID 7，310 帧），不能直接把 7 当掩码。
                    _towers.Add(EntityManager.SpawnEObj(new EventObjectSpawnSpec
                    {
                        Index=FreeSlot(), BaseId=0x1EB83Cu, Pos=V(ball.Pos),
                        SharedTimelineState=1, SharedGroupState=ball.GroupState
                    }) ?? throw new InvalidOperationException("未生成落球对象"));
                }
                catch(Exception ex)
                {
                    if(!ballWarned) _host.LogWarning("[二运] 部分落球不可用，地面塔和踩塔判定保留："+ex.Message);
                    ballWarned=true;
                }
            }
            for(int i=0;i<8;i++) Move(_plan.Front[i],_plan.Launch(i),34.7,Push);
            var actual=_plan.TowerAngles;
            var seats=new[]{"攻击1","攻击2","攻击3","攻击4","锁链1","锁链2","锁链3","圆圈"};
            Note("实战日志分塔：M 在"+Compass[_plan.M]+"，少塔侧在"+Compass[_plan.TowerNorth]+"，相对方向"+(_plan.M==_plan.TowerNorth?"同向":"反向")+"；"+
                (_plan.Far?"远线五塔。":"中线六塔。")+string.Join("、",Enumerable.Range(0,8).Select(i=>seats[i]+"→"+XY(_plan.Tower(i))+
                    "（"+(_plan.Groups.Single(g=>g.Key==actual[i]).Count()==2?"双人":"单人")+"）"))+"。" );
            int seat=_plan.FrontOf(Self);
            var myTower=_plan.Groups.Single(g=>g.Key==_plan.Angle(seat));
            Note("首标"+First[seat]+" → 实战塔 "+_plan.TowerCall(seat)+"，同塔："+string.Join("、",myTower.Select(i=>First[i]+"·"+Roles[_plan.Front[i]]))+
                "。距中心4米沿塔径向起飞，击退后首标不变，按首标踩塔。"+(_plan.Far ? "远线落地再向外补一步。" : "中线直接留塔。"));
        }
        private void Knockback()
        {
            var source=_form;
            if(source==null || !source.IsActive)
            {
                source=Helper(0,Center,PushHeading);
                _host.LogWarning("[二运] 场中 F 未就绪，仍从场中结算强制击退。");
            }
            var launch=Live();
            for(int i=0;i<8;i++)
            {
                int slot=_plan.Front[i]; var offset=launch[slot]-Center;
                if(offset.Length()<0.1f || offset.Length()+PushDistance>=20 ||
                    Vector2.Distance(launch[slot]+Vector2.Normalize(offset)*PushDistance,_plan.Tower(i))>TowerRadius)
                    Error("击退 "+Roles[slot]+" 方向或距离不对，预计出界或错塔，应从 "+XY(_plan.Launch(i))+" 出发。");
            }
            source.ExecuteActionEffectAt(0x7B2E,V(Center),PushHeading,hitTargets:Party,packetTargetCapacity:8);
            // The eight actors share a single forced effect. The player gets no move intent or heading.
            SimKnockback.Resolve(Scheduler,Party,KnockbackEffect.Radial(Center,PushDistance,PushDuration),ignoreImmunity:true);
            Note("场中击退：本人起点 "+XY(launch[Self])+"，目标塔 "+XY(_plan.Tower(_plan.FrontOf(Self))));
        }
        private void CheckLanding()
        {
            var landed=Live();
            for(int i=0;i<8;i++)
            {
                int slot=_plan.Front[i]; var pos=landed[slot];
                if(Vector2.Distance(pos,Center)>=20) Error("击退落地出界："+Roles[slot]+" "+XY(pos));
                // Only the remote group needs an extra step. Do not auto-correct wrong launches.
                else if(_plan.Far && Vector2.Distance(pos,_plan.Tower(i))<=TowerRadius)
                    Move(slot,_plan.Land(i),38,40);
            }
            int seat=_plan.FrontOf(Self);
            Note("仍按首标"+First[seat]+" → "+_plan.TowerCall(seat)+"，本人实际落点 "+XY(landed[Self])+
                (_plan.Far ? "。远线向场边补一步，保持线长并留在塔内。" : "。中线留在塔心。"));
        }
        private void ResolveTowers()
        {
            var pos=Snapshot(); int index=0;
            UpdateLines(pos,"击退塔");
            foreach(var group in _plan.Groups)
            {
                var tower=_plan.Tower(group.First());
                var actual=Enumerable.Range(0,8).Where(i=>Vector2.Distance(pos[i],tower)<=TowerRadius && Vector2.Distance(pos[i],Center)<20).ToArray();
                var assigned=group.Select(i=>_plan.Front[i]).OrderBy(i=>i).ToArray();
                var source=Helper(index++,tower);
                if(actual.Length!=assigned.Length)
                {
                    Error("塔 "+XY(tower)+" 人数错误：需 "+assigned.Length+" 人，实际 "+actual.Length+" 人（"+Names(actual)+"）");
                    source.ExecuteActionEffectAt(0x7B06,V(tower),0,hitTargets:Party,packetTargetCapacity:8);
                }
                else
                {
                    source.ExecuteActionEffectAt(assigned.Length==1?0x7B04u:0x7B05u,V(tower),0,hitTargets:actual.Select(i=>Party[i]),packetTargetCapacity:8);
                    if(!actual.SequenceEqual(assigned)) Note("塔 "+XY(tower)+" 人数正确但与预定分工不同：预期 "+Names(assigned)+"，实际 "+Names(actual));
                }
            }
            foreach(var a in _links.Keys.ToArray()) Unlink(a);
            ClearFrontStatuses(); ClearTowers(); ClearOmens();
        }
    }
}
