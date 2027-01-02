using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7b.EntityDefs
{
    internal static partial class Npcs
    {
        private const uint 凯夫卡名称 = 7131;
        internal const float 凯夫卡遗弃末世缩放 = 3.5f;

        internal static readonly EntityDef 遗弃末世_本体 = new EntityDef(19506, 凯夫卡名称, 100)
        {
            ModelCharaId = 4967,
            MaxHp = 44109275
        };

        internal static readonly EntityDef 遗弃末世_分身 = new EntityDef(19513, 凯夫卡名称, 100)
        {
            ModelCharaId = 2137,
            MaxHp = 188300,
            Targetable = false
        };
    }
}
