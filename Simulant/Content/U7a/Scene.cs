using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.StatusDefs;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.Network;
using Simulant.Content.U7a.Entities;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Simulant.Core.Environment;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a
{
    /// <summary>绝伊甸的阶段和标点定义，以及本轮练习已生成的阶段实体。</summary>
    [SimTerritory(1238)]
    public sealed class Scene : SimScene
    {
        public static readonly WaymarkLayout Waymarks = WaymarkLayout.Center(100, 100, 0).Circle("A1D4C3B2", true, 10);

        [PhaseSelectionOrder(1)]
        public static readonly PhaseData P1;
        [PhaseSelectionOrder(1.5)]
        public static readonly PhaseData P1_Fog;
        [PhaseSelectionOrder(2)]
        public static readonly PhaseData P2;
        [PhaseSelectionOrder(2.5)]
        public static readonly PhaseData P25;
        [PhaseSelectionOrder(3)]
        public static readonly PhaseData P3;
        [PhaseSelectionOrder(4)]
        public static readonly PhaseData P4;
        [PhaseSelectionOrder(5)]
        public static readonly PhaseData P5;
        [PhaseSelectionOrder(99.9)]
        public static readonly PhaseData Complete;

        static Scene()
        {

            // 电网属于天气
            var mapEffects = Enumerable.Repeat<ushort?>(0x4, 0x36).ToList();

            var p1Effects = mapEffects.ToList();
            P1 = new PhaseData("P1", 2, 20134, p1Effects);
            P1_Fog = new PhaseData("P1 雾龙", 4, 20134, p1Effects);

            var p2Effects = mapEffects.ToList();
            p2Effects[0x17] = 0x2; // p2 普通地板
            P2 = new PhaseData("P2", 35, 20135, p2Effects);

            var p25Effects = mapEffects.ToList();
            p25Effects[0x17] = 0x20; // p2 结冰地板
            p25Effects[0x18] = 0x2; // 场中冰块
            P25 = new PhaseData("P2.5", 35, 20136, p25Effects);

            var p3Effects = mapEffects.ToList();
            p3Effects[0x28] = 0x2; // 紫色地板（阶段中会变绿）
            p3Effects[0x29] = 0x2; // 六重对称魔法阵花纹（阶段中会变化）
            P3 = new PhaseData("P3", 105, 20105, p3Effects);

            var p4Effects = mapEffects.ToList();
            p4Effects[0x28] = 0x2; // 紫色地板（阶段中会变绿）
            p4Effects[0x29] = 0x2; // 六重对称魔法阵花纹（阶段中会变化）
            p4Effects[0x2E] = 0x2; // 正北水晶
            P4 = new PhaseData("P4", 106, 20137, p4Effects);

            var p5Effects = mapEffects.ToList();
            p5Effects[0x2F] = 0x2; // 场外回忆画面
            P5 = new PhaseData("P5", 108, 20099, p5Effects);

            var completeEffects = mapEffects.ToList();
            Complete = new PhaseData("过本", 1, 18, completeEffects);
        }

        internal static readonly Vector2 Center = new Vector2(100, 100);
        internal const ushort LightShivaModel = 4375;
        internal const ushort LightShivaTransformation = 546;
        internal const byte LightShivaModelAttributes = 0xFC;
        internal const uint HelperNameId = 9707;
        internal const uint RyneNameId = 9347;
        internal const uint GaiaNameId = 9326;

        internal const uint PandoraNameId = 13561;
        internal SimActor Pandora { get; private set; }
        internal SimActor Oracle { get; private set; }
        internal SimActor Shiva { get; private set; }
        internal SimActor Wyrm { get; private set; }
        internal 未来的碎片 Crystal { get; private set; }
        internal SimTimeline Opening { get; } = new SimTimeline();

        /// <summary>在同一节点播放 NPC 语音并记录喊话。</summary>
        internal void Yell(SimActor actor, uint voice, ushort name, ushort text)
        {
            actor.PlayVoice(voice);
            LogNpcYell(actor.Id, name, text);
        }

        internal Scene(PluginHost host, SimEntityManager entities) : base(host, entities)
        {
        }

        internal static NetworkNpcSpawnSpec MechanicSpec(uint id, uint name, ushort model, uint layout,
            Vector2 position, float heading, bool visibleInEnemyList = false)
            => new NetworkNpcSpawnSpec
            {
                BNpcBaseId = id,
                BNpcNameId = name,
                ModelCharaId = model,
                LayoutId = layout,
                Pos = new Vector3(position, 0),
                Heading = heading,
                Level = 100,
                Targetable = false,
                EnemyListVisibility = visibleInEnemyList
            };

        internal void SpawnMechanicActor(uint id, uint name, ushort model, uint layout, Vector2 position, float heading,
            Action<SimActor> ready, bool visibleInEnemyList = false)
            => EntityManager.SpawnNetworkBNpc(MechanicSpec(id, name, model, layout, position, heading, visibleInEnemyList), ready);

        internal void SpawnMechanicActor(NetworkNpcSpawnSpec spec, Action<SimActor> ready, double timeoutSeconds = 5)
        {
            spec.Level = 100;
            spec.Targetable = false;
            EntityManager.SpawnNetworkBNpc(spec, ready, timeoutSeconds);
        }

        internal SimActor PrepareFatebreaker()
            => EntityManager.PrepareNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 17819,
                BNpcNameId = 9707,
                ModelCharaId = 3021,
                LayoutId = 0xA55BF4,
                Pos = new Vector3(Center, 0),
                Heading = πf,
                Level = 100
            });

        internal SimActor PrepareOracle()
        {
            Oracle = EntityManager.PrepareNpc(OracleSpec(Center, 17831, 0xA55BFF));
            return Oracle;
        }

        /// <summary>生成冰巫女并设置开场形态，交给预设安排第一次普攻和建立仇恨的时刻。</summary>
        internal SimActor PrepareIceMaiden(Vector2 position, float heading, bool lightForm)
        {
            var spec = new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 17823,
                BNpcNameId = 12809,
                ModelCharaId = lightForm ? LightShivaModel : (ushort)4374,
                LayoutId = 0xA55BF8,
                Pos = new Vector3(position, 0),
                Heading = heading,
                Level = 100
            };
            if (lightForm)
            {
                spec.ModelAttributeFlags = LightShivaModelAttributes;
                spec.ModelState = 4;
            }
            Shiva = EntityManager.PrepareNpc(spec);
            if (lightForm)
                Shiva.SetStatus(Statuses.武器状态, LightShivaTransformation, Shiva);
            return Shiva;
        }

        /// <summary>按龙诗开场布置暗之巫女、希瓦、圣龙和满血水晶。</summary>
        internal SimActor PrepareDarklit()
        {
            var specs = new List<NetworkNpcSpawnSpec>
            {
                OracleSpec(Center + new Vector2(0, 5)),
                ShivaSpec(Center, πf),
                WyrmSpec(Center, πf)
            };
            specs.AddRange(CrystalSpecs(201481));
            var actors = EntityManager.PrepareNpcs(specs);
            Oracle = actors[0];
            Shiva = actors[1];
            Wyrm = actors[2];
            Wyrm.SetTargetable(false);
            PrepareCrystal(actors[3], actors[4], actors[5]);
            return Oracle;
        }

        internal void PrepareDarklitTargets()
        {
            EntityManager.SetSecondaryBossEnmity(Oracle);
            Oracle.FaceNetwork(0);
            Shiva.FaceNetwork(πf);
            Oracle.Entity.SetNetworkTarget(Oracle.Entity);
            Shiva.Entity.SetNetworkTarget(Shiva.Entity);
        }

        /// <summary>按时间结晶双读条的生成顺序、朝向、血量和仇恨布置同一组阶段实体。</summary>
        internal SimActor PrepareCrystallizeTime(SimActor[] sand, Func<int, Vector2> hourglass)
        {
            var south = Center + new Vector2(0, 5);
            var specs = new List<NetworkNpcSpawnSpec>
            {
                ShivaSpec(south, 0),
                OracleSpec(Center)
            };
            specs.AddRange(CrystalSpecs(169245));
            specs.Add(WyrmSpec(south, 0));

            // 为保持敌对列表的编号，按方位倒序生成沙漏，再按方位存放。
            for (var i = sand.Length - 1; i >= 0; i--)
                specs.Add(new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = 17837,
                    BNpcNameId = 9823,
                    LayoutId = 0xA55C04,
                    Pos = new Vector3(hourglass(i), 0),
                    Heading = πf,
                    Level = 100,
                    Targetable = false
                });

            var actors = EntityManager.PrepareNpcs(specs);
            Shiva = actors[0];
            Oracle = actors[1];
            Shiva.SetPartyEnmity(alsoSetCombatTarget: false, 100, 40, 6, 6, 7, 7, 7, 7);
            Oracle.SetPartyEnmity(alsoSetCombatTarget: false, 63, 100, 5, 5, 10, 10, 10, 10);
            PrepareCrystal(actors[2], actors[3], actors[4], message => _host.LogVerbose("[时间结晶] " + message));
            Wyrm = actors[5];
            Wyrm.SetTargetable(false);
            for (var i = sand.Length - 1; i >= 0; i--)
            {
                sand[i] = actors[actors.Length - 1 - i];
                sand[i].Entity.DisableDraw();
            }
            return Oracle;
        }

        /// <summary>生成本轮 P5 的潘多拉，完整阶段可指定开场血量和朝向。</summary>
        internal SimActor PreparePandora(float heading = πf, uint? maxHp = null, bool targetable = true)
        {
            var spec = new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 17839,
                BNpcNameId = PandoraNameId,
                LayoutId = 0xA55C06,
                Pos = new Vector3(Center, 0),
                Heading = heading,
                Level = 100
            };
            if (maxHp.HasValue)
                spec.MaxHealthPoints = maxHp.Value;
            Pandora = EntityManager.PrepareNpc(spec);
            FirstDummy = PandoraFirstDummy;
            if (!targetable)
                Pandora.SetTargetable(false);
            Pandora.SetPartyEnmity(Party.Count == 1 ? new[] { 100 } : new[] { 100, 32, 2, 2, 4, 4, 3, 3 });
            Pandora.FollowTopEnmity = EnmityFollowMode.FacingOnly;
            return Pandora;
        }

        /// <summary>以满槽极限技开始 P5 练习，完整阶段先由辅助施法者击倒全队。</summary>
        internal void PreparePandoraParty(int playerSlot, bool openingStun)
        {
            if (openingStun)
                foreach (var actor in Party)
                    actor.SetStatus(Statuses.击倒, 3783, Helpers[0]);
            EntityManager.ShowLimitBreakGauge(Party[playerSlot], 3, 30_000);
            if (openingStun)
                EntityManager.Scheduler.ScheduleAfter(Statuses.击倒.Seconds,
                    () => LogDirector(0x8000001B, 1), "全队击倒解除");
        }

        /// <summary>初始化八人小队的开场仇恨，并让首领选中主坦。</summary>
        internal void SetTankTarget(SimActor boss)
        {
            boss.SetPartyEnmity(100, 85, 20, 20, 25, 25, 25, 25);
            boss.Entity.SetNetworkTarget(Party[0].Entity);
        }

        // 潘多拉的 0 号助手专供开场击倒和失乐园长读条。其他阶段从 0 号开始轮换。
        internal const int PandoraFirstDummy = 1;

        internal static Vector3 Ground(Vector2 point) => new Vector3(point, -0.0153f);

        internal void TargetEffect(ActionDef action, int target, PartySnapshot snapshot = null)
        {
            var member = Party[target];
            NextDummy(member.Pos).Execute(action, member, snapshot: snapshot);
        }

        internal static void StartJump(SimActor actor, Vector2 destination, float heading)
            => actor.ExecuteAt(Actions.跳跃_光, Ground(destination), heading);

        internal static void FinishJump(SimActor actor, Vector2 destination, float heading)
        {
            actor.ActorControl(ActorControlCategory.FinishTimelineMoveAtServerPosition);
            actor.ActorMove(new Vector3(destination, 0), heading, 90);
        }

        private float _pandoraHeading = πf;
        internal float PandoraHeading => Pandora.FollowTopEnmity == EnmityFollowMode.Disabled ? _pandoraHeading : Pandora.Heading;
        internal int PandoraMainTank => Party.IndexOf(Pandora.GetPartyEnmityOrder().FirstOrDefault() ?? Party[0]);

        internal void FacePandora(float heading)
        {
            _pandoraHeading = heading;
            Pandora.ActorMove(Pandora.Pos3D, heading, 90);
        }

        internal void LockPandoraFacing()
        {
            _pandoraHeading = Pandora.Heading;
            Pandora.FollowTopEnmity = EnmityFollowMode.Disabled;
        }

        /// <summary>让本机通过绝伊甸的副本控制器播放指定角色的台词。</summary>
        internal void ShowDialogue(int playerSlot, uint textIndex, uint nameId)
        {
            var director = _host.ZoneService.ContentDirectorId;
            if (director != 0x800375BF)
                return;
            // 由副本控制器读取原始台词、语音和显示时长。说话者存在时使用本场实体 ID。
            Party[playerSlot].ActorControlSelf(ActorControlCategory.DirectorUpdate, director, 0x80000027,
                textIndex, 2, nameId, nameId == PandoraNameId ? Pandora.Id : SimCombatLog.NoTarget);
        }

        private static NetworkNpcSpawnSpec OracleSpec(Vector2 position, uint baseId = 17835, uint layoutId = 0xA55C02)
            => new NetworkNpcSpawnSpec
            {
                BNpcBaseId = baseId,
                BNpcNameId = 9832,
                LayoutId = layoutId,
                Pos = new Vector3(position, 0),
                Heading = πf,
                Level = 100
            };

        private static NetworkNpcSpawnSpec ShivaSpec(Vector2 position, float heading)
            => new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 17833,
                BNpcNameId = 12809,
                ModelCharaId = 4376,
                LayoutId = 0xA55C01,
                Pos = new Vector3(position, 0),
                Heading = heading,
                Level = 100
            };

        private static NetworkNpcSpawnSpec WyrmSpec(Vector2 position, float heading)
            => new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 17834,
                BNpcNameId = 9324,
                Pos = new Vector3(position, 0),
                Heading = heading,
                Level = 100
            };

        /// <summary>在通关场景北侧生成琳和盖娅。</summary>
        internal void SpawnClearActors()
        {
            Spawn(17830, GaiaNameId, 99, 0.83f,
                new uint[] { 0x10001, 0x10001, 0x10001, 0x10001, 0x10001, 0, 0, 0, 0, 0 });
            Spawn(10069, RyneNameId, 101, 0.84f,
                new uint[] { 0, 0x123C8, 0x126AF, 0x123C8, 0x123C8, 0, 0, 0, 0, 0 });

            void Spawn(uint baseId, uint nameId, float x, float scale, uint[] equipment)
            {
                var spec = new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = baseId,
                    BNpcNameId = nameId,
                    Pos = new Vector3(x, 92.5f, 0),
                    Equipment = equipment,
                    DisplayFlags = 0x40008,
                    CharacterDataFlags = 0,
                    Targetable = false,
                    EnemyListVisibility = false
                };

                EntityManager.SpawnNetworkBNpc(spec, actor => actor.Entity.Scale = scale);
            }
        }

        private static NetworkNpcSpawnSpec[] CrystalSpecs(uint health)
        {
            // 水晶中的两道幻影由永久「浮空」状态控制视觉高度。
            var levitation = new[]
            {
                new CommonSpawnData.StatusEffect
                {
                    StatusId = 1390, Param = 200, SourceObjectId = 0xE0000000
                }
            };
            return new[]
            {
                new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = 17841, BNpcNameId = 13559, LayoutId = 0xA55C07,
                    Pos = new Vector3(未来的碎片.Position, 0), Heading = 0,
                    MaxHealthPoints = 201481, HealthPoints = health, DisplayFlags = 0x40003,
                    Level = 100, CharacterDataFlags = 1, EnemyListVisibility = false
                },
                new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = 17844, BNpcNameId = 9829, LayoutId = 0xA5AF23,
                    Pos = new Vector3(未来的碎片.Position + new Vector2(0.7124f, 0), 0), Heading = -0.837806f,
                    MaxHealthPoints = 188300, ModelState = 7, Targetable = false,
                    Level = 100, CharacterDataFlags = 1, InitialStatuses = levitation
                },
                new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = 17845, BNpcNameId = 9830, LayoutId = 0xA5AF24,
                    Pos = new Vector3(未来的碎片.Position - new Vector2(0.7124f, 0), 0), Heading = 1.221691f,
                    MaxHealthPoints = 188300, ModelState = 121, Targetable = false,
                    Level = 100, CharacterDataFlags = 1, InitialStatuses = levitation
                }
            };
        }

        private void PrepareCrystal(SimActor crystal, SimActor ryne, SimActor gaia, Action<string> logHit = null)
        {
            Crystal = new 未来的碎片(crystal, (slot, mask) => PlayMapEffect(slot, mask), logHit);
            Opening.At(0, () =>
            {
                ryne.PlayTimeline(11415);
                gaia.PlayTimeline(3207);
            }, "播放水晶内的幻影动作");
            Opening.After(1.084, () =>
            {
                ryne.ActorControl(ActorControlCategory.SetModelState, 5);
                gaia.ActorControl(ActorControlCategory.SetModelState, 31);
            }, "冻结水晶内的幻影");
        }
    }
}
