using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6a.EntityDefs
{
    internal static partial class Npcs
    {
        internal const byte 托尔丹举剑 = 4;
        internal const byte 阿尔菲诺受冲击 = 12;
        internal const byte 埃斯蒂尼安受冲击 = 6;

        internal static readonly EntityDef 阿尔菲诺 = new EntityDef(13769, 4130, 90)
        {
            MaxHp = 69200,
            DisplayFlags = 0x60208,
            CharacterDataFlags = 5,
            Targetable = false
        };

        internal static readonly EntityDef 埃斯蒂尼安 = new EntityDef(13119, 11312, 90)
        {
            MaxHp = 6920000,
            DisplayFlags = 0x6000B,
            CharacterDataFlags = 5,
            ModelState = 27,
            Targetable = false
        };

        internal static readonly EntityDef 邪龙左眼 = new EntityDef(12609, 11317, 90)
        {
            MaxHp = 3979000,
            DisplayFlags = 0x6000B,
            CharacterDataFlags = 5,
            Targetable = false
        };

        internal static readonly EntityDef 邪龙右眼 = new EntityDef(12610, 11318, 90)
        {
            MaxHp = 4860608,
            DisplayFlags = 0x6000B,
            CharacterDataFlags = 5,
            Targetable = false
        };

        internal static readonly EntityDef 龙眼_转场 = new EntityDef(12609, 108, 90)
        {
            MaxHp = 邪龙左眼.MaxHp,
            CharacterDataFlags = 5,
            ModelState = 5,
            Targetable = false
        };

        /// <summary>骑神再临阶段的托尔丹，双龙结束后吸收龙眼时也使用这一形态。</summary>
        internal static readonly EntityDef 骑神托尔丹_转场 = new EntityDef(12611, 3632, 90)
        {
            MaxHp = 5821796,
            DisplayFlags = 0x6000B,
            CharacterDataFlags = 5,
            ModelAttributeFlags = 0x10,
            Targetable = false
        };

        internal static readonly EntityDef 龙威骑神托尔丹 = new EntityDef(12616, 11319, 90)
        {
            MaxHp = 12178508
        };

        internal static EntityDef 龙威骑神托尔丹_转场
        {
            get
            {
                var boss = 龙威骑神托尔丹;
                boss.DisplayFlags = 0x6000B;
                boss.CharacterDataFlags = 5;
                boss.Targetable = false;
                return boss;
            }
        }
    }
}
