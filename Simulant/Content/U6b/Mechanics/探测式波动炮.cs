using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Presets;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using System.Linq;
using System.Numerics;
using static Simulant.Simulation.SimPresetBase;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Mechanics
{
    /// <summary>P3 和 P5 的每块屏幕独立选人，分界线沿屏幕持有者的面向延伸。</summary>
    internal static class 探测式波动炮
    {
        internal static void Scan(U6bPreset preset, SimActor source, Vector2 origin, float heading, bool right,
            int[] expected = null)
        {
            var candidates = preset.Scene.Snapshot().Alive().Members.Where(member => member.Actor != source).ToArray();
            var inside = candidates.Where(member =>
                (member.Position - origin).Project(heading).Right * (right ? 1 : -1) > 0).Select(member => member.Slot).ToArray();

            // 不足两人时随机补足。超过两人时玩家屏幕只抽两人，本体屏幕可能打中该侧全体。
            // P3 已确认本体一侧三人时全场会判定九次，更多人的情况尚未确认。
            var selected = inside;
            if (inside.Length < 2)
            {
                var outside = preset.Random.Shuffled(candidates.Select(member => member.Slot).Except(inside).ToArray());
                selected = inside.Concat(outside.Take(2 - inside.Length)).ToArray();
            }
            else if (inside.Length > 2 && preset.Scene.Party.Contains(source))
                selected = preset.Random.Shuffled(inside).Take(2).ToArray();

            foreach (var target in selected)
                Fire(preset, target, expected);
        }

        /// <summary>每发独立判定 7 米范围，检查已有的易伤，再施加本次易伤和破灭之印。</summary>
        private static void Fire(U6bPreset preset, int target, int[] expected)
        {
            var scene = preset.Scene;
            var name = $"探测式波动炮（点名 {Roles[target]}）";
            int[] vulnerable = null;
            scene.Run(new AreaCheck(name, Actions.探测式波动炮, centerSlot: target)
            {
                Rule = hits =>
                {
                    vulnerable = hits.Where(hit => hit.Actor.HasStatus(Statuses.魔法受伤加重)).Select(hit => hit.Slot).ToArray();
                    if (vulnerable.Length != 0)
                        return "受击时已有魔法受伤加重。";
                    if (expected != null && !expected.Contains(target))
                        return $"应由 {string.Join("、", expected.Select(slot => Roles[slot]))} 引导。";
                    return null;
                },
                Visual = ApplyHits,
                Failed = result => preset.Report(MechanicError.Rule(name, vulnerable, result.Reason), result)
            });

            void ApplyHits(CheckResult result)
            {
                var hit = scene.NextDummy(result.Center).Execute(Actions.探测式波动炮, scene.Party[target], result: result);
                foreach (var actor in hit.HitActors)
                    U6bPreset.ApplyDoom(actor, hit.Caster, 7);
            }
        }
    }
}
