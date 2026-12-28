using Simulant.Content.U6b.EntityDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;

namespace Simulant.Content.U6b.Presets
{
    /// <summary>从欧米茄可选中前的对白开始，沿用同一本体和小队，直到蓝屏伤害结算。</summary>
    [PhaseSelectionOrder(4.9)]
    internal sealed class P34完整 : U6bPreset
    {
        public override string Name => "P3～P4 完整阶段";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 28);
        public override PhaseData Phase => Scene.P3;
        public override string Description =>   
            "连续练习「你好，世界」、「屏幕探测」和「蓝屏」。\n" +
            "「屏幕探测」沿用单练的优先级、自动标点和等概率设置。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { Role8Option() };
        protected override int HelperCount => 20;
        protected override bool KeepPlayerPosition => true;
        protected override double StartDelay => 6;

        // 以 P3 本体可选中为零点。屏幕探测从本体起读算起，蓝屏阶段从系统关闭算起。
        private const double HelloWorldAt = 4.1;
        private const double MonitorAt = HelloWorldAt + 124.85;
        private const double ShutdownAt = MonitorAt + 15.5;

        private static readonly SimHpTrack HpTrack = new SimHpTrack(
            (0, Npcs.欧米茄_P3.MaxHp), (9.806, 10345074), (19.999, 9340388), (29.709, 8525364),
            (39.970, 7821732), (49.829, 7175503), (59.921, 6506143), (69.826, 5816389),
            (79.982, 5012410), (89.909, 3989055), (99.965, 3140473), (109.646, 2575838),
            (119.884, 1953427), (129.891, 1214553), (139.952, 322253), (ShutdownAt, 1));

        protected override void PrepareBosses() => Scene.PrepareP3Omega(entrance: true);

        internal override SimPosition InitialPartyPosition(int slot) => SimPosition.Ellipse(Scene.Center, 10);

        protected override void SetOpeningEnmity()
        {
            Scene.EntityManager.BattleTalk(7636, 35808, 6000);
            MoveAll(slot => Scene.Party[slot].Pos, Now, Now + StartDelay + HelloWorldAt);
        }

        internal override SimTimeline BuildExercise()
        {
            var boss = Scene.OmegaP34;
            var timeline = new SimTimeline();
            timeline.At(0, Engage, "欧米茄可选中");
            timeline.At(HelloWorldAt, CreateSubPreset<P31你好世界>().BuildMechanic());

            // 「严重错误」已初始化屏幕分组，结算后去西侧排队，保留两次普攻和转向动作。
            var monitor = CreateSubPreset<P32屏幕探测>();
            timeline.At(MonitorAt - 11, () => MoveAll(monitor.InitialPartyPosition,
                (MonitorAt - 7, MonitorAt - 2), MonitorAt), "屏幕探测前西侧排队");
            timeline.At(MonitorAt - 7.15, AutoAttackP3, "欧米茄普攻");
            timeline.At(MonitorAt - 4.1, AutoAttackP3, "欧米茄普攻");
            timeline.At(MonitorAt - 1.2, P34调整面向.Build(boss));
            timeline.At(MonitorAt, monitor.BuildMechanic());
            timeline.At(ShutdownAt, CreateSubPreset<P4蓝屏>().BuildMechanic());
            timeline.At(ShutdownAt + P4蓝屏.EndAt, Complete, "蓝屏结束");
            return timeline;

            void Engage()
            {
                boss.SetTargetable(true);
                Scene.StartP34Combat();
                HpTrack.Play(boss, TimelineOrigin);
            }
        }
    }
}
