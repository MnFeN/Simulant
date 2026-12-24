using System;
using System.Collections.Generic;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Mechanics
{
    /// <summary>一路启示地火从场中走向外圈，每步旋转 45°。每轮结算当前落点和前两步的落点。</summary>
    internal static class 启示地火
    {
        internal static double ExplosionAt(int volley) => 17.963 + 2.006 * volley;

        internal static IEnumerable<Vector2> Plan(int firstDir8, int turn, int volley)
        {
            // 第一步之前的光点位于场中。
            for (var step = volley; step >= Math.Max(-1, volley - 2); step--)
                yield return step == -1 ? Scene.Center : Scene.Center + PolarDir8(14, firstDir8 - turn * step);
        }

        /// <summary>每拍续播最多三段圆弧，上一拍经过的光点连续播放两次，最后一拍切换为收尾动画。</summary>
        internal static IEnumerable<(int Dir8, ushort Animation)> Arcs(int firstDir8, int turn, int beat)
        {
            var animation = (ushort)(turn > 0 ? beat == 4 ? 0x20 : 0x10 : beat == 4 ? 0x80 : 0x40);
            for (var step = Math.Max(0, beat - 2); step <= beat; step++)
            {
                var dir8 = Mod(firstDir8 - turn * step, 8);
                yield return (dir8, animation);
                if (step == beat - 1)
                    yield return (dir8, animation);
            }
        }
    }
}
