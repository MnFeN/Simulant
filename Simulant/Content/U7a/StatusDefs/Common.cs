using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7a.StatusDefs
{
    internal static partial class Statuses
    {
        internal static readonly StatusDef 死亡刻印 = new StatusDef(4372)
        {
            Seconds = 600
        };

        internal static readonly StatusDef 物理受伤加重 = new StatusDef(2940)
        {
            Seconds = 4,
            DelaySeconds = 0.8
        };

        internal static readonly StatusDef 魔法受伤加重 = new StatusDef(2941);

        internal static readonly StatusDef 眩晕 = new StatusDef(4163);

        internal static readonly StatusDef 伤害降低 = new StatusDef(2911)
        {
            Seconds = 180
        };

        internal static readonly StatusDef 过量光 = new StatusDef(2257)
        {
            Seconds = 36
        };

        internal static readonly StatusDef 延迟咏唱_计时 = new StatusDef(2459);

        internal static readonly StatusDef 暗属性耐性大幅降低 = new StatusDef(3323)
        {
            Seconds = 16,
            DelaySeconds = 0.6
        };
    }
}
