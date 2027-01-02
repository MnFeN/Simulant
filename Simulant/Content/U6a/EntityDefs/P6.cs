using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6a.EntityDefs
{
    internal static partial class Npcs
    {
        internal static readonly EntityDef 尼德霍格_双龙 = new EntityDef(12612, 3458, 90)
        {
            MaxHp = 4535368,
            DisplayFlags = 0x6000B,
            CharacterDataFlags = 5,
            ModelAttributeFlags = 0x10,
            Targetable = false
        };

        internal static readonly EntityDef 赫拉斯瓦尔格 = new EntityDef(12613, 4954, 90)
        {
            MaxHp = 4535368,
            DisplayFlags = 0x6000B,
            CharacterDataFlags = 5,
            Targetable = false,
            InitialStatuses = 常驻状态(2812, 2550)
        };

        internal static readonly EntityDef 猩红之珠 = new EntityDef(13238, 3459, 90)
        {
            MaxHp = 69200,
            CharacterDataFlags = 5,
            Targetable = false
        };
    }
}
