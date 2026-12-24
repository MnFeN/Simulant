using System;
using System.Linq;
using System.Numerics;
using Simulant.Simulation.Timeline;
using static Simulant.Content.U6b.Presets.CosmoArrowPlan;
using static Simulant.Content.U6b.Presets.P6Plan;

namespace Simulant.Content.U6b.Presets
{
    internal partial class U6b6_宇宙天箭Logic
    {
        private void Unlimited(SimTimeline parent,double start,bool dive)
        {
            var path=new Trail(Random.Next(8)*45,Random.Next(2)==0?-1:1);
            var t=new SimTimeline();
            t.At(0,()=>{
                _marked.Clear();
                _boss.FaceNetwork((float)Math.PI);
                _boss.Cast(0x7BACu);
                MoveFormation(i=>Center,start+8,start+10,"限制解除：场中重叠引导，认首条和旋向");
            },"限制解除");
            for(int l=0;l<4;l++)
            {
                int line=l;
                var edge=path.Fire(line,0);
                float heading=Heading(Center-edge);
                // 16..19 专用于地火；0..15 分两批处理脚下圈。
                t.At(path.FireTime(line,0)-12,()=>{
                    PlaceHelper(16+line,edge,heading).Cast(0x7BADu,omenPosition:new Vector3(edge,0),omenHeading:heading,
                        castTime:11.7f,executeOnFinish:false);
                    if(line==1) Note("地火"+(path.Spin>0?"顺":"逆")+"时针，逆着首条退一个半场标，第三圈起沿旋向走。");
                },"地火起点");
                for(int j=0;j<7;j++)
                {
                    int step=j;
                    t.At(path.FireTime(line,step),()=>CircleHit(16+line,step==0?0x7BADu:0x7BAEu,
                        path.Fire(line,step),8,"地火"+(line+1)+"／"+(step+1),heading),"滚动地火");
                }
            }
            for(int k=0;k<6;k++)
            {
                int n=k;
                Puddles(t,Drops[k],k,false);
                double next=n<5?Drops[n+1]-3:22;
                t.At(Drops[n]-2.95,()=>MoveFormation(i=>path.Bait(n+1),start+next-.15,start+next,
                    "引导圈"+(n+1)+"已锁定"),"引导下一圈");
            }
            if(dive)
            {
                t.At(17.7,()=>_boss.Cast(ActionId.宇宙龙炎_读条),"二龙炎");
                t.At(22.55,()=>{
                    _reference=All.Select(path.Dive).ToArray(); _arrow=ArrowOccurrence.First;
                    MoveFormation(path.Dive,start+25.3,start+25.85,"双T近点左右分开，六人保持远点");
                },"二龙炎分工");
                t.At(25.7,()=>{ ResolveDive(); _reference=null; },"二龙炎命中");
            }
            else
            {
                var beams=Shuffle(Random);int target=Random.Next(8);
                t.At(22.55,()=>{
                    _reference=All.Select(Spread).ToArray(); _arrow=ArrowOccurrence.Second;
                    _beamOrder=beams; _chargeTarget=target;
                    MoveFormation(Spread,start+25.4,start+27.65,"第一组波动炮：TH正点，DPS斜点");
                },"八方分散");
                t.At(22.6,()=>_boss.Cast(ActionId.波动炮_读条),"一波动炮");
                t.At(25.6,()=>ResolveBeams(0),"波动炮四人1");
                t.At(27.6,()=>ResolveBeams(1),"波动炮四人2");
                t.At(27.7,()=>{
                    _reference=All.Select(i=>FinalArea(ArrowOccurrence.Second,i).Midpoint()).ToArray();
                    MoveFormation(i=>_reference[i],start+33.4,start+34,"人群在C点集合，双T在场中与C点之间挡枪");
                },"挡枪分工");
                t.At(33.9,()=>{ ResolveCharge(); _reference=null; },"一波动炮分摊");
            }
            parent.At(start,t);
        }
    }
}
