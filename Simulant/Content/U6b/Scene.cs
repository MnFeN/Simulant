using Simulant.Content.U6b.EntityDefs;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Simulation.Runtime;
using Simulant.Simulation;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b
{
    /// <summary>绝欧米茄的阶段定义与本轮首领准备。</summary>
    [SimTerritory(1122)]
    public sealed class Scene : SimScene
    {
        internal const string WaymarkOrder = "A4D3C2B1";
        public static readonly WaymarkLayout Waymarks = WaymarkLayout.Center(100, 100, 0).Circle(WaymarkOrder, true, 13);

        [PhaseSelectionOrder(1)]
        public static readonly PhaseData P1;
        [PhaseSelectionOrder(2)]
        public static readonly PhaseData P2;
        [PhaseSelectionOrder(3)]
        public static readonly PhaseData P3;
        [PhaseSelectionOrder(4)]
        public static readonly PhaseData P4;
        [PhaseSelectionOrder(5)]
        public static readonly PhaseData P5;
        [PhaseSelectionOrder(6)]
        public static readonly PhaseData P6;

        static Scene()
        {
            var mapEffects = Enumerable.Repeat<ushort?>(0x4, 0x16).ToList();
            mapEffects[0] = 0x1; // 电网

            P1 = new PhaseData("P1", 77, 962, mapEffects);

            var p2Effects = mapEffects.ToList();
            p2Effects[0x0A] = 0x1; // 场外赤道面上的符文特效
            P2 = new PhaseData("P2", 78, 963, p2Effects);

            var p3Effects = mapEffects.ToList();
            p3Effects[0x0B] = 0x1; // 包住场地的黑球特效，只出现几秒。似乎只在转入 P3 调用 0x2 的时候有特效，0x1 对应的立刻生成没有任何变化，不过还是写一下
            P3 = new PhaseData("P3", 79, 950, p3Effects);

            var p4Effects = mapEffects.ToList();
            p4Effects[0x14] = 0x1; // 场外赤道面马赛克特效
            P4 = new PhaseData("P4", 89, 950, p4Effects);

            var p5Effects = mapEffects.ToList();
            P5 = new PhaseData("P5", 174, 964, p5Effects);

            var p6Effects = mapEffects.ToList();
            P6 = new PhaseData("P6", 175, 951, p6Effects);
        }

        internal Scene(PluginHost host, SimEntityManager entities) : base(host, entities)
        {
        }

        internal static readonly Vector2 Center = new Vector2(100, 100);

        internal SimActor OmegaP1 { get; private set; }
        /// <summary>P3 和 P4 共用的欧米茄本体，强制重启时不重新生成。</summary>
        internal SimActor OmegaP34 { get; private set; }
        internal SimActor OmegaP6 { get; private set; }

        internal void PrepareP1Omega(bool manualStart = false)
            => OmegaP1 = SpawnEnemy(Npcs.欧米茄_P1, manualStart ? Center + Polar(10, π) : Center, 0);

        internal void StartP1Combat()
            => OmegaP1.SetPartyEnmity(100, 90, 30, 30, 50, 50, 50, 50);

        internal void PrepareP3Omega()
            => OmegaP34 = SpawnEnemy(Npcs.欧米茄_P3, Center, πf);

        internal void PrepareP4Omega()
            => OmegaP34 = SpawnEnemy(Npcs.欧米茄_P4, Center, πf);

        internal void StartP34Combat()
        {
            OmegaP34.SetPartyEnmity(100, 90, 30, 30, 50, 50, 50, 50);
            OmegaP34.FollowTopEnmity = EnmityFollowMode.FacingOnly;
        }

        internal void PrepareP6Omega()
            => OmegaP6 = SpawnEnemy(Npcs.欧米茄_P6, Center, πf);

        internal void StartP6Combat()
            => OmegaP6.SetPartyEnmity(100, 90, 30, 30, 50, 50, 50, 50);
    }
}
