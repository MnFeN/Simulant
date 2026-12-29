using Simulant.Content.U7b.ActionDefs;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using System;

namespace Simulant.Content.U7b.Mechanics
{
    internal static class 终末双腕
    {
        /// <summary>起读时锁定一仇，由双 T 分摊，坦克开无敌时可以单吃。</summary>
        internal static void Cast(SimPresetBase<Scene> preset, SimActor boss, Action<CheckResult> succeeded = null)
        {
            var scene = preset.Scene;
            var target = boss.GetPartyEnmityOrder()[0];
            var slot = scene.Party.IndexOf(target);
            boss.Cast(Actions.终末双腕, target).OnHit(Resolve);
            preset.Icon(slot, 0x103);

            void Resolve(ActionResult hit)
            {
                var check = new AreaCheck("终末双腕", hit)
                {
                    Succeeded = succeeded
                };
                if (slot < 2 && target.JudgementInvulnerable && hit.Hits.Count == 1)
                    check.RequireSlots(slot);
                else
                    check.RequireSlots(0, 1);
                scene.Run(check.ReportTo(preset, slot));
            }
        }
    }
}
