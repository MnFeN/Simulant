using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Presets;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Timeline;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Mechanics
{
    /// <summary>死亡轮回分别点 MT、ST，两组左右分摊。无尽顿悟固定点 MT，全队集合。结算只演出，不检查人数。</summary>
    internal static class 死亡轮回
    {
        internal const double MornAfahAt = 8.180;
        private static readonly double[] Hits = { 4.869, 5.940, 7.019, 8.089 };

        internal static SimTimeline Jump(Scene scene)
            => 双巫女跳跃.Build(scene, Scene.Center - new Vector2(3.54f, 0), Scene.Center + new Vector2(3.54f, 0));

        internal static SimPosition GroupPosition(int slot)
            => U7aPreset.Spot(Scene.Center + new Vector2(slot % 2 == 0 ? -5 : 5, 3), 1);

        /// <summary>从死亡轮回起读计时，分组走位由调用方提前安排。</summary>
        internal static SimTimeline Build(U7aPreset preset)
        {
            var scene = preset.Scene;
            var shiva = scene.ShivaP4;
            var oracle = scene.OracleP4;
            var timeline = new SimTimeline();
            timeline.At(0, () =>
            {
                shiva.FaceNetwork(-πf / 4);
                oracle.FaceNetwork(πf / 4);
                shiva.Cast(Actions.死亡轮回_光读条, target: scene.MT);
                oracle.Cast(Actions.死亡轮回_暗读条, target: scene.ST);
                shiva.PlayVoice(0x7D34D9);
            }, "死亡轮回双读条");
            timeline.AtEach(Hits, time => time, _ =>
            {
                scene.NextDummy(scene.MT.Pos).Execute(Actions.死亡轮回_光结算, scene.MT);
                scene.NextDummy(scene.ST.Pos).Execute(Actions.死亡轮回_暗结算, scene.ST);
            }, _ => "死亡轮回分摊");
            timeline.At(MornAfahAt, () =>
            {
                shiva.Cast(Actions.无尽顿悟_光读条, target: scene.MT);
                oracle.Cast(Actions.无尽顿悟_暗读条, target: scene.MT);
                preset.MoveAll(U7aPreset.Spot(Scene.Center + new Vector2(0, 4), 1), (MornAfahAt + 1.4, MornAfahAt + 4.382), MornAfahAt + 7.582);
            }, "无尽顿悟双读条与八人集合");
            timeline.At(MornAfahAt + 6.886, () => scene.NextDummy(scene.MT.Pos).Execute(Actions.无尽顿悟_光结算, scene.MT), "无尽顿悟分摊");
            return timeline;
        }
    }
}
