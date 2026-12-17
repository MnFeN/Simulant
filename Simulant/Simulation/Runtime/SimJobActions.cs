using System;
using Simulant.Game.FFCS.Client.Game.Character;
using System.Collections.Generic;

namespace Simulant.Simulation.Runtime
{
    /// <summary>只用于演出的简短循环，不模拟职业资源、连击条件或实际伤害。编号取自项目内 Action 表。</summary>
    internal sealed class SimJobActions
    {
        public readonly bool Melee;
        public readonly ActionDef[] Loop;
        public readonly ActionDef MovingAction;
        public readonly ActionDef DistantAction;
        public readonly ActionDef? GapCloser;
        public bool Caster => MovingAction.Id != 0;

        private SimJobActions(bool melee, uint movingAction, uint distantAction, uint gapCloser, params uint[] loop)
            : this(melee, movingAction, distantAction, gapCloser, Array.ConvertAll(loop, Attack))
        {
        }

        private static ActionDef Attack(uint id) => new ActionDef(id, targeting: ActionTargeting.Single);

        private static ActionDef Instant(uint id) => new ActionDef(id, targeting: ActionTargeting.Single)
        {
            CastTime = 0
        };

        private SimJobActions(bool melee, uint movingAction, uint distantAction, uint gapCloser, params ActionDef[] loop)
        {
            Melee = melee;
            MovingAction = Attack(movingAction);
            DistantAction = Attack(distantAction);
            GapCloser = gapCloser == 0 ? (ActionDef?)null : new ActionDef(gapCloser, targeting: ActionTargeting.None);
            Loop = loop;
        }

        private static readonly Dictionary<Job, SimJobActions> Jobs = new Dictionary<Job, SimJobActions>
        {
            [Job.PLD] = new SimJobActions(true, 0, 24, 16461, 9, 15, 3539), // 先锋剑、暴乱剑、王权剑；远处投盾
            [Job.WAR] = new SimJobActions(true, 0, 46, 7386, 31, 37, 42), // 重劈、凶残裂、暴风斩
            [Job.DRK] = new SimJobActions(true, 0, 3624, 36926, 3617, 3623, 3632), // 重斩、吸收斩、噬魂斩
            [Job.GNB] = new SimJobActions(true, 0, 16143, 36934, 16137, 16139, 16145), // 利刃斩、残暴弹、迅连斩
            [Job.MNK] = new SimJobActions(true, 0, 36949, 25762, 53, 54, 56), // 连击、正拳、崩拳；远处绝空拳
            [Job.DRG] = new SimJobActions(true, 0, 90, 36951, 75, 78, 84), // 精准刺、贯通刺、直刺
            [Job.NIN] = new SimJobActions(true, 0, 2247, 2262, 2240, 2242, 2255), // 双刃旋、绝风、旋风刃
            [Job.SAM] = new SimJobActions(true, 0, 7486, 7492, 7477, 7478, 7481), // 刃风、阵风、月光
            [Job.RPR] = new SimJobActions(true, 0, 24386, 24401, 24373, 24374, 24375), // 切割、增盈切割、地狱切割；远处勾刃
            [Job.VPR] = new SimJobActions(true, 0, 34632, 34646, 34606, 34608, 34610, 34607, 34609, 34612), // 两套三连交替
            [Job.BRD] = new SimJobActions(false, 0, 0, 0, 16495, 7409, 16495), // 爆发射击、辉煌箭
            [Job.MCH] = new SimJobActions(false, 0, 0, 0, 7411, 7412, 7413), // 热分裂弹、热独头弹、热狙击弹
            [Job.DNC] = new SimJobActions(false, 0, 0, 0, 15989, 15990, 15991, 15992), // 瀑泻、喷泉、逆瀑泻、坠喷泉
            [Job.WHM] = new SimJobActions(false, 16532, 0, 0, 25859), // 闪灼／天辉
            [Job.SCH] = new SimJobActions(false, 17864, 0, 0, 25865), // 极炎法／毒菌
            [Job.AST] = new SimJobActions(false, 16554, 0, 0, 25871), // 落陷凶星／焚灼
            [Job.SGE] = new SimJobActions(false, 24314, 0, 0, 24312), // 注药 III／均衡注药 III
            [Job.BLM] = new SimJobActions(false, 7420, 0, 0, 3577, 3577, 3577, 3576), // 炽炎、冰澈／霹雷
            [Job.SMN] = new SimJobActions(false, 7426, 0, 0, 3579), // 毁荡／毁绝
            // 激荡交替接瞬发赤暴雷、赤暴风，移动时飞刺。
            [Job.RDM] = new SimJobActions(false, 7517, 0, 0,
                Attack(37004), Instant(25855), Attack(37004), Instant(25856)),
            [Job.PCT] = new SimJobActions(false, 34662, 0, 0, 34650, 34651, 34652), // 火炎之红、疾风之绿、流水之蓝／神圣之白
            [Job.BLU] = new SimJobActions(false, 11423, 0, 0, 18308), // 音爆／投掷沙丁鱼
        };

        // 基础职业缺少独立演出配置时，暂时借用对应特职的循环。
        private static readonly Dictionary<Job, Job> ClassLoopFallbacks = new Dictionary<Job, Job>
        {
            [Job.GLA] = Job.PLD,
            [Job.MRD] = Job.WAR,
            [Job.PGL] = Job.MNK,
            [Job.LNC] = Job.DRG,
            [Job.ROG] = Job.NIN,
            [Job.ARC] = Job.BRD,
            [Job.CNJ] = Job.WHM,
            [Job.THM] = Job.BLM,
            [Job.ACN] = Job.SMN,
        };

        public static SimJobActions For(Job job)
        {
            if (Jobs.TryGetValue(job, out var actions))
                return actions;

            return ClassLoopFallbacks.TryGetValue(job, out var fallback) ? Jobs[fallback] : null;
        }
    }
}
