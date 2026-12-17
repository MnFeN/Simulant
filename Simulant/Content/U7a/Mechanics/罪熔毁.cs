using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.StatusDefs;
using Simulant.Content.U7a.Presets;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Mechanics
{
    /// <summary>同轮沙漏在首段锁定各自的最近队员，之后每次沿标记的方向旋转 15°。</summary>
    internal static class 罪熔毁
    {
        internal const double HitAt = 4.13;

        internal static SimTimeline Build(P31时间压缩绝 preset, SimActor[] hourglasses, int wave)
        {
            var headings = new float[hourglasses.Length];
            var directions = Enumerable.Range(0, hourglasses.Length)
                .Where(dir8 => P31时间压缩绝.HourglassWave(dir8) == wave).ToArray();

            return new SimTimeline()
                .At(0, Mark, "沙漏旋转方向与读条")
                .At(0.13, Cast, "沙漏罪熔毁读条")
                .At(HitAt - 0.1, Clear, "移除沙漏旋转方向标记")
                .At(HitAt, LockLasers, "锁定最近玩家并引导激光")
                .Repeat(HitAt + 2.1, 1.067, 9, Rotate, "旋转激光判定");

            void Mark()
            {
                foreach (var dir8 in directions)
                {
                    preset.Scene.PlayMapEffect(preset.HourglassMapSlot(dir8), 0x200);
                    hourglasses[dir8].SetStatus(Statuses.沙漏_旋转, (ushort)(preset.Spins[dir8] < 0 ? 0x15C : 0x10D));
                }
            }

            void Cast()
            {
                foreach (var dir8 in directions)
                    hourglasses[dir8].Cast(Actions.罪熔毁_读条);
            }

            void Clear()
            {
                // 2970 是常驻旋转标记，需要主动移除。
                foreach (var dir8 in directions)
                    hourglasses[dir8].RemoveStatus(Statuses.沙漏_旋转);
            }

            void LockLasers()
            {
                var snapshot = preset.Scene.Snapshot();
                var firstLasers = new List<SimCheck>();
                foreach (var dir8 in directions)
                {
                    var center = preset.Hourglass(dir8);
                    var target = snapshot.Nearest(center).Value;
                    var first = preset.Bait("沙漏初始激光", Actions.罪熔毁_初始, center, target);
                    firstLasers.Add(first);
                    headings[dir8] = first.Heading;
                    preset.OnLaserLocked(wave, dir8, target.Slot, first.Heading);
                }

                // 首段共用锁定时的站位，旋转的九段各自在判定时重新取站位。
                preset.Scene.Run(snapshot, firstLasers);
            }

            void Rotate(int step)
            {
                var lasers = new List<AreaCheck>();
                foreach (var dir8 in directions)
                {
                    var heading = headings[dir8] + (preset.Spins[dir8] * (step + 1) * 15f).Deg();
                    lasers.Add(preset.Avoid("沙漏旋转激光", Actions.罪熔毁_旋转, preset.Hourglass(dir8), heading));
                }
                preset.Scene.Run(lasers);
            }
        }
    }
}
