using System;
using System.Numerics;

namespace Simulant.Content.U6b.Presets
{
    // 场中留 6m 是练习走位余量，不读模型碰撞数据。坐标均相对场中。
    internal static class P3PoisonRoute
    {
        private const float Clearance = 6.35f;
        private static float Closest(Vector2 a, Vector2 b)
        {
            Vector2 d = b-a;
            float t = d.LengthSquared() < 1e-6f ? 0 : Math.Max(0,Math.Min(1,-Vector2.Dot(a,d)/d.LengthSquared()));
            return (a+d*t).Length();
        }

        // 同批 AI 立即出发，按等速路程比较相对线段；对方到位后须再算静止段。
        private static float Separation(Vector2 a, Vector2 b, float travelled, Vector2 start, Vector2 end)
        {
            float left = Vector2.Distance(start,end)-travelled;
            if (left <= 0) return Closest(a-end,b-end);
            float length = Vector2.Distance(a,b);
            Vector2 dir = Vector2.Normalize(end-start), other = start+dir*travelled;
            if (length <= left) return Closest(a-other,b-(other+dir*length));
            Vector2 split = Vector2.Lerp(a,b,left/length);
            return Math.Min(Closest(a-other,split-end),Closest(split-end,b-end));
        }

        internal static Vector2[] Plan(int slot, Vector2[] now, Vector2[] goal, bool[] carry, int manual, double seconds)
        {
            Vector2 from=now[slot], to=goal[slot];
            float bestGap=-1, bestLength=float.MaxValue;
            Vector2[] best=null, shortest=null;
            float shortestLength=float.MaxValue;
            const float safe=P3Round.Contact+0.4f;
            void Try(Vector2[] via)
            {
                float length=0, gap=safe;
                Vector2 a=from;
                for(int n=0;n<=via.Length;n++)
                {
                    Vector2 b=n==via.Length ? to : via[n];
                    if(Closest(a,b)<Clearance) return;
                    for(int i=0;i<8;i++)
                    {
                        if(carry[i]) continue;
                        // 自机只参考当前位置，不安排其移动。
                        gap=Math.Min(gap,Separation(a,b,length,now[i],i==manual ? now[i] : goal[i]));
                    }
                    length+=Vector2.Distance(a,b);
                    a=b;
                }
                if (length<shortestLength) { shortest=via; shortestLength=length; }
                if (length/6 + .2*(via.Length+2) > seconds || gap<bestGap || gap==bestGap && length>=bestLength) return;
                // 自己先到时，仍要检查等候期间队友剩余路程是否穿过落点。
                for(int i=0;i<8;i++)
                {
                    if(carry[i] || i==manual) continue;
                    var delta=goal[i]-now[i];
                    if(delta.Length()>length)
                        gap=Math.Min(gap,Closest(to-now[i]-Vector2.Normalize(delta)*length,to-goal[i]));
                }
                if (gap<bestGap || gap==bestGap && length>=bestLength) return;
                best=via; bestGap=gap; bestLength=length;
            }
            Try(Array.Empty<Vector2>());
            if(bestGap==safe) return best;
            // 跨场时一条弦可能仍切到中心，补一段同半径短弧。无随机数。
            foreach(float radius in new[]{8f,11f,14f,17f})
            for(int angle=0;angle<360;angle+=15)
            {
                Vector2 p=P3Plan.Polar(radius,angle);
                Try(new[]{p});
                foreach(int turn in new[]{-60,60}) Try(new[]{p,P3Plan.Polar(radius,angle+turn)});
            }
            if (bestGap < safe)
            {
                // 近距离对穿或原地等候会过早贴人，先侧移，再并回目标点。
                foreach(float radius in new[]{4f,7f,10f})
                for(int angle=0;angle<360;angle+=15)
                {
                    var p=from+P3Plan.Polar(radius,angle);
                    if(p.Length()>19) continue;
                    Try(new[]{p});
                    for(int exit=0;exit<360;exit+=30) Try(new[]{p,P3Plan.Polar(10,exit)});
                }
            }
            // 异常迟发也不允许抄近路穿场中；由框架按必经路点尝试加速。
            return best ?? shortest ?? Array.Empty<Vector2>();
        }
    }
}
