using Simulant.Content.U6a.EntityDefs;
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

        internal SimActor ThordanP7 { get; private set; }

        internal void PrepareThordan(Vector2 position, float heading)
            => ThordanP7 = SpawnEnemy(Npcs.龙威骑神托尔丹, position, heading);

        /// <summary>新旧两名托尔丹在北侧同点面南，返回仅参与转场的旧形态。</summary>
        internal SimActor PrepareThordanTransition(Vector2 position)
        {
            var actors = EntityManager.PrepareNpcs(new[]
            {
                Npcs.骑神托尔丹_转场.At(position),
                Npcs.龙威骑神托尔丹_转场.At(position)
            });
            ThordanP7 = actors[1];
            return actors[0];
        }

        /// <summary>单独播放转场时，补齐双龙结束时已经在场的角色。</summary>
        internal (SimActor Alphinaud, SimActor Estinien, SimActor LeftEye, SimActor RightEye) PrepareDragonEyes()
        {
            var actors = EntityManager.PrepareNpcs(new[]
            {
                Npcs.阿尔菲诺.At(new Vector3(107, 108, 0.2f), 159.4f.Deg()),
                Npcs.埃斯蒂尼安.At(new Vector2(100, 100)),
                Npcs.邪龙左眼.At(new Vector3(110, 100, 0.2f), -63.1f.Deg()),
                Npcs.邪龙右眼.At(new Vector3(90, 100, 0.2f), 62.7f.Deg(), Npcs.邪龙右眼.MaxHp / 2)
            });
            return (actors[0], actors[1], actors[2], actors[3]);
        }

        internal void StartThordanCombat((int MT, int ST) tanks)
            => ThordanP7.SetPartyEnmity(tanks.MT, tanks.ST, 3, 3, 5, 5, 4, 4);

        internal (int First, int Second) EnmitySlots()
        {
            var order = ThordanP7.GetPartyEnmityOrder();
            return (Party.IndexOf(order[0]), Party.IndexOf(order[1]));
        }
    }
}
