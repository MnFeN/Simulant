using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using T = Simulant.Content.U6b.Presets.OmegaClock;

namespace Simulant.Content.U6b.Presets
{
    internal partial class U6b53_三运Logic
    {
        private static readonly MarkerType[] Markers={MarkerType.Bind1,MarkerType.Bind2,MarkerType.Stop1,MarkerType.Stop2,
            MarkerType.Attack1,MarkerType.Attack2,MarkerType.Attack3,MarkerType.Attack4};
        private readonly int[] _potential=new int[8];
        private readonly HashSet<int> _received=new HashSet<int>();
        private readonly Vector2[] _last=new Vector2[2];
        private readonly int[] _lineOwner={-1,-1};
        private readonly HashSet<MarkerType> _owned=new HashSet<MarkerType>();
        private OmegaRelay _relay;
        private Vector2[] Snapshot() => Party.Select(a=>a.JudgementPosition).ToArray();
        private static string Names(IEnumerable<int> ids) => string.Join("、",ids.Select(i=>Roles[i]));
        private static ushort Order(int r) => (ushort)(0xBBC+r);
        private static ushort WorldStatus(int chain) => (ushort)(0xD73-chain);
        private void AssignStatuses()
        {
            for(int r=0;r<2;r++){
                var m=_plan.Marks[r];
                for(int c=0;c<2;c++){
                    var a=Party[m[c]];
                    a.SetStatus(WorldStatus(c),T.Duration[r]); a.SetStatus(Order(r),0);
                }
                Note($"{r+1}号（{T.Duration[r]}秒）：远 {Roles[m[0]]}，近 {Roles[m[1]]}。");
            }
        }
        private void MarkRound(int r)
        {
            ClearMarks();
            var m=_plan.Marks[r]; int mine=_plan.Seat(r,Self);
            for(int seat=0;seat<8;seat++){
                int i=m[seat];
                _owned.Add(Markers[seat]); EntityManager.Mark(Markers[seat],Party[i].Id);
                Move(i,_plan.Position(r,seat),r==0?38:54,r==0?42.3:60.5);
            }
            string hint=OmegaPlan.Places[mine];
            if(r==1 && (mine==2||mine==3)) hint+="场边（自动连线）";
            Note($"第{r+1}轮：以"+(r==0?"危险半场":"本体")+OmegaPlan.North[_plan.Quarter[r]]+"为北。你是"+OmegaPlan.Labels[mine]+"，去"+hint+"。");
        }
        private void ClearMarks()
        {
            foreach(var marker in _owned.ToArray()){
                try { EntityManager.Mark(marker,SimCombatLog.NoTarget); _owned.Remove(marker); }
                catch(Exception e){_host.LogWarning("[三运] 回收头标失败："+e.Message);}
            }
        }
        private void ResolveMonitor()
        {
            var pos=Snapshot();
            var inside=Enumerable.Range(0,8).Where(i=>_plan.InMonitor(pos[i])).OrderBy(i=>Vector2.DistanceSquared(pos[i],Center)).ToArray();
            var expected=_plan.Marks[0].Skip(2).Take(2);
            if(inside.Length!=2 || !new HashSet<int>(inside).SetEquals(expected))
                Error("探测半场应只有禁止 "+Names(expected)+"，实际 "+(inside.Length==0?"无人":Names(inside))+"。其余人退至安全侧。");
            for(int k=0;k<Math.Min(2,inside.Length);k++)
                BaitHit(k,inside[k],pos,Center,0x7B6D,7,"探测");
        }
        private void BaitHit(int k,int target,Vector2[] pos,Vector2 from,uint action,float radius,string label)
        {
            var src=_helpers[4+k]; var hit=OmegaPlan.Splash(pos,target,radius);
            src.ActorSetPos(V(from),Aim(from,pos[target]));
            src.ExecuteActionEffect(action,Party[target],hitTargets:hit.Select(i=>Party[i]),packetTargetCapacity:8);
            if(hit.Length!=1) Error(label+"："+Roles[target]+" 波及 "+Names(hit.Where(i=>i!=target))+"，拉开距离。");
        }
        private void StartLines()
        {
            // 练习简化：直接使用第二轮禁止标记，不检查距离或穿线顺序。
            for(int k=0;k<2;k++) SetLine(k,_plan.Marks[1][2+k]);
            Note("冲击波已自动连线：以本体为北，禁止1去左上、禁止2去右上场边。其余人到标记位。");
        }
        private void SetLine(int k,int slot)
        {
            if(_lineOwner[k]==slot)return;
            if(_lineOwner[k]>=0)Party[_lineOwner[k]].CancelTether();
            _lineOwner[k]=slot;
            if(slot>=0)Party[slot].TetherTo(Require(_bug),0x59);
        }
        private void ResolveShock()
        {
            var pos=Snapshot();
            for(int k=0;k<2;k++){
                int target=_lineOwner[k];
                if(Vector2.Distance(pos[target],_plan.Position(1,k+2))>3)
                    Error("冲击波："+Roles[target]+" 场边位置不符，禁止须分开贴边。");
                BaitHit(k,target,pos,_bug.Pos,0x7E75,10,"冲击波");
                SetLine(k,-1);
            }
        }
        private void ResolveWorld(int r,int step)
        {
            var pos=Snapshot(); var m=_plan.Marks[r];
            if(step==0){
                _relay=new OmegaRelay(m); _received.Clear();
                int mine=_plan.Seat(r,Self);
                if(Vector2.Distance(pos[Self],_plan.Position(r,mine))>3)
                    Error($"第{r+1}轮 {OmegaPlan.Labels[mine]} 偏离练习点，请去{OmegaPlan.Places[mine]}。");
            }
            for(int c=0;c<2;c++){
                int target=_relay.Next(c,pos), expected=m[OmegaPlan.Path[c,step]];
                string label=$"第{r+1}轮"+(c==0?"远":"近")+$"世界第{step+1}跳";
                if(step==0){ Party[target].RemoveStatus(Order(r)); Party[target].RemoveStatus(WorldStatus(c)); }
                if(target!=expected) Error(label+" 应传 "+Roles[expected]+"，实际 "+Roles[target]+"。检查"+(c==0?"最远":"最近")+"距离。");
                var hit=OmegaPlan.Splash(pos,target,step==0?8:4);
                var src=_helpers[2*(step%2)+c]; var from=step==0?pos[target]:_last[c];
                src.ActorSetPos(V(from),Aim(from,pos[target])); _last[c]=pos[target];
                uint action=c==0?(step==0?0x8110u:0x8111u):(step==0?0x7B89u:0x7B8Au);
                src.ExecuteActionEffect(action,Party[target],hitTargets:hit.Select(i=>Party[i]),packetTargetCapacity:8);
                if(hit.Length!=1) Error(label+" 范围重叠："+Names(hit)+"。");
                foreach(int i in hit){
                    if(!_received.Add(i)) Error(label+"："+Roles[i]+" 本轮重复吃世界。");
                    if(++_potential[i]>3) Error(Roles[i]+" 潜能超过三层。");
                    Party[i].SetStatus(0xD74,0,(ushort)Math.Min(3,_potential[i]));
                }
                Note(label+" → "+Roles[target]);
            }
            if(step!=2)return;
            var wrong=Enumerable.Range(0,8).Where(i=>_potential[i]!=(r==1 || _plan.Seat(1,i)==2 || _plan.Seat(1,i)==3?3:2)).ToArray();
            if(wrong.Length!=0) Error("潜能异常："+Names(wrong)+(r==0?"；第二轮仍按原计划练习，不补层。":"；目标全员三层。"));
            Note("当前潜能（MT 至 D4）："+string.Join(" / ",_potential));
        }
        protected override void OnStop()
        {
            _stopped=true;
            if(_boss?.IsActive==true) _boss.FollowTopEnmity=EnmityFollowMode.Disabled;
            for(int k=0;k<2;k++){
                if(_lineOwner[k]<0 || Party.Count!=8)continue;
                try{SetLine(k,-1);}catch(Exception e){_host.LogWarning("[三运] 回收连线失败："+e.Message);}
            }
            ClearMarks();
            if(_continuing)
                foreach(var actor in _copies.Concat(_helpers).Concat(new[]{_boss,_omega,_bug}))
                    if(actor!=null && actor.IsActive)
                        try{EntityManager.Delete(actor);}catch(Exception e){_host.LogWarning("[三运] 回收续接实体失败："+e.Message);}
            // 会话统一回收小队和本局状态。
        }
    }
}
