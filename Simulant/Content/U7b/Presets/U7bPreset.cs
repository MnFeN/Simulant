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
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 27);
        public override PhaseData Phase => Scene.P5;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override int Level => 100;
        public override string Description =>
            "7.x 客户端需要在本次游戏运行中实际进入过绝妖星，才能解密本体模型和部分读条名称。";

        internal static readonly Vector2 Center = new Vector2(100, 100);

        protected virtual int InitialMainTank => 0;
        protected virtual Vector2 InitialPartyPosition(int slot) => 魔击.Position(slot);

        protected sealed override void OnStart()
        {
            PrepareParty();
            Scene.PrepareKefka();
            PositionParty(slot => SimPosition.Ellipse(InitialPartyPosition(slot), 0.22f), Center);
            StartCombat(() =>
            {
                Scene.StartKefkaCombat(InitialMainTank);
                Scheduler.ScheduleAfter(2, BeginExercise, "凯夫卡开始机制");
            });
        }

        private void BeginExercise()
        {
            Scene.Kefka.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
            var timeline = BuildExercise();
            BeginTimeline();
            PlayFromOrigin(timeline);
        }

        protected abstract SimTimeline BuildExercise();

        internal void Move(int slot, Vector2 position, double arrive, double hold, float tolerance = 0.24f, bool urgent = false)
            => base.Move(slot, SimPosition.Ellipse(position, tolerance), arrive, hold, urgent);

        internal void MoveParty(Vector2 position, double arrive, double hold, float tolerance = 0.24f, bool urgent = false)
            => MoveAll(SimPosition.Ellipse(position, tolerance), arrive, hold, urgent);

        /// <summary>按点名目标的位置结算。可选成员在范围内时也计入分工名单。</summary>
        internal AreaCheck Targeted(string name, ActionDef action, int target, int[] expected = null,
            int[] optional = null, Vector2? origin = null, float? heading = null)
        {
            expected = expected ?? new[] { target };
            return new AreaCheck(name, action, centerSlot: target)
            {
                Rule = players => AreaCheck.CheckPartyAssignment(players, Expected(players)),
                Failed = result => Report(result.DescribeFailure(name, Expected(result.Participants), target), result)
            }.FromDummy(Scene, Scene.Party[target], origin ?? Center, heading ?? Scene.Kefka.Heading);

            IEnumerable<int> Expected(IReadOnlyList<PartyMemberSnapshot> players)
                => optional == null ? expected : expected.Union(players.Select(player => player.Slot).Intersect(optional));
        }

        protected override void OnStop() => VfxManager.Remove(this);
    }
}
