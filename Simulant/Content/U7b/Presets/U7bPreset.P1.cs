using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.EntityDefs;
using Simulant.Content.U7b.StatusDefs;
using Simulant.Core.Entity;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    internal abstract partial class U7bPreset
    {
        protected int[] TrapTargets { get; private set; }
        protected SimActor[] Statues { get; private set; }
        private Dictionary<int, EventObject> _statueParts;

        protected void StartP1(int part, Func<SimTimeline> buildExercise)
        {
            Scene.KefkaP1 = Scene.SpawnEnemy(Npcs.凯夫卡_众神之像, Center, πf);
            Statues = Scene.EntityManager.PrepareNpcs(Enumerable.Range(0, 9)
                .Select(_ => Npcs.众神之像.At(Center)).ToArray());
            _statueParts = StatueObjects.Parts.ToDictionary(spec => (int)spec.Index, Scene.SpawnEObj);
            PositionParty(slot => slot < 2
                ? SimPosition.Ellipse(Center + new Vector2(0, -5), 1.5f)
                : SimPosition.Ellipse(Center, 4), Center);
            StartCombat(Opening, BeginExercise);

            void Opening()
            {
                if (part != 3)
                    SetBgm(part == 1 ? (ushort)20289 : (ushort)20290);
                // 前两段从第一次换 T 后开始，第二次毁荡换回 MT。
                var boss = Scene.KefkaP1;
                boss.SetPartyEnmity(part == 3 ? 100 : 90, part == 3 ? 90 : 100, 30, 30, 50, 50, 50, 50);
                boss.FollowTopEnmity = EnmityFollowMode.FacingOnly;
                Scene.SetCombatTarget(boss);
                // 单练从机制中途开始，进战后补发对应阶段的神像变形。
                var mask = (ushort)(part == 1 ? 2 : part == 2 ? 0x20 : 0x80);
                Scheduler.ScheduleAfter(0.8, () => StatueState(0, mask), "众神之像变形");
            }

            void BeginExercise()
            {
                BeginTimeline();
                PlayFromOrigin(buildExercise());
            }
        }

        protected void P1AutoAttacks(SimTimeline timeline, params double[] times)
        {
            var boss = Scene.KefkaP1;
            foreach (var time in times)
                timeline.At(time, () => boss.Execute(Actions.AutoAttack_通用, boss.GetPartyEnmityOrder()[0]), "凯夫卡普攻");
        }

        protected void LightStatues(SimTimeline timeline, double start, double end, params int[] indices)
        {
            foreach (var index in indices)
            {
                timeline.At(start, () => StatueState(index, 2), "神像发光");
                timeline.At(end, () => StatueState(index, 0x20), "神像熄灭");
            }
        }

        protected void StatueState(int index, ushort mask)
            => Scene.PlayEObjAnimation(_statueParts[index], (ushort)(mask >> 1), mask);

        protected static Vector3 StatuePosition(int index) => StatueObjects.Parts.First(part => part.Index == index).Pos;

        protected SimActor PlaceStatue(int slot, int index)
        {
            var actor = Statues[slot];
            actor.ActorSetPos(StatuePosition(index), 0);
            return actor;
        }

        protected void LinkStatue(int slot, int index)
            => PlaceStatue(slot, index).TetherTo(Scene.Party[slot], 0x2D);

        protected void UnlinkStatue(int slot) => Statues[slot].CancelTether();

        // 单练从本轮剩余时间开始。两组各一名持有者，下一轮只从各自实际被击退的三人中抽选。
        protected void ScheduleTrap(SimTimeline timeline, int round, double at)
        {
            TrapTargets = new[] { Random.Next(4), Random.Next(4, 8) };
            var duration = round == 1 ? 5 : (float)(at - 0.08);
            timeline.At(round == 1 ? at - 5.10 : 0, ApplyTrap, "连环环陷阱点名");
            foreach (var slot in TrapTargets)
                timeline.At(at, () => ResolveTrap(slot, round), "连环环陷阱击退");

            void ApplyTrap()
            {
                foreach (var slot in TrapTargets)
                    Scene.Party[slot].SetStatus(Statuses.连环环陷阱.Duration(duration), source: Scene.KefkaP1);
            }
        }

        // 跟随时只平移扇环，中轴始终沿预定的击退方向。
        protected void MoveToTrap(int holder, SimPosition area, double arrive, double hold,
            Func<Vector2, Vector2[]> exitPath = null, bool followImmediately = false, float maxDistance = 4)
        {
            var source = Scene.Party[holder];
            var heading = area.Pos.HeadingTo(Center);
            var arriveAt = TimelineOrigin + arrive;
            var until = TimelineOrigin + hold;
            if (holder != Self)
                source.MoveForMechanic(area, exitPath?.Invoke(source.Pos), arriveAt, until);

            var halfWidth = (maxDistance - 1) / 2;
            var target = SimPosition.AnnularSector(area.Pos, 1 + halfWidth, heading, halfWidth, 10.Deg());
            foreach (var slot in AllSlots)
            {
                if (slot / 4 != holder / 4 || slot == holder || slot == Self)
                    continue;

                var actor = Scene.Party[slot];
                if (followImmediately)
                    Follow();
                else
                {
                    actor.MoveForMechanic(target, exitPath?.Invoke(actor.Pos), arriveAt, until);
                    Scheduler.Schedule(arriveAt, Follow, "跟随持毒者");
                }

                void Follow() => actor.FollowForMechanic(() => target.WithPosition(TrapCenter()), until);
            }

            Vector2 TrapCenter()
            {
                // 鬼神半场刀后立即跟随。持毒者还在对侧时先往预定位置走，避免向场外追进黑泥。
                var pos = source.Pos;
                return followImmediately && Vector2.Dot(pos - Center, area.Pos - Center) < 0 ? area.Pos : pos;
            }
        }

        private void ResolveTrap(int slot, int round)
        {
            var source = Scene.Party[slot];
            var expected = AllSlots.Where(other => other / 4 == slot / 4 && other != slot).ToArray();
            var check = new AreaCheck($"第 {round} 次连环环陷阱", Actions.连环环陷阱, centerSlot: slot)
            {
                Exclude = source
            }.RequireSlots(expected).ReportTo(this, slot).FromDummy(Scene, source);
            if (round < 3)
                check.Succeeded = Transfer;
            Scene.Run(check);

            void Transfer(CheckResult result)
            {
                var next = result.Participants[Random.Next(result.Participants.Count)].Actor;
                next.SetStatus(Statuses.连环环陷阱.Duration(round == 1 ? 68 : 49).Delay(0.63), source: Scene.KefkaP1);
            }
        }
    }
}
