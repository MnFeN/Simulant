using System;
using System.Numerics;

namespace Simulant.Utils
{
    public static partial class Maths
    {
        /// <summary>Math.PI</summary>
        public const double π = Math.PI;
        /// <summary>MathF.PI</summary>
        public const float πf = (float)π;
        /// <summary>2 * Math.PI</summary>
        public const double π2 = 2 * π;

        /// <summary>取循环区间内的同余结果。正周期时区间为 [min, min + period)。</summary>
        public static double Mod(double value, double period, double min = 0)
            => ((value - min) % period + period) % period + min;

        /// <summary>取循环区间内的同余结果。正周期时区间为 [min, min + period)。</summary>
        public static int Mod(int value, int period, int min = 0)
            => checked((int)(((value - (long)min) % period + period) % period + min));

        /// <summary> 将传入值视为角度，返回弧度。如：60.Deg() 得到 π/3。</summary>
        public static double Deg(this double degree) => degree * (π / 180);
        /// <summary> 将传入值视为角度，返回弧度。如：60.Deg() 得到 π/3。</summary>
        public static float Deg(this float degree) => (float)((double)degree).Deg();
        /// <summary> 将传入值视为角度，返回弧度。如：60.Deg() 得到 π/3。</summary>
        public static double Deg(this int degree) => ((double)degree).Deg();

        /// <summary> 将传入值视为弧度，返回角度。</summary>
        public static double ToDeg(this double rad) => rad / (π / 180);
        /// <summary> 将传入值视为弧度，返回角度。</summary>
        public static float ToDeg(this float rad) => (float)((double)rad).ToDeg();

        /// <summary>将弧度归一到 [-π, π)。</summary>
        public static double NormalizeRad(double rad)
        {
            var normalized = Math.IEEERemainder(rad, π2);
            return normalized == π ? -π : normalized;
        }

        /// <summary>
        /// 将弧度换成方向编号。
        /// |segments| 代表分段数，正数以北为 0，负数以北为两方向的中点。
        /// digits 指定保留的小数位数，显式传入 null 时返回未舍入的编号。
        /// </summary>
        public static double RadToDir(this double rad, int segments, int? digits = null)
        {
            var count = Math.Abs((double)segments);
            var direction = (rad / π + 1) / 2 * count;
            if (segments < 0)
                direction -= 0.5;

            direction = Mod(direction, count, -0.5);
            return digits.HasValue ? Math.Round(direction, digits.Value) : direction;
        }

        /// <summary>
        /// 将弧度换成方向编号。
        /// |segments| 代表分段数，正数以北为 0，负数以北为两方向的中点。
        /// digits 指定保留的小数位数，显式传入 null 时返回未舍入的编号。
        /// </summary>
        public static double RadToDir(this float rad, int segments, int? digits = null)
            => ((double)rad).RadToDir(segments, digits);

        /// <summary>
        /// 将弧度换成方向编号。
        /// |segments| 代表分段数，正数以北为 0，负数以北为两方向的中点。
        /// </summary>
        public static int RadToDir(this double rad, int segments)
            => (int)rad.RadToDir(segments, 0);

        /// <summary>
        /// 将弧度换成方向编号。
        /// |segments| 代表分段数，正数以北为 0，负数以北为两方向的中点。
        /// </summary>
        public static int RadToDir(this float rad, int segments)
            => (int)rad.RadToDir(segments, 0);

        /// <summary>
        /// 将传入值解释为正北逆时针开始的 dir 方向编号，返回 [-π, π) 内的弧度。<br/>
        /// |segments| 代表分段数，正数代表以正北为 0，负数代表以正北为两方向的中点。
        /// </summary>
        public static double DirToRad(this double dir, int segments)
        {
            if (segments < 0)
                dir += 0.5;

            return π2 * Mod(dir / Math.Abs(segments), 1) - π;
        }

        /// <summary>将 dir 方向编号换成 ACT 朝向弧度。</summary>
        public static double DirToRad(this int dir, int segments) => ((double)dir).DirToRad(segments);

        /// <summary>按 dir 方向编号换算 ACT 朝向弧度。</summary>
        public static double DirToRad<TDirEnum>(this TDirEnum dir, int segments) where TDirEnum : struct, Enum
            => Convert.ToDouble(dir).DirToRad(segments);

        /// <summary>将 dir 方向的步数换算为有符号的转动弧度，逆时针为正。</summary>
        public static double StepToRad(double steps, int segments) => steps * (π2 / Math.Abs((double)segments));

        /// <summary>计算平面向量的朝向弧度。采用 ACT 坐标系（南为 0、y+，东为 π/2、x+）。</summary>
        public static double Heading(this Vector2 direction) => Math.Atan2(direction.X, direction.Y);

        /// <summary>计算起点指向目标点的朝向弧度。采用 ACT 坐标系（南为 0、y+，东为 π/2、x+）。</summary>
        public static double HeadingTo(this Vector2 src, Vector2 tgt)
            => Math.Atan2((double)tgt.X - src.X, (double)tgt.Y - src.Y);

        /// <summary>将世界朝向换算到以 relNorth 为相对北的坐标系，相对正北为 -π。</summary>
        public static double ToRelativeHeading(this double worldHeading, double relNorth)
            => NormalizeRad(worldHeading - relNorth + π);

        /// <summary>将世界朝向换算到以 relNorth 为相对北的坐标系。</summary>
        public static float ToRelativeHeading(this float worldHeading, double relNorth)
            => (float)((double)worldHeading).ToRelativeHeading(relNorth);

        /// <summary>将以 relNorth 为相对北的相对朝向还原为世界朝向。</summary>
        public static double ToWorldHeading(this double relativeHeading, double relNorth)
            => NormalizeRad(relativeHeading + (relNorth - π));

