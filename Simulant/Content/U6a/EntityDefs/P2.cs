using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6a.EntityDefs
{
    internal static partial class Npcs
    {
        /// <summary>从雷枪、圣杖或万物终结阶段单独开场时使用的可选中骑神。</summary>
        internal static readonly EntityDef 骑神托尔丹_初战 = new EntityDef(12604, 3632, 90)
        {
            MaxHp = 7439000,
            DisplayFlags = 0x40000,
            ModelAttributeFlags = 0x10
        };

        /// <summary>从教皇厅连续转入骑神阶段时使用，初始隐藏且不可选中。</summary>
        internal static EntityDef 骑神托尔丹_初战登场 => 隐藏登场(骑神托尔丹_初战);

        // 营救和再临也使用这一批骑士的隐藏登场形态。
        internal static EntityDef 圣骑士泽菲兰 => 隐藏登场(圣骑士泽菲兰_教皇厅);
        internal static EntityDef 圣骑士阿代尔斐尔 => 隐藏登场(圣骑士阿代尔斐尔_教皇厅);
        internal static EntityDef 圣骑士格里诺 => 隐藏登场(圣骑士格里诺_教皇厅);
        internal static EntityDef 圣骑士沙里贝尔 => 隐藏登场(圣骑士沙里贝尔_教皇厅);

        internal static readonly EntityDef 圣骑士让勒努 = 圆桌骑士(12632, 3635);
        internal static readonly EntityDef 圣骑士韦尔吉纳 = 圆桌骑士(12633, 3636);
        internal static readonly EntityDef 圣骑士波勒克兰 = 圆桌骑士(12634, 3637);
        internal static readonly EntityDef 圣骑士伊尼亚斯 = 圆桌骑士(12635, 3638);
        internal static readonly EntityDef 圣骑士埃尔姆诺斯特 = 圆桌骑士(12636, 3640);
        internal static readonly EntityDef 圣骑士盖里克 = 圆桌骑士(12637, 3641);
        internal static readonly EntityDef 圣骑士奥默里克 = 圆桌骑士(12638, 3643);
        internal static readonly EntityDef 圣骑士努德内 = 圆桌骑士(12639, 3644);

        private static EntityDef 隐藏登场(EntityDef actor)
        {
            actor.DisplayFlags = 0x6000B;
            actor.Targetable = false;
            return actor;
        }

        private static EntityDef 圆桌骑士(uint baseId, uint nameId)
            => new EntityDef(baseId, nameId, 90)
            {
                MaxHp = 6920000,
                DisplayFlags = 0x6000B,
                CharacterDataFlags = 5,
                Targetable = false
            };

        /// <summary>圣杖期间在场地正北播放动作时间轴 7750。</summary>
        internal static readonly EntityDef 圣杖演出 = new EntityDef(13078, 108, 90)
        {
            MaxHp = 69200,
            DisplayFlags = 0x6020B,
            CharacterDataFlags = 5,
            Targetable = false
        };

        internal static readonly EntityDef 神圣彗星 = new EntityDef(12591, 11321, 90)
        {
            MaxHp = 584048,
            DisplayFlags = 0x4002B,
            CharacterDataFlags = 5,
            Targetable = false
        };
    }
}
