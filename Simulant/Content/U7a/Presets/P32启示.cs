using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game.Data;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;

namespace Simulant.Content.U7a.Presets
{
    [PhaseSelectionOrder(3.2)]
    internal sealed class P32启示 : SimPresetBase
    {
        public override int TerritoryId => 1238;
        public override string Name => "P3-2 启示";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 16);
        public override PhaseData Phase => U7a.P3;
        public override int Level => 100;
        public override Type SimLogicType => typeof(ApocalypseLogic);
        public override WaymarkLayout Waymarks => U7a.Waymarks;
        public override string Description => "从黑暗狂水点名开始，处理三轮四人分摊、碎灵一击、启示地火、八人分散及死刑击退。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            U7aExerciseOptions.Player(),
            new ComboBoxOption<ApocalypseSolution>(nameof(ApocalypseLogic.Solution), "分散与分摊的分组及优先级", ApocalypseSolution.SingleReverseD, new Map<ApocalypseSolution>
            {
                [ApocalypseSolution.DoubleCN] = "双分组：H12 > T12 > D1-4（MMW）",
                [ApocalypseSolution.DoubleHTDH] = "双分组：H1 > T12 > D1-4 > H2",
                [ApocalypseSolution.DoubleNA] = "双分组：H21 > T21 > D1-4（美服）",
                [ApocalypseSolution.SingleTHD] = "单分组：T12 > H12 > D1-4",
                [ApocalypseSolution.SingleReverseD] = "单分组：T12 > H12 > D4-1（MMW）",
                [ApocalypseSolution.SingleHTDH] = "单分组：H1 > T12 > D1-4 > H2",
                [ApocalypseSolution.SingleJP] = "单分组：H21 > T21 > D1-4（日服）",
                [ApocalypseSolution.SingleBalanced] = "单分组：自动分配每组双近双远（含头顶标点）"
            }),
            new CheckBoxOption(nameof(ApocalypseLogic.SwapMeleeSpread), "地火分散同组近战点位互换", false,
                "交换每组靠外的两个地火分散点，以分组换位后分到的点位为准。\n\n" +
                "地火分散时，同组四个点位的分配在不同攻略中可能有所出入。\n" +
                "如果你认为地火分散时，同组近战两人的点位与你的预期不同，可切换此选项令同组的两人站位互换。\n\n" +
                "注意，单分组攻略换位后存在灵性分配站位的弊端，不属于此选项范畴。比如此选项不会使换到另一组的近战挤走 T 的位置。"),
            new CheckBoxOption(nameof(ApocalypseLogic.SwapRangedSpread), "地火分散同组远程点位互换", false,
                "交换每组靠外的两个地火分散点，以分组换位后分到的点位为准，详见前一选项。"),
            new ComboBoxOption<ApocalypseReference>(nameof(ApocalypseLogic.HalfReference), "地火分散划分半场的方式", ApocalypseReference.GroupSafe, new Map<ApocalypseReference>
            {
                [ApocalypseReference.FirstFire] = "初始地火基准，然后反向找安全区（美服）",
                [ApocalypseReference.GroupSafe] = "三人安全区基准，即地火逆 45° 的安全区",
                [ApocalypseReference.DriverSafe] = "单人安全区基准，即地火垂直 90° 的安全区"
            }),
            new ComboBoxOption<ApocalypseHalf>(nameof(ApocalypseLogic.Half), "半场分界线", ApocalypseHalf.NorthToSouthwest, new Map<ApocalypseHalf>
            {
                [ApocalypseHalf.NorthToSouthwest] = "正北至西南为 MT 组（国/美服）",
                [ApocalypseHalf.NortheastToWest] = "东北至正西为 MT 组（日服）"
            }),
            new ComboBoxOption<BaitTank>(nameof(ApocalypseLogic.BaitTank), "死刑跳跃引导", BaitTank.MT,
                new Map<BaitTank> { [BaitTank.MT] = "MT", [BaitTank.ST] = "ST" }),
            new ComboBoxOption<ApocalypseDebuff>(nameof(ApocalypseLogic.Initial), "初始点名", ApocalypseDebuff.Random, new Map<ApocalypseDebuff>
            {
                [ApocalypseDebuff.Random] = "随机",
                [ApocalypseDebuff.None] = "无水",
                [ApocalypseDebuff.ShortWater] = "短水",
                [ApocalypseDebuff.MediumWater] = "中水",
                [ApocalypseDebuff.LongWater] = "长水"
            }),
            new CheckBoxOption(nameof(ApocalypseLogic.EqualGroups), "等概率分组代替等概率点名", true,
                "对于优先级靠近两侧的职能，等概率点名的真随机会导致很难练到换位的情况，故此推荐等概率分组的伪随机点名以便练习。\n\n" +
                "开启此选项后，会调整全队点名的生成算法，使玩家当前所选职能被分到两组的概率相等。\n\n" +
                "此选项对于优先级最高、最低的玩家无效。"),
            U7aExerciseOptions.Direction(nameof(ApocalypseLogic.StartDirection), "地火起始方向"),
            U7aExerciseOptions.Turn("地火旋转")
        };
    }

    internal sealed class ApocalypseLogic : U7aP3ExerciseLogic
    {
        [SimOption] public ApocalypseSolution Solution { get; set; }
        [SimOption] public bool SwapMeleeSpread { get; set; }
        [SimOption] public bool SwapRangedSpread { get; set; }
        [SimOption] public ApocalypseReference HalfReference { get; set; }
        [SimOption] public ApocalypseHalf Half { get; set; }
        [SimOption] public BaitTank BaitTank { get; set; }
        [SimOption] public ApocalypseDebuff Initial { get; set; }
        [SimOption] public bool EqualGroups { get; set; }
        [SimOption] public ExerciseDirection StartDirection { get; set; }
        [SimOption] public ExerciseTurn Rotation { get; set; }
        private ApocalypseRound _round;

        public ApocalypseLogic(PluginHost host, SimPresetBase preset) : base(host, preset)
        {
        }

        protected override void PreparePlan() => _round = new ApocalypseRound(this, new P32启示Plan(Self, Initial, Solution, HalfReference, Half,
            StartDirection, Rotation, Random, GameDataService.Instance.GetSheet<Lumina.Excel.Sheets.Action>().GetRow(40289).EffectRange,
            BaitTank, SwapMeleeSpread, SwapRangedSpread, EqualGroups), 0);

        protected override SimPosition InitialPartyPosition(int slot)
            => _round.IsSingleGroup ? _round.Preposition(slot) : base.InitialPartyPosition(slot);

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            _round.AddTo(timeline, Complete);
            return timeline;
        }
    }
}
