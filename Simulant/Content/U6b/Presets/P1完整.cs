using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.EntityDefs;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;

namespace Simulant.Content.U6b.Presets
{
    [PhaseSelectionOrder(1.9)]
    internal sealed class P1完整 : U6bPreset
    {
        public override PhaseData Phase => Scene.P1;
        public override string Name => "P1 完整阶段";
        public override string Author => "Codaaaaaa, 阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 25);
        public override string Description =>
            "沿用各阶段预设选项。\n\n" + ManualStartHint;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option()
        };

        private const double 全能之主At = Opening + 53.35;
        private const double EnrageAt = 全能之主At + 58.67;
        private const double DefeatAt = EnrageAt + 4.70 - 3.00;

        private static readonly SimHpTrack HpTrack = new SimHpTrack(
            (0.00, Npcs.欧米茄_P1.MaxHp), (9.96, 7723097), (19.88, 6620710), (29.97, 5740513),
            (39.93, 5092597), (49.62, 4596903), (60.00, 4001780), (69.97, 3310462),
            (79.87, 2601202), (89.97, 2026832), (99.96, 1343860), (109.52, 727767),
            (119.93, 319264), (DefeatAt, 1));

        public override bool ManualStart => true;
        protected override int HelperCount => 32;

        internal override SimTimeline BuildExercise()
        {
            var timeline = BuildOpening();
            timeline.At(Opening, CreateSubPreset<P11循环程序>().BuildMechanic());
            timeline.At(0.00, () => HpTrack.Play(Scene.OmegaP1, Origin), "开始回放欧米茄血量");

            var 全能之主Preset = CreateSubPreset<P12全能之主>();
            timeline.At(Opening + P11循环程序.循环程序EndAt + 1.00,
                () => MoveAll(全能之主Preset.InitialPartyPosition, (全能之主At - 5.50, 全能之主At - 2.00), 全能之主At), "全能之主前集合");
            timeline.At(全能之主At, 全能之主Preset.BuildMechanic());
            timeline.At(全能之主At + 58.54, ResetModel, "欧米茄恢复原形");
            timeline.At(EnrageAt, () => Scene.OmegaP1.Cast(Actions.原子射线), "原子射线狂暴读条");
            timeline.At(DefeatAt, DefeatOmega, "P1 结束");
            return timeline;

            void ResetModel()
            {
                Scene.OmegaP1.ActorControl(ActorControlCategory.SetAnimationState, 0, 0);
                Scene.OmegaP1.SetModelState(0);
            }

            void DefeatOmega()
            {
                // 欧米茄保留 1 点生命值，打断原子射线后起飞转阶段。
                Scene.OmegaP1.StopCasting();
                Scene.PlayMapEffect(9, 8);
                Scene.OmegaP1.SetTargetable(false);
                Scene.OmegaP1.PlayTimeline(0x1E39);
                Complete();
            }
        }
    }
}
