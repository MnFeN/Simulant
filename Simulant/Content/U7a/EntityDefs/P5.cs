using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7a.EntityDefs
{
    internal static partial class Npcs
    {
        internal const byte 潘多拉孤翼 = 4;

        internal static readonly EntityDef 潘多拉 = new EntityDef(17839, 13561, 100)
        {
            MaxHp = 48541857
        };

        internal const float 盖娅缩放 = 0.83f;
        internal const float 琳缩放 = 0.84f;

        internal static readonly EntityDef 盖娅 = new EntityDef(17830, 9326, 1)
        {
            Equipment = new uint[] { 0x10001, 0x10001, 0x10001, 0x10001, 0x10001, 0, 0, 0, 0, 0 },
            DisplayFlags = 0x40008,
            CharacterDataFlags = 0,
            Targetable = false,
            EnemyListVisibility = false
        };

        internal static readonly EntityDef 琳 = new EntityDef(10069, 9347, 1)
        {
            Equipment = new uint[] { 0, 0x123C8, 0x126AF, 0x123C8, 0x123C8, 0, 0, 0, 0, 0 },
            DisplayFlags = 0x40008,
            CharacterDataFlags = 0,
            Targetable = false,
            EnemyListVisibility = false
        };
    }
}
