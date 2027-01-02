using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.Mechanics;
using Simulant.Content.U7b.StatusDefs;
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
    internal sealed partial class P32二运
    {
        // 前四次现身的背向分别是四轮黑洞的相对北，最后一次转向决定末拍直条和随后踩塔的方向。
        private readonly int[] _kefkaDir8 = new int[5];

        private void BuildMagic(SimTimeline timeline)
        {
            timeline.At(17.18, () => EnlargeKefka(0), "凯夫卡放大回中");
            timeline.At(17.26, () => Scene.KefkaP3.PlayTimeline(0x11D4), "凯夫卡登场");
            Turn(0, 23.41, 25.45);
            Turn(1, 53.68, 55.70);
            Turn(2, 81.01, 83.05);
            Turn(3, 117.40, 119.42);
            Turn(4, 138.79, 140.87);

            var first = Slap(0, 27.66, 1);
            var second = Slap(1, 57.98, 2);
            var third = Slap(3, 125.72, 3);
            timeline.At(27.95, () => MoveAll(first, (31.2, 32.9), 36.15), "第一次耳光分摊");

            SimCast command = null;
            timeline.At(56.63, () => command = CastCommand(), "第一次诅咒敕令");
            timeline.At(58.15, () => MoveForCommand(command, second), "卡背预站或直接去耳光分摊点");

            timeline.At(83.73, () => CastCommand(), "第二次诅咒敕令");
            timeline.At(84.15, DodgeBeam, "卡奥斯背后兼顾直条");
            timeline.At(85.32, () => CastBeam(false), "第一次本色出演的我");
            timeline.At(90.38, () => Scene.KefkaP3.SetModelState(7), "凯夫卡变形");
            timeline.At(92.40, () => Scene.KefkaP3.Execute(Actions.本色出演的我_第一次收尾), "第一次本色出演的我收尾");
            timeline.At(93.17, () => Scene.KefkaP3.SetModelState(5), "凯夫卡恢复");

            timeline.At(118.25, () => MoveAll(SimPosition.Ellipse(Center, 3), (120.3, 122.6), 124.4), "第三轮黑洞后归中");
            timeline.At(119.75, () => FaceForImplosion(third[2].Midpoint()), "ST 拉经纬聚爆面向");
            timeline.At(124.19, () => Scene.ExdeathP3.Cast(Actions.白洞).OnHit(WhiteHole), "白洞");
            (Vector2 Center, double Axis) implosion = default;
            timeline.At(124.19, () => implosion = 经纬聚爆.Cast(this, Scene.ChaosP3, Random.Next(2) == 0), "经纬聚爆");
            timeline.At(125.85, () => MoveForImplosion(implosion.Center, implosion.Axis, third), "聚爆与第三次耳光");

            timeline.At(143.08, () => CastBeam(true), "第二次本色出演的我");
            timeline.At(148.13, () => Scene.KefkaP3.SetModelState(7), "凯夫卡变形");

            void Turn(int index, double fade, double appear)
            {
                _kefkaDir8[index] = Random.Next(8);
                var heading = (float)_kefkaDir8[index].Dir8ToRad();
                timeline.At(fade, () => Scene.KefkaP3.PlayTimeline(0x1E3A), "凯夫卡隐去");
                timeline.At(appear, () => Scene.KefkaP3.ActorSetPos(new Vector3(Center, 0), heading), "凯夫卡转向");
                timeline.At(appear + 0.11, () => Scene.KefkaP3.PlayTimeline(0x1E44), "凯夫卡现身");
            }

            SimPosition[] Slap(int index, double start, int round)
            {
                var stack = Random.Next(2) == 0;
                var heading = _kefkaDir8[index].Dir8ToRad();
                var action = stack ? Actions.响亮亮耳光_分摊 : Actions.响亮亮耳光_职能;
                var name = $"第 {round} 次响亮亮耳光";
                timeline.At(start, () => Scene.KefkaP3.Cast(action), name);
                var side = Center + Polar(10, heading + (stack ? -π / 2 : π / 2));
                var hand = (float)NormalizeRad(heading + (stack ? π : 0));
                var delay = new[] { 5.75, 6.31, 7.04 };
                for (var i = 0; i < 3; i++)
                {
                    var origin = side + Polar((i - 1) * 10, heading);
                    timeline.At(start + delay[i], () => Scene.Run(Avoid(name, Actions.响亮亮耳光_侧面, origin, hand,
                        severity: MechanicFailureSeverity.Warning)), $"{name} 第 {i + 1} 圆");
                }
                timeline.At(start + 6.80, () => Scene.NextDummy(Center).Cast(Actions.响亮亮耳光_场中)
                    .OnHit(hit => CheckMagicAvoid(name + "（场中）", hit)), name + "（场中）");
                timeline.At(start + 8.35, () => ResolveSlap(stack, round), name + " 分摊");
                return AllSlots.Select(slot => SlapPoint(slot, heading, stack)).ToArray();
            }
        }

        private void ResolveSlap(bool stack, int round)
        {
            if (stack)
                Resolve("重冲击", Actions.重冲击, AllSlots);
            else
            {
                Resolve("冲击波（坦克）", Actions.冲击波_职能, 0, 1);
                Resolve("冲击波（治疗）", Actions.冲击波_职能, 2, 3);
                Resolve("冲击波（输出）", Actions.冲击波_职能, 4, 5, 6, 7);
            }

            void Resolve(string name, ActionDef action, params int[] group)
            {
                // 每个扇形从对应分摊组中选一个人瞄准，名单取扇形内所有队员。
                var label = $"第 {round} 次耳光 · {name}";
                var candidates = Scene.Snapshot().Alive().Members.Where(member => group.Contains(member.Slot)).ToArray();
                var slot = PickTarget(label, candidates).Slot;
                var check = new AreaCheck(label, action, Center)
                {
                    HeadingAtResolve = snapshot => (float)Center.HeadingTo(snapshot.Get(slot).Position)
                };
                Scene.Run(check.RequireSlots(group).ReportTo(this, slot).FromDummy(Scene));
            }
        }

        private SimCast CastCommand()
        {
            // 起读时朝向一名队员，技能主目标仍是卡奥斯自身。
            var target = PickTarget("诅咒敕令", Scene.Snapshot().Alive().Members);
            var heading = (float)Scene.ChaosP3.Pos.HeadingTo(target.Position);
            Scene.ChaosP3.ActorSetPos(Scene.ChaosP3.Pos3D, heading);
            return Scene.ChaosP3.Cast(Actions.诅咒敕令, heading: heading)
                .OnHit(hit => Scene.Run(new AreaCheck("诅咒敕令", hit).RequireSlots().ReportTo(this)));
        }

        private void CastBeam(bool last)
        {
            var heading = (float)_kefkaDir8[last ? 4 : 2].Dir8ToRad();
            Scene.KefkaP3.Cast(last ? Actions.本色出演的我_第二次 : Actions.本色出演的我_第一次);
            // 木人在场中，百米长直条从身后 50 米开始。
            var origin = new Vector3(Center - Polar(50, heading), 0);
            Scene.NextDummy(Center, heading).Cast(Actions.本色出演的我_直条, heading: heading, omenPosition: origin)
                .OnHit(hit => CheckMagicAvoid("本色出演的我", hit));
        }

        private void CheckMagicAvoid(string name, ActionResult hit)
        {
            var check = new AreaCheck(name, hit) { FailureSeverity = MechanicFailureSeverity.Warning };
            Scene.Run(check.RequireSlots().ReportTo(this));
        }

        private void WhiteHole(ActionResult hit)
        {
            var slots = new List<int>();
            for (var i = 0; i < hit.Hits.Count; i++)
            {
                var member = hit.Hits[i];
                var actor = member.Actor;
                if (actor.Entity.Hp >= actor.Entity.MaxHp)
                    continue;

                // 命中时检查血量，石化和伤害降低按完整受击顺序依次生效。
                slots.Add(member.Slot);
                var delay = 1 + 0.05 * i;
                actor.SetStatus(Statuses.石化.Delay(delay), source: hit.Caster);
                actor.SetStatus(Statuses.伤害降低.Delay(delay), source: hit.Caster);
            }
            if (slots.Count == 0)
                return;

            Report(MechanicError.Rule("白洞", slots, "白洞结算时生命值未回满，石化 3 秒。").WithAttribution(slots));
        }

        private static SimPosition SlapPoint(int slot, double heading, bool stack)
        {
            // 以凯的面向为轴。右侧八人摊，左侧 T、H、D 各一组。
            // 场中圆半径 6 米，近战在圈外 0.5–1.5 米，远程在圈外 1.5–3.5 米。
            // 两侧职能组向中间收 5°，使近端的整个扇环都在侧面三个圆外。
            var melee = slot < 2 || slot == 4 || slot == 5;
            var angle = stack ? 90 : slot < 2 ? -145 : slot < 4 ? -90 : -35;
            return SimPosition.AnnularSector(Center, melee ? 7 : 8.5f, heading + angle.Deg(),
                melee ? 0.5f : 1, (Math.Abs(angle) == 90 ? 5 : 10).Deg());
        }

        private void MoveForCommand(SimCast command, SimPosition[] goals)
        {
            var front = UnitVector(Scene.ChaosP3.Heading);
            foreach (var slot in AllSlots)
            {
                var point = goals[slot].Sample(MovementRandom);
                var depth = Vector2.Dot(point - Scene.ChaosP3.Pos, front);
                if (depth < -0.1f)
                {
                    Move(slot, point, (59.85, 61.23), 66.35, straight: true);
                    continue;
                }

                var behind = point - front * (depth + 1.6f);
                Move(slot, SimPosition.Ellipse(behind, 1), (59.85, 61.23), 61.63, straight: true);
                command.OnHit(_ => Move(slot, point, 63.4, 66.35, urgent: true));
            }
        }

        private void DodgeBeam()
        {
            var back = -UnitVector(Scene.ChaosP3.Heading);
            var side = UnitVector(_kefkaDir8[2].Dir8ToRad() + π / 2);
            if (Vector2.Dot(side, back) < 0)
                side = -side;
            var point = Center + side * 9.5f;
            point += back * Math.Max(0, 1.75f - Vector2.Dot(point - Scene.ChaosP3.Pos, back));
            MoveAll(SimPosition.Ellipse(point, 1.25f), (86.8, 88.35), 90.4, straight: true);
        }

        private void FaceForImplosion(Vector2 goal)
        {
            // 让一条聚爆分界线从卡奥斯脚下穿过治疗分摊点，四种面向中优先朝场内。
            var center = Scene.ChaosP3.Pos;
            var axis = center.HeadingTo(goal) + π / 4;
            var turn = Math.Round(axis.RelAngleTo(center.HeadingTo(Center)) / (π / 2));
            var point = center + Polar(6, axis + turn * π / 2);
            Move(1, SimPosition.Ellipse(point, 0.4f), (121.8, 123.6), 124.3, straight: true);
        }

        private void MoveForImplosion(Vector2 center, double axis, SimPosition[] goals)
        {
            // 以实际锁定的双扇为准，全员在最靠近治疗分摊点的分界线两侧横移。
            var goal = goals[2].Midpoint();
            var index = (int)Math.Round((axis + π / 4).RelAngleTo(center.HeadingTo(goal)) / (π / 2));
            var angle = axis + π / 4 + index * π / 2;
            var along = UnitVector(angle);
            var middle = center + along * Vector2.Dot(goal - center, along);
            var side = UnitVector(angle + (index % 2 == 0 ? π / 2 : -π / 2));
            MoveAll(SimPosition.Ellipse(middle + side * 1.6f, 1), (128.2, 129.4), 130, straight: true);
            Scheduler.ScheduleRelativeToNode(4.15, Cross, "全员横移躲第二对冲击波");

            void Cross()
            {
                foreach (var slot in AllSlots)
                {
                    // 先一起横移过分界。治疗和八人摊尽量直接站进自己的扇环。
                    var target = goals[slot];
                    var point = (target.Heading == goals[2].Heading ? target : goals[2]).Sample(MovementRandom);
                    point -= side * Math.Max(0, Vector2.Dot(point - center, side) + 0.35f);
                    Move(slot, point, (130.85, 131.35), 134.14, straight: true);
                    if (!target.Contains(point))
                        Scheduler.ScheduleRelativeToNode(2.02, () => Move(slot, target, (132.85, 133.74), 134.14,
                            straight: true), "第三次耳光分摊就位");
                }
            }
        }
    }
}
