using Simulant.Content.U6a.StatusDefs;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6a.ActionDefs
{
    internal static partial class Actions
    {
        internal static readonly ActionDef 真龙爪击_圣龙 = new ActionDef(27938);
        internal static readonly ActionDef 真龙爪击_邪龙 = new ActionDef(27946);

        /// <summary>邪龙一侧结算交错吐息，圣龙一侧结算正面神圣吐息。</summary>
        internal static readonly ActionDef 邪龙的吐息_交错 = new ActionDef(27954);
        /// <summary>圣龙也读普通时结算暗天球，圣龙读交错时结算正面黑暗吐息。</summary>
        internal static readonly ActionDef 邪龙的吐息_普通 = new ActionDef(27955);
        /// <summary>圣龙一侧结算交错吐息，邪龙一侧结算正面黑暗吐息。</summary>
        internal static readonly ActionDef 圣龙的吐息_交错 = new ActionDef(27956);
        /// <summary>邪龙也读普通时结算神圣球，邪龙读交错时结算正面神圣吐息。</summary>
        internal static readonly ActionDef 圣龙的吐息_普通 = new ActionDef(27957);
        /// <summary>双龙吐息期间由场中木人施放，覆盖距场中 20 至 35 米的区域。</summary>
        internal static readonly ActionDef 冰结环 = new ActionDef(27960, packetByHitCount: true)
        {
            OmenDelay = 1,
            HitStatus = Statuses.伤害降低.Delay(19.0 / 30)
        };

        /// <summary>邪龙朝三名连线者各放一道扇形。按各人实际受击顺序处理升温与结冰。</summary>
        internal static readonly ActionDef 火焰吐息 = new ActionDef(27958, packetByHitCount: true)
        {
            ConeAngle = 15,
            HitStatus = Statuses.火属性耐性大幅降低,
            KeepExistingHitStatus = true
        };
        /// <summary>圣龙朝三名连线者各放一道扇形。按各人实际受击顺序处理结冰与升温。</summary>
        internal static readonly ActionDef 寒冰吐息 = new ActionDef(27959, packetByHitCount: true)
        {
            ConeAngle = 15,
            HitStatus = Statuses.冰属性耐性大幅降低,
            KeepExistingHitStatus = true
        };
        /// <summary>双龙均读普通吐息时，以邪龙起读时的目标为中心结算半径 6 米的圆。</summary>
        internal static readonly ActionDef 暗天球 = new ActionDef(27961);
        /// <summary>双龙均读普通吐息时，以圣龙起读时的目标为中心结算半径 6 米的圆。</summary>
        internal static readonly ActionDef 神圣球 = new ActionDef(27962);

        /// <summary>圣龙读交错时，邪龙向正面施放，完整张角暂取 30°。</summary>
        internal static readonly ActionDef 黑暗吐息 = new ActionDef(27963) { ConeAngle = 30 };
        /// <summary>邪龙读交错时，圣龙向正面施放，完整张角暂取 30°。</summary>
        internal static readonly ActionDef 神圣吐息 = new ActionDef(27964) { ConeAngle = 30 };
        /// <summary>龙起读交错时锁定当前目标，木人以该目标为中心结算半径 15 米的圆。</summary>
        internal static readonly ActionDef 交错吐息 = new ActionDef(27965, packetByHitCount: true);

        /// <summary>以一名输出队员为中心，只有一人获得誓言，其余命中者获得灼伤。</summary>
        internal static readonly ActionDef 灭杀的誓言_初次 = new ActionDef(27952, packetByHitCount: true);
        /// <summary>誓言到期时在持有者周围 5 米内选人，排除本人。仅一人接誓，其余命中者获得灼伤。</summary>
        internal static readonly ActionDef 灭杀的誓言_续传 = new ActionDef(27953, packetByHitCount: true);
        /// <summary>两条龙失誓时共用的木人演出，伤害提高和受伤减轻施加给失誓的龙。</summary>
        internal static readonly ActionDef 失誓演出 = new ActionDef(27951);

        internal static readonly ActionDef 无尽轮回_圣龙读条 = new ActionDef(27969);
        internal static readonly ActionDef 无尽轮回_邪龙读条 = new ActionDef(27971);
        /// <summary>每轮双龙各选一名不同的治疗，读完约 0.2 秒后分别判定半径 4 米的分摊。</summary>
        internal static readonly ActionDef 无尽轮回_圣龙分摊 = new ActionDef(27970, packetByHitCount: true)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(3)
        };
        /// <summary>邪龙以本轮另一名治疗为中心分摊，单独判定半径 4 米内的队员。</summary>
        internal static readonly ActionDef 无尽轮回_邪龙分摊 = new ActionDef(27972, packetByHitCount: true)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(3)
        };

        /// <summary>攻击南半场（左翼）、近死刑</summary>
        internal static readonly ActionDef 神圣之翼_南近读条 = new ActionDef(27939);
        /// <summary>攻击南半场（左翼）、远死刑</summary>
        internal static readonly ActionDef 神圣之翼_南远读条 = new ActionDef(27940);
        /// <summary>攻击北半场（右翼）、近死刑</summary>
        internal static readonly ActionDef 神圣之翼_北近读条 = new ActionDef(27942);
        /// <summary>攻击北半场（右翼）、远死刑</summary>
        internal static readonly ActionDef 神圣之翼_北远读条 = new ActionDef(27943);

        /// <summary>圣龙朝西，从东西中线向南覆盖 22 米。另用神圣之羽结算两次死刑。</summary>
        internal static readonly ActionDef 神圣之翼_左翼判定 = new ActionDef(27941, packetByHitCount: true)
        {
            Area = ActionArea.Rectangle(50, 44, RectangleSide.Left),
            HitStatus = Statuses.伤害降低.Delay(16.0 / 30)
        };
        /// <summary>圣龙朝西，从东西中线向北覆盖 22 米。另用神圣之羽结算两次死刑。</summary>
        internal static readonly ActionDef 神圣之翼_右翼判定 = new ActionDef(27944, packetByHitCount: true)
        {
            Area = ActionArea.Rectangle(50, 44, RectangleSide.Right),
            HitStatus = Statuses.伤害降低.Delay(16.0 / 30)
        };
        /// <summary>按神圣之翼读条选距圣龙最近或最远的两名存活队员，各结算半径 10 米的圆。仅剩一人时两发都点同一人。</summary>
        internal static readonly ActionDef 神圣之羽 = new ActionDef(27945, packetByHitCount: true);

        /// <summary>火珠阶段的起手演出，后续由三批猩红之珠各自施放烈焰十字爆。</summary>
        internal static readonly ActionDef 邪念之炎 = new ActionDef(27973);
        /// <summary>每批三颗猩红之珠分别以自身为中心判定十字范围。</summary>
        internal static readonly ActionDef 烈焰十字爆 = new ActionDef(26409, packetByHitCount: true)
        {
            OmenDelay = 3,
            HitStatus = Statuses.伤害降低.Delay(5.0 / 30)
        };
        /// <summary>以读条目标为中心进行第一次分摊，命中后另取该目标的位置生成残圈。</summary>
        internal static readonly ActionDef 死亡轮回_首击 = new ActionDef(27974);
        /// <summary>首击后再分摊三次，每次重新选人，允许重复选中同一人。</summary>
        internal static readonly ActionDef 死亡轮回_追击 = new ActionDef(27975);

        /// <summary>邪龙读条 5.2 秒，南北两侧的木人同时起读，伤害分别由木人结算。</summary>
        internal static readonly ActionDef 燃烧之翼_本体 = new ActionDef(27947);
        /// <summary>两个木人分别从 (78, 85.5) 和 (78, 114.5) 向东读条 6.2 秒，各覆盖长 50 米、宽 21 米的矩形，中间安全。</summary>
        internal static readonly ActionDef 燃烧之翼_判定 = new ActionDef(27948, packetByHitCount: true)
        {
            OmenDelay = 5.5f,
            HitStatus = Statuses.伤害降低.Delay(16.0 / 30)
        };
        /// <summary>邪龙读条 5.2 秒，中线木人同时起读，伤害由木人结算。</summary>
        internal static readonly ActionDef 燃烧之尾_本体 = new ActionDef(27949);
        /// <summary>一个木人从 (78, 100) 向东读条 6.2 秒，覆盖长 50 米、宽 16 米的矩形，两侧安全。</summary>
        internal static readonly ActionDef 燃烧之尾_判定 = new ActionDef(27950, packetByHitCount: true)
        {
            OmenDelay = 5.5f,
            HitStatus = Statuses.伤害降低.Delay(16.0 / 30)
        };

        /// <summary>状态到期时以持有者为中心结算半径 5 米的分散，排除持有者本人。</summary>
        internal static readonly ActionDef 复仇之炎 = new ActionDef(29739);
        /// <summary>状态到期时以持有者为中心结算半径 4 米的双人分摊。</summary>
        internal static readonly ActionDef 同归于尽之炎 = new ActionDef(29740, packetByHitCount: true)
        {
            HitStatus = Statuses.火属性耐性大幅降低
        };
        /// <summary>同归于尽之炎分摊失败后追加范围爆炸，命中者除火耐降低外还要附加伤害降低。</summary>
        internal static readonly ActionDef 同归于尽之爆炎 = new ActionDef(29741)
        {
            HitStatus = Statuses.火属性耐性大幅降低
        };

        /// <summary>双俯冲时沿冲锋方向取最前方的命中者施加火伤，并解除命中者的冻结。</summary>
        internal static readonly ActionDef 邪炎俯冲 = new ActionDef(27966, packetByHitCount: true);
        /// <summary>双俯冲时沿冲锋方向取最前方的命中者施加冻伤，并解除命中者的热病。</summary>
        internal static readonly ActionDef 圣力俯冲 = new ActionDef(27967, packetByHitCount: true);
        /// <summary>双俯冲后两条龙各自播放落地演出。</summary>
        internal static readonly ActionDef 空降_本体 = new ActionDef(27968);
        /// <summary>空降演出约 0.9 秒后，两个木人从各自的落点独立结算伤害。</summary>
        internal static readonly ActionDef 空降_伤害 = new ActionDef(28903, packetByHitCount: true);
        /// <summary>空降后仍存活的龙各自开始 24.7 秒的狂暴读条。</summary>
        internal static readonly ActionDef 绝命怒嚎_双龙 = new ActionDef(27937);

        internal static readonly ActionDef 场外攻击_远程 = new ActionDef(872);
        internal static readonly ActionDef 场外冰结 = new ActionDef(29751);
    }
}
