using Simulant.Content.U6a.Presets;
using Simulant.Core.Entity;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6a.EntityDefs
{
    internal static partial class ArenaObjects
    {
        // 冰火圈和白圈沿用对应技能的落点。
        internal const uint 严冬风暴 = 2012802;
        internal const uint 苍穹火刑 = 2012806;
        internal const uint 苍天火液 = 2012804;
        /// <summary>沿用白圈读条锁定的地面坐标，供队员踩圈解除死亡宣告。</summary>
        internal const uint 救世之翼 = 2012805;
        /// <summary>每次分摊命中后另取该次主目标的位置生成残圈。</summary>
        internal const uint 死亡轮回 = 2012803;

        internal static EventObjectSpawnSpec 旋风(byte index, Vector2 position)
            => new EventObjectSpawnSpec
            {
                Index = index,
                BaseId = 2001168,
                Pos = new Vector3(position, 0),
                SharedTimelineState = 4
            };

        /// <summary>八处场地物件距场中 14 米，均朝向场中。可攻击的流星圣纹另行生成。</summary>
        internal static EventObjectSpawnSpec 陨石圣星(byte index, int dir8)
            => new EventObjectSpawnSpec
            {
                Index = index,
                BaseId = 2012807,
                Pos = new Vector3(U6aPreset.Center + PolarDir8(14, dir8), 0),
                Heading = (float)(dir8 + 4).Dir8ToRad(),
                SharedTimelineState = 4
            };
    }
}
