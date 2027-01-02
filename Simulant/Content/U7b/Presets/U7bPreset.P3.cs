using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.StatusDefs;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Runtime.PlayerActions;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    internal abstract partial class U7bPreset
    {
        internal enum ThunderOrder
        {
            MTMT, STST, MTST, STMT
        }

        protected static readonly int[] DuelAlphaSlots = { 1, 2, 4, 5 };

        protected static ComboBoxOption<ThunderOrder> ThunderOption(string property, int round, ThunderOrder order)
            => Choice(property, $"第 {round} 轮暴雷", order,
                "每发命中离艾克斯迪司最近的人。换人时，首发命中后让另一名坦克靠近。",
                (ThunderOrder.MTMT, "MT 无敌"), (ThunderOrder.STST, "ST 无敌"),
                (ThunderOrder.MTST, "MT → ST"), (ThunderOrder.STMT, "ST → MT"));

        protected static (int First, int Second) ThunderTanks(ThunderOrder order)
        {
            var first = order == ThunderOrder.MTMT || order == ThunderOrder.MTST ? 0 : 1;
            var second = order == ThunderOrder.MTMT || order == ThunderOrder.STMT ? 0 : 1;
            return (first, second);
        }

        protected void StartP3(P31一运 first, Action begin)
        {
            Scene.PrepareDuelBosses(new Vector2(92, 100), new Vector2(108, 100), 0);
            first.PrepareOpening();
            Scene.EntityManager.ShowLimitBreakGauge(Scene.Party[Self], 3, 30000);
            StartCombat(() => Scheduler.ScheduleAfter(StartDelay - 0.16,
                () => ShowDialogue(0x14, Scene.KefkaP3), "凯夫卡重构前对白"), begin);
        }

        protected void EndDuel(SimActor target)
        {
            Scene.ChaosP3.RemoveStatus(Statuses.求战α);
            Scene.ExdeathP3.RemoveStatus(Statuses.求战β);
            foreach (var actor in Scene.Party)
            {
                actor.RemoveStatus(Statuses.应战α);
                actor.RemoveStatus(Statuses.应战β);
            }
            Scene.SetCombatTarget(target);
        }

        protected SimTimeline PrepareStomp()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () => Scene.KefkaP3.Execute(Actions.本色出演的我_第二次收尾), "第二次本色出演的我收尾");
            timeline.At(0.79, () => Scene.KefkaP3.SetModelState(6), "凯夫卡准备跺脚");
            return timeline;
        }

        protected void ShowDuelBosses()
        {
            Scene.ExdeathP3.PlayTimeline(7747);
            Scene.ChaosP3.PlayTimeline(7747);
        }

        protected void EngageDuelBosses()
        {
            Scene.ChaosP3.SetTargetable(true);
            Scene.ExdeathP3.SetTargetable(true);
            Scene.ChaosP3.SetPartyEnmity(false, 90, 100, 30, 30, 50, 50, 50, 50);
            Scene.ExdeathP3.SetPartyEnmity(false, 100, 90, 30, 30, 50, 50, 50, 50);
            Scene.ChaosP3.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
            Scene.ExdeathP3.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
        }

        protected void EnlargeKefka(float heading)
        {
            Scene.KefkaP3.ActorControl(ActorControlCategory.GainEffect, Statuses.放大.Id, Statuses.放大.ExtraParam);
            Scene.KefkaP3.SetStatus(Statuses.放大);
            Scene.KefkaP3.SetModelState(5);
            Scene.KefkaP3.ActorSetPos(new Vector3(Center, 0), heading);
        }

        internal override void OnPlayerAbility(PlayerActionResult result)
        {
            // 只看主动攻击主目标在结算时的结果，不因范围技能波及另一名首领而报警。
            if (result.IsAutoAttack || result.PrimaryAttackResolution != PlayerAbilityResolution.Ineffective)
                return;

            var self = new[] { Self };
            var target = result.PrimaryAttackTarget.Id == Scene.ChaosP3.Id ? "艾克斯迪司" : "卡奥斯";
            Report(MechanicError.Rule("决战", self, $"本次攻击无效，请切换到{target}。")
                .WithAttribution(self, "自身攻击了应战状态屏蔽的目标"));
        }

        protected void AssignDuelGroups(ActionResult _)
        {
            // 按距卡奥斯从近到远分配 1T、1H、2D，其余人按同一距离顺序获得应战 β。
            var quota = new[] { 1, 1, 2 };
            var alpha = new List<int>(4);
            var beta = new List<int>(4);
            foreach (var member in Scene.Snapshot().Alive().Nearest(Scene.ChaosP3.Pos, 8))
            {
                var slot = member.Slot;
                var role = slot < 2 ? 0 : slot < 4 ? 1 : 2;
                if (quota[role] > 0)
                {
                    quota[role]--;
                    alpha.Add(slot);
                }
                else
                    beta.Add(slot);
            }

            Scene.ChaosP3.SetStatus(Statuses.求战α);
            Assign(alpha, Statuses.应战α, Scene.ChaosP3);
            Scene.ExdeathP3.SetStatus(Statuses.求战β);
            Assign(beta, Statuses.应战β, Scene.ExdeathP3);
            if (!alpha.OrderBy(i => i).SequenceEqual(DuelAlphaSlots))
                Report(MechanicError.Fixed("决战 · 应战α", DuelAlphaSlots, alpha, "卡奥斯选取离自己最近的 1T、1H、2D。"));

            void Assign(List<int> slots, StatusDef status, SimActor boss)
            {
                foreach (var slot in slots)
                {
                    Scene.Party[slot].SetStatus(status);
                    Scene.SetCombatTarget(slot, boss);
                }
            }
        }

        protected void InvulnerableThunder(SimTimeline timeline, int tank, double castAt)
        {
            // 假 T 按预定落点站定。本机 T 可能站偏或在两发之间移动，其他人跟着实际位置避让。
            if (tank != Self)
                timeline.At(castAt + 4.05, () => Scene.Party[tank].UseInvulnerability(), "开无敌连吃两发暴雷");
            else
                timeline.At(castAt + 2.75, AvoidTank, "避开无敌暴雷");

            void AvoidTank()
            {
                var source = Scene.Party[tank];
                var until = TimelineOrigin + castAt + 8.2;
                foreach (var slot in AllSlots)
                {
                    if (slot == tank)
                        continue;
                    var actor = Scene.Party[slot];
                    // 安全时继续原有的归队路线，进入避让范围后再改为跟随 T 的位置。
                    Poll(0.1, Check, "检查暴雷距离");

                    bool Check()
                    {
                        if (Scheduler.ElapsedSeconds >= until)
                            return false;
                        if (Vector2.Distance(actor.Pos, source.JudgementPosition) > 5.5f)
                            return true;
                        actor.FollowForMechanic(() => DodgeThunder(actor.Pos, source.JudgementPosition, 5.5f), until);
                        return false;
                    }
                }
            }
        }

        protected void SwapThunder(int first, int second, double castAt)
        {
            var center = Scene.ExdeathP3.Pos;
            var arrival = (castAt + 6.8, castAt + 7.5);
            var direction = center.HeadingTo(Scene.Party[second].Pos);
            var bait = center + Polar(2, direction);
            Move(second, bait, arrival, castAt + 8.2, straight: true);
            Move(first, center - Polar(5.8, direction), castAt + 7.5, castAt + 8.2, urgent: true);
            for (var slot = 2; slot < 8; slot++)
                Move(slot, DodgeThunder(Scene.Party[slot].Pos, bait, 5), arrival, castAt + 8.2, straight: true);
        }

        protected static SimPosition DodgeThunder(Vector2 point, Vector2 source, float radius)
        {
            if (Vector2.Distance(point, source) > radius)
                return point;
            return SimPosition.Ellipse(source + Polar(radius + 1, source.HeadingTo(point)), 0.5f);
        }
    }
}
