using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.EntityDefs;
using Simulant.Content.U7a.Mechanics;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;

namespace Simulant.Content.U7a.Presets
{
    [PhaseSelectionOrder(4.0)]
    internal sealed class P4完整 : U7aPreset
    {
        // 时间结晶之前是 P3 的天气，正北水晶在赋形后才出现。
        public override PhaseData Phase => Scene.P4Opening;

        public override string Name => "P4 完整";
        public override string Author => "Akitokunnn";
        public override DateTime LastUpdated => new DateTime(2026, 12, 27);
        public override string Description =>
            "连续练习 P4 的完整机制，包含天光轮回、光与暗的龙诗、死亡轮回、无尽顿悟和时间结晶。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            new LabelOption("沿用各阶段模拟中的可用选项。"),
            Role8Option()
        };

        private const double AkhRhaiCastAt = 14.197;
        private const double AkhRhaiHitAt = 16.653;
        private const double OracleEntranceAt = 20.190;
        private const double DarklitAt = 23.853;
        private const double AkhMornAt = 60.575;
        private const double CrystallizeAt = 80.336;
        private const double DefeatAt = CrystallizeAt + 81.281;

        // 时间结晶期间两名巫女不可选中，血量保持不变。
        private static readonly SimHpTrack ShivaHp = new SimHpTrack(
            (0, Npcs.希瓦_P4开场.MaxHp), (7.68, 10527167), (13.93, 9631007), (20.05, 8644477), (27.08, 7541522), (33.11, 6647980),
            (39.42, 5718331), (45.47, 5078676), (52.71, 4645796), (59.68, 4371185), (71.98, 3800426), (78.64, 3540481),
            (85.93, 2941330), (93.40, 2256040), (143.82, 2256040), (149.86, 1490091), (155.98, 763889), (160.19, 108953), (DefeatAt, 1));
        private static readonly SimHpTrack OracleHp = new SimHpTrack(
            (OracleEntranceAt, Npcs.暗之巫女_P4开场.MaxHp), (27.88, 10669533), (33.92, 9213506), (40.09, 8014704), (46.24, 7073608),
            (52.40, 6632257), (58.42, 5697564), (64.60, 5041499), (70.68, 4212263), (76.77, 3611566), (85.58, 2576907),
            (93.89, 1568989), (144.14, 1557811), (150.44, 621333), (155.36, 1));

        private Vector2[] _akhRhai;

        private SimActor Shiva => Scene.ShivaP4;
        private SimActor Oracle => Scene.OracleP4;

        protected override int HelperCount => 32;

        // 希瓦和暗之巫女的敌对列表编号为 V、W，沙漏和龙头顺延。
        protected override void PrepareExercise() => Scene.StartEnemyListLettersAt('V');

        protected override SimActor PrepareBosses() => Scene.PrepareP4();

        protected override void PrepareAdditionalActors() => Scene.PrepareHourglasses();

        protected override void SetOpeningEnmity() => Scene.SetCombatTarget(Shiva);

        protected override SimTimeline BuildExercise()
        {
            var timeline = BuildOpening();
            timeline.At(DarklitAt - 1.427, () => Shiva.FollowTopEnmity = EnmityFollowMode.Disabled, "希瓦停止跟随一仇");
            timeline.At(DarklitAt - 1.427, 双巫女跳跃.Build(Scene, Center, Center + new Vector2(0, 5)));
            timeline.At(DarklitAt, CreateSubPreset<P41光与暗的龙诗>().BuildMechanic());
            timeline.At(25.872, Scene.FreezePhantoms());
            timeline.At(26.450, () => ProvokeShiva(0), "MT 挑衅希瓦");
            timeline.At(53.201, CastEdgeOfOblivion, "忘却的此岸读条");
            timeline.At(57.657, () => MoveAll(死亡轮回.GroupPosition, AkhMornAt + 3.782, AkhMornAt + 死亡轮回.MornAfahAt), "死亡轮回前左右分组");
            timeline.At(58.205, AutoAttack, "希瓦和圣龙普攻");
            timeline.At(AkhMornAt - 1.253, 死亡轮回.Jump(Scene));
            timeline.At(60.486, () => ShowDialogue(53, Npcs.双巫女对白), "ShowDialogue 双巫女：光与暗的力量汇聚于此！");
            timeline.At(AkhMornAt, 死亡轮回.Build(this));
            timeline.At(CrystallizeAt - 1.245, 双巫女跳跃.Build(Scene, Center + new Vector2(0, 5), Center));
            timeline.At(CrystallizeAt - 0.082, () => SetWeather(Scene.P4.Weather, 0), "时间结晶天气");
            timeline.At(CrystallizeAt, CreateSubPreset<P42时间结晶>().BuildMechanic());
            timeline.At(CrystallizeAt + 61.344, () => SetWeather(Phase.Weather, 0), "恢复天气");
            timeline.At(CrystallizeAt + 69.883, CastEdgeOfOblivion, "忘却的此岸读条");
            timeline.At(CrystallizeAt + 80.165, () => Oracle.SetTargetable(false), "暗之巫女不可选中");
            timeline.At(CrystallizeAt + 80.254, () =>
            {
                Oracle.PlayTimeline(4576);
                Shiva.Cast(Actions.绝对零度_P4);
            }, "暗之巫女隐藏，希瓦绝对零度读条");
            timeline.At(DefeatAt, () =>
            {
                Shiva.StopCasting();
                Shiva.SetTargetable(false);
            }, "希瓦中断绝对零度");
            timeline.At(DefeatAt + 0.092, () => Shiva.PlayTimeline(4581), "希瓦隐去");
            timeline.At(DefeatAt + 0.092, Complete, "P4 结束");
            return timeline;
        }

