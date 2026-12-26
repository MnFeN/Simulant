using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Presets;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Simulation.SimPresetBase;

namespace Simulant.Content.U6b.Mechanics
{
    /// <summary>首发半径 8 米，随后每隔 1 秒从上一名目标向最近或最远的另一人传递，后两发半径 4 米。</summary>
    internal static class 远近世界
    {
        /// <summary>近处、远处世界均无施加者。三运两组用不同的持续时间区分先后。</summary>
        internal static void Mark(U6bPreset preset, int near, int far, float seconds)
        {
            preset.Scene.Party[near].SetStatus(Statuses.你好近处世界.Duration(seconds));
            preset.Scene.Party[far].SetStatus(Statuses.你好远处世界.Duration(seconds));
        }

        /// <summary>世界点名结算时在两名持有者脚下各炸一次，再各自引导两跳。</summary>
        internal static void Resolve(U6bPreset preset, int near, int far, int near1, int near2, int far1, int far2)
        {
            ResolveChain(preset, true, near, near1, near2);
            ResolveChain(preset, false, far, far1, far2);
        }

        private static void ResolveChain(U6bPreset preset, bool isNear, int holder, int first, int second)
        {
            var name = isNear ? "近处世界" : "远处世界";
            var initial = isNear ? Actions.你好近处世界 : Actions.你好远处世界;
            var bounce = isNear ? Actions.近处世界传递 : Actions.远处世界传递;
            var scene = preset.Scene;
            var expected = new[] { holder, first, second };
            Hit(0, holder);

            void Hit(int step, int from)
            {
                // 只排除本跳起点。上一跳的来源仍可被引回，已有的易伤不会阻止选中。
                var snapshot = scene.Snapshot();
                var origin = snapshot.Get(from);
                // 每跳的演出木人沿用上一名受击者当时的位置和面向。
                var heading = origin.Actor.JudgementHeading;
                var target = step == 0 ? holder : Select(snapshot, from, origin.Position, isNear);
                var action = step == 0 ? initial : bounce;
                var label = $"{name}第 {step + 1} 次（来自 {Roles[from]}）";
                var check = new AreaCheck(label, action, target)
                {
                    Rule = CheckVulnerability,
                    Visual = ApplyHits,
                    Failed = result => preset.Report(result.DescribeBaitFailure(label, expected[step], target), result)
                }.RequireSlots(expected[step]);
                if (step < 2)
                    check.Resolved = _ => preset.Scheduler.ScheduleRelativeToNode(1, () => Hit(step + 1, target), name + "传递");
                scene.Run(snapshot, check);

                void ApplyHits(CheckResult result)
                {
                    var source = scene.NextDummy(origin.Position, heading);
                    source.Execute(action, scene.Party[target], heading, result: result);
                    foreach (var member in result.Participants)
                    {
                        var actor = member.Actor;
                        var layers = actor.StatusStacks(Statuses.潜能量高涨);
                        actor.RefreshStatus(Statuses.潜能量高涨, (ushort)(layers + 1), source);
                    }
                }
            }
        }

        private static int Select(PartySnapshot snapshot, int from, Vector2 origin, bool near)
        {
            var candidates = snapshot.Members.Where(member => member.Slot != from);
            return candidates.OrderBy(member => Vector2.DistanceSquared(origin, member.Position) * (near ? 1 : -1)).First().Slot;
        }

        private static string CheckVulnerability(IReadOnlyList<PartyMemberSnapshot> hits)
        {
            var affected = hits.Where(hit => hit.Actor.HasStatus(Statuses.魔法受伤加重))
                .Select(hit => Roles[hit.Slot]).ToArray();
            return affected.Length == 0 ? null : $"{string.Join("、", affected)} 受击时已有魔法受伤加重。";
        }
    }
}
