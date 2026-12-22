using Simulant.Content.U7b.ActionDefs;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(5.5)]
    internal sealed class P55遗弃末世 : U7bPreset
    {
        public override string Name => "P5-5 遗弃末世（软狂暴）";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option()
        };

        protected override Vector2 InitialPartyPosition(int slot) => Center + new Vector2(0, -12);

        public P55遗弃末世() : base(4)
        {
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = Build(this);
            timeline.At(43, Complete, "遗弃末世结束");
            return timeline;
        }

        internal static SimTimeline Build(U7bPreset preset, bool completePhase = false)
        {
            var scene = preset.Scene;
            var timeline = new SimTimeline();
            // 两处紫圈在结算后变为持续危险区。
            var ground = preset.Random.Next(2) == 0 ? new[]
            {
                (First: new Vector2(0, 0), Second: new Vector2(-13.5f, -13.5f), FirstSlot: 0x14u, SecondSlot: 0x1Bu, Orange: new Vector2(-7, 6.75f), Safe: new Vector2(12, -12)),
                (First: new Vector2(13.5f, -13.5f), Second: new Vector2(-13.5f, 13.5f), FirstSlot: 0x1Au, SecondSlot: 0x1Cu, Orange: new Vector2(-6.75f, -6.75f), Safe: new Vector2(12, 12)),
                (First: new Vector2(13.5f, 13.5f), Second: new Vector2(0, -13.5f), FirstSlot: 0x19u, SecondSlot: 0x16u, Orange: new Vector2(7, -6.75f), Safe: new Vector2(-7, 11.5f)),
                (First: new Vector2(13.5f, 0), Second: new Vector2(-13.5f, 0), FirstSlot: 0x15u, SecondSlot: 0x17u, Orange: new Vector2(6.75f, 6.75f), Safe: new Vector2(0, 15))
            } : new[]
            {
                (First: new Vector2(0, 0), Second: new Vector2(-13.5f, 13.5f), FirstSlot: 0x14u, SecondSlot: 0x1Cu, Orange: new Vector2(-7, 6.75f), Safe: new Vector2(8, -12)),
                (First: new Vector2(13.5f, -13.5f), Second: new Vector2(-13.5f, -13.5f), FirstSlot: 0x1Au, SecondSlot: 0x1Bu, Orange: new Vector2(-6.75f, -6.75f), Safe: new Vector2(12, -3)),
                (First: new Vector2(13.5f, 0), Second: new Vector2(13.5f, 13.5f), FirstSlot: 0x15u, SecondSlot: 0x19u, Orange: new Vector2(7, -6.75f), Safe: new Vector2(6, -15.5f)),
                (First: new Vector2(-13.5f, 0), Second: new Vector2(0, 13.5f), FirstSlot: 0x17u, SecondSlot: 0x18u, Orange: new Vector2(6.75f, 6.75f), Safe: new Vector2(0, -15))
            };
            var stackTargets = AllSlots.OrderBy(_ => preset.Random.Next()).Take(4).ToArray();
            var holes = new List<Vector2>();
            var holeArea = Actions.遗弃末地.Area;
            // 紫色读条预兆半径是 8 米。读条结束后，持续的黑洞根据场地陷落边缘判定。
            var persistentHole = ActionArea.Circle(5);
            const double holeCheckStart = 15.75;
            const double holeCheckInterval = 0.15;
            var holeChecks = completePhase ? 317 : 180;
            // 队员留在当前集合区，直到下一轮更新站位或黑洞判定结束。
            var holdUntil = holeCheckStart + holeChecks * holeCheckInterval;

            timeline.At(0, () =>
            {
                scene.Kefka.BeginCast(Actions.遗弃末世_读条);
                scene.PlaceHelper(3, Center, scene.Kefka.Heading);
                preset.MoveParty(Center + new Vector2(0, -12), 9.55, 10.05);
            }, "遗弃末世读条与集合");
            timeline.At(9.99, () => scene.Kefka.Execute(Actions.遗弃末世_读条), "遗弃末世首次全屏");
            for (var i = 0; i < ground.Length; i++)
            {
                var round = i;
                var name = $"遗弃末世第 {round + 1} 轮";
                var pattern = ground[i];
                var first = Center + pattern.First;
                var second = Center + pattern.Second;
                var orange = Center + pattern.Orange;
                var safe = Center + pattern.Safe;
                var target = stackTargets[i];
                var appear = 10.04 + i * 8.16;
                var hit = appear + 5;
                timeline.At(appear - 0.06, () =>
                {
                    preset.Icon(target, 0xA1);
                    preset.MoveParty(safe, hit - 0.2, holdUntil, 0.35f, urgent: true);
                }, name + "分摊点名");
                timeline.At(appear, () =>
                {
                    scene.CastAt(0, Actions.遗弃末地, first, 0);
                    scene.CastAt(1, Actions.遗弃末地, second, 0);
                    scene.CastAt(2, Actions.遗弃末世_橙圈, orange, 0);
                }, name + "地面预兆");
                timeline.At(appear + 1.92, () => scene.PlayMapEffect((uint)(0x1D + round), 0x20, 0x10), "瓦砾之塔变色");
                timeline.At(hit + 0.01, ResolveGround, name + "地面与分摊结算");
                timeline.At(hit + 0.60, () =>
                {
                    scene.PlayMapEffect(pattern.FirstSlot, 0x20, 0x10);
                    scene.PlayMapEffect(pattern.SecondSlot, 0x20, 0x10);
                    holes.Add(first);
                    holes.Add(second);
                }, "紫圈变为黑洞");
                if (round < 3)
                    timeline.At(hit + 3.1, () => scene.Kefka.Execute(Actions.遗弃末世_追加全屏), "遗弃末世追加全屏");

                void ResolveGround()
                {
                    scene.Run(new[]
                    {
                        preset.Avoid(name + "／遗弃末地（紫圈）", Actions.遗弃末地, first, caster: scene.Helpers[0]),
                        preset.Avoid(name + "／遗弃末地（紫圈）", Actions.遗弃末地, second, caster: scene.Helpers[1]),
                        preset.Avoid(name + "／橙圈", Actions.遗弃末世_橙圈, orange, caster: scene.Helpers[2]),
                        preset.Targeted(name + "／遗弃末狱（分摊）",
                            Actions.遗弃末狱, target, AllSlots, caster: scene.Helpers[3])
                    });
                }
            }
            timeline.Repeat(holeCheckStart, holeCheckInterval, holeChecks, CheckHoles, "检查持续黑洞");
            if (completePhase)
            {
                timeline.At(45.47, () =>
                {
                    for (uint slot = 0x1D; slot <= 0x20; slot++)
                        scene.PlayMapEffect(slot, 8, 4);
                    scene.PlayMapEffect(0x21, 0x10, 8);
                }, "软狂暴瓦砾之塔切换至最终演出");
            }
            return timeline;

            void CheckHoles(int _)
            {
                var snapshot = scene.Snapshot();
                var fallen = snapshot.Members.Where(member => holes.Any(hole =>
                    (hole == Center ? holeArea : persistentHole).Contains(member.Position, hole, 0))).Select(member => member.Slot).ToArray();
                if (fallen.Length > 0)
                    preset.Fail(MechanicError.Rule("遗弃末世／黑洞", fallen, "角色进入已形成的黑洞。").WithAttribution(fallen));
            }
        }
    }
}
