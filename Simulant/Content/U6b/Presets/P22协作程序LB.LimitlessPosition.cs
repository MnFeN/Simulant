using Simulant.Simulation.Geometry;
using System;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P22协作程序LB
    {
        private static readonly SimPosition ArrowBait = SimPosition.Ellipse(Center - new Vector2(0, 7), 1.5f);
        private float _arrowHeading;
        private double _shieldDirection;

        /// <summary>一名坦克可能暂时持有双线。另一名坦克随连线转动调整接线点，直到接到自己的线。</summary>
        private void CollectBlades()
        {
            for (var tank = 0; tank < 2; tank++)
            {
                if (tank == Self || _blades[tank] == null)
                    continue;

                var actor = Scene.Party[tank];
                var line = _blades[tank];
                actor.FollowForMechanic(Intercept, TimelineOrigin + 14.15);

                SimPosition Intercept()
                {
                    // 接线后改用集合圆心作参考，避免跟随自己的位置不断向分身靠近。
                    var target = line.Target == actor ? ArrowBait.Pos : line.Target.JudgementPosition;
                    return SimPosition.Ellipse(Vector2.Lerp(line.Source.JudgementPosition, target, 0.44f), 0.5f);
                }
            }
        }

        // 从 22 米处向 19 米圆作切线，切点在南北轴往分身一侧偏 14.72 度（宝宝椅）。
        // 从切点向两侧每 3 度找一次，靠近分身一侧最多再偏 9 度，避免顺劈扫到人群。
        private static readonly int[] BladeOffsets = { 0, 3, -3, 6, -6, 9, -9, -12, -15, -18, -21, -24, -27, -30, -33, -36 };

        /// <summary>射手天箭宽 10 米。沿场边寻找最靠近切点、离直线至少 6.1 米的位置，留出点位和坐标同步余量。</summary>
        private void MoveBlades()
        {
            var side = NorthBlade.JudgementPosition.X > Center.X ? -1 : 1;
            var normal = Polar(1, _arrowHeading + π / 2);
            var archer = _archerM.JudgementPosition;
            for (var tank = 0; tank < 2; tank++)
            {
                var north = tank == 0 ? π : 0;
                var point = BladeOffsets.Select(offset => Center + Polar(19, north + side * (14.72 + offset).Deg()))
                    .OrderByDescending(pos => Math.Min(6.1, Math.Abs(Vector2.Dot(pos - archer, normal)))).First();
                Move(tank, SimPosition.Ellipse(point, 0.8f), 18.05, 18.85, urgent: true);
            }
        }

        /// <summary>人群从场中向天箭近侧的安全边缘移动。沿两分身连线方向优先偏移，让两侧顺劈都有余量。</summary>
        private void AvoidArrow()
        {
            var normal = Polar(1, _arrowHeading + π / 2);
            var distance = Vector2.Dot(Center - _archerM.JudgementPosition, normal);
            var offset = Math.Max(0, 6.15f - Math.Abs(distance)) * (distance < 0 ? -1 : 1);
            var diagonal = Vector2.Normalize(NorthBlade.JudgementPosition - Center);
            // 将矢量在对角线上的分量放大到七倍，再按法向距离换算实际位移。
            var direction = normal + 6 * Vector2.Dot(normal, diagonal) * diagonal;
            var point = Center + direction * (offset / Vector2.Dot(direction, normal));
            for (var slot = 2; slot < 8; slot++)
                Move(slot, SimPosition.Ellipse(point, 0.8f), 17.85, 18.85, urgent: true);
        }

        /// <summary>盾牌为北，MT 左前、ST 右前各 45 度，半径 8 米。其余六人在场中等候分摊。</summary>
        private void BaitShield()
        {
            _shieldDirection = Center.HeadingTo(_shieldM.JudgementPosition);
            Move(0, SimPosition.Ellipse(Center + Polar(8, _shieldDirection + π / 4), 1), (23.4, 28.4), 29.6);
            Move(1, SimPosition.Ellipse(Center + Polar(8, _shieldDirection - π / 4), 1), (23.4, 28.4), 29.6);
            for (var slot = 2; slot < 8; slot++)
                Move(slot, SimPosition.Ellipse(Center, 1), (23.4, 28.4), 33.05);
        }

        private void MoveForEnergyStack(int bashed)
        {
            // 被盾击者沿原侧远离分身和人群。另一名坦克须赶在能量投射前回到场中。
            var side = bashed == 0 ? 1 : -1;
            var away = Center + Polar(12, _shieldDirection + side * 115.Deg());
            for (var tank = 0; tank < 2; tank++)
                Move(tank, SimPosition.Ellipse(tank == bashed ? away : Center, 1), 32.2, 33.05, urgent: true);
        }
    }
}
