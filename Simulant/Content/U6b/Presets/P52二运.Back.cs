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
        // Index 0: distant, index 1: near. Eligibility is per chain, damage is shared.
        private static readonly int[][] WorldMarks = { new[]{0,4,5}, new[]{1,6,7} };
        private readonly HashSet<int>[] _visited = { new HashSet<int>(), new HashSet<int>() };
        private readonly int[] _carrier = new int[2];
        private readonly Vector2[] _lastCenter = new Vector2[2];
        private Vector2 BladeOrigin => Point(_plan.F,0,10);
        private Vector2 Right => Unit(_plan.F*45+90);
        private int DelayedMark => _plan.DelayedBait(2) ? 2 : 3;
        private float RingHeading(int tick) => Aim(Center+_plan.Beam(tick),Center);
        private SimActor RingSource => _tail ?? Helper(5,Center,RingHeading(0));

        private void BackTimeline(SimTimeline t)
        {
            Schedule(t,40.3,BeginBack,"尾部组及第二轮起跑点");
            Schedule(t,41.72,()=>{ if(_form!=null) Place(_form,BladeOrigin,Aim(BladeOrigin,Center)); },"492 形态移至 F 侧");
            if(_plan.Sides) Schedule(t,42.122,()=>LegBlades(true),"腿刀姿态");
            Schedule(t,42.186,()=>
            {
                _form?.ActorControl(ActorControlCategory.SetRenderVisibility,1);
                _form?.ActorControl(ActorControlCategory.PlayActionTimeline,0x1E43);
                _tail?.ActorControl(ActorControlCategory.PlayActionTimeline,0x1E43);
            },"F 和尾部组入场");
            Schedule(t,42.825,()=>SpawnArms(true),"第二轮激光手");
            TrackArms(t,42.825,LastArms);
            Schedule(t,44.120,()=>
            {
                var tail=RingSource;
                tail.ActorControl(ActorControlCategory.TargetIcon,_plan.Turn>0 ? 0x9Cu : 0x9Du,tail.Id);
            },"尾部组旋向");
            Schedule(t,RingCast,()=>
            {
                // 263 的原生 50 米预兆从轴后方 25 米开始，不再叠画第二条。
                RingSource.Cast(0x7B8Fu,omenPosition:V(Center+_plan.Beam(0)*25),omenHeading:RingHeading(0),
                    castTime:2.7f,executeOnFinish:false);
                Note(_plan.Sides ? "腿刀打两侧：第一道激光过后进中线。" : "持杖打十字：在起跑点等十字判定，再动。");
            },"7B8F 背环激光");
            Schedule(t,54.200,()=>{ var tail=RingSource; tail.ExecuteActionEffect(0x7B8F,tail); },"7B8F 效果");
            for(int tick=0;tick<Pulses.Length;tick++)
            {
                int index=tick;
                Schedule(t,Pulses[index],()=>Pulse(index),"7B90 第"+(index+1)+"道");
            }
            if(_plan.Sides) Schedule(t,Pulses[0]+0.20,()=>
            {
                for(int i=0;i<8;i++) Move(_plan.Back[i],_plan.Inside(i),56.9,BladeHit);
            },"首发过后进中");
            Schedule(t,BladeCast,ShowBlade,"F 冰封或剑连击预兆");
            Schedule(t,BladeHit,ResolveBlade,"F 攻击判定");
            Schedule(t,BladeHit+0.10,StartPass,"十字/两侧后分组起跑");
            Schedule(t,59.76,()=>MoveRunners(1,61.10,61.30),"远组沿旋向跟进");
            Schedule(t,61.30,()=>MoveRunners(2,63.60,66.50),"远组左右就位");
            Schedule(t,Pulses.Last()+0.08,()=>
            {
                int mark=DelayedMark;
                Move(_plan.Back[mark],_plan.Final(mark),63.72,66.50);
                if(_plan.Back[mark]==Self) Note("末道已过，去 "+XY(_plan.Final(mark))+" 引手。");
            },"最末一发后补斜点");
            Schedule(t,60.425,()=>_form?.ActorControl(ActorControlCategory.PlayActionTimeline,0x1E39),"F 退场");
            if(_plan.Sides) Schedule(t,62.479,()=>LegBlades(false),"收起腿刀");
            Schedule(t,62.55,()=>{
                Delete(_tail);
                _form?.ActorControl(ActorControlCategory.SetRenderVisibility,0);
                ClearOmens();
            },"回收背环，隐藏 F 等待返场");
            for(int n=0;n<Worlds.Length;n++)
            {
                int step=n;
                Schedule(t,Worlds[step],()=>ResolveWorlds(step),"你好世界 第"+(step+1)+"次");
            }
            Schedule(t,LastArms,()=>ResolveArms(true),"7B72 第二轮最远引导");
            Schedule(t,65.00,ReleaseArms,"回收第二轮手");
            Schedule(t,66.50,ReturnParty,"撤二标、F 可选中、准备太阳射线");
        }

        private void LegBlades(bool active)
        {
            _form?.ActorControl(ActorControlCategory.SetModelAttributes,active ? 0x31u : 0x32u);
            _form?.ActorControl(ActorControlCategory.SetModelState,active ? 4u : 0u);
        }
        private void BeginBack()
        {
            _form?.ActorControl(ActorControlCategory.SetRenderVisibility,0);
            Spawn(15723,7639,Center,a=>{ _tail=a; a.FaceNetwork(RingHeading(0)); });
            for(int mark=0;mark<8;mark++) Move(_plan.Back[mark],_plan.Start(mark),50.8,BladeHit);
            int mine=_plan.BackOf(Self);
            Note("F在"+Compass[_plan.F]+"，视为12点，"+(_plan.Turn>0 ? "顺" : "逆")+"时针。你是"+Second[mine]+
                (NorthGroup(mine) ? "，去 F 侧" : "，去对侧")+"，先到 "+XY(_plan.Start(mine))+"。"+
                (_plan.Sides ? "两侧：首发后进 "+XY(_plan.Inside(mine)) : "十字：原地等冰封"));
        }
        private void Pulse(int index)
        {
            var pos=Snapshot(); var source=RingSource; float h=RingHeading(index);
            var hits=Enumerable.Range(0,8).Where(s=>_plan.InBeam(pos[s],index)).ToArray();
            source.FaceNetwork(h);
            source.ExecuteActionEffectAt(0x7B90,V(Center),h,hitTargets:hits.Select(s=>Party[s]),packetTargetCapacity:8);
            if(hits.Length>0) Error("背环激光第"+(index+1)+"道命中 "+Names(hits)+"，跟在旋转方向后方。");
            if(index==0 && _plan.Sides) Note("首发已过，现在进中线。");
            // Strategy feedback is not a beam hit: the nominal 120° sweep can miss the diagonal.
            if(index==Pulses.Length-1 && Vector2.Distance(pos[_plan.Back[DelayedMark]],_plan.Final(DelayedMark))<=4)
                Error("走位提示："+Roles[_plan.Back[DelayedMark]]+"（"+Second[DelayedMark]+"）提前到斜点，建议等末道判定后再走。");
        }
        private SimActor _bladeCaster;
        private void ShowBlade()
        {
            float heading=Aim(BladeOrigin,Center);
            // 7B2A/D 与 7B2E 均来自变身后的主实体，不借用三运的 15722 分身。
            _bladeCaster=_form;
            if(_bladeCaster==null || !_bladeCaster.IsActive)
            {
                _bladeCaster=Helper(4,BladeOrigin,Aim(BladeOrigin,Center));
                _host.LogWarning("[二运] F 未就绪，改用同位置辅助施法者。");
            }
            _bladeCaster.Cast(_plan.FemaleAction,omenPosition:V(BladeOrigin),omenHeading:heading,castTime:1.2f,executeOnFinish:false);
            if(!_plan.Sides) return;
            // 7B2B/C 自带 36×80 的预兆。263 起点在 F 身后 40 米，横向各偏移 22 米。
            // 不移动 F 或命中源，不再让两矩形从 F 脚下重叠覆盖中线。
            for(int i=0;i<2;i++)
            {
                var origin=BladeOrigin+_plan.Beam(0)*40+Right*(i==0 ? 22 : -22);
                Helper(i,BladeOrigin,heading).Cast(i==0 ? 0x7B2Bu : 0x7B2Cu,omenPosition:V(origin),
                    omenHeading:heading,castTime:1.2f,executeOnFinish:false);
            }
        }
        private void ResolveBlade()
        {
            var pos=Snapshot();
            var hits=Enumerable.Range(0,8).Where(s=>_plan.InBlade(pos[s])).ToArray();
            if(_plan.Sides)
            {
                _bladeCaster.ExecuteActionEffect(_plan.FemaleAction,_bladeCaster);
                for(int i=0;i<2;i++)
                {
                    bool right=i==0;
                    var side=hits.Where(s=>(Vector2.Dot(pos[s]-Center,Right)>0)==right).Select(s=>Party[s]);
                    _helpers[i].ExecuteActionEffectAt(right ? 0x7B2Bu : 0x7B2Cu,V(BladeOrigin),Aim(BladeOrigin,Center),
                        hitTargets:side,packetTargetCapacity:8);
                }
            }
            else _bladeCaster.ExecuteActionEffect(_plan.FemaleAction,_bladeCaster,hitTargets:hits.Select(s=>Party[s]),packetTargetCapacity:8);
            if(hits.Length!=0) Error((_plan.Sides ? "剑连击·腿刀两侧（首发后进中）" : "冰封·持杖十字（等判定）")+" 命中 "+Names(hits));
            for(int i=0;i<8;i++)
            {
                int s=_plan.Back[i];
                if(Vector2.Distance(pos[s],Center)>=20 || Vector2.Dot(pos[s]-Center,_plan.Beam(0))*(NorthGroup(i)?1:-1)<=0)
                    Error("F 攻击 "+Roles[s]+"（"+Second[i]+"）出界或站错组，应在"+(NorthGroup(i)?"F侧":"对侧"));
            }
        }
        private void StartPass()
        {
            MoveRunners(0,59.55,59.76);
            for(int i=0;i<8;i++) if(!Runner(i))
            {
                bool wait=_plan.DelayedBait(i);
                Move(_plan.Back[i],wait ? _plan.WaitBait() : _plan.Final(i),61.28,wait ? 61.85 : 66.50);
            }
            int mark=_plan.BackOf(Self);
            Note(Second[mark]+(Runner(mark) ? " 随旋向跑约90°" : _plan.DelayedBait(mark) ? " 在 "+XY(_plan.WaitBait())+" 等末道再动" : " 直接就位")+
                "，终点 "+XY(_plan.Final(mark))+"。禁止1固定左，禁止2固定右，传递结束前不要动。");
        }
        private void MoveRunners(int step,double arrival,double hold)
        {
            foreach(int mark in WorldMarks[0])
                Move(_plan.Back[mark],step==2 ? _plan.Final(mark) : _plan.Run(mark,step),arrival,hold);
        }
        private void ResolveWorlds(int step)
        {
            var pos=Snapshot();
            if(step==0)
            {
                ClearWorldStatuses();
                for(int i=0;i<8;i++)
                {
                    int slot=_plan.Back[i];
                    if(Vector2.Distance(pos[slot],Center)>=20 || Vector2.Distance(pos[slot],_plan.Final(i))>4)
                        Error("世界站位 "+Roles[slot]+"（"+Second[i]+"）偏位，应在 "+XY(_plan.Final(i)));
                }
            }
            for(int chain=0;chain<2;chain++)
            {
                bool far=chain==0; int expected=_plan.Back[WorldMarks[chain][step]];
                int slot=step==0 ? expected : SigmaPlan.Select(pos,pos[_carrier[chain]],far,_visited[chain]);
                string label=(far ? "远" : "近")+"世界第"+(step+1)+"次";
                uint action=far ? (step==0 ? 0x8110u : 0x8111u) : (step==0 ? 0x7B89u : 0x7B8Au);
                var from=step==0 ? pos[slot] : _lastCenter[chain];
                var hit=Enumerable.Range(0,8).Where(s=>Vector2.Distance(pos[slot],pos[s])<=(step==0 ? 8 : 4)).ToArray();
                Helper(2+chain+2*(step%2),from,Aim(from,pos[slot])).ExecuteActionEffect(action,Party[slot],
                    hitTargets:hit.Select(s=>Party[s]),packetTargetCapacity:8);
                if(slot!=expected) Error(label+" 应传给 "+Roles[expected]+"，实际 "+Roles[slot]+"，请检查间距。");
                if(hit.Length!=1) Error(label+" 溅射："+Names(hit));
                foreach(int s in hit)
                {
                    if(_energy[s]!=_plan.Initial[s]) Error(label+"："+Roles[s]+" 在本轮重复吃到世界。");
                    Party[s].SetStatus(0xD74,0,(ushort)++_energy[s]);
                }
                _visited[chain].Add(slot); _carrier[chain]=slot; _lastCenter[chain]=pos[slot];
                Note(label+" → "+Roles[slot]);
            }
            if(step==2 && (_energy.Count(v=>v==2)!=4 || _energy.Count(v=>v==1)!=4))
                Error("终局潜能量应为四人2层、四人1层，请检查两条传递链和溅射。");
        }
        private void ReturnParty()
        {
            ClearMarks();
            if(_form==null || !_form.IsActive) throw new InvalidOperationException("三运开场 F 未就绪，请重开练习。");
            Delete(_male); _male=null;
            Place(_form,Center,(float)Math.PI);
            _form.ActorControl(ActorControlCategory.SetRenderVisibility,1);
            _form.ActorControl(ActorControlCategory.PlayActionTimeline,0x1E43);
            _form.ActorControl(ActorControlCategory.SetModelState,11);
            _form.ActorControl(ActorControlCategory.SetModelAttributes,0x32);
            _form.SetTargetable(true);
            EntityManager.SetEnemyListVisibility(_form,true);
            EntityManager.SetPartyEnmity(_form,100,90,30,30,50,50,50,50);
            _form.FollowTopEnmity=EnmityFollowMode.MoveAndFace;
            for(int i=0;i<8;i++) Move(i,Opening(i),72.4,End);
            Note("世界结束，双坦北侧分开，其他人远离死刑目标。");
        }
    }
}
