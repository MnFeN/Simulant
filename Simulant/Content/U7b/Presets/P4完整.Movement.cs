using Simulant.Simulation.Geometry;
using Simulant.Simulation.Timeline;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    internal sealed partial class P4完整
    {
        private const float ChaosDropRadius = 1.5f;

        private static SimPosition InitialPosition(int slot)
            => slot < 2
                ? SimPosition.Ellipse(Scene.Center + new Vector2(0, -5), 1.5f)
                : SimPosition.Ellipse(Scene.Center, 4);

        private void BuildMovement(SimTimeline timeline)
        {
            timeline.At(0, () => MoveAll(InitialPosition, (1.5, 4.5), 9.7), "双 T 在北侧开场");
            Magic(0, 9.59);
            Magic(1, 24.54);
            Magic(2, 39.70);
            timeline.At(56.2, () => MoveAll(PotPosition, (58, 60.9), 61.7), "以艾克斯迪司为北，分开处理生死半场");
            SpreadAndStack(0, 61.7, 70);
            Eyes(0, 73.1, 77.35, 79);

            // 八个钢铁或月环分别锁定每名队员的脚下，集中放在场中后再分开。
            var center = SimPosition.Ellipse(Scene.Center, ChaosDropRadius);
            timeline.At(79.4, () => MoveAll(center, (81.5, 85.1), 91.1), "场中放第一轮钢铁或月环");
            timeline.At(86.1, () =>
            {
                if (FirstChaos == Chaos.Steel)
                    MoveAll(slot => CardinalPosition(slot, 1, false), (88.6, 90.3), 91.1);
            }, "钢铁先向散摊方向出圈，月环留在场中");
            SpreadAndStack(1, 91.1, 95);
            Eyes(1, 96.2, 101.8, 103);
            timeline.At(103.4, () => MoveAll(center, (105, 107.9), 109.6), "场中放第二轮钢铁或月环");
            timeline.At(109.6, () => MoveAll(slot => MagicPosition(slot, 4), (111.5, 113.1), 114.7, straight: true),
                "魔法放出，按钢铁或月环选择冰雷安全区的远近");
            timeline.At(114.7, () => MoveAll(InitialPosition, (117, 120), 127.3), "究极前回到场中");

            void Magic(int round, double cast)
            {
                timeline.At(cast + 0.15, () => MoveAll(slot => MagicPosition(slot, round),
                    (cast + 2, cast + 4.35), cast + 5.2, straight: true), $"第 {round + 1} 次冰雷就近躲避");
            }

            void SpreadAndStack(int round, double start, double hit)
            {
                timeline.At(start, () => MoveAll(slot => CardinalPosition(slot, round, true),
                    (start + 1.5, hit - 1.5), hit + 1.2, straight: true), $"第 {round + 1} 轮东西分散，南北三人分摊");
                timeline.At(hit - 1.1, () =>
                {
                    // 动炸弹提前一个行为更新间隔起跑，按 6 米每秒径向跑 1.2 秒，覆盖判定前完整的 1 秒。
                    foreach (var slot in _bombs[round])
                        if (_keepMoving[slot])
                            Move(slot, Scene.Party[slot].Pos + CardinalDirection(slot, round) * 7.2f,
                                hit + 0.8, hit + 1.2, urgent: true);
                }, $"第 {round + 1} 轮加速度炸弹保持移动");
            }

            void Eyes(int round, double start, double arrive, double hit)
            {
                timeline.At(start, () => MoveAll(slot => EyePosition(slot, round),
                    (start + 2, arrive), hit + 0.4, straight: true), $"第 {round + 1} 轮石化站位");
                timeline.At(hit - 0.35, () => FaceEyes(round), $"第 {round + 1} 轮石化转向");
            }
        }

        // 以外雷中点为北。北侧两条雷之间宽 10 米，冰轴穿过外雷时只剩左右各 45° 的小三角。
        private SimPosition MagicPosition(int slot, int round)
        {
            var northDir8 = _outerBoltDirN4[round] * 2 + 1;
            var small = northDir8 % 4 == _iceDir8[round] % 4;
            var release = round == 4;
            // 前三次取 4–8 米。放出时钢铁取 8–10 米，月环取 2–4 米。
            var (radius, halfWidth) = !release ? (6f, 2f) : SecondChaos == Chaos.Steel ? (9f, 1f) : (3f, 1f);
            if (small)
                return Nearer(Sector(northDir8 + 1.5), Sector(northDir8 - 1.5));

            var north = Sector(northDir8);
            if (release)
                return north;

            var south = SimPosition.Ellipse(Scene.Center - PolarDir8(12.5, northDir8), 2.5f, padding: 0.1f);
            return Nearer(north, south);

            SimPosition Sector(double dir8) => SimPosition.AnnularSector(Scene.Center, radius,
                dir8.DirToRad(8), halfWidth, (small ? 20 : 40).Deg(), padding: 0.1f);

            SimPosition Nearer(SimPosition first, SimPosition second)
            {
                var from = Scene.Party[slot].Pos;
                return Vector2.DistanceSquared(from, first.Midpoint()) < Vector2.DistanceSquared(from, second.Midpoint())
                    ? first : second;
            }
        }

        private SimPosition PotPosition(int slot)
        {
            // 两侧统一避开中线 2 米，覆盖艾克斯迪司在西南时的额外重叠区。
            var center = Scene.Center + PolarDir8(4, _potDir8 + (_goLeft[slot] ? 2 : -2));
            return SimPosition.Rectangle(center, 5, 2, _potDir8.Dir8ToRad(), padding: 0.1f);
        }

        // 双 T 与治疗向东分散、向北分摊，DPS 取反方向（数据源：宝宝椅触发器）。
        private Vector2 CardinalDirection(int slot, int round)
            => (_spreads[round].Contains(slot) ? Vector2.UnitX : -Vector2.UnitY) * (slot < 4 ? 1 : -1);

        private SimPosition CardinalPosition(int slot, int round, bool resolve)
        {
            var direction = CardinalDirection(slot, round);
            // 四组沿各自轴线站在 9 米处。动炸弹从 4 米处外跑，结算时经过队友附近。
            var moving = resolve && _bombs[round].Contains(slot) && _keepMoving[slot];
            var offset = direction * (moving ? 4 : 9);
            // 第二轮向冰扇形的安全侧平移，外跑时也保留 1 米容差。
            if (resolve && round == 1)
                offset += new Vector2(direction.Y, direction.X) * (_iceDir8[3] == 1 ? -1.5f : 1.5f);
            return SimPosition.Ellipse(Scene.Center + offset, 1);
        }

        // 首轮以外雷反向为北，第二轮按场地正北。面对时眼在前，人群在后，背对时相反。
        private SimPosition EyePosition(int slot, int round)
        {
            var eye = _eyes[round].Contains(slot);
            var face = _faceEyes[round];
            var side = slot < 4 ? -1 : 1;
            var offset = eye
                ? new Vector2(side * (face ? 4 : 1), face ? 1 - round : 8)
                : new Vector2(0, face ? 8 : 4);
            if (round == 0)
                offset = offset.RotateDir(_outerBoltDirN4[3] * 2 + 5, 8);
            return SimPosition.Ellipse(Scene.Center + offset, eye ? 0.55f : 1);
        }

        private void FaceEyes(int round)
        {
            var eyes = _eyes[round];
            var first = Scene.Party[eyes[0]].Pos;
            var second = Scene.Party[eyes[1]].Pos;
            foreach (var slot in AllSlots)
            {
                if (slot == Self)
                    continue;
                var actor = Scene.Party[slot];
                var heading = actor.Pos.HeadingTo(first);
                if (slot == eyes[0])
                    heading = actor.Pos.HeadingTo(second);
                else if (slot != eyes[1])
                    heading += heading.RelAngleTo(actor.Pos.HeadingTo(second)) / 2;
                if (!_faceEyes[round])
                    heading += π;
                actor.SuspendBehavior(0.65);
                actor.ActorMove(actor.Pos3D, (float)NormalizeRad(heading), 0);
            }
        }
    }
}
