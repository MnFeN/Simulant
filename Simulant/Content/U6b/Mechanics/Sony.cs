using Simulant.Content.U6b.Presets;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System.Numerics;

namespace Simulant.Content.U6b.Mechanics
{
    /// <summary>协作程序 PT 和西格玛共用。索尼头标依次为圆、三角、方块、叉。</summary>
    internal static class Sony
    {
        /// <summary>连线一秒后开始同步两人的受伤加重。两端故障到期时一起撤线。</summary>
        internal static SimTether Link(U6bPreset preset, SimActor first, SimActor second, int index, bool far, float seconds)
        {
            var line = first.TetherTo(second, 222);
            var icon = (uint)(416 + index);
            preset.Icon(preset.Scene.Party.IndexOf(first), icon);
            preset.Icon(preset.Scene.Party.IndexOf(second), icon);
            var glitch = (far ? Statuses.故障_远 : Statuses.故障_中).Duration(seconds);
            first.SetStatus(glitch);
            second.SetStatus(glitch.OnExpire(_ => End()));
            preset.Poll(0.1, Update, "索尼线受伤加重", firstDelay: 1);
            return line;

            bool Update()
            {
                if (!line.IsActive)
                    return false;

                var distance = Vector2.Distance(first.JudgementPosition, second.JudgementPosition);
                var vulnerable = !InRange(distance, far);
                if (vulnerable == first.HasStatus(Statuses.受伤加重_故障))
                    return true;
                if (vulnerable)
                {
                    first.SetStatus(Statuses.受伤加重_故障);
                    second.SetStatus(Statuses.受伤加重_故障);
                }
                else
                    Clear();
                return true;
            }

            void Clear()
            {
                first.RemoveStatus(Statuses.受伤加重_故障);
                second.RemoveStatus(Statuses.受伤加重_故障);
            }

            void End()
            {
                line.Cancel();
                Clear();
            }
        }

        /// <summary>结算时按最近一次轮询同步的受伤加重判定。两端同时带有状态时，同一对只报告一次。</summary>
        internal static void AddGlitchChecks(U6bPreset preset, SimTimeline timeline, double at, int[] pairs, bool far, string step)
        {
            timeline.Repeat(at, 0, 4, CheckPair, step + "故障易伤");

            void CheckPair(int pair)
            {
                var first = pairs[2 * pair];
                var second = pairs[2 * pair + 1];
                var party = preset.Scene.Party;
                if (!party[first].HasStatus(Statuses.受伤加重_故障) && !party[second].HasStatus(Statuses.受伤加重_故障))
                    return;

                var rule = far ? "远线未拉远。" : "中线未满足距离要求。";
                preset.Fail(MechanicError.Rule(step + "故障", new[] { first, second }, rule));
            }
        }

        private static bool InRange(float distance, bool far)
            => far ? distance > 35 : distance >= 20 && distance <= 26;
    }
}
