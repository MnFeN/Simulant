using Simulant.Content.U6a.Abilities;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U6a.Presets
{
    [PhaseSelectionOrder(7.2)]
    internal sealed class P72死亡轮回剑 : U6aPreset
    {
        public override string Name => "P7-2 死亡轮回剑（三塔）";
        public override string Description => "练习钢铁或月环中进入三塔，保持站位分摊连击，之后接两次三剑一体。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            TowerGroupsOption(),
            new ComboBoxOption<int>(nameof(TowerOccurrence), "死亡轮回剑轮次", 1,
                new Map<int>
                {
                    [1] = "第一轮（5 击）",
                    [2] = "第二轮（6 击）",
                    [3] = "第三轮（7 击）"
                }),
            BaitOrderOption()
        };

        internal static ComboBoxOption<AkhMornGroups> TowerGroupsOption()
            => new ComboBoxOption<AkhMornGroups>(nameof(TowerGroups), "三塔分摊",
                AkhMornGroups.FirstSharedThenSolo, new Map<AkhMornGroups>
                {
                    [AkhMornGroups.FirstSharedThenSolo] = "首轮 3/3/2，之后 6/1/1",
                    [AkhMornGroups.ThreeThreeTwo] = "每轮 3/3/2",
                    [AkhMornGroups.SixOneOne] = "每轮 6/1/1"
                }, "3/3/2 由双坦踩蓝塔。6/1/1 由双坦按轮次轮流单踩蓝塔。");

        [SimOption] public AkhMornGroups TowerGroups { get; set; }
        [SimOption] public int TowerOccurrence { get; set; } = 1;

        public P72死亡轮回剑() : base(6)
        {
        }

        protected override SimTimeline BuildExercise()
        {
            const double start = 3;
            var timeline = new SimTimeline();
            timeline.At(start, () => Play(BuildRound(this, start, TowerOccurrence, scene.MainTankDirection, TowerGroups)),
                $"第 {TowerOccurrence} 轮死亡轮回剑");
            var firstTrinity = 21.49 + (TowerOccurrence - 1) * 1.073;
            Trinity.Add(timeline, 1 + (TowerOccurrence - 1) * 3, firstTrinity);
            Finish(timeline, firstTrinity + 5.81);
            return timeline;
        }

        internal static SimTimeline BuildRound(U6aPreset preset, double offset, int occurrence, Vector2 front, AkhMornGroups groups)
        {
            var scene = preset.scene;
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
            var casts = new[] { ActionId.死亡轮回剑_左红塔, ActionId.死亡轮回剑_右红塔, ActionId.死亡轮回剑_蓝塔 };
            var name = $"第 {occurrence} 轮死亡轮回剑";
            var count = 4 + occurrence;
            timeline.At(0, () =>
            {
                scene.CastBoss(ActionId.死亡轮回剑_读条, 5.7f, front);
                for (var i = 0; i < centers.Length; i++)
                    scene.CastAt(i, casts[i], centers[i], 0, 6.4f);
            }, name + "本体与三塔读条");
            timeline.At(0.94, () =>
            {
                for (var i = 0; i < centers.Length; i++)
                {
                    var safe = centers[i] + directions[i] * (ice ? -1.35f : 1.35f);
                    foreach (var slot in assignments[i])
                        preset.Move(slot, safe, offset + 6.47, offset + 6.75 + count * 1.07, 0.45f);
                }
            }, name + "分组进入安全半侧塔");
            timeline.At(5.99, () => scene.BossEffect(ActionId.死亡轮回剑_读条, front), name + "读条结算");
            if (!shared)
            {
                timeline.At(6.2, () =>
                {
                    if (blueTank != preset.PlayerIndex)
                        scene.EntityManager.UseInvulnerability(scene.Party[blueTank]);
                }, "假队员蓝塔坦使用无敌");
            }
            timeline.At(6.67, () => ResolveTowers(preset, name, centers, assignments, casts), name + "三塔首次结算");
            阿斯卡隆冰焰.Add(timeline, preset, 0.933, 6.79, ice, front, name);
            for (var i = 1; i < count; i++)
            {
                var pulse = i;
                var hit = 6.67 + 2.18 + (i - 1) * 1.073;
                timeline.At(hit - 0.80, () => scene.BossEffect(pulse == count - 1 ? ActionId.死亡轮回剑_最后一击 : ActionId.死亡轮回剑_挥剑), name + "连续挥剑");
                timeline.At(hit, () => ResolveTowers(preset, $"{name}／第 {pulse + 1} 击", centers, assignments,
                    new[] { ActionId.死亡轮回剑_红塔连击, ActionId.死亡轮回剑_红塔连击, ActionId.死亡轮回剑_蓝塔连击 },
                    alternate: pulse % 2 == 0), name + "连续分摊");
            }
            return timeline;
        }

        private static void ResolveTowers(U6aPreset preset, string name, Vector2[] centers, int[][] assignments,
            ActionId[] actions, bool alternate = false)
        {
            var scene = preset.scene;
            // 另一组的蓝塔由刚刚演出钢铁或月环的实体负责。
            var helpers = alternate ? new[] { 5, 4, 3 } : new[] { 0, 1, 2 };
            scene.Resolve(centers.Select((point, index) =>
            {
                var expected = assignments[index];
                var label = name + (index == 0 ? "／左红塔" : index == 1 ? "／右红塔" : "／蓝塔");
                return new AreaMechanic(label, ActionArea.FromAction(actions[index]), point)
                {
                    RequiredPlayers = expected.Length,
                    Check = participants => AreaMechanic.CheckPartyAssignment(participants, expected),
                    Visual = result => scene.PointEffect(helpers[index], result.Participants.Count == 0 ? ActionId.死亡轮回剑_漏塔 : actions[index],
                        point, result.Participants.Count == 0 ? scene.Party : result.HitActors),
                    Failed = result => preset.Report(result.DescribeFailure(label, expected), result)
                };
            }));
        }
    }

    internal enum AkhMornGroups
    {
        FirstSharedThenSolo,
        ThreeThreeTwo,
        SixOneOne
    }
}
