using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6a.StatusDefs
{
    internal static partial class Statuses
    {
        /// <summary>持续至牢狱解除，与吸引后的短暂眩晕分别处理。</summary>
        internal static readonly StatusDef 空间牢狱 = new StatusDef(2662).Param(10);
        /// <summary>吸引后按受击次序错开生效，每人眩晕 1 秒。</summary>
        internal static readonly StatusDef 眩晕_空间牢狱 = new StatusDef(149).Duration(1).Delay(13.0 / 30, 0.0444);
        internal static readonly StatusDef 苍穹光翼守护 = new StatusDef(2660).Duration(33).Delay(0.8);
        internal static readonly StatusDef 苍穹光翼进攻 = new StatusDef(2664).Duration(33).Delay(0.8);
        /// <summary>每道光翼闪分别对实际命中者施加，持续 18 秒。</summary>
        internal static readonly StatusDef 光属性耐性降低_光翼闪 = new StatusDef(2278).Duration(18);
        internal static readonly StatusDef 苍穹刻印 = new StatusDef(2661).Duration(5).Delay(0.4, 0.0444);

        /// <summary>初次挡枪和回溯营救共用，随挡枪时的减疗一起施加给奥尔什方。</summary>
        internal static readonly StatusDef 奥尔什方挡枪特效 = new StatusDef(2193).Param(294);
        internal static readonly StatusDef 奥尔什方倒地 = new StatusDef(2659).Param(2228);
        /// <summary>挡枪初判时奥尔什方已受到坦克极限技保护，受到的治疗效果降低 20%。</summary>
        internal static readonly StatusDef 治疗效果降低_有保护 = new StatusDef(2977).Duration(60);
        /// <summary>挡枪初判时奥尔什方未受到保护，受到的治疗效果降低 100%。事后生效的坦克极限技无法改变本次减疗。</summary>
        internal static readonly StatusDef 治疗效果降低_无保护 = new StatusDef(2978).Duration(60);
    }
}
