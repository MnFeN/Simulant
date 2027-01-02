using Simulant.Content.U7b.ActionDefs;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(1.9)]
    internal sealed class P1完整 : U7bPreset
    {
        public override string Name => "P1 完整阶段";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2027, 1, 1);
        public override PhaseData Phase => Scene.P1_1;
        public override string Description =>
            "沿用三神单练的攻略解法，点名随机。恶狠狠毁荡换 T 单吃。\n\n" + ManualStartHint;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            TankChoice(nameof(FirstCleave), "第一次恶狠狠毁荡", Role8.MT),
            TankChoice(nameof(FirstHyperdrive), "第一次超驱动", Role8.ST),
            TankChoice(nameof(SecondCleave), "第二次恶狠狠毁荡", Role8.ST),
            TankChoice(nameof(SecondHyperdrive), "第二次超驱动", Role8.MT)
        };

        public Role8 FirstCleave { get; set; } = Role8.MT;
        public Role8 FirstHyperdrive { get; set; } = Role8.ST;
        public Role8 SecondCleave { get; set; } = Role8.ST;
        public Role8 SecondHyperdrive { get; set; } = Role8.MT;

        private static ComboBoxOption<Role8> TankChoice(string key, string label, Role8 tank)
            => Choice(key, label, tank, (Role8.MT, "MT"), (Role8.ST, "ST"));

        public override bool ManualStart => true;
        protected override double StartDelay => 0;
        protected override int HelperCount => 12;
        protected override string FormatFailure(MechanicError error) => TimedFailure("P1", error);

        protected override void OnStart()
        {
            Scene.PrepareP1(Center + new Vector2(0, -10), 0);
            PositionParty(_ => SimPosition.Ellipse(Center + new Vector2(0, 13), 1.5f), Center);
            StartCombat(() => StartKefkaP1((int)FirstCleave - 1, EnmityFollowMode.MoveAndFace), BeginExercise);
        }

        private void BeginExercise()
        {
            BeginTimeline();
            var timeline = new SimTimeline();
            var boss = Scene.KefkaP1;
            var cleave1 = (int)FirstCleave - 1;
            var hyperdrive1 = (int)FirstHyperdrive - 1;
            var cleave2 = (int)SecondCleave - 1;
            var hyperdrive2 = (int)SecondHyperdrive - 1;

            new SimHpTrack((0, boss.Entity.MaxHp), (196.64, 1)).Play(boss, Origin);
            P1AutoAttacks(timeline, 3.00, 6.01, 9.02, 20.09, 23.09, 54.26, 62.32, 65.29, 68.34,
                71.36, 74.38, 126.63, 134.69, 137.68, 140.73, 145.09, 188.51, 192.65, 195.60);
            timeline.At(0, () => ShowDialogue(0, boss), "开场对白");
            timeline.At(0.5, () => MoveAll(slot => SimPosition.Ellipse(Center + new Vector2(0, slot == cleave1 ? -5 : 5), 1),
                (3.6, 4.3), 18.4, straight: true), "一仇穿过凯夫卡去北侧，其他人留南");
            timeline.At(10, () =>
            {
                ShowDialogue(1, boss);
                SetBgm(20289);
                StatueState(0, 2);
            }, "魔神变形");
            AddCleave(timeline, 10.08, 17.11, cleave1, hyperdrive1);
            timeline.At(18.4, () => MoveAll(P1PartyPosition, (20, 22), 25.89), "毁荡后双坦回北，其他人回中");
            timeline.At(24.47, () =>
            {
                boss.FollowTopEnmity = EnmityFollowMode.FacingOnly;
                boss.ExecuteAt(Actions.真假魔法_归中, new Vector3(Center, 0), boss.Heading);
            }, "凯夫卡归中");
            timeline.At(25.67, () => boss.ActorSetPos(new Vector3(Center, 0), boss.Heading), "凯夫卡归中落地");

            timeline.At(25.89, CreateSubPreset<P11魔神>().BuildMechanic());
            timeline.At(53.50, () => MoveAll(SimPosition.Ellipse(Center, 3), (55.5, 57), 59.16), "冰雷后集合");
            timeline.At(57.27, () => boss.Cast(Actions.制裁之光_P1), "第一次制裁之光");
            timeline.At(59.16, () =>
            {
                SetBgm(20290);
                Scene.PlayMapEffect(0, 8);
                StatueState(0, 0x20);
            }, "鬼神变形");
            AddHyperdrive(timeline, hyperdrive1, 59.16, 65.32, 67.46, 69.50);
            timeline.At(69.80, () => ProvokeIfNeeded(cleave2), "超驱动后检查第二次毁荡一仇");
            timeline.At(70, () => Move(1 - hyperdrive1, P1TankPosition, (72, 74), 76.66), "超驱动后另一名坦克回北");
            timeline.At(75.28, () => boss.ExecuteAt(Actions.真假魔法_归中, new Vector3(Center, 0), boss.Heading), "凯夫卡归中");

            timeline.At(76.66, CreateSubPreset<P12鬼神>().BuildMechanic(cleave2, hyperdrive2));
            timeline.At(126.61, () =>
            {
                SetEnvironment(Scene.P1_2, 4);
                Scene.PlayMapEffect(0, 0x20);
                StatueState(0, 0x80);
            }, "女神变形");
            timeline.At(126.71, () => boss.Cast(Actions.制裁之光_P1), "第二次制裁之光");
            AddHyperdrive(timeline, hyperdrive2, 126.61, 134.84, 136.91, 138.99);
            timeline.At(140.98, () => ShowDialogue(0x0B, boss), "传送前对白");
            timeline.At(141.05, () => boss.PlayTimeline(0xC8A), "凯夫卡演出");

            timeline.At(145.86, CreateSubPreset<P13女神>().BuildMechanic());
            timeline.At(186.50, () => MoveAll(slot => SimPosition.Ellipse(Center + new Vector2(0, slot < 2 ? -6 : 3), 2),
                (188, 190), 196.64), "雷火后集合");
            timeline.At(188.51, () => ShowDialogue(0x0C, boss), "退场前对白");
            timeline.At(188.59, () => boss.PlayTimeline(0xC8A), "凯夫卡演出");
            timeline.At(196.64, () =>
            {
                boss.FollowTopEnmity = EnmityFollowMode.Disabled;
                boss.SetTargetable(false);
                Scene.SetCombatTarget(null);
                ShowDialogue(0x0D, boss);
            }, "凯夫卡战败");
            timeline.At(196.75, () => boss.PlayTimeline(0x1E39), "凯夫卡退场");
            timeline.At(196.75, Complete, "P1 结束");
            PlayFromOrigin(timeline);
        }

        private void AddHyperdrive(SimTimeline timeline, int tank, double moveAt, double first, double second, double third)
        {
            timeline.At(moveAt, () => MoveAll(slot => SimPosition.Ellipse(Center + new Vector2(0, slot == tank ? -6.5f : 4), 1.5f),
                (first - 3, first - 1), third + 0.1), "超驱动坦克去北，其他人留南");
            timeline.At(first, () => Hit(1), "超驱动第一击");
            timeline.At(second, () => Hit(2), "超驱动第二击");
            timeline.At(third, () => Hit(3), "超驱动第三击");

            // 每一击重新取一仇，按该目标脚下半径 5 米判定。
            void Hit(int index)
            {
                var name = $"超驱动第 {index} 击";
                var target = CheckTank(name, tank);
                var hit = Scene.KefkaP1.Execute(Actions.超驱动, Scene.Party[target]);
                Scene.Run(new AreaCheck(name, hit).RequireSlots(target).ReportTo(this, target));
            }
        }
    }
}
