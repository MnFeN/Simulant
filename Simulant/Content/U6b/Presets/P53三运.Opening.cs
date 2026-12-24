using Simulant.Game;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U6b.Presets
{
    // 只用于二运收尾 / 三运单练开头，以 8015 起读为零。三运返场是另一组死刑。
    internal static class OmegaOpening
    {
        // 主实体保持 15720，二运变身 492 后以 F 形态进入三运，不是 15722 分身。
        internal const ushort FemaleModel=3803;
        internal const uint FemaleName=12258;
        internal const double HandoffLead=.5;
        internal const double SolarStart=-16.631;

        internal static void Schedule(Action<double,Action,string> at,Func<SimActor> getBoss,List<SimActor> party,
            int self,string[] roles,Func<SimActor,SimActor> top,Func<SimActor,bool> useInvulnerability,
            Action<string> note,Action<string> error)
        {
            SimActor boss=null, marked=null;
            at(SolarStart,()=>
            {
                // 二运排时间轴时还未生成 F。到开读才锁定，双击、易伤及普攻沿用同一实体。
                boss=getBoss();
                if(boss==null || !boss.IsActive) throw new InvalidOperationException("三运太阳射线：F 未就绪。");
                boss.FollowTopEnmity=EnmityFollowMode.Disabled;
                marked=top(boss);
                if(marked==null) { error("太阳射线：没有有效仇恨目标。"); return; }
                marked.ActorControl(ActorControlCategory.TargetIcon,0x157,marked.Id);
                var dir=marked.Pos-boss.Pos;
                boss.FaceNetwork((float)Math.Atan2(dir.X,dir.Y));
                boss.Cast(0x81ADu,target:marked,castTime:4.7f,executeOnFinish:false);
                note("太阳射线："+roles[party.IndexOf(marked)]+" 按样本开无敌接两击，其他人远离 5 米。");
            },"太阳射线");
            // 样本为同人无敌双吃；只给 AI 演出本职业无敌，不替自机操作。
            at(-13.828,()=>
            {
                if(marked!=null && marked.IsActive && marked!=party[self]) useInvulnerability(marked);
            },"模拟坦克开无敌");
            void Hit(uint action)
            {
                if(marked==null || !marked.IsActive) return;
                var center=marked.JudgementPosition;
                var hits=party.Where(a=>a.IsActive && Vector2.DistanceSquared(a.JudgementPosition,center)<=25).ToArray();
                boss.ExecuteActionEffect(action,marked,hitTargets:hits,packetTargetCapacity:hits.Length==1?1:8);
                if(action==0x81AD)
                    foreach(var a in hits) a.SetStatus(0xB7D,4,source:boss);
                if(hits.Length>1) error("太阳射线 "+roles[party.IndexOf(marked)]+" 波及 "+
                    string.Join("、",hits.Where(a=>a!=marked).Select(a=>roles[party.IndexOf(a)])));
            }
            at(-11.636,()=>Hit(0x81AD),"首组第一击");
            at(-8.470,()=>{
                Hit(0x7B02);
                boss.FollowTopEnmity=EnmityFollowMode.MoveAndFace;
            },"首组第二击");
            foreach(double time in new[]{-5.435,-2.405}) at(time,()=>
            {
                var target=top(boss);
                if(target!=null) boss.ExecuteActionEffect(0x7C02,target);
            },"F 普攻");
            at(-1.206,()=>{
                boss.FollowTopEnmity=EnmityFollowMode.Disabled;
                boss.ExecuteActionEffect(0x7B43,boss,packetTargetCapacity:8);
                var center=new Vector2(100,100);
                if(Vector2.DistanceSquared(boss.Pos,center)>.01f) boss.ActorSetPos(new Vector3(center,0),(float)Math.PI);
            },"三运前收尾");
        }
    }
}
