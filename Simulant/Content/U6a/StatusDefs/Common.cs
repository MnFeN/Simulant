using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6a.StatusDefs
{
    internal static partial class Statuses
    {
        internal static readonly StatusDef 伤害提高 = new StatusDef(3129);
        internal static readonly StatusDef 伤害降低 = new StatusDef(3166).Duration(180);

        // 多维空间斩持续 4 秒。穿天、螺旋枪和无尽轮回在各自的技能上指定时长。
        internal static readonly StatusDef 魔法受伤加重 = new StatusDef(2941).Duration(4);
        // 天火、吐息和同归于尽之炎持续 3 秒，黑暗跳跃和龙眼撞球持续 12 秒。
        internal static readonly StatusDef 火属性耐性大幅降低 = new StatusDef(2902).Duration(3);
        internal static readonly StatusDef 冰属性耐性大幅降低 = new StatusDef(2903).Duration(3);
        internal static readonly StatusDef 雷属性耐性大幅降低 = new StatusDef(2998).Duration(3);
        internal static readonly StatusDef 斩击耐性降低 = new StatusDef(3130).Duration(15).Delay(26.0 / 30);

        internal static readonly StatusDef 火焰链 = new StatusDef(769).Duration(15);
        internal static readonly StatusDef 加重 = new StatusDef(240).Duration(30).Param(75);
        internal static readonly StatusDef 恐慌 = new StatusDef(296).Duration(7);
        // 永恒信仰持续 30 秒，雷光链持续 45 秒。
        internal static readonly StatusDef 麻痹 = new StatusDef(216).Duration(30);
        internal static readonly StatusDef 剧情中 = new StatusDef(1268);
    }
}
