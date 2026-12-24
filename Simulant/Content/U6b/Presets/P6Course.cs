using System;
using System.Linq;
using System.Numerics;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using static Simulant.Content.U6b.Presets.CosmoArrowPlan;
using static Simulant.Content.U6b.Presets.P6Plan;

namespace Simulant.Content.U6b.Presets
{
    internal partial class U6b6_宇宙天箭Logic
    {
        private Vector2[] _reference;
        private void Note(string text) => _host.LogSim("[P6] "+text);
        private static string XY(Vector2 p) => FormattableString.Invariant($"({p.X:F1},{p.Y:F1})");
        private void Fail(string text)
        {
            _mistakes++;
            _host.LogWarning(FormattableString.Invariant($"[P6 +{Scheduler.ElapsedSeconds-_origin:F2}] {text}"));
        }
        private Vector2[] Snapshot() => Party.Select(a=>a.JudgementPosition).ToArray();
        private void MoveFormation(Func<int,Vector2> spot,double arrive,double hold,string hint)
        {
            for(int i=0;i<8;i++)
                if(i!=SelfSlot && Party[i].IsActive)
                    Party[i].MoveForMechanic(SimPosition.Ellipse(spot(i),.05f),_origin+arrive,_origin+hold,urgent:true);
            if(hint!=null) Note(hint+"，你去 "+XY(spot(SelfSlot)));
        }
        private void FullCourse(SimTimeline t)
        {
            Note("全程："+Roles[SelfSlot]+" 手动走位。平A一仇西北，另一T东北最远，人群南。位置按场地 XY。");
            BeginLimits(t);
            t.At(7.1,()=>_boss.Cast(0x7BA1u,executeOnFinish:false),"宇宙记忆读条");
            t.At(13.1,()=>{
                Raidwide(0x7BA1);
                foreach(var a in Party){ a.RemoveStatus(3444); a.SetStatus(3446,0); }
            },"宇宙记忆／潜能量转换");
            foreach(double first in AutoTimes)
            {
                t.At(first-3.9,()=>{
                    var top=EntityManager.GetPartyEnmityOrder(_boss).FirstOrDefault();
                    int tank=top==Party[1]?1:0;
                    MoveFormation(s=>AutoSpot(s,tank),first-.1,first+4.15,"双平A：一仇与最远各自单吃");
                },"平A分开");
                Auto(t,first); Auto(t,first+3.2);
            }
            AddArrow(t,FirstArrow,ArrowOccurrence.First);
            Unlimited(t,FirstUnlimited,false);
            AddArrow(t,SecondArrow,ArrowOccurrence.Second);
            Unlimited(t,SecondUnlimited,true);
            Meteor(t);
            MagicNumber(t,212,0); MagicNumber(t,228.1,1);
            t.At(237.2,()=>{
                Note("最终狂暴读条，最后一次近战 LB。练习不检查 DPS。");
                _boss.Cast(0x7BA0u,castTime:29.7f,executeOnFinish:false);
            },"代码：＊能＊");
            t.At(267.2,()=>_boss.ExecuteActionEffect(0x7BA0u,_boss,hitTargets:Party,packetTargetCapacity:8),"狂暴");
            EndCourse(t,267.2);
        }
        private void Auto(SimTimeline t,double time)
        {
            int main=-1,far=-1;
            t.At(time,()=>{
                if(!_boss.IsActive || _boss.HasPendingAction) return;
                var alive=EntityManager.GetPartyEnmityOrder(_boss);
                if(alive.Length==0) return;
                main=Party.IndexOf(alive[0]);
                far=Party.IndexOf(alive.OrderByDescending(a=>Vector2.DistanceSquared(Center,a.JudgementPosition)).First());
                _boss.FaceNetwork(Heading(Party[main].Pos-Center));
                _boss.ExecuteActionEffect(0x7C03u,Party[main],hitTargets:new[]{Party[main]},packetTargetCapacity:1);
            },"平A：锁定一仇和最远");
            t.At(time+.9,()=>{
                if(main<0) return;
                var pos=Snapshot();
                foreach(int i in new[]{main,far})
                {
                    var hit=Hits(pos,ActionArea.Circle(5),pos[i]);
                    PlaceHelper(i==main?18:19,Center,Heading(pos[i]-Center)).ExecuteActionEffect(0x7DDFu,Party[i],
                        hitTargets:hit.Select(s=>Party[s]),packetTargetCapacity:8);
                    if(hit.Length!=1 || i>1) Fail("闪光风："+Roles[i]+" 引导，命中 "+string.Join("、",hit.Select(s=>Roles[s]))+"；双T分开，另一T最远。");
                }
                if(main==far) Fail("闪光风：一仇兼最远，重叠两击。");
            },"闪光风双圆");
        }
        private void Raidwide(uint action)
        {
            _boss.ExecuteActionEffect(action,_boss,hitTargets:Party,packetTargetCapacity:8);
            if(!EntityManager.TankLimitBreakActive) Fail("全屏命中时缺少全员坦克 LB3 减伤。");
        }
        private void CircleHit(int helper,uint action,Vector2 center,float radius,string label,float facing=0)
        {
            var hits=Party.Where(a=>Vector2.DistanceSquared(a.JudgementPosition,center)<=radius*radius).ToArray();
            PlaceHelper(helper,center,facing).ExecuteActionEffectAt(action,new Vector3(center,0),facing,hitTargets:hits,packetTargetCapacity:8);
            if(hits.Length!=0) Fail(label+" 命中 "+string.Join("、",hits.Select(a=>Roles[Party.IndexOf(a)])));
        }
        // 两套八人发射器交替：同一批引导圈锁定后不再随玩家移动，下一批读条不能打断上一批。
        private void Puddles(SimTimeline t,double time,int set,bool meteor)
        {
            int offset=(set%2)*8;
            uint id=meteor?0x7BB2u:0x7BAFu;
            float duration=meteor?4:3, radius=meteor?10:6;
            Vector2[] lockOn=null;
            t.At(time-duration,()=>{
                lockOn=Snapshot();
                for(int i=0;i<8;i++) PlaceHelper(offset+i,lockOn[i],0).Cast(id,omenPosition:new Vector3(lockOn[i],0),
                    castTime:duration-.3f,executeOnFinish:false);
            },"锁定八人脚下圈");
            t.At(time,()=>{
                for(int i=0;i<8;i++) CircleHit(offset+i,id,lockOn[i],radius,meteor?"流星脚下圈":"波动炮引导圈"+(set+1));
            },"脚下圈结算");
        }
    }
}
