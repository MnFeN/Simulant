using Simulant.Content.U7a.StatusDefs;
using Simulant.Game.FFCS.Client.Game.Network;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7a.EntityDefs
{
    internal static partial class Npcs
    {
        internal const byte 龙头受击缩放 = 4;
        internal const byte 琳幻影冻结 = 5;
        internal const byte 盖娅幻影冻结 = 31;

        internal static readonly EntityDef 希瓦_P4 = new EntityDef(17833, 希瓦名称, 100)
        {
            Form = (45, Statuses.武器状态)
        };

        // 完整阶段从赋形前的形态开始。两名巫女生成时不显示，播放登场动作后才出现。
        internal static readonly EntityDef 希瓦_P4开场 = new EntityDef(17833, 希瓦名称, 100)
        {
            Form = (44, Statuses.武器状态),
            MaxHp = 11943869,
            ModelAttributeFlags = 0xFC,
            DisplayFlags = 0x6000B
        };

        internal static readonly EntityDef 暗之巫女_P4开场 = new EntityDef(17835, 暗之巫女名称, 100)
        {
            MaxHp = 11943869,
            MainhandWeaponModel = 0x100041F53,
            DisplayFlags = 0x6000B,
            Targetable = false
        };

        /// <summary>死亡轮回对白框中的双巫女合称。</summary>
        internal static readonly EntityDef 双巫女对白 = new EntityDef(17833, 13700, 100);

        internal static readonly EntityDef 圣龙 = new EntityDef(17834, 9324, 100)
        {
            Targetable = false
        };

        internal static readonly EntityDef 暗之巫女_P4 = new EntityDef(17835, 暗之巫女名称, 100)
        {
            MainhandWeaponModel = 0x100041F53
        };

        internal static readonly EntityDef 龙头 = new EntityDef(17836, 9323, 100)
        {
            Targetable = false,
            EnemyListVisibility = true
        };

        internal static readonly EntityDef 沙漏_P4 = new EntityDef(17837, 9823, 100)
        {
            Targetable = false
        };

        internal static readonly EntityDef 未来的碎片 = new EntityDef(17841, 13559, 100)
        {
            MaxHp = 201481,
            DisplayFlags = 0x40003,
            CharacterDataFlags = 1,
            EnemyListVisibility = false
        };

        // 水晶中的两道幻影由永久「浮空」状态控制视觉高度。
        private static readonly CommonSpawnData.StatusEffect[] 浮空 =
        {
            new CommonSpawnData.StatusEffect
            {
                StatusId = 1390,
                Param = 200,
                SourceObjectId = 0xE0000000
            }
        };

        internal static readonly EntityDef 琳的幻影 = new EntityDef(17844, 9829, 100)
        {
            MaxHp = 188300,
            ModelState = 7,
            Targetable = false,
            CharacterDataFlags = 1,
            InitialStatuses = 浮空
        };

        internal static readonly EntityDef 盖娅的幻影 = new EntityDef(17845, 9830, 100)
        {
            MaxHp = 188300,
            ModelState = 121,
            MainhandWeaponModel = 0x100152349,
            OffhandWeaponModel = 0x100152349,
            Targetable = false,
            CharacterDataFlags = 1,
            InitialStatuses = 浮空
        };
    }
}
