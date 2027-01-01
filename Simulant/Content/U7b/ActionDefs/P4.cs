using Simulant.Content.U7b.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7b.ActionDefs
{
    internal static partial class Actions
    {
        internal static readonly ActionDef 闹哄哄魂击 = new ActionDef(49884).Lock(3.1);
        internal static readonly ActionDef 真假魔法_归中 = new ActionDef(50173, targetCapacity: 8).Lock(1.1);
        internal static readonly ActionDef 玄乎乎魔法 = new ActionDef(47764).Lock(3.1);
        internal static readonly ActionDef 扩大大冰封_本体 = new ActionDef(47765).Lock(3.1);
        internal static readonly ActionDef 劈啪啪暴雷_本体 = new ActionDef(50654).Lock(3.1);
        internal static readonly ActionDef 魔法储存 = new ActionDef(47780)
        {
            HitStatus = Statuses.魔法储存.Delay(0.79)
        }.Lock(3.1);
        internal static readonly ActionDef 魔法放出 = new ActionDef(47781).Lock(3.1);
        internal static readonly ActionDef 扑腾腾究极 = new ActionDef(49738).Lock(2.7);
        internal static readonly ActionDef 真假魔法_隐身 = new ActionDef(50516).Lock(2.1);
        internal static readonly ActionDef 真假魔法_现身 = new ActionDef(50517).Lock(2.1);

        internal static readonly ActionDef 大十字 = new ActionDef(47892);
        internal static readonly ActionDef 死亡爆弹 = new ActionDef(47893) { HitStatus = Statuses.伤害降低.Delay(0.167) };
        internal static readonly ActionDef 死亡尖叫 = new ActionDef(47894);
        internal static readonly ActionDef 假死亡尖叫 = new ActionDef(47895);
        internal static readonly ActionDef 死亡落雷_分散 = MagicHit(47896, 2);
        internal static readonly ActionDef 死亡落雷_分摊 = MagicHit(47897, 2);
        internal static readonly ActionDef 死亡波纹_分摊 = MagicHit(47898, 2);
        internal static readonly ActionDef 死亡波纹_分散 = MagicHit(47899, 2);
        internal static readonly ActionDef 死亡波涛 = new ActionDef(47900);
        internal static readonly ActionDef 假死亡波涛 = new ActionDef(47901);

        internal static readonly ActionDef 烈焰_读条 = new ActionDef(47902);
        internal static readonly ActionDef 海啸_读条 = new ActionDef(47903);
        internal static readonly ActionDef 烈焰_伤害 = new ActionDef(47904);
        internal static readonly ActionDef 海啸_伤害 = new ActionDef(47905);
        internal static readonly ActionDef 混沌之炎_钢铁 = Chaos(47906);
        internal static readonly ActionDef 混沌之炎_月环 = Chaos(47907);
        internal static readonly ActionDef 混沌之水_月环 = Chaos(47908, 0.0444);
        internal static readonly ActionDef 混沌之水_钢铁 = Chaos(47909);

        private static ActionDef Chaos(uint id, double interval = 0) => new ActionDef(id)
        {
            OmenDelay = 4,
            HitStatus = Statuses.伤害降低.Delay(0.63, interval)
        };

        internal static readonly ActionDef 无之泛滥_真左紫 = new ActionDef(50066);
        internal static readonly ActionDef 无之泛滥_真右紫 = new ActionDef(50067);
        internal static readonly ActionDef 无之泛滥_假右紫 = new ActionDef(50081);
        internal static readonly ActionDef 无之泛滥_假左紫 = new ActionDef(50082);
        internal static readonly ActionDef 生者暗黑光 = new ActionDef(50068);
        internal static readonly ActionDef 死者暗黑光 = new ActionDef(50069);
        internal static readonly ActionDef 生死之境 = new ActionDef(50070) { HitStatus = Statuses.伤害降低.Delay(0.167) };
    }
}
