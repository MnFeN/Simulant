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
    /// <summary>为凯夫卡 P5练习准备小队和首领，在实体就绪后启动本段时间轴并处理结算反馈。</summary>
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
        internal static readonly int[] AllSlots = Enumerable.Range(0, 8).ToArray();
        private readonly int _helperCount;

        protected virtual int InitialMainTank => 0;
        protected virtual Vector2 InitialPartyPosition(int slot) => 魔击.Position(slot);

        protected U7bPreset(int helperCount)
        {
            _helperCount = helperCount;
        }

        protected sealed override void OnStart()
        {
            PrepareParty();
            Scene.PrepareKefka();
            Scene.SpawnHelpers(_helperCount, new Vector3(Center, 0), Scene.BossNameId);
            Scheduler.ScheduleAfter(2, BeginExercise, "凯夫卡与演出实体就绪");
        }

        private void BeginExercise()
        {
            Scene.StartKefkaCombat(InitialMainTank);

            PlaceParty(slot => SimPosition.Ellipse(InitialPartyPosition(slot), 0.22f), Center);

            var timeline = BuildExercise();
            BeginTimeline();
            PlayFromOrigin(timeline);
        }

        protected abstract SimTimeline BuildExercise();

        /// <summary>在指定时刻提示练习完成，保留三秒演出后回收。</summary>
        protected SimTimeline Finish(SimTimeline timeline, double at)
        {
            timeline.At(at, () =>
            {
                if (Mistakes == 0)
                    MarkCorrect(Scene.Party[Self]);
                _host.LogSim($"［绝妖星］{_preset.Name}练习完成。");
            }, "完成练习");
            return timeline.At(at + 3, FinishTimeline, "回收绝妖星 P5 模拟实体与场地");
        }

        internal void Move(int slot, Vector2 position, double arrive, double hold, float tolerance = 0.24f, bool urgent = false)
            => base.Move(slot, SimPosition.Ellipse(position, tolerance), arrive, hold, urgent);

        internal void MoveParty(Vector2 position, double arrive, double hold, float tolerance = 0.24f, bool urgent = false)
            => MoveAll(SimPosition.Ellipse(position, tolerance), arrive, hold, urgent);

        /// <summary>按点名目标的位置结算。可选成员在范围内时也计入分工名单。</summary>
        internal AreaCheck Targeted(string name, ActionDef action, int target, int[] expected = null,
            int[] optional = null, SimActor caster = null)
        {
            expected = expected ?? new[] { target };
            return new AreaCheck(name, action, centerSlot: target)
            {
                Rule = players => AreaCheck.CheckPartyAssignment(players, Expected(players)),
                Failed = result => Report(result.DescribeFailure(name, Expected(result.Participants), target), result)
            }.From(caster ?? Scene.NextDummy(Center, Scene.Kefka.Heading), Scene.Party[target]);

            IEnumerable<int> Expected(IReadOnlyList<PartyMemberSnapshot> players)
                => optional == null ? expected : expected.Union(players.Select(player => player.Slot).Intersect(optional));
        }

        protected override void OnStop() => VfxManager.Remove(this);
    }
}
