using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7a.EntityDefs
{
    internal static partial class Npcs
    {
        internal const byte 绝命战士罪壤断蓄力 = 28;

        internal static readonly EntityDef 绝命战士 = new EntityDef(17819, 9707, 100)
        {
            ModelCharaId = 3021,
            MaxHp = 22289071
        };

        internal static readonly EntityDef 绝命战士分身 = new EntityDef(17820, 9708, 100)
        {
            ModelCharaId = 3021,
            Targetable = false,
            EnemyListVisibility = false
        };

        internal static readonly EntityDef 火之光轮 = new EntityDef(17821, 9710, 100)
        {
            ModelCharaId = 3095,
            Targetable = false,
            EnemyListVisibility = true
        };

        internal static readonly EntityDef 雷之光轮 = new EntityDef(17822, 9711, 100)
        {
            ModelCharaId = 3096,
            Targetable = false,
            EnemyListVisibility = true
        };
    }
}
