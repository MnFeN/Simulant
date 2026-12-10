using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Simulation.Runtime;
using Simulant.Simulation;
using System.Numerics;
using System;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U5a
{
    /// <summary>绝亚历山大的阶段定义与本轮首领准备。</summary>
    [SimTerritory(887)]
    public sealed class Scene : SimScene
    {
        public static readonly WaymarkLayout Waymarks = WaymarkLayout.Center(100, 100, 0)
            .At("A", 0, -13.75)
            .At("B", 18, 0)
            .At("C", 0, 13.75)
            .At("D", -13.75, 0)
            .At("1", 6, 0)
            .At("2", 0, 11.35)
            .At("3", 15.5, -2)
            .At("4", 15.5, 2);

        [PhaseSelectionOrder(1)]
        public static readonly PhaseData P1;
        [PhaseSelectionOrder(2)]
        public static readonly PhaseData P2;
        [PhaseSelectionOrder(3)]
        public static readonly PhaseData P3;
        [PhaseSelectionOrder(3.1)]
        public static readonly PhaseData P3时停;
        [PhaseSelectionOrder(4)]
        public static readonly PhaseData P4;

        static Scene()
        {

            // MapEffects:
            // 0: 无效
            // 1: 电网
            // 2: P3 地板 + 背景
            // 3: P3 结尾北侧超大亚历山大
            // 4: P4 场外旋转齿轮
            // 5: P4 地板 + 背景
            // 6: P4 结尾北侧超大亚历山大
            // 7: 场地整体发光，瞬时特效
            P1 = new PhaseData(
                "P1", 2, 0x2C2,
                new ushort?[8]
            {
                null, 0x1, 0x4, 0x1, 0x4, 0x4, 0x4, 0x1
            }
            );
            P2 = new PhaseData(
                "P2", 105, 0x2D3,
                new ushort?[8]
            {
                null, 0x1, 0x4, 0x1, 0x4, 0x4, 0x4, 0x1
            }
            );
            P3 = new PhaseData(
                "P3", 71, 0x2D5,
                new ushort?[8]
            {
                null, 0x1, 0x1, 0x1, 0x4, 0x4, 0x4, 0x1
            }
            );
            P3时停 = new PhaseData(
                "P3 时停", 72, 0x2D4,
                new ushort?[8]
            {
                null, 0x1, 0x1, 0x1, 0x4, 0x4, 0x4, 0x1
            }
            );
            P4 = new PhaseData(
                "P4", 108, 0x2D6,
                new ushort?[8]
            {
                null, 0x40, 0x4, 0x1, 0x1, 0x1, 0x4, 0x4
            }
            );
        }

        internal Scene(PluginHost host, SimEntityManager entities) : base(host, entities)
        {
        }

        internal void PrepareAlexander(Action<SimActor> ready)
            => EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            { // 提供的国服回放中，完美亚历山大的本体参数。
                BNpcBaseId = 11349,
                BNpcNameId = 9042,
                Level = 80,
                Pos = new Vector3(100, 100, 0),
                Heading = πf,
            }, ready);
    }
}
