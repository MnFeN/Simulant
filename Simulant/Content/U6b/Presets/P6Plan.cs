using System;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Presets.CosmoArrowPlan;

namespace Simulant.Content.U6b.Presets
{
    // 北为 0，顺时针为正。绝对时刻从阿尔法欧米茄可选中起算。
    internal static class P6Plan
    {
        internal const double FirstArrow=21.5, SecondArrow=98, FirstUnlimited=55.7, SecondUnlimited=132;
        internal static readonly double[] AutoTimes={17.2,51.4,93.7,127.6,164.5};
        internal static readonly double[] Drops={13,14.8,16.7,18.6,20.5,22.5};
        internal static readonly int[] All=Enumerable.Range(0,8).ToArray();
        internal static int[] Shuffle(Random random)
        {
            var slots=(int[])All.Clone();
            for(int i=7;i>0;i--){int j=random.Next(i+1);int x=slots[i];slots[i]=slots[j];slots[j]=x;}
            return slots;
        }
        internal static Vector2 Point(double angle,float radius)
        {
            double rad=angle*Math.PI/180;
            return Center+new Vector2((float)Math.Sin(rad),-(float)Math.Cos(rad))*radius;
        }
        internal static Vector2 AutoSpot(int i,int top) => i==top ? Point(315,8) :
            i<2 ? Point(45,14) : Point(180+(i-4.5)*6,4);
        internal static Vector2 CenterPoint(int i) => Point(i*45,2);
        internal static Vector2 Clock(int i) => Point(new[]{315,90,270,180,225,135,0,45}[i],13);
        internal static Vector2 Spread(int i) => Point(new[]{0,90,270,180,225,135,315,45}[i],8);
        internal static Vector2[] Flares(int[] order)
        {
            var f=order.Take(3).ToList();
            bool north=f.Remove(6); // D3 从北向南打 LB，不要求读条中移动
            var spots=All.Select(i=>Point(north?180:0,!north&&i==6?13:16)).ToArray();
            spots[f[0]]=Point(270,17);spots[f[1]]=Point(90,17);
            spots[north?6:f[2]]=Point(north?0:180,north?13:16);
            return spots;
        }
        internal sealed class Trail
        {
            internal readonly int First, Spin;
            internal Trail(int first,int spin) { First=first;Spin=spin; }
            internal Vector2 Fire(int line,int step) => Point(First+Spin*45*line,24-8*step);
            internal double FireTime(int line,int step) => 12+line*1.15+1.1*step;
            private static readonly double[] Angles={0,-67.5,-64,-29,6,41,80};
            private static readonly float[] Radii={0,8,14,14,14,14,11};
            internal double Angle(int drop) => First+Spin*Angles[drop];
            internal Vector2 Bait(int drop) => Point(Angle(drop),Radii[drop]);
            internal Vector2 Dive(int slot) => slot<2 ? Point(Angle(6)+(slot==0?55:-55),7) : Bait(6);
        }
    }
}
