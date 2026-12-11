using Simulant.Content.U7a.Presets;
using Simulant.Game.Data;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System.Linq;
using System;

namespace Simulant.Content.U7a.Abilities
{
    internal static class 强放逐
    {
        internal static readonly int[] Partners = { 4, 5, 6, 7, 0, 1, 2, 3 };

        internal static void Add(SimTimeline timeline, U7aPreset preset, bool spread, double castAt, double effectAt, double circlesAt,
            Action<double, double> move, double? moveAt = null, int[] partners = null)
        {
            var scene = preset.Scene;
            partners = partners ?? Partners;
            var action = spread ? ActionId.强放逐_分散读条 : ActionId.强放逐_分摊读条;
            timeline.At(castAt, () =>
            {
                var shiva = scene.Shiva;
                U7aPreset.CastFrom(shiva, action, 4.7f);
                // 两个读条同名。Action 各自引用一颗／四颗光球的咏唱特效，模拟读条需要显式播放。
                var vfx = GameDataService.Instance.GetSheet<Lumina.Excel.Sheets.Action>().GetRow((uint)action).VFX.ValueNullable?.VFX.RowId ?? 0;
                if (vfx != 0)
                    shiva.ActorControl(ActorControlCategory.TargetVFX, vfx, shiva.Id, shiva.Id, 4700);
                U7aPreset.Voice(shiva, 8205525);
            }, spread ? "放逐：分散读条" : "放逐：双人分摊读条");
            timeline.At(moveAt ?? castAt, () => move(circlesAt - 0.3, circlesAt + 0.2), "移动到放逐站位");
            timeline.At(effectAt, () => scene.Shiva.ExecuteActionEffect(action, scene.Shiva, null, null, 1, 3.1f), "放逐读条结算");
            timeline.At(circlesAt, () =>
            {
                var snapshot = PartySnapshot.Capture(scene.Party);
                var targets = spread ? Enumerable.Range(0, 8) : Enumerable.Range(4, 4);
                var mechanics = targets.Select((target, helper) =>
                {
                    var position = snapshot.Get(target).Position;
                    var assignment = spread ? new[] { target } : new[] { target, partners[target] };
                    var hit = preset.HitArea(spread ? "放逐分散" : "放逐双人分摊", ActionArea.Circle(5), position, 0, result =>
                    {
                        scene.GroundEffect(helper, spread ? ActionId.分裂强放逐 : ActionId.强放逐_分摊, position, result.HitActors);
                        preset.RefreshStatus(result, StatusId.魔法受伤加重, 1.956f, scene.Helpers[helper]);
                    }, assignment);
                    hit.LockedSnapshot = snapshot;
                    return (SimMechanic)hit;
                });
                scene.Run(mechanics);
            }, "放逐范围判定");
        }

    }
}
