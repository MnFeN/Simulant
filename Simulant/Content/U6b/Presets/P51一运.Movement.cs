using Simulant.Simulation.Geometry;
using Simulant.Simulation.Timeline;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P51一运
    {
        // 远近世界末跳在 54.15 秒判定。绿线内组先贴目标圈，等 59.15 秒易伤消失后再进圈断线。
        private const double ApproachAt = 54.25;
        private const double ReturnAt = 58.7;
        private const double BreakAt = 59.4;

        private int SafeSide => Monitor == Side.Right ? 1 : -1;

        private void BuildMovement(SimTimeline timeline)
        {
            timeline.At(AutoMark ? 8.2 : 8.85, SpreadForFists, "以眼睛为北分四对");
            timeline.At(16.4, PairFists, "同色拳外组换边");
            timeline.At(26.55, JoinBlue, "第一组蓝线断开后靠近异色拳");
            timeline.At(28.4, BaitArms, "躲避爆炸并引导盾击、六手");
            timeline.At(33.85, SpreadForMonitors, "屏幕分散和能量投射分摊");
            timeline.At(36.4, FinishShieldMove, "首发超能脉冲后靠近光头");
            timeline.At(37.85, FaceScreen, "小电视转向");
            timeline.At(41.65, SpreadForWorld, "回旋式波动炮安全侧就位");
            timeline.At(46.25, JoinGreen, "绿线外组断线并引导近世界");
            timeline.At(ApproachAt, ApproachRing, "绿线内组沿回旋刀边缘方向贴目标圈");
            timeline.At(ReturnAt, ReturnToCenter, "其余六人错开回中");
            timeline.At(BreakAt, BreakGreen, "绿线内组进圈断线");
        }

        private SimPosition Spot(double x, double y, float radius, float? vertical = null)
            => SimPosition.Ellipse(Point(x, y), radius, vertical, _east);

        /// <summary>眼睛为北，蟑螂在西、光头在东。蓝线锁链站南，绿线攻击 1、3 站北。</summary>
        private void SpreadForFists()
        {
            ReadLineOrder();
            for (var i = 0; i < 8; i++)
            {
                var side = InitialSide(i);
                var spot = i < 2 ? SimPosition.Ellipse(Point(10.3, 8.9 * side), 2.9f, 2.05f, _east - π / 2)
                    : i < 4 ? Spot(14.8, 2.55 * side, 3, 1.85f)
                    : Spot(i < 6 ? -6.7 : -12.2, 9.5 * side, 2.3f);
                Move(_order[i], spot, (11.8, 14.8), i < 2 ? 26.55 : 16.4);
            }
        }

        private void ReadLineOrder()
        {
            var marks = ReadEnergyGroup();
            if (marks != null)
                _order = SwapLineAndMarkerOrder(marks);
        }

        private static int InitialSide(int index)
            => (index < 4) == (index % 2 == 0) ? 1 : -1;

        /// <summary>同侧内外两拳同色时只交换外组。换边后的南北分工沿用到六手引导和屏幕分散。</summary>
        private int FistSide(int index)
        {
            var side = InitialSide(index);
            var inner = index < 4 ? 0 : 4;
            var swap = _blueFist[_order[inner]] == _blueFist[_order[inner + 2]];
            return swap && index >= inner + 2 ? -side : side;
        }

        /// <summary>蓝内留在初站等断线，蓝外先缩短到九米以内。四个合拳点均在光学射线两侧。</summary>
        private void PairFists()
        {
            for (var i = 2; i < 8; i++)
            {
                var x = i < 4 ? 9.2 : -9.2;
                var y = i < 4 ? 2.2 : 9.2;
                // 两人独立取点，最远相距 1.88 米，必须小于异色拳的 2 米配对距离。
                Move(_order[i], Spot(x, FistSide(i) * y, 0.94f), (18.5, 19.5), 28.4);
            }
        }

        private void JoinBlue()
        {
            for (var i = 0; i < 2; i++)
                Move(_order[i], Spot(9.2, FistSide(i) * 2.2, 0.94f), 27.85, 28.4, urgent: true);
        }

        /// <summary>从每只手出发，逆着旋转沿切线向场内偏 9～25 度。东侧两只手收至 9～19 度，避开盾击持屏者。</summary>
        private void BaitArms()
        {
            for (var i = 0; i < 2; i++)
                Move(_order[i], Spot(0, InitialSide(i) * 4.4, 1.6f), 32.5, 33.85, urgent: true);

            for (var i = 2; i < 8; i++)
            {
                var north = FistSide(i) < 0;
                var arm = i < 4 ? (north ? 1 : 2) : i < 6 ? (north ? 0 : 3) : (north ? 5 : 4);
                // 相邻手臂相距 20 米。两人各离手最多 5 米，最短间距仍超过 9 米。
                var halfAngle = arm == 1 || arm == 2 ? 5 : 8;
                var angle = ArmAngle(arm) - _turns[arm] * (90 + 9 + halfAngle).Deg();
                var spot = SimPosition.AnnularSector(_arms[arm].Pos, 3, angle, 2, halfAngle.Deg());
                Move(_order[i], spot, 32.5, 33.85, urgent: true);
            }
        }

        /// <summary>绿线内组引导正点，外组引导斜点。本体扫描一侧，小电视扫描另一侧。</summary>
        private (int[] Boss, int[] Player) MonitorTargets()
        {
            var inner = FistSide(4) == SafeSide ? 5 : 4;
            var outer = FistSide(6) == SafeSide ? 7 : 6;
            return (new[] { _order[inner], _order[outer] }, new[] { _order[inner ^ 1], _order[outer ^ 1] });
        }

        private void SpreadForMonitors()
        {
            // 以蟑螂为相对西，内组站南北标点，外组站西北、西南标点。四个标点距场中均为 13 米。
            var westDir8 = (_east + π).RadToDir(8);
            for (var i = 4; i < 8; i++)
            {
                var dir8 = westDir8 + FistSide(i) * (i < 6 ? 2 : 1);
                var spot = SimPosition.Ellipse(Center + PolarDir8(13, dir8), 1);
                Move(_order[i], spot, 37.5, i < 6 ? 41.65 : 46.25, urgent: true);
            }

            for (var i = 0; i < 4; i++)
            {
                var slot = _order[i];
                var shield = slot == _shield;
                var screen = slot == _screen;
                // 分摊点沿屏幕分界线展开，给小电视的面向偏差和首发超能脉冲留出净距。
                SimPosition spot;
                if (shield)
                    spot = screen ? Spot(12.6, SafeSide * 6, 1.25f, 0.75f) : Spot(12.6, SafeSide * 1.25, 1.3f, 0.85f);
                else
                    spot = screen ? Spot(0, SafeSide * 4, 1.6f, 0.85f) : Spot(0, SafeSide * 1.25, 1.9f, 0.8f);
                Move(slot, spot, 37.55, 41.65, urgent: true);
            }
        }

        // 盾击目标若不持屏，先等首发超能脉冲扫过，再去光头脚下。
        private void FinishShieldMove()
        {
            if (_shield != _screen)
                Move(_shield, Spot(15.75, SafeSide * 1.25, 1.45f, 0.85f), 37.6, 41.65, urgent: true);
        }

        /// <summary>小电视扫描本体未覆盖的一侧。暂停自动转向，避免攻击时转回首领。</summary>
        private void FaceScreen()
        {
            if (_screen == Self)
                return;
            var heading = _screenRight == (Monitor == Side.Right) ? _east : _east + π;
            // 屏幕参与分摊时，最远的盾击单吃者也要留在屏幕后方。
            var offset = (MovementRandom.NextDouble() * 2 - 1) * 2.5.Deg();
            var holder = Scene.Party[_screen];
            holder.SuspendBehavior(1.3);
            holder.ActorMove(holder.Pos3D, (float)NormalizeRad(heading + offset), 0);
        }

        /// <summary>从相对东向安全侧量角，场边最远取到 19.85 米。</summary>
        private SimPosition WorldEdge(double degrees, double halfAngle, float halfWidth)
        {
            var heading = _east + (Sweep == Side.Right ? 1 : -1) * degrees.Deg();
            return SimPosition.AnnularSector(Center, 19.85f - halfWidth, heading, halfWidth, halfAngle.Deg());
        }

        /// <summary>以蟑螂为西，在回旋式波动炮安全侧分散。绿线内组分居东西场边，依次接远世界。</summary>
        private void SpreadForWorld()
        {
            // 大电视后按当前头标分配一传。已清标时沿用初站分工，实际世界持有者始终由发线决定。
            ReadLineOrder();
            var side = Sweep == Side.Right ? -1 : 1;
            // 远世界和闲人都要比攻击 3 离近世界更远，远世界尤其不能往场中收。
            var idle = WorldEdge(54, 4.5, 1);
            Move(_order[0], WorldEdge(90, 5.5, 0.475f), (45.5, 50.5), ReturnAt);
            Move(_order[1], idle, (45.5, 50.5), ReturnAt);
            Move(_order[2], Spot(0, 6.4 * side, 0.65f), (45.5, 50.5), ReturnAt);
            Move(_order[3], idle, (45.5, 50.5), ReturnAt);

            // 绿线内组直奔东西两侧，避免绕路时靠近到 9 米内提前断线。
            Move(_order[4], Spot(-18.95, 1.31 * side, 0.7f), 50.5, ApproachAt, straight: true);
            Move(_order[5], Spot(15.75, 10.62 * side, 0.7f), 50.5, ApproachAt, straight: true);
        }

        /// <summary>绿线外组靠近断线后依次接近世界。第二跳比原点名者离第一跳更近。</summary>
        private void JoinGreen()
        {
            var side = Sweep == Side.Right ? -1 : 1;
            // 攻击 3 以宝宝椅近传 1 的标点为圆心。攻击 4 沿斜点切线展开，两人须相距 4～9 米。
            var second = SimPosition.Ellipse(Point(-14, 12.7 * side), 1.7f, 0.75f, _east - side * π / 4);
            Move(_order[6], Spot(-10, 8 * side, 1.25f), (49.3, 50.8), ReturnAt);
            Move(_order[7], second, (49.3, 50.8), ReturnAt);
        }

        /// <summary>回旋刀的 210 度扇形朝向侧面，靠场中的边缘与东西轴相差 15 度。沿平行的直径分站两端。</summary>
        private void ApproachRing()
        {
            var east = _east + (Sweep == Side.Right ? 15 : -15).Deg();
            // 两侧各偏 10 度时，最短间距为 10 × cos(10°) ≈ 9.85 米，仍在断线距离外。
            Move(_order[4], SimPosition.AnnularSector(Center, 5.5f, east + π, 0.5f, 10.Deg()), 57.5, BreakAt, urgent: true);
            Move(_order[5], SimPosition.AnnularSector(Center, 5.5f, east, 0.5f, 10.Deg()), 57.5, BreakAt, urgent: true);
        }

        private void ReturnToCenter()
        {
            var area = SimPosition.Ellipse(Center, 4.1f);
            foreach (var i in new[] { 0, 1, 2, 3, 6, 7 })
                Move(_order[i], area, (60.7, 63.1), 64);
        }

        /// <summary>两人进圈后最远相距 8.2 米，在 62.05 秒近方程到期前断线。</summary>
        private void BreakGreen()
        {
            var area = SimPosition.Ellipse(Center, 4.1f);
            Move(_order[4], area, 61.5, 64, urgent: true);
            Move(_order[5], area, 61.5, 64, urgent: true);
        }
    }
}
