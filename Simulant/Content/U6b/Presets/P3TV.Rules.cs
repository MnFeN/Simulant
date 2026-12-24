using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U6b.Presets
{
    // 局部坐标：+X 东，+Y 南。heading 0 南，π/2 东。数组均以职能 0..7 索引。
    internal sealed class P3TV
    {
        internal readonly bool West;
        internal readonly int[] Order;
        internal readonly int[] Status = new int[8];
        internal readonly Vector2[] Spot = new Vector2[8];
        internal readonly float[] Face = new float[8];
        internal uint Cast => West ? 0x7B6Cu : 0x7B6Bu;
        internal const float Splash = 7f;
        const float Quarter = (float)(Math.PI / 2);

        // 固定式双侧图，按场地半径 20m 估算。锁链 2/3 固定西，攻击 2/3 固定东；
        // 只有锁链 1 和攻击 1/4/5 靠首领屏幕的反侧，不做全场镜像。
        internal P3TV(bool west, int[] order, int leftMask)
        {
            West = west;
            Order = (int[])order.Clone();
            int sign = west ? 1 : -1;
            float column = sign * 1.2f;
            var spots = new[] {
                new Vector2(sign * 5.5f, -17.5f), new Vector2(-15.5f, -6.2f), new Vector2(-15.5f, 6.2f),
                new Vector2(column, -9.2f), new Vector2(9.2f, 0), new Vector2(18.4f, 0),
                new Vector2(column, 9.2f), new Vector2(column, 18.3f)
            };
            for (int i = 0; i < 8; i++)
            {
                int slot = Order[i];
                Spot[slot] = spots[i];
                if (i >= 3) continue;
                bool left = (leftMask & (1 << i)) != 0;
                Status[slot] = left ? 0xD7D : 0xD7C;
                Face[slot] = Wrap(Shot(i) - (left ? Quarter : -Quarter));
            }
        }

        // 按锁链序号给出发射方向，个人左右屏只改变所需面向，不改变落点或目标。
        internal float Shot(int index) => index == 0 ? (West ? Quarter : -Quarter) : index == 1 ? 2 * Quarter : 0;
        internal static float Wrap(float rad) => (float)Math.Atan2(Math.Sin(rad), Math.Cos(rad));
        internal static Vector2 Direction(float rad) => new Vector2((float)Math.Sin(rad), (float)Math.Cos(rad));

        internal float Projection(int n, int i, Vector2[] pos, float[] headings)
        {
            if (n < 0) return West ? -pos[i].X : pos[i].X;
            int source = Order[n];
            if (source == i) return -1;
            Vector2 dir = Direction(headings[source] + (Status[source] == 0xD7D ? Quarter : -Quarter));
            return Vector2.Dot(dir,pos[i] - pos[source]);
        }

        // 从实际朝向算侧向半平面，不比较欧拉角的绝对值。多于两人按练习策略拒绝赌目标。
        internal string Judge(Vector2[] pos, float[] headings)
        {
            int[] counts = new int[8];
            for (int i = 0; i < 8; i++)
            {
                if (!(pos[i].Length() < 20)) return "超出场地";
                for (int j = 0; j < i; j++)
                    if (Vector2.Distance(pos[i], pos[j]) <= Splash) return "小电视溅射重叠";
            }
            for (int n = -1; n < 3; n++)
            {
                int hit = 0;
                for (int i = 0; i < 8; i++)
                {
                    float projection = Projection(n,i,pos,headings);
                    if (float.IsNaN(projection)) return "朝向无效";
                    if (Math.Abs(projection) < 0.001f) return "站在探测边界";
                    if (projection > 0) { counts[i]++; hit++; }
                }
                if (hit != 2) return (n < 0 ? "首领" : "小电视" + (n + 1)) + " 扫到 " + hit + " 人，应为 2；检查站位与朝向";
            }
            return counts.All(c => c == 1) ? null : "探测重复或漏人";
        }
    }
}
