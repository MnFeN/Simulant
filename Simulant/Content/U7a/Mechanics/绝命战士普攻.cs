using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Presets;
using Simulant.Content.U7a.StatusDefs;
using Simulant.Simulation.Checks;

namespace Simulant.Content.U7a.Mechanics
{
    /// <summary>按当前一仇结算普攻，检查承伤职能和物理易伤期间的无敌。</summary>
    internal static class 绝命战士普攻
    {
        internal static void Resolve(U7aPreset preset)
        {
            var target = U7aPreset.AttackTopEnmity(preset.Scene.Fatebreaker, Actions.AutoAttack_P1);
            var slot = preset.Scene.Party.IndexOf(target);
            var repeated = target.HasStatus(Statuses.物理受伤加重) && !target.JudgementInvulnerable;
            if (slot < 2 && !repeated)
                return;

            var reason = slot >= 2 ? "应由坦克接普攻。" : "物理受伤加重期间接到普攻，无敌未生效。";
            var error = MechanicError.Rule("绝命战士普攻", new[] { slot }, reason);
            preset.ReportSelf(null, error, slot < 2 && preset.Self < 2, "请检查自己的挑衅或无敌时机");
        }
    }
}
