using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6a.EntityDefs
{
    internal static partial class Npcs
    {
        internal static readonly EntityDef 圣骑士阿代尔斐尔_教皇厅 = new EntityDef(12601, 3634, 90)
        {
            MaxHp = 3337516,
            DisplayFlags = 0x40000
        };

        internal static readonly EntityDef 圣骑士格里诺_教皇厅 = new EntityDef(12602, 3639, 90)
        {
            MaxHp = 3337516,
            DisplayFlags = 0x40000
        };

        internal static readonly EntityDef 圣骑士沙里贝尔_教皇厅 = new EntityDef(12603, 3642, 90)
        {
            MaxHp = 2333424,
            DisplayFlags = 0x40008,
            CharacterDataFlags = 5,
            Targetable = false
        };

        internal static readonly EntityDef 光明晶球 = new EntityDef(13070, 4385, 90)
        {
            MaxHp = 69200,
            CharacterDataFlags = 5,
            Targetable = false
        };

        internal static readonly EntityDef 次元裂缝 = new EntityDef(13071, 3293, 90)
        {
            MaxHp = 69200,
            CharacterDataFlags = 5,
            Targetable = false
        };
    }
}
