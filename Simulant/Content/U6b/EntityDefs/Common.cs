using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6b.EntityDefs
{
    internal static partial class Npcs
    {
        internal static readonly EntityDef 光学单元 = new EntityDef(15716, 7640, 90)
        {
            MaxHp = 10380000,
            DisplayFlags = 0x40008,
            Targetable = false,
            EnemyListVisibility = false
        };

        internal static readonly EntityDef 左臂 = 演出分身(15718, 7637);
        internal static readonly EntityDef 右臂 = 演出分身(15719, 7638);

        private static EntityDef 演出分身(uint baseId, uint nameId, byte attributes = 0)
            => new EntityDef(baseId, nameId, 90)
            {
                MaxHp = 10380000,
                DisplayFlags = 0x6000B,
                ModelAttributeFlags = attributes,
                Targetable = false,
                EnemyListVisibility = false
            };
    }
}
