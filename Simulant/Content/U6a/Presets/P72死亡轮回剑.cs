using Simulant.Content.U6a.EntityDefs;
using Simulant.Content.U6a.ActionDefs;
using Simulant.Content.U6a.Mechanics;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6a.Presets
{
    [PhaseSelectionOrder(7.2)]
    internal sealed class P72死亡轮回剑 : U6aPreset
    {
        public override PhaseData Phase => Scene.P7;
        public override string Name => "P7-2 死亡轮回剑（三塔）";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 21);
        public override string Description => "1/1/6 时，背后单踩塔的坦克需要开无敌覆盖全部连击。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(TowerMode), "本轮踩塔方式", BackTower.Shared,
                "1/1/6 时人群踩左塔。",
                (BackTower.Shared, "3/3/2"),
                (BackTower.MT, "1/1/6（MT 背后无敌）"),
                (BackTower.ST, "1/1/6（ST 背后无敌）")),
            BaitPairOption(nameof(FirstBait), Role8.D3)
        };

        public Role8 FirstBait { get; set; }
        public BackTower TowerMode { get; set; }

        protected override int HelperCount => 6;

        // 托尔丹在读条前 0.1 秒举剑。
        internal const double RaiseLead = 0.1;

        protected override void OnStart() => StartP7();

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            timeline.At(3 - RaiseLead, BuildMechanic(1, 21.49 - 3));
            timeline.At(27.3, Complete, "死亡轮回剑结束");
            return timeline;
        }

        internal SimTimeline BuildMechanic(int group, double firstHit)
        {
            var occurrence = group / 3 + 1;
            // 本轮读条开始时按实际朝向填入左前、右前、后方三剑，两刀共用这些起点。
            var swordOrigins = new (Vector2 Point, float Heading)[3];
            var timeline = new SimTimeline();
            timeline.At(0, () => Scene.龙威骑神托尔丹.SetModelState(Npcs.托尔丹举剑), $"第 {occurrence} 轮死亡轮回剑举剑");
            timeline.At(RaiseLead, () => Play(BuildTowers(occurrence, swordOrigins)), $"第 {occurrence} 轮死亡轮回剑");
            timeline.At(RaiseLead + firstHit - TrinityLead, BuildTrinity(group, FirstBait, swordOrigins));
            return timeline;
        }

        private SimTimeline BuildTowers(int occurrence, (Vector2 Point, float Heading)[] swordOrigins)
        {
            var heading = Scene.龙威骑神托尔丹.Heading;
            var timeline = new SimTimeline();
            var ice = Random.Next(2) == 0;
            var directions = P7SwordDirections(UnitVector(heading));
            var centers = directions.Select(SwordCenter).ToArray();
            for (var i = 0; i < centers.Length; i++)
                swordOrigins[i] = (centers[i], 0f);

            var soloTank = TowerMode == BackTower.Shared ? (int?)null : TowerMode == BackTower.MT ? 0 : 1;
            var assignments = soloTank.HasValue ? new[]
            {
                new[] { 2, 3, 4, 5, 6, 7 }, new[] { 1 - soloTank.Value }, new[] { soloTank.Value }
            } : new[]
            {
                new[] { 2, 4, 6 }, new[] { 3, 5, 7 }, new[] { 0, 1 }
            };
            var casts = new[] { Actions.死亡轮回剑_左塔, Actions.死亡轮回剑_右塔, Actions.死亡轮回剑_后塔 };
            var name = $"第 {occurrence} 轮死亡轮回剑";
            var count = 4 + occurrence;
            double HitAt(int pulse) => 6.67 + 2.18 + (pulse - 1) * 1.073;
            timeline.At(0, () =>
            {
                // 连续挥剑期间不随换坦转向，三塔末击后仍受本体最后一击的动画锁限制。
                Scene.龙威骑神托尔丹.SuspendBehavior(HitAt(count - 1));
                Scene.龙威骑神托尔丹.Cast(Actions.死亡轮回剑_读条, heading: heading);
                for (var i = 0; i < centers.Length; i++)
                    Scene.NextDummy(centers[i]).BeginCast(casts[i]);
            }, name + "本体与三塔读条");
            timeline.At(0.94, () =>
            {
                for (var i = 0; i < centers.Length; i++)
                {
                    var safe = TowerPosition(directions[i], ice);
                    foreach (var slot in assignments[i])
                        Move(slot, safe, (3.0, 6.2), 6.75 + count * 1.07);
                }
            }, name + "分组进入安全半侧塔");
            if (soloTank.HasValue && soloTank.Value != Self)
                timeline.At(6.2, () => Scene.Party[soloTank.Value].UseInvulnerability(), name + "单踩后塔的假坦开无敌");
            timeline.At(6.67, () => ResolveTowers(name, centers, assignments, casts), name + "三塔首次结算");
            timeline.At(0, 阿斯卡隆冰焰.Build(this, 6.79, ice, heading, name));
            timeline.At(HitAt(count - 1) - 0.85, () => Scene.龙威骑神托尔丹.SetModelState(Npcs.龙威骑神托尔丹.ModelState),
                name + "末击前恢复姿态");
            var followups = new[] { Actions.死亡轮回剑_左右塔连击, Actions.死亡轮回剑_左右塔连击, Actions.死亡轮回剑_后塔连击 };
            for (var i = 1; i < count; i++)
            {
                var pulse = i;
                var swing = pulse == count - 1 ? Actions.死亡轮回剑_最后一击 : Actions.死亡轮回剑_挥剑;
                timeline.At(HitAt(pulse) - 0.80, () => Scene.龙威骑神托尔丹.Execute(swing, heading: heading), name + "连续挥剑");
                timeline.At(HitAt(pulse), () => ResolveTowers($"{name}／第 {pulse + 1} 击", centers, assignments,
                    followups), name + "连续分摊");
            }
            return timeline;
        }

        private void ResolveTowers(string name, Vector2[] centers, int[][] assignments, ActionDef[] actions)
        {
            for (var i = 0; i < centers.Length; i++)
                Scene.Run(CreateTower(centers[i], i));

            AreaCheck CreateTower(Vector2 point, int index)
            {
                var expected = assignments[index];
                var label = name + (index == 0 ? "／左塔" : index == 1 ? "／右塔" : "／后塔");
                var tower = new AreaCheck(label, actions[index], point)
                {
                    Visual = PlayTower
                }.RequireSlots(expected);
                if (index != 2 || expected.Length != 1)
                    return tower.ReportTo(this);

                var tank = expected[0];
                tower.Rule = members => members.Any(member => member.Slot == tank && !member.Actor.JudgementInvulnerable)
                    ? $"{Roles[tank]} 单踩后塔时，无敌未覆盖本次判定。" : null;
                tower.Failed = ReportSoloTower;
                return tower;

                void ReportSoloTower(CheckResult result)
                {
                    var error = result.DescribeFailure(label, expected);
                    if (error.Missing.Count == 0 && error.Extra.Count == 0)
                        error.WithAttribution(expected, "自身无敌未覆盖本次后塔判定");
                    Report(error, result);
                }

                void PlayTower(CheckResult result)
                {
                    Scene.NextDummy(point).Execute(actions[index], result: result);
                    if (result.Participants.Count == 0)
                        Scheduler.ScheduleRelativeToNode(1.1, () => Scene.NextDummy(point).Execute(Actions.死亡轮回剑_漏塔),
                            label + "漏塔爆炸", finishOnMechanicFailure: true);
                }
            }
        }
    }

    internal enum BackTower
    {
        Shared,
        MT,
        ST
    }
}
