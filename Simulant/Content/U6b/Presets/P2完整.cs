using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.EntityDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Runtime.PlayerActions;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Scene;

namespace Simulant.Content.U6b.Presets
{
    /// <summary>从双子进场到六手退场。子预设共享场上的本体、血量和小队。</summary>
    [PhaseSelectionOrder(2.9)]
    internal sealed class P2完整 : U6bPreset
    {
        public override string Name => "P2 完整阶段";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 26);
        public override PhaseData Phase => Scene.P2;
        public override string Description => "完整练习 P2 开场至 P2.5 结束。沿用单独练习的解法设置。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(InitialMaleTank), "双 T 拉怪", 0, "面向正北，M 在西侧，F 在东侧。",
                (0, "MT 初始在左侧（M）"),
                (1, "MT 初始在右侧（F）"))
        };

        internal int InitialMaleTank { get; set; }
        protected override int HelperCount => 20;

        private const double SynergyAt = 27.75;
        private const double LandingAt = SynergyAt + P21协作程序PT.EndAt;
        private const double LimitlessAt = LandingAt + 15.5;

        private P22协作程序LB _limitless;

        /// <summary>每次主动攻击的主目标被防护程序屏蔽时都提醒，武装戍卫由二运预设处理。</summary>
        internal override void OnPlayerAbility(PlayerActionResult result)
        {
            _limitless?.OnPlayerAbility(result);
            // 双子会交换形态，按结算时的主目标结果判断，避免通知到达时防护程序已经解除。
            if (result.IsAutoAttack || result.PrimaryAttackResolution != PlayerAbilityResolution.Ineffective)
                return;

            var self = new[] { Self };
            Report(MechanicError.Rule("防护程序", self, "本次攻击无效，请切换到另一名欧米茄。")
                .WithAttribution(self, "自身攻击了防护程序屏蔽的目标"));
        }

        protected override void PrepareBosses() => Scene.PrepareTwins(entrance: true);

        internal override SimPosition InitialPartyPosition(int slot) => P21协作程序PT.TwinPosition(slot, InitialMaleTank);

        protected override void LoadSubPresetOptions(PresetConfiguration options)
            => InitialMaleTank = options.Read(nameof(InitialMaleTank), 0);

        internal override SimTimeline BuildExercise()
        {
            var timeline = BuildMechanic(out var endAt);
            return timeline.At(endAt, Complete, "P2 结束");
        }

        /// <summary>双子的击破时刻各抽一次。F 退场即为步进环形零点，返回的结束时刻相对本段开场。</summary>
        internal SimTimeline BuildMechanic(out double endAt)
        {
            var maleAt = 113.6 - 2 + 8 * Random.NextDouble();
            var femaleAt = 136.05 + 5 * Random.NextDouble();
            var timeline = BuildTwinOpening();
            timeline.At(0, () => PlayTwinHp(maleAt, femaleAt), "双子血量");
            timeline.At(SynergyAt, CreateSubPreset<P21协作程序PT>().BuildMechanic());
            _limitless = CreateSubPreset<P22协作程序LB>();
            var rings = CreateSubPreset<P25分散分摊>();
            timeline.At(LandingAt, BuildLandedTwins());
            timeline.At(LimitlessAt - 0.4, _limitless.Announce, "协作程序 LB 对白");
            timeline.At(LimitlessAt, _limitless.BuildMechanic());
            timeline.At(maleAt, BuildMaleDefeat());
            timeline.At(122.4, () => MoveAll(GatherAtFemale, (123.9, 126.4), femaleAt), "宇宙记忆后靠近 F");
            timeline.At(femaleAt, DefeatFemale, "打断激光骤雨");
            timeline.At(femaleAt, rings.BuildMechanic());
            endAt = femaleAt + P25分散分摊.EndAt;
            return timeline;

            // F 位于北侧集合圆的北端。近战取以 F 为北端的小圆，最远距目标圈 2.5 米。
            SimPosition GatherAtFemale(int slot)
            {
                if (!IsMelee(slot))
                    return rings.InitialPartyPosition(slot);

                var female = Scene.OmegaM2F;
                var radius = (female.Entity.HitboxRadius + 2.5f) / 2;
                return SimPosition.Ellipse(female.Pos + new Vector2(0, radius), radius);
            }
        }

        /// <summary>双子初次登场，分组处理防御程序和两发太阳射线。</summary>
        private SimTimeline BuildTwinOpening()
        {
            var male = Scene.OmegaM2F;
            var female = Scene.OmegaF2M;
            var timeline = new SimTimeline();
            timeline.At(0, OpeningTwins, "双子登场，保持开场分组");
            timeline.At(0.95, () => male.PlayTimeline(7747), "西侧 M 登场");
            timeline.At(0.95, () => female.PlayTimeline(7747), "东侧 F 登场");
            timeline.At(2.05, () => Scene.StartP2Combat(false, InitialMaleTank), "双子可选中");
            timeline.At(3.25, () => male.BeginCast(Actions.防御程序M), "防御程序 M");
            timeline.At(3.25, () => female.BeginCast(Actions.防御程序F), "防御程序 F");
            timeline.At(6.25, ResolveProtection, "双子各对四人施加防护程序");
            timeline.At(9.4, () => OmegaMF.SolarRay(this, male, Actions.太阳射线M, "太阳射线 M"), "太阳射线 M");
            timeline.At(9.4, () => OmegaMF.SolarRay(this, female, Actions.太阳射线F, "太阳射线 F"), "太阳射线 F");
            timeline.At(14.7, () => MoveAll(InitialPartyPosition, (16, 19), SynergyAt), "太阳射线后在各自一侧调整站位");
            timeline.Repeat(19, 3.05, 3, _ => AutoAttackTwin(male, Actions.AutoAttack_P2M), "M 普攻");
            timeline.Repeat(19, 3.05, 3, _ => AutoAttackTwin(female, Actions.AutoAttack_P2F), "F 普攻");
            timeline.At(27.7, () => Scene.EntityManager.BattleTalk(7634, 35803, 6000, actorId: female.Id), "协作程序 PT 对白");
            timeline.At(SynergyAt + 2, () => Provoke(1 - InitialMaleTank, male), "东侧坦克挑衅即将变为 F 的 M");
            timeline.At(SynergyAt + 3.15, () => Provoke(InitialMaleTank, female), "西侧坦克挑衅即将变为 M 的 F");
            return timeline;

            void Provoke(int slot, SimActor target)
            {
                if (slot != Self)
                    Scene.Party[slot].Provoke(target);
            }
        }

        private void OpeningTwins()
        {
            // 会话已经应用了 P2 的音乐，补记入场时的切歌事件，供宝宝椅初始化一运。
            Scene.EntityManager.LogDirector(DirectorCommand.SetBaseBgm, Scene.P2.BGM);
            Scene.EntityManager.BattleTalk(7633, 35802, 6000, actorId: Scene.OmegaM2F.Id);
            MoveAll(slot => Scene.Party[slot].Pos, 0, 14.7, urgent: true);
        }

        /// <summary>血量跟随原实体。F 在 M 退场解除无敌后才继续掉血，双子各自提前 50 毫秒降至 1，供退场技能记录。</summary>
        private void PlayTwinHp(double maleAt, double femaleAt)
        {
            new SimHpTrack(
                (0, Npcs.欧米茄F2M.MaxHp), (7.88, 3755062), (17.84, 3098227), (26.88, 2600712),
                (33.85, 2286662), (LandingAt, 2286662), (65.83, 2270909), (74.85, 1974824),
                (83.91, 1681385), (93.8, 1206173), (104.87, 539840), (maleAt - 0.05, 1))
                .Play(Scene.OmegaF2M, TimelineOrigin);
            new SimHpTrack(
                (0, Npcs.欧米茄M2F.MaxHp), (5.83, 4052128), (14.87, 3551684), (26.88, 3173947),
                (33.85, 2978039), (LandingAt, 2978039), (71.85, 2577258), (83.91, 2000602),
                (87.8, 1768090), (maleAt, 1768090), (femaleAt - 0.05, 1))
                .Play(Scene.OmegaM2F, TimelineOrigin);
        }

        /// <summary>防御程序从 M 开始交替选取离各自最远、尚未分组的队员，每人只会命中一次。</summary>
        private void ResolveProtection()
        {
            var male = Scene.OmegaM2F;
            var female = Scene.OmegaF2M;
            var party = Scene.Snapshot().Alive();
            var maleOrder = party.Farthest(male.Pos, party.Members.Count);
            var femaleOrder = party.Farthest(female.Pos, party.Members.Count);
            var assigned = new HashSet<int>();
            var maleHits = new List<SimActor>(4);
            var femaleHits = new List<SimActor>(4);
            for (var i = 0; i < party.Members.Count; i++)
            {
                var order = i % 2 == 0 ? maleOrder : femaleOrder;
                var hits = i % 2 == 0 ? maleHits : femaleHits;
                var target = order.First(member => !assigned.Contains(member.Slot));
                assigned.Add(target.Slot);
                hits.Add(target.Actor);
            }

            // 防护程序没有施加者，按技能命中名单延迟生效，不在生效时重新选人。
            foreach (var actor in male.Execute(Actions.防御程序M, hits: maleHits).HitActors)
                actor.SetStatus(Statuses.防护程序M.Delay(0.75));
            foreach (var actor in female.Execute(Actions.防御程序F, hits: femaleHits).HitActors)
                actor.SetStatus(Statuses.防护程序F.Delay(0.75));
        }

        /// <summary>从一运落地计时。两具本体保留上天前的仇恨，各自追随当前一仇。</summary>
        private SimTimeline BuildLandedTwins()
        {
            var male = Scene.OmegaF2M;
            var female = Scene.OmegaM2F;
            var timeline = new SimTimeline();
            timeline.At(0, () => Scene.StartP2Combat(landed: true, maleTank: null), "双子交换形态后落地");
            timeline.At(0, PullTwins, "将 M 拉回场中");
            timeline.Repeat(3, 3.04, 5, _ => AutoAttackTwin(female, Actions.AutoAttack_P2F), "F 普攻");
            timeline.Repeat(4.05, 3.02, 2, _ => AutoAttackTwin(male, Actions.AutoAttack_P2M), "M 普攻");
            timeline.At(5, CheckTankSwap, "检查换 T");
            timeline.At(9.2, () => OmegaMF.EquipShield(this, male), "本体 M 合成盾");
            timeline.At(20.45, ClearProtection, "防护程序解除");
            return timeline;
        }

        /// <summary>M 的一仇穿过场中，在对侧距目标圈 2.5 米处停下，使 M 追到场中。双子同仇时优先拉 M。</summary>
        private void PullTwins()
        {
            var male = Scene.OmegaF2M;
            var tankM = male.GetPartyEnmityOrder()[0];
            var tankF = Scene.OmegaM2F.GetPartyEnmityOrder()[0];
            var pull = Center + Vector2.Normalize(Center - male.Pos) * (male.Entity.HitboxRadius + 2.5f);
            Move(Scene.Party.IndexOf(tankM), SimPosition.Ellipse(pull, 0.75f), (1, 2), 15.7);
            if (tankF != tankM)
                Move(Scene.Party.IndexOf(tankF), SimPosition.Ellipse(Center + new Vector2(0, 5), 1), (2.0, 3.8), 15.7);
        }

        private void CheckTankSwap()
        {
            if ((PlayerSlot == Role8.MT || PlayerSlot == Role8.ST) &&
                Scene.OmegaF2M.GetPartyEnmityOrder()[0] == Scene.OmegaM2F.GetPartyEnmityOrder()[0])
                GameChat.SendEcho("未完成换 T");
        }

        private void ClearProtection()
        {
            foreach (var actor in Scene.Party)
            {
                actor.RemoveStatus(Statuses.防护程序M);
                actor.RemoveStatus(Statuses.防护程序F);
            }
        }

        /// <summary>M 退场后解除 F 的无敌，液化演出从本轮 M 的击破时刻起算。</summary>
        private SimTimeline BuildMaleDefeat()
        {
            var male = Scene.OmegaF2M;
            return new SimTimeline()
                .At(0, DefeatMale, "M 退场，F 解除无敌")
                .At(1.05, () => Scene.NextDummy(male.Pos).Execute(Actions.变形演出1), "M 液化特效")
                .At(1.15, () => OmegaMF.Liquid(male, true), "M 液化")
                .At(2.2, () => male.Execute(Actions.变形演出2), "M 液化动作")
                .At(2.75, () => male.SetModelState(11), "M 液态待机");
        }

        private void DefeatMale()
        {
            var male = Scene.OmegaF2M;
            HideTwin(male);
            male.RemoveStatus(Statuses.武装戍卫);
            male.Execute(Actions.双子退场M);
            Scene.OmegaM2F.RemoveStatus(Statuses.无敌_P2);
            Scene.EntityManager.SetCombatTarget(Scene.OmegaM2F);

            // M 的击破时刻不固定，提前解除近战的回中指令，让其追击 F。关闭自动攻击时继续回中。
            foreach (var slot in AllSlots)
                if (slot != Self && IsMelee(slot) && Scene.Party[slot].BehaviorOptions.AttackTarget)
                    Scene.Party[slot].StopMoving();
        }

        private bool IsMelee(int slot) => SimJobActions.For(Scene.Party[slot].Job)?.Melee == true;

        private void DefeatFemale()
        {
            var female = Scene.OmegaM2F;
            female.StopCasting();
            HideTwin(female);
            female.Execute(Actions.双子退场F);
        }
    }
}
