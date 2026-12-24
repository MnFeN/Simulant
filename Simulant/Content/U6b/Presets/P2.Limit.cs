using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P2Plan
    {
        // 八组相互关联的 LB 数据：北侧刀、天箭、263 预兆朝向、盾、陨石，角度北零顺时针。
        // 取采样组合，避免将独立随机的角度拼成没有可行走位的局面。
        private static readonly float[,] Layout = {
            { 315, 270,  1.854f, 330,   0 }, { 315,  30, -0.726f, 180, 300 },
            {  45, 240,  2.354f,   0, 150 }, { 315,  30, -0.648f, 150, 210 },
            { 315,  30, -0.708f, 150, 180 }, {  45, 300,  1.319f, 270, 210 },
            { 315, 120, -2.276f, 330, 210 }, { 315, 150, -2.760f,  30, 120 }
        };
        internal Vector2 Blade(int tank) => Center + Compass(Layout[Pattern, 0]) * (tank == 0 ? 22 : -22);
        internal Vector2 Arrow => Center + Compass(Layout[Pattern, 1]) * 22;
        internal float ArrowHeading => Layout[Pattern, 2];
        internal Vector2 ArrowNormal => new Vector2((float)Math.Cos(ArrowHeading), -(float)Math.Sin(ArrowHeading));
        internal Vector2 ShieldSource => Center + Compass(Layout[Pattern, 3]) * 22;
        internal Vector2 MeteorSource => Center + Compass(Layout[Pattern, 4]) * 22;
        internal float ArrowOffset(Vector2 p) => Vector2.Dot(p - Arrow, ArrowNormal);
        internal Vector2 GroupSafe => Center + ArrowNormal * (Math.Sign(ArrowOffset(Center)) * 7 - ArrowOffset(Center));
        internal Vector2 Gather(int slot) => Center + new Vector2(0, -6.5f);
        internal Vector2 Intercept(int slot)
        {
            if (slot > 1) return Gather(slot);
            var toBlade = Vector2.Normalize(Blade(slot) - Gather(slot));
            return Gather(slot) + toBlade * 4;
        }
        internal Vector2 Dodge(int slot)
        {
            if (slot > 1) return GroupSafe;
            // 在北/南侧外圈找离天箭、场中队友均足够远的刀线引导点。
            int sign = Blade(slot).X < 100 ? -1 : 1;
            for (int angle = 12; angle >= -36; angle -= 3)
            {
                Vector2 point = Center + Compass((slot == 0 ? 0 : 180) + sign * (slot == 0 ? 1 : -1) * angle) * 18;
                if (Math.Abs(ArrowOffset(point)) > 6.3f && !InBlade(slot, point, GroupSafe)) return point;
            }
            throw new InvalidOperationException("LB 预设没有双坦安全点 " + Pattern + "/" + slot);
        }
        internal bool InBlade(int tank, Vector2 target, Vector2 position)
        {
            return InBladeFrom(Blade(tank),target,position);
        }
        internal static bool InBladeFrom(Vector2 origin, Vector2 target, Vector2 position)
        {
            Vector2 path = target - origin;
            if (path.LengthSquared() < 0.001f) return true;
            Vector2 unit = Vector2.Normalize(path), offset = position - origin;
            return Vector2.Dot(offset, unit) >= 0 && Math.Abs(Vector2.Dot(offset, Right(unit))) <= 4;
        }
        internal Vector2 ShieldBait(int slot)
        {
            if (slot > 1) return Center;
            return Center + Compass(Layout[Pattern, 3] + (slot == 0 ? -29 : 29)) * 7.6f;
        }
        internal Vector2 Project(int slot, int victim)
        {
            if (slot != victim) return Center;
            return Center + Compass(Layout[Pattern, 3] + (victim == 0 ? -105 : 105)) * 8.8f;
        }
        internal int[] ClosestTwo(Vector2[] pos) => Enumerable.Range(0, 8)
            .OrderBy(i => Vector2.DistanceSquared(pos[i], ShieldSource)).ThenBy(i => i).Take(2).OrderBy(i => i).ToArray();
        internal static int NearestCenter(Vector2[] p) => Enumerable.Range(0, 8).OrderBy(i => Vector2.DistanceSquared(p[i], Center)).First();
        internal static Vector2 Memory(int slot) => Center + new Vector2((slot % 4 - 1.5f) * 1.25f, slot < 2 ? -5 : -1);
    }
}
