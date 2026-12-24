using System;
using System.Linq;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using static Simulant.Content.U6b.Presets.CosmoArrowPlan;
using static Simulant.Content.U6b.Presets.P6Plan;

namespace Simulant.Content.U6b.Presets
{
    internal partial class U6b6_宇宙天箭Logic
    {
        private readonly bool[] _refunded=new bool[8], _magic=new bool[8];
        private bool _memoryDone, _limitHook;
        private const ushort MagicStatus=3532;
        private void BeginLimits(SimTimeline t)
        {
            t.At(0,()=>{
                foreach(var a in Party) a.SetStatus(3444,0,3);
                EntityManager.ShowLimitBreakGauge(Party[SelfSlot],3,30000);
                EntityManager.LimitBreakResolved+=LimitResolved;
                _limitHook=true;
            },"P6 开场三层潜能与满 LB");
            t.At(7.1,()=>Note("宇宙记忆：MT 使用坦克 LB3。此模式只记录 LB 与机制失误，不模拟真实团减和 DPS。"),"开场坦克 LB 提示");
            t.At(10.1,()=>TryBotLimit(0),"开场坦克 LB");
            t.At(13.2,()=>{ _memoryDone=true; EntityManager.GainLimitBreak(30000); },"宇宙记忆后练习量表");
            LimitWindow(t,159,4, "第一次近战 LB3", refuel:true);
            LimitWindow(t,169,5, "第二次近战 LB3", refuel:true);
            LimitWindow(t,244,4, "狂暴前最后一次近战 LB3", refuel:true);
        }
        private void LimitWindow(SimTimeline t,double cast,int slot,string text,bool refuel=false)
        {
            t.At(cast-1.1,()=>{if(refuel) EntityManager.GainLimitBreak(30000); Note(Roles[slot]+"："+text);},"极限技提示");
            t.At(cast,()=>TryBotLimit(slot),"AI 极限技");
        }
        private void TryBotLimit(int slot)
        {
            if(slot==SelfSlot) return;
            if(!EntityManager.UsePartyLimitBreak(Party[slot],3,_boss)) Fail(Roles[slot]+" 无法施放 LB3，确认量表及角色状态。");
        }
        private void LimitResolved(SimActor source,int level,uint[] targets)
        {
            if(level!=3) return;
            int slot=Party.IndexOf(source);
            if(slot<0) return;
            if(_memoryDone && !_refunded[slot])
            {
                _refunded[slot]=true;
                source.RemoveStatus(3446);source.SetStatus(3448,0);
                EntityManager.GainLimitBreak(30000);
            }
            if(slot==2 || slot==3)
                foreach(int i in All.Where(i=>_magic[i] && targets.Contains(Party[i].Id)))
                { _magic[i]=false;Party[i].RemoveStatus(MagicStatus); }
            RecordMeteorLimit(slot,targets);
        }
        private void MagicNumber(SimTimeline t,double hit,int round)
        {
            t.At(hit-5,()=>{
                EntityManager.GainLimitBreak(30000);
                MoveFormation(i=>P6Plan.CenterPoint(i),hit-1,hit+8,"魔数集合，"+Roles[round]+" 坦 LB3，"+Roles[2+round]+" 等状态后治疗 LB3");
                _boss.FaceNetwork((float)Math.PI);
                _boss.Cast(0x7BB6u,executeOnFinish:false);
            },"魔数读条");
            t.At(hit-3,()=>TryBotLimit(round),"魔数坦克 LB3");
            t.At(hit,()=>Raidwide(0x7BB6),"魔数全队伤害");
            t.At(hit+1.2,()=>{
                foreach(int i in All){_magic[i]=true; Party[i].SetStatus(MagicStatus,6);}
                // 独立练习兜底：前一窗口漏按也保留接下来的治疗练习。
                EntityManager.GainLimitBreak(30000);
                Note("魔数已挂上，6 秒内用治疗 LB3 解除。");
            },"施加魔数");
            t.At(hit+1.7,()=>TryBotLimit(2+round),"魔数治疗 LB3");
            t.At(hit+7.2,()=>{
                var missed=All.Where(i=>_magic[i]).ToArray();
                if(missed.Length>0) Fail("魔数未解除："+string.Join("、",missed.Select(i=>Roles[i])));
                foreach(int i in missed){_magic[i]=false; Party[i].RemoveStatus(MagicStatus);}
            },"魔数到期检查");
        }
        protected override void OnStop()
        {
            if(_limitHook){ EntityManager.LimitBreakResolved-=LimitResolved; _limitHook=false; }
            CloseMeteor();
        }
    }
}
