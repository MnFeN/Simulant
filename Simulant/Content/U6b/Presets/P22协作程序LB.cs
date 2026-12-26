using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Runtime.PlayerActions;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    /// <summary>从协作程序 LB 起读到宇宙记忆结算。</summary>
    [PhaseSelectionOrder(2.2)]
    internal sealed partial class P22协作程序LB : U6bPreset
    {
        public override string Name => "P2-2 协作程序 LB";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 26);
        public override PhaseData Phase => Scene.P2;
        public override string Description =>
            "场心正北 7 米集合，本机引导射手天箭，MT 接北线，ST 接南线。\n" +
            "两坦引导盾击，单吃者远离，其余七人分摊能量投射。宇宙记忆后结束。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { Role8Option() };
        protected override int HelperCount => 10;
        private const double EndAt = 44.5;

        private bool _warnedProtectedTarget;

        /// <summary>保护期间只提醒第一次以 F 为主目标的主动攻击，平 A 和攻击 M 时的溅射不计。</summary>
        internal override void OnPlayerAbility(PlayerActionResult result)
        {
            var female = Scene.OmegaM2F;
            if (_warnedProtectedTarget || result.IsAutoAttack || result.PrimaryAttackTarget?.Identity != female.Entity.Identity ||
                !female.HasStatus(Statuses.无敌_P2))
                return;

            _warnedProtectedTarget = true;
            var self = new[] { Self };
            Report(MechanicError.Rule("欧米茄武装戍卫", self, "欧米茄 F 受到保护，请攻击欧米茄 M。")
                .WithAttribution(self, "自身攻击了受保护的 F"));
        }

        protected override void PrepareBosses()
            => Scene.PrepareLandedTwins(SimPosition.Ellipse(Center, 5).Sample(MovementRandom), transition: false);

        internal override SimPosition InitialPartyPosition(int slot) => ArrowBait;

        internal void Announce() => Scene.EntityManager.BattleTalk(7634, 35804, 6000, actorId: Scene.OmegaM2F.Id);

        internal override SimTimeline BuildExercise()
            => new SimTimeline()
                .At(0, () => Scene.StartP2Combat(true), "双子可选中")
                .At(0, Announce, "协作程序 LB 对白")
                .At(0, BuildMechanic())
                .At(EndAt, Scene.OmegaM2F.StopCasting, "单练结束，取消激光骤雨")
                .At(EndAt, Complete, "二运结束");

        /// <summary>双子归位后 M 展翼、F 读激光骤雨。七个分身依次处理刀光剑舞、天箭、陨石、盾击与宇宙记忆。</summary>
        internal SimTimeline BuildMechanic()
        {
            var male = Scene.OmegaF2M;
            var female = Scene.OmegaM2F;
            var timeline = new SimTimeline();
            timeline.At(0, () => male.Cast(Actions.协作程序LB_M), "协作程序 LB（M）");
            timeline.At(0, () => female.Cast(Actions.协作程序LB_F), "协作程序 LB（F）");
            timeline.At(0, () => MoveAll(ArrowBait, (2.5, 4.3), 14.7), "北侧集合引导射手天箭");
            timeline.At(0.1, SpawnLimitlessClones, "生成七个协作程序 LB 分身");
            timeline.At(8.1, RevealLimitlessClones, "北侧眼睛与五个场外分身登场");
            timeline.At(8.1, () => ReturnTwin(male, Actions.双子归位M, Center), "M 跳回场中");
            timeline.At(8.1, () => ReturnTwin(female, Actions.双子归位F, FemaleLanding), "F 跳回北侧");
            timeline.At(9.2, () => male.ActorMove(male.Pos3D, 0, 90), "M 落地后转向南");
            timeline.Repeat(9.2, 0.3, 4, TurnFemale, "F 落地后转向南");
            timeline.At(9.9, () => female.SetStatus(Statuses.无敌_P2), "F 无敌");
            timeline.At(10, () => male.Execute(Actions.欧米茄武装戍卫), "欧米茄武装戍卫");
            timeline.At(10, () => female.Cast(Actions.激光骤雨, heading: 0), "激光骤雨狂暴读条");
            timeline.At(10.15, LinkBlades, "刀光剑舞连线");
            timeline.At(10.25, () => _arrowHeading = OmegaMF.SagittariusArrow(this, _archerM, Scene.Party[Self]), "射手天箭锁定本机方向");
            timeline.At(10.3, () => OmegaMF.EquipShield(this, _shieldM), "分身合成盾");
            timeline.At(10.7, CollectBlades, "坦克接线");

            // 展翼动作与持续特效同时生效，554 指定武装戍卫的状态特效。
            timeline.At(11.4, () => male.SetModelState(31), "M 展翼");
            timeline.At(11.4, () => male.SetStatus(Statuses.武装戍卫, 554, male), "M 武装戍卫特效");
            timeline.At(14.15, MoveBlades, "坦克拉线至场边");
            timeline.At(14.7, AvoidArrow, "人群躲射手天箭和刀光剑舞");
            timeline.At(18.85, BaitShield, "盾连击 S 引导与人群回中");

            timeline.At(23.55, () => DismissClones(2.2, _bladeF, _bladeM), "刀光剑舞分身退场");
            timeline.At(24.15, () => OmegaMF.Meteors(this, _meteorF), "三人猎物与陨石头标");
            timeline.At(24.45, () => OmegaMF.ShieldCombo(this, _shieldM, AllSlots, ResolveShield, dash: true), "盾连击 S 读条");
            timeline.At(28.55, () => DismissClones(2.35, _archerM), "射手天箭分身退场");
            timeline.At(31.1, RevealMemory, "宇宙记忆分身登场");
            timeline.At(33.05, () => MoveAll(SimPosition.Ellipse(Center, 4), (34.5, 36.5), 43), "分摊后回中");

            timeline.At(35.8, () => DismissClones(2.35, _shieldM), "盾连击 S 分身退场");
            timeline.At(36.2, () => OmegaMF.CosmoMemory(this, _memoryF, _memoryM), "宇宙记忆眼睛发光");
            timeline.At(37.4, () => DismissClones(2.35, _meteorF), "陨石流星分身退场");
            timeline.At(44.4, () => DismissClones(2.2, _memoryF, _memoryM), "宇宙记忆分身退场");
            return timeline;
        }

        private static readonly Vector2 FemaleLanding = new Vector2(100, 90);

        /// <summary>归位动作朝向落点，先原地转身，0.8 秒后仍保持跳跃方向落地。</summary>
        private void ReturnTwin(SimActor twin, ActionDef action, Vector2 destination)
        {
            twin.FollowTopEnmity = EnmityFollowMode.Disabled;
            var heading = (float)twin.JudgementPosition.HeadingTo(destination);
            var landing = new Vector3(destination, 0);
            twin.ExecuteAt(action, landing, heading, hits: new[] { twin });
            Scheduler.ScheduleRelativeToNode(0.1, () => twin.ActorMove(twin.Pos3D, heading, 90), "双子转向落点");
            Scheduler.ScheduleRelativeToNode(0.8, () => FinishJump(twin, destination, heading), "双子落地");
        }

        private void TurnFemale(int step)
        {
            // F 从北经西转向南，每次最多转过 75°。最后一次转向前起读激光骤雨。
            var heading = (float)Math.Min(0, -170 + 75 * step).Deg();
            Scene.OmegaM2F.ActorMove(new Vector3(FemaleLanding, 0), heading, 90);
        }
    }
}
