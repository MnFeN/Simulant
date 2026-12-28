using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;
using static Simulant.Simulation.Runtime.SimEntityManager.LimitBreakActionId;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P63核爆
    {
        private SimScheduledAction _refill;

        /// <summary>从进战起监听三级极限技。完整阶段沿用前两名近战的补槽结果，核爆和魔数按实际命中名单处理。</summary>
        internal void OnLimitBreak(SimActor source, int level, uint actionId, IReadOnlyList<SimActor> hits)
        {
            if (level != 3)
                return;

            var role = LimitBreakRole(actionId);
            if (source.HasStatus(Statuses.潜能量的光芒))
            {
                var delay = role == JobRole.Tank ? 3.8 : role == JobRole.Healer ? 6 : 5.05;
                _refill = Scheduler.ScheduleRelativeToNode(delay, () => Refill(source), "极限技消耗潜能量的光芒");
            }

            switch (role)
            {
                // 治疗极限技只消除已出现的魔数。
                case JobRole.Healer:
                    _magicNumber.Cleanse(Scene.OmegaP6, hits);
                    break;
                case JobRole.MagicalRanged:
                    DamageMeteors(275000, 5);
                    break;
                case JobRole.PhysicalRanged:
                    DamageMeteors(247000, 3.2);
                    break;
            }

            // 取固定伤害近似极限技。法系一次足以击破彗星，流星需要法系和远敏各命中一次。
            void DamageMeteors(uint damage, double delay)
            {
                foreach (var hit in hits)
                {
                    var index = Array.IndexOf(_meteors, hit);
                    if (index >= 0)
                        Scheduler.ScheduleRelativeToNode(delay, () => DamageMeteor(index, damage), "极限技命中陨石");
                }
            }
        }

        private static void ConsumeLight(SimActor source)
        {
            source.RemoveStatus(Statuses.潜能量的光芒);
            source.SetStatus(Statuses.潜能量的光辉);
        }

        private void Refill(SimActor source)
        {
            ConsumeLight(source);
            Scene.EntityManager.GainLimitBreak(30000, 5);
        }

        /// <summary>本机 H1 较晚解除第一次魔数时，ST 等光芒回满量表后再开，仍按实际减伤判定。</summary>
        private void SecondTankLimitBreak()
        {
            if (_refill?.IsCompleted == false)
                Scheduler.Schedule(_refill.Seconds, () => UseLimitBreak(1), "回槽后 ST 极限技");
            else
                UseLimitBreak(1);
        }

        /// <summary>本机自行使用极限技。假队员也需要有足够量表，命中名单以实际结算为准。</summary>
        internal void UseLimitBreak(int slot, SimActor target = null, Vector3? point = null)
        {
            if (slot == Self)
                return;

            var actor = Scene.Party[slot];
            if (!Scene.EntityManager.UsePartyLimitBreak(actor, 3, target, point))
                return;

            // 假人按固定职能站定至 LB3 收招。后续走位可以提前下达，读条与动画锁结束后再出发。
            switch (slot)
            {
                case 0:
                case 1:
                    actor.SuspendBehavior(3.86);
                    break;
                case 2:
                case 3:
                    actor.SuspendBehavior(2 + 8.1);
                    break;
                case 7:
                    actor.SuspendBehavior(4.5 + 8.1);
                    break;
                default:
                    actor.SuspendBehavior(4.5 + 3.7);
                    break;
            }
        }

        /// <summary>按实际释放的三级极限技区分职能，避免用练习槽位代替本机职业。</summary>
        private static JobRole LimitBreakRole(uint actionId)
        {
            switch ((SimEntityManager.LimitBreakActionId)actionId)
            {
                case 终极堡垒:
                case 原初大地:
                case 暗黑之力:
                case 灵魂之青:
                    return JobRole.Tank;
                case 生命鼓动:
                case 天使之羽:
                case 星天开门:
                case 术道恒久:
                    return JobRole.Healer;
                case 射手天箭:
                case 卫星光束:
                case 红舞华莲:
                    return JobRole.PhysicalRanged;
                case 陨石流星:
                case 万亿核爆:
                case 赤红灾变:
                case 赋彩幻想:
                    return JobRole.MagicalRanged;
                default:
                    return JobRole.Melee;
            }
        }
    }
}
