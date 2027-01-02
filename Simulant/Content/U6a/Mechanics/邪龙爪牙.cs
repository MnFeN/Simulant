using Simulant.Content.U6a.ActionDefs;
using Simulant.Content.U6a.EntityDefs;
using Simulant.Content.U6a.Presets;
using Simulant.Content.U6a.StatusDefs;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation;
using System.Linq;
using System;

namespace Simulant.Content.U6a.Mechanics
{
    internal static class 邪龙爪牙
    {
        // 八次大球受击和八次幻象冲合计 72%，普通输出曲线只计其余部分。
        private const uint LargeOrbPercent = 4;
        private const uint DivePercent = 5;
        internal static uint LeftEyeMechanicHp => Npcs.邪龙左眼.MaxHp * 8 * (LargeOrbPercent + DivePercent) / 100;

        /// <summary>每颗接触引爆的龙珠结算一次。以本次实际受击者的爪牙状态结算两眼血量。</summary>
        internal static void ResolveOrb(U6aPreset preset, SimActor leftEye, SimActor rightEye, ActionResult hit, bool large)
        {
            var gold = hit.Action.Id == Actions.核爆灾祸_接触.Id;
            DamageLeftEye(leftEye, hit, large ? LargeOrbPercent : 1);

            // 蓝牙误吃大金球、大蓝球分别为右眼回复 15%、30%。小球的错色回复量未确定。
            if (large && hit.HitActors.Any(actor => actor.HasStatus(Statuses.邪龙之牙)))
                rightEye.Heal(rightEye.Entity.MaxHp * (gold ? 15u : 30u) / 100);

            if (gold && !large)
                preset.Report(MechanicError.Rule("黄金之珠", hit.Hits.Select(member => member.Slot),
                    "提前撞破小黄球，每名红爪只扣除左眼最大血量的 1%，长大后为 4%。"));
        }

        /// <summary>每轮从当前存活的红爪中抽两人。上一轮的目标仍可再次入选。</summary>
        internal static SimActor[] SelectDiveTargets(PartySnapshot party, Random random)
        {
            var claws = party.Alive().Members.Select(member => member.Actor)
                .Where(actor => actor.HasStatus(Statuses.邪龙之爪)).ToArray();
            AssignmentRandom.Shuffle(claws, random);
            return claws.Take(2).ToArray();
        }

        internal static void ResolveDive(SimActor leftEye, ActionResult hit)
            => DamageLeftEye(leftEye, hit, DivePercent);

        private static void DamageLeftEye(SimActor leftEye, ActionResult hit, uint percent)
        {
            var count = hit.HitActors.Count(actor => actor.HasStatus(Statuses.邪龙之爪));
            leftEye.TakeDamage(leftEye.Entity.MaxHp * percent / 100 * (uint)count);
        }
    }
}
