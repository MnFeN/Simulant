using Simulant.Content.U6a.Presets;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Timeline;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6a.Abilities
{
    internal static class 阿斯卡隆冰焰
    {
        internal static void Add(SimTimeline timeline, U6aPreset preset, double at, double hit, bool ice, Vector2 front, string name)
        {
            var scene = preset.scene;
            var action = ice ? ActionId.阿斯卡隆之冰 : ActionId.阿斯卡隆之焰;
            var heading = (float)front.Heading();
            timeline.At(at, () => scene.Thordan.SetStatus(StatusId.冰火武器特效, 0, ice ? (ushort)0x12B : (ushort)0x12A, scene.Thordan),
                "龙威骑神武器亮起冰火特效");
            timeline.At(hit - 0.04, () => scene.Thordan.RemoveStatus(StatusId.冰火武器特效), "移除武器冰火特效");
            timeline.At(hit, () => scene.Resolve(new[]
            {
                preset.Avoid(name + (ice ? "／阿斯卡隆之冰（月环）" : "／阿斯卡隆之焰（钢铁）"),
                    ActionArea.FromAction(action, innerRadius: ice ? 8 : (float?)null), U6aPreset.Center,
                    result => scene.PointEffect(3, action, U6aPreset.Center, result.HitActors, heading))
            }), "钢铁或月环结算");
        }
    }
}