        /// <summary>将以 relNorth 为相对北的相对朝向还原为世界朝向。</summary>
        public static float ToWorldHeading(this float relativeHeading, double relNorth)
            => (float)((double)relativeHeading).ToWorldHeading(relNorth);

        /// <summary>从起始方向旋转到目标方向的弧度差，逆时针为正，结果为 [-π, π)。<br />
        /// 对于不需要符号的结果，使用 <see cref="AngleBetween(double, double)"/>。</summary>
        public static double RelAngleTo(this double from, double to) => NormalizeRad(to - from);

        /// <summary>从起始方向旋转到目标方向的弧度差，逆时针为正，结果为 [-π, π)。<br />
        /// 对于不需要符号的结果，使用 <see cref="AngleBetween(Vector2, Vector2)"/>。</summary>
        public static double RelAngleTo(this Vector2 from, Vector2 to)
        {
            var sin = (double)from.Y * to.X - (double)from.X * to.Y;
            var cos = (double)from.X * to.X + (double)from.Y * to.Y;
            var angle = Math.Atan2(sin, cos);
            return angle == π ? -π : angle;
        }

        /// <summary>两个方向夹角的无符号弧度，结果为 [0, π]。<br />
        /// 对于需要有符号的结果，使用 <see cref="RelAngleTo(double, double)"/>。</summary>
        public static double AngleBetween(double rad1, double rad2)
            => Math.Abs(rad1.RelAngleTo(rad2));

        /// <summary>两个方向夹角的无符号弧度，结果为 [0, π]。<br />
        /// 对于需要有符号的结果，使用 <see cref="RelAngleTo(Vector2, Vector2)"/>。</summary>
        public static double AngleBetween(Vector2 vec1, Vector2 vec2)
            => Math.Abs(vec1.RelAngleTo(vec2));

        /// <summary>取得两点的平面距离。</summary>
        public static float Distance(Vector2 a, Vector2 b) => Vector2.Distance(a, b);

        /// <summary>
        /// 一个点从起点 <paramref name="start"/> 朝目标 <paramref name="target"/> 直线移动，直至此点为圆心、半径 <paramref name="radius"/> 的圆已包含目标，计算落点位置。<br />
        /// 目标在初始圆外时返回 true。目标已在圆内或圆边时返回 false，落点 <paramref name="landing"/> 取原位。
        /// </summary>
        /// <remarks>如暗之巫女对 T 跳跃死刑：Boss位置.MoveTowards(玩家位置, Boss半径, out Boss落点) 。详见配图。</remarks>
        public static bool MoveTowards(this Vector2 start, Vector2 target, float radius, out Vector2 landing)
            => start.MoveTowards(target, radius, out landing, out _);

        /// <summary>
        /// 一个点从起点 <paramref name="start"/> 朝目标 <paramref name="target"/> 直线移动，直至此点为圆心、半径 <paramref name="radius"/> 的圆已包含目标，计算落点和交点位置。<br />
        /// 目标在初始圆外时返回 true。目标已在圆内或圆边时返回 false，落点 <paramref name="landing"/> 取原位。<br />
        /// <paramref name="intersection"/> 始终是从起点朝目标的射线与初始圆的交点。两点重合时取正南。
        /// </summary>
        /// <remarks>如绝伊甸雷火线：Boss位置.MoveTowards(玩家位置, Boss半径, out Boss落点, out 玩家落点)，移动时需将 Boss 移动至落点，否则需将玩家移动至交点。详见配图。</remarks>
        public static bool MoveTowards(this Vector2 start, Vector2 target, float radius, out Vector2 landing, out Vector2 intersection)
        {
            var offset = target - start;
            var distance = offset.Length();
            var direction = distance == 0 ? Vector2.UnitY : offset / distance;
            var radialOffset = direction * radius;
            intersection = start + radialOffset;
            var moved = distance > radius;
            landing = moved ? target - radialOffset : start;
            return moved;
        }

        // MoveTowards 用例的图文说明
        // image-comment: [../../.codeimages/Maths.MoveTowards.png] scale=0.3

        /// <summary>按长度和 ACT 朝向弧度生成平面位移。0 朝南，π/2 朝东，负长度表示反向。</summary>
        public static Vector2 Polar(double length, double angle)
            => new Vector2((float)(length * Math.Sin(angle)), (float)(length * Math.Cos(angle)));

        /// <summary> 类似极坐标，但使用 dir 枚举方向代替角度。用于简化计算逻辑的写法。</summary>
        public static Vector2 PolarDir(double length, double dir, int segments) => Polar(length, dir.DirToRad(segments));

        /// <summary>按 ACT 朝向弧度生成单位向量。</summary>
        public static Vector2 UnitVector(double rad) => Polar(1, rad);

        /// <summary>将 ACT 平面向量旋转指定弧度，逆时针为正。</summary>
        /// <remarks>绕 Z 轴旋转，保留 Matrix3x2.CreateRotation 会吸附到坐标轴的小角度。</remarks>
        public static Vector2 Rotate(this Vector2 vec, double radians)
            => Vector2.Transform(vec, Matrix4x4.CreateRotationZ((float)-radians));

        /// <summary>按 dir 方向的步数旋转 ACT 平面向量，逆时针为正。</summary>
        public static Vector2 RotateDir(this Vector2 vec, double steps, int segments)
            => vec.Rotate(StepToRad(steps % segments, segments));

        /// <summary>将平面偏移投影到角色前方和右方，两者均以对应方向为正。</summary>
        public static (double Front, double Right) Project(this Vector2 vec, double heading)
        {
            var sin = Math.Sin(heading);
            var cos = Math.Cos(heading);
            return (vec.X * sin + vec.Y * cos, vec.Y * sin - vec.X * cos);
        }
    }
}
