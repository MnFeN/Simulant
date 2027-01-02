using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.EntityDefs;
using Simulant.Game;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    internal sealed partial class P32二运
    {
        private sealed class HoleRound
        {
            internal int Index;
            internal int InnerDir8;
            internal int MiddleDir16;
            internal double[] Hits;
            // 各拍外层 A、B、C 的预期编号，0 表示无连线。实际目标由连线的转手事件更新。
            internal int[][] Numbers;
            internal Vector2[] Positions;
            internal readonly int[] Targets = { -1, -1, -1 };
            internal readonly SimActor[] Actors = new SimActor[11];
        }

        private void BuildHoles(SimTimeline timeline)
        {
            timeline.At(33.34, () => Scene.ExdeathP3.Cast(Actions.黑洞), "黑洞读条");

            // 四轮内圈在四正和四斜之间交替，中圈相对正点的偏转也逐轮反向。
            var innerDir8 = Random.Next(2);
            var middleDir16 = Random.Next(2) == 0 ? 1 : -1;

            // 每拍按外层三洞的分配顺序记录接线编号，换人时只交接对应的线。
            Add(0, 36.58, new[] { 43.38, 50.49 }, new[] { 1, 0, 0 }, new[] { 0, 1, 2 });
            Add(1, 66.93, new[] { 73.83, 78.94, 83.96 }, new[] { 1, 2, 3 }, new[] { 4, 2, 3 }, new[] { 4, 5, 3 });
            Add(2, 101.34, new[] { 107.93, 113.01, 118.06 }, new[] { 4, 5, 6 }, new[] { 7, 5, 6 }, new[] { 7, 8, 6 });
            Add(3, 134.46, new[] { 141.34, 148.40 }, new[] { 7, 8, 0 }, new[] { 0, 0, 8 });

            void Add(int index, double spawn, double[] hits, params int[][] numbers)
            {
                var round = new HoleRound
                {
                    Index = index,
                    InnerDir8 = innerDir8 ^ (index % 2),
                    MiddleDir16 = index % 2 == 0 ? middleDir16 : -middleDir16,
                    Hits = hits,
                    Numbers = numbers
                };
                var name = $"第 {index + 1} 轮黑洞";
                timeline.At(spawn, () => SpawnHoles(round), name);
                for (var i = 0; i < hits.Length; i++)
                {
                    var beat = i;
                    for (var j = 0; j < 3; j++)
                    {
                        var hole = j;
                        if (numbers[beat][hole] != 0)
                            timeline.At(hits[beat], () => FireWave(round, beat, hole), $"{name}第 {beat + 1} 拍无之波动");
                    }
                    timeline.At(hits[beat], () => EndWave(round, beat), $"{name}第 {beat + 1} 拍结束");
                }
            }
        }

        private void SpawnHoles(HoleRound round)
        {
            round.Positions = HolePositions(round);
            for (var i = 0; i < round.Positions.Length; i++)
            {
                var hole = i;
                var position = round.Positions[hole];
                var spec = Npcs.黑洞.At(position, (float)position.HeadingTo(Center));
                // 初始连线随生成包出现。只有第一、四轮中途才出线的洞另发连线事件。
                if (hole < 3 && round.Numbers[0][hole] != 0)
                {
                    var target = PickTarget("黑洞连线", Scene.Snapshot().Alive().Members);
                    round.Targets[hole] = target.Slot;
                    spec.TetherTargetId = target.Actor.Id;
                    spec.TetherId = 0x54;
                }
                Scene.EntityManager.SpawnNetworkBNpc(spec, actor =>
                {
                    round.Actors[hole] = actor;
                    if (spec.TetherId != 0)
                        EnablePickup(round, hole, actor.GetTether());
                });
            }

            MoveForWave(round, 0);
            var nextHit = new double[8];
            Poll(0.1, () => CheckSparks(round, nextHit), "检查黑洞碰撞", firstDelay: 2.5);
        }

        private void EnablePickup(HoleRound round, int hole, SimTether line)
        {
            line.AllowPickup(TetherEnd.Target, onTransfer: (_, previous, current) =>
                round.Targets[hole] = Scene.Party.IndexOf(current));
        }

        private void FireWave(HoleRound round, int beat, int hole)
        {
            var caster = round.Actors[hole];
            var line = caster.GetTether();
            var snapshot = Scene.Snapshot();
            line.Refresh(snapshot);
            var heading = (float)round.Positions[hole].HeadingTo(snapshot.PositionOf(line.Target));
            // 无之波动不会自动转动黑洞，原地转向与直条判定共用本次接线方向。
            caster.ActorSetPos(caster.Pos3D, heading);
            var hit = caster.Execute(Actions.无之波动, heading: heading, snapshot: snapshot);
            ResolveWave(round.Numbers[beat][hole], hit);
        }

        private void EndWave(HoleRound round, int beat)
        {
            var last = beat + 1 == round.Hits.Length;
            for (var hole = 0; hole < (last ? round.Actors.Length : 3); hole++)
            {
                var actor = round.Actors[hole];
                if (actor == null)
                    continue;

                if (last || round.Numbers[beat + 1][hole] == 0)
                {
                    actor.GetTether()?.Cancel();
                    if (hole < 3)
                        round.Targets[hole] = -1;
                    round.Actors[hole] = null;
                    Scheduler.ScheduleRelativeToNode(1, () =>
                        actor.ActorControl(ActorControlCategory.ActorVisualControl, actor.Id, 1, 0, 100), "黑洞淡出");
                    Scheduler.ScheduleRelativeToNode(2.25, actor.Despawn, "黑洞退场");
                }
                else if (round.Numbers[beat][hole] == 0)
                {
                    var target = PickTarget("黑洞连线", Scene.Snapshot().Alive().Members);
                    round.Targets[hole] = target.Slot;
                    EnablePickup(round, hole, actor.TetherTo(target.Actor, 0x54));
                }
            }
            if (!last)
                MoveForWave(round, beat + 1);
        }

        // 黑洞形成后按半径 2 米检查。仍在洞内的同一人约每 1.1 秒再受一次暗黑火花。
        private bool CheckSparks(HoleRound round, double[] nextHit)
        {
            if (Now >= round.Hits[round.Hits.Length - 1])
                return false;
            foreach (var member in Scene.Snapshot().Members)
            {
                if (Now < nextHit[member.Slot])
                    continue;
                for (var i = 0; i < round.Positions.Length; i++)
                {
                    var position = round.Positions[i];
                    if (round.Actors[i] == null || Vector2.DistanceSquared(member.Position, position) > 4)
                        continue;

                    Scene.NextDummy(position).Execute(Actions.暗黑火花, member.Actor);
                    Report(MechanicError.Boundary($"第 {round.Index + 1} 轮黑洞", member.Slot));
                    nextHit[member.Slot] = Now + 1.1;
                    break;
                }
            }
            return true;
        }
    }
}
