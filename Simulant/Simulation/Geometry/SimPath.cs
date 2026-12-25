using System;
using System.Collections.Generic;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Simulation.Geometry
{
    public static class SimPath
    {
        /// <summary>将起点和终点沿径向投到指定圆上，返回含两个投影点的短弧途经点，供 MoveForMechanic 使用。</summary>
        public static IReadOnlyList<Vector2> ArcWaypoints(Vector2 center, Vector2 from, Vector2 to, float radius)
        {
            var start = center.HeadingTo(from);
            var turn = start.RelAngleTo(center.HeadingTo(to));
            // 每段最多转 20°，半径 20 米时，沿弦走到中点最多向内偏约 0.30 米。
            var segments = (int)Math.Ceiling(Math.Abs(turn) / 20.Deg());
            var points = new Vector2[segments + 1];
            points[0] = center + Polar(radius, start);
            for (var i = 1; i <= segments; i++)
                points[i] = center + Polar(radius, start + turn * i / segments);
            return points;
        }
    }
}
