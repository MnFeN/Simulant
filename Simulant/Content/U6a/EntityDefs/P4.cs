using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6a.EntityDefs
{
    internal static partial class Npcs
    {
        // 双眼初生和双龙末段再次生成时使用同一形态，右眼按最大生命值的一半入场。
        internal static EntityDef 邪龙左眼_登场 => 登场形态(邪龙左眼, 28);
        internal static EntityDef 邪龙右眼_登场 => 登场形态(邪龙右眼, 28);
        internal static EntityDef 埃斯蒂尼安_登场 => 登场形态(埃斯蒂尼安, 5);

        private static EntityDef 登场形态(EntityDef actor, byte modelState)
        {
            actor.ModelState = modelState;
            return actor;
        }

        internal static readonly EntityDef 奥尔什方_思念 = new EntityDef(13117, 1455, 90)
        {
            MaxHp = 103800,
            DisplayFlags = 0x60008,
            CharacterDataFlags = 5,
            Targetable = false,
            InitialStatuses = 常驻状态(2930, 50)
        };

        internal static readonly EntityDef 伊塞勒_思念 = new EntityDef(13118, 11313, 90)
        {
            MaxHp = 69200,
            DisplayFlags = 0x60008,
            CharacterDataFlags = 5,
            Targetable = false,
            InitialStatuses = 常驻状态(2931, 50)
        };

        internal static readonly EntityDef 尼德霍格_绝命怒嚎 = new EntityDef(12615, 3458, 90)
        {
            MaxHp = 6920000,
            DisplayFlags = 0x6000B,
            CharacterDataFlags = 5,
            Targetable = false
        };

        /// <summary>蓝球。触碰时释放耀星，漏接时改用耀星的失败判定。</summary>
        internal static readonly EntityDef 苍穹之珠 = new EntityDef(12607, 11315, 90)
        {
            MaxHp = 6920000,
            CharacterDataFlags = 5,
            Targetable = false
        };

        /// <summary>黄球。触碰时释放核爆灾祸，漏接时改用核爆灾祸的失败判定。</summary>
        internal static readonly EntityDef 黄金之珠 = new EntityDef(12608, 11316, 90)
        {
            MaxHp = 6920000,
            CharacterDataFlags = 5,
            Targetable = false
        };

        /// <summary>传给 SetModelScale 的 ModelScale 表行号，将黄蓝球放大到基础比例的 1.5 倍。</summary>
        internal const byte Scale_黄蓝球第一次放大 = 6;
        /// <summary>传给 SetModelScale 的 ModelScale 表行号，将黄蓝球放大到基础比例的 2 倍。</summary>
        internal const byte Scale_黄蓝球第二次放大 = 8;
    }
}
