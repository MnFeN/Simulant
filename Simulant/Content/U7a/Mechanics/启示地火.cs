using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Presets;
using Simulant.Core.Entity;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Mechanics
{
    /// <summary>启示的两路光点从场中相背出发，沿外圈旋转。每轮地火同时覆盖本步和前两步。</summary>
    internal static class 启示地火
    {
        internal static double ExplosionAt(int volley) => 17.963 + 2.006 * volley;

        internal static Vector2[] Plan(int firstDir8, int turn, int volley)
        {
            var result = new List<Vector2>();
            for (var step = volley; step >= Math.Max(-1, volley - 2); step--)
            {
                // 第一步之前的两颗光点都在场中，各自结算一次。
                var position = step == -1 ? Scene.Center : Scene.Center + PolarDir8(14, firstDir8 - turn * step);
                result.Add(position);
                result.Add(2 * Scene.Center - position);
            }
            return result.ToArray();
        }

        internal static SimTimeline Build(U7aPreset preset, int firstDir8, int turn)
        {
            var scene = preset.Scene;
            var lights = new EventObject[10];
            return new SimTimeline()
                .At(0, () => scene.OracleP3.Cast(Actions.启示_读条), "启示读条")
                .At(0.37, SpawnLights, "生成启示地火光点")
                .At(4.72, () => scene.PlayMapEffect(0x29, 0x20), "启示场地魔法阵")
                .Repeat(6.766, 2.003, 5, AnimateLights, "启示光点步进演出")
                .AtEach(Enumerable.Range(0, 6), ExplosionAt, Explode, wave => $"第 {wave + 1} 轮启示地火")
                .At(29.91, () => scene.PlayMapEffect(0x29, 8), "启示地火场地效果结束");

            void Explode(int wave)
            {
                var points = Plan(firstDir8, turn, wave);
                scene.Run(points.Select(Explosion));
            }

            AreaCheck Explosion(Vector2 point) => preset.AvoidGround("启示地火", Actions.启示_地火, point,
                severity: MechanicFailureSeverity.Warning);

            void SpawnLights()
            {
                for (var i = 0; i < lights.Length; i++)
                {
                    var dir8 = i < 8 ? i : firstDir8 + (i == 8 ? 0 : 4);
                    var point = i < 8 ? Scene.Center + PolarDir8(14, dir8) : Scene.Center;
                    lights[i] = scene.SpawnEObj(new EventObjectSpawnSpec
                    {
                        Index = (byte)(20 + i),
                        BaseId = 0x1EB0FF,
                        EventId = 0x800375BF,
                        Pos = new Vector3(point, 0),
                        // 场中光点直接朝起始方向，外围 EObj 按切线朝向播放圆弧动画。
                        Heading = (float)(dir8 - (i < 8 ? turn * 2 : 0)).Dir8ToRad(),
                        SharedTimelineState = 4,
                        SharedGroupState = (uint)((i < 8 ? 0x42 + Mod(-i, 8) : i == 8 ? 0x40 : 0x41) << 16) | 3,
                        TargetableFlags = 5
                    });
                }
            }

            void AnimateLights(int beat)
            {
                if (beat <= 1)
                {
                    scene.PlayEObjAnimation(lights[8], 4, 1);
                    scene.PlayEObjAnimation(lights[9], 4, 1);
                }
                // 顺逆时针分别使用 0x10/0x20、0x40/0x80 播放及收尾，每拍最多续播三组圆弧。
                var animation = (ushort)(turn > 0 ? beat == 4 ? 0x20 : 0x10 : beat == 4 ? 0x80 : 0x40);
                for (var trail = Math.Max(0, beat - 2); trail <= beat; trail++)
                {
                    var dir8 = Mod(firstDir8 - turn * trail, 8);
                    // 从第二拍起，上一拍推进到的那对光点在同一拍内连续播放两次。
                    var repeats = trail == beat - 1 ? 2 : 1;
                    for (var i = 0; i < repeats; i++)
                    {
                        scene.PlayEObjAnimation(lights[dir8], 4, animation);
                        scene.PlayEObjAnimation(lights[(dir8 + 4) % 8], 4, animation);
                    }
                }
            }
        }
    }
}
