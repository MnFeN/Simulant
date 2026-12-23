using Simulant.Content.U7b.Mechanics;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;

namespace Simulant.Content.U7b.Presets
{
    /// <summary>为凯夫卡 P5 练习准备小队和首领，开战后启动本段时间轴并处理结算反馈。</summary>
    internal abstract class U7bPreset : SimPresetBase<Scene>
    {
        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);

        public override int TerritoryId => 1363;
        public override PhaseData Phase => Scene.P5;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override int Level => 100;
        public override string Description => string.Empty;

        internal static readonly Vector2 Center = new Vector2(100, 100);

        internal bool AllowBossOffCenter { get; set; }
        protected virtual int InitialMainTank => 0;
        protected virtual SimPosition InitialPartyPosition(int slot) => 魔击.Position(slot);

        protected sealed override void OnStart()
        {
            PrepareParty();
            Scene.PrepareKefka();
            PositionParty(InitialPartyPosition, Center);
            StartCombat(() => Scene.StartKefkaCombat(InitialMainTank), BeginExercise);
        }

        private void BeginExercise()
        {
            Scene.Kefka.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
            var timeline = BuildExercise();
            BeginTimeline();
            if (PlayerSlot == Role8.MT || PlayerSlot == Role8.ST)
                Poll(0.1, CheckBossPosition, "检查凯夫卡是否偏离场中");
            PlayFromOrigin(timeline);
        }

        private bool CheckBossPosition()
        {
            if (AllowBossOffCenter)
                return false;

            // 100.1f 与场心相减约为 0.099998，消除坐标相减在阈值上的舍入误差。
            if (Math.Round(Vector2.Distance(Scene.Kefka.Pos, Center), 5) < 0.1)
                return true;

            GameChat.SendEcho("<se.11> 拉怪错误：Boss 已偏离场中");
            return false;
        }

        protected abstract SimTimeline BuildExercise();

        /// <summary>按点名目标的位置结算。可选成员在范围内时也计入分工名单。</summary>
        internal AreaCheck Targeted(string name, ActionDef action, int target, int[] expected = null,
            int[] optional = null, Vector2? origin = null, float? heading = null,
            MechanicFailureSeverity severity = MechanicFailureSeverity.Fatal)
        {
            expected = expected ?? new[] { target };
            return new AreaCheck(name, action, centerSlot: target)
            {
                FailureSeverity = severity,
                Rule = players => AreaCheck.CheckPartyAssignment(players, Expected(players)),
                Failed = result => Report(result.DescribeFailure(name, Expected(result.Participants), target), result)
            }.FromDummy(Scene, Scene.Party[target], origin ?? Center, heading ?? Scene.Kefka.Heading);

            IEnumerable<int> Expected(IReadOnlyList<PartyMemberSnapshot> players)
                => optional == null ? expected : expected.Union(players.Select(player => player.Slot).Intersect(optional));
        }

        protected override void OnStop() => VfxManager.Remove(this);
    }
}
