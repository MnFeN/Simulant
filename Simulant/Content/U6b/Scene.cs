using Simulant.Content.U6b.EntityDefs;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game;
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
        internal static readonly Vector2 BlindFaithLanding = new Vector2(100, 122.48f);

        internal SimActor OmegaP1 { get; private set; }
        /// <summary>P3 和 P4 共用的欧米茄本体，强制重启时不重新生成。</summary>
        internal SimActor OmegaP34 { get; private set; }
        /// <summary>P2 西侧本体（15712），协作程序 PT 期间由 M 变为 F。</summary>
        internal SimActor OmegaM2F { get; private set; }
        /// <summary>P2 东侧本体（15713），协作程序 PT 期间由 F 变为 M。</summary>
        internal SimActor OmegaF2M { get; private set; }
        /// <summary>P5 的 M 中途变身为 F，仍沿用同一具实体。</summary>
        internal SimActor OmegaM { get; private set; }
        internal SimActor OmegaF { get; private set; }
        internal SimActor OpticalUnit { get; private set; }
        internal SimActor OmegaP6 { get; private set; }

        internal void PrepareP1Omega(bool manualStart = false)
            => OmegaP1 = SpawnEnemy(Npcs.欧米茄_P1, manualStart ? Center + Polar(10, π) : Center, 0);

        internal void StartP1Combat()
            => OmegaP1.SetPartyEnmity(100, 90, 30, 30, 50, 50, 50, 50);

        /// <summary>交换形态前，15712 在西侧为 M，15713 在东侧为 F。只有完整阶段等待 7747 显形。</summary>
        internal void PrepareTwins(bool entrance)
        {
            var west = Npcs.欧米茄M2F;
            var east = Npcs.欧米茄F2M;
            if (entrance)
            {
                west.DisplayFlags = 0x6000B;
                east.DisplayFlags = 0x6000B;
            }
            var heading = entrance ? 0 : πf;
            OmegaF2M = SpawnEnemy(east, Center + new Vector2(3, 0), heading);
            OmegaM2F = SpawnEnemy(west, Center - new Vector2(3, 0), heading);
            OpticalUnit = SpawnEnemy(Npcs.光学单元, Center - new Vector2(0, 45), 0);
            OmegaM2F.SetStatus(Statuses.欧米茄M_P2, 490);
            OmegaF2M.SetStatus(Statuses.欧米茄F, 491);
        }

        /// <summary>二运起读时 M 已持盾面北。步进环形开始时 M 已液化，F 已回到北侧。</summary>
        internal void PrepareLandedTwins(Vector2 malePosition, bool transition)
        {
            var male = Npcs.欧米茄F2M;
            var female = Npcs.欧米茄M2F;
            male.ModelCharaId = 3772;
            female.ModelCharaId = 3773;
            male.ModelState = 11;
            female.ModelState = 11;
            if (transition)
            {
                OmegaF2M = SpawnEnemy(male, malePosition, 0);
                OmegaM2F = SpawnEnemy(female, Center - new Vector2(0, 10), 0);
                OmegaF2M.SetStatus(Statuses.液化, 493, OmegaF2M);
            }
            else
            {
                male.ModelAttributeFlags = 49;
                male.ModelState = 4;
                OmegaF2M = SpawnEnemy(male, malePosition, πf);
                OmegaM2F = SpawnEnemy(female, Center, 0);
                OpticalUnit = SpawnEnemy(Npcs.光学单元, Center - new Vector2(0, 45), 0);
                OmegaF2M.SetStatus(Statuses.欧米茄M_P2, 490, OmegaF2M);
            }
            OmegaM2F.SetStatus(Statuses.欧米茄F, 491, OmegaM2F);
        }

        /// <summary>开场指定拉 M 的坦克，另一坦拉 F。完整阶段落地时传 null，沿用上天前的两张仇恨表。</summary>
        internal void StartP2Combat(bool landed, int? maleTank = 0)
        {
            var male = landed ? OmegaF2M : OmegaM2F;
            var female = landed ? OmegaM2F : OmegaF2M;
            male.SetTargetable(true);
            female.SetTargetable(true);
            if (maleTank.HasValue)
            {
                var mtTarget = maleTank == 0 ? male : female;
                var stTarget = maleTank == 0 ? female : male;
                mtTarget.SetPartyEnmity(false, 100, 90, 30, 30, 50, 50, 50, 50);
                stTarget.SetPartyEnmity(false, 90, 100, 30, 30, 50, 50, 50, 50);
            }
            EntityManager.SetCombatTarget(male);
            male.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
            female.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
        }

        /// <summary>结束技能的动作位移，再同步本次落点和面向。</summary>
        internal static void FinishJump(SimActor actor, Vector2 destination, float heading)
        {
            actor.ActorControl(ActorControlCategory.FinishTimelineMoveAtServerPosition);
            actor.ActorMove(new Vector3(destination, 0), heading, 90);
        }

        internal static void HideTwin(SimActor boss)
        {
            boss.FollowTopEnmity = EnmityFollowMode.Disabled;
            boss.SetTargetable(false);
        }

        internal void SpawnP3Omega()
        {
            var boss = Npcs.欧米茄_P3.At(Center, 0, targetable: false);
            boss.DisplayFlags = 0x6000B;
            EntityManager.SpawnNetworkBNpc(boss, actor => OmegaP34 = actor);
        }

        internal void PrepareP3Omega(bool entrance = false)
            => OmegaP34 = SpawnEnemy(Npcs.欧米茄_P3, Center, entrance ? 0 : πf, targetable: !entrance);

        internal void PrepareP4Omega()
            => OmegaP34 = SpawnEnemy(Npcs.欧米茄_P4, Center, πf);

        internal void StartP34Combat()
        {
            OmegaP34.SetPartyEnmity(100, 90, 30, 30, 50, 50, 50, 50);
            OmegaP34.FollowTopEnmity = EnmityFollowMode.FacingOnly;
        }

        /// <summary>完整 P5 以两具不可选中的实体登场。后续变形和三次运动会始终使用同一个 15720。</summary>
        internal void PrepareP5Twins()
        {
            var male = Npcs.欧米茄M;
            male.DisplayFlags = 0x6000B;
            OmegaF = SpawnEnemy(Npcs.欧米茄F分身, Center + new Vector2(3, 0), 0);
            OmegaM = SpawnEnemy(male, Center - new Vector2(3, 0), 0, false);
        }

        /// <summary>一运盾击后本体恢复普通部件。三运单练直接生成 F 外观，战斗日志沿用 M 的初生名。</summary>
        internal void PrepareP5Omega(int operation)
        {
            var definition = Npcs.欧米茄M;
            if (operation >= 2)
                definition.ModelAttributeFlags = 50;
            if (operation == 3)
                definition.ModelCharaId = 3803;
            OmegaM = SpawnEnemy(definition, Center, πf);
        }

        internal void PrepareP6Omega(bool entrance = false)
            => OmegaP6 = SpawnEnemy(Npcs.欧米茄_P6, Center, entrance ? 0 : πf, targetable: !entrance);

        internal void StartP6Combat()
            => OmegaP6.SetPartyEnmity(100, 90, 30, 30, 50, 50, 50, 50);

        /// <summary>宇宙记忆后本体取得代码，全员消耗三层潜能量高涨，获得一次用三级极限技补满量表的机会。</summary>
        internal void ApplyBrilliantLight()
        {
            OmegaP6.SetStatus(Statuses.代码能量, source: OmegaP6);
            foreach (var actor in Party)
            {
                actor.RemoveStatus(Statuses.潜能量高涨);
                actor.SetStatus(Statuses.潜能量的光芒);
            }
        }
    }
}
