using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U6b.Presets
{
    // 全部相对 8015 StartsUsing。只有挂到独立练习时才加前导。
    internal static class OmegaClock
    {
        internal const double Lead = 25.4, Debuffs = 8.065, Monitor = 30.516, MonitorHit = 40.597;
        internal const double Lines = 44.258, Shock = 44.346, ShockHit = 56.485, End = 95.192;
        internal static readonly double[] Appear = { 10.158, 14.171 };
        internal static readonly double[] Copies = { 21.827, 25.836 };
        internal static readonly double[] CopyHit = { 23.296, 27.308 };
        internal static readonly double[] Spread = { 22.405, 26.460 };
        internal static readonly double[] SpreadHit = { 23.383, 27.441 };
        internal static readonly double[,] World = { { 40.108, 41.132, 42.114 }, { 58.136, 59.162, 60.141 } };
        internal static readonly float[] Duration = { 32, 50 };
        internal static double At(double offset) => Lead + offset;
    }

    // 索引即标记，非职能；所有 slot 在此层均为 0..7，按 MT 到 D4 排优先级。
    internal sealed class OmegaPlan
    {
        internal static readonly Vector2 Center = new Vector2(100,100);
        internal static readonly string[] Labels = { "锁链1远", "锁链2近", "禁止1", "禁止2", "攻击1", "攻击2", "攻击3", "攻击4" };
        internal static readonly string[] Places = { "左正点向内一环", "下标左下场边", "左上斜点", "右上斜点", "正左场边", "正右场边", "下标右上角", "下标右下场边" };
        internal static readonly string[] North = { "A北", "B东", "C南", "D西" };
        internal readonly OmegaPair[] Pairs;
        internal uint SpreadAction => Pairs[0].FanEW ? 0x7B9Cu : 0x7B9Bu;
        internal uint TurnAction => Pairs[0].FanEW ? 0x7B77u : 0x7B78u;
        private static readonly Vector2[] Local = {
            new Vector2(-9.2f,1.6f), new Vector2(-6.2f,17.7f), new Vector2(-9.6f,-10), new Vector2(9.6f,-10),
            new Vector2(-18.9f,1.6f), new Vector2(18.9f,1.6f), new Vector2(1.6f,11.6f), new Vector2(6.2f,17.7f) };
        internal readonly int[] Initial;
        internal readonly int[][] Marks = new int[2][];
        internal readonly int[] Quarter;
        internal readonly int Sample;
        internal static readonly int[,] Path = { { 0,5,4 }, { 1,6,7 } }; // 远、近

        // 仅抽样两种有材料支持的点名层数组合，不主张概率或穷举。
        internal static OmegaPlan Draw(Random rng, int self, int focus, int sample, int tv, int bug)
        {
            if (self < 0 || self >= 8 || focus < -1 || focus > 3 || sample < -1 || sample > 1 ||
                (tv != -1 && tv != 1 && tv != 3) || bug < -1 || bug > 3) throw new ArgumentOutOfRangeException();
            int kind = sample < 0 ? rng.Next(2) : sample;
            var order = Enumerable.Range(0,8).ToArray();
            for (int i=7;i>0;i--) Swap(order,i,rng.Next(i+1));
            if (focus >= 0) Swap(order,focus,Array.IndexOf(order,self));
            var layers = kind == 0 ? new[]{1,2,2,2,2,1,1,1} : new[]{2,1,1,2,2,2,1,1};
            var initial = new int[8];
            for (int i=0;i<8;i++) initial[order[i]] = layers[i];
            return new OmegaPlan(initial,order.Take(4).ToArray(),tv < 0 ? 1+2*rng.Next(2) : tv,bug < 0 ? rng.Next(4) : bug,kind,OmegaPair.Draw(rng));
        }
        private static void Swap(int[] a,int i,int j) { int v=a[i]; a[i]=a[j]; a[j]=v; }

        // Compose the known carrier templates with the actual stack holders from Sigma.
        // If Sigma spilled stacks, use the four highest slots only for planning; never write that projection to the party.
        internal static OmegaPlan DrawContinuation(Random rng,int[] actual,out bool valid)
        {
            valid=actual.Count(v=>v==1)==4 && actual.Count(v=>v==2)==4;
            int kind=rng.Next(2);
            var order=Enumerable.Range(0,8).ToArray();
            for(int i=7;i>0;i--) Swap(order,i,rng.Next(i+1));
            order=order.OrderByDescending(i=>actual[i]).ToArray();
            var high=new Queue<int>(order.Take(4));
            var low=new Queue<int>(order.Skip(4));
            var template=kind==0?new[]{1,2,2,2}:new[]{2,1,1,2};
            var carriers=template.Select(v=>(v==2?high:low).Dequeue()).ToArray();
            var initial=new int[8];
            for(int i=0;i<8;i++) initial[order[i]]=i<4?2:1;
            return new OmegaPlan(initial,carriers,1+2*rng.Next(2),rng.Next(4),kind,OmegaPair.Draw(rng));
        }

        internal OmegaPlan(int[] initial, int[] carriers, int tv, int bug, int sample, OmegaPair[] pairs)
        {
            if (initial.Length!=8 || initial.Count(v=>v==1)!=4 || initial.Count(v=>v==2)!=4 ||
                carriers.Length!=4 || carriers.Distinct().Count()!=4 || carriers.Any(i=>i<0||i>=8) ||
                (tv!=1 && tv!=3) || bug<0 || bug>3) throw new ArgumentException("三运前置层数、目标或方位无效");
            Initial=(int[])initial.Clone(); Quarter=new[]{tv,bug}; Sample=sample; Pairs=pairs;
            var projected=(int[])initial.Clone();
            for(int round=0;round<2;round++)
            {
                var pair=carriers.Skip(2*round).Take(2).ToArray();
                var free=Enumerable.Range(0,8).Except(pair).OrderBy(i=>i).ToArray();
                // 二号已经两层的必须跳过第一轮，否则第二轮必溢出。其余名额按职能补。
                var stops=free.Where(i=>projected[i]==round+2)
                    .OrderByDescending(i=>round==0 && carriers.Contains(i)).ThenBy(i=>i).Take(2).OrderBy(i=>i).ToArray();
                if(stops.Length!=2) throw new ArgumentException("禁止标记不足");
                Marks[round]=pair.Concat(stops).Concat(free.Where(i=>!stops.Contains(i))).ToArray();
                foreach(int i in Marks[round]) if(!stops.Contains(i)) projected[i]++;
            }
            if(projected.Any(v=>v!=3)) throw new ArgumentException("当前分工不能让全员达到三层");
        }
        internal int Seat(int round,int slot) => Array.IndexOf(Marks[round],slot);
        internal Vector2 Position(int round,int seat)
        {
            if(round==1 && (seat==2||seat==3)) return Point(1,seat==2?-11:11,-15.5f);
            return Point(round,Local[seat].X,Local[seat].Y);
        }
        internal Vector2 Point(int round,float x,float y)
        {
            for(int i=0;i<Quarter[round];i++){float old=x; x=-y; y=old;}
            return Center+new Vector2(x,y);
        }
        internal bool InMonitor(Vector2 pos) => Vector2.Dot(pos-Center,Point(0,0,-1)-Center)>0;
        internal static int[] Splash(Vector2[] pos,int slot,float radius) => Enumerable.Range(0,8)
            .Where(i=>Vector2.DistanceSquared(pos[i],pos[slot])<=radius*radius).ToArray();
    }

    internal sealed class OmegaRelay
    {
        private readonly HashSet<int>[] _visited = { new HashSet<int>(),new HashSet<int>() };
        private readonly int[] _current;
        internal OmegaRelay(int[] marks) { _current=new[]{marks[0],marks[1]}; }
        // 实测站位支持与一运相同的远/近传递，独立排除各链已命中者；不强行修正错误走位。
        internal int Next(int chain,Vector2[] pos)
        {
            int here=_current[chain]; var visited=_visited[chain];
            if(visited.Count>0)
            {
                var pool=Enumerable.Range(0,8).Where(i=>!visited.Contains(i));
                here=pool.OrderBy(i=>(chain==0?-1:1)*Vector2.DistanceSquared(pos[i],pos[_current[chain]])).First();
            }
            visited.Add(here); return _current[chain]=here;
        }
    }
}
