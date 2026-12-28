using Simulant.Content.U7a.EntityDefs;
using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.StatusDefs;
using Simulant.Content.U7a.Presets;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Mechanics
{
    /// <summary>一根雷火线。拘束时锁定冲锋方向和落点，结算时按实际站位选择引导者。</summary>
    internal static class 罪壤断
    {
        // 从读条开始计时。
        internal const double LockDelay = 9.58;
        private const double ChargeDelay = LockDelay + 2.055;
        internal const double HitDelay = ChargeDelay + 1.37;

        internal static SimTimeline Build(U7aPreset preset, SimActor caster, int[] group, bool fire, double castAt)
        {
            var scene = preset.Scene;
            var target = scene.Party[group[0]];
            var cast = fire ? Actions.罪壤断_火读条 : Actions.罪壤断_雷读条;
            var charge = fire ? Actions.急冲刺_火 : Actions.急冲刺_雷;
            var position = Vector2.Zero;
            var heading = 0f;
            var hitAt = castAt + HitDelay;
            var timeline = new SimTimeline()
                .At(0, () => caster.TetherTo(target, fire ? 249u : 287u), "罪壤断连线")
                .At(castAt, () => caster.Cast(cast), "罪壤断读条")
                .At(castAt + LockDelay, Lock, "解除连线并施加浮游拘束")
                .After(0.52, () => caster.SetModelState(Npcs.绝命战士罪壤断蓄力), "施法者蓄力姿态")
                .At(castAt + ChargeDelay, () => caster.Execute(charge, target, heading), "雷火冲锋")
                .At(hitAt, ResolveHit, "火线分摊或雷线点名结算")
                .After(0.12, () => caster.SetModelState(Npcs.绝命战士分身.ModelState), "施法者恢复姿态");
            if (!fire)
                timeline.At(hitAt + 0.33, ResolveLightningCones, "雷线三道扇形结算");

            if (caster != scene.Fatebreaker)
            {
                timeline.At(hitAt + 1.72, () => caster.PlayTimeline(7737), "绝命战士分身退场")
                    .After(1.1, () => caster.SetEnemyListVisibility(false), "分身退出敌对列表")
                    .After(0.4, () => caster.Despawn(), "回收分身");
            }
            return timeline;

            void Lock()
            {
                (position, heading) = Restrain(scene, caster, target);
                // 首次拘束追加单体吸引，落点取拘束时锁定的位置。
                if (caster == scene.Fatebreaker)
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
                var check = new AreaCheck("火线四人分摊", Actions.罪烈焰, position)
                {
                    Heading = (float)position.HeadingTo(nearest.Position),
                    FailureSeverity = MechanicFailureSeverity.Warning
                };
                scene.Run(snapshot, preset.CheckTarget(check.RequireSlots(group).FromDummy(scene), group[0], group));
            }

            void ResolveLightningCones()
            {
                var nearest = scene.Snapshot().Nearest(position, 3, target);
                // 先检查三名引导者，漏接的队员也需要收到提示。每道扇形仍沿实际引导方向判定。
                var expected = group.Skip(1).ToArray();
                var actual = nearest.Select(member => member.Slot).ToArray();
                if (expected.Except(actual).Any())
                {
                    var error = MechanicError.Targeted("雷线三向引导", expected, actual, group[0]);
                    preset.ReportSelf(null, error, error.IsMismatch(preset.Self) || preset.Self == group[0]);
                }

                foreach (var member in nearest)
                {
                    var cone = new AreaCheck("雷线扇形", Actions.弓形冲波, position)
                    {
                        Heading = (float)position.HeadingTo(member.Position),
                        Exclude = target,
                        FailureSeverity = MechanicFailureSeverity.Warning
                    };
                    scene.Run(preset.CheckSpread(cone.FromDummy(scene), member.Slot));
                }
            }
        }

        /// <summary>解除连线并拘束目标，返回拘束时的目标位置和施法者朝向。</summary>
        internal static (Vector2 Position, float Heading) Restrain(Scene scene, SimActor caster, SimActor target)
        {
            var position = target.JudgementPosition;
            var heading = (float)caster.Pos.HeadingTo(position);
            caster.CancelTether();
            caster.ActorMove(caster.Pos3D, heading, 0);
            caster.Execute(Actions.浮游拘束, target, heading);
            // 原生效果中另有拘束分支，状态 2304 本身没有 LockMovement 位。
            scene.EntityManager.SetMovementLockStatus(target, Statuses.浮游拘束.Id, Statuses.浮游拘束.Seconds, 0xC8, caster);
            target.SuspendBehavior(Statuses.浮游拘束.Seconds);
            return (position, heading);
        }
    }
}
