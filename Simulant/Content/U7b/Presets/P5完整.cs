using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.EntityDefs;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(5.9)]
    internal sealed class P5完整 : U7bPreset
    {
        public override string Name => "P5 完整阶段";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 23);
        public override PhaseData Phase => Scene.P5;
        public override string Description => "完整练习 P5 机制。\n癫狂交响曲八方站位、三星找塔方式沿用单独阶段的预设选项。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(FirstInvulnerableTank), "癫狂交响曲无敌顺序", Role8.ST,
                "第一轮开无敌的 T 以二仇开场，随后挑衅接走一仇。",
                (Role8.MT, "MT → ST"),
                (Role8.ST, "ST → MT"))
        };

        private static readonly SimHpTrack HpTrack = new SimHpTrack(
            (0, Npcs.凯夫卡.MaxHp), (9.921, 54248910), (19.953, 51193373), (29.928, 48461318),
            (39.655, 45859301), (49.311, 43800640), (59.952, 41377109), (69.707, 39398192),
            (79.844, 37047158), (89.722, 33045581), (99.832, 30441928), (109.962, 27500080),
            (119.747, 25258514), (129.916, 23252548), (139.867, 21189049), (149.902, 18172703),
            (159.848, 15378014), (169.907, 12673618), (179.863, 10638384), (189.957, 8433627),
            (199.983, 5684175), (209.957, 1466491), (212.818, 10116));

        public Role8 FirstInvulnerableTank { get; set; } = Role8.ST;

        protected override int HelperCount => 24;

        protected override void OnStart() => StartP5(BuildExercise, FirstInvulnerableTank == Role8.MT ? 1 : 0);

        private SimTimeline BuildExercise()
        {
            const double forsakenAt = 149.68;
            const double end = 214.30;
            // 先抽取三星点名和两侧地火顺序，再按时间轴抽取各次技能目标。
            var stars = CreateSubPreset<P53三星>();
            var exaflares = CreateSubPreset<P54混沌末世>();
            var firstTank = (int)FirstInvulnerableTank - 1;
            var secondTank = 1 - firstTank;
            var timeline = new SimTimeline();
            timeline.At(0, () => HpTrack.Play(Scene.KefkaP5, Origin), "开始回放本体血量");

            // 时间轴以本体可选中为零点。
            timeline.At(3.13, BuildUltima(second: false));
            timeline.At(9.08, BuildMagic(MagicPosition, 4.00, 7.17, 10.29));
            timeline.At(19.69, CreateSubPreset<P51洪水>().BuildMechanic());
            timeline.At(32.87, CreateSubPreset<P52癫狂交响曲>().BuildMechanic(firstTank, magicAt: 13.20));
            timeline.At(54.63, stars.BuildMechanic());
            // 三星最后一次钢铁或月环在 80.87 秒结算，2 秒后开始就位，连续究极期间保持魔击站位。
            timeline.At(82.87, BuildMagic(MagicPosition, 12.15, 15.31));
            timeline.At(85.09, BuildUltima(second: true));
            timeline.At(99.61, exaflares.BuildMechanic());
            timeline.At(124.93, CreateSubPreset<P52癫狂交响曲>().BuildMechanic(secondTank, secondOrchestra: true));
            timeline.At(forsakenAt, CreateSubPreset<P55遗弃末世>().BuildMechanic(end - forsakenAt));
            timeline.At(194.25, () => Scene.KefkaP5.BeginCast(Actions.遗弃末点), "遗弃末点读条");
            timeline.At(195.15, () =>
            {
                for (uint slot = 0x1D; slot <= 0x20; slot++)
                    Scene.PlayMapEffect(slot, 8, 4);
                Scene.PlayMapEffect(0x21, 0x10, 8);
            }, "软狂暴瓦砾之塔切换至最终演出");
            timeline.At(212.913, () => Scene.DefeatBoss(Scene.KefkaP5), "完成阶段，凯夫卡倒下");
            timeline.At(end, Complete, "凯夫卡战斗结束");
            return timeline;
        }

        private SimTimeline BuildUltima(bool second)
        {
            var timeline = new SimTimeline();
            timeline.At(0, () =>
            {
                Scene.KefkaP5.Cast(Actions.连续究极_读条);
                if (second)
                {
                    Scene.KefkaP5.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
                    Scene.KefkaP5.NpcYell(19497);
                    Scene.KefkaP5.PlayVoice(8206502);
                }
            }, "连续究极读条");
            timeline.Repeat(5.1, 0.7, 4, _ => Scene.NextDummy(Center, Scene.KefkaP5.Heading)
                .Execute(Actions.连续究极_结算), "连续究极结算");
            return timeline;
        }
    }
}
