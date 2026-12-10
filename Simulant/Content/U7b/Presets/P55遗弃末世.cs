using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation;
using Simulant.Simulation.Mechanics;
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
            RoleOption<Role8>(nameof(PlayerSlot))
        };

        protected override Vector2 InitialPartyPosition(int slot) => Center + new Vector2(0, -12);

        public P55遗弃末世() : base(4)
        {
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = BuildRound(this, 0, completePhase: false);
            Finish(timeline, 43);
            return timeline;
        }

        internal static SimTimeline BuildRound(U7bPreset fight, double offset, bool completePhase)
        {
            var timeline = new SimTimeline();
            // 两处紫圈在结算后变为持续危险区。
            var ground = fight.Random.Next(2) == 0 ? new[]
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
            var stackTargets = AllSlots.OrderBy(_ => fight.Random.Next()).Take(4).ToArray();
            var holes = new List<Vector2>();
            var holeArea = ActionArea.FromAction(ActionId.遗弃末地);
            var orangeArea = ActionArea.FromAction(ActionId.遗弃末世_橙圈);
            // 紫色读条预兆半径是 8 米。读条结束后，持续的黑洞根据场地陷落边缘判定。
            var persistentHole = ActionArea.Circle(5);
            const double holeCheckStart = 15.75;
            const double holeCheckInterval = 0.15;
            var holeChecks = completePhase ? 317 : 180;
            // 后续轮次会替换移动意图，持续黑洞判定期间保持在已验证的集合区。
            var holdUntil = offset + holeCheckStart + holeChecks * holeCheckInterval;

            timeline.At(0, () =>
            {
                fight.CastBoss(ActionId.遗弃末世_读条, 9.7f);
                fight.Helper(3, Center, fight.Boss.Heading);
                fight.MoveParty(Center + new Vector2(0, -12), offset + 9.55, offset + 10.05);
            }, "遗弃末世读条与集合");
            timeline.At(9.99, () => fight.BossEffect(ActionId.遗弃末世_读条, fight.Arena.Party), "遗弃末世首次全屏");
            for (var i = 0; i < ground.Length; i++)
            {
                var round = i;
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
                    fight.Arena.Party[target].ActorControl(ActorControlCategory.TargetIcon, 0xA1, fight.Arena.Party[target].Id);
                    fight.MoveParty(safe, offset + hit - 0.2, holdUntil, 0.35f, urgent: true);
                }, $"遗弃末世第 {round + 1} 轮分摊点名");
                timeline.At(appear, () =>
                {
                    fight.CastAt(0, ActionId.遗弃末地, first, 0, 4.7f);
                    fight.CastAt(1, ActionId.遗弃末地, second, 0, 4.7f);
                    fight.CastAt(2, ActionId.遗弃末世_橙圈, orange, 0, 4.7f);
                }, $"遗弃末世第 {round + 1} 轮地面预兆");
                timeline.At(appear + 1.92, () => fight.Arena.PlayMapEffect((uint)(0x1D + round), 0x20, 0x10), "瓦砾之塔变色");
                timeline.At(hit + 0.01, () =>
                {
                    fight.Resolve(new[]
                    {
                        fight.Ground($"遗弃末世第 {round + 1} 轮／遗弃末地（紫圈）", ActionId.遗弃末地, 0, first, area: holeArea),
                        fight.Ground($"遗弃末世第 {round + 1} 轮／遗弃末地（紫圈）", ActionId.遗弃末地, 1, second, area: holeArea),
                        fight.Ground($"遗弃末世第 {round + 1} 轮／橙圈", ActionId.遗弃末世_橙圈, 2, orange, area: orangeArea),
                        fight.Targeted(PartySnapshot.Capture(fight.Arena.Party), $"遗弃末世第 {round + 1} 轮／遗弃末狱（分摊）", ActionId.遗弃末狱, 3, target, AllSlots)
                    });
                }, $"遗弃末世第 {round + 1} 轮地面与分摊结算");
                timeline.At(hit + 0.60, () =>
                {
                    fight.Arena.PlayMapEffect(pattern.FirstSlot, 0x20, 0x10);
                    fight.Arena.PlayMapEffect(pattern.SecondSlot, 0x20, 0x10);
                    holes.Add(first);
                    holes.Add(second);
                }, "紫圈变为黑洞");
                if (round < 3)
                    timeline.At(hit + 3.1, () => fight.BossEffect(ActionId.遗弃末世_追加全屏, fight.Arena.Party), "遗弃末世追加全屏");
            }
            timeline.Repeat(holeCheckStart, holeCheckInterval, holeChecks, _ =>
            {
                var snapshot = PartySnapshot.Capture(fight.Arena.Party);
                var fallen = snapshot.Members.Where(member => holes.Any(hole =>
                    (hole == Center ? holeArea : persistentHole).Contains(member.Position, hole, 0))).Select(member => member.Slot).ToArray();
                if (fallen.Length == 0)
                    return;
                fight.Report(MechanicError.Rule("遗弃末世／黑洞", fallen, "角色进入已形成的黑洞。").WithAttribution(fallen));
                throw new SimMechanicFailedException("遗弃末世／黑洞", null, true);
            }, "检查持续黑洞");
            if (completePhase)
            {
                timeline.At(45.47, () =>
                {
                    for (uint slot = 0x1D; slot <= 0x20; slot++)
                        fight.Arena.PlayMapEffect(slot, 8, 4);
                    fight.Arena.PlayMapEffect(0x21, 0x10, 8);
                }, "软狂暴瓦砾之塔切换至最终演出");
            }
            return timeline;
        }
    }
}
