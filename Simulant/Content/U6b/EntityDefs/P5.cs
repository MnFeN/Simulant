using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6b.EntityDefs
{
    internal static partial class Npcs
    {
        internal static readonly EntityDef 欧米茄M = new EntityDef(15720, 12257, 90)
        {
            MaxHp = 13707136,
            ModelAttributeFlags = 0x10
        };

        internal static readonly EntityDef 欧米茄M分身 = 演出分身(15721, 12257, 0x10);
        internal static readonly EntityDef 欧米茄F分身 = 演出分身(15722, 12258, 0x10);
        internal static readonly EntityDef 欧米茄分身 = 演出分身(15724, 7695);
        internal static readonly EntityDef 欧米茄本体 = 演出分身(14669, 7636);

        internal static readonly EntityDef 蓝拳 = 飞拳(15709, 7696);
        internal static readonly EntityDef 黄拳 = 飞拳(15710, 7697);

        private static EntityDef 飞拳(uint baseId, uint nameId)
            => new EntityDef(baseId, nameId, 90)
            {
                MaxHp = 10380000,
                DisplayFlags = 0x4002B,
                Targetable = false,
                EnemyListVisibility = false
            };

        internal static readonly EntityDef 尾部组 = 演出分身(15723, 7639);
    }
}
