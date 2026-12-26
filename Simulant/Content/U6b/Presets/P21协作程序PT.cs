using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using static Simulant.Content.U6b.Scene;

namespace Simulant.Content.U6b.Presets
{
    /// <summary>从协作程序 PT 起读到双子交换形态并恢复可选中。</summary>
    [PhaseSelectionOrder(2.1)]
    internal sealed partial class P21协作程序PT : U6bPreset
    {
        public override string Name => "P2-1 协作程序 PT";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 26);
        public override PhaseData Phase => Scene.P2;
        public override string Description =>
            "开场横向排队。远近线时队友会模仿你的错误站位，或故意站在容错低的位置。请自行站准，如远线贴边，而不是跟随队友跑动。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            PriorityOption(),
            AutoMarkByPriorityOption(),
            EqualGroupsOption(),
            GlitchLinkDistanceOption(),
            WeaponTypeOptionM(),
            WeaponTypeOptionF()
        };

        internal const double EndAt = 34.65;
        protected override int HelperCount => 16;
        protected override string TriggernometryInitLog => "U6b:P21";

        protected override void PrepareBosses() => Scene.PrepareTwins(entrance: false);

        internal override SimPosition InitialPartyPosition(int slot) => TwinPosition(slot);

        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            Priority = options.Read(nameof(Priority), DefaultPriority);
            AutoMarkByPriority = options.Read(nameof(AutoMarkByPriority), false);
            EqualGroups = options.Read(nameof(EqualGroups), DefaultEqualGroups);
            WeaponM = WeaponTypeM.Random.ResolveRandom(Random);
            WeaponF = WeaponTypeF.Random.ResolveRandom(Random);
            LinkDistance = Glitch.Random.ResolveRandom(Random);
        }

        internal override SimTimeline BuildExercise()
        {
            return new SimTimeline()
                .At(0, () => Scene.StartP2Combat(false), "双子可选中")
                .At(0, BuildMechanic())
                .At(EndAt, Complete, "一运结束");
        }

        /// <summary>协作程序 PT。先躲男女分身，再以眼睛为北分散，最后以距场中 13 米的本体 M 为北击退分摊。</summary>
        internal SimTimeline BuildMechanic()
        {
            _eyeDir8 = Random.Next(8);
            _maleDir8 = Random.Next(8);
            _femaleDirN8 = Random.Next(8);
            DrawSynergy();

            var timeline = new SimTimeline();
            timeline.At(0, () => Scene.OmegaM2F.Cast(Actions.协作程序PT_M), "协作程序 PT（M）");
            timeline.At(0, () => Scene.OmegaF2M.Cast(Actions.协作程序PT_F), "协作程序 PT（F）");
            timeline.At(0, () => MoveAll(SynergyQueue, 3, 8.3, urgent: true), "排队确认索尼标记");
            timeline.At(0.45, SpawnSynergyClones, "生成一运分身");
            timeline.At(6.1, StartSynergy, "眼睛、故障和四对索尼线");
            timeline.At(6.25, HideTwins, "双子隐去");
            timeline.At(8.2, PlaceSynergyClones, "双子与分身定位、持械");
            timeline.At(8.3, RevealSynergyClones, "双子与第一对分身登场");
            timeline.At(11.95, CastSynergyClones, "男女分身同时起读");
            timeline.At(13.6, SpreadForEye, "分散准备欧米茄烈炎");
            timeline.At(14.3, RevealMen, "四名剑击分身登场");
            timeline.At(16.1, () => Scene.PlayMapEffect(EyeSlot, 0x80), "光学射线预兆");
            timeline.At(16.65, HideSynergyClones, "第一对分身退场");
            if (!Far)
                timeline.At(17.9, MirrorPartnerForEye, "中线沿眼睛轴镜像跟随");
            timeline.At(18.85, () => Scene.PlayMapEffect(EyeSlot, 0x1000, 1), "光学射线发射");
            timeline.At(18.95, () => 光学射线F.Cast(this, Scene.OpticalUnit), "光学射线 F");
            timeline.At(19.9, ResolveFlames, "欧米茄烈炎分散");
            Sony.AddGlitchChecks(this, timeline, 19.9, _synergyOrder, Far, "欧米茄烈炎");
            timeline.At(20.75, AssignSpotlights, "聚光灯点名与换位");
            timeline.At(24.95, () => Scene.PlayMapEffect(EyeSlot, 8), "眼睛消失");
            timeline.At(27.05, () => OmegaMF.EnergyDischarge(this, Scene.OmegaM2F, FollowForSpotlights), "能量放出");
            timeline.At(29.1, () => ClearPriorityMarks(SynergyMarks), "清除索尼分组标记");
            timeline.At(29.95, CastFiveSlashes, "五发剑击");
            timeline.At(31.4, ResolveSpotlights, "聚光灯分摊");
            Sony.AddGlitchChecks(this, timeline, 31.4, _synergyOrder, Far, "聚光灯");
            timeline.At(31.75, () => MoveAll(SimPosition.Ellipse(Center, 5), (33.05, 34.6), 34.75), "聚光灯后回中");
            timeline.At(34.6, HideMen, "剑击分身退场");
            BuildTwinTransformation(timeline);
            timeline.At(EndAt, () => Scene.StartP2Combat(true), "双子交换形态后落地");
            return timeline;
        }
    }
}
