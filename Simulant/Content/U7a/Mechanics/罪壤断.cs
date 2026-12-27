using Simulant.Content.U7a.EntityDefs;
using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.StatusDefs;
using Simulant.Content.U7a.Presets;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Mechanics
{
    /// <summary>每道连线在拘束时锁定位置，冲锋后再按实际站位选择火线或雷线的引导目标。</summary>
    internal static class 罪壤断
    {
        internal const double LockAt = 9.58;
        private const double ChargeAt = LockAt + 2.055;
        internal const double HitAt = ChargeAt + 1.37;

        internal static SimTimeline Build(U7aPreset preset, SimActor caster, int[] group, bool fire)
        {
            var scene = preset.Scene;
            var cast = fire ? Actions.罪壤断_火读条 : Actions.罪壤断_雷读条;
            var charge = fire ? Actions.急冲刺_火 : Actions.急冲刺_雷;
            var target = scene.Party[group[0]];
            var position = Vector2.Zero;
            var heading = 0f;
            var timeline = new SimTimeline()
                .At(0, () => caster.Cast(cast), "罪壤断读条")
                .At(LockAt, Lock, "解除连线并施加浮空拘束")
                .After(0.52, () => caster.SetModelState(Npcs.绝命战士罪壤断蓄力), "施法者蓄力姿态")
                .At(ChargeAt, () => caster.Execute(charge, target, heading), "雷火冲锋")
                .At(HitAt, ResolveHit, "火线分摊或雷线点名结算")
                .After(0.12, () => caster.SetModelState(Npcs.绝命战士分身.ModelState), "施法者恢复姿态");
            if (!fire)
                timeline.At(HitAt + 0.33, ResolveLightningCones, "雷线三道扇形结算");
            return timeline;

            void Lock()
            {
                position = target.JudgementPosition;
                heading = Restrain(scene, caster, target);
                // 首次拘束追加单体吸引，落点取拘束时锁定的位置。
                if (caster == preset.Boss)
                    scene.NextDummy(position).Execute(Actions.浮游拘束_追加, target, 0);
            }

            void ResolveHit()
            {
                if (!fire)
                {
                    scene.NextDummy(position).Execute(Actions.罪雷, target, 0);
                    return;
                }

                var snapshot = scene.Snapshot();
                var nearest = snapshot.Nearest(position, 1, target)[0];
                var facing = (float)position.HeadingTo(nearest.Position);
                var check = preset.AssignedArea("火线四人分摊", Actions.罪烈焰, position, group, facing).FromDummy(scene);
                scene.Run(snapshot, check);
            }

            void ResolveLightningCones()
            {
                foreach (var member in scene.Snapshot().Nearest(position, 3, target))
                {
                    var facing = (float)position.HeadingTo(member.Position);
                    var expected = group.Contains(member.Slot) ? new[] { member.Slot } : Array.Empty<int>();
                    var cone = preset.AssignedArea("雷线扇形", Actions.弓形冲波, position, expected, facing).FromDummy(scene);
                    cone.Exclude = target;
                    scene.Run(cone);
                }
            }
        }

        /// <summary>解除连线并拘束目标，返回施法者冲锋沿用的朝向。</summary>
        internal static float Restrain(Scene scene, SimActor caster, SimActor target)
        {
            var heading = (float)caster.Pos.HeadingTo(target.JudgementPosition);
            caster.CancelTether();
            caster.ActorMove(caster.Pos3D, heading, 0);
            caster.Execute(Actions.浮游拘束, target, heading);
            // 原生效果中另有拘束分支，状态 2304 本身没有 LockMovement 位。
            scene.EntityManager.SetMovementLockStatus(target, Statuses.浮游拘束.Id, Statuses.浮游拘束.Seconds, 0xC8, caster);
            target.SuspendBehavior(Statuses.浮游拘束.Seconds);
            return heading;
        }
    }
}
