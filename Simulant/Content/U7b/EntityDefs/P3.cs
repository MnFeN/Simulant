using Simulant.Content.U7b.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7b.EntityDefs
{
    internal static partial class Npcs
    {
        internal static readonly EntityDef 凯夫卡_重构 = new EntityDef(19504, 凯夫卡名称, 100)
        {
            ModelCharaId = 4966,
            MaxHp = 56331828,
            Targetable = false
        };

        internal static readonly EntityDef 凯夫卡_幻化 = new EntityDef(19504, 凯夫卡名称, 100) { Form = (46, Statuses.幻化) };
        internal static readonly EntityDef 凯夫卡_放大 = new EntityDef(19504, 凯夫卡名称, 100) { Form = (48, Statuses.幻化) };

        internal static readonly EntityDef 众神之像 = new EntityDef(19505, 7132, 100)
        {
            ModelCharaId = 480,
            MaxHp = 188300,
            Targetable = false
        };

        internal static readonly EntityDef 卡奥斯_决战 = new EntityDef(19508, 7691, 100)
        {
            ModelCharaId = 5010,
            MaxHp = 37552669,
            DisplayFlags = 0x6000B,
            Targetable = false
        };

        internal static readonly EntityDef 艾克斯迪司 = new EntityDef(19509, 6052, 100)
        {
            ModelCharaId = 326,
            MaxHp = 37552669,
            DisplayFlags = 0x6000B,
            Targetable = false
        };

        internal static readonly EntityDef 凯夫卡_究极冲击波 = new EntityDef(19451, 凯夫卡名称, 100)
        {
            ModelCharaId = 4933,
            MaxHp = 9415000,
            DisplayFlags = 0x6000B,
            Targetable = false
        };
    }
}
