using Simulant.Content.U6a.EntityDefs;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Simulation.Runtime;
using Simulant.Simulation;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6a
{
    /// <summary>绝龙诗的阶段定义与本轮首领准备。</summary>
    [SimTerritory(968)]
    public sealed class Scene : SimScene
    {
        internal static readonly Vector2 Center = new Vector2(100, 100);

        /// <summary>幻想龙诗绝境战专用的 DirectorUpdate 子命令，对应 a1 为 0x8003759A 时的 a2。</summary>
        /// <remarks>解析插件会过滤这三个编号，不生成 ACT 的 Director 0x21 日志。</remarks>
        internal enum DragonsongCommand : uint
        {
            /// <summary>本机播放 VFX 1285，延迟 a3 × 0.1 秒显示文本 32613。a4 的用途待确认。</summary>
            Miracle = 0,
            /// <summary>本机播放 VFX 1286，延迟 a3 × 0.1 秒显示文本 32600。a4 的用途待确认。</summary>
            AlternateFuture = 1,
            /// <summary>本机播放 VFX 1318。</summary>
            RewindVfx = 2
        }

        [PhaseSelectionOrder(1)]
        public static readonly PhaseData P1;
        [PhaseSelectionOrder(2)]
        public static readonly PhaseData P2;
        [PhaseSelectionOrder(2.5)]
        public static readonly PhaseData P2万物终结;
        [PhaseSelectionOrder(3)]
        public static readonly PhaseData P3;
        [PhaseSelectionOrder(4)]
        public static readonly PhaseData P4;
        [PhaseSelectionOrder(4.5)]
        public static readonly PhaseData P45;
        [PhaseSelectionOrder(5)]
        public static readonly PhaseData P5;
        [PhaseSelectionOrder(6)]
        public static readonly PhaseData P6;
        [PhaseSelectionOrder(6.5)]
        public static readonly PhaseData P6转场;
        [PhaseSelectionOrder(7)]
        public static readonly PhaseData P7;
        [PhaseSelectionOrder(99.9)]
        public static readonly PhaseData Complete;

        static Scene()
        {
            // 0 至 7 为从正北起顺时针排列的龙眼，8 为场外的赫拉斯瓦尔格。
            var hidden = Enumerable.Repeat<ushort?>(4, 9).ToArray();
            var hraesvelgr = hidden.ToArray();
            hraesvelgr[8] = 1;

            P1 = new PhaseData("P1 教皇厅", 2, 920, hidden);
            P2 = new PhaseData("P2 骑神托尔丹", 45, 921, hidden);
            P2万物终结 = new PhaseData("P2 万物终结", 44, 921, hidden);
            P3 = new PhaseData("P3 尼德霍格", 66, 922, hraesvelgr);
            P4 = new PhaseData("P4 龙眼", 3, 923, hraesvelgr);
            P45 = new PhaseData("P4.5 营救奥尔什方", 2, 924, hidden);
            P5 = new PhaseData("P5 骑神托尔丹", 46, 925, hidden);
            P6 = new PhaseData("P6 双龙", 3, 926, hidden);
            P6转场 = new PhaseData("P6 → P7 转场", 170, 926, hidden);
            P7 = new PhaseData("P7 龙威骑神托尔丹", 47, 907, hidden);
            Complete = new PhaseData("过本", 105, 18, hidden);
        }

        internal Scene(PluginHost host, SimEntityManager entities) : base(host, entities)
        {
        }

        internal SimActor 骑神托尔丹 { get; private set; }
        internal SimActor 暗鳞黑龙 { get; private set; }
        /// <summary>白龙，施放洁白俯冲和救世之翼。</summary>
        internal SimActor 维德弗尼尔 { get; private set; }
        /// <summary>旋风龙，施放旋风冲和苍天火液。</summary>
        internal SimActor 维德佛尔尼尔 { get; private set; }

        internal SimActor 圣骑士格里诺 { get; private set; }
        internal SimActor 圣骑士沙里贝尔 { get; private set; }
        /// <summary>风枪时位于旋风龙右侧，对连线目标施放螺旋枪。</summary>
        internal SimActor 圣骑士伊尼亚斯 { get; private set; }
        /// <summary>风枪时跳到蓝标目标所在位置施放穿天。</summary>
        internal SimActor 圣骑士波勒克兰 { get; private set; }
        /// <summary>风枪时位于旋风龙左侧，对连线目标施放螺旋枪。</summary>
        internal SimActor 圣骑士韦尔吉纳 { get; private set; }
        internal SimActor 圣骑士努德内 { get; private set; }
        internal SimActor 圣骑士泽菲兰 { get; private set; }
        internal SimActor 圣骑士盖里克 { get; private set; }
        internal SimActor[] 至天骑士团 { get; private set; }

        /// <summary>准备骑神、三龙和本轮的五名骑士。风枪和死刻各有三名不同的骑士在南侧登场。</summary>
        internal void PrepareThordanP5(uint hp, bool windSpear)
        {
            var boss = Npcs.骑神托尔丹_转场.At(Center, hp: hp, targetable: true);
            boss.DisplayFlags = NetworkNpcSpawnSpec.DefaultDisplayFlags;
            var actors = EntityManager.PrepareNpcs(new[]
            {
                boss,
                FacingCenter(Npcs.暗鳞黑龙, 15, 0),
                FacingCenter(Npcs.维德弗尼尔, 15, 2),
                FacingCenter(Npcs.维德佛尔尼尔, 15, 6),
                FacingCenter(Npcs.圣骑士格里诺, 12, 1),
                FacingCenter(Npcs.圣骑士沙里贝尔, 12, 7),
                FacingCenter(windSpear ? Npcs.圣骑士伊尼亚斯 : Npcs.圣骑士努德内, 12, 3),
                FacingCenter(windSpear ? Npcs.圣骑士波勒克兰 : Npcs.圣骑士泽菲兰, 12, 4),
                FacingCenter(windSpear ? Npcs.圣骑士韦尔吉纳 : Npcs.圣骑士盖里克, 12, 5)
            });
            骑神托尔丹 = actors[0];
            暗鳞黑龙 = actors[1];
            维德弗尼尔 = actors[2];
            维德佛尔尼尔 = actors[3];
            圣骑士格里诺 = actors[4];
            圣骑士沙里贝尔 = actors[5];
            至天骑士团 = actors.Skip(4).ToArray();
            if (windSpear)
            {
                圣骑士伊尼亚斯 = actors[6];
                圣骑士波勒克兰 = actors[7];
                圣骑士韦尔吉纳 = actors[8];
            }
            else
            {
                圣骑士努德内 = actors[6];
                圣骑士泽菲兰 = actors[7];
                圣骑士盖里克 = actors[8];
            }

            NetworkNpcSpawnSpec FacingCenter(EntityDef actor, float radius, int dir8)
            {
                // 单练从至天之阵释放开始，三龙和骑士在读条前就已登场。
                actor.DisplayFlags = NetworkNpcSpawnSpec.DefaultDisplayFlags;
                return actor.At(Center + PolarDir8(radius, dir8), (float)(dir8 + 4).Dir8ToRad());
            }
        }

        /// <summary>离场期间先同步位置和朝向，显现动作按各自的时间轴播放。</summary>
        internal void PositionP5(SimActor actor, Vector2 position)
            => actor.ActorSetPos(new Vector3(position, 0), (float)(Center - position).Heading());

        internal void LandThordanP5()
        {
            骑神托尔丹.SetTargetable(true);
            SetCombatTarget(骑神托尔丹);
        }

        internal SimActor 龙威骑神托尔丹 { get; private set; }
        internal SimActor 阿尔菲诺 { get; private set; }
        internal SimActor 埃斯蒂尼安 { get; private set; }
        internal SimActor 邪龙左眼 { get; private set; }
        internal SimActor 邪龙右眼 { get; private set; }

        internal void PrepareThordan(Vector2 position, float heading)
            => 龙威骑神托尔丹 = SpawnEnemy(Npcs.龙威骑神托尔丹, position, heading);

        /// <summary>新旧两名托尔丹在北侧同点面南，旧形态仅参与转场。</summary>
        internal void PrepareThordanTransition(Vector2 position)
        {
            var actors = EntityManager.PrepareNpcs(new[]
            {
                Npcs.骑神托尔丹_转场.At(position),
                Npcs.龙威骑神托尔丹_转场.At(position)
            });
            骑神托尔丹 = actors[0];
            龙威骑神托尔丹 = actors[1];
        }

        /// <summary>单独播放转场时，补齐双龙结束时已经在场的角色。</summary>
        internal void PrepareDragonEyes()
        {
            var actors = EntityManager.PrepareNpcs(new[]
            {
                Npcs.阿尔菲诺.At(new Vector3(107, 108, 0.2f), 159.4f.Deg()),
                Npcs.埃斯蒂尼安.At(new Vector2(100, 100)),
                Npcs.邪龙左眼.At(new Vector3(110, 100, 0.2f), -63.1f.Deg()),
                Npcs.邪龙右眼.At(new Vector3(90, 100, 0.2f), 62.7f.Deg(), Npcs.邪龙右眼.MaxHp / 2)
            });
            阿尔菲诺 = actors[0];
            埃斯蒂尼安 = actors[1];
            邪龙左眼 = actors[2];
            邪龙右眼 = actors[3];
        }

        internal void StartThordanCombat((int MT, int ST) tanks)
            => 龙威骑神托尔丹.SetPartyEnmity(tanks.MT, tanks.ST, 3, 3, 5, 5, 4, 4);

        internal (int First, int Second) EnmitySlots()
        {
            var order = 龙威骑神托尔丹.GetPartyEnmityOrder();
            return (Party.IndexOf(order[0]), Party.IndexOf(order[1]));
        }
    }
}
