using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.StatusDefs;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7b.Presets
{
    internal sealed partial class P32二运
    {
        // 原始点名按无泥土 TH、无泥土 D、泥土排列，组内接线顺序另按优先级计算。
        private static readonly Target[] SoilSlots =
        {
            Target.FirstClean, Target.FirstClean, Target.FirstMud,
            Target.SecondClean, Target.SecondClean, Target.SecondMud,
            Target.Third, Target.Third
        };
        private static readonly MarkerType[] SoilMarkers =
        {
            MarkerType.Attack1, MarkerType.Attack2, MarkerType.Attack3,
            MarkerType.Bind1, MarkerType.Bind2, MarkerType.Bind3, MarkerType.Stop1, MarkerType.Stop2
        };
        private static readonly StatusDef[] SoilTargets = { Statuses.第一目标, Statuses.第二目标, Statuses.第三目标 };
        private static readonly float[] SoilSeconds = { 72, 106, 139 };
        private int[] _order;

        private void BuildSoil(SimTimeline timeline)
        {
            // 短、中各有一人带泥土，合计 1H1D。每组其余两人各为 1TH 和 1D。
            int[] soil;
            int mudDps;
            do
            {
                var healers = Random.Shuffled(2, 3);
                var th = Random.Shuffled(0, 1, healers[0]);
                var dps = Random.Shuffled(4, 5, 6, 7);
                mudDps = dps[3];
                var mud = Random.Shuffled(healers[1], mudDps);
                soil = new[] { th[0], dps[0], mud[0], th[1], dps[1], mud[1], th[2], dps[2] };
            }
            while (SelfTarget != Target.Random && SoilSlots[Array.IndexOf(soil, Self)] != SelfTarget);

            // 固定式按组内的无泥土 TH、无泥土 D、泥土取名次。
            // 职能优先级按 MT、ST、H1、H2、D1–D4 取名次，泥土也参与排序。
            _order = Enumerable.Range(0, soil.Length)
                .OrderBy(i => i / 3)
                .ThenBy(i => Priority[Priority.Length == 3 ? i % 3 : soil[i]])
                .Select(i => soil[i]).ToArray();

            timeline.At(12.22, () => Scene.ChaosP3.Cast(Actions.地震_卡), "地震");
            timeline.At(12.22, () => Scene.NextDummy(Center).Cast(Actions.地震_血量归一).OnHit(ReduceHp), "地震血量归一");
            timeline.At(19.56, () => ApplySoil(soil), "混沌之土与泥土");

            // 先奶满治疗，留带泥土的输出到第二次。玩家提前奶满时仍按实际回满时刻解除。
            timeline.At(22.61, () =>
            {
                foreach (var slot in AllSlots)
                    if (slot != mudDps)
                        Heal(Scene.Party[slot]);
            }, "奶满治疗的死宣");
            timeline.At(27.58, () => Heal(Scene.Party[mudDps]), "奶满输出的死宣");

            if (AutoMarkByPriority)
                timeline.At(151.20, () =>
                {
                    foreach (var marker in SoilMarkers)
                        Scene.ClearMark(marker);
                }, "清除接线标记");
            timeline.At(152.17, () =>
            {
                foreach (var actor in Scene.Party)
                    actor.RemoveStatus(Statuses.无之腐蚀);
            }, "解除无之腐蚀");
        }

        private void ReduceHp(ActionResult hit)
        {
            Scheduler.ScheduleRelativeToNode(2.1, () =>
            {
                foreach (var actor in hit.HitActors)
                    actor.SetHp(1);
            }, "地震降至 1 HP");
        }

        private void ApplySoil(int[] soil)
        {
            for (var i = 0; i < soil.Length; i++)
            {
                var actor = Scene.Party[soil[i]];
                if (SoilSlots[i] == Target.FirstMud || SoilSlots[i] == Target.SecondMud)
                {
                    actor.SetStatus(Statuses.泥土);
                    Poll(0.1, () => CheckMud(actor), "泥土回满检查");
                }
                actor.SetStatus(Statuses.混沌之土.Duration(SoilSeconds[i / 3]));
                actor.SetStatus(SoilTargets[i / 3]);
            }
            if (AutoMarkByPriority)
                Scene.MarkParty(_order.Select((slot, i) => (Scene.Party[slot], SoilMarkers[i])).ToArray());
        }

        private static void Heal(SimActor actor) => actor.SetHp(actor.Entity.MaxHp);

        private bool CheckMud(SimActor actor)
        {
            if (actor.Entity.Hp < actor.Entity.MaxHp)
                return true;
            actor.RemoveStatus(Statuses.泥土);
            ScheduleQuake(actor);
            return false;
        }

        private void ResolveWave(int number, ActionResult hit)
        {
            var slot = _order[number - 1];
            var check = new AreaCheck($"无之波动 · {number} 号", hit)
            {
                Rule = hits => hits.Any(member => member.Actor.HasStatus(Statuses.无之腐蚀) &&
                    !member.Actor.HasStatus(Statuses.混沌之土)) ? "无之腐蚀期间再次受击需要混沌之土。" : null
            };
            Scene.Run(check.RequireSlots(slot).ReportTo(this, slot));

            // 同一人跨轮累计。第三击消土并降至 1 HP，保留无之腐蚀。
            foreach (var member in hit.Hits)
            {
                var actor = member.Actor;
                if (actor.HasStatus(Statuses.无之腐蚀))
                {
                    if (actor.HasStatus(Statuses.混沌之土))
                        Scheduler.ScheduleRelativeToNode(0.5, () => ConsumeSoil(member), "无之波动消土");
                }
                else if (actor.HasStatus(Statuses.无之侵蚀))
                {
                    actor.RemoveStatus(Statuses.无之侵蚀);
                    actor.SetStatus(Statuses.无之腐蚀, source: hit.Caster);
                }
                else
                    actor.SetStatus(Statuses.无之侵蚀, source: hit.Caster);
            }
        }

        private void ConsumeSoil(PartyMemberSnapshot member)
        {
            var actor = member.Actor;
            actor.SetHp(1);
            actor.RemoveStatus(Statuses.混沌之土);
            actor.RemoveStatus(SoilTargets[Array.IndexOf(_order, member.Slot) / 3]);
            ScheduleQuake(actor);
            Scheduler.ScheduleRelativeToNode(2, () => Heal(actor), "消土后奶满");
        }

        private void ScheduleQuake(SimActor actor)
        {
            const string name = "消土地震";
            Scheduler.ScheduleRelativeToNode(1.03, Quake, name);

            void Quake()
            {
                var check = new AreaCheck(name, Actions.地震_消土, new Vector2(100, 104))
                {
                    Exclude = actor,
                    Rule = hits => hits.Any(member => member.Actor.HasStatus(Statuses.土属性耐性大幅降低))
                        ? "两次消土间隔过短，土属性耐性大幅降低期间再次命中地震。" : null
                };
                var slot = Scene.Party.IndexOf(actor);
                Scene.Run(check.RequireSlots(AllSlots.Where(i => i != slot).ToArray()).ReportTo(this, slot).FromDummy(Scene));
            }
        }
    }
}
