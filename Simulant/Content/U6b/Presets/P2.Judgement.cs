using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P2Plan
    {
        // 几何宽度、距离上下限和站位容差为练习参数，不由命中样本外推精确边界。
        internal static int[] Circle(Vector2[] p, Vector2 center, float radius)
            => Enumerable.Range(0, 8).Where(i => Vector2.Distance(p[i], center) <= radius).ToArray();
        internal static string Arena(Vector2[] p)
        {
            for (int i = 0; i < 8; i++)
                if (!(Vector2.Distance(p[i], Center) < 20)) return Roles[i] + " 触及场地边界";
            return null;
        }
        internal static string Solar(Vector2[] p, int tank)
        {
            if (Circle(p, p[tank], 5).Length != 1) return Roles[tank] + " 太阳射线重叠，离开另一坦与人群";
            return (p[tank].X - 100) * Side(tank) <= 0 ? Roles[tank] + " 太阳射线站错侧" : null;
        }
        internal bool LineOK(float d) => Far ? d >= 34 : d >= 20 && d <= 26;
        internal string Lines(Vector2[] p)
        {
            for (int i = 0; i < 8; i++)
            {
                float distance = Vector2.Distance(p[i], p[Pair[i]]);
                if (!LineOK(distance)) return Roles[i] + "/" + Roles[Pair[i]] + " 故障距离 " + distance.ToString("F1") + (Far ? "，远线需 ≥34m" : "，中线需 20–26m");
            }
            return null;
        }
        // Action 7B2B/C: two forward 36x80 rectangles. 7B2D: centered 10x100 cross.
        // The 7m corridor is the existing U6b training tolerance, not an Action sheet field.
        internal const float SideWidth = 36, SideLength = 80;
        internal Vector2 Female => Center - FirstM*10;
        internal Vector2 SideStart(int side) => Female - FirstM*(SideLength/2) + Right(FirstM)*(side*(SideWidth/2+3.5f));
        internal bool UnsafeFirst(Vector2 p, int hazard)
        {
            if (hazard == 0)
            {
                float d = Vector2.Distance(p, Center + FirstM*10);
                return Shield ? d >= 10 && d <= 40 : d <= 10;
            }
            if (Ice)
            {
                float x = Math.Abs(Vector2.Dot(p-Female,Right(FirstM)));
                float y = Math.Abs(Vector2.Dot(p-Female,FirstM));
                return (x <= 5 && y <= 50) || (y <= 5 && x <= 50);
            }
            var delta = p - SideStart(hazard == 1 ? 1 : -1);
            float along = Vector2.Dot(delta,FirstM);
            return along >= 0 && along <= SideLength && Math.Abs(Vector2.Dot(delta,Right(FirstM))) <= SideWidth/2;
        }
        internal string FirstCheck(Vector2[] p)
        {
            for (int i = 0; i < 8; i++)
                for (int h = 0; h < (Ice ? 2 : 3); h++)
                    if (UnsafeFirst(p[i], h)) return Roles[i] + " 变形安全位错误：" + (h == 0 ? (Shield ? "盾内" : "远离剑击") : (Ice ? "躲开持杖十字" : "剑连击 B 走轴"));
            return null;
        }
        internal bool InBeam(Vector2 p) => Math.Abs(Vector2.Dot(p - Center, Right(Eye))) <= 8;
        internal string FireCheck(Vector2[] p)
        {
            for (int i = 0; i < 8; i++)
            {
                if (Circle(p, p[i], 6).Length != 1) return Roles[i] + " 烈炎重叠";
                if (Vector2.Distance(p[i], Fire(i)) > 3.8f) return Roles[i] + " 烈炎排位错误，按眼相对分列";
            }
            return Lines(p);
        }
        internal const float PushDistance = 13;
        internal string PushCheck(Vector2[] p)
        {
            for (int i = 0; i < 8; i++)
            {
                Vector2 d = p[i] - Center;
                if (d.Length() < 0.2f || d.Length() + PushDistance >= 19.999f) return Roles[i] + " 放出起点过近或预计撞墙";
                Vector2 landing = p[i] + Vector2.Normalize(d) * PushDistance;
                if (Vector2.Distance(landing, Stack(i)) > 3.5f) return Roles[i] + " 放出方向错误，检查变形与换组";
            }
            return null;
        }
        internal string StackCheck(Vector2[] p)
        {
            foreach (int target in Spotlights)
            {
                var hit = Circle(p, p[target], 6);
                if (hit.Length != 4 || hit.Any(i => FinalSide(i) != FinalSide(target))) return Roles[target] + " 聚光灯需四人且每组仅一标，检查换组";
            }
            for (int i = 0; i < 8; i++)
                if (Vector2.Distance(p[i], Stack(i)) > 3) return Roles[i] + " 聚光灯落点与变形安全位不符";
            return Lines(p);
        }
        internal string SwordCheck(Vector2[] p)
        {
            for (int s = 0; s < 5; s++)
                if (Circle(p, Sword(s), 10).Length > 0) return "剑击：避开五个剑位";
            return null;
        }
        internal string BladeCheck(Vector2[] p, int[] owners, Func<int,Vector2> source = null)
        {
            for (int i = 0; i < 2; i++)
            {
                if (owners[i] != i) return Roles[i] + " 未接到刀光剑舞连线";
                if ((p[i].Y - 100) * (i == 0 ? -1 : 1) < 12) return Roles[i] + " 刀光应拉至指定南北外圈";
                for (int j = 0; j < 8; j++)
                    if (j != i && InBladeFrom(source == null ? Blade(i) : source(i), p[owners[i]], p[j])) return Roles[j] + " 被刀线扫到，坦克向外引导";
            }
            return null;
        }
        internal string ArrowCheck(Vector2[] p)
        {
            for (int i = 0; i < 8; i++)
                if (Math.Abs(ArrowOffset(p[i])) <= 5) return Roles[i] + " 位于射手天箭直线内";
            return null;
        }
        internal string ShieldCheck(Vector2[] p, int victim)
        {
            if (!ClosestTwo(p).SequenceEqual(new[] { 0, 1 })) return "盾连击 S：双坦应为离盾最近两人";
            return Circle(p, p[victim], 5).Length == 1 ? null : "投盾溅射，双坦与人群需拉开";
        }
        internal string ProjectCheck(Vector2[] p, int victim)
        {
            var hit = Circle(p, p[NearestCenter(p)], 6);
            if (hit.Contains(victim)) return Roles[victim] + " 重复破灭之印贰，吃盾后离开分摊";
            return hit.Length == 7 ? null : "能量投射需其余七人分摊";
        }
    }
}
