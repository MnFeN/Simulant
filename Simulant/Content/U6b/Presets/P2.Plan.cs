using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P2Plan
    {
        internal static readonly Vector2 Center = new Vector2(100, 100);
        internal static readonly string[] Roles = { "MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4" };
        internal const double DefenseHit = 2.990;
        // 本次日志队列：西 MT/H1/H2/D3，东 ST/D1/D2/D4。相邻职能不是两两对称。
        internal static int Side(int slot) => slot == 0 || slot == 2 || slot == 3 || slot == 6 ? -1 : 1;
        private static readonly int[] Queue = { 2, 0, 1, 4, 5, 6, 7, 3 };
        internal static Vector2 LineUp(int slot) => Center + new Vector2((Array.IndexOf(Queue, slot) - 3.5f) * 2.5f, 0);
        internal static Vector2 Compass(double degrees)
        {
            double a = degrees * Math.PI / 180;
            return new Vector2((float)Math.Sin(a), -(float)Math.Cos(a));
        }
        internal static Vector2 Right(Vector2 north) => new Vector2(-north.Y, north.X);
        internal static float Aim(Vector2 direction) => (float)Math.Atan2(direction.X, direction.Y);
        internal static string Direction(Vector2 v) => new[] { "北", "东北", "东", "东南", "南", "西南", "西", "西北" }
            [((int)Math.Round(Math.Atan2(v.X, -v.Y) * 4 / Math.PI) + 8) % 8];
        internal readonly int[] Pair = new int[8], Mark = new int[8], Column = new int[8];
        internal readonly int[] Spotlights, Meteors;
        internal readonly int EyeIndex, SwapMark, Pattern, ShieldChoice;
        internal readonly Vector2 Eye, FirstM, SecondM;
        internal readonly bool Far, Shield, Ice;
        internal readonly int Self;
        internal ushort Glitch => Far ? (ushort)0xD64 : (ushort)0xD63;
        internal static readonly int[] NorthToSouth = { 0, 3, 1, 2 }; // 0x1A0 + 编号

        private static int[] Draw(Random rng)
        {
            var a = Enumerable.Range(0, 8).ToArray();
            for (int i = 7; i > 0; i--)
            {
                int j = rng.Next(i + 1), value = a[i];
                a[i] = a[j];
                a[j] = value;
            }
            return a;
        }

        internal P2Plan(Random rng, int playerSlot, int line = -1, int forms = -1, int eye = -1)
        {
            if (playerSlot < 0 || playerSlot > 8 || line < -1 || line > 1 || forms < -1 || forms > 3 || eye < -1 || eye > 7)
                throw new ArgumentOutOfRangeException("P2 选项");
            Self = PracticeRoleOption.Fixed(playerSlot) - 1;
            Far = (line < 0 ? rng.Next(2) : line) == 1;
            int combo = forms < 0 ? rng.Next(4) : forms;
            Shield = (combo & 1) != 0;
            Ice = (combo & 2) != 0;
            EyeIndex = eye < 0 ? rng.Next(8) : eye;
            Eye = Compass(45 * EyeIndex);
            FirstM = Compass(22.5 + 45 * rng.Next(8));
            SecondM = Compass(45 * rng.Next(8));
            var order = Draw(rng);
            for (int i = 0; i < 8; i++)
            {
                int a = order[i], b = order[i ^ 1];
                Pair[a] = b;
                Mark[a] = i / 2;
                Column[a] = Array.IndexOf(Queue, a) < Array.IndexOf(Queue, b) ? -1 : 1;
            }
            Spotlights = Draw(rng).Take(2).ToArray();
            int f = Spotlights[0], g = Spotlights[1];
            // 同侧两个聚光灯：按实际散开纵深，靠后者与自己的搭档一起换组。
            SwapMark = Column[f] == Column[g] ? Mark[Row(f) > Row(g) ? f : g] : -1;
            Pattern = rng.Next(8);
            Meteors = Draw(rng).Take(3).ToArray();
            ShieldChoice = rng.Next(2);
        }

        internal int Row(int slot)
        {
            int row = Array.IndexOf(NorthToSouth, Mark[slot]);
            return Far && Column[slot] == 1 ? 3 - row : row;
        }
        internal int FinalSide(int slot) => Column[slot] * (Mark[slot] == SwapMark ? -1 : 1);
        internal Vector2 Fire(int slot)
        {
            int row = Row(slot);
            // 远线反排成四条直径；中线同排保持约 23m。眼对应 12 点。
            if (Far) return Center + Compass(45 * EyeIndex + Column[slot] * (31 + row * (118.0 / 3))) * 18.8f;
            return Center + Eye * ((1.5f - row) * 9.8f) + Right(Eye) * Column[slot] * 11.5f;
        }
        internal Vector2 Transform(int slot)
        {
            float across = Vector2.Dot(Fire(slot) - Center, Right(FirstM)) < 0 ? -1 : 1;
            if (!Ice) return Center + FirstM * (Shield ? 6 : -6);
            return Center + (Shield ? FirstM * 8 + Right(FirstM) * across * 6 : Right(FirstM) * across * 11);
        }
        internal Vector2 StackAxis(int slot) => FinalSide(slot) < 0 ? -Right(SecondM) : Far ? Right(SecondM) : -SecondM;
        internal Vector2 BeforePush(int slot) => Center + StackAxis(slot) * (Far ? 5.5f : 3.5f);
        internal Vector2 Stack(int slot) => Center + StackAxis(slot) * (Far ? 18.6f : 16.4f);
        internal Vector2 Sword(int i) => Center + (i == 0 ? SecondM : Compass(45 * i * 2 - 45 + Math.Atan2(SecondM.X, -SecondM.Y) * 180 / Math.PI)) * 13;

        internal static Vector2 Opening(int slot)
        {
            int row = new[] { 0, 0, 1, 2, 1, 2, 3, 3 }[slot];
            return Center + new Vector2(Side(slot) * (row == 0 ? 3 : 3 + row * 1.6f), row == 0 ? -5 : 3);
        }

        // 练习分组，不将战术站位当成技能伤害半径；7B41 命中西组，7B40 命中东组。
        internal static string Defense(Vector2[] party)
        {
            for (int i = 0; i < 8; ++i)
                if ((party[i].X - Center.X) * Side(i) <= 0 || Vector2.Distance(Center, party[i]) >= 20)
                    return Roles[i] + " 防御程序：应在场内" + (Side(i) < 0 ? "西组" : "东组");
            return null;
        }
    }
}
