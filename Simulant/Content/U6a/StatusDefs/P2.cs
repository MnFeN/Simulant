using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6a.StatusDefs
{
    internal static partial class Statuses
    {
        /// <summary>圣杖期间标记两名引导神圣彗星的队员。</summary>
        internal static readonly StatusDef 猎物 = new StatusDef(562).Duration(23);
        /// <summary>沉重冲击的中心和四道环共用，命中后眩晕 6 秒。</summary>
        internal static readonly StatusDef 眩晕_沉重冲击 = new StatusDef(2656).Duration(6).Delay(0.4);
        /// <summary>空间破碎读条期间施加给各自的木人，层数从 1 增至 6，每次增长时刷新持续时间。</summary>
        internal static readonly StatusDef 扩大技能效果范围 = new StatusDef(1749).Duration(7).Param(1);
        /// <summary>万物终结后施加给托尔丹，增加他受到的伤害。</summary>
        internal static readonly StatusDef 动摇 = new StatusDef(2733);
    }
}
