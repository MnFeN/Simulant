using Simulant.Content.U7b.ActionDefs;
using Simulant.Core.Entity;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Timeline;
using System;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Mechanics
{
    internal static class 异三角
    {
        private static readonly string[] Dir6Descriptions = { "上北", "西北", "西南", "下南", "东南", "东北" };

        // 边长 10 米。北侧三角的两个顶点在正北 10、20 米处，第三个在东侧。
        private static readonly float Radius = 10 / (float)Math.Sqrt(3);

        internal static Vector2 Origin(int? dir6)
            => dir6.HasValue ? Scene.Center + new Vector2(Radius / 2, -15).RotateDir(dir6.Value, 6) : Scene.Center;

        /// <summary>外圈朝向由 dir6 决定。场中传 null，isCenterLeft 为 true 时尖端朝西。三个顶点分别结算。</summary>
        internal static SimTimeline Build(SimPresetBase<Scene> preset, int? dir6, bool isCenterLeft)
        {
            var scene = preset.Scene;
            var center = Origin(dir6);
            var isLeft = dir6.HasValue ? dir6.Value % 2 == 1 : isCenterLeft;
            var name = "异三角（" + (dir6.HasValue ? Dir6Descriptions[dir6.Value] : "场中") + "）";
            EventObject triangle = null;
            return new SimTimeline()
                .At(0, Spawn, name + "出现")
                .At(1.27, () => scene.PlayEObjAnimation(triangle, 0x10, 0x20), name + "发光")
                .At(2.79, () => scene.PlayEObjAnimation(triangle, 0x40, 0x80), name + "隐去")
                .At(11.81, () => scene.PlayEObjAnimation(triangle, 0x04, 0x08), name + "引爆")
                .At(11.90, Resolve, name + "判定")
                .At(13.10, () => scene.RemoveEObj(triangle), name + "回收");

            void Spawn()
            {
                triangle = scene.SpawnEObj(new EventObjectSpawnSpec
                {
                    // 完整阶段的主神像仍占用 0 号槽。
                    Index = (byte)((dir6 ?? 6) + 1),
                    BaseId = isLeft ? 2015155u : 2015154u,
                    Pos = new Vector3(center, 0),
                    SharedTimelineState = 2
                });
            }

            void Resolve()
            {
                var tip = new Vector2(isLeft ? -Radius : Radius, 0);
                for (var i = 0; i < 3; i++)
                    scene.Run(preset.Avoid(name, Actions.异三角_爆炸, center + tip.RotateDir(i, 3),
                        severity: MechanicFailureSeverity.Warning));
            }
        }
    }
}