        /// <summary>希瓦赋形、水晶和圣龙出现，全队在希瓦两侧引导天光轮回，随后暗之巫女登场。</summary>
        private SimTimeline BuildOpening()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () =>
            {
                ShivaHp.Play(Shiva, Origin);
                OracleHp.Play(Oracle, Origin);
            }, "开始回放两名巫女血量");
            timeline.At(0, () => Shiva.Cast(Actions.赋形), "赋形读条");
            timeline.At(0, () => ProvokeShiva(1), "ST 挑衅希瓦");
            timeline.At(0, () => MoveAll(slot => AkhRhaiPosition(slot, 7, 93), AkhRhaiCastAt - 1, AkhRhaiCastAt + 0.45), "在希瓦两侧引导天光轮回");
            timeline.At(6.074, () => Scene.PlayMapEffect(0x2E, 2), "正北水晶场地效果");
            timeline.At(6.380, () =>
            {
                Scene.Crystal.Actor.EnableDraw();
                Scene.Crystal.Actor.SetTargetable(true);
            }, "未来的碎片出现");
            timeline.At(6.790, () => Shiva.MoveNetworkTo(new Vector2(100.39f, 95.71f), 90), "希瓦走向场中");
            timeline.At(7.186, () =>
            {
                Scene.RynePhantom.PlayTimeline(7750);
                Scene.GaiaPhantom.PlayTimeline(7750);
            }, "水晶内的幻影现身");
            timeline.At(9.110, ArmShiva, "希瓦赋形");
            timeline.At(9.197, () =>
            {
                Scene.Wyrm.ActorSetPos(Shiva.Pos3D, Shiva.Heading);
                Scene.Wyrm.EnableDraw();
                Shiva.ActorControl(ActorControlCategory.SetNpcPartState, 0, 1, Scene.Wyrm.Id);
            }, "圣龙出现");
            timeline.At(AkhRhaiCastAt, CastAkhRhai, "天光轮回八处读条");
            timeline.At(AkhRhaiCastAt, CastEdgeOfOblivion, "忘却的此岸读条");
            timeline.At(14.208, () => Scene.NextDummy(Scene.Wyrm.Pos).Execute(Actions.圣龙护甲), "圣龙护甲");
            timeline.At(AkhRhaiCastAt + 0.45, () => MoveAll(slot => AkhRhaiPosition(slot, 1.8f, 102), AkhRhaiHitAt - 0.15, DarklitAt, urgent: true),
                "离开天光轮回");
            timeline.At(AkhRhaiHitAt, () => ResolveAkhRhai(Actions.天光轮回_读条), "天光轮回首段");
            timeline.Repeat(16.747, 0.582, 10, _ => ResolveAkhRhai(Actions.天光轮回_结算), "天光轮回后续");
            foreach (var time in new[] { 17.144, 20.190, 23.227 })
                timeline.At(time, AutoAttack, "希瓦和圣龙普攻");
            timeline.At(OracleEntranceAt, () =>
            {
                Oracle.SetTargetable(true);
                Scene.EntityManager.SetSecondaryBossEnmity(Oracle);
            }, "暗之巫女可选中");
            timeline.At(OracleEntranceAt + 0.083, () => Oracle.PlayTimeline(4564), "暗之巫女登场");
            return timeline;
        }

        private void ArmShiva()
        {
            ShowDialogue(5, Shiva);
            Shiva.BeginFormChange(Npcs.希瓦_P4);
            Shiva.SetModelState(Npcs.希瓦战斗姿态);
            Shiva.SetFormStatus(Npcs.希瓦_P4);
            Shiva.FollowTopEnmity = EnmityFollowMode.FacingOnly;
        }

        private void ProvokeShiva(int slot)
        {
            if (slot != Self && Shiva.GetPartyEnmityOrder()[0] != Scene.Party[slot])
                Scene.Party[slot].Provoke(Shiva);
        }

        /// <summary>圣龙与希瓦同时普攻，打希瓦的二仇。</summary>
        private void AutoAttack()
        {
            var order = Shiva.GetPartyEnmityOrder();
            Shiva.Execute(Actions.AutoAttack_P4希瓦, order[0]);
            Scene.Wyrm.Execute(Actions.AutoAttack_P4圣龙, order[1]);
        }

        private void CastEdgeOfOblivion() => Scene.Crystal.Actor.CastUntargeted(Actions.忘却的此岸);

        private static SimPosition AkhRhaiPosition(int slot, float distance, float y)
            => Spot(new Vector2(Center.X + (slot % 2 == 0 ? -distance : distance), y), 0.35f);

        private void CastAkhRhai()
        {
            _akhRhai = Scene.Snapshot().Members.Select(member => member.Position).ToArray();
            foreach (var position in _akhRhai)
                Scene.NextDummy(position).BeginCastUntargeted(Actions.天光轮回_读条);
        }

        /// <summary>八处圆圈大多重叠，每段合并成一条提示。</summary>
        private void ResolveAkhRhai(ActionDef action)
        {
            var hits = _akhRhai.SelectMany(position => Scene.NextDummy(position).ExecuteAt(action, Scene.Ground(position)).Hits)
                .Select(hit => hit.Slot).Distinct().ToArray();
            if (hits.Length != 0)
                Report(MechanicError.Fixed("天光轮回", Array.Empty<int>(), hits).WithAttribution(hits));
        }
    }
}
