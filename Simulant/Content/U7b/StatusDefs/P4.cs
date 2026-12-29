using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7b.StatusDefs
{
    internal static partial class Statuses
    {
        internal static readonly StatusDef 真假特效 = new StatusDef(2056);
        internal static readonly StatusDef 真艾 = 真假特效.Param(0x462);
        internal static readonly StatusDef 假艾 = 真假特效.Param(0x461);
        internal static readonly StatusDef 真卡 = 真假特效.Param(0x460);
        internal static readonly StatusDef 假卡 = 真假特效.Param(0x45F);
        internal static readonly StatusDef 魔法储存 = new StatusDef(1482);
        internal static readonly StatusDef 储存冰封 = new StatusDef(1484);
        internal static readonly StatusDef 储存暴雷 = new StatusDef(1485);
        internal static readonly StatusDef 诅咒之嚎 = new StatusDef(5543);
        internal static readonly StatusDef 叉形闪电 = new StatusDef(5544);
        internal static readonly StatusDef 水属性压缩 = new StatusDef(5545);
        internal static readonly StatusDef 加速度炸弹 = new StatusDef(5546);
        internal static readonly StatusDef 混沌之炎_P4 = new StatusDef(5547);
        internal static readonly StatusDef 混沌之水_P4 = new StatusDef(5548);
        internal static readonly StatusDef 超越死亡_真 = new StatusDef(1382).Duration(14);
        internal static readonly StatusDef 超越死亡_假 = new StatusDef(5464).Duration(15);
        internal static readonly StatusDef 亚拉戈领域 = new StatusDef(454).Duration(15);
        internal static readonly StatusDef 生者之伤_真 = new StatusDef(5541);
        internal static readonly StatusDef 死者之伤_真 = new StatusDef(5542);
        internal static readonly StatusDef 生者之伤_假 = new StatusDef(4887);
        internal static readonly StatusDef 死者之伤_假 = new StatusDef(4888);
        internal static readonly StatusDef 石化 = new StatusDef(3007).Duration(3);
    }
}
