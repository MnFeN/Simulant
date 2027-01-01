using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Presets;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Content.U6b.Mechanics
{
    /// <summary>魔数需要坦克极限技覆盖伤害，随后由治疗极限技消除六秒倒计时。</summary>
    internal sealed class 魔数
    {
        private readonly List<SimActor> _holders = new List<SimActor>();

        /// <summary>只解除治疗 LB3 实际命中且已挂上魔数的队员。提前使用不会抵消之后才生效的魔数。</summary>
        internal void Cleanse(SimActor boss, IReadOnlyList<SimActor> hits)
        {
            foreach (var actor in hits)
            {
                if (!actor.HasStatus(Statuses.魔数))
                    continue;

                actor.RemoveStatus(Statuses.魔数, boss);
                _holders.Remove(actor);
            }
        }

        internal void Cast(U6bPreset preset, int round)
        {
            var scene = preset.Scene;
            var name = $"第 {round} 次魔数";
            var action = Actions.魔数;
            action.HitStatus = Statuses.魔数.OnExpire(Expire);
            scene.OmegaP6.Cast(action).OnHit(Resolve);

            void Resolve(ActionResult result)
            {
                if (!scene.EntityManager.TankLimitBreakActive)
                    preset.Fail(MechanicError.Rule(name, result.Hits.Select(hit => hit.Slot), "伤害结算时坦克 LB3 未覆盖全队。"));

                _holders.AddRange(result.HitActors);
            }

            // 首名未解除者到期时，统一报告本轮仍持有魔数的队员。
            void Expire(SimActor holder)
            {
                if (_holders.Count == 0)
                    return;

                var affected = _holders.Select(actor => scene.Party.IndexOf(actor)).ToArray();
                _holders.Clear();
                preset.Fail(MechanicError.Rule(name, affected,
                    "魔数到期，需在状态出现后、倒计时结束前用治疗 LB3 解除。"));
            }
        }
    }
}
