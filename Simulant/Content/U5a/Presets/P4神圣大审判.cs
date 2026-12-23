using Simulant.Content.U5a.ActionDefs;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U5a.Presets
{
    [PhaseSelectionOrder(4)]
    internal sealed class P4神圣大审判 : SimPresetBase<Scene>
    {
        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);

        public override int TerritoryId => 887;
        public override string Name => "P4 神圣大审判";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 14);
        public override PhaseData Phase => Scene.P4;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override int Level => 80;
        public override string Description =>
            "记忆三组地火预兆，依次躲避爆炸，株连分摊仅为演出效果。\n\n" +
            "左、中、右指各包含 Boss 南侧三个地火之一的三组预兆。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Choice(nameof(FlareOrder), "地火刷新模式", JudgmentOrder.Random,
                (JudgmentOrder.Random, "随机"),
                (JudgmentOrder.LeftMiddleRight, "左 - 中 - 右"),
                (JudgmentOrder.LeftRightMiddle, "左 - 右 - 中"),
                (JudgmentOrder.MiddleLeftRight, "中 - 左 - 右"),
                (JudgmentOrder.MiddleRightLeft, "中 - 右 - 左"),
                (JudgmentOrder.RightLeftMiddle, "右 - 左 - 中"),
                (JudgmentOrder.RightMiddleLeft, "右 - 中 - 左")),
        };

        private static readonly string[] Orders =
        {
            "左中右",
            "左右中",
            "中左右",
            "中右左",
            "右左中",
            "右中左"
        };

        internal JudgmentOrder FlareOrder { get; set; }
        // 每组最多 9 个预兆，1.5 秒后自动结算。三组落点全部轮换一遍才开始播放爆炸。
        protected override int HelperCount => 25;

        protected override void OnStart()
        {
            var boss = Scene.PrepareAlexander();
            var timeline = new SimTimeline();
            timeline.At(0, () => boss.CastUntargeted(Actions.神圣大审判_读条), "神圣大审判读条");
            timeline.At(6.1, BuildFlares());

            var myself = Scene.PrepareSoloParty();
            // 神圣大审判读条 2.7 秒，结束 3.5 秒后持续朝向玩家，直到株连开始读条。
            timeline.At(6.2, () => boss.FollowTopEnmity = EnmityFollowMode.FacingOnly, "完美亚历山大开始跟随一仇转向");

            timeline.At(14.1, () =>
            {
                boss.FollowTopEnmity = EnmityFollowMode.Disabled;
                boss.Cast(Actions.株连, target: myself);
            }, "株连分摊读条并锁定面向");

            timeline.At(20, Complete, "神圣大审判结束");
            StartCombat(() =>
            {
                boss.SetPartyEnmity(100);
                Play(timeline, 3);
            });
        }

        // 北起五行、西起五列。第 4 行中间三点依次对应左、中、右三组。
        private static readonly string[] Layout =
        {
            "左右中右左",
            "中中右左右",
            "右左左左中",
            "中左中右右",
            "左中右中左"
        };

        /// <summary>预兆和爆炸共用同一组落点，选项只改变三组的顺序。</summary>
        private SimTimeline BuildFlares()
        {
            var timeline = new SimTimeline();
            var cells = string.Concat(Layout);
            var columns = Layout[0].Length;
            var groups = Enumerable.Range(0, cells.Length).ToLookup(i => cells[i],
                i => new Vector2(84 + 8 * (i % columns), 84 + 8 * (i / columns)));
            var order = Orders[(int)FlareOrder];
            for (var i = 0; i < order.Length; i++)
            {
                var group = groups[order[i]];
                var name = $"第 {i + 1} 组（{order[i]}）地火";
                var showAt = 2 * i;
                timeline.At(showAt, () =>
                {
                    foreach (var position in group)
                        Scene.NextDummy(position).CastUntargeted(Actions.神圣大审判_预兆);
                }, name + "预兆");
                timeline.At(showAt + 8, () => ResolveFlares(name, group), name + "爆炸");
            }
            return timeline;
        }

        /// <summary>整组共用判定快照，播放全部爆炸后只报告一次命中。</summary>
        private void ResolveFlares(string name, IEnumerable<Vector2> positions)
        {
            var action = Actions.神圣大审判_结算;
            var flares = positions.Select(position => new AreaCheck(name, action, position)
            {
                MaxPlayers = 0,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Visual = result => result.ApplyUntargeted(Scene.NextDummy(result.Center), action)
            });
            Scene.Run(new CheckGroup(flares)
            {
                Name = name,
                Failed = result => Report(result.DescribeFailure(name, Array.Empty<int>()).WithAttribution(new[] { Self }), result)
            });
        }

        protected override string FormatFailure(MechanicError error) => "[神圣大审判] " + error.Format(null, slot => "自身");
    }

    internal enum JudgmentOrder
    {
        [RandomEnum(LeftMiddleRight, LeftRightMiddle, MiddleLeftRight, MiddleRightLeft, RightLeftMiddle, RightMiddleLeft)]
        Random = -1,
        LeftMiddleRight,
        LeftRightMiddle,
        MiddleLeftRight,
        MiddleRightLeft,
        RightLeftMiddle,
        RightMiddleLeft,
    }
}
