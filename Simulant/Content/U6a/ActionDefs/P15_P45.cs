using Simulant.Content.U6a.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6a.ActionDefs
{
    internal static partial class Actions
    {
        /// <summary>格里诺吸引全队，眩晕按本次受击次序分别生效。</summary>
        internal static readonly ActionDef 空间牢狱_吸引 = new ActionDef(25313)
        {
            HitStatus = Statuses.眩晕_空间牢狱
        }.Attract(89);
        /// <summary>牢狱存在期间，木人以格里诺所在位置为中心，每隔约 0.35 秒判定一次围栏外侧。</summary>
        internal static readonly ActionDef 空间牢狱_月环 = new ActionDef(25580, packetByHitCount: true) { InnerRadius = 10 };

        /// <summary>泽菲兰投枪时仅奥尔什方受击。后续冲击波由枪实体独立结算。</summary>
        internal static readonly ActionDef 战女神之枪_挡枪 = new ActionDef(25314, targeting: ActionTargeting.Single, packetByHitCount: true);

        /// <summary>P1.5、P4.5 奥尔什方挡枪后产生的持续 AoE。</summary>
        /// <remarks>对队员造成魔法伤害，对奥尔什方每跳固定扣除最大血量的 15%。</remarks>
        internal static readonly ActionDef 冲击波_挡枪 = new ActionDef(25315);

        /// <summary>营救时对奥尔什方和队员均造成魔法伤害，分别计算减伤和护盾。</summary>
        /// <remarks>切换到此技能后，坦克极限技到期只影响伤害，不会切回挡枪的冲击波。</remarks>
        internal static readonly ActionDef 冲击波_营救 = new ActionDef(25368, targetCapacity: 16);

        /// <summary>沙里贝尔读完后按范围结算，候选人包括小队和奥尔什方。</summary>
        internal static readonly ActionDef 纯洁心灵 = new ActionDef(25316);
        /// <summary>阿代尔斐尔以自身为演出目标，守护和进攻两个状态都给沙里贝尔。</summary>
        internal static readonly ActionDef 苍穹光翼 = new ActionDef(25366, targeting: ActionTargeting.Single, packetByHitCount: true);
        /// <summary>一次选出距沙里贝尔最近的两人，朝每人各放一道扇形。实际命中者获得光耐降低和苍穹刻印。</summary>
        internal static readonly ActionDef 光翼闪 = new ActionDef(25369, packetByHitCount: true) { ConeAngle = 30 };
        /// <summary>刻印自然到期时才锁定持有者脚下的位置，随后由木人在该处读条。</summary>
        internal static readonly ActionDef 苍穹刻印 = new ActionDef(25370)
        {
            HitStatus = Statuses.伤害降低.Delay(0.4)
        };

        /// <summary>战女神之枪被击破时取消读条，由奥尔什方另行播放获救动作。</summary>
        internal static readonly ActionDef 贯穿 = new ActionDef(26971);
        internal static readonly ActionDef 奥尔什方获救 = new ActionDef(25367);
    }
}
