using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.StatusDefs;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(1.3)]
    internal sealed partial class P13女神 : U7bPreset
    {
        internal enum Arrow
        {
            [RandomEnum(Same, Different)]
            Random,
            Same, Different
        }

        internal enum Tether
        {
            [RandomEnum(Confusion, Sleep)]
            Random,
            Confusion, Sleep
        }

        internal enum Eye
        {
            [RandomEnum(Face, Away)]
            Random,
            Face, Away
        }

        public override string Name => "P1-3 女神";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 31);
        public override PhaseData Phase => Scene.P1_2;
        public override string Description => "无视连线点名，固定近战内侧、远程外侧。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(Clockwise), "箭头解法", false,
                (false, "大正方形 逆时针（盗火）"), (true, "大正方形 顺时针（美服）")),
            Choice(nameof(FixedFire), "雷火站位", true,
                (true, "固定式（场地基准）"), (false, "面向 Boss，TH 左 DPS 右")),
            Choice(nameof(SelfArrow), "自身箭头", Arrow.Random,
                (Arrow.Random, "随机"), (Arrow.Same, "同向"), (Arrow.Different, "异向")),
            Choice(nameof(SelfTether), "自身连线类型", Tether.Random,
                (Tether.Random, "随机"), (Tether.Confusion, "混乱"), (Tether.Sleep, "睡眠")),
            Choice(nameof(Gaze), "女神之眼", Eye.Random,
                (Eye.Random, "随机"), (Eye.Face, "面对"), (Eye.Away, "背对")),
            FireChoice()
        };

        public bool Clockwise { get; set; }
        public bool FixedFire { get; set; }
        public Arrow SelfArrow { get; set; }
        public Tether SelfTether { get; set; }
        public Eye Gaze { get; set; }

        protected override int HelperCount => 12;
        protected override string FormatFailure(MechanicError error) => TimedFailure("女神", error);
        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            Clockwise = options.Read(nameof(Clockwise), false);
            FixedFire = options.Read(nameof(FixedFire), true);
            SelfArrow = Arrow.Random.ResolveRandom(Random);
            SelfTether = Tether.Random.ResolveRandom(Random);
            Gaze = Eye.Random.ResolveRandom(Random);
            Fire = FirePattern.Random.ResolveRandom(Random);
        }

        protected override void OnStart() => StartP1(3, BuildExercise);

        private SimTimeline BuildExercise()
        {
            ApplyTrap(21.11f);
            return BuildMechanic().At(40.55, Complete, "雷火结束");
        }

        private bool Confused(int slot) => (slot / 4 == Self / 4) == (SelfTether == Tether.Confusion);

        internal SimTimeline BuildMechanic()
        {
            var timeline = new SimTimeline();
            var boss = Scene.KefkaP1;
            var eyeIndex = Gaze == Eye.Face ? 7 : 10;
            var dirN4 = Random.Next(4);
            timeline.At(0, () => boss.Cast(Actions.唰啦啦传送_读条), "唰啦啦传送");
            P1AutoAttacks(timeline, 7.23, 17.36);
            ScheduleArrows(timeline);
            timeline.At(13.93, () => ShowDialogue(3, boss), "女神对白");
            LightStatues(timeline, 17.68, 26.66, 11, 8);
            timeline.At(13.95, () => boss.Cast(Actions.众神之像), "众神之像");
            ScheduleTrap(timeline, 3, 21.19);
            timeline.At(15.85, MoveForTrap, "对角线传毒");
            timeline.At(17.68, () =>
            {
                foreach (var slot in AllSlots)
                    LinkStatue(slot, Confused(slot) ? 11 : 8);
            }, "混乱与睡眠连线");
            timeline.At(19.06, () => boss.Cast(Actions.真假魔法_隐身), "凯夫卡隐身");
            timeline.At(22.05, MoveForTethers, "混乱与睡眠就位");
            timeline.At(22.82, () => boss.SetModelState(4), "凯夫卡形态切换");
            foreach (var slot in AllSlots)
            {
                timeline.At(26.65, () => UnlinkStatue(slot), "女神断线");
                timeline.At(26.73, () => ResolveTether(slot), "圣母的神气与睡魔的神气");
            }

            timeline.At(29.88, () => StatueState(eyeIndex, 0x80), "女神之眼");
            timeline.At(30.96, () => boss.Execute(Actions.真假魔法_现身), "凯夫卡现身");
            timeline.At(31.76, () => boss.SetModelState(0), "凯夫卡形态复原");
            timeline.At(33.04, () => boss.ExecuteAt(Actions.真假魔法_归中, new Vector3(Center, 0), boss.Heading), "凯夫卡归中");
            timeline.At(33.45, CheckPortals, "检查剩余传送阵");
            if (FixedFire)
                timeline.At(33.45, () => MoveAll(slot => SimPosition.Ellipse(Center + PolarDir8(8, SpreadDir8[slot]), 1.5f),
                    (34.3, 35.4), 35.4, straight: true), "按固定方向预分散");
            else
                timeline.At(33.45, () => MoveAll(SimPosition.Ellipse(Center, 3), 35.4, 35.4, urgent: true), "回中等待外雷");
            CastMagic(timeline, 34.65, dirN4: dirN4, spread: SpreadFire);
            timeline.At(34.9, () => MoveAll(slot => FirePosition(slot, dirN4), (37.3, 38.25), 40.55, straight: true),
                "躲避雷条并准备散摊");
            timeline.At(39.12, () => FaceEye(PlaceStatue(8, eyeIndex)), "按神像转向");
            timeline.At(39.69, () => StatueState(eyeIndex, 0x200), "女神之眼消失");
            timeline.At(39.77, () => ResolveEye(Scene.StatuesP1[8]), "女神之眼判定");
            return timeline;
        }

        private void MoveForTrap()
        {
            foreach (var holder in TrapTargets)
            {
                var dirN4 = holder < 4 ? 0 : 2;
                // 持毒者站 R8，让扇环外沿的队员被击退 14 米后仍落在对侧传送阵内侧。
                var area = SimPosition.Ellipse(Center + PolarDirN4(8, dirN4), 0.25f, 0.2f, dirN4.DirN4ToRad());
                MoveToTrap(holder, area, 20.3, 22.05, pos => new[] { Vector2.Lerp(pos, Center, 0.3f) });
            }
        }

        private static readonly int[] TetherDir4 = { 0, 3, 1, 2, 1, 2, 0, 3 };

        private void MoveForTethers()
        {
            foreach (var slot in AllSlots)
            {
                if (slot == Self)
                    continue;
                var dir4 = TetherDir4[slot];

                // 同向搭档最远 9.3 米，相邻近战最近约 9.51 米，混乱时会追向搭档。
                var melee = slot % 4 < 2;
                var destination = SimPosition.Ellipse(Center + PolarDir4(melee ? 8 : 15.5, dir4), 0.9f);
                if (melee)
                {
                    Move(slot, destination, (24.75, 26.3), 27.5, straight: true);
                    continue;
                }

                // 持毒者留在原侧，其余三人被推到对角。从落点一侧穿过正点阵和相邻阵之间的空隙。
                var northwest = (slot < 4) == TrapTargets.Contains(slot);
                var x = northwest == (dir4 == 0 || dir4 == 3) ? -3 : 3;
                var path = new[]
                {
                    Center + new Vector2(x, -9.5f).RotateDir(dir4, 4),
                    Center + new Vector2(x, -14.5f).RotateDir(dir4, 4)
                };
                Scene.Party[slot].MoveForMechanic(destination, path, TimelineOrigin + 26.3, TimelineOrigin + 27.5);
            }
        }

        private void ResolveTether(int slot)
        {
            var caster = Scene.StatuesP1[slot];
            var target = Scene.Party[slot];
            if (Confused(slot))
            {
                caster.Execute(Actions.圣母的神气, target);
                Scheduler.ScheduleRelativeToNode(0.65, () => Confuse(target, caster), "混乱追人");
                return;
            }

            var hit = caster.Execute(Actions.睡魔的神气, target);
            foreach (var member in hit.HitActors)
                member.SetStatus(Statuses.睡眠.Delay(0.66), source: caster);
            Scene.Run(new AreaCheck("睡魔的神气", hit).RequireSlots(slot).ReportTo(this, slot));
        }

        // 固定式按场地八方分散，分摊时 TH 在西北，DPS 在东南。
        private static readonly int[] SpreadDir8 = { 1, 3, 0, 2, 7, 5, 4, 6 };
        private static readonly Vector2[] SpreadOffsets =
        {
            new Vector2(0, -8), new Vector2(-9, -8.5f), new Vector2(-8, -1.5f), new Vector2(-11.5f, 11.5f),
            new Vector2(0, 11), new Vector2(11.5f, 11.5f), new Vector2(8, -1.5f), new Vector2(9, -8.5f)
        };
        private static readonly Vector2[] StackOffsets =
        {
            new Vector2(-5, -5), new Vector2(-7.3f, -3), new Vector2(-9.2f, -9.2f), new Vector2(-3, -7.3f)
        };

        // 以外雷为相对北，面对场中时 TH 在左，DPS 在右。
        private static readonly Vector2[] BossSpreadOffsets =
        {
            new Vector2(4, -1), new Vector2(3.5f, -8), new Vector2(12, -1), new Vector2(11.5f, -8),
            new Vector2(-3.5f, -8), new Vector2(-4, -1), new Vector2(-11.5f, -8), new Vector2(-12, -1)
        };

        private SimPosition FirePosition(int slot, int dirN4)
        {
            var northDir8 = dirN4 * 2 + 1;
            Vector2 offset;
            if (!FixedFire)
                offset = (SpreadFire ? BossSpreadOffsets[slot] : new Vector2(slot < 4 ? 5 : -5, -5)).RotateDir(northDir8, 8);
            else if (SpreadFire)
                offset = SpreadOffsets[(SpreadDir8[slot] - northDir8 + 8) % 8].RotateDir(northDir8, 8);
            else
                offset = slot < 4 ? StackOffsets[dirN4] : -StackOffsets[(dirN4 + 2) % 4];
            return SimPosition.Ellipse(Center + offset, SpreadFire ? 0.85f : 1.5f);
        }

        private void FaceEye(SimActor source)
        {
            foreach (var slot in AllSlots)
            {
                if (slot == Self)
                    continue;
                var actor = Scene.Party[slot];
                var heading = actor.Pos.HeadingTo(source.Pos) + (Gaze == Eye.Face ? 0 : π);
                actor.SuspendBehavior(0.95);
                actor.ActorMove(actor.Pos3D, (float)NormalizeRad(heading), 0);
            }
        }

        private void ResolveEye(SimActor source)
        {
            var face = Gaze == Eye.Face;
            var action = face ? Actions.圣母颂 : Actions.懒惰的神气;
            var hit = source.Execute(action);
            var cone = ActionArea.Cone(100, 90);
            var wrong = hit.Hits.Where(member => cone.Contains(hit.Center, member.Position, member.Actor.JudgementHeading) != face).ToArray();
            if (wrong.Length == 0)
                return;

            foreach (var member in wrong)
                member.Actor.SetStatus(Statuses.伤害降低.Delay(0.75), source: source);
            var slots = wrong.Select(member => member.Slot).ToArray();
            Report(MechanicError.Rule(face ? "圣母颂" : "懒惰的神气", slots, face ? "需要面对神像。" : "需要背对神像。")
                .WithAttribution(slots));
        }
    }
}
