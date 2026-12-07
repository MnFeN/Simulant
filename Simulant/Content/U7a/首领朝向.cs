using Simulant.Simulation.Runtime;
using System.Collections.Generic;

namespace Simulant.Content.U7a
{
    /// <summary>
    /// 绝伊甸首领在 AI 循环里面向一仇的规则，取自国服 7.59 两份回放（R1 00.53.28、R2 01.21.02）。
    /// 两份样本同一空档的跟随与锁定结果一致。
    /// </summary>
    internal static class 首领朝向
    {
        private static readonly IReadOnlyDictionary<uint, BossFacingRules> Rules = new Dictionary<uint, BossFacingRules>
        {
            // 绝命战士：开怪、暴风破、连锁爆印、光焰圆光、罪壤断冲锋和燃烧击之后跟随；
            // 瞬移后的乐园绝技、燃烧击预转向和罪壤断读条至冲锋之间保持脚本朝向。
            [17819] = new BossFacingRules(Actions(
                ActionId.暴风破_读条, ActionId.暴风破_分散读条, ActionId.连锁爆印铭刻, ActionId.光焰圆光,
                ActionId.急冲刺_火, ActionId.急冲刺_雷, ActionId.燃烧击, ActionId.燃烧击_雷),
                autoAttacks: Actions(ActionId.攻击_绝命战士), followOnEngage: true),

            // P2 希瓦：开战可选中、四剑斩、神圣射线、镜中奇遇、回旋踢和光之海啸之后跟随；
            // 钻石星尘、强放逐、光之失控、跳跃和回场重新可选中后保持脚本朝向。
            [17823] = new BossFacingRules(Actions(
                ActionId.四剑斩_读条, ActionId.四剑斩_结算, ActionId.神圣射线_结算, ActionId.镜中奇遇,
                ActionId.阔斧回旋踢, ActionId.镰形回旋踢, ActionId.光之海啸_读条),
                autoAttacks: Actions(ActionId.攻撃_冰巫女), followOnEngage: true),

            // 暗之巫女：时间压缩、破盾一击和第一次脉冲星震波全程锁定；黑色光环至碎灵一击、
            // 至黑之舞落地至记忆终结之间跟随。脉冲星震波只在已跟随时延续循环。
            [17831] = new BossFacingRules(Actions(
                    ActionId.黑色光环, ActionId.延迟咏唱_递进, ActionId.黑暗狂水_读条, ActionId.启示_读条, ActionId.暗夜舞蹈_跳跃),
                Actions(ActionId.脉冲星震波)),

            // P4 希瓦只在赋形后的走位到第一次跳跃之间跟随；巫女在 P4 没有跟随一仇的空档。
            [17833] = new BossFacingRules(Actions(ActionId.赋形))
        };

        /// <summary>按 BNpcBase 取首领朝向规则；没有回放依据的演员不跟随。</summary>
        internal static BossFacingRules For(uint baseId) => Rules.TryGetValue(baseId, out var rules) ? rules : null;

        private static uint[] Actions(params ActionId[] actions)
        {
            var ids = new uint[actions.Length];
            for (var i = 0; i < actions.Length; i++)
                ids[i] = (uint)actions[i];
            return ids;
        }
    }
}
