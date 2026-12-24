using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U6b.Presets
{
    internal sealed class P3Plan
    {
        internal const double World = 27.310, Screen = World + 124.791;
        // 以首次 D61/D62 为零点，14 场通关的 29 Add / Delete 中位数。
        internal const double EntryMarkOn = .179, EntryMarkOff = 14.221;
        internal static readonly double[] RingAt = {5.084,7.173,9.222,11.271,13.232,15.327,17.376,19.424};
        internal static readonly double[] TowerCast = {19.169,40.198,61.264,82.291};
        internal static readonly double[] Resolve = {29.154,50.171,71.244,92.275};
        // 仅保留原有补丁检查/收线时刻；这些点不再触发全体色毒结算。
        internal static readonly double[] PatchCheck = {35.13,58.32,79.22,100.4};
        // 爆炸按实际接毒时间排程，不用固定轮次时刻。接触采样 80ms，过本样本最晚约 +3.84s。
        internal const double FirstPoison = 8.021, ContactEnd = 3.92;
        internal static double LastPoisonHit(int n) =>
            (n == 0 ? FirstPoison : Resolve[n-1] + ContactEnd) + P3Round.PoisonHitDelay;
        internal static readonly int[] NearSeconds = {86,44,23,65};
        internal static readonly int[] FarSeconds = {44,86,65,23};
        internal static readonly string[] Roles = {"MT","ST","H1","H2","D1","D2","D3","D4"};
        // 队伍槽位不变；转场和固定式小电视共用组内优先级，电视集合由北到南。
        private static readonly int[] Priority = { 2, 0, 1, 4, 5, 6, 7, 3 };
        internal static readonly string LineupText = string.Join(" ", Priority.Select(s => Roles[s]));
        internal static Vector2 Lineup(int slot) => new Vector2(0, Array.IndexOf(Priority, slot) * 2 - 7);
        internal readonly P3TV Tv;
        internal readonly P3Round[] Rounds = new P3Round[4];
        internal readonly bool FirstNorth, LargePerformance;
        internal readonly int[] Entry;
        internal readonly int[] Groups;
        internal readonly Vector2[] Finish = new Vector2[8];
        internal readonly Vector2[] Wait = new Vector2[8];
        internal readonly Vector2[][] Arms = {new Vector2[3], new Vector2[3]};
        internal readonly bool[] LeftArm;

        // 所有抽取都在建队前完成；单练不跳过抽签，以便同种子复现整段的电视。
        internal P3Plan(Random random, int self, int focus = 0, int side = 0)
        {
            if (self < 0 || self > 7 || focus < 0 || focus > 3 || side < 0 || side > 2)
                throw new ArgumentOutOfRangeException();
            FirstNorth = random.Next(2) == 0;
            LargePerformance = random.Next(2) == 0;
            var entryRoll = Shuffle(random);
            // 按抽签分为分摊、白板、分散三组；OrderBy 稳定排序，组内保留优先级。
            Entry = Priority.OrderBy(slot =>
            {
                int seat = Array.IndexOf(entryRoll, slot);
                return seat < 2 ? 0 : seat < 4 ? 1 : 2;
            }).ToArray();
            Groups = Shuffle(random);
            for (int i = 0; i < 4; i++) Rounds[i] = new P3Round(i, Groups, random.Next(8), LargePerformance);
            var roll = Shuffle(random);
            int p = Array.IndexOf(roll, self);
            if (focus != 0 && (p < 3) != (focus != 3))
            {
                int j = focus == 3 ? 3 : 0;
                roll[p] = roll[j]; roll[j] = self;
            }
            // 前三人有屏，按竖排顺序分配锁链 1–3；其余五人同序分配攻击 1–5。
            int[] order = Priority.OrderBy(s => Array.IndexOf(roll, s) < 3 ? 0 : 1).ToArray();
            int mask = random.Next(8);
            if (focus == 1) mask |= 1 << Array.IndexOf(order, self);
            if (focus == 2) mask &= ~(1 << Array.IndexOf(order, self));
            bool west = random.Next(2) == 0;
            Tv = new P3TV(side == 0 ? west : side == 1, order, mask);
            // 六个位置随机放三左三右。最后抽模型，不改变同种子下的转场、世界和电视分工。
            LeftArm = Shuffle(random, 6).Select(i => i < 3).ToArray();
            for (int n = 0; n < 2; n++)
                for (int i = 0; i < 3; i++) Arms[n][i] = Polar(14, 120 * i + ((n == 0) == FirstNorth ? 0 : 60));
            // 同号锁链与禁止配对；攻击 1→4 从西侧经南侧排到东侧，正北为 0°，顺时针为正。
            int[] angles = FirstNorth ? new[]{-15,15,-15,15,-105,-135,135,105} :
                new[]{-45,45,-45,45,-75,-165,165,75};
            for (int i = 0; i < 8; i++)
            {
                int slot = Entry[i];
                Finish[slot] = Polar(16.6f, angles[i]);
                int offset = FirstNorth ? 60 : 0;
                double arm = Math.Round((angles[i] - offset) / 120.0) * 120 + offset;
                // 先避第一组三臂，在外圈等第三环过去，沿弦移入 16.6m。
                Wait[slot] = Polar(1, angles[i] + 21 * Math.Sign(arm - angles[i]));
            }
        }

        private static int[] Shuffle(Random random, int count = 8)
        {
            int[] slots = Enumerable.Range(0,count).ToArray();
            for (int i = count-1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                int temp = slots[i]; slots[i] = slots[j]; slots[j] = temp;
            }
            return slots;
        }
        internal static Vector2 Polar(float radius, double degrees)
        {
            double a = degrees * Math.PI / 180;
            return new Vector2(radius * (float)Math.Sin(a), -radius * (float)Math.Cos(a));
        }
        internal static bool InRing(int wave, Vector2 pos)
        {
            float radius = pos.Length();
            int band = wave % 4;
            return radius >= 20 || radius < 3 || (radius >= 6 * band && radius < 6 * band + 6);
        }
        internal bool InBlast(int group, Vector2 pos) => Arms[group].Any(c => Vector2.Distance(c,pos) <= 10);
        internal string CheckEntry(Vector2[] pos)
        {
            for (int i = 0; i < 8; i++)
            {
                int slot = Entry[i];
                if (!(pos[slot].Length() < 20) || Vector2.Distance(pos[slot],Finish[slot]) > 3)
                    return Roles[slot] + " 未到分配的转场扇区";
                for (int j = i + 1; j < 8; j++)
                {
                    bool pair = i < 2 && j == i+2;
                    if ((Vector2.Distance(pos[slot],pos[Entry[j]]) <= 6) != pair)
                        return pair ? "分摊缺人" : "转场分散或分摊重叠";
                }
            }
            return null;
        }
    }
}
