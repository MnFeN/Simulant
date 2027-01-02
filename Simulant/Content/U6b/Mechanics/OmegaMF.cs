using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.EntityDefs;
using Simulant.Content.U6b.Presets;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Simulation.SimPresetBase;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Mechanics
{
    /// <summary>欧米茄 M、F 本体和分身的变形与技能。分身各自锁定目标、读条和结算。</summary>
    internal static class OmegaMF
    {
        internal static void DrawWeapon(SimActor actor)
        {
            actor.SetModelAttributes(49);
            actor.SetModelState(4);
        }

        internal static void Liquid(SimActor actor, bool isFromMale, bool p2 = true)
        {
            actor.SetModelState(isFromMale ? (byte)6 : (byte)5);
            actor.RemoveStatus(isFromMale ? (p2 ? Statuses.欧米茄M_P2 : Statuses.欧米茄M) : Statuses.欧米茄F);
            actor.SetStatus(Statuses.液化, 493, actor);
        }

        internal static void Restore(SimActor actor, bool male, bool p2 = true)
        {
            actor.SetModelState(male ? (byte)6 : (byte)5);
            actor.RemoveStatus(Statuses.液化);
            if (p2)
                actor.SetStatus(male ? Statuses.欧米茄M_P2 : Statuses.欧米茄F, male ? (ushort)490 : (ushort)491, actor);
            else
                ApplyP5FemaleForm(actor);
        }

        /// <summary>P5 本体换成 F 时同时切换后续对白名称。</summary>
        internal static void ApplyP5FemaleForm(SimActor actor)
        {
            actor.BNpcNameId = Npcs.欧米茄F分身.BNpcNameId;
            actor.SetStatus(Statuses.欧米茄F, 492, actor);
        }

        /// <summary>合成盾命中时装配盾牌，4.1 秒后切至持盾姿态。本体和协作程序 LB 分身共用。</summary>
        internal static void EquipShield(U6bPreset preset, SimActor caster)
        {
            caster.Cast(Actions.合成盾).OnHit(hit =>
            {
                caster.SetModelAttributes(17);
                preset.Scheduler.ScheduleRelativeToNode(4.1, RaiseShield, "欧米茄 M 持盾");
            });

            void RaiseShield()
            {
                // 合成盾切换姿态后重新同步部件，先恢复合成时的外观，再展开盾牌。
                caster.SetModelState(4);
                caster.SetModelAttributes(17);
                caster.SetModelAttributes(49);
            }
        }

        /// <summary>M 持盾释放月环，否则释放钢铁，两者均以施法者为中心。</summary>
        internal static void WeaponCastM(U6bPreset preset, SimActor caster, bool shield, string round)
        {
            var name = round + (shield ? "盾连击G（月环）" : "剑击（钢铁）");
            caster.Cast(shield ? Actions.盾连击G : Actions.剑击)
                .OnHit(hit => preset.CheckDamageDown(name, hit));
        }

        /// <summary>F 持剑时左右两道剑连击 B 各自结算，否则沿当前面向释放十字。</summary>
        internal static void WeaponCastF(U6bPreset preset, SimActor caster, bool sword, string round)
        {
            var heading = caster.JudgementHeading;
            var name = round + (sword ? "剑连击B" : "欧米茄冰封");
            if (!sword)
            {
                caster.Cast(Actions.欧米茄冰封, heading: heading).OnHit(Check);
                return;
            }

            caster.Cast(Actions.剑连击B, heading: heading);
            // 两道直线各长 80 米、宽 36 米，中心线在左右 22 米处，正中留下 8 米宽的通道。
            var rear = caster.JudgementPosition - Polar(40, heading);
            var right = Polar(22, heading - π / 2);
            preset.Scene.NextDummy(rear - right, heading).Cast(Actions.剑连击B_左, heading: heading).OnHit(Check);
            preset.Scene.NextDummy(rear + right, heading).Cast(Actions.剑连击B_右, heading: heading).OnHit(Check);

            void Check(ActionResult hit)
                => preset.CheckDamageDown(name, hit);
        }

        /// <summary>刀光剑舞断线时锁定实际持线人的方向，0.12 秒后判定 90 度扇形。</summary>
        internal static SimTether BladeDance(U6bPreset preset, SimActor caster, int target, int tank, bool female)
        {
            var scene = preset.Scene;
            var name = tank == 0 ? "北侧刀光剑舞" : "南侧刀光剑舞";
            var cast = female ? Actions.欧米茄刀光剑舞_读条F : Actions.欧米茄刀光剑舞_读条M;
            var visual = female ? Actions.欧米茄刀光剑舞_演出F : Actions.欧米茄刀光剑舞_演出M;
            var line = caster.TetherTo(scene.Party[target], 84).AllowPickup(TetherEnd.Target);
            preset.Scheduler.ScheduleRelativeToNode(0.1, () => caster.Cast(cast), name + "读条");
            preset.Scheduler.ScheduleRelativeToNode(8.18, LockDirection, name + "断线");
            return line;

            void LockDirection()
            {
                var party = scene.Snapshot();
                line.Refresh(party);
                line.Cancel();
                var heading = (float)caster.JudgementPosition.HeadingTo(party.PositionOf(line.Target));
                preset.Scheduler.ScheduleRelativeToNode(0.12, () => Resolve(heading), name);
            }

            void Resolve(float heading)
            {
                // 木人按命中时的站位判定伤害和两秒物理易伤，分身只播放演出。
                var hit = scene.NextDummy(caster.JudgementPosition, heading).Execute(Actions.欧米茄刀光剑舞, heading: heading);
                caster.Execute(visual, heading: heading);
                caster.ActorMove(caster.Pos3D, heading, 90);
                scene.Run(new AreaCheck(name, hit).RequireSlots(tank).ReportTo(preset, scene.Party.IndexOf(line.Target)));
            }
        }

        /// <summary>射手天箭提前 0.15 秒锁定方向并转身。返回锁定的朝向，供预设安排躲避。</summary>
        internal static float SagittariusArrow(U6bPreset preset, SimActor caster, SimActor target)
        {
            var heading = (float)caster.JudgementPosition.HeadingTo(target.JudgementPosition);
            caster.ActorMove(caster.Pos3D, heading, 90);
            preset.Scheduler.ScheduleRelativeToNode(0.15, Cast, "欧米茄射手天箭读条");
            return heading;

            void Cast()
                => caster.Cast(Actions.欧米茄射手天箭, heading: heading).OnHit(hit => preset.CheckDamageDown("欧米茄射手天箭", hit));
        }

        /// <summary>陨石流星点名三人。猎物消失后，各自在结算时的实际位置落下陨石。</summary>
        internal static void Meteors(U6bPreset preset, SimActor caster)
        {
            var scene = preset.Scene;
            var prey = preset.DrawLivingSlots(3);
            foreach (var slot in prey)
            {
                preset.Icon(slot, 0x15A);
                scene.Party[slot].SetStatus(Statuses.猎物);
            }

            preset.Scheduler.ScheduleRelativeToNode(0.1, () => caster.Cast(Actions.欧米茄陨石流星_读条), "欧米茄陨石流星读条");
            preset.Scheduler.ScheduleRelativeToNode(8.15, Resolve, "三发欧米茄陨石流星");

            void Resolve()
            {
                foreach (var slot in prey)
                {
                    var target = scene.Party[slot];
                    scene.NextDummy(target.JudgementPosition).Execute(Actions.欧米茄陨石流星, target);
                }
            }
        }

        /// <summary>盾击与能量投射分别按结算时的站位选人。P2 优先检验本机站位，P5 从离本体最近的两人中选一人。</summary>
        internal static void ShieldCombo(U6bPreset preset, SimActor caster, IEnumerable<int> group, Action<int> onBash,
            Func<int[], int> pickBash = null)
        {
            var scene = preset.Scene;
            var isP2 = preset.Phase == Scene.P2;
            caster.Cast(Actions.盾连击S);
            preset.Scheduler.ScheduleRelativeToNode(isP2 ? 5.05 : 5.1, Bash, "盾连击 S 单体");

            int? BashTarget(PartySnapshot party)
            {
                var alive = party.Alive();
                if (isP2)
                {
                    var self = party.Get(preset.Self);

                    // P2 非坦克固定点名离自己最近的存活坦克。
                    if (self.Slot >= 2)
                        return new PartySnapshot(alive.Members.Where(member => member.Slot < 2)).Nearest(self.Position)?.Slot;

                    // 自身为坦克且周围有其他存活队员时，优先检验自身站位。
                    if (self.IsAlive && alive.AnyInArea(Actions.盾连击S_单体.Area, self.Position, exclude: self.Actor))
                        return self.Slot;
                }

                var nearest = alive.Nearest(caster.JudgementPosition, 2);
                if (nearest.Count < 2)
                    return nearest.Count == 0 ? (int?)null : nearest[0].Slot;
                return pickBash == null ? nearest[preset.Random.Next(2)].Slot : pickBash(new[] { nearest[0].Slot, nearest[1].Slot });
            }

            void Bash()
            {
                var party = scene.Snapshot();
                if (!(BashTarget(party) is int slot))
                {
                    preset.Report(MechanicError.Rule("盾连击 S", Array.Empty<int>(), "没有符合引导条件的存活队员。"));
                    return;
                }
                var hit = ShieldHit(preset, caster, Actions.盾连击S_单体, party, slot);
                // 协作程序 LB 分身突进后 3.2 秒分摊。德尔塔本体留在场中，盾击后 5.1 秒分摊。
                if (isP2)
                {
                    var destination = party.Get(slot).Position - Polar(5.5, hit.Heading);
                    preset.Scheduler.ScheduleRelativeToNode(0.67, () => Scene.FinishJump(caster, destination, hit.Heading), "盾连击 S 突进落点");
                }
                preset.Scheduler.ScheduleRelativeToNode(isP2 ? 3.2 : 5.1, () => Stack(slot), "能量投射分摊");
                scene.Run(new AreaCheck("盾连击 S", hit).RequireSlots(slot).ReportTo(preset, slot));
                onBash(slot);
            }

            int? StackTarget(PartySnapshot party, int bashed)
            {
                var alive = party.Alive();
                if (!isP2)
                    return alive.Nearest(caster.JudgementPosition)?.Slot;
                if (bashed != preset.Self && party.Get(preset.Self).IsAlive)
                    return preset.Self;

                var target = party.Get(bashed);
                return alive.Nearest(target.Position, exclude: target.Actor)?.Slot;
            }

            void Stack(int bashed)
            {
                var party = scene.Snapshot();
                if (!(StackTarget(party, bashed) is int slot))
                {
                    preset.Report(MechanicError.Rule("能量投射", Array.Empty<int>(), "没有符合分摊条件的存活队员。"));
                    return;
                }
                var hit = ShieldHit(preset, caster, Actions.能量投射, party, slot);
                var expected = group.Where(member => member != bashed).ToArray();
                scene.Run(new AreaCheck("能量投射", hit).RequireSlots(expected).ReportTo(preset, slot));
            }
        }

        private static ActionResult ShieldHit(U6bPreset preset, SimActor caster, ActionDef action, PartySnapshot party, int slot)
        {
            var heading = (float)caster.JudgementPosition.HeadingTo(party.Get(slot).Position);
            var hit = caster.Execute(action, preset.Scene.Party[slot], heading, snapshot: party);
            preset.Scheduler.ScheduleRelativeToNode(0.1, () => caster.ActorMove(caster.Pos3D, heading, 90), "盾击与能量投射转向");
            foreach (var actor in hit.HitActors)
                U6bPreset.ApplyDoom(actor, caster, 7);
            return hit;
        }

        /// <summary>宇宙记忆由两具分身分别读条，光学单元在射线发射后 0.1 秒结算全屏伤害。</summary>
        internal static void CosmoMemory(U6bPreset preset, SimActor female, SimActor male)
        {
            var scene = preset.Scene;
            scene.PlayMapEffect(1, 0x80);
            preset.Scheduler.ScheduleRelativeToNode(0.05, () => female.Cast(Actions.宇宙记忆_F), "宇宙记忆（F）");
            preset.Scheduler.ScheduleRelativeToNode(0.05, () => male.Cast(Actions.宇宙记忆_M), "宇宙记忆（M）");
            preset.Scheduler.ScheduleRelativeToNode(5.05, () => scene.PlayMapEffect(1, 0x800, 1), "宇宙记忆眼睛发射");
            preset.Scheduler.ScheduleRelativeToNode(5.15, () => scene.OpticalUnit.Cast(Actions.宇宙记忆), "宇宙记忆全屏伤害");
        }

        // 从首发起读到追击命中，单位为秒。
        internal const double SolarRayFollowUp = 8.2;

        /// <summary>P5 首发起读时锁定一仇，追击重新选取一仇。分工只用于核对两发的实际目标。</summary>
        internal static SimTimeline BuildSolarRay(U6bPreset preset, bool isFemale, int round, int firstTank, int secondTank)
        {
            var boss = preset.Scene.OmegaM;
            var first = isFemale ? Actions.太阳射线_P5F咏唱 : Actions.太阳射线_P5M咏唱;
            var second = isFemale ? Actions.太阳射线_P5F二段 : Actions.太阳射线_P5M二段;
            var name = $"第 {round} 轮太阳射线";
            return new SimTimeline()
                .At(0, () => SolarRay(preset, boss, first, name + "首发", firstTank), "太阳射线读条")
                .At(SolarRayFollowUp, FollowUp, "太阳射线追击");

            void FollowUp()
            {
                var target = boss.GetPartyEnmityOrder()[0];
                CheckSolarRay(preset, boss, second, name + "追击", target, secondTank, 0);
            }
        }

        /// <summary>P2、P5 太阳射线起读时给一仇显示死刑头标，结算时在同一目标脚下半径 5 米内判定。P5 追击不再标记。</summary>
        internal static void SolarRay(U6bPreset preset, SimActor caster, ActionDef action, string name, int? expectedTank = null)
        {
            var target = caster.GetPartyEnmityOrder()[0];
            var (position, heading) = caster.FaceNetwork(target);
            if (expectedTank.HasValue)
            {
                caster.BeginCast(action, target, heading, position);
                CheckSolarRay(preset, caster, action, name, target, expectedTank.Value, 5, heading);
            }
            else
                caster.Cast(action, target, heading, castPosition: position).OnHit(hit => ResolveTwinRay(preset, hit, name));
            preset.Icon(preset.Scene.Party.IndexOf(target), 0x157);
        }

        /// <summary>P5 先检查本击前的易伤和无敌，再由首发给实际命中者施加 4 秒易伤。</summary>
        private static void CheckSolarRay(U6bPreset preset, SimActor boss, ActionDef action, string name,
            SimActor target, int expected, double delay, float? heading = null)
        {
            var slot = preset.Scene.Party.IndexOf(target);
            var check = new AreaCheck(name, action, centerSlot: slot)
            {
                ResolveAfter = delay,
                Rule = CheckHits,
                Failed = result => preset.Report(result.DescribeBaitFailure(name, expected, slot), result)
            };
            preset.Scene.Run(check.RequireSlots(expected).From(boss, target, heading));

            string CheckHits(IReadOnlyList<PartyMemberSnapshot> hits)
            {
                if (slot != expected)
                    return $"应由 {Roles[expected]} 接死刑，实际一仇为 {Roles[slot]}，请检查挑衅时机。";
                foreach (var hit in hits)
                    if (hit.Actor.HasStatus(Statuses.魔法受伤加重) && !hit.Actor.JudgementInvulnerable)
                        return $"{Roles[hit.Slot]} 带有魔法受伤加重，无敌未覆盖本次太阳射线。";
                return null;
            }
        }

        private static void ResolveTwinRay(U6bPreset preset, ActionResult hit, string name)
        {
            var slot = preset.Scene.Party.IndexOf(hit.Target);
            var check = new AreaCheck(name, hit);
            if (slot < 2)
                check.RequireSlots(slot).ReportTo(preset, slot);
            else
            {
                // 仅凭当前仇恨无法确定谁失误，不把被点名的非坦克标为责任人。
                check.Rule = _ => "一仇必须是坦克，由其单独承受太阳射线。";
                check.Failed = result => preset.Report(MechanicError.Rule($"{name}（一仇 {Roles[slot]}）",
                    result.Participants.Select(member => member.Slot), result.Reason), result);
            }
            preset.Scene.Run(check);
        }
    }
}
