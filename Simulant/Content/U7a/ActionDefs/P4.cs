using Simulant.Content.U7a.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7a.ActionDefs
{
    internal static partial class Actions
    {
        // P4-1 光与暗的龙诗
        internal static readonly ActionDef 光与暗的龙诗_暗 = new ActionDef(40301).Lock(3.1);
        internal static readonly ActionDef 光与暗的龙诗_光 = new ActionDef(40239).Lock(3.1);
        internal static readonly ActionDef 光之波动_双塔读条 = new ActionDef(40187).Lock(2.1);

        internal static readonly ActionDef 光之波动_引导 = new ActionDef(40190, packetByHitCount: true)
        {
            ConeAngle = 60,
            HitStatus = Statuses.魔法受伤加重.Duration(2)
        };

        internal static readonly ActionDef 神圣之翼_左 = new ActionDef(40227, packetByHitCount: true).Lock(3.1);
        internal static readonly ActionDef 神圣之翼_右 = new ActionDef(40228, packetByHitCount: true).Lock(3.1);
        internal static readonly ActionDef 真夜舞蹈_读条 = new ActionDef(40283).Lock(0.2);

        internal static readonly ActionDef 真夜舞蹈_最远 = new ActionDef(40284, packetByHitCount: true)
        {
            HitStatus = Statuses.物理受伤加重.Delay(1.15)
        }.Lock(3.3);

        internal static readonly ActionDef 真夜舞蹈_最近 = new ActionDef(40285, packetByHitCount: true).Lock(2.8);

        // P4-2 时间结晶
        internal static readonly ActionDef 时间结晶_暗 = new ActionDef(40298).Lock(4.1);
        internal static readonly ActionDef 时间结晶_光 = new ActionDef(40240).Lock(3.1);
        internal static readonly ActionDef 忘却的此岸 = new ActionDef(40174);
        internal static readonly ActionDef 巨漩涡 = new ActionDef(40299);

        // 龙头接触爆炸即使只命中一人，也按八目标包记录。
        internal static readonly ActionDef 圣龙气息 = new ActionDef(40241, targetCapacity: 8);
        internal static readonly ActionDef 龙头_退场 = new ActionDef(40244);

        internal static readonly ActionDef 黑暗暴风 = new ActionDef(40280, packetByHitCount: true)
            .Knockback(139, 0.72, fromTarget: true);
        internal static readonly ActionDef 光之巨浪_读条 = new ActionDef(40251).Lock(2.1);
        internal static readonly ActionDef 光之巨浪_首段 = new ActionDef(40252);
        internal static readonly ActionDef 光之巨浪_后续 = new ActionDef(40253);
        internal static readonly ActionDef 寂灭 = new ActionDef(40281, targetCapacity: 16);
        internal static readonly ActionDef 神圣之翼_首段 = new ActionDef(40229).Lock(1.4);
        internal static readonly ActionDef 神圣之翼_击退 = new ActionDef(40332).Lock(2.1);

        // 第二次圣翼保留 0.2 秒读条，另有技能表指定的 1.3 秒延长显示。
        internal static readonly ActionDef 神圣之翼_后续 = new ActionDef(40230)
        {
            CastTime = 0.2f
        }.Lock(1.4);

        internal static readonly ActionDef 死亡轮回_光读条 = new ActionDef(40247, targeting: ActionTargeting.None).Lock(4.1);
        internal static readonly ActionDef 死亡轮回_暗读条 = new ActionDef(40302, targeting: ActionTargeting.None).Lock(4.1);

        internal static readonly ActionDef 死亡轮回_光结算 = new ActionDef(40248, packetByHitCount: true);
        internal static readonly ActionDef 死亡轮回_暗结算 = new ActionDef(40303, packetByHitCount: true);
        internal static readonly ActionDef 无尽顿悟_光读条 = new ActionDef(40249, targeting: ActionTargeting.None).Lock(3.1);
        internal static readonly ActionDef 无尽顿悟_暗读条 = new ActionDef(40304, targeting: ActionTargeting.None).Lock(3.1);

        internal static readonly ActionDef 无尽顿悟_光结算 = new ActionDef(40250, packetByHitCount: true);
    }
}
