using Simulant.Content.U6b.Mechanics;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    [PhaseSelectionOrder(1)]
    internal sealed class P1循环程序 : SimPresetBase<Scene>
    {
        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);

        public override int TerritoryId => 1122;
        public override string Name => "P1 循环程序";
        public override string Author => "Codaaaaaa";
        public override DateTime LastUpdated => new DateTime(2026, 12, 22);
        public override PhaseData Phase => Scene.P1;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override int Level => 90;
        public override string Description =>
            "读条时到 Boss 背后集合，点名后 #3 站到最前，接走随机两人身上的起始连线。同号两人按设置里的优先级分高低。\n\n" +
            "踩塔：从正北起顺时针，高优先级踩第一座，低优先级踩第二座。\n" +
            "接线：高优先级站从正北起顺时针第一个无塔的正点，低优先级站从正西起逆时针第一个，离场中 15～16 米。第 2 轮起从上一轮同优先级的持线人手中接线。\n" +
            "闲人：站较近的有塔正点，偏向没有塔的一侧，离场中 14～16 米。\n\n" +
            "每轮随机出现两座塔，相隔 90° 或 180°，八个塔位各出现一次。队友只接自己该接的线；玩家走进任何连线都会接走它，该接这根线的队友会回来接。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            // 各位分别对应 MT、ST、H1、H2、D1–D4 的优先级，数值越小越优先。
            Choice(nameof(Priority), "优先级", "23184567",
                ("23184567", "国服打法：H1 MT ST D1-4 H2"),
                ("12345678", "MT ST H1 H2 D1-4"),
                ("34125678", "H1 H2 MT ST D1-4")),
            Choice(nameof(SelfNumber), "自己的点名", 0,
                (0, "随机"), (1, "#1"), (2, "#2"), (3, "#3"), (4, "#4"))
        };

        internal string Priority { get; set; }
        internal int SelfNumber { get; set; }

        // 每轮两座塔和两个冲击波各用一个假人。
        protected override int HelperCount => 4;

        protected override void OnStart()
        {
            PrepareParty(_ => SimPosition.AnnularSector(Center, 12, 0, 1, 6.Deg()), Center);
            Scene.PrepareP1Omega();
            Scheduler.ScheduleAfter(3, StartMechanic, "实体就绪后开始循环程序");
        }

        private void StartMechanic()
        {
            BeginTimeline();
            Scene.StartOmegaCombat();
            var timeline = 循环程序.Build(this, Priority, SelfNumber);
            timeline.At(循环程序.End, Complete, "循环程序结束");
            QueueFromOrigin(timeline, "开始循环程序时间轴");
        }

        protected override string FormatFailure(MechanicError error) => TimedFailure("循环程序", error);
    }
}
