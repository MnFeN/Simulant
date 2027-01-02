using Simulant.Content.U7b.EntityDefs;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game;
using Simulant.Simulation.Runtime;
using Simulant.Simulation;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b
{
    /// <summary>绝妖星的阶段定义与本轮首领准备。</summary>
    [SimTerritory(1363)]
    public sealed class Scene : SimScene
    {
        internal static readonly Vector2 Center = new Vector2(100, 100);

        public static readonly WaymarkLayout Waymarks = WaymarkLayout.Center(100, 100, 0)
            .Circle("A1D4C3B2", true, 12, 12 * System.Math.Sqrt(2));

        [PhaseSelectionOrder(1)]
        public static readonly PhaseData P1_1;
        [PhaseSelectionOrder(1.5)]
        public static readonly PhaseData P1_2;
        [PhaseSelectionOrder(2)]
        public static readonly PhaseData P2_1;
        [PhaseSelectionOrder(2.5)]
        public static readonly PhaseData P2_2;
        [PhaseSelectionOrder(3)]
        public static readonly PhaseData P34;
        [PhaseSelectionOrder(5)]
        public static readonly PhaseData P5;
        [PhaseSelectionOrder(99.9)]
        public static readonly PhaseData Complete;

        static Scene()
        {
            var mapEffects = Enumerable.Repeat<ushort?>(0x4, 0x24).ToList();
            mapEffects[0x11] = 0x1;
            mapEffects[0x12] = 0x1;

            var p1Effects = mapEffects.ToList();
            P1_1 = new PhaseData("P1 前半", 77, 20293, p1Effects);
            var goddessEffects = p1Effects.ToList();
            goddessEffects[0] = 0x10;
            P1_2 = new PhaseData("P1 后半", 78, 20291, goddessEffects);

            var p21Effects = mapEffects.ToList();
            P2_1 = new PhaseData("P2 金色场地", 79, 20292, p21Effects);

            var p22Effects = mapEffects.ToList();
            p22Effects[0x11] = 0x4;
            p22Effects[0x12] = 0x4;
            p22Effects[0x0] = 0x40;
            P2_2 = new PhaseData("P2 遗弃末世", 79, 20292, p22Effects);

            var p3Effects = mapEffects.ToList();
            p3Effects[0] = 0x200;
            P34 = new PhaseData("P3-4", 174, 20293, p3Effects);

            var p5Effects = mapEffects.ToList();
            p5Effects[0x0] = 0x40;

            // 场中和外围八处陷落地板共用复原状态。
            for (var i = 0x14; i <= 0x1C; i++)
                p5Effects[i] = 0x1;

            // 瓦砾之塔
            for (var i = 0x1D; i <= 0x21; i++)
                p5Effects[i] = 0x2;

            P5 = new PhaseData("P5", 175, 20294, p5Effects);

            var completeEffects = p5Effects.ToList();
            completeEffects[0x23] = 0x1; // 像素小人
            Complete = new PhaseData("过本", 175, 20294, completeEffects);
        }

        internal Scene(PluginHost host, SimEntityManager entities) : base(host, entities)
        {
        }

        internal SimActor KefkaP1 { get; private set; }
        internal SimActor[] StatuesP1 { get; private set; }
        internal Dictionary<int, EventObject> StatuePartsP1 { get; private set; }

        internal void PrepareP1(Vector2 position, float heading)
        {
            KefkaP1 = SpawnEnemy(Npcs.凯夫卡_众神之像, position, heading);
            StatuesP1 = EntityManager.PrepareNpcs(Enumerable.Range(0, 9)
                .Select(_ => Npcs.众神之像.At(Center)).ToArray());
            StatuePartsP1 = StatueObjects.Parts.ToDictionary(spec => (int)spec.Index, SpawnEObj);
        }

        internal SimActor KefkaP3 { get; private set; }
        internal SimActor ChaosP3 { get; private set; }
        internal SimActor ExdeathP3 { get; private set; }
        internal SimActor Statue { get; private set; }

        internal SimActor KefkaP4 { get; set; }
        internal SimActor ChaosP4 { get; private set; }
        internal SimActor ExdeathP4 { get; private set; }

        internal SimActor KefkaP5 { get; set; }

        internal void PrepareDuelBosses(Vector2 chaos, Vector2 exdeath, float heading)
        {
            KefkaP3 = SpawnEnemy(Npcs.凯夫卡_重构, Center, 0);
            ChaosP3 = SpawnEnemy(Npcs.卡奥斯_决战, chaos, heading);
            ExdeathP3 = SpawnEnemy(Npcs.艾克斯迪司, exdeath, heading);
            Statue = EntityManager.PrepareNpc(Npcs.众神之像.At(new Vector3(100, 52.5f, 10.7f)));
        }

        internal void SpawnMagicCasters()
        {
            // 两人先生成在东西两侧（隐藏），魂击结束时移到斜角，播放各自的登场动作。
            EntityManager.SpawnNetworkBNpc(Npcs.新生艾克斯迪司.At(new Vector2(120, 100), -πf / 2),
                actor => ExdeathP4 = actor);
            EntityManager.SpawnNetworkBNpc(Npcs.卡奥斯.At(new Vector2(82, 100), πf / 2),
                actor => ChaosP4 = actor);
        }

        // 遗弃末世最后一次分摊点名后，坦克可以把凯夫卡带离场中。
        internal bool AllowBossOffCenter { get; set; }

        internal void StartP5Combat(int mainTank)
        {
            var enmity = new[] { 100, 90, 12, 12, 15, 15, 15, 15 };
            enmity[mainTank] = 100;
            enmity[1 - mainTank] = 90;
            KefkaP5.SetPartyEnmity(Party.Count == 1 ? new[] { 100 } : enmity);
        }

        internal SimActor[] ForsakenCasters { get; private set; }

        internal void StartForsakenCombat()
            => ForsakenCasters[0].SetPartyEnmity(100, 90, 30, 30, 50, 50, 50, 50);

        internal void PrepareForsakenCasters(int cloneCount = 3)
        {
            var specs = new NetworkNpcSpawnSpec[1 + cloneCount];
            for (var i = 0; i < specs.Length; i++)
            {
                var caster = i == 0 ? Npcs.遗弃末世_本体 : Npcs.遗弃末世_分身;
                specs[i] = caster.At(Center, πf);
            }

            ForsakenCasters = EntityManager.PrepareNpcs(specs);
            for (var i = 0; i < ForsakenCasters.Length; i++)
                InitForsakenCaster(i, ForsakenCasters[i]);
        }

        internal void SpawnForsakenCasters()
        {
            ForsakenCasters = new SimActor[4];
            for (var i = ForsakenCasters.Length - 1; i >= 0; i--)
            {
                var slot = i;
                var caster = slot == 0 ? Npcs.遗弃末世_本体 : Npcs.遗弃末世_分身;
                var spec = caster.At(Center, targetable: false);
                spec.DisplayFlags = 0x6000B;
                EntityManager.SpawnNetworkBNpc(spec, actor =>
                {
                    ForsakenCasters[slot] = actor;
                    InitForsakenCaster(slot, actor);
                });
            }
        }

        private static void InitForsakenCaster(int index, SimActor actor)
        {
            actor.Entity.Scale = Npcs.凯夫卡遗弃末世缩放;
            if (index != 0)
                actor.Entity.DisableDraw();
        }
    }
}
