using Simulant.Content.U7b.ActionDefs;
using Simulant.Core.Environment;
using Simulant.Simulation.Geometry;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(5.5)]
    internal sealed class P55遗弃末世 : U7bPreset
    {
        public override string Name => "P5-5 遗弃末世（软狂暴）";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 23);
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option()
        };

        private const int StartDir8 = 3;

        // 每段最多跨 30° + 2 × 8°，弦到场心至少 8.8 cos(23°) = 8.10
        private static SimPosition StackArea(int dir8, int clockwiseDegrees = 0)
            => SimPosition.AnnularSector(Center, 9.6f, dir8.Dir8ToRad() - clockwiseDegrees.Deg(), 0.8f, 8.Deg());

        protected override int HelperCount => 4;

        protected override SimTimeline BuildExercise()
        {
            var timeline = Build(this);
            timeline.At(43, Complete, "遗弃末世结束");
            return timeline;
        }

        internal static SimTimeline Build(U7bPreset preset, bool completePhase = false)
        {
            var scene = preset.Scene;
            var timeline = new SimTimeline();
            var center = (Slot: 0x14u, Pos: Center);

            // 地板槽位从东、东南分别逆时针排列。斜点横纵坐标各偏移一格。
            const double spacing = 13.5;
            var diagonalRadius = spacing * System.Math.Sqrt(2);
            var cardinals = Enumerable.Range(0, 4)
                .Select(i => (Slot: 0x15u + (uint)i, Pos: Center + PolarDir4(spacing, i - 1))).ToArray();
            var diagonals = Enumerable.Range(0, 4)
                .Select(i => (Slot: 0x19u + (uint)i, Pos: Center + PolarDirN4(diagonalRadius, i - 2))).ToArray();
            const double interval = 8.16;
            const int roundCount = 4;
            // 整场只抽一次，50% 概率从第 2～4 轮中选一轮抢跑。轮次下标从 0 开始，-1 表示全程无人抢跑。
            var falseStartRound = preset.Random.Next(2) == 0 ? preset.Random.Next(1, roundCount) : -1;
            var teammates = AllSlots.Where(slot => slot != preset.Self);
            var holes = new List<Vector2>();
            var holeArea = Actions.遗弃末地.Area;
            // 每轮分摊后保持站位，直到收到下一条移动指令或阶段结束。
            var holdUntil = completePhase ? 64.62 : 43;
            float stackHeading = 0;

            timeline.At(0, () =>
            {
                scene.Kefka.BeginCast(Actions.遗弃末世_读条);
                stackHeading = scene.Kefka.Heading;
                preset.MoveAll(StackArea(StartDir8), 4.5, 10.05);
            }, "遗弃末世读条与集合");
            timeline.At(9.99, () => scene.Kefka.Execute(Actions.遗弃末世_读条), "遗弃末世首次全屏");
            for (var i = 0; i < roundCount; i++)
            {
                var round = i;
                var name = $"遗弃末世第 {round + 1} 轮";
                (uint Slot, Vector2 Pos) first = default, second = default;
                Vector2 baitPosition = default;

                var fromDir8 = StartDir8 - 2 * round;
                var dir8 = fromDir8 - 2;
                var target = preset.Random.Next(8);
                var appear = 10.04 + i * interval;
                var hit = appear + 5;

                // 故意选几个人随机一轮抢跑：从 MT、ST、D1、D2、D3 中排除本机，再随机选 1～3 名模拟队员。
                var runners = round == falseStartRound
                    ? preset.Random.Shuffled(0, 1, 4, 5, 6).Where(slot => slot != preset.Self)
                        .Take(preset.Random.Next(1, 4)).ToArray()
                    : Array.Empty<int>();

                // 上一轮分摊在 hit - interval + 0.01 秒结算。再过 0.25 秒，抢跑者立即沿本轮路线前往下一集合区。
                // 本机此时应留在上一集合区等黄圈锁定，跟着抢跑会把黄圈放在队伍前进的路线上。
                if (runners.Length > 0)
                    timeline.At(hit - interval + 0.26, () => MoveToStack(runners, urgent: true), name + "抢跑");
                timeline.At(appear - 0.06, () =>
                {
                    preset.Icon(target, 0xA1);
                    if (round == roundCount - 1)
                        preset.AllowBossOffCenter = true;

                    // 点名时间不变。只给其余队员下达普通移动指令，避免抢跑者折回第一个转折点。
                    MoveToStack(teammates.Except(runners), urgent: false);
                }, name + "分摊点名");
                timeline.At(appear, CastGround, name + "地面预兆");
                timeline.At(appear + 1.92, () => scene.PlayMapEffect((uint)(0x1D + round), 0x20, 0x10), "瓦砾之塔变色");
                timeline.At(hit + 0.01, ResolveGround, name + "地面与分摊结算");
                timeline.At(hit + 0.60, () =>
                {
                    scene.PlayMapEffect(first.Slot, 0x20, 0x10);
                    scene.PlayMapEffect(second.Slot, 0x20, 0x10);
                    holes.Add(first.Pos);
                    holes.Add(second.Pos);
                }, "紫圈变为黑洞");
                if (round + 1 < roundCount)
                    timeline.At(hit + 3.1, () => scene.Kefka.Execute(Actions.遗弃末世_追加全屏), "遗弃末世追加全屏");

                void MoveToStack(IEnumerable<int> slots, bool urgent)
                {
                    var firstTurn = StackArea(fromDir8, 30);
                    var secondTurn = StackArea(fromDir8, 60);
                    var destination = StackArea(dir8);
                    var origin = preset.TimelineOrigin;
                    foreach (var slot in slots)
                    {
                        var via = new[] { firstTurn.Sample(preset.Random), secondTurn.Sample(preset.Random) };
                        scene.Party[slot].MoveForMechanic(destination, via, origin + hit - 0.2, origin + holdUntil, urgent: urgent);
                    }
                }

                void CastGround()
                {
                    // 预兆出现时锁定本机脚下的黄圈，紫圈按同一判定位置从未陷落的地板中选点。
                    baitPosition = scene.Party[preset.Self].JudgementPosition;
                    var remaining = (round < 2 ? diagonals : cardinals)
                        .Where(point => !holes.Contains(point.Pos))
                        .OrderBy(point => Vector2.DistanceSquared(baitPosition, point.Pos)).ToArray();
                    switch (round)
                    {
                        case 0:
                            (first, second) = (center, remaining[0]);
                            break;
                        case 1:
                            (first, second) = (remaining[0], remaining[preset.Random.Next(1, remaining.Length)]);
                            break;
                        case 2:
                            (first, second) = (remaining[0], diagonals.Single(point => !holes.Contains(point.Pos)));
                            break;
                        default:
                            (first, second) = (remaining[0], remaining.Last());
                            break;
                    }

                    scene.NextDummy(first.Pos).BeginCast(Actions.遗弃末地);
                    scene.NextDummy(second.Pos).BeginCast(Actions.遗弃末地);
                    scene.NextDummy(baitPosition).BeginCast(Actions.遗弃末世_橙圈);
                }

                void ResolveGround()
                {
                    scene.Run(new[]
                    {
                        preset.Avoid(name + "／遗弃末地（紫圈）", Actions.遗弃末地, first.Pos),
                        preset.Avoid(name + "／遗弃末地（紫圈）", Actions.遗弃末地, second.Pos),
                        preset.Avoid(name + "／遗弃末世（黄圈）", Actions.遗弃末世_橙圈, baitPosition),
                        preset.Targeted(name + "／遗弃末狱（分摊）", Actions.遗弃末狱, target, AllSlots, heading: stackHeading)
                    });
                }
            }
            timeline.At(15.75, () => preset.Poll(0.15, CheckHoles, "检查持续黑洞"), "开始检查持续黑洞");
            if (completePhase)
            {
                timeline.At(45.47, () =>
                {
                    for (uint slot = 0x1D; slot <= 0x20; slot++)
                        scene.PlayMapEffect(slot, 8, 4);
                    scene.PlayMapEffect(0x21, 0x10, 8);
                }, "软狂暴瓦砾之塔切换至最终演出");
            }
            return timeline;

            bool CheckHoles()
            {
                var snapshot = scene.Snapshot();
                var fallen = snapshot.Members.Where(member => holes.Any(hole => holeArea.Contains(member.Position, hole, 0)))
                    .Select(member => member.Slot).ToArray();
                if (fallen.Length > 0)
                    preset.Fail(MechanicError.Rule("遗弃末世／黑洞", fallen, "角色进入已形成的黑洞。").WithAttribution(fallen));
                return true;
            }
        }
    }
}
