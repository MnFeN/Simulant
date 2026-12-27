using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7a.EntityDefs
{
    internal static partial class Npcs
    {
        private const uint 暗之巫女名称 = 9832;

        internal static readonly EntityDef 暗之巫女_P3 = new EntityDef(17831, 暗之巫女名称, 100)
        {
            MaxHp = 30909445,
            MainhandWeaponModel = 0x100041F53
        };

        internal static readonly EntityDef 沙漏_P3 = new EntityDef(17832, 9825, 100)
        {
            MaxHp = 188300,
            Targetable = false,
            EnemyListVisibility = true
        };
    }
}
