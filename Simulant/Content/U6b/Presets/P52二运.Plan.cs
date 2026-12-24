using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U6b.Presets
{
    // Relative to the start of 8014, not to party creation or actor readiness.
    internal static class SigmaClock
    {
        internal const double Offset = 30.600, End = 89.403;
        internal const double WaveCast = 18.344, Arms = 27.172, WaveHit = 27.352;
        internal const double TowerPrep = 28.151, TowerShow = 29.776, Push = 35.912, SecondMark = 36.103, Towers = 39.884, RingCast = 51.212;
        internal const double InsectForm = 23.025, InsectIdle = 25.023, FemaleForm = 31.847, FemaleIdle = 33.325, BossCenter = 34.996;
        internal const double BladeCast = 55.848, BladeHit = 57.320, LastArms = 64.223;
        internal const double SolarCast = End + OmegaOpening.SolarStart;
        internal static readonly double[] Pulses = {54.822,55.402,55.981,56.561,57.140,57.721,58.301,
            58.879,59.457,60.037,60.615,61.195,61.771};
        internal static readonly double[] Worlds = {64.134,65.156,66.177};
        internal static double At(double relative) => Offset + relative;
    }

    // All public-to-module indices are zero based. Front and Back map marker -> party slot.
    internal sealed class SigmaPlan
    {
        internal static readonly Vector2 Center = new Vector2(100,100);
        internal static readonly string[] First = {"攻击1","攻击2","攻击3","攻击4","锁链1","锁链2","锁链3","圆圈"};
        internal static readonly string[] Second = {"锁链1·远","锁链2·近","禁止1","禁止2","攻击1","攻击2","攻击3","攻击4"};
        internal static readonly string[] Compass = {"北","东北","东","东南","南","西南","西","西北"};
        internal readonly int[] Front, Back, Initial, Symbols;
        internal readonly bool Far, Sides;
        // One draw determines the visible stance, cast, AI route and position check.
        internal uint FemaleAction => Sides ? 0x7B2Au : 0x7B2Du;
        internal readonly int M, TowerNorth, F, Turn; // 45° steps; Turn=+1 is clockwise on screen.
        // 7B2E 的击退效果对应 Knockback 第 72 行：13 米，速度 25 米/秒。
        internal const float TowerRadius = 3, PushDistance = 13, PushDuration = PushDistance / 25f;
        internal const float TowerRange = 17, LaunchRange = TowerRange - PushDistance;
        // 按14场过本日志的实际首标、M方位、踩塔人数及结算坐标归纳；同向与反向不是简单镜像。
        // 塔心角度与击退瞄准角分开，同塔两人不能生成两座塔。
        // 按14场过本的首标、M 方位和塔受击坐标，统一旋转到少塔侧。
        private static readonly double[] FarAligned = {0,-90,-135,-135,0,90,135,135};
        private static readonly double[] MidAligned = {22.5,-112.5,-157.5,-112.5,-22.5,112.5,157.5,112.5};
        private static readonly double[] FarOpposite = {135,135,90,0,-135,-135,-90,0};
        private static readonly double[] MidOpposite = {112.5,157.5,112.5,-22.5,-112.5,-157.5,-112.5,22.5};
        internal const float TowerDotOffset = 0.8f;
        private static int[] Shuffle(Random rng, int count)
        {
            var result = Enumerable.Range(0,count).ToArray();
            for (int i=count-1; i>0; --i)
            {
                int j=rng.Next(i+1), pick=result[j]; result[j]=result[i]; result[i]=pick;
            }
            return result;
        }
        private static int Draw(Random rng,int choice,int count)
        {
            if (choice < -1 || choice >= count) throw new ArgumentOutOfRangeException(nameof(choice));
            return choice < 0 ? rng.Next(count) : choice;
        }
        internal SigmaPlan(Random rng, int self, int focus=-1, int line=-1, int blade=-1, int spin=-1,
            int male=-1, int tower=-1, int female=-1, int[] inherited=null)
        {
            if (self<0 || self>=8 || focus< -1 || focus>=8) throw new ArgumentOutOfRangeException();
            Far=Draw(rng,line,2)==1; Sides=Draw(rng,blade,2)==1; Turn=Draw(rng,spin,2)==0 ? 1 : -1;
            // 14 场过本的少塔侧都在 M 的同侧或对侧。保留两个旧选项的绝对方向和随机抽取次数。
            if(male< -1 || male>=8 || tower< -1 || tower>=8) throw new ArgumentOutOfRangeException();
            if(male<0 && tower>=0)
            {
                TowerNorth=tower;
                M=(tower+4*rng.Next(2))%8;
            }
            else
            {
                M=Draw(rng,male,8);
                TowerNorth=tower<0 ? (M+4*rng.Next(2))%8 : tower%4==M%4 ? tower : M;
            }
            F=Draw(rng,female,8);
            Front=Shuffle(rng,8); Symbols=Shuffle(rng,4);
            if (focus>=0)
            {
                int old=Array.IndexOf(Front,self);
                Front[old]=Front[focus]; Front[focus]=self;
            }
            // In standalone practice synthesize the six Delta hits, never eight fresh zeroes.
            Initial=inherited==null ? new int[8] : (int[])inherited.Clone();
            if (inherited==null) foreach (int i in Shuffle(rng,8).Take(6)) Initial[i]=1;
            if (Initial.Length!=8 || Initial.Any(x=>x<0 || x>ushort.MaxValue-6))
                throw new ArgumentException("二运起始潜能量需要八个有效职能层数。",nameof(inherited));
            var worlds=Shuffle(rng,8).Take(2).ToArray();
            var rest=Enumerable.Range(0,8).Except(worlds).OrderBy(i=>i).ToList();
            // An imperfect Delta can leave fewer than two eligible baiters. Keep all eight
            // jobs in the plan and do not invent stacks; preserve slot priority among ties.
            var baits=rest.OrderByDescending(i=>Initial[i]).Take(2).ToArray();
            Back=worlds.Concat(baits).Concat(rest.Where(i=>!baits.Contains(i))).ToArray();
        }
        internal int FrontOf(int slot) => Array.IndexOf(Front,slot);
        internal int BackOf(int slot) => Array.IndexOf(Back,slot);
        internal static int Pair(int seat) => 7-seat;
        internal static bool Cannon(int seat) => seat!=0 && seat!=4;
        internal int Symbol(int seat) => Symbols[Math.Min(seat,Pair(seat))];
        internal static Vector2 Unit(double degrees)
        {
            double a=degrees*Math.PI/180;
            return new Vector2((float)Math.Sin(a),-(float)Math.Cos(a));
        }
        internal static float Aim(Vector2 a,Vector2 b) => (float)Math.Atan2(b.X-a.X,b.Y-a.Y);
        internal static Vector2 Point(int north, double angle, float radius) => Center+Unit(north*45+angle)*radius;
        internal Vector2 Spread(int seat)
        {
            int n=seat%4;
            float radius=Far ? (n==1 ? 17.4f : 19.1f) : (n==0 ? 12f : 10.6f);
            return Point(M,(seat<4 ? -1 : 1)*(22.5+45*n),radius);
        }
        internal bool LineOK(float distance) => Far ? distance>=34 : distance>=20 && distance<=26;
        internal Vector2 Arm(int arm,bool last) => Point(last ? F : M,arm==0 ? 135 : -135,last ? 20 : 10);
        internal int Bait(int arm,bool last) => last ? Back[2+arm] : Front[arm*4];
        // 直接照过本日志选择首标去向。M 与少塔侧相隔0/180度，对应两张不同的实战分配表。
        internal double[] TowerAngles => Far
            ? (M==TowerNorth ? FarAligned : FarOpposite)
            : (M==TowerNorth ? MidAligned : MidOpposite);
        internal double Angle(int seat) => TowerAngles[seat];
        internal string TowerCall(int seat)
        {
            double angle=Angle(seat),distance=Math.Abs(angle);
            var rings=TowerAngles.Select(Math.Abs).Distinct().OrderBy(x=>x).ToArray();
            int number=Array.FindIndex(rings,x=>Math.Abs(x-distance)<0.01)+1;
            int capacity=Groups.Single(g=>g.Key==angle).Count();
            string direction=distance<0.01 ? "正前" : (angle<0 ? "左" : "右")+"第"+number+"塔";
            return direction+(capacity==2?"（双人）":"（单人）");
        }
        internal Vector2 Tower(int seat) => Point(TowerNorth,Angle(seat),TowerRange);
        internal uint TowerSharedGroupState(double localAngle)
        {
            // 261 的 D/E 组号相对少塔侧转动；五塔以 0°、六塔以 +22.5° 作组 0。
            int group=(int)Math.Round((localAngle-(Far ? 0 : 22.5))/45);
            group=((group%8)+8)%8;
            return (uint)((0x48+group)<<16)|3u;
        }
        // 双人塔按首标排序后对应两个人数白点，方向与首标分塔表保持一致。
        private double AimAngle(int seat)
        {
            var group=Groups.Single(g=>g.Key==Angle(seat)).OrderBy(i=>i).ToArray();
            if(group.Length!=2) return Angle(seat);
            int side=Array.IndexOf(group,seat)==0 ? -1 : 1;
            return Angle(seat)+side*Math.Atan2(TowerDotOffset,TowerRange)*180/Math.PI;
        }
        internal Vector2 Launch(int seat) => Point(TowerNorth,AimAngle(seat),LaunchRange);
        internal Vector2 Land(int seat) => Point(TowerNorth,AimAngle(seat),Far ? 19 : TowerRange);
        internal IEnumerable<IGrouping<double,int>> Groups => Enumerable.Range(0,8).GroupBy(Angle);
        internal static bool NorthGroup(int mark) => mark>=2 && mark<=4;
        internal Vector2 Start(int mark) => Point(F,(NorthGroup(mark)?0:180)-Turn*24,18.6f);
        internal Vector2 Inside(int mark) => Point(F,NorthGroup(mark)?0:180,18.6f);
        internal bool DelayedBait(int mark) => mark==(Turn>0 ? 2 : 3);
        internal static bool Runner(int mark) => mark==0 || mark==4 || mark==5;
        internal Vector2 Run(int mark,int step) => Point(F,(mark==4 ? 0 : 180)+Turn*(step==0 ? 18 : 56),12);
        internal Vector2 WaitBait() => Point(F,-Turn*12,18);
        internal Vector2 Final(int mark)
        {
            var right=Unit(F*45+90); var down=Unit(F*45+180);
            switch (mark)
            {
                case 0: return Center-right*Turn*10;
                case 1: return Center-right*7+down*17.7f;
                case 2: return Point(F,-45,19);
                case 3: return Point(F,45,19);
                case 4: return Center+right*Turn*19;
                case 5: return Center-right*Turn*19;
                case 6: return Center+right*1.8f+down*12;
                case 7: return Center+right*6.5f+down*17.7f;
                default: throw new ArgumentOutOfRangeException(nameof(mark));
            }
        }
        internal Vector2 Beam(int i) => Unit(F*45+Turn*i*10);
        internal bool InBeam(Vector2 pos,int i) => Math.Abs(Vector2.Dot(pos-Center,Unit(F*45+Turn*i*10+90)))<=3;
        internal bool InBlade(Vector2 pos)
        {
            float lateral=Math.Abs(Vector2.Dot(pos-Center,Unit(F*45+90)));
            return Sides ? lateral>3.5f : lateral<5 || Math.Abs(Vector2.Dot(pos-Center,Unit(F*45))-10)<5;
        }
        internal static bool InShot(Vector2 origin,Vector2 target,Vector2 pos,bool fan)
        {
            var axis=target-origin; var offset=pos-origin;
            if (axis.LengthSquared()<0.001f) return true;
            axis=Vector2.Normalize(axis);
            float along=Vector2.Dot(axis,offset);
            return along>=0 && Math.Abs(axis.X*offset.Y-axis.Y*offset.X)<=(fan ? along*0.414214f : 2.5f);
        }
        internal static int Select(Vector2[] pos,Vector2 from,bool far,ISet<int> used=null)
        {
            var candidates=Enumerable.Range(0,8).Where(i=>used==null || !used.Contains(i));
            return candidates.OrderBy(i=>(far ? -1 : 1)*Vector2.DistanceSquared(from,pos[i])).First();
        }
    }
}
