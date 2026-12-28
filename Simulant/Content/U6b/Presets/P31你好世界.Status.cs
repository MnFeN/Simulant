using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P31你好世界 : U6bPreset
    {
        /// <summary>全员需吃到一次分摊，首轮近线还需吃到大圈。首轮持毒者的代码异味在 3 秒后转为严重错误。</summary>
        private void ApplyHelloWorld(ActionResult hit)
        {
            var near = Members(0, Group.近线);
            var defamation = Members(0, Group.大圈);
            var stack = Members(0, Group.分摊);
            foreach (var member in hit.Hits)
            {
                member.Actor.SetStatus(Statuses.潜在错误_同步.OnExpire(Missed分摊));
                if (near.Contains(member.Slot))
                    member.Actor.SetStatus(Statuses.潜在错误.OnExpire(Missed大圈));
                else if (defamation.Contains(member.Slot))
                    ApplySmells(member.Actor, Group.大圈, IsRed大圈);
                else if (stack.Contains(member.Slot))
                    ApplySmells(member.Actor, Group.分摊, !IsRed大圈);
            }

            // 形状和颜色分别计时。大圈或分摊在命中时交接，红蓝毒还可以通过接触传播。
            void ApplySmells(SimActor actor, Group group, bool red)
            {
                var smell = group == Group.分摊 ? Statuses.代码异味_同步 : Statuses.代码异味_上溢;
                var color = red ? Statuses.代码异味_下溢 : Statuses.代码异味_性能;
                actor.SetStatus(smell.OnExpire(holder => holder.SetStatus(BurstStatus(0, group))));
                actor.SetStatus(color.OnExpire(holder => holder.SetStatus(ColorStatus(red))));
            }
        }

        /// <summary>前三轮都没有吃到分摊时，潜在错误：同步在持有者身上到期。</summary>
        private void Missed分摊(SimActor holder)
        {
            Scene.NextDummy(holder.JudgementPosition).Execute(Actions.潜在错误_同步, holder);
            Fail(MechanicError.Rule("潜在错误：同步", new[] { Scene.Party.IndexOf(holder) },
                "前三轮没有受到过分摊，未能解除潜在错误：同步。"));
        }

        /// <summary>首轮近线没有吃到大圈时，结算其身上未解除的潜在错误。</summary>
        private void Missed大圈(SimActor holder)
        {
            Scene.NextDummy(holder.JudgementPosition).Execute(Actions.潜在错误_单体, holder);
            Fail(MechanicError.Rule("第 1 轮潜在错误", new[] { Scene.Party.IndexOf(holder) },
                "近线队员没有接到大圈，未能解除潜在错误。"));
        }

        /// <summary>绑定本次大圈或分摊的轮次。接到状态的队员从命中时重新计时 21 秒。</summary>
        private StatusDef BurstStatus(int round, Group group)
        {
            var status = group == Group.分摊 ? Statuses.严重错误_同步 : Statuses.严重错误_上溢;
            return status.OnExpire(holder => ResolveBurst(holder, round, group));
        }

        /// <summary>大圈或分摊到期时给持有者疫苗，按爆炸范围内的实际队员检查分工并交接状态。</summary>
        private void ResolveBurst(SimActor holder, int round, Group group)
        {
            var slot = Scene.Party.IndexOf(holder);
            var name = $"第 {round + 1} 轮 {Roles[slot]} 的{group}";
            var stack = group == Group.分摊;
            var action = stack ? Actions.严重错误_同步 : Actions.严重错误_上溢;
            var immunity = stack ? Statuses.修复错误_同步 : Statuses.修复错误_上溢;
            var latent = stack ? Statuses.潜在错误_同步 : Statuses.潜在错误;
            holder.SetStatus(immunity);

            // 前三轮近线接大圈、远线接分摊。末轮大圈单吃，两组线各出一人参与每处分摊。
            Group[] groups;
            if (round == RoundCount - 1)
                groups = stack ? new[] { Group.近线, Group.远线 } : Array.Empty<Group>();
            else
                groups = new[] { stack ? Group.远线 : Group.近线 };

            var check = new AreaCheck(name, action, centerSlot: slot)
            {
                RequiredPlayers = 1 + groups.Length,
                Rule = CheckParticipants,
                Visual = ApplyHits,
                Failed = result => Report(MechanicError.Rule(name, result.Participants.Select(member => member.Slot), result.Reason), result)
            };
            Scene.Run(check);

            // 同组两人可以互换左右，只检查各组参与人数和本次命中前已有的易伤。
            string CheckParticipants(IReadOnlyList<PartyMemberSnapshot> hits)
            {
                foreach (var member in hits)
                {
                    if (member.Actor.HasStatus(Statuses.魔法受伤加重_补丁))
                        return $"{Roles[member.Slot]} 受到补丁后 1 秒内又受到{group}。";
                    if (member.Actor.HasStatus(Statuses.魔法受伤加重))
                        return $"{Roles[member.Slot]} 同时受到多次大圈或分摊。";
                }
                foreach (var required in groups)
                {
                    var pair = Members(round, required);
                    if (hits.Count(hit => pair.Contains(hit.Slot)) != 1)
                        return $"本次应由{required}组的 {Roles[pair[0]]}、{Roles[pair[1]]} 中一人参与。";
                }
                return null;
            }

            // 所有命中者解除对应的潜在错误。其他队员有疫苗就消耗一份，否则接到下一轮状态。
            void ApplyHits(CheckResult result)
            {
                var hit = PlayExplosion(holder, action, result);
                foreach (var actor in hit.HitActors)
                {
                    actor.RemoveStatus(latent);
                    if (actor == holder)
                        continue;
                    if (actor.HasStatus(immunity))
                        actor.RemoveStatus(immunity);
                    else
                        actor.SetStatus(BurstStatus(round + 1, group));
                }
            }
        }

        /// <summary>踩塔后延迟 0.63 秒施加对应颜色的潜在错误，留出 10 秒接受同色毒爆炸。</summary>
        private ActionDef TowerAction(bool red)
        {
            var action = red ? Actions.潜在错误_下溢塔 : Actions.潜在错误_性能塔;
            var latent = red ? Statuses.潜在错误_下溢 : Statuses.潜在错误_性能;
            action.HitStatus = latent.OnExpire(holder => MissedColor(holder, red));
            return action;
        }

        /// <summary>塔的潜在错误到期仍未解除时，在持有者的判定位置释放对应颜色的失败技能。</summary>
        private void MissedColor(SimActor holder, bool red)
        {
            Scene.NextDummy(holder.JudgementPosition).Execute(red ? Actions.潜在错误_下溢 : Actions.潜在错误_性能);
            var color = red ? "红" : "蓝";
            Fail(MechanicError.Rule($"第 {ColorRound()} 轮{color}塔潜在错误", new[] { Scene.Party.IndexOf(holder) },
                $"踩塔后 10 秒内没有受到{color}毒爆炸，未能解除潜在错误。"));
        }

        /// <summary>每个持毒者独立计时，提示轮次按当前子轴已过的塔判定时刻计算。</summary>
        private int ColorRound() => Enumerable.Range(0, RoundCount).Count(round => Now >= TowerAt(round));

        /// <summary>红蓝毒经 1 米接触传给新持有者时，沿用同色到期效果并重新计时 27 秒。</summary>
        private StatusDef ColorStatus(bool red)
        {
            var status = red ? Statuses.严重错误_下溢 : Statuses.严重错误_性能;
            return status.OnTransfer(CheckColorTransfer).OnExpire(holder => ResolveColor(holder, red));
        }

        private readonly HashSet<SimActor> _doublePoisonExploded = new HashSet<SimActor>();

        /// <summary>同一轮接触的传毒已全部生效。先让每个双毒持有者独立引爆，再报告团灭。</summary>
        private void CheckColorTransfer(SimActor _, SimActor to)
        {
            if (!TryExplodeDoublePoison(to))
                return;

            var affected = new List<int> { Scene.Party.IndexOf(to) };
            foreach (var slot in AllSlots)
                if (Scene.Party[slot] != to && TryExplodeDoublePoison(Scene.Party[slot]))
                    affected.Add(slot);
            Fail(MechanicError.Rule("红蓝毒互撞", affected, "接触传染后同时持有红毒和蓝毒。"));
        }

        /// <summary>接触和毒爆波及都能集齐两色。团灭缓冲期内仍有后续判定，每人只引爆一次。</summary>
        private bool TryExplodeDoublePoison(SimActor actor)
        {
            if (!actor.HasStatus(Statuses.严重错误_下溢) || !actor.HasStatus(Statuses.严重错误_性能) ||
                !_doublePoisonExploded.Add(actor))
                return false;

            Scene.NextDummy(actor.JudgementPosition).Execute(Actions.严重错误_性能_双毒, actor);
            return true;
        }

        /// <summary>红蓝毒应由持有者单吃并获得同色疫苗。误炸队友时仍按命中名单解除塔毒并传毒。</summary>
        private void ResolveColor(SimActor holder, bool red)
        {
            var slot = Scene.Party.IndexOf(holder);
            var name = $"第 {ColorRound()} 轮 {Roles[slot]} 的{(red ? "红" : "蓝")}毒爆炸";
            var action = red ? Actions.严重错误_下溢 : Actions.严重错误_性能;
            var immunity = red ? Statuses.修复错误_下溢 : Statuses.修复错误_性能;
            var latent = red ? Statuses.潜在错误_下溢 : Statuses.潜在错误_性能;
            holder.SetStatus(immunity);
            var check = new AreaCheck(name, action, centerSlot: slot)
            {
                Visual = ApplyHits
            }.RequireSlots(slot).ReportTo(this, slot);
            Scene.Run(check);

            void ApplyHits(CheckResult result)
            {
                var hit = PlayExplosion(holder, action, result);
                // 爆炸也会传毒。已持有同色毒的人保留原倒计时，已有疫苗的人保留疫苗。
                var poison = ColorStatus(red);
                foreach (var actor in hit.HitActors)
                {
                    actor.RemoveStatus(latent);
                    if (actor.HasStatus(immunity) || actor.HasStatus(poison))
                        continue;

                    actor.SetStatus(poison);
                    // 波及其他人已由单吃判定报错，此处只补双毒爆炸。
                    TryExplodeDoublePoison(actor);
                }
            }
        }

        /// <summary>在判定中心播放爆炸，持有者排在受击名单首位。演出、日志和状态交接沿用同一顺序。</summary>
        private ActionResult PlayExplosion(SimActor holder, ActionDef action, CheckResult result)
        {
            // 同刻的四次爆炸各自在结算时取点，只对已命中的队员排序。
            var hits = result.HitActors.OrderByDescending(actor => actor == holder);
            return Scene.NextDummy(result.Center, result.Heading).Execute(action, holder, result.Heading, hits: hits);
        }

        /// <summary>严重错误消耗受击者的大圈疫苗，缺少疫苗的队员再次感染上溢并触发团灭。</summary>
        private void ResolveCriticalError(ActionResult hit)
        {
            var exposed = new List<int>();
            foreach (var member in hit.Hits)
            {
                if (member.Actor.HasStatus(Statuses.修复错误_上溢))
                    member.Actor.RemoveStatus(Statuses.修复错误_上溢);
                else
                {
                    member.Actor.SetStatus(Statuses.严重错误_上溢);
                    exposed.Add(member.Slot);
                }
            }
            if (exposed.Count > 0)
                Fail(MechanicError.Rule("严重错误", exposed, "缺少大圈疫苗，再次感染了严重错误：上溢。"));
        }
    }
}
