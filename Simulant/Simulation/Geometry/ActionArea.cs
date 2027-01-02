using System;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Simulation.Geometry
{
    /// <summary>以行进方向为准，选取整个矩形或中线一侧的半幅。</summary>
    public enum RectangleSide : byte
    {
        Both,
        Right,
        Left
    }

    /// <summary>用于命中判定的二维范围；不依赖实体、预兆绘制或远程内存。</summary>
    public readonly partial struct ActionArea
    {
        private enum AreaKind : byte
        {
            None,
            Circle,
            Cone,
            Rectangle,
            Charge,
            Donut,
            Cross
        }

        // 只容纳浮点坐标旋转产生的舍入误差，不作为玩家碰撞半径。
        private const double BoundaryTolerance = 0.00001;
        private readonly AreaKind _kind;
        private readonly RectangleSide _side;
        private readonly float _extent;
        private readonly float _secondary;
        private readonly double _halfAngleCosine;

        internal bool CenteredOnTarget => _kind == AreaKind.Circle || _kind == AreaKind.Donut;
        internal bool RequiresEndpoint => _kind == AreaKind.Charge;
        internal bool IsRectangle => _kind == AreaKind.Rectangle;

        private ActionArea(AreaKind kind, float extent, float secondary = 0, double halfAngleCosine = 0,
            RectangleSide side = RectangleSide.Both)
        {
            _kind = kind;
            _side = side;
            _extent = extent;
            _secondary = secondary;
            _halfAngleCosine = halfAngleCosine;
        }

        /// <summary>以原点为圆心，半径为 radius 的圆形。</summary>
        public static ActionArea Circle(float radius)
        {
            RequirePositive(radius, nameof(radius), "圆形半径");
            return new ActionArea(AreaKind.Circle, radius);
        }

        /// <summary>以原点为顶点的扇形；角度为完整张角，单位为度。</summary>
        public static ActionArea Cone(float radius, float fullAngleDegrees)
        {
            RequirePositive(radius, nameof(radius), "扇形半径");
            RequirePositive(fullAngleDegrees, nameof(fullAngleDegrees), "扇形完整张角");

            if (fullAngleDegrees > 360)
                throw new ArgumentOutOfRangeException(nameof(fullAngleDegrees), "扇形完整张角不能超过 360 度。");

            return new ActionArea(AreaKind.Cone, radius, halfAngleCosine: Math.Cos((fullAngleDegrees / 2.0).Deg()));
        }

        /// <summary>从原点向前延伸 length 的矩形。width 为完整宽度，指定单侧后从中线延伸 width/2。</summary>
        public static ActionArea Rectangle(float length, float width, RectangleSide side = RectangleSide.Both)
        {
            RequirePositive(length, nameof(length), "矩形长度");
            RequirePositive(width, nameof(width), "矩形完整宽度");
            return new ActionArea(AreaKind.Rectangle, length, width / 2, side: side);
        }

        /// <summary>以施法者和目标或落点为两端的冲锋矩形。width 为完整宽度，单侧取其中一半。</summary>
        public static ActionArea Charge(float width, RectangleSide side = RectangleSide.Both)
        {
            RequirePositive(width, nameof(width), "冲锋矩形完整宽度");
            return new ActionArea(AreaKind.Charge, 0, width / 2, side: side);
        }

        /// <summary>按两点确定冲锋矩形的长度和朝向，判定原点为 start。</summary>
        public (ActionArea Area, float Heading) Between(Vector2 start, Vector2 end)
        {
            if (!RequiresEndpoint)
                throw new InvalidOperationException("只有冲锋矩形可以按起点和终点确定范围。");

            var length = Distance(start, end);
            RequireNonNegative(length, nameof(end), "冲锋距离");
            // 起终点重合时只有共同点，没有可确定左右方向的横截线。
            var area = new ActionArea(AreaKind.Rectangle, length, length == 0 ? 0 : _secondary, side: _side);
            return (area, (float)start.HeadingTo(end));
        }

        /// <summary>以原点为交点的十字，由各向两侧伸出 length 的两个矩形组成。</summary>
        public static ActionArea Cross(float length, float width)
        {
            RequirePositive(length, nameof(length), "十字单臂长度");
            RequirePositive(width, nameof(width), "十字完整宽度");
            return new ActionArea(AreaKind.Cross, length, width / 2);
        }

        /// <summary>以原点为圆心的圆环；内外圆周均属于范围。</summary>
        public static ActionArea Donut(float inner, float outer)
        {
            RequireNonNegative(inner, nameof(inner), "圆环内半径");
            RequirePositive(outer, nameof(outer), "圆环外半径");

            if (inner >= outer)
                throw new ArgumentOutOfRangeException(nameof(inner), "圆环内半径必须小于外半径。");

            return new ActionArea(AreaKind.Donut, outer, inner);
        }

        /// <summary>
        /// 判断点是否位于范围内，包含边界。朝向遵循 ACT 的 atan2(dx,dy)：0 朝 +Y，π/2 朝 +X。
        /// 判定对象为角色中心点，不自动附加角色碰撞半径。
        /// </summary>
        public bool Contains(Vector2 point, Vector2 origin, float heading)
        {
            if (_kind == AreaKind.None)
                throw new InvalidOperationException("技能范围尚未初始化，请使用 Circle、Cone、Rectangle、Donut 或 FromAction 创建范围。");
            if (RequiresEndpoint)
                throw new InvalidOperationException("冲锋矩形需要先用 Between(start, end) 指定起点和终点。");

            if (!IsFinite(point.X) || !IsFinite(point.Y))
                throw new ArgumentOutOfRangeException(nameof(point), "判定点坐标必须是有限数值。");

            if (!IsFinite(origin.X) || !IsFinite(origin.Y))
                throw new ArgumentOutOfRangeException(nameof(origin), "范围原点坐标必须是有限数值。");

            if (!IsFinite(heading))
                throw new ArgumentOutOfRangeException(nameof(heading), "范围朝向必须是有限数值，单位为弧度。");

            var distanceSquared = Vector2.DistanceSquared(point, origin);
            var outer = _extent + BoundaryTolerance;

            if (!IsRectangle && _kind != AreaKind.Cross && distanceSquared > outer * outer)
                return false;

            if (_kind == AreaKind.Circle)
                return true;

            if (_kind == AreaKind.Donut)
            {
                var inner = Math.Max(0, _secondary - BoundaryTolerance);
                return distanceSquared >= inner * inner;
            }

            var (front, right) = (point - origin).Project(heading);

            if (_kind == AreaKind.Cone)
                return front >= Math.Sqrt(distanceSquared) * _halfAngleCosine - BoundaryTolerance;

            if (_kind == AreaKind.Cross)
                return Math.Abs(front) <= outer && Math.Abs(right) <= _secondary + BoundaryTolerance
                    || Math.Abs(right) <= outer && Math.Abs(front) <= _secondary + BoundaryTolerance;

            return front >= -BoundaryTolerance && front <= outer && BeyondSide(right) <= BoundaryTolerance;
        }

        /// <summary>判断技能范围是否接触圆形碰撞体；玩家站位仍使用 Contains 的中心点判定。</summary>
        public bool IntersectsCircle(Vector2 center, float radius, Vector2 origin, float heading = 0)
        {
            RequireNonNegative(radius, nameof(radius), "目标碰撞半径");

            if (Contains(center, origin, heading))
                return true;

            var distance = Distance(center, origin);
            var reach = radius + BoundaryTolerance;

            if (_kind == AreaKind.Circle || _kind == AreaKind.Donut)
                return distance <= _extent + reach && (_kind != AreaKind.Donut || distance + reach >= _secondary);

            var (front, right) = (center - origin).Project(heading);

            if (_kind == AreaKind.Cross)
                return TouchesRectangle(Math.Abs(front), right, reach) || TouchesRectangle(Math.Abs(right), front, reach);

            if (IsRectangle)
                return TouchesRectangle(front, right, reach);

            // 扇形边界由两条半径和外侧圆弧组成，取碰撞体中心到边界的最短距离。
            if (front >= distance * _halfAngleCosine && Math.Abs(distance - _extent) <= reach)
                return true;

            var edgeForward = _halfAngleCosine;
            var edgeRight = Math.Sqrt(Math.Max(0, 1 - edgeForward * edgeForward));
            var along = Math.Max(0, Math.Min(_extent, front * edgeForward + Math.Abs(right) * edgeRight));
            var awayForward = front - along * edgeForward;
            var awayRight = Math.Abs(right) - along * edgeRight;
            return awayForward * awayForward + awayRight * awayRight <= reach * reach;
        }

        private bool TouchesRectangle(double front, double right, double reach)
        {
            var beyondEnd = Math.Max(-front, Math.Max(0, front - _extent));
            var beyondSide = Math.Max(0, BeyondSide(right));
            return beyondEnd * beyondEnd + beyondSide * beyondSide <= reach * reach;
        }

        private double BeyondSide(double right)
        {
            if (_side == RectangleSide.Right)
                return Math.Max(-right, right - _secondary);
            if (_side == RectangleSide.Left)
                return Math.Max(right, -right - _secondary);
            return Math.Abs(right) - _secondary;
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static void RequirePositive(float value, string parameter, string description)
        {
            if (!IsFinite(value) || value <= 0)
                throw new ArgumentOutOfRangeException(parameter, description + "必须是大于零的有限数值。");
        }

        private static void RequireNonNegative(float value, string parameter, string description)
        {
            if (!IsFinite(value) || value < 0)
                throw new ArgumentOutOfRangeException(parameter, description + "必须是大于等于零的有限数值。");
        }
    }
}
