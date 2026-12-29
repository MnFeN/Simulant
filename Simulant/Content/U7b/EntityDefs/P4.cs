using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7b.EntityDefs
{
    internal static partial class Npcs
    {
        internal static readonly EntityDef 凯夫卡_真假魔法 = new EntityDef(18475, 凯夫卡名称, 100)
        {
            ModelCharaId = 4966,
            MaxHp = 42678195,
            DisplayFlags = 0x6000B,
            Targetable = false
        };

        internal static readonly EntityDef 新生艾克斯迪司 = new EntityDef(19510, 6055, 100)
        {
            ModelCharaId = 1863,
            MaxHp = 188300,
            DisplayFlags = 0x6000B, // 0x20000 初始不显示
            Targetable = false
        };

        internal static readonly EntityDef 卡奥斯 = new EntityDef(19507, 7691, 100)
        {
            ModelCharaId = 5010,
            MaxHp = 37552669,
            DisplayFlags = 0x6000B,
            Targetable = false
        };
    }
}
