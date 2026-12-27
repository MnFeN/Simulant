using Simulant.Content.U7a.EntityDefs;
using Simulant.Content.U7a.StatusDefs;
using Simulant.Game;
using Simulant.Content.U7a.Entities;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Simulation;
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
        internal static readonly PhaseData P4Opening;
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

            var p4OpeningEffects = p4Effects.ToList();
            p4OpeningEffects[0x2E] = 0x4; // 正北水晶在赋形后出现
            P4Opening = new PhaseData("P4", 105, 20137, p4OpeningEffects);

            var p5Effects = mapEffects.ToList();
            p5Effects[0x2F] = 0x2; // 场外回忆画面
            P5 = new PhaseData("P5", 108, 20099, p5Effects);

            var completeEffects = mapEffects.ToList();
            Complete = new PhaseData("过本", 1, 18, completeEffects);
        }

        internal static readonly Vector2 Center = new Vector2(100, 100);

        /// <summary>单练和完整阶段的子预设共用的首领。</summary>
        internal SimActor Boss { get; set; }
        internal SimActor[] Clones { get; private set; }
        internal SimActor ShivaP2 { get; private set; }
        internal SimActor ReflectionP2 { get; private set; }
        internal SimActor[] Mirrors { get; private set; }
        internal SimActor OracleP3 { get; private set; }
        internal SimActor ShivaP4 { get; private set; }
        internal SimActor OracleP4 { get; private set; }
        internal SimActor Pandora { get; private set; }
        internal SimActor Wyrm { get; private set; }
        internal 未来的碎片 Crystal { get; private set; }
        internal SimActor RynePhantom { get; private set; }
        internal SimActor GaiaPhantom { get; private set; }
        /// <summary>P4 的六个沙漏，从正南起逆时针排列。</summary>
        internal SimActor[] Hourglasses { get; private set; }
        internal SimTimeline Opening { get; } = new SimTimeline();

        internal Scene(PluginHost host, SimEntityManager entities) : base(host, entities)
        {
        }

        /// <summary>完整阶段从场地北侧朝南开始，单练沿用默认血量。</summary>
        internal SimActor PrepareFatebreaker(bool full = false)
        {
            var definition = Npcs.绝命战士;
            if (!full)
                definition.MaxHp = NetworkNpcSpawnSpec.DefaultMaxHp;
            return SpawnEnemy(definition, full ? Center - new Vector2(0, 10) : Center, full ? 0 : πf);
        }

        /// <summary>在场外备好绝命战士的分身，由各机制移到登场位置。</summary>
        internal void PrepareClones(int count)
        {
            var position = Center - new Vector2(0, 30);
            Clones = EntityManager.PrepareNpcs(Enumerable.Range(0, count).Select(_ => Npcs.绝命战士分身.At(position)).ToArray());
        }

        /// <summary>完整阶段从场地南侧朝北开始，单练沿用默认血量。</summary>
        internal SimActor PrepareOracle(bool full = false)
        {
            var definition = Npcs.暗之巫女_P3;
            if (!full)
                definition.MaxHp = NetworkNpcSpawnSpec.DefaultMaxHp;
            return OracleP3 = SpawnEnemy(definition, full ? Center + new Vector2(0, 10) : Center, πf);
        }

        /// <summary>生成冰巫女并设置开场形态，交给预设安排第一次普攻和建立仇恨的时刻。</summary>
        internal SimActor PrepareIceMaiden(Vector2 position, float heading, bool lightForm)
        {
            ShivaP2 = SpawnEnemy(lightForm ? Npcs.光巫女 : Npcs.冰巫女, position, heading);
            if (lightForm)
                ShivaP2.SetFormStatus(Npcs.光巫女);
            return ShivaP2;
        }

        /// <summary>完整阶段的冰巫女在场中隐形待命，登场时才可选中。</summary>
        internal SimActor PrepareIceMaidenEntrance() => ShivaP2 = SpawnEnemy(Npcs.冰巫女_登场, Center, 0);

        /// <summary>巫女的镜像提前在场中生成，显现时留在原位。</summary>
        internal void PrepareReflection() => ReflectionP2 = SpawnEnemy(Npcs.希瓦镜像, Center, 0);

        /// <summary>白镜、近红镜、远红镜提前在场中生成，出现时再移到各自方位。</summary>
        internal void PrepareMirrors()
            => Mirrors = EntityManager.PrepareNpcs(Enumerable.Range(0, 3).Select(_ => Npcs.镜子.At(Center)).ToArray());

        /// <summary>完整阶段开场只有希瓦在场，暗之巫女、圣龙和水晶先隐藏，由预设安排登场。</summary>
        internal SimActor PrepareP4()
        {
            var specs = new List<NetworkNpcSpawnSpec>
            {
                Npcs.希瓦_P4开场.At(Center - new Vector2(0, 10)),
                Npcs.暗之巫女_P4开场.At(Center + new Vector2(3.54f, 0), πf / 4),
                Npcs.圣龙.At(Center, targetable: false)
            };
            specs.AddRange(CrystalSpecs(Npcs.未来的碎片.MaxHp));
            var actors = EntityManager.PrepareNpcs(specs);
            ShivaP4 = actors[0];
            OracleP4 = actors[1];
            Wyrm = actors[2];
            Wyrm.Entity.DisableDraw();
            PrepareCrystal(actors[3], actors[4], actors[5]);
            Crystal.Actor.SetTargetable(false);
            Crystal.Actor.Entity.DisableDraw();
            Opening.At(0.084, () => ShivaP4.PlayTimeline(7747), "希瓦登场");
            return OracleP4;
        }

        /// <summary>按龙诗开场布置暗之巫女、希瓦、圣龙和满血水晶。</summary>
        internal SimActor PrepareDarklit()
        {
            var specs = new List<NetworkNpcSpawnSpec>
            {
                Npcs.暗之巫女_P4.At(Center + new Vector2(0, 5), πf),
                Npcs.希瓦_P4.At(Center, πf),
                Npcs.圣龙.At(Center, πf)
            };
            specs.AddRange(CrystalSpecs(Npcs.未来的碎片.MaxHp));
            var actors = EntityManager.PrepareNpcs(specs);
            OracleP4 = actors[0];
            ShivaP4 = actors[1];
            Wyrm = actors[2];
            Wyrm.SetTargetable(false);
            PrepareCrystal(actors[3], actors[4], actors[5]);
            Opening.At(0, FreezePhantoms());
            return OracleP4;
        }

        /// <summary>按时间结晶双读条的生成顺序、朝向和血量布置同一组阶段实体。</summary>
        internal SimActor PrepareCrystallizeTime()
        {
            var south = Center + new Vector2(0, 5);
            var specs = new List<NetworkNpcSpawnSpec>
            {
                Npcs.希瓦_P4.At(south, 0),
                Npcs.暗之巫女_P4.At(Center, πf)
            };
            specs.AddRange(CrystalSpecs(169245));
            specs.Add(Npcs.圣龙.At(south, 0));

            var actors = EntityManager.PrepareNpcs(specs);
            ShivaP4 = actors[0];
            OracleP4 = actors[1];
            PrepareCrystal(actors[2], actors[3], actors[4], message => _host.LogVerbose("[时间结晶] " + message));
            Opening.At(0, FreezePhantoms());
            Wyrm = actors[5];
            Wyrm.SetTargetable(false);
            return OracleP4;
        }

        internal static Vector2 HourglassPosition(int index) => Center + PolarDir6(11, 3 + index);

        /// <summary>备好六个隐藏的沙漏，由时间结晶显示。</summary>
        internal void PrepareHourglasses()
        {
            // 为保持敌对列表的编号，按方位倒序生成沙漏，再按方位存放。
            Hourglasses = EntityManager.PrepareNpcs(Enumerable.Range(0, 6).Reverse()
                .Select(i => Npcs.沙漏_P4.At(HourglassPosition(i), πf)).ToArray()).Reverse().ToArray();
            foreach (var actor in Hourglasses)
                actor.Entity.DisableDraw();
        }

        /// <summary>完整阶段从南向、不可选中开始，单练沿用默认血量。</summary>
        internal SimActor PreparePandora(bool full = false)
        {
            var definition = Npcs.潘多拉;
            if (!full)
                definition.MaxHp = NetworkNpcSpawnSpec.DefaultMaxHp;
            Pandora = SpawnEnemy(definition, Center, full ? 0 : πf);
            if (full)
                Pandora.SetTargetable(false);
            Pandora.FollowTopEnmity = EnmityFollowMode.FacingOnly;
            return Pandora;
        }

        /// <summary>以满槽极限技开始 P5 练习，完整阶段先由辅助施法者击倒全队。</summary>
        internal void PreparePandoraParty(int playerSlot, bool openingStun)
        {
            if (openingStun)
            {
                var source = NextDummy(Center);
                foreach (var actor in Party)
                    actor.SetStatus(Statuses.击倒, 3783, source);
            }
            EntityManager.ShowLimitBreakGauge(Party[playerSlot], 3, 30000);
            if (openingStun)
                EntityManager.Scheduler.ScheduleAfter(Statuses.击倒.Seconds,
                    () => EntityManager.LogDirector(DirectorCommand.ExitCutscene, 1), "全队击倒解除");
        }

        /// <summary>初始化八人小队的开场仇恨，并让首领选中主坦。</summary>
        internal void SetTankTarget(SimActor boss)
            => boss.SetPartyEnmity(100, 85, 20, 20, 25, 25, 25, 25);

        internal static Vector3 Ground(Vector2 point) => new Vector3(point, -0.0153f);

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

        /// <summary>在通关场景北侧生成琳和盖娅。</summary>
        internal void SpawnClearActors()
        {
            EntityManager.SpawnNetworkBNpc(Npcs.盖娅.At(new Vector2(99, 92.5f)), actor => actor.Entity.Scale = Npcs.盖娅缩放);
            EntityManager.SpawnNetworkBNpc(Npcs.琳.At(new Vector2(101, 92.5f)), actor => actor.Entity.Scale = Npcs.琳缩放);
        }

        private static NetworkNpcSpawnSpec[] CrystalSpecs(uint hp)
        {
            var position = 未来的碎片.Position;
            return new[]
            {
                Npcs.未来的碎片.At(position, hp: hp),
                Npcs.琳的幻影.At(position + new Vector2(0.7124f, 0), -0.837806f),
                Npcs.盖娅的幻影.At(position - new Vector2(0.7124f, 0), 1.221691f)
            };
        }

        private void PrepareCrystal(SimActor crystal, SimActor ryne, SimActor gaia, Action<string> logHit = null)
        {
            Crystal = new 未来的碎片(crystal, (slot, mask) => PlayMapEffect(slot, mask), logHit);
            RynePhantom = ryne;
            GaiaPhantom = gaia;
        }

        internal SimTimeline FreezePhantoms()
            => new SimTimeline()
                .At(0, () =>
                {
                    RynePhantom.PlayTimeline(11415);
                    GaiaPhantom.PlayTimeline(3207);
                }, "播放水晶内的幻影动作")
                .At(1.084, () =>
                {
                    RynePhantom.SetModelState(Npcs.琳幻影冻结);
                    GaiaPhantom.SetModelState(Npcs.盖娅幻影冻结);
                }, "冻结水晶内的幻影");
    }
}
