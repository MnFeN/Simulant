using Simulant.Content.U6b.Mechanics;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P31你好世界 : U6bPreset
    {
        /// <summary>为一对搭档安排代码异味、预告线和回归方程。线激活后按实际距离判定断线。</summary>
        private void BuildRegression(SimTimeline timeline, int round, Group group)
        {
            var pair = Members(round, group);
            var isNear = group == Group.近线;
            var name = $"你好世界／第 {round + 1} 轮{group}";
            var smell = (isNear ? Statuses.代码异味_近 : Statuses.代码异味_远).Duration(23 + RoundInterval * round);
            var regression = isNear ? Statuses.回归方程_近 : Statuses.回归方程_远;
            SimTether line = null;

            // 四轮异味同时施加，每隔 21 秒激活下一轮。只有后施加的一端负责触发整条线的到期回调。
            timeline.At(4.95, () =>
            {
                Scene.Party[pair[0]].SetStatus(smell);
                Scene.Party[pair[1]].SetStatus(smell.OnExpire(_ =>
                    回归方程.Activate(this, line, regression, name, "大圈或分摊")));
            }, name + "代码异味");
            timeline.At(8 + RoundInterval * round, () =>
                line = Scene.Party[pair[0]].TetherTo(Scene.Party[pair[1]], isNear ? 200u : 201u), name + "预告");
        }
    }
}
