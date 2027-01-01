using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.Mechanics;
using Simulant.Game;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    internal abstract partial class U7bPreset
    {
        internal enum FirePattern
        {
            [RandomEnum(Spread, Stack)]
            Random,
            Spread,
            Stack
        }

        protected FirePattern Fire { get; set; }
        protected bool SpreadFire => Fire == FirePattern.Spread;

        protected static ComboBoxOption<FirePattern> FireChoice()
            => Choice(nameof(Fire), "呼啦啦爆炎", FirePattern.Random,
                (FirePattern.Random, "随机"), (FirePattern.Spread, "分散"), (FirePattern.Stack, "分摊"));

        // 参数均为实际判定。真假只改变头标和预兆，各元素独立抽取。
        protected void CastMagic(SimTimeline timeline, double at, bool? isMainDiag = null, int? dirN4 = null, bool? spread = null)
        {
            var boss = Scene.KefkaP1;
            var magic = new 真假机制(this);
            var action = dirN4.HasValue || spread.HasValue ? Actions.玄乎乎魔法 : Actions.扩大大冰封_本体;
            timeline.At(at, () => boss.Cast(action), "凯夫卡魔法读条");
            if (isMainDiag.HasValue)
            {
                var real = Random.Next(2) == 0;
                timeline.At(at - 0.1, () => Icon(real ? 0x2A4u : 0x2A3u), "冰头标");
                timeline.At(at, () => magic.冰(isMainDiag.Value, real), "扩大大冰封");
            }
            if (spread.HasValue)
            {
                var real = Random.Next(2) == 0;
                var showSpread = spread.Value == real;
                // 假分摊的两枚头标只作提示。假分散时，实际分摊另选一名治疗和一名 DPS。
                var pair = new[] { Random.Next(2, 4), Random.Next(4, 8) };
                timeline.At(at - 0.1, () => Icon(real ? 0x2A2u : 0x2A1u), "火头标");
                foreach (var slot in showSpread ? AllSlots : pair)
                    timeline.At(at - 0.1, () => Scene.Party[slot].ActorControl(ActorControlCategory.TargetIcon,
                        showSpread ? 0x7Fu : 0x80u, Scene.Party[slot].Id), "爆炎散摊头标");
                foreach (var slot in spread.Value ? AllSlots : pair)
                    timeline.At(at + 5.78, () => ResolveFire(slot, spread.Value), "呼啦啦爆炎");
            }
            if (dirN4.HasValue)
            {
                var real = Random.Next(2) == 0;
                timeline.At(at - 0.1, () => Icon(real ? 0x2A6u : 0x2A5u), "雷头标");
                timeline.At(at, () => magic.雷(dirN4.Value, real), "劈啪啪暴雷");
            }

            void Icon(uint id) => boss.ActorControl(ActorControlCategory.TargetIcon, id, boss.Id);
        }

        private void ResolveFire(int slot, bool spread)
        {
            var action = spread ? Actions.呼啦啦爆炎_分散 : Actions.呼啦啦爆炎_分摊;
            var expected = spread ? new[] { slot } : AllSlots.Where(other => other / 4 == slot / 4).ToArray();
            Scene.Run(new AreaCheck(spread ? "呼啦啦爆炎分散" : "呼啦啦爆炎分摊", action, centerSlot: slot)
                .RequireSlots(expected).ReportTo(this, slot).FromDummy(Scene, Scene.Party[slot]));
        }

        // 外雷方向为北。冰轴穿过外雷时只剩两侧的小三角，否则可在北侧内圈或南侧外圈躲避。
        protected SimPosition IceThunderPosition(int slot, bool isMainDiag, int dirN4, float? releaseRadius = null)
        {
            var northDir8 = dirN4 * 2 + 1;
            var small = (dirN4 % 2 == 0) == isMainDiag;
            var radius = releaseRadius ?? 6;
            var halfWidth = releaseRadius.HasValue ? 1f : 2f;
            if (small)
                return Nearer(Sector(northDir8 + 1.5), Sector(northDir8 - 1.5));

            var north = Sector(northDir8);
            if (releaseRadius.HasValue)
                return north;

            var south = SimPosition.Ellipse(Scene.Center - PolarDir8(12.5, northDir8), 2.5f, padding: 0.1f);
            return Nearer(north, south);

            SimPosition Sector(double dir8) => SimPosition.AnnularSector(Scene.Center, radius,
                dir8.DirToRad(8), halfWidth, (small ? 20 : 40).Deg(), padding: 0.1f);

            SimPosition Nearer(SimPosition first, SimPosition second)
            {
                var from = Scene.Party[slot].Pos;
                return Vector2.DistanceSquared(from, first.Midpoint()) < Vector2.DistanceSquared(from, second.Midpoint())
                    ? first : second;
            }
        }
    }
}
