using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U6b.Presets
{
    internal sealed class P3Round
    {
        // A/B/C/D 分别是初始大圈、同步、23秒近、23秒远。一列两人。
        private static readonly int[,] Jobs = { {0,1,2,3}, {2,3,1,0}, {1,0,3,2}, {3,2,0,1} };
        internal readonly int Number;
        internal readonly int[] Slot = new int[8];
        internal readonly Vector2[] Tower = new Vector2[4];
        internal readonly Vector2[] Resolve = new Vector2[8];
        internal readonly Vector2[] Touch = new Vector2[8];
        internal readonly Vector2[] Exit = new Vector2[8];
        internal readonly bool LargePerformance;
        internal bool Last => Number == 3;
        internal const float TowerRadius = 5, LargeRadius = 14, ShareRadius = 5, Contact = 2, PoisonRadius = 5;
        // 14 场通关共 224 次 D65/DC6：状态标称 27s。其余为相对挂毒时刻的日志中位数（秒）。
        internal const float PoisonDuration = 27;
        internal const double AntibodyDelay = PoisonDuration + .029, PoisonHitDelay = AntibodyDelay + .089;
        internal int Seat(int slot) => Array.IndexOf(Slot, slot);
        internal bool Performance(int seat) => (seat % 4 < 2) == LargePerformance;
        internal uint TowerId(int seat) => Performance(seat) ? 0x7B60u : 0x7B5Fu;
        internal ushort Poison(int seat) => Performance(seat) ? (ushort)0xD65 : (ushort)0xDC6;
        internal ushort Latent(int seat) => Performance(seat) ? (ushort)0xD6B : (ushort)0xDC8;
        internal ushort Antibody(int seat) => Performance(seat) ? (ushort)0xD69 : (ushort)0xD68;
        internal static ushort Shape(int seat) => seat < 2 ? (ushort)0xDC5 : (ushort)0xDC4;
        internal static ushort Repair(int seat) => seat < 2 ? (ushort)0xD67 : (ushort)0xD66;
        internal static string Role(int seat) => new[]{"大圈","分摊","近线","远线"}[seat / 2];

        internal P3Round(int number, int[] groups, int turn, bool largePerformance)
        {
            Number = number;
            LargePerformance = largePerformance;
            for (int i = 0; i < 8; i++) Slot[i] = groups[2 * Jobs[number, i / 2] + (i % 2)];
            // 两相邻同色塔，整体每 45° 一种布局。同步侧朝上时按左右对称处理。
            for (int i = 0; i < 2; i++)
            {
                int sign = i == 0 ? -1 : 1;
                Vector2 Point(float r, float degrees) => P3Plan.Polar(r, 45 * turn + sign * degrees);
                Tower[i] = Point(14,135); Tower[i+2] = Point(14,45);
                Resolve[Slot[i]] = Point(16.5f,135);
                Resolve[Slot[i+2]] = Point(12,28);
                Resolve[Slot[i+4]] = Last ? Point(10.5f,13) : Point(13.5f,99);
                Resolve[Slot[i+6]] = Point(12,12);
            }
            Array.Copy(Resolve,Touch,8);
            Array.Copy(Resolve,Exit,8);
            for (int i = 0; i < 4; i++)
            {
                int sign = i % 2 == 0 ? -1 : 1;
                int receiver = Slot[i+4];
                if (!Last) Touch[receiver] = Resolve[Slot[i]];
                Exit[receiver] = P3Plan.Polar(i < 2 ? (Last ? 6 : 10) : 12, 45 * turn + sign * (i < 2 ? (Last ? 6 : 161) : 77));
            }
        }
        internal bool Breaks(Vector2[] pos, bool near)
        {
            int seat = near ? 4 : 6;
            float distance = Vector2.Distance(pos[Slot[seat]],pos[Slot[seat+1]]);
            return near ? distance < 12 : distance > 10;
        }
        internal bool InTower(int i, Vector2 p) => Vector2.Distance(p,Tower[i]) <= TowerRadius;
        internal bool InShape(int i, Vector2[] pos, int slot) =>
            Vector2.Distance(pos[Slot[i]], pos[slot]) <= (i < 2 ? LargeRadius : ShareRadius);
        internal bool Expected(int i, int slot) => slot == Slot[i] ||
            (Last ? i >= 2 && (slot == Slot[i+4] || slot == Slot[i+2]) : slot == Slot[i+4]);

        internal string CheckResolve(Vector2[] pos)
        {
            for (int s = 0; s < 8; s++) if (!(pos[s].Length() < 20)) return "越界";
            for (int i = 0; i < 4; i++)
            {
                for (int s = 0; s < 8; s++)
                {
                    if (InTower(i, pos[s]) != (Slot[i] == s)) return "塔内应只有担当者：" + P3Plan.Roles[Slot[i]];
                    if (InShape(i, pos, s) != Expected(i,s)) return Role(i) + "命中对象错误：" + P3Plan.Roles[s];
                }
            }
            if (Breaks(pos,true) != Last || Breaks(pos,false)) return "补丁断线时机错误";
            return null;
        }
        internal bool Touched(Vector2[] pos, int i) =>
            Vector2.Distance(pos[Slot[i]],pos[Slot[i+4]]) <= Contact;
        internal string CheckContact(Vector2[] pos)
        {
            if (Last) return null;
            for (int i = 0; i < 4; i++)
            {
                if (!Touched(pos,i)) return Role(i) + "未交毒给" + P3Plan.Roles[Slot[i+4]];
                for (int j = 0; j < 8; j++)
                    if (j != i && j != i+4 && Vector2.Distance(pos[Slot[i]],pos[Slot[j]]) <= Contact)
                        return "交毒时碰到错误对象";
            }
            return null;
        }
        internal bool InPoison(int seat, Vector2[] pos, int slot) =>
            Vector2.Distance(pos[Slot[seat]],pos[slot]) <= PoisonRadius;
    }

    // 不修改下一轮的练习题；失败会沿实际传递链累积，避免后续完美站位覆盖漏传。
    internal sealed class P3History
    {
        internal readonly bool[] Cleared = new bool[8];
        internal readonly bool[] Overflow = new bool[8];
        internal readonly bool[] Synchronized = new bool[8];
        internal readonly int[] Colors = new int[8];
        internal readonly bool[] Carry = new bool[8];
        internal readonly bool[] Shape = new bool[8];
        internal readonly bool[] Latent = new bool[8];
        private int _expired;
        internal P3History(P3Round first)
        {
            for (int i = 0; i < 4; i++) Carry[first.Slot[i]] = Shape[first.Slot[i]] = true;
        }
        internal void Resolve(P3Round round, Vector2[] pos)
        {
            for (int i = 0; i < 4; i++)
            {
                int slot = round.Slot[i];
                Latent[slot] = round.InTower(i,pos[slot]) && Enumerable.Range(0,8).Count(s=>round.InTower(i,pos[s])) == 1;
                if (!Shape[slot]) continue;
                Shape[slot] = false;
                if (i < 2) Overflow[slot] = true;
                else Synchronized[slot] = true;
                for (int s = 0; s < 8; s++)
                {
                    if (!round.InShape(i,pos,s)) continue;
                    if (i >= 2) Cleared[s] = true;
                    if (!round.Last && s == round.Slot[i+4]) Shape[s] = true;
                }
            }
        }
        internal bool TryTransfer(P3Round round, Vector2[] pos, int seat)
        {
            int src = round.Slot[seat], dst = round.Slot[seat+4];
            if (round.Last || !Carry[src] || Carry[dst] || !round.Touched(pos,seat)) return false;
            Carry[dst] = true; // 原持有者仍按自己的倒计时解除。
            return true;
        }
        internal bool Expire(P3Round round, int seat)
        {
            int s = round.Slot[seat];
            if (!Carry[s]) return false;
            _expired++;
            Carry[s] = false;
            if (!Latent[s]) return false;
            Colors[s] |= round.Performance(seat) ? 1 : 2;
            Latent[s] = false;
            return true;
        }
        internal string Critical()
        {
            if (_expired != 16) return "未完成四轮色毒结算";
            for (int s = 0; s < 8; s++)
            {
                if (!Overflow[s]) return P3Plan.Roles[s] + " 缺上溢抗体 D67";
                if (!Cleared[s] || !Synchronized[s]) return P3Plan.Roles[s] + " 同步未完成";
                if (Colors[s] != 3) return P3Plan.Roles[s] + " 缺颜色抗体";
            }
            return null;
        }
    }
}
