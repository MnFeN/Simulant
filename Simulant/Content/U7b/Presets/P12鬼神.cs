using Simulant.Content.U7b.ActionDefs;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(1.2)]
    internal sealed partial class P12鬼神 : U7bPreset
    {
        internal enum Link
        {
            [RandomEnum(Mud, Rock)]
            Random,
            Mud, Rock
        }

        public override string Name => "P1-2 鬼神";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 31);
        public override PhaseData Phase => Scene.P1_1;
        public override string Description => "单独阶段不支持指定死刑 T。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            new CheckBoxOption(nameof(SwapTankSides), "调换 MT 与 ST 的南北半场", false,
                "两轮黑泥和岩石弹默认 MT 北、ST 南。勾选后 MT 南、ST 北，其他站位不变。"),
            Choice(nameof(FirstLink), "第一次自身连线类型", Link.Random,
                (Link.Random, "随机"), (Link.Mud, "黑泥分摊"), (Link.Rock, "石头分散")),
            Choice(nameof(SecondLink), "第二次自身连线类型", Link.Random,
                (Link.Random, "随机"), (Link.Mud, "黑泥分摊"), (Link.Rock, "石头分散"))
        };

        public bool SwapTankSides { get; set; }
        public Link FirstLink { get; set; }
        public Link SecondLink { get; set; }

        protected override int HelperCount => 12;
        protected override string FormatFailure(MechanicError error) => TimedFailure("鬼神", error);

        protected override void OnStart() => StartP1(2, BuildExercise);

        private SimTimeline BuildExercise() => BuildMechanic().At(49.90, Complete, "鬼神结束");

        internal SimTimeline BuildMechanic()
        {
            var timeline = new SimTimeline();
            var mainDiag = Random.Next(2) == 0;
            P1AutoAttacks(timeline, 3.68, 12.77, 20.81, 23.82, 29.88, 32.93, 35.94, 38.91, 41.99, 46.99);
            LightStatues(timeline, 3.83, 36.49, 16, 4);
            timeline.At(0, () => ShowDialogue(2, Scene.KefkaP1), "鬼神对白");
            timeline.At(0, () => Scene.KefkaP1.Cast(Actions.众神之像), "众神之像");
            CastMagic(timeline, 5.12, mainDiag);
            AddLinks(1, FirstLink, 3.83, 10.23, 14.21);
            AddLinks(2, SecondLink, 20.15, 28.57, 32.62);
            AddCleave(timeline);
            AddHalf(1, 18.91, 23.98);
            AddHalf(2, 32.01, 37.09);
            timeline.At(ArmAt, ArmMud, "黑泥变色");
            ScheduleTrap(timeline, 2, 40.93);
            timeline.At(MudDeadline, CheckMud, "检查剩余黑泥");
            AddMovement(timeline, mainDiag);
            return timeline;

            void AddLinks(int round, Link link, double at, double mudAt, double rockAt)
            {
                var mudTH = (link == Link.Mud) == (Self < 4);
                foreach (var slot in AllSlots)
                {
                    var mud = (slot < 4) == mudTH;
                    timeline.At(at, () => LinkStatue(slot, mud ? 16 : 4), $"第 {round} 轮神像连线");
                    timeline.At((mud ? mudAt : rockAt) - 0.08, () => UnlinkStatue(slot), "神像断线");
                    if (mud)
                        timeline.At(mudAt, () => DropMud(round, slot), $"第 {round} 轮重力弹");
                    else
                        timeline.At(rockAt, () => DropRock(round, slot), $"第 {round} 轮岩石弹");
                }
                timeline.At(mudAt + 0.08, () => SpreadRocks(round, mudTH, rockAt), "重力弹回中，岩石弹分散");
            }

            void AddHalf(int round, double at, double hitAt)
            {
                var west = Random.Next(2) == 0;
                var index = west ? 15 : 5;
                var action = west ? Actions.重力波 : Actions.扑杀的神气;
                var heading = west ? -πf / 2 : πf / 2;
                timeline.At(at, () => StatueState(index, 0x80), "半场刀提示");
                timeline.At(hitAt - 0.08, () => StatueState(index, 0x200), "半场刀神像复原");
                timeline.At(hitAt, () => Scene.Run(Avoid(west ? "重力波" : "扑杀的神气", action, Center,
                    heading, Statues[8], MechanicFailureSeverity.Warning)), "半场刀");
                timeline.At(round == 1 ? 20.20 : 32.75, () => DodgeHalf(round, west, hitAt), "向安全半场移动");
            }
        }

        private void AddCleave(SimTimeline timeline)
        {
            var boss = Scene.KefkaP1;
            var target = 0;
            timeline.At(14.95, () =>
            {
                target = Scene.Party.IndexOf(boss.GetPartyEnmityOrder()[0]);
                Icon(target, 0xDA);
                boss.BeginCast(Actions.恶狠狠毁荡, Scene.Party[target]);
            }, "恶狠狠毁荡锁定一仇");
            if (Self != 0)
                timeline.At(17.9, () => Scene.Party[0].Provoke(boss), "MT 挑衅");
            timeline.At(20.08, () => Hit(Actions.恶狠狠毁荡, "恶狠狠毁荡"), "恶狠狠毁荡");
            timeline.At(20.81, () =>
            {
                var tank = Scene.Party.IndexOf(boss.GetPartyEnmityOrder()[0]);
                if (tank == target)
                    Report(MechanicError.Rule("恶狠狠毁荡换 T", new[] { tank }, "首击后的普攻仍命中原目标。"));
            }, "检查首击后是否换仇");
            timeline.At(23.19, () => Hit(Actions.恶狠狠毁荡_追击, "恶狠狠毁荡追击"), "恶狠狠毁荡追击");

            // 两击均朝起读时的一仇，第二击随原目标转向，不跟随换仇。
            void Hit(ActionDef action, string name)
            {
                var snapshot = Scene.Snapshot();
                var heading = (float)boss.Pos.HeadingTo(snapshot.Get(target).Position);
                boss.FaceNetwork(heading);
                var hit = boss.Execute(action, heading: heading, snapshot: snapshot);
                Scene.Run(new AreaCheck(name, hit).RequireSlots(target).ReportTo(this, target));
            }
        }
    }
}
