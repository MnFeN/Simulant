using System;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Simulation.Geometry
{
    /// <summary>
    /// 点位及其允许的落点范围，使用 ACT 的水平 XY 坐标。
    /// Pos 是场地坐标；角度均为弧度，相对于机制自己的北方：π 为北，π/2 为东，0 为南。
    /// 取点时传入该机制北方在场地中的实际朝向，只有范围方向随之旋转，Pos 不重复旋转。
    /// padding 以米为单位，在定义的范围内预留边距，默认不留边。
    /// </summary>
    public readonly struct SimPosition
    {
        private enum Shape : byte
        {
            Ellipse,
            Rectangle,
            AnnularSector
        }

        private const double Tolerance = 0.00001;
        private readonly Shape _shape;
        // 椭圆：半长轴、半短轴；矩形：半长、半宽；扇环：外半径、内半径。
        private readonly float _extent, _secondary;
        private readonly double _halfAngle;
        private readonly float _sidePadding;

        public Vector2 Pos { get; }
        public double Heading { get; }

        private SimPosition(Shape shape, Vector2 pos, float extent, float secondary, double heading, double halfAngle = 0,
            float padding = 0)
        {
            RequirePosition(pos);
            RequireFinite(heading, nameof(heading));
            _shape = shape;
            Pos = pos;
            _extent = extent;
            _secondary = secondary;
            Heading = NormalizeRad(heading);
            _halfAngle = halfAngle;
            _sidePadding = padding;
        }

        /// <summary>椭圆；省略半短轴时为圆，半径为零时为精确点位。</summary>
        public static SimPosition Ellipse(Vector2 pos, float semiMajor, float? semiMinor = null, double heading = π,
            float padding = 0)
        {
            var minor = semiMinor ?? semiMajor;
            RequireLength(semiMajor, nameof(semiMajor));
            RequireLength(minor, nameof(semiMinor));
            RequireLength(padding, nameof(padding));

            if (minor > semiMajor)
                throw new ArgumentOutOfRangeException(nameof(semiMinor), "半短轴不能大于半长轴。");

            if (padding > minor)
                throw new ArgumentOutOfRangeException(nameof(padding), "内缩距离不能大于半短轴。");

            // 非正圆按短轴等比缩放，斜向也至少留出 padding 米。
            var scale = padding > 0 ? 1 - (double)padding / minor : 1;
            return new SimPosition(Shape.Ellipse, pos, (float)(semiMajor * scale), minor - padding, heading);
        }

        /// <summary>以 Pos 为中心的矩形，沿 heading 前后各 halfLength，垂直方向两侧各 halfWidth。</summary>
        public static SimPosition Rectangle(Vector2 pos, float halfLength, float halfWidth, double heading = π,
            float padding = 0)
        {
            RequireLength(halfLength, nameof(halfLength));
            RequireLength(halfWidth, nameof(halfWidth));
            RequireLength(padding, nameof(padding));

            if (halfWidth > halfLength)
                throw new ArgumentOutOfRangeException(nameof(halfWidth), "半宽不能大于半长，heading 始终表示长边朝向。");

            if (padding > halfWidth)
                throw new ArgumentOutOfRangeException(nameof(padding), "内缩距离不能大于半宽。");

            return new SimPosition(Shape.Rectangle, pos, halfLength - padding, halfWidth - padding, heading);
        }

        /// <summary>
        /// 以 Pos 为圆心的扇环，依次指定中间半径、相对朝向、径向半宽、角度半宽。
        /// 内缩时圆弧保留原圆心，两条侧边平行内移，夹角不变。
        /// </summary>
        public static SimPosition AnnularSector(Vector2 pos, float r0, double θ0, float Δr, double Δθ, float padding = 0)
        {
            RequireLength(r0, nameof(r0));
            RequireLength(Δr, nameof(Δr));
            RequireFinite(Δθ, nameof(Δθ));
            RequireLength(padding, nameof(padding));

            if (Δr > r0)
                throw new ArgumentOutOfRangeException(nameof(Δr), "径向半宽不能大于中间半径。");

            if (Δθ < 0 || Δθ > π)
                throw new ArgumentOutOfRangeException(nameof(Δθ), "扇环角度半宽必须在 0 至 π 弧度之间。");

            var outer = r0 + Δr;
            RequireLength(outer, nameof(r0));
            var inner = r0 - Δr;
            var sidePadding = Δθ < π ? padding : 0;
            if (padding > 0)
            {
                outer -= padding;
                if (inner > 0)
                    inner += padding;

                // 两侧交点沿中轴前移 padding / sin(Δθ)。超过半圆时，最近点在侧边的垂足。
                if (sidePadding > 0)
                    inner = Math.Max(inner, (float)(sidePadding / Math.Sin(Math.Min(Δθ, π / 2))));
                if (inner > outer)
                    throw new ArgumentOutOfRangeException(nameof(padding), "内缩后扇环没有可用的落点。");
            }
            return new SimPosition(Shape.AnnularSector, pos, outer, inner, θ0, Δθ, sidePadding);
        }

        /// <summary>旧的精确坐标直接作为零容差点位使用，保留原有移动终点。</summary>
        public static implicit operator SimPosition(Vector2 pos) => Ellipse(pos, 0);

        /// <summary>只替换中心坐标，保留范围尺寸和相对于机制北方的角度。</summary>
        public SimPosition WithPosition(Vector2 pos)
            => new SimPosition(_shape, pos, _extent, _secondary, Heading, _halfAngle, _sidePadding);

        /// <summary>返回范围的代表落点；扇环取中间半径上最靠近中轴的点。</summary>
        public Vector2 Midpoint(double northHeading = π)
        {
            var heading = WorldHeading(northHeading);

            if (_shape != Shape.AnnularSector)
                return Pos;

            var radius = ((double)_extent + _secondary) * 0.5;
            return Pos + Polar(radius, heading + SectorAngle(radius, 0));
        }

        /// <summary>范围内任一点到代表落点的距离上界，用于为独立随机落点保留判定余量。</summary>
        internal double DeviationRadius
        {
            get
            {
                if (_shape == Shape.Rectangle)
                    return Math.Sqrt((double)_extent * _extent + (double)_secondary * _secondary);

                if (_shape != Shape.AnnularSector)
                    return _extent;

                var radius = ((double)_extent + _secondary) * 0.5;
                var halfWidth = ((double)_extent - _secondary) * 0.5;
                var angle = Math.Min(π, SectorAngle(_extent, 1) + SectorAngle(radius, 0));
                return Math.Sqrt(halfWidth * halfWidth + 2 * _extent * radius * (1 - Math.Cos(angle)));
            }
        }

        /// <summary>
        /// 随机取一个落点；不要求面积均匀。northHeading 为本机制相对北的场地朝向，默认场地正北。
        /// 应在接收移动指令时取一次点，而不是在移动更新时不断重抽。
        /// </summary>
        public Vector2 Sample(Random random, double northHeading = π)
        {
            if (random == null)
                throw new ArgumentNullException(nameof(random));

            if (_extent == 0 && _secondary == 0)
                return Sample(0, 0, northHeading);

            return Sample(random.NextDouble(), random.NextDouble(), northHeading);
        }

        /// <summary>复用一次选定的两个取样比例，让动态范围中的相对落点保持稳定。</summary>
        internal Vector2 Sample(double first, double second, double northHeading)
        {
            var heading = WorldHeading(northHeading);

            if (_extent == 0 && _secondary == 0)
                return Pos;

            Vector2 offset;
            if (_shape == Shape.AnnularSector)
            {
                var radius = _secondary + first * ((double)_extent - _secondary);
                var angle = heading + SectorAngle(radius, second * 2 - 1);
                offset = Polar(radius, angle);
            }
            else
            {
                var local = _shape == Shape.Rectangle
                    ? new Vector2((float)(second * 2 - 1), (float)(first * 2 - 1))
                    : Polar(first, second * π2);
                offset = (local * new Vector2(_secondary, _extent)).Rotate(heading);
            }

            var point = Pos + offset;
            RequirePosition(point);
            return point;
        }

        // 求当前半径的圆与平移后侧边的交点，保证近端和远端到原侧边的垂距相同。
        private double SectorAngle(double radius, double fraction)
        {
            if (_sidePadding == 0)
                return fraction * _halfAngle;

            var offset = Math.Asin(_sidePadding / radius);
            var max = Math.Max(0, _halfAngle - offset);
            // 扇形超过半圆时，小于新顶点到圆心距离的圆会截出两段分离的圆弧。
            var min = Math.Max(0, _halfAngle + offset - π);
            return (fraction < 0 ? -min : min) + fraction * (max - min);
        }

        /// <summary>判断场地点是否落在允许范围内，包含边界；相对北必须与取点时一致。</summary>
        public bool Contains(Vector2 point, double northHeading = π)
        {
            RequirePosition(point);
            var heading = WorldHeading(northHeading);
            var (front, right) = (point - Pos).Project(heading);

            if (_shape == Shape.Rectangle)
                return Math.Abs(front) <= _extent + Tolerance && Math.Abs(right) <= _secondary + Tolerance;

            if (_shape == Shape.AnnularSector)
            {
                var radius = Math.Sqrt(front * front + right * right);
                if (radius < _secondary - Tolerance || radius > _extent + Tolerance)
                    return false;
                if (_sidePadding > 0)
                    return front * Math.Sin(_halfAngle) - Math.Abs(right) * Math.Cos(_halfAngle) >= _sidePadding - Tolerance;
                return front >= radius * Math.Cos(_halfAngle) - Tolerance;
            }

            // 同时支持退化成线段或单点的椭圆，不对零轴长做除法。
            if (_secondary == 0)
                return Math.Abs(front) <= _extent + Tolerance && Math.Abs(right) <= Tolerance;

            var x = front / (_extent + Tolerance);
            var y = right / (_secondary + Tolerance);
            return x * x + y * y <= 1;
        }

        private double WorldHeading(double northHeading)
        {
            RequireFinite(northHeading, nameof(northHeading));
            return Heading.ToWorldHeading(northHeading);
        }

        private static void RequirePosition(Vector2 pos)
        {
            if (!IsFinite(pos.X) || !IsFinite(pos.Y))
                throw new ArgumentOutOfRangeException(nameof(pos), "点位坐标必须是有限数值。");
        }

        private static void RequireLength(float value, string name)
        {
            if (!IsFinite(value) || value < 0)
                throw new ArgumentOutOfRangeException(name, "点位范围的轴长、边长和半径必须是非负有限数值。");
        }

        private static void RequireFinite(double value, string name)
        {
            if (!IsFinite(value))
                throw new ArgumentOutOfRangeException(name, "点位角度必须是有限数值，单位为弧度。");
        }

        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
