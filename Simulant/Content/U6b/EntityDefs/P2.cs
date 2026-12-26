using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6b.EntityDefs
{
    internal static partial class Npcs
    {
        // 协作程序 PT 在原实体上交换形态，两具本体的名牌均为「欧米茄」。
        internal static readonly EntityDef 欧米茄M2F = Twin(15712);
        internal static readonly EntityDef 欧米茄F2M = Twin(15713);
        internal static readonly EntityDef 欧米茄M分身_P2 = 演出分身(15714, 7633, 16);
        internal static readonly EntityDef 欧米茄F分身_P2 = 演出分身(15715, 7634, 16);

        private static EntityDef Twin(uint baseId)
            => new EntityDef(baseId, 7635, 90)
            {
                MaxHp = 4314620,
                ModelAttributeFlags = 16,
                Targetable = false
            };
    }
}
