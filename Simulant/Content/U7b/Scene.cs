using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game;
using Simulant.Simulation.Runtime;
using Simulant.Simulation;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b
{
    /// <summary>绝妖星的阶段定义与本轮首领准备。</summary>
    [SimTerritory(1363)]
    public sealed class Scene : SimScene
    {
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
            P1_2 = new PhaseData("P1 后半", 78, 20289, p1Effects); // 20289-20291

            var p21Effects = mapEffects.ToList();
            P2_1 = new PhaseData("P2 金色场地", 79, 20292, p21Effects);

            var p22Effects = mapEffects.ToList();
            p22Effects[0x11] = 0x4;
            p22Effects[0x12] = 0x4;
            p22Effects[0x0] = 0x40;
            P2_2 = new PhaseData("P2 遗弃末世", 79, 20292, p22Effects);

            var p34Effects = mapEffects.ToList();
            P34 = new PhaseData("P3-4", 174, 20293, p34Effects);

            var p5Effects = mapEffects.ToList();
            p5Effects[0x0] = 0x40;

            // 补上九个洞
            p5Effects[0x14] = 0x200;

            for (var i = 0x15; i <= 0x1C; i++)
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

        internal uint DirectorId => _host.ZoneService.ContentDirectorId;
        internal const uint BossNameId = 7131;
        internal const uint BossMaxHp = 5694_3803;
        internal SimActor Kefka { get; private set; }

        internal void PrepareKefka()
        {
            Kefka = SpawnEnemy(19511, BossNameId, 100, new Vector3(100, 100, 0), πf, maxHp: BossMaxHp);
            Kefka.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
        }

        internal void StartKefkaCombat(int mainTank)
        {
            var enmity = new[] { 100, 90, 12, 12, 15, 15, 15, 15 };
            enmity[mainTank] = 100;
            enmity[1 - mainTank] = 90;
            Kefka.SetPartyEnmity(Party.Count == 1 ? new[] { 100 } : enmity);
        }

        internal SimActor[] ForsakenCasters { get; private set; }

        internal void StartForsakenCombat()
            => ForsakenCasters[0].SetPartyEnmity(100, 90, 30, 30, 50, 50, 50, 50);

        internal void PrepareForsakenCasters()
        {
            var specs = new NetworkNpcSpawnSpec[4];
            for (var i = 0; i < specs.Length; i++)
            {
                specs[i] = new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = i == 0 ? 19506u : 19513u,
                    BNpcNameId = BossNameId,
                    ModelCharaId = (ushort)(i == 0 ? 4967 : 2137),
                    LayoutId = i == 0 ? 0xBC1728u : 0xBC172Fu,
                    Level = 100,
                    Pos = new Vector3(100, 100, 0),
                    Heading = πf,
                    Targetable = i == 0,
                };
            }

            ForsakenCasters = EntityManager.PrepareNpcs(specs);
            for (var i = 0; i < ForsakenCasters.Length; i++)
            {
                var actor = ForsakenCasters[i];
                actor.Entity.Scale = 3.5f;
                if (i != 0)
                    actor.Entity.DisableDraw();
            }
        }

        // 播放凯夫卡的语音时同步写入对应的 NpcYell 日志。
        internal void PlayKefkaVoice(ushort npcYell, uint voiceLine)
        {
            LogNpcYell(Kefka.Id, (ushort)BossNameId, npcYell);
            Kefka.PlayVoice(voiceLine);
        }
    }
}
