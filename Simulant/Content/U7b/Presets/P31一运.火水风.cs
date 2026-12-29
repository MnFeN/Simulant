using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.StatusDefs;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Runtime.PlayerActions;
using Simulant.Simulation.Timeline;
using System;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U7b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    internal sealed partial class P31一运
    {
        private void AssignElements()
        {
            // TH 和 DPS 各一火一水，剩下两人各一顺一逆。火水点名的风独立随机。
            for (var group = 0; group < 2; group++)
            {
                var pool = Enumerable.Range(group * 4, 4).ToArray();
                var selfIndex = SelfElement == Element.Fire ? 0 : SelfElement == Element.Water ? 1 : SelfWind == Wind.Forward ? 2 : 3;
                var slots = Self / 4 == group
                    ? AssignmentRandom.EqualDraw(pool, Random, selfIndex, slot => slot == Self)
                    : Random.Shuffled(pool);
                _elements[slots[0]] = Element.Fire;
                _elements[slots[1]] = Element.Water;
                _elements[slots[2]] = Element.Free;
                _elements[slots[3]] = Element.Free;
                _reverse[slots[0]] = Random.Next(2) == 0;
                _reverse[slots[1]] = Random.Next(2) == 0;
                _reverse[slots[3]] = true;
            }
            _reverse[Self] = SelfWind == Wind.Reverse;
        }

        private void ApplyElements(ActionResult hit)
        {
            foreach (var member in hit.Hits)
            {
                var slot = member.Slot;
                if (_elements[slot] != Element.Free)
                {
                    var fire = _elements[slot] == Element.Fire;
                    var status = fire ? Statuses.混沌之炎_P3 : Statuses.混沌之水_P3;
                    var seconds = fire == (First == Order.FireFirst) ? 19 : 46;
                    member.Actor.SetStatus(status.Duration(seconds).OnExpire(actor => ResolveElement(actor, fire)));
                }
                var wind = _reverse[slot] ? Statuses.混沌之逆风 : Statuses.混沌之风;
                member.Actor.SetStatus(wind.OnExpire(ResolveWind));
            }
        }

        private void AddCircles(SimTimeline timeline)
        {
            _fireDirN4 = Random.Next(4);
            var fireFirst = First == Order.FireFirst;
            Circle(0, _fireDirN4, fireFirst ? 49.3 : 76.3);
            Circle(1, (_fireDirN4 + 2) % 4, fireFirst ? 76.3 : 49.3);
            var windDirN4 = (_fireDirN4 + (Random.Next(2) == 0 ? 1 : 3)) % 4;
            Circle(2, windDirN4, 97.3);
            timeline.At(49.4, () => ResolveCircle(fireFirst), "第一轮法阵选取最近两人");
            timeline.At(76.4, () => ResolveCircle(!fireFirst), "第二轮法阵选取最近两人");
            timeline.At(97.65, () => Tornadoes(Center + PolarDirN4(14, windDirN4)), "龙卷风分摊");

            void Circle(byte index, int dirN4, double fade)
            {
                EventObject circle = null;
                timeline.At(29.70, () => circle = Scene.SpawnEObj(new EventObjectSpawnSpec
                {
                    Index = index,
                    BaseId = 2015290u + index,
                    LayoutId = (uint)(12327016 - dirN4),
                    Pos = new Vector3(Center + PolarDirN4(14, dirN4), 0),
                    Heading = (float)NormalizeRad(dirN4.DirN4ToRad() + π),
                    Arg = 0x410003u + ((uint)index << 16)
                }), "火水风法阵出现");
                timeline.At(fade, () => circle.ActorControl(ActorControlCategory.ActorVisualControl, circle.Id, 1, 0, 100),
                    "法阵淡出");
                timeline.At(fade + 1.2, () => Scene.RemoveEObj(circle), "法阵消失");
            }
        }

        private void ResolveElement(SimActor target, bool fire)
        {
            var slot = Scene.Party.IndexOf(target);
            if (fire)
                CheckElement("混沌之炎", Actions.混沌之炎_点名钢铁, slot, target.Pos, slot);
            else
                CheckElement("混沌之水", Actions.混沌之水_点名月环, slot, target.Pos);
        }

        private void ResolveCircle(bool fire)
        {
            var center = Center + PolarDirN4(fire ? 14 : -14, _fireDirN4);
            var targets = Scene.Snapshot().Nearest(center, 2);
            if (!fire)
            {
                var expected = AllSlots.Where(slot => _elements[slot] == Element.Fire).ToArray();
                var actual = targets.Select(target => target.Slot).ToArray();
                if (!actual.OrderBy(i => i).SequenceEqual(expected))
                    Report(MechanicError.Fixed("海啸引导", expected, actual, "逃课火由两名火点名站在离水法阵最近的位置。"));
            }
            foreach (var target in targets)
            {
                if (fire)
                    CheckElement("烈焰", Actions.烈焰_近引导月环, target.Slot, center);
                else
                    CheckElement("海啸", Actions.海啸_近引导钢铁, target.Slot, center, target.Slot);
            }
        }

        private void CheckElement(string name, ActionDef action, int slot, Vector2 source, params int[] expected)
        {
            var check = new AreaCheck(name, action, centerSlot: slot);
            Scene.Run(check.RequireSlots(expected).ReportTo(this, slot).FromDummy(Scene, Scene.Party[slot], source));
        }

        private void CastSteel()
        {
            _exdeath.TetherTo(_statue, 0x40);
            var steel = Actions.暴雷_钢铁;
            steel.Area = ActionArea.FromAction(steel.Id, _exdeath.Entity.HitboxRadius);
            _exdeath.Cast(steel).OnHit(hit =>
            {
                _exdeath.CancelTether();
                Scene.Run(new AreaCheck("暴雷（钢铁）", hit).RequireSlots().ReportTo(this));
            });
        }

        private void CastImplosion()
        {
            var longitudinal = Random.Next(2) == 0;
            var center = _chaos.Pos;
            var axis = _chaos.Heading + (longitudinal ? 0 : π / 2);
            _chaos.Cast(longitudinal ? Actions.经度聚爆 : Actions.纬度聚爆);
            var timeline = new SimTimeline();
            timeline.At(5.67, () => Pair(axis, "聚爆第一轮"), "第一对冲击波");
            timeline.At(7.70, () => Pair(axis + π / 2, "聚爆第二轮"), "第二对冲击波");
            Play(timeline);
            MoveForImplosion(center, axis);

            void Pair(double angle, string name)
            {
                Scene.Run(Avoid(name, Actions.聚爆_扇形判定, center, (float)NormalizeRad(angle)));
                Scene.Run(Avoid(name, Actions.聚爆_扇形判定, center, (float)NormalizeRad(angle + π)));
            }
        }

        private void Jump()
        {
            var farthest = Scene.Snapshot().Nearest(_chaos.Pos, 8).Last();
            if (farthest.Slot != 6)
                Report(MechanicError.Bait("本影爆碎", new[] { 6 }, new[] { farthest.Slot }, 6, farthest.Slot,
                    reason: "由 D3 在水侧引导离卡奥斯最远的落点。"));
            var landing = new Vector3(farthest.Position, 0);
            var heading = (float)_chaos.Pos.HeadingTo(farthest.Position);
            _chaos.CastUntargeted(Actions.本影爆碎, landing, heading);
            Scheduler.ScheduleRelativeToNode(6.55, () => _chaos.ActorMove(landing, heading, 0), "本影爆碎落地");
        }

        private void VacuumWave(ActionResult hit)
        {
            Scheduler.ScheduleRelativeToNode(0.75, CheckFacing, "真空波检查顺逆风面向");

            void CheckFacing()
            {
                foreach (var member in hit.Hits)
                {
                    var actor = member.Actor;
                    var reverse = _reverse[member.Slot];
                    var expected = reverse ? Positional.Front : Positional.Back;
                    var facing = member.Slot == Self
                        ? PlayerActionRules.GetPositional(hit.Center, actor.JudgementPosition, actor.JudgementHeading)
                        : expected;
                    var side = facing == Positional.Side;
                    if (facing != expected)
                    {
                        var slots = new[] { member.Slot };
                        var rule = reverse ? "逆风需面对艾克斯迪司。" : "顺风需背对艾克斯迪司。";
                        var result = side ? "侧身击退 20 米，风状态保留。" : "方向相反，击退 40 米。";
                        Report(MechanicError.Rule("真空波", slots, rule + result).WithAttribution(slots));
                    }

                    // 真空波没有 0x1F 效果。结算约 0.98 秒后从艾向外击退，三档速度均为每秒 40 米。
                    var distance = facing == expected ? 10 : side ? 20 : 40;
                    var effect = KnockbackEffect.Radial(hit.Center, distance, distance / 40f);
                    SimKnockback.Resolve(Scheduler, new[] { actor }, effect, Scheduler.ElapsedSeconds + 0.23, ignoreImmunity: true,
                        beforeMovement: side ? (Action)null : () => actor.RemoveStatus(reverse ? Statuses.混沌之逆风 : Statuses.混沌之风));
                }
            }
        }

        private void ResolveWind(SimActor holder)
        {
            Scene.NextDummy(holder.Pos).Execute(Actions.混沌之风_即死, holder);
            var slots = new[] { Scene.Party.IndexOf(holder) };
            Fail(MechanicError.Rule("混沌之风", slots, "风状态自然到期，持有者受到致命伤害。")
                .WithAttribution(slots, "自身在真空波判定时侧对艾克斯迪司，未能消风"));
        }

        private void Tornadoes(Vector2 source)
        {
            // 龙卷风原本是两人分摊。这里简化为八人集合用坦克 LB3 硬吃，不模拟两人分组和伤害分摊。
            // 八发分别结算，分摊不足八人只警告一次，坦克 LB3 未覆盖全队才判团灭。
            MechanicError warning = null;
            foreach (var slot in AllSlots)
            {
                var hit = Scene.NextDummy(source).Execute(Actions.龙卷风_近引导分摊, Scene.Party[slot]);
                if (hit.Hits.Count < AllSlots.Length && warning == null)
                    warning = MechanicError.Targeted("龙卷风分摊", AllSlots, hit.Hits.Select(member => member.Slot), slot);
            }
            if (warning != null)
                Report(warning);
            if (!Scene.EntityManager.TankLimitBreakActive)
                Fail(MechanicError.Rule("龙卷风", AllSlots, "分摊结算时坦克 LB3 未覆盖全队。"));
        }
    }
}
