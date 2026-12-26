using Simulant.Content.U6b.Mechanics;
using Simulant.Content.U6b.StatusDefs;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P51一运
    {
        /// <summary>四对线同时预告 18 秒。实线激活后，远线有 12 秒拉开，近线有 36 秒靠近。</summary>
        private void AssignLine(int index)
        {
            var near = index >= 4;
            var smell = near ? Statuses.代码异味_近P5 : Statuses.代码异味_远P5;
            var regression = near ? Statuses.回归方程_近P5 : Statuses.回归方程_远P5;
            var first = Scene.Party[_lineSlots[index]];
            var second = Scene.Party[_lineSlots[index + 1]];
            first.SetStatus(smell);
            second.SetStatus(smell.OnExpire(_ =>
                回归方程.Activate(this, first.GetTether(), regression, near ? "德尔塔／近线" : "德尔塔／远线", "探测式波动炮或远近世界")));
            first.TetherTo(second, near ? 200u : 201u);
            if (!near)
                first.SetStatus((index == 0 ? Statuses.你好近处世界 : Statuses.你好远处世界).Duration(44));
        }
    }
}
