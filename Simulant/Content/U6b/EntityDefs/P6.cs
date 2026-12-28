using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6b.EntityDefs
{
    internal static partial class Npcs
    {
        internal static readonly EntityDef 欧米茄_P6 = new EntityDef(15725, 12256, 90)
        {
            MaxHp = 20530948
        };

        internal static readonly EntityDef 宇宙流星_大 = new EntityDef(15726, 12259, 90)
        {
            MaxHp = 482324,
            DisplayFlags = 0x40003
        };

        internal static readonly EntityDef 宇宙彗星_小 = new EntityDef(15727, 12260, 90)
        {
            MaxHp = 228360,
            DisplayFlags = 0x40003
        };
    }
}
