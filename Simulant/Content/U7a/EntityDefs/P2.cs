using Simulant.Content.U7a.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7a.EntityDefs
{
    internal static partial class Npcs
    {
        private const uint 希瓦名称 = 12809;
        internal const byte 希瓦战斗姿态 = 4;
        internal const byte 希瓦双剑蓄力 = 5;
        internal const byte 希瓦镰踢部件 = 0xF9;
        internal const byte 希瓦冰面部件 = 0xF0;
        internal const byte 希瓦双剑部件 = 0xF3;

        internal static readonly EntityDef 冰巫女 = new EntityDef(17823, 希瓦名称, 100)
        {
            Form = (17, Statuses.武器状态)
        };

        internal static readonly EntityDef 冰巫女_登场 = new EntityDef(17823, 希瓦名称, 100)
        {
            Form = 冰巫女.Form,
            MaxHp = 25151231,
            DisplayFlags = 0x6000B,
            ModelAttributeFlags = 希瓦冰面部件,
            Targetable = false
        };

        internal static readonly EntityDef 光巫女 = new EntityDef(17823, 希瓦名称, 100)
        {
            Form = (44, Statuses.武器状态),
            ModelAttributeFlags = 0xFC,
            ModelState = 希瓦战斗姿态
        };

        internal static readonly EntityDef 希瓦镜像 = new EntityDef(17824, 13554, 100)
        {
            Form = 光巫女.Form,
            DisplayFlags = 0x6000B,
            Targetable = false,
            EnemyListVisibility = false
        };

        internal static readonly EntityDef 镜子 = new EntityDef(17825, 9317, 100)
        {
            ModelCharaId = 476,
            Targetable = false,
            EnemyListVisibility = false
        };

        internal static readonly EntityDef 光球 = new EntityDef(17826, 9318, 100)
        {
            ModelCharaId = 4355,
            Targetable = false,
            EnemyListVisibility = true
        };
    }
}
