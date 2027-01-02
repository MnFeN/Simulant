using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6a.EntityDefs
{
    internal static partial class Npcs
    {
        internal static readonly EntityDef 尼德霍格_龙人 = new EntityDef(12605, 3458, 90)
        {
            MaxHp = 6449440,
            DisplayFlags = 0x6000B,
            CharacterDataFlags = 5,
            Targetable = false,
            InitialStatuses = 常驻状态(2746)
        };

        /// <summary>龙人阶段负责跳跃、放塔和武神枪，龙眼阶段也用此形态施放幻象冲。</summary>
        internal static readonly EntityDef 尼德霍格_分身 = new EntityDef(12606, 3458, 90)
        {
            MaxHp = 7083312,
            DisplayFlags = 0x6000B,
            CharacterDataFlags = 5,
            Targetable = false
        };
    }
}
