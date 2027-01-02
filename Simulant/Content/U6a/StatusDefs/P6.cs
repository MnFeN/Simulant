using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6a.StatusDefs
{
    internal static partial class Statuses
    {
        internal static readonly StatusDef 圣龙初始状态 = new StatusDef(2812).Param(2550);
        internal static readonly StatusDef 亚拉戈拘束具 = new StatusDef(2834);
        internal static readonly StatusDef 不杀的誓言 = new StatusDef(2895);
        internal static readonly StatusDef 受伤减轻 = new StatusDef(2198);

        /// <summary>初次点名和续传都从命中起计时，到期时才根据持有者的位置选下一人。</summary>
        internal static readonly StatusDef 灭杀的誓言 = new StatusDef(2896).Duration(34).Param(0xFFA1);
        internal static readonly StatusDef 灭杀的赎罪 = new StatusDef(2897).Duration(100);
        /// <summary>灭杀的誓言命中多人时，施加给未接到誓言的受击者。</summary>
        internal static readonly StatusDef 灼伤 = new StatusDef(3133).Duration(120);
        internal static readonly StatusDef 复仇之炎 = new StatusDef(2758).Duration(23);
        internal static readonly StatusDef 同归于尽之炎 = new StatusDef(2759).Duration(23);

        /// <summary>与逐渐结冰相互抵消。持续至自然到期时转为热病。</summary>
        internal static readonly StatusDef 逐渐升温 = new StatusDef(2898).Duration(11);
        /// <summary>与逐渐升温相互抵消。持续至自然到期时转为冻结。</summary>
        internal static readonly StatusDef 逐渐结冰 = new StatusDef(2899).Duration(11);
        internal static readonly StatusDef 热病 = new StatusDef(960).Duration(30);
        internal static readonly StatusDef 冻结 = new StatusDef(3480).Duration(30);
        /// <summary>双俯冲时由邪炎俯冲施加给该道矩形的首名承伤者。</summary>
        internal static readonly StatusDef 火伤 = new StatusDef(2945).Duration(27).Delay(0.8);
        /// <summary>双俯冲时由圣力俯冲施加给该道矩形的首名承伤者。</summary>
        internal static readonly StatusDef 冻伤 = new StatusDef(2946).Duration(27).Delay(0.8);

        /// <summary>仅供识别暗天球的效果项，持续时间未确认，不能按常驻状态施加。</summary>
        internal static readonly StatusDef 持续伤害暗 = new StatusDef(2900);
        /// <summary>仅供识别神圣球的效果项，持续时间未确认，不能按常驻状态施加。</summary>
        internal static readonly StatusDef 持续伤害光 = new StatusDef(2901);
    }
}
