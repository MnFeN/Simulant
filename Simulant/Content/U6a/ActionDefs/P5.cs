using Simulant.Content.U6a.StatusDefs;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6a.ActionDefs
{
    internal static partial class Actions
    {
        /// <summary>骑神再临开场，三龙连向托尔丹时由托尔丹对自身施放。</summary>
        internal static readonly ActionDef 圣徒洗礼 = new ActionDef(27526).Lock(3.1);
        /// <summary>三龙连线结束后，托尔丹为自身施加圣剑的加护。</summary>
        internal static readonly ActionDef 龙眼之光 = new ActionDef(27527)
        {
            HitStatus = Statuses.圣剑的加护
        }.Lock(3.1);

        internal static readonly ActionDef 至天之阵风枪 = new ActionDef(27529).Lock(3.1);
        /// <summary>维德佛尔尼尔向前攻击长 60 米、宽 10 米的矩形区域，旋风物件在冲锋结算后另行取点。</summary>
        internal static readonly ActionDef 旋风冲 = new ActionDef(27531, packetByHitCount: true)
        {
            HitStatus = Statuses.伤害降低.Delay(20.0 / 30)
        }.Knockback(8);

        /// <summary>用 <c>hits</c> 指定两名获得雷翼的队员，技能表的 80 米范围不参与选人。</summary>
        internal static readonly ActionDef 雷光链_点名 = new ActionDef(27535, targeting: ActionTargeting.None)
        {
            HitStatus = Statuses.雷翼
        };
        /// <summary>风枪的两名骑士各自冲向最终接线者，判定宽 16 米的冲锋路径，长度由起点和目标位置决定。</summary>
        internal static readonly ActionDef 螺旋枪 = new ActionDef(27530, packetByHitCount: true)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(12)
        };

        /// <summary>波勒克兰在蓝标落点结算半径 24 米的圆。除 12 秒魔法受伤加重外，命中者还要附加 3 秒物理受伤加重。</summary>
        internal static readonly ActionDef 穿天_风枪 = new ActionDef(29346, packetByHitCount: true)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(12)
        };

        /// <summary>触发后在旋风中心结算半径 8 米的伤害，触发者致死，只有被波及的队员受到击退。</summary>
        internal static readonly ActionDef 旋风 = new ActionDef(27532, packetByHitCount: true)
        {
            Area = ActionArea.Circle(8)
        }.Knockback(111, fromTarget: true);
        internal static readonly ActionDef 阿斯卡隆之仁_揭示起手 = new ActionDef(25546);
        /// <summary>八个木人分别以自身朝向瞬发扇形，命中附加物理受伤加重。</summary>
        internal static readonly ActionDef 阿斯卡隆之仁_揭示扇形 = new ActionDef(25547, packetByHitCount: true)
        {
            ConeAngle = 30,
            HitStatus = Statuses.物理受伤加重.Duration(3),
            KeepExistingHitStatus = true
        };

        /// <summary>沙里贝尔与第一道追击同时起读，四次伤害由木人分别结算。</summary>
        internal static readonly ActionDef 圣坛核爆_本体 = new ActionDef(25572);
        /// <summary>每隔约 1.5 秒起读一次，共四次。每次起读时锁定追击目标的当前位置，结算半径 8 米。</summary>
        internal static readonly ActionDef 圣坛核爆_追击 = new ActionDef(25573)
        {
            HitStatus = Statuses.伤害降低.Delay(0.8)
        };
        /// <summary>风枪期间连续五次追击，分别记录地面落点供火圈生成。</summary>
        internal static readonly ActionDef 苍天火液 = new ActionDef(27537);
        /// <summary>风枪时暗鳞黑龙与白龙瞄准同一绿标，死刻时只有黑龙俯冲。</summary>
        internal static readonly ActionDef 漆黑俯冲 = new ActionDef(27533, packetByHitCount: true)
        {
            HitStatus = Statuses.伤害降低.Delay(0.8, 4.0 / 30)
        }.Knockback(8);
        /// <summary>维德弗尼尔从另一侧瞄准风枪绿标，与漆黑俯冲分别判定长 48 米、宽 20 米的矩形。</summary>
        internal static readonly ActionDef 洁白俯冲 = new ActionDef(27534, packetByHitCount: true)
        {
            HitStatus = Statuses.伤害降低.Delay(0.8, 4.0 / 30)
        }.Knockback(8);

        /// <summary>雷翼到期时以持有者为中心结算，排除本人。命中者除麻痹外还要附加伤害降低。</summary>
        internal static readonly ActionDef 雷光链_到期 = new ActionDef(27536, packetByHitCount: true)
        {
            Area = ActionArea.Circle(5),
            HitStatus = Statuses.麻痹.Duration(45).Delay(0.3, 4.0 / 30)
        };

        internal static readonly ActionDef 至天之阵死刻 = new ActionDef(27538).Lock(3.1);
        /// <summary>用 <c>hits</c> 指定四名获得死亡宣告的队员，另外四人负责放置救世之翼白圈。</summary>
        internal static readonly ActionDef 死亡风暴 = new ActionDef(27540, targeting: ActionTargeting.None)
        {
            HitStatus = Statuses.死亡宣告
        };
        /// <summary>泽菲兰沿自身朝向攻击长 50 米、宽 10 米的矩形区域。</summary>
        internal static readonly ActionDef 战女神之枪_死刻 = new ActionDef(27539);
        /// <summary>维德弗尼尔的读条演出。读完后由木人分别锁定四个白圈落点。</summary>
        internal static readonly ActionDef 救世之翼_本体 = new ActionDef(27541);

        /// <summary>起读时锁定一名没有死亡宣告的队员所在的位置。读完后在该处生成白圈，踩圈时才解除死亡宣告。</summary>
        internal static readonly ActionDef 救世之翼_白圈 = new ActionDef(27542, targeting: ActionTargeting.None);
        /// <summary>努德内读完后在距场中 14 米的八个方位各生成一颗流星圣纹。</summary>
        internal static readonly ActionDef 陨石圣星 = new ActionDef(27543);
        /// <summary>未被击破的流星圣纹各自以自身为中心爆炸。</summary>
        internal static readonly ActionDef 陨石冲击 = new ActionDef(27544)
        {
            HitStatus = Statuses.伤害降低.Delay(0.3, 4.0 / 30)
        };

        /// <summary>再临阶段托尔丹的狂暴读条，读条期间仍可因求饶而中断。</summary>
        internal static readonly ActionDef 以太爆发_骑神再临 = new ActionDef(27528);
        /// <summary>托尔丹生命值降至约 3% 时的求饶演出，可在以太爆发读条期间触发。</summary>
        internal static readonly ActionDef 托尔丹求饶 = new ActionDef(26215);
    }
}
