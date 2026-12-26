using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Presets;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Timeline;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Scene;
using static Simulant.Simulation.SimPresetBase;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Mechanics
{
    /// <summary>波动炮向每人发射一次分散直线，随后随机瞄准一人释放八人分摊。</summary>
    internal static class 波动炮P6
    {
        internal static double BeamHit(int wave) => 3 + 2 * wave;

        internal static SimTimeline Build(U6bPreset preset, double hitAt)
        {
            var order = preset.Random.Shuffled(AllSlots);
            var target = preset.Random.Next(8);
            return new SimTimeline()
                .At(0, () => preset.Scene.OmegaP6.Cast(Actions.波动炮_读条), "波动炮读条")
                .AtEach(Enumerable.Range(0, 2), BeamHit, wave => ResolveBeams(preset, order, wave),
                    wave => $"第 {wave + 1} 组四人波动炮")
                .At(hitAt, () => ResolveCharge(preset, target), "波动炮八人分摊");
        }

        private static void ResolveBeams(U6bPreset preset, int[] order, int wave)
        {
            var scene = preset.Scene;
            var action = Actions.波动炮_分散;
            foreach (var target in order.Skip(wave * 4).Take(4))
            {
                scene.Run(new AreaCheck($"第 {wave + 1} 组 {Roles[target]} 的波动炮分散", action, Center)
                {
                    HeadingAtResolve = party => (float)Center.HeadingTo(party.Get(target).Position),
                    FailureSeverity = MechanicFailureSeverity.Warning
                }.RequireSlots(target).ReportTo(preset, target).FromDummy(scene));
            }
        }

        /// <summary>沿分摊主目标方向投影，以队列最前两人为挡枪者。</summary>
        private static void ResolveCharge(U6bPreset preset, int chargeTarget)
        {
            var scene = preset.Scene;
            var snapshot = scene.Snapshot();
            var heading = (float)Center.HeadingTo(snapshot.Get(chargeTarget).Position);
            var direction = UnitVector(heading);
            int[] front = null;

            scene.OmegaP6.FaceNetwork(heading);
            scene.Run(snapshot, new AreaCheck("波动炮八人分摊", Actions.波动炮_分摊, Center)
            {
                Heading = heading,
                RequiredPlayers = 8,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Rule = CheckFront,
                Failed = ReportFailure
            }.From(scene.OmegaP6, heading: heading));

            string CheckFront(IReadOnlyList<PartyMemberSnapshot> members)
            {
                front = members.OrderBy(member => Vector2.Dot(member.Position - Center, direction))
                    .ThenBy(member => member.Slot).Take(2).Select(member => member.Slot).ToArray();
                return front.All(slot => slot < 2) ? null : "双 T 必须站在分摊队列最前方挡枪。";
            }

            void ReportFailure(CheckResult result)
            {
                var error = result.DescribeFailure("波动炮八人分摊", AllSlots, chargeTarget)
                    .WithDetail("最前两人：" + string.Join(" ", front.Select(slot => Roles[slot])));
                if (error.Missing.Count == 0)
                    error.WithAttribution(front.Where(slot => slot >= 2), "自身越过坦克站到前排");
                preset.Report(error, result);
            }
        }
    }
}
