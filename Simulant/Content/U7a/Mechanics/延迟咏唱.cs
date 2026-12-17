using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Presets;
using Simulant.Content.U7a.StatusDefs;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using System;
using System.Linq;

namespace Simulant.Content.U7a.Mechanics
{
    /// <summary>P3、P4 共用的延迟点名及结算。</summary>
    internal static class 延迟咏唱
    {
        internal static void ApplyDarkWater(U7aPreset preset, int slot, float duration, float markerDuration)
        {
            var target = preset.Scene.Party[slot];
            target.SetStatus(Statuses.延迟咏唱黑暗狂水.Duration(duration), source: preset.Boss);
            // 无名状态的循环特效在最终分摊头标出现前显示延迟水。
            target.SetStatus(Statuses.黑暗狂水_头标.Duration(markerDuration), source: preset.Boss);
        }

        internal static void ShowWaterMarker(U7aPreset preset, int slot)
        {
            preset.Scene.Party[slot].RemoveStatus(Statuses.黑暗狂水_头标);
            preset.Icon(slot, 184);
        }

        internal static AreaCheck DarkWater(U7aPreset preset, string name, int target, int[] expected,
            MechanicFailureSeverity severity = MechanicFailureSeverity.Warning)
        {
            preset.Scene.Party[target].RemoveStatus(Statuses.延迟咏唱黑暗狂水);
            var check = new AreaCheck(name, Actions.黑暗狂水_分摊, centerSlot: target)
            {
                FailureSeverity = severity
            }.RequireSlots(expected);
            return Stack(preset, check, target, expected);
        }

        /// <summary>时间压缩只要求达到最低人数，时间结晶按约定名单分摊。</summary>
        internal static AreaCheck DarkHoly(U7aPreset preset, string name, int target, int[] expected, int? minimum = null)
        {
            preset.Scene.Party[target].RemoveStatus(Statuses.延迟咏唱黑暗神圣);
            var check = new AreaCheck(name, Actions.黑暗神圣, centerSlot: target);
            if (minimum.HasValue)
            {
                check.MinPlayers = minimum;
                check.FailureSeverity = MechanicFailureSeverity.Warning;
            }
            else
                check.RequireSlots(expected);
            return Stack(preset, check, target, expected);
        }

        private static AreaCheck Stack(U7aPreset preset, AreaCheck check, int target, int[] expected)
        {
            check.FromDummy(preset.Scene, preset.Scene.Party[target]);
            var required = check.RequiredPlayers ?? check.MinPlayers.Value;
            check.Visual += result => 死亡刻印.ApplyIfUnderfilled(result, required, preset.Boss);
            return preset.CheckTarget(check, target, expected);
        }

        /// <summary>点名者位于冰封内圈，进入伤害范围的队员各自负责。</summary>
        internal static AreaCheck DarkBlizzard(U7aPreset preset, string name, int target,
            MechanicFailureSeverity severity, float? innerRadius = null)
        {
            var action = Actions.黑暗冰封;
            if (innerRadius.HasValue)
                action.Area = ActionArea.Donut(innerRadius.Value, action.Row.EffectRange);
            var check = new AreaCheck(name, action, centerSlot: target)
            {
                MaxPlayers = 0,
                FailureSeverity = severity,
                Failed = result => preset.Report(result.DescribeFailure(name, Array.Empty<int>(), target)
                    .WithAttribution(result.Participants.Select(m => m.Slot), "自身进入伤害范围"), result)
            }.FromDummy(preset.Scene, preset.Scene.Party[target]);
            return preset.ProtectCrystal(check, target);
        }
    }
}
