using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.EntityDefs;
using Simulant.Content.U7b.StatusDefs;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    internal abstract partial class U7bPreset
    {
        protected int[] TrapTargets { get; private set; } = Array.Empty<int>();

        protected void StartP1(int part, Func<SimTimeline> buildExercise)
        {
            Scene.PrepareP1(Center, πf);
            PositionParty(P1PartyPosition, Center);
            StartCombat(Opening, BeginExercise);

            void Opening()
            {
                if (part != 3)
                    SetBgm(part == 1 ? (ushort)20289 : (ushort)20290);
                // 前两段从第一次换 T 后开始，第二次毁荡换回 MT。
                StartKefkaP1(part == 3 ? 0 : 1, EnmityFollowMode.FacingOnly);
                StatueState(0, (ushort)(part == 1 ? 2 : part == 2 ? 0x20 : 0x80));
            }

            void BeginExercise()
            {
                BeginTimeline();
                PlayFromOrigin(buildExercise());
            }
        }

        protected static SimPosition P1TankPosition => SimPosition.Ellipse(Center + new Vector2(0, -5), 1.5f);
        protected static SimPosition P1PartyPosition(int slot) => slot < 2 ? P1TankPosition : SimPosition.Ellipse(Center, 4);

        protected void StartKefkaP1(int tank, EnmityFollowMode follow)
        {
            var boss = Scene.KefkaP1;
            boss.SetPartyEnmity(tank == 0 ? 100 : 90, tank == 0 ? 90 : 100, 30, 30, 50, 50, 50, 50);
            boss.FollowTopEnmity = follow;
        }

        protected void P1AutoAttacks(SimTimeline timeline, params double[] times)
        {
            var boss = Scene.KefkaP1;
            foreach (var time in times)
                timeline.At(time, () => boss.Execute(Actions.AutoAttack_通用, boss.GetPartyEnmityOrder()[0]), "凯夫卡普攻");
        }

        protected void ProvokeIfNeeded(int tank)
        {
            var boss = Scene.KefkaP1;
            if (tank != Self && boss.GetPartyEnmityOrder()[0] != Scene.Party[tank])
                Scene.Party[tank].Provoke(boss);
        }

        protected int CheckTank(string name, int expected)
        {
            var actual = Scene.Party.IndexOf(Scene.KefkaP1.GetPartyEnmityOrder()[0]);
            if (actual != expected)
                Report(MechanicError.Fixed(name, new[] { expected }, new[] { actual }, "一仇与指定的坦克不符。"));
            return actual;
        }

        protected void AddCleave(SimTimeline timeline, double at, double autoAt, int tank, int nextTank)
        {
            var boss = Scene.KefkaP1;
            var target = 0;
            var swap = 0;
            timeline.At(at, () =>
            {
                target = CheckTank("恶狠狠毁荡点名", tank);
                swap = target == 0 ? 1 : 0;
                Icon(target, 0xDA);
                boss.BeginCast(Actions.恶狠狠毁荡, Scene.Party[target]);
            }, "恶狠狠毁荡锁定一仇");
            timeline.At(at + 0.5 + 1.5 * MovementRandom.NextDouble(), () => ProvokeIfNeeded(swap), "毁荡读条中换 T");
            timeline.At(at + 5.10, () => Hit(Actions.恶狠狠毁荡, "恶狠狠毁荡"), "恶狠狠毁荡");
            timeline.At(autoAt, () =>
            {
                var current = CheckTank("恶狠狠毁荡首击后普攻", swap);
                boss.Execute(Actions.AutoAttack_通用, Scene.Party[current]);
            }, "检查毁荡换 T");
            timeline.At(at + 8.20, () => Hit(Actions.恶狠狠毁荡_二段, "恶狠狠毁荡追击"), "恶狠狠毁荡追击");
            timeline.At(at + 8.70, () => ProvokeIfNeeded(nextTank), "毁荡后检查超驱动一仇");

            // 两击均朝起读时的一仇，第二击随原目标转向，不跟随换仇。
            void Hit(ActionDef action, string name)
            {
                var snapshot = Scene.Snapshot();
                var heading = (float)boss.Pos.HeadingTo(snapshot.Get(target).Position);
                boss.FaceNetwork(heading);
                var hit = boss.Execute(action, heading: heading, snapshot: snapshot);
                Scene.Run(new AreaCheck(name, hit).RequireSlots(target).ReportTo(this, target));
            }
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
            => Scene.PlayEObjAnimation(Scene.StatuePartsP1[index], (ushort)(mask >> 1), mask);

        protected static Vector3 StatuePosition(int index) => StatueObjects.Parts.First(part => part.Index == index).Pos;

        protected SimActor PlaceStatue(int slot, int index)
        {
            var actor = Scene.StatuesP1[slot];
            actor.ActorSetPos(StatuePosition(index), 0);
            return actor;
        }

        protected void LinkStatue(int slot, int index)
            => PlaceStatue(slot, index).TetherTo(Scene.Party[slot], 0x2D);

        protected void UnlinkStatue(int slot) => Scene.StatuesP1[slot].CancelTether();

        protected void ApplyTrap(float duration)
        {
            var alive = Scene.Snapshot().Alive().Members;
            var th = PickTarget("连环环陷阱 TH", alive.Where(member => member.Slot < 4).ToArray());
            var dps = PickTarget("连环环陷阱 DPS", alive.Where(member => member.Slot >= 4).ToArray());
            foreach (var target in new[] { th, dps })
                target.Actor.SetStatus(Statuses.连环环陷阱.Duration(duration), source: Scene.KefkaP1);
        }

        protected void ScheduleTrap(SimTimeline timeline, int round, double at)
        {
            // 后两轮从场上读取上一轮传出的毒。本轮击退后仍按原持毒者分配踩泥和睡眠站位。
            timeline.At(round == 1 ? at - 5.10 : 0, () =>
            {
                if (round == 1)
                    ApplyTrap(5);
                TrapTargets = AllSlots.Where(slot => Scene.Party[slot].HasStatus(Statuses.连环环陷阱)).ToArray();
            }, "确定连环环陷阱持有者");
            // 后两轮显示 68、49 秒，实际在击退前约 0.08 秒解除。
            if (round > 1)
                timeline.At(at - 0.08, () =>
                {
                    foreach (var holder in TrapTargets)
                        Scene.Party[holder].RemoveStatus(Statuses.连环环陷阱, Scene.KefkaP1);
                }, "解除连环环陷阱");
            timeline.At(at, () => ResolveTrap(TrapTargets[0], round), "连环环陷阱击退 TH");
            timeline.At(at, () => ResolveTrap(TrapTargets[1], round), "连环环陷阱击退 DPS");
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
                var next = PickTarget($"第 {round} 次连环环陷阱传递", result.Participants.Where(member => member.IsAlive).ToArray());
                next.Actor.SetStatus(Statuses.连环环陷阱.Duration(round == 1 ? 68 : 49).Delay(0.63), source: Scene.KefkaP1);
            }
        }
    }
}
