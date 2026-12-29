using Simulant.Content.U7b.ActionDefs;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System.Numerics;
using static Simulant.Content.U7b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    internal sealed partial class P31一运
    {
        private void AddMahjong(SimTimeline timeline)
        {
            var firstDir8 = Random.Next(8);
            var shotStep = Random.Next(2) == 0 ? 1 : -1;
            var slots = AssignmentRandom.EqualDraw(AllSlots, Random, (int)SelfMahjong, slot => slot == Self);

            // 登场与发射从同一方位开始，分身顺序不变，沿场边展开的方向相反。
            for (var i = 0; i < slots.Length; i++)
            {
                var actor = _clones[_clones.Length - 1 - i];
                var dir8 = firstDir8 - i * shotStep;
                var position = new Vector3(Center + PolarDir8(20, dir8), 0);
                var heading = (float)NormalizeRad(dir8.Dir8ToRad() + π);
                timeline.At(86.34 + 2 * i, () => actor.ActorSetPos(position, heading), "分身移到场边");
                timeline.At(86.42 + 2 * i, () => actor.Execute(Actions.究极冲击波_预演), "究极冲击波登场");
                AddShockwave(timeline, actor, firstDir8 + i * shotStep, i, slots[i]);
            }

            timeline.At(96.42, () =>
            {
                for (var i = 0; i < slots.Length; i++)
                    Icon(slots[i], (uint)(i < 4 ? 0x150 + i : 0x1B5 + i - 4));
            }, "麻将点名");
            timeline.At(97.7, () => MoveForMahjong(slots, firstDir8, shotStep), "龙卷风分摊后到场边引导麻将");
        }

        private void AddShockwave(SimTimeline timeline, SimActor actor, int dir8, int index, int slot)
        {
            var name = $"究极冲击波（麻将 {index + 1} 号）";
            var center = Center + PolarDir8(20, dir8);
            var at = 108.39 + 0.22 * index;
            float heading = 0;
            timeline.At(at - 0.08, () =>
            {
                heading = (float)center.HeadingTo(Scene.Party[slot].JudgementPosition);
                actor.ActorSetPos(new Vector3(center, 0), heading);
            }, name + "锁定方向");
            timeline.At(at, () =>
            {
                var check = new AreaCheck(name, Actions.究极冲击波_判定, center) { Heading = heading };
                Scene.Run(check.RequireSlots(slot).ReportTo(this, slot).From(actor, actor, heading));
            }, name);
        }
    }
}
