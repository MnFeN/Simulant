using Simulant.Content.U6a.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6a.ActionDefs
{
    internal static partial class Actions
    {
        /// <summary>初战和再临共用的普通攻击，按骑神当前朝向判定正面扇形。</summary>
        internal static readonly ActionDef 骑神攻击 = new ActionDef(25531, packetByHitCount: true) { ConeAngle = 90 }.Lock(1.1);
        internal static readonly ActionDef 骑神移位 = new ActionDef(25540);
        internal static readonly ActionDef 圆桌骑士 = new ActionDef(25581);
        /// <summary>每组三次正面扇形，逐次按骑神当时的朝向结算。</summary>
        internal static readonly ActionDef 阿斯卡隆之威 = new ActionDef(25541, packetByHitCount: true) { ConeAngle = 90 }.Lock(1.7);
        internal static readonly ActionDef 古代爆震 = new ActionDef(25542, packetByHitCount: true).Lock(3.1);
        /// <summary>骑神对当前仇恨目标的单体重击，施加 15 秒斩击耐性降低。</summary>
        internal static readonly ActionDef 天踵 = new ActionDef(25543)
        {
            HitStatus = Statuses.斩击耐性降低
        }.Lock(2.1);
        internal static readonly ActionDef 阿斯卡隆之仁_隐秘起手 = new ActionDef(25544).Lock(2.1);
        /// <summary>八个木人各自读条并判定扇形，命中附加伤害降低。</summary>
        internal static readonly ActionDef 阿斯卡隆之仁_隐秘扇形 = new ActionDef(25545, packetByHitCount: true)
        {
            ConeAngle = 30,
            HitStatus = Statuses.伤害降低.Delay(0.4)
        };
        internal static readonly ActionDef 百雷_读条 = new ActionDef(25548);
        internal static readonly ActionDef 百雷_分散 = new ActionDef(25549, packetByHitCount: true)
        {
            HitStatus = Statuses.雷属性耐性大幅降低,
            KeepExistingHitStatus = true
        };

        internal static readonly ActionDef 苍穹之阵雷枪 = new ActionDef(25555);
        /// <summary>雷枪阶段三名骑士各自朝场中读条，分别判定长 52 米、宽 16 米的矩形。</summary>
        internal static readonly ActionDef 螺旋刺 = new ActionDef(25556)
        {
            OmenDelay = 5,
            HitStatus = Statuses.伤害降低.Delay(1.6)
        }.Knockback(79);
        /// <summary>盖里克的读条演出，与中心圆同时起读。中心和后续四道环由木人结算。</summary>
        internal static readonly ActionDef 沉重冲击_起手 = new ActionDef(25557);
        /// <summary>以盖里克为圆心，先判定半径 6 米的圆，再向外依次判定四道宽 6 米的环。每段命中都附加眩晕和伤害降低。</summary>
        internal static readonly ActionDef 沉重冲击_中心 = new ActionDef(25558, packetByHitCount: true)
        {
            HitStatus = Statuses.眩晕_沉重冲击
        };
        internal static readonly ActionDef 沉重冲击_第一环 = new ActionDef(25559, packetByHitCount: true)
        {
            InnerRadius = 6,
            HitStatus = Statuses.眩晕_沉重冲击
        };
        internal static readonly ActionDef 沉重冲击_第二环 = new ActionDef(25560, packetByHitCount: true)
        {
            InnerRadius = 12,
            HitStatus = Statuses.眩晕_沉重冲击
        };
        internal static readonly ActionDef 沉重冲击_第三环 = new ActionDef(25561, packetByHitCount: true)
        {
            InnerRadius = 18,
            HitStatus = Statuses.眩晕_沉重冲击
        };
        internal static readonly ActionDef 沉重冲击_第四环 = new ActionDef(25562, packetByHitCount: true)
        {
            InnerRadius = 24,
            HitStatus = Statuses.眩晕_沉重冲击
        };
        internal static readonly ActionDef 空间破碎_本体 = new ActionDef(25563);
        /// <summary>格里诺起读后由八个木人各自结算。命中者除加重外还要附加伤害降低。</summary>
        internal static readonly ActionDef 空间破碎_圆形 = new ActionDef(25564)
        {
            HitStatus = Statuses.加重.Delay(0.6)
        };
        /// <summary>三名骑士分别落在三个标记点。除 6 秒物理受伤加重外，命中者还要附加 3 秒魔法受伤加重。</summary>
        internal static readonly ActionDef 穿天_雷枪 = new ActionDef(25565, packetByHitCount: true)
        {
            HitStatus = Statuses.物理受伤加重.Duration(6),
            KeepExistingHitStatus = true
        };
        internal static readonly ActionDef 邪龙魔炎_读条 = new ActionDef(25550);
        /// <summary>以未被穿天标记的一名队员为中心，判定半径 8 米的分摊。</summary>
        internal static readonly ActionDef 邪龙魔炎_分摊 = new ActionDef(25551, packetByHitCount: true);

        internal static readonly ActionDef 苍穹之阵圣杖 = new ActionDef(25569);
        internal static readonly ActionDef 龙眼之邪_读条 = new ActionDef(25552);
        /// <summary>从骑神所在位置判定凝视，面向骑神的队员受到恐慌和伤害降低。</summary>
        internal static readonly ActionDef 龙眼之邪_凝视 = new ActionDef(25553, targeting: ActionTargeting.Gaze)
        {
            HitStatus = Statuses.恐慌.Delay(5.0 / 30)
        };
        /// <summary>从场外龙眼所在位置独立判定凝视，面向龙眼的队员受到恐慌和伤害降低。</summary>
        internal static readonly ActionDef 邪龙目光 = new ActionDef(25554, targeting: ActionTargeting.Gaze)
        {
            HitStatus = Statuses.恐慌.Delay(19.0 / 30, 4.0 / 30)
        };
        /// <summary>两名骑士各冲锋三次，各自沿途生成九颗光明晶球。</summary>
        internal static readonly ActionDef 光芒剑_圣杖 = new ActionDef(25570)
        {
            HitStatus = Statuses.伤害降低.Delay(11.0 / 30)
        };
        /// <summary>泽菲兰依次跳向两名标记者，交替四次，每次在落点判定半径 6 米的分摊。</summary>
        internal static readonly ActionDef 神圣裂斩 = new ActionDef(25571, packetByHitCount: true)
        {
            HitStatus = Statuses.物理受伤加重.Duration(2).Delay(19.0 / 30, 0.0444)
        };

        internal static readonly ActionDef 信仰_雷枪读条 = new ActionDef(25566);
        internal static readonly ActionDef 信仰_雷枪塔 = new ActionDef(25567);
        internal static readonly ActionDef 信仰_圣杖一读条 = new ActionDef(29563);
        internal static readonly ActionDef 信仰_圣杖一塔 = new ActionDef(29564);
        internal static readonly ActionDef 信仰_圣杖二读条 = new ActionDef(28650);
        internal static readonly ActionDef 信仰_圣杖二塔 = new ActionDef(28651);
        /// <summary>雷枪与圣杖共用。每座无人踩的信仰塔约 2 秒后在原地追加范围攻击，命中者还要附加伤害降低。</summary>
        internal static readonly ActionDef 永恒信仰 = new ActionDef(25568, packetByHitCount: true)
        {
            HitStatus = Statuses.麻痹.Delay(0.2, 4.0 / 30)
        };

        internal static readonly ActionDef 严冬风暴_读条 = new ActionDef(25574);
        /// <summary>四次双人分摊，主目标同为四名输出或同为两名坦克和两名治疗。</summary>
        internal static readonly ActionDef 严冬风暴_分摊 = new ActionDef(25575)
        {
            HitStatus = Statuses.冰属性耐性大幅降低
        };
        internal static readonly ActionDef 神圣彗星_读条 = new ActionDef(25576);
        /// <summary>两名标记者各引导七颗彗星，逐颗以落点为中心结算半径 20 米的伤害。</summary>
        internal static readonly ActionDef 神圣彗星_落地 = new ActionDef(25577, packetByHitCount: true);
        /// <summary>相邻彗星距离过近时，由彗星追加的范围爆炸。</summary>
        internal static readonly ActionDef 神圣星屑冲击 = new ActionDef(25578, packetByHitCount: true)
        {
            HitStatus = Statuses.伤害降低.Delay(0.8, 4.0 / 30)
        };
        internal static readonly ActionDef 苍穹火刑_读条 = new ActionDef(28590);
        /// <summary>在距场中 12 米的四个斜角方向各结算一个半径 7 米的圆。</summary>
        internal static readonly ActionDef 苍穹火刑_圆形 = new ActionDef(28591);
        /// <summary>与四个地面圆同时结算，以场中为圆心，覆盖距场中 15 至 30 米的区域。</summary>
        internal static readonly ActionDef 苍穹火刑_月环 = new ActionDef(28592);

        internal static readonly ActionDef 万物终结_起手 = new ActionDef(25532);
        /// <summary>托尔丹的本体演出，后续由木人独立结算万物终结的伤害。</summary>
        internal static readonly ActionDef 万物终结_本体 = new ActionDef(25533);
        internal static readonly ActionDef 万物终结_伤害 = new ActionDef(25534);
        internal static readonly ActionDef 万物终结_回场 = new ActionDef(25535);
        /// <summary>首刀朝骑神右侧 60°，随后每刀逆时针转 120°。</summary>
        internal static readonly ActionDef 奋力一挥_右起 = new ActionDef(25536).Lock(5.1);
        /// <summary>首刀朝骑神左侧 60°，随后每刀顺时针转 120°。</summary>
        internal static readonly ActionDef 奋力一挥_左起 = new ActionDef(25537).Lock(5.1);
        internal static readonly ActionDef 奋力一挥_扇形 = new ActionDef(25538, packetByHitCount: true)
        {
            ConeAngle = 120,
            HitStatus = Statuses.伤害降低.Delay(0.4)
        }.Knockback(3);
        /// <summary>托尔丹在万物终结回场后的狂暴读条。</summary>
        internal static readonly ActionDef 以太爆发_万物终结 = new ActionDef(25539);
    }
}
