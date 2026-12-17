using Simulant.Content.U6a.ActionDefs;
using Simulant.Content.U6a.Mechanics;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6a.Presets
{
    [PhaseSelectionOrder(7.2)]
    internal sealed class P72死亡轮回剑 : U6aPreset
    {
        internal const AkhMornGroups DefaultTowerGroups = AkhMornGroups.FirstSharedThenSolo;

        public override string Name => "P7-2 死亡轮回剑（三塔）";
        public override string Description => "练习钢铁或月环中进入三塔，保持站位分摊连击，之后接两次三剑一体。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(TowerGroups), "三塔分摊", DefaultTowerGroups,
                "3/3/2 由双坦踩蓝塔。6/1/1 由双坦按轮次轮流单踩蓝塔。",
                (AkhMornGroups.FirstSharedThenSolo, "首轮 3/3/2，之后 6/1/1"),
                (AkhMornGroups.ThreeThreeTwo, "每轮 3/3/2"),
                (AkhMornGroups.SixOneOne, "每轮 6/1/1")),
            Choice(nameof(TowerOccurrence), "死亡轮回剑轮次", 1,
                (1, "第一轮（5 击）"),
                (2, "第二轮（6 击）"),
                (3, "第三轮（7 击）")),
            BaitOrderOption()
        };

        public AkhMornGroups TowerGroups { get; set; }
        public int TowerOccurrence { get; set; } = 1;

        public P72死亡轮回剑() : base(6)
        {
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            timeline.At(3, () => Play(Build(this, TowerOccurrence, TowerGroups)),
                $"第 {TowerOccurrence} 轮死亡轮回剑");
            var firstTrinity = 21.49 + (TowerOccurrence - 1) * 1.073;
            timeline.At(firstTrinity - 三剑一体.Lead, 三剑一体.Build(this, BaitOrder, 1 + (TowerOccurrence - 1) * 3));
            return Finish(timeline, firstTrinity + 5.81);
        }

        internal static SimTimeline Build(U6aPreset preset, int occurrence, AkhMornGroups groups)
        {
            var scene = preset.Scene;
            var front = scene.MainTankDirection;
            var heading = (float)front.Heading();
            var timeline = new SimTimeline();
            var ice = preset.Random.Next(2) == 0;
            var directions = P7SwordDirections(front);
            var centers = directions.Select(SwordCenter).ToArray();
            var shared = groups == AkhMornGroups.ThreeThreeTwo ||
                groups == AkhMornGroups.FirstSharedThenSolo && occurrence == 1;
            var blueTank = groups == AkhMornGroups.FirstSharedThenSolo
                ? (occurrence == 2 ? 1 : 0) : occurrence % 2;
            var assignments = shared ? new[]
            {
                new[] { 2, 4, 6 }, new[] { 3, 5, 7 }, new[] { 0, 1 }
            } : new[]
            {
                new[] { 2, 3, 4, 5, 6, 7 }, new[] { 1 - blueTank }, new[] { blueTank }
            };
            var casts = new[] { Actions.死亡轮回剑_左红塔, Actions.死亡轮回剑_右红塔, Actions.死亡轮回剑_蓝塔 };
            var name = $"第 {occurrence} 轮死亡轮回剑";
            var count = 4 + occurrence;
            timeline.At(0, () =>
            {
                scene.Thordan.BeginCast(Actions.死亡轮回剑_读条, heading);
                for (var i = 0; i < centers.Length; i++)
                    scene.CastAt(i, casts[i], centers[i], 0);
            }, name + "本体与三塔读条");
            timeline.At(0.94, () =>
            {
                for (var i = 0; i < centers.Length; i++)
                {
                    var safe = SimPosition.Ellipse(centers[i] + directions[i] * (ice ? -1.35f : 1.35f), 0.45f);
                    foreach (var slot in assignments[i])
                        preset.Move(slot, safe, 6.47, 6.75 + count * 1.07);
                }
            }, name + "分组进入安全半侧塔");
            timeline.At(5.99, () => scene.Thordan.Execute(Actions.死亡轮回剑_读条, heading: heading), name + "读条结算");
            if (!shared)
            {
                timeline.At(6.2, () =>
                {
                    if (blueTank != preset.Self)
                        scene.Party[blueTank].UseInvulnerability();
                }, "假队员蓝塔坦使用无敌");
            }
            timeline.At(6.67, () => ResolveTowers(preset, name, centers, assignments, casts), name + "三塔首次结算");
            timeline.At(0, 阿斯卡隆冰焰.Build(preset, 6.79, ice, heading, name));
            var followups = new[] { Actions.死亡轮回剑_红塔连击, Actions.死亡轮回剑_红塔连击, Actions.死亡轮回剑_蓝塔连击 };
            for (var i = 1; i < count; i++)
            {
                var pulse = i;
                var hit = 6.67 + 2.18 + (i - 1) * 1.073;
                var swing = pulse == count - 1 ? Actions.死亡轮回剑_最后一击 : Actions.死亡轮回剑_挥剑;
                timeline.At(hit - 0.80, () => scene.Thordan.Execute(swing), name + "连续挥剑");
                timeline.At(hit, () => ResolveTowers(preset, $"{name}／第 {pulse + 1} 击", centers, assignments,
                    followups, alternate: pulse % 2 == 0), name + "连续分摊");
            }
            return timeline;
        }

        private static void ResolveTowers(U6aPreset preset, string name, Vector2[] centers, int[][] assignments,
            ActionDef[] actions, bool alternate = false)
        {
            var scene = preset.Scene;
            scene.Run(centers.Select(CreateTower));

            AreaCheck CreateTower(Vector2 point, int index)
            {
                // 两组三塔按 0、1、2 和 5、4、3 轮换，后一组的蓝塔由钢铁或月环的施法者负责。
                var caster = scene.Helpers[alternate ? 5 - index : index];
                var expected = assignments[index];
                var label = name + (index == 0 ? "／左红塔" : index == 1 ? "／右红塔" : "／蓝塔");
                return new AreaCheck(label, actions[index], point)
                {
                    Visual = PlayTower
                }.RequireSlots(expected).ReportTo(preset);

                void PlayTower(CheckResult result)
                {
                    if (result.Participants.Count == 0)
                        caster.ExecuteFrom(Actions.死亡轮回剑_漏塔, point, 0, snapshot: result.Snapshot);
                    else
                        result.ApplyFrom(caster, actions[index], point, 0);
                }
            }
        }
    }

    internal enum AkhMornGroups
    {
        FirstSharedThenSolo,
        ThreeThreeTwo,
        SixOneOne
    }
}
