using Simulant.Content.U7b.EntityDefs;
using Simulant.Content.U7b.Mechanics;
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
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    internal abstract partial class U7bPreset
    {
        private static readonly int[] Healers = { 2, 3 };
        private static readonly int[] DamageDealers = { 4, 5, 6, 7 };
        internal static readonly int[] Tanks = { 0, 1 };

        protected virtual SimPosition P5InitialPosition(int slot) => MagicPosition(slot);

        /// <summary>准备 P5 凯夫卡与小队站位，开战后按本次一仇启动练习。</summary>
        protected void StartP5(Func<SimTimeline> buildExercise, int mainTank = 0)
        {
            Scene.KefkaP5 = Scene.SpawnEnemy(Npcs.凯夫卡, Center, πf);
            PositionParty(P5InitialPosition, Center);
            StartCombat(() => Scene.StartP5Combat(mainTank), () => BeginP5(buildExercise));
        }

        private void BeginP5(Func<SimTimeline> buildExercise)
        {
            Scene.KefkaP5.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
            var timeline = buildExercise();
            BeginTimeline();
            if (PlayerSlot == Role8.MT || PlayerSlot == Role8.ST)
                Poll(0.1, CheckKefkaPosition, "检查凯夫卡是否偏离场中");
            PlayFromOrigin(timeline);
        }

        private bool CheckKefkaPosition()
        {
            if (Scene.AllowBossOffCenter)
                return false;

            // 100.1f 与场心相减约为 0.099998，消除坐标相减在阈值上的舍入误差。
            if (Math.Round(Vector2.Distance(Scene.KefkaP5.Pos, Center), 5) < 0.1)
                return true;

            GameChat.SendEcho("<se.11> 拉怪错误：Boss 已偏离场中");
            return false;
        }

        internal static SimPosition MagicPosition(int slot)
        {
            var offset = slot < 2 ? PolarDir3(7, 0) : PolarDir3(6, slot < 4 ? 1 : 2);
            return SimPosition.Ellipse(Center + offset, 1.5f);
        }

        /// <summary>按本轮解法集合，并按给定的判定时刻安排连续魔击。</summary>
        internal SimTimeline BuildMagic(Func<int, SimPosition> position, params double[] hits)
        {
            var timeline = new SimTimeline();
            var holdUntil = hits[hits.Length - 1] + 0.10;
            // 三星后留出 5 秒分批集合，在连续究极第一击前到位。
            var arrival = (1.8, Math.Min(6.8, hits[0] - 0.4));
            timeline.At(0, () => MoveAll(position, arrival, holdUntil), "按职能集合准备魔击");
            for (var i = 0; i < hits.Length; i++)
                timeline.At(0, 魔击.Build(this, hits[i], i + 1, Target(Healers), Target(DamageDealers)));
            return timeline;

            int Target(int[] group) => group.Contains(Self) ? Self : group[Random.Next(group.Length)];
        }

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
            }.FromDummy(Scene, Scene.Party[target], origin ?? Center, heading ?? Scene.KefkaP5.Heading);

            IEnumerable<int> Expected(IReadOnlyList<PartyMemberSnapshot> players)
                => optional == null ? expected : expected.Union(players.Select(player => player.Slot).Intersect(optional));
        }
    }
}
