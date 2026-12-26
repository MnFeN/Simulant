using Simulant.Simulation.Geometry;
using Simulant.Simulation.Timeline;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P51一运
    {
        // 内组从场边回中约需两秒才能断线。补丁要晚于最后一跳易伤消失（59.15 秒），早于近方程到期（62.05 秒）。
        private const double ReturnAt = 58.7;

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
            timeline.At(ReturnAt, ReturnToCenter, "绿线内组回中断线");
        }

        private SimPosition Spot(double x, double y, float radius = 0.8f)
            => SimPosition.Ellipse(Point(x, y), radius);

        /// <summary>眼睛为北，蟑螂在西、光头在东。蓝线远世界站南，绿线高优先级站北（宝宝椅）。</summary>
        private void SpreadForFists()
        {
            ReadLineOrder();
            for (var i = 0; i < 8; i++)
            {
                var x = i < 2 ? 9.2 : i < 4 ? 13 : i < 6 ? -7.3 : -11.1;
                var y = i < 2 ? 7 : i < 4 ? 2.2 : 9.2;
                Move(_order[i], Spot(x, InitialSide(i) * y, 1), (11.8, 14.8), i < 2 ? 26.55 : 16.4);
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
                Move(_order[i], Spot(x, FistSide(i) * y, 0.9f), (20.5, 22.5), 28.4);
            }
        }

        private void JoinBlue()
        {
            for (var i = 0; i < 2; i++)
                Move(_order[i], Spot(9.2, FistSide(i) * 2.2, 0.9f), 27.85, 28.4, urgent: true);
        }

        /// <summary>从手臂所在方向逆着旋转偏十度，引导第一发沿场边打出。盾击两人分居场中南北。</summary>
        private void BaitArms()
        {
            for (var i = 0; i < 2; i++)
                Move(_order[i], Spot(0, InitialSide(i) * 3.8), 32.5, 33.85, urgent: true);

            for (var i = 2; i < 8; i++)
            {
                var north = FistSide(i) < 0;
                var arm = i < 4 ? (north ? 1 : 2) : i < 6 ? (north ? 0 : 3) : (north ? 5 : 4);
                var angle = ArmAngle(arm) - _turns[arm] * 10.Deg();
                var spot = SimPosition.Ellipse(Center + Polar(19.4, angle), 0.5f);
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
            for (var i = 4; i < 8; i++)
            {
                var spot = i < 6 ? Spot(0, 13 * FistSide(i)) : Spot(-9.2, 9.2 * FistSide(i));
                Move(_order[i], spot, 37.5, i < 6 ? 41.65 : 46.25, urgent: true);
            }

            for (var i = 0; i < 4; i++)
            {
                var slot = _order[i];
                var shield = slot == _shield;
                var screen = slot == _screen;
                var y = screen ? (shield ? 6 : 3.8) : 1.25;
                var spot = Spot(shield ? 13 : 0, SafeSide * y, screen && shield ? 0.6f : 0.8f);
                Move(slot, spot, 37.55, 41.65, urgent: true);
            }
        }

        // 盾击目标若不持屏，先在离场中十三米处等首发超能脉冲扫过，再去光头脚下。
        private void FinishShieldMove()
        {
            if (_shield != _screen)
                Move(_shield, Spot(16, SafeSide * 1.25), 37.6, 41.65, urgent: true);
        }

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

        /// <summary>以蟑螂为西，在回旋式波动炮安全侧分散。绿线内组分居东西场边，依次接远世界。</summary>
        private void SpreadForWorld()
        {
            // 大电视后按当前头标分配一传。已清标时沿用初站分工，实际世界持有者始终由发线决定。
            ReadLineOrder();
            var side = Sweep == Side.Right ? -1 : 1;
            Move(_order[0], Spot(0, 19 * side, 0.65f), (45.5, 50.5), ReturnAt);
            Move(_order[1], Spot(11, 15 * side, 0.7f), (45.5, 50.5), ReturnAt);
            Move(_order[2], Spot(0, 6.4 * side, 0.65f), (45.5, 50.5), ReturnAt);
            Move(_order[3], Spot(11, 15 * side, 0.7f), (45.5, 50.5), ReturnAt);

            // 绿线内组直奔东西两侧，避免绕路时靠近到 9 米内提前断线。
            Move(_order[4], Spot(-18.95, 1.31 * side, 0.7f), 50.5, ReturnAt, urgent: true);
            Move(_order[5], Spot(15.75, 10.62 * side, 0.7f), 50.5, ReturnAt, urgent: true);
        }

        /// <summary>绿线外组靠近断线后依次接近世界。第二跳比原点名者离第一跳更近。</summary>
        private void JoinGreen()
        {
            var side = Sweep == Side.Right ? -1 : 1;
            Move(_order[6], Spot(-10, 8 * side, 0.65f), (49.3, 50.8), ReturnAt);
            Move(_order[7], Spot(-13.87, 12.61 * side, 0.7f), (49.3, 50.8), ReturnAt);
        }

        /// <summary>绿线内组立即向场中跑动，在近方程到期前断线。其余六人错开回中。</summary>
        private void ReturnToCenter()
        {
            var area = SimPosition.Ellipse(Center, 3);
            for (var i = 0; i < 8; i++)
                Move(_order[i], area, (60.7, 63.1), 64, urgent: i == 4 || i == 5);
        }
    }
}
