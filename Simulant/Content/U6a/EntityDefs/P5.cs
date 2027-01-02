using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6a.EntityDefs
{
    internal static partial class Npcs
    {
        /// <summary>开场与骑神连线，随后施放旋风冲和苍天火液。</summary>
        internal static readonly EntityDef 维德佛尔尼尔 = new EntityDef(12646, 3984, 90)
        {
            MaxHp = 6920000,
            CharacterDataFlags = 5,
            ModelAttributeFlags = 0x10,
            Targetable = false
        };

        /// <summary>开场连线用的黑龙，俯冲时另行生成同名实体。</summary>
        internal static readonly EntityDef 暗鳞黑龙_开场 = new EntityDef(12647, 3983, 90)
        {
            MaxHp = 6920000,
            CharacterDataFlags = 5,
            Targetable = false
        };

        /// <summary>开场连线用的白龙，俯冲时另行生成同名实体。</summary>
        internal static readonly EntityDef 维德弗尼尔_开场 = new EntityDef(12648, 11314, 90)
        {
            MaxHp = 6920000,
            CharacterDataFlags = 5,
            Targetable = false
        };

        /// <summary>施放漆黑俯冲和死亡风暴的黑龙，模型与开场连线用的黑龙不同。</summary>
        internal static readonly EntityDef 暗鳞黑龙 = new EntityDef(12630, 3983, 90)
        {
            MaxHp = 6920000,
            DisplayFlags = 0x6000B,
            CharacterDataFlags = 5,
            Targetable = false
        };

        /// <summary>施放洁白俯冲和救世之翼的白龙，模型与开场连线用的白龙不同。</summary>
        internal static readonly EntityDef 维德弗尼尔 = new EntityDef(12631, 11314, 90)
        {
            MaxHp = 6920000,
            DisplayFlags = 0x6000B,
            CharacterDataFlags = 5,
            Targetable = false
        };

        /// <summary>陨石圣星生成的可攻击实体，未及时击破时施放陨石冲击。</summary>
        internal static readonly EntityDef 流星圣纹 = new EntityDef(13920, 4386, 90)
        {
            MaxHp = 116948,
            DisplayFlags = 0x40003,
            CharacterDataFlags = 5
        };
    }
}
