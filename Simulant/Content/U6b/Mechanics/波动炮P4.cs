using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Timeline;
using System.Collections.Generic;
using System.Linq;
using static Simulant.Content.U6b.Scene;
using static Simulant.Simulation.SimPresetBase;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Mechanics
{
    /// <summary>每轮八束分散、两束分摊。只有分散附带延迟追击。</summary>
    internal static class 波动炮P4
    {
        /// <summary>以两次 5779 点名为零点。随机点两名不同的队员分摊，预设根据点名安排走位。</summary>
        internal static SimTimeline Build(SimPresetBase<Scene> preset, int round, out int[] targets)
        {
            var scene = preset.Scene;
            var name = $"第 {round} 轮波动炮";
            var timeline = new SimTimeline();
            targets = preset.Random.Shuffled(AllSlots).Take(2).ToArray();
            foreach (var slot in AllSlots)
                AddBeam(slot, isSpread: true);
            foreach (var slot in targets)
                AddBeam(slot, isSpread: false);
            return timeline;

            void AddBeam(int target, bool isSpread)
            {
                if (isSpread)
                    timeline.At(2.55, () => StartFollowUp(target), name + "锁定追击方向");
                else
                    timeline.At(0, () => scene.NextDummy(Center, πf).Execute(Actions.波动炮_点名, scene.Party[target]), name + "点名");

                var label = name + (isSpread ? "分散" : "分摊");
                timeline.At(isSpread ? 3.08 : 8, () => Fire(preset, label, target, isSpread), label);
            }

            // 追击比分散提前约半秒锁定方向，最后 0.7 秒显示预兆。分散命中时会重新瞄准同一人。
            void StartFollowUp(int target)
            {
                var heading = (float)Center.HeadingTo(scene.Party[target].JudgementPosition);
                var label = $"{name}追击（{Roles[target]} 引导）";
                scene.NextDummy(Center, heading).Cast(Actions.波动炮_追击, heading: heading)
                    .OnHit(hit => scene.Run(new AreaCheck(label, hit).RequireSlots().ReportTo(preset)));
            }
        }

        /// <summary>从场中朝点名者当前位置打出宽 6 米的直线。命中后立即施加 2 秒魔法受伤加重。</summary>
        private static void Fire(SimPresetBase<Scene> preset, string name, int target, bool isSpread)
        {
            var action = isSpread ? Actions.波动炮_P4分散 : Actions.波动炮_P4分摊;
            var check = new AreaCheck(name, action, Center)
            {
                HeadingAtResolve = party => (float)Center.HeadingTo(party.Get(target).Position),
                Failed = ReportFailure
            };
            check.Rule = CheckHits;
            preset.Scene.Run(check.FromDummy(preset.Scene));

            void ReportFailure(CheckResult result)
            {
                // 分摊允许临场补位，只报告实际受击者，避免把换组本身当作失误。
                var error = isSpread
                    ? result.DescribeFailure(name, new[] { target }, target)
                    : MechanicError.Rule($"{name}（点名 {Roles[target]}）", result.Participants.Select(hit => hit.Slot), result.Reason);
                preset.Report(error, result);
            }

            string CheckHits(IReadOnlyList<PartyMemberSnapshot> hits)
            {
                // 易伤优先于人数判定。即使第二束只命中三人，重复受击也会造成团灭。
                var affected = hits.Where(hit => hit.Actor.HasStatus(Statuses.魔法受伤加重))
                    .Select(hit => Roles[hit.Slot]).ToArray();
                if (affected.Length > 0)
                    return $"{string.Join("、", affected)} 受击时已有魔法受伤加重。";

                // 分摊没有人数上限，3+5 时只警告三人侧。
                if (isSpread || hits.Count >= 4)
                    return null;

                // 本机和模拟坦克都可以单吃自己被点名的这一束，不要求站在预定的单吃位。
                if (target < 2 && hits.Count == 1 && hits[0].Slot == target)
                    return null;

                if (hits.Count == 3)
                    check.FailureSeverity = MechanicFailureSeverity.Warning;
                return $"分摊需要至少 4 人，实际 {hits.Count} 人。";
            }
        }
    }
}
