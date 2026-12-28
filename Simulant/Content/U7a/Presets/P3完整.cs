using Simulant.Content.U7a.EntityDefs;
using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Mechanics;
using Simulant.Core.Environment;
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
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Presets
{
    [PhaseSelectionOrder(3.9)]
    internal sealed class P3完整 : U7aPreset
    {
        public override PhaseData Phase => Scene.P3;

        public override string Name => "P3 完整";
        public override string Author => "Akitokunnn";
        public override DateTime LastUpdated => new DateTime(2026, 12, 27);
        public override string Description => "连续练习 P3 的完整机制，到记忆终结结束。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            new LabelOption("沿用各阶段模拟中的可用选项。"),
            Role8Option()
        };

        private const double RelativityAt = 8.268;
        private const double BlackHaloAt = 77.595;
        private const double BlackHaloHitAt = 82.640;
        private const double ApocalypseAt = 94.985;

        private static readonly SimHpTrack HpTrack = new SimHpTrack(
            (0, Npcs.暗之巫女_P3.MaxHp), (8.66, 29450835), (16.69, 28120238), (24.80, 26540502),
            (32.86, 25188544), (40.88, 23985606), (49.08, 22903087), (57.11, 21512668),
            (65.16, 21083046), (73.39, 19408926), (81.40, 17323683), (89.43, 15537450),
            (97.44, 13818001), (105.67, 12608301), (113.72, 11392343), (121.98, 10330717),
            (130.08, 9193771), (138.12, 7769703), (146.13, 6478056), (154.21, 5276646), (160.857, 4277642));

        protected override int HelperCount => 20;

        protected override void PrepareBosses() => Scene.PrepareOracle(full: true);

        protected override SimTimeline BuildExercise()
        {
            var relativity = CreateSubPreset<P31时间压缩绝>();
            var apocalypse = CreateSubPreset<P32启示>();
            var timeline = new SimTimeline();
            timeline.At(0, () => HpTrack.Play(Scene.OracleP3, Origin), "开始回放暗之巫女血量");
            timeline.At(0, () => Scene.OracleP3.Cast(Actions.地狱审判).OnHit(DropToOneHp), "地狱审判读条");
            timeline.At(3.584, () => ShowDialogue(27, Scene.OracleP3), "ShowDialogue 暗之巫女：为世界取回真正黑暗之人！");
            timeline.At(7.138, 跳跃.Build(Scene.OracleP3, Actions.跳跃_暗, new Vector3(Center, 0), 0.585, πf));
            timeline.At(8.173, relativity.BuildOpening());
            timeline.At(8.173, () => SetWeather(Scene.P4.Weather, 0), "切换时间压缩天气");
            timeline.At(RelativityAt, relativity.BuildMechanic());
            foreach (var time in new[] { 69.367, 77.376, 85.409, 88.448, 93.508, 101.553, 108.623, 137.996, 146.034 })
                timeline.At(time, () => AttackTopEnmity(Scene.OracleP3, Actions.AutoAttack_P3), "暗之巫女普攻");
            timeline.At(69.367, () =>
            {
                Scene.PlayMapEffect(0x28, 0x40, 1);
                SetWeather(Phase.Weather, 0);
                Scene.OracleP3.PlayVoice(8205573);
            }, "地板和天气复原，暗之巫女语音");
            timeline.At(69.455, () => Scene.OracleP3.Cast(Actions.脉冲星震波), "脉冲星震波读条");
            timeline.At(74.523, () => MoveAll(BlackHaloPosition, BlackHaloAt - 0.2, BlackHaloHitAt + 0.1, urgent: true), "坦克去 A 点引导黑色光环");
            timeline.At(BlackHaloAt, BuildBlackHalo());
            timeline.At(89.839, () =>
            {
                Scene.OracleP3.Cast(Actions.延迟咏唱_递进);
                Scene.OracleP3.PlayVoice(8205572);
            }, "延迟咏唱·递进读条及语音");
            timeline.At(ApocalypseAt - 6, () => MoveAll(apocalypse.Preposition, ApocalypseAt - 0.15, ApocalypseAt, urgent: true), "启示前分组站位");
            timeline.At(ApocalypseAt, apocalypse.BuildMechanic());
            timeline.At(ApocalypseAt + P32启示.SpiritTakerAt, () => Scene.OracleP3.FollowTopEnmity = EnmityFollowMode.Disabled, "碎灵一击起停止跟随一仇");
            timeline.At(134.6, () => Scene.OracleP3.FollowTopEnmity = EnmityFollowMode.FacingOnly, "至黑之舞后跟随一仇转向");
            timeline.At(147.777, () => Scene.OracleP3.Cast(Actions.记忆终结), "记忆终结读条");
            timeline.At(157.829, () => Scene.NextDummy(Center, Scene.OracleP3.Heading).Execute(Actions.记忆终结_结算), "记忆终结全屏伤害");
            timeline.At(161.307, () => Scene.OracleP3.SetTargetable(false), "暗之巫女不可选中");
            timeline.At(161.307, Complete, "P3 结束");
            timeline.At(161.396, () => Scene.OracleP3.PlayTimeline(3213), "暗之巫女退场动作");
            timeline.At(162.341, () => Scene.OracleP3.SetModelState(4), "暗之巫女退场姿态");
            return timeline;
        }

        private static void DropToOneHp(ActionResult hit)
        {
            foreach (var actor in hit.HitActors)
                actor.SetHp(1);
        }

        /// <summary>起读时锁定一仇，结算朝向该队员的判定位置。读条中换仇不换目标。</summary>
        private SimTimeline BuildBlackHalo()
        {
            SimActor target = null;
            return new SimTimeline()
                .At(0, () =>
                {
                    target = Scene.OracleP3.GetPartyEnmityOrder()[0];
                    Scene.OracleP3.BeginCast(Actions.黑色光环, target);
                }, "黑色光环读条")
                .At(BlackHaloHitAt - BlackHaloAt, Resolve, "黑色光环结算，此后跟随一仇转向");

            void Resolve()
            {
                var snapshot = Scene.Snapshot();
                var heading = (float)Scene.OracleP3.Pos.HeadingTo(snapshot.PositionOf(target));
                Scene.OracleP3.ActorMove(Scene.OracleP3.Pos3D, heading, 90);
                var hit = Scene.OracleP3.Execute(Actions.黑色光环, heading: heading, snapshot: snapshot);
                Scene.OracleP3.FollowTopEnmity = EnmityFollowMode.FacingOnly;

                var nonTanks = hit.Hits.Where(member => member.Slot >= 2).Select(member => member.Slot).ToArray();
                if (nonTanks.Length == 0)
                    return;

                // 模拟队友按预设站位。自己引导时检查是否扫到队友，其余人只检查自己是否误入扇形。
                var source = Scene.Party.IndexOf(target);
                var responsible = source == Self || nonTanks.Contains(Self);
                var error = MechanicError.Rule("黑色光环", nonTanks, $"{Roles[source]} 引导的扇形击中了非坦克。");
                ReportSelf(null, error, responsible, source == Self ? "请将扇形引向 A 点" : "请避开坦克方向的扇形");
            }
        }

        private static SimPosition BlackHaloPosition(int slot)
            => slot < 2 ? Spot(Center - new Vector2(0, 10), 0.3f) : Spot(Center + new Vector2(slot % 2 == 0 ? -6 : 6, 4), 0.5f);
    }
}
