using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Mechanics;
using System.Collections.Generic;
using Simulant.Simulation;
using System.Linq;
using System.Numerics;
using System;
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

        internal void PrepareKefka(Action ready)
        {
            EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 19511,
                BNpcNameId = BossNameId,
                MaxHealthPoints = BossMaxHp,
                Level = 100,
                Pos = new Vector3(100, 100, 0),
                Heading = πf
            }, actor =>
            {
                Kefka = actor;
                actor.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
                ready();
            });
        }

        internal void StartKefkaCombat(int mainTank)
        {
            var enmity = new[] { 100, 90, 12, 12, 15, 15, 15, 15 };
            enmity[mainTank] = 100;
            enmity[1 - mainTank] = 90;
            EntityManager.SetPartyEnmity(Kefka, Party.Count == 1 ? new[] { 100 } : enmity);
            EntityManager.SetCombatTarget(Kefka);
        }

        internal SimActor[] ForsakenCasters { get; } = new SimActor[4];

        internal void StartForsakenCombat()
            => EntityManager.SetPartyEnmity(ForsakenCasters[0], 100, 90, 30, 30, 50, 50, 50, 50);

        internal void PrepareForsakenCasters(Action ready)
        {
            for (var i = 0; i < ForsakenCasters.Length; i++)
            {
                var index = i;

                EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = i == 0 ? 19506u : 19513u,
                    BNpcNameId = 7131,
                    ModelCharaId = (ushort)(i == 0 ? 4967 : 2137),
                    LayoutId = i == 0 ? 0xBC1728u : 0xBC172Fu,
                    Level = 100,
                    Pos = new Vector3(100, 100, 0),
                    Heading = πf,
                    Targetable = i == 0,
                }, actor =>
                {
                    ForsakenCasters[index] = actor;
                    actor.Entity.Scale = 3.5f;

                    if (index != 0)
                        actor.Entity.DisableDraw();

                    ready();
                });
            }
        }

        internal void CastKefka(ActionId action, float seconds)
            => Kefka.Cast(action, target: Kefka, castTime: seconds, executeOnFinish: false, omenHeading: Kefka.Heading);

        internal void PlayKefkaEffect(ActionId action, IEnumerable<SimActor> targets = null)
            => Kefka.ExecuteActionEffect(action, Kefka, hitTargets: targets, packetTargetCapacity: targets == null ? 1 : 8);

        internal void CastAt(int helper, ActionId action, Vector2 position, float heading, float seconds, Vector2? omenPosition = null)
        {
            var actor = PlaceHelper(helper, position, heading);
            actor.Cast(action, target: actor, omenPosition: new Vector3(omenPosition ?? position, 0), omenHeading: heading,
                castTime: seconds, executeOnFinish: false);
        }

        internal void Resolve(IEnumerable<SimMechanic> mechanics)
            => Run(new MechanicGroup(mechanics) { Name = "绝妖星 P5" });

        // 播放凯夫卡的语音时同步写入对应的 NpcYell 日志。
        internal void PlayKefkaVoice(ushort npcYell, uint voiceLine)
        {
            LogNpcYell(Kefka.Id, (ushort)BossNameId, npcYell);
            Kefka.ActorControl(ActorControlCategory.PlayVoiceLine, voiceLine);
        }
    }
}
