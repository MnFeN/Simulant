using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System.Linq;
using System.Numerics;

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
                Scene.Party[pair[1]].SetStatus(smell.OnExpire(Activate));
            }, name + "代码异味");
            timeline.At(8 + RoundInterval * round, () =>
                line = Scene.Party[pair[0]].TetherTo(Scene.Party[pair[1]], isNear ? 200u : 201u), name + "预告");

            void Activate(SimActor holder)
            {
                line.Apply(isNear ? 224u : 225u);
                line.Source.SetStatus(regression);
                holder.SetStatus(regression.OnExpire(_ => ResolvePatch(line, pair, name, true)));

                // 激活时立即初检。末轮近线此时已站在分摊点，须留出 1 秒让补丁易伤消失。
                Poll(0.10, CheckDistance, name + "距离判定");
            }

            bool CheckDistance()
            {
                if (!line.IsActive)
                    return false;

                // 近线不足 9 米断，远线达到 9 米断。提前移除两端状态会取消 10 秒超时。
                var distanceSquared = Vector2.DistanceSquared(line.Source.JudgementPosition, line.Target.JudgementPosition);
                if ((distanceSquared < 9 * 9) != isNear)
                    return true;

                line.Source.RemoveStatus(regression);
                line.Target.RemoveStatus(regression);
                ResolvePatch(line, pair, name, false);
                return false;
            }
        }

        /// <summary>断线和超时都会从两端释放补丁。按命中前的状态检查两组补丁间隔以及大圈、分摊易伤。</summary>
        private void ResolvePatch(SimTether line, int[] pair, string name, bool timedOut)
        {
            line.Cancel();
            // 两端各释放一次补丁。第二次命中后，两种状态都记为两层，来源是第二个施法者。
            Scene.NextDummy(line.Target.JudgementPosition).Execute(Actions.补丁);
            var hit = Scene.NextDummy(line.Source.JudgementPosition).Execute(Actions.补丁);
            var overlap = hit.HitActors.Any(actor => actor.HasStatus(Statuses.破灭之印_叁));
            var vulnerable = hit.HitActors.Any(actor => actor.HasStatus(Statuses.魔法受伤加重));
            foreach (var actor in hit.HitActors)
            {
                actor.RefreshStatus(Statuses.魔法受伤加重_补丁, 2, hit.Caster);
                actor.RefreshStatus(Statuses.破灭之印_叁, 2, hit.Caster);
            }

            if (timedOut)
                Fail(MechanicError.Rule(name, pair, "回归方程持续 10 秒仍未断线。近线须靠近到不足 9 米，远线须拉开到至少 9 米。"));
            if (overlap)
                Fail(MechanicError.Rule(name, pair, "上一组补丁的破灭之印仍在，近线和远线的断线时刻应间隔至少 1 秒。"));
            if (vulnerable)
                Fail(MechanicError.Rule(name, pair, "补丁命中时仍有大圈或分摊造成的魔法受伤加重，须等易伤消失再断线。"));
        }
    }
}
