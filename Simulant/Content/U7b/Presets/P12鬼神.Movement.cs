using Simulant.Simulation.Geometry;
using Simulant.Simulation.Timeline;
using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7b.Presets
{
    internal sealed partial class P12鬼神
    {
        private int Side(int slot)
        {
            if (SwapTankSides && slot < 2)
                slot = 1 - slot;
            return slot % 2 == 0 ? -1 : 1;
        }

        private void AddMovement(SimTimeline timeline, bool mainDiag, int cleaveTank, int hyperdriveTank)
        {
            var northX = mainDiag ? 1.5f : -1.5f;
            timeline.At(0, () => MoveAll(slot => SimPosition.Ellipse(Center + new Vector2(0, 8 * Side(slot)), 2),
                (3, 4.9), 5.2), "南北预分组");
            timeline.At(5.2, () => MoveAll(slot => SimPosition.Ellipse(Center + new Vector2(-northX, 18.5f) * Side(slot), 1),
                (8.4, 9.8), 10.31, straight: true), "躲冰，贴边放第一轮黑泥");
            timeline.At(14.3, () => MoveAll(slot => SimPosition.Ellipse(Center + new Vector2(0, slot == cleaveTank ? -6 : 5), 1.5f),
                (17.5, 19.5), 24.05, straight: true), "一仇在北引导毁荡，其他人去南");
            timeline.At(24.05, () => MoveAll(SecondMudPosition, (26.8, 27.7), 28.65, straight: true), "南北放第二轮黑泥");

            // 毒在外，三名组员在毒与场中之间。两组相向击退后，原持毒者留在各自半场。
            timeline.At(37.2, MoveForTrap, "南北传毒");
            timeline.At(41.85, () => MoveAll(slot => SimPosition.Ellipse(Center + new Vector2(0, 11.5f * LandingSide(slot)), 1),
                (42.8, 43.4), 44.4, straight: true), "踩内圈黑泥");
            timeline.At(44.4, () => MoveAll(slot => SimPosition.Ellipse(Center + new Vector2(-northX, 17.5f) * LandingSide(slot), 1),
                (45.3, 46.1), 48.1, straight: true), "踩外圈黑泥");
            timeline.At(48.1, () => MoveAll(slot => SimPosition.Ellipse(Center + new Vector2(0, slot == hyperdriveTank ? -6 : 0), 2),
                (49.5, 49.9), 49.9), "黑泥结束，回到场中");

            int LandingSide(int slot) => (slot < 4) == TrapTargets.Contains(slot) ? -1 : 1;

            void MoveForTrap()
            {
                foreach (var holder in TrapTargets)
                {
                    var side = holder < 4 ? -1 : 1;
                    var y = Math.Min(5.3f, MudEdge(side) - 0.35f);
                    var area = SimPosition.Ellipse(Center + new Vector2(0, side * y), 0.25f, 0.1f);
                    MoveToTrap(holder, area, 40.5, 41.85, followImmediately: true, maxDistance: 2);
                }
            }
        }

        // 南北轴上以本侧最靠近场中的紫圈为界。第二轮放置时只有外圈，回中和传毒时已包含内圈。
        private float MudEdge(int side)
            => _mud.Select(pool => (pool.Center.Y - Center.Y) * side).Where(y => y > 0).Min() - 5;

        private float ReturnY(int side) => side * Math.Min(4, MudEdge(side) - 1.6f);

        private SimPosition SecondMudPosition(int slot)
        {
            var side = Side(slot);
            // 正常落在 10.75–12.75 米。第一轮放得靠内时，第二轮也要向内收，避开外圈。
            var outer = Math.Min(12.75f, MudEdge(side) - 0.1f);
            var radius = Math.Max(0.4f, (outer - 10.75f) / 2);
            return SimPosition.Ellipse(Center + new Vector2(0, side * (outer - radius)), radius);
        }

        private void SpreadRocks(int round, bool mudTH, double rockAt)
        {
            // 第二轮回中路程短，过晚起步会在黑泥开始检测时仍停在圈内。
            var returnBy = rockAt - (round == 1 ? 1.6 : 2);
            var hold = round == 1 ? 14.30 : 37.2;
            foreach (var slot in AllSlots)
            {
                var mud = (slot < 4) == mudTH;
                var spot = mud
                    ? SimPosition.Ellipse(Center + new Vector2(0, ReturnY(Side(slot))), 1.5f)
                    : RockPosition(slot, round);
                var arrival = mud ? (returnBy - 0.6, returnBy) : (rockAt - 1.4, rockAt - 0.8);
                Move(slot, spot, arrival, hold, straight: true);
            }
        }

        private SimPosition RockPosition(int slot, int round)
        {
            var side = Side(slot);
            var melee = slot < 2 || slot == 4 || slot == 5;
            // 北组近战向东、远程向西，南组相反。
            var sign = melee ? -side : side;
            var x = melee ? 7.75f : round == 1 ? 11 : 13;
            var y = side * (melee ? (round == 1 ? 3.5f : 2.5f) : (round == 1 ? 10 : 6.5f));

            // 岩石和紫圈各 5 米，计入点位半径 1 米和 0.1 米余量。沿东西方向让开两轮实际紫圈。
            const float clearance = 11.1f;
            foreach (var pool in _mud)
            {
                var offset = pool.Center - Center;
                var dy = offset.Y - y;
                if (Math.Abs(dy) < clearance)
                    x = Math.Max(x, offset.X * sign + (float)Math.Sqrt(clearance * clearance - dy * dy));
            }
            return SimPosition.Ellipse(Center + new Vector2(sign * x, y), 1);
        }

        private void DodgeHalf(int round, bool west, double at)
        {
            var side = west ? 1 : -1;
            foreach (var slot in AllSlots)
            {
                var pos = Scene.Party[slot].Pos;
                if (round == 1 && (pos.X - Center.X) * side > 0)
                    continue;

                pos.X = Center.X + side * 2;
                // 第二刀全员按传毒分组到黑泥边等候，TH 北、DPS 南。给远程横穿和点位浮动留出余量。
                if (round == 2)
                {
                    var lane = slot < 4 ? -1 : 1;
                    pos.Y = Center.Y + lane * (MudEdge(lane) - 1.75f);
                }
                Move(slot, SimPosition.Ellipse(pos, 1), (at - 2, at - 0.5), at + 0.1, straight: true);
            }
        }
    }
}
