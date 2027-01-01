using Simulant.Content.U7b.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7b.ActionDefs
{
    internal static partial class Actions
    {
        internal static readonly ActionDef 重构 = new ActionDef(47842);
        internal static readonly ActionDef 决战_卡 = new ActionDef(49890).Lock(3.1);
        internal static readonly ActionDef 决战_艾 = new ActionDef(49891).Lock(3.1);
        internal static readonly ActionDef AutoAttack_艾 = new ActionDef(49744).Lock(0.1);
        internal static readonly ActionDef 深层痛楚 = new ActionDef(47858).Lock(3.1);
        internal static readonly ActionDef 混沌之炎_点名钢铁 = new ActionDef(47859) { HitStatus = Statuses.魔法受伤加重.Duration(4) };
        internal static readonly ActionDef 烈焰_近引导月环 = new ActionDef(47860) { InnerRadius = 5, HitStatus = Statuses.魔法受伤加重.Duration(4) };
        internal static readonly ActionDef 海啸_近引导钢铁 = new ActionDef(47861) { HitStatus = Statuses.魔法受伤加重.Duration(4) };
        internal static readonly ActionDef 混沌之水_点名月环 = new ActionDef(47862) { InnerRadius = 5, HitStatus = Statuses.魔法受伤加重.Duration(4) };
        /// <summary>错误处理击退未消掉 Buff 引发到期结算的即死级单体伤害。</summary>
        internal static readonly ActionDef 混沌之风_即死 = new ActionDef(47863);
        internal static readonly ActionDef 龙卷风_近引导分摊 = new ActionDef(47864) { HitStatus = Statuses.风属性耐性大幅降低, KeepExistingHitStatus = true };
        internal static readonly ActionDef 暴雷_钢铁 = new ActionDef(47890).Lock(4.1);
        internal static readonly ActionDef 暴雷_死刑读条 = new ActionDef(47881).Lock(3.1);
        internal static readonly ActionDef 暴雷_死刑 = new ActionDef(47884) { HitStatus = Statuses.雷属性耐性大幅降低.Duration(4) };
        internal static readonly ActionDef 幻化 = new ActionDef(49878);
        internal static readonly ActionDef 经度聚爆 = new ActionDef(47869).Lock(6.1);
        internal static readonly ActionDef 纬度聚爆 = new ActionDef(47870).Lock(6.1);
        internal static readonly ActionDef 聚爆_扇形判定 = new ActionDef(47871) { ConeAngle = 90, HitStatus = Statuses.伤害降低.Delay(0.47) };
        internal static readonly ActionDef 本影爆碎 = new ActionDef(47872).Lock(4.1);
        internal static readonly ActionDef 真空波 = new ActionDef(47891).Lock(3.1);
        internal static readonly ActionDef 究极冲击波_预演 = new ActionDef(47843);
        internal static readonly ActionDef 以太连接_卡 = new ActionDef(49892).Lock(3.1);
        internal static readonly ActionDef 以太连接_艾 = new ActionDef(49893).Lock(3.1);
        internal static readonly ActionDef 究极冲击波_判定 = new ActionDef(47844) { HitStatus = Statuses.魔法受伤加重.Duration(3) };
        internal static readonly ActionDef 放大 = new ActionDef(47845);
        internal static readonly ActionDef 地震_卡 = new ActionDef(50545).Lock(3.1);
        internal static readonly ActionDef 地震_血量归一 = new ActionDef(50546);
        internal static readonly ActionDef 地震_消土 = new ActionDef(47866) { HitStatus = Statuses.土属性耐性大幅降低 };
        internal static readonly ActionDef 陨石流星_狂暴 = new ActionDef(50718);
    }
}
