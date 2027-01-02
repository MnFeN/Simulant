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
    [PhaseSelectionOrder(1.1)]
    internal sealed class P11魔神 : U7bPreset
    {
        internal enum Tether
        {
            [RandomEnum(Knockback, None)]
            Random,
            Knockback, None
        }

        public override string Name => "P1-1 魔神";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 31);
        public override PhaseData Phase => Scene.P1_1;
        public override string Description =>
            "横排沿用冰火左右，MT、ST、H1、H2 和 D1～D4 各自由内向外站。\n" +
            "有激光出塔，无激光按从左到右的顺序踩塔。传毒时各组毒在外侧，朝场中击退。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(GroupByKnockback), "冰火击退解法", false,
                (false, "左 TH，右 DPS"), (true, "闲人上，击退下")),
            Choice(nameof(SelfTether), "自身连线类型", Tether.Random,
                (Tether.Random, "随机"), (Tether.Knockback, "连线击退"), (Tether.None, "无连线")),
            FireChoice()
        };

        public bool GroupByKnockback { get; set; }
        public Tether SelfTether { get; set; }

        // 冰火最多四个冰扇形、八个火圈。冰雷读条期间另有两发传毒。
        protected override int HelperCount => 12;
        protected override string FormatFailure(MechanicError error) => TimedFailure("魔神", error);
        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            GroupByKnockback = options.Read(nameof(GroupByKnockback), false);
            SelfTether = Tether.Random.ResolveRandom(Random);
            Fire = FirePattern.Random.ResolveRandom(Random);
        }

        protected override void OnStart() => StartP1(1, BuildExercise);

        private SimTimeline BuildExercise()
        {
            var timeline = BuildMechanic();
            timeline.At(27.5, Complete, "冰雷结束");
            return timeline;
        }

        internal SimTimeline BuildMechanic()
        {
            var timeline = new SimTimeline();
            var knockTH = (SelfTether == Tether.Knockback) == (Self < 4);
            var linked = AllSlots.Where(slot => (slot < 4) == knockTH).ToArray();
            var firstMain = Random.Next(2) == 0;
            var westTH = !GroupByKnockback || knockTH == firstMain;
            var thDirN4 = (westTH ? 0 : 2) + (firstMain ? 1 : 0);
            var secondMain = Random.Next(2) == 0;
            var dirN4 = Random.Next(4);

            timeline.At(0, () => Scene.KefkaP1.Cast(Actions.众神之像), "众神之像");
            P1AutoAttacks(timeline, 3.26, 11.27, 14.32, 20.36);
            LightStatues(timeline, 3.72, 8.63, 2);
            timeline.At(3.72, () =>
            {
                foreach (var slot in linked)
                    LinkStatue(slot, 2);
                MoveAll(slot => SimPosition.Ellipse(Center + new Vector2(0, linked.Contains(slot) ? -8 : -4), 1.5f),
                    (5.0, 6.0), 6.2, straight: true);
            }, "波动弹连线，向北准备击退");
            CastMagic(timeline, 6.12, firstMain, spread: SpreadFire);
            timeline.At(6.2, () => MoveForIceFire(linked, thDirN4), "分组处理冰火");
            foreach (var slot in linked)
            {
                timeline.At(8.63, () => UnlinkStatue(slot), "波动弹断线");
                timeline.At(8.75, () => KnockAway(slot, thDirN4), "波动弹");
            }

            timeline.At(10.99, () => StatueState(6, 0x80), "波动炮准备");
            timeline.At(12.1, () => MoveAll(LinePosition, (13.8, 15.6), 16.2), "沿用冰火左右，拉开横排");
            timeline.At(15.22, () => Scene.KefkaP1.Cast(Actions.连环环陷阱_读条), "连环环陷阱");
            timeline.At(16.00, () => StatueState(6, 0x200), "波动炮");
            timeline.At(16.08, FireCannons, "波动炮与踩塔分工");
            ScheduleTrap(timeline, 1, 23.31);
            timeline.At(19.95, () =>
            {
                foreach (var holder in TrapTargets)
                    MoveToTrap(holder, SimPosition.Ellipse(Center + new Vector2(8.5f * Side(holder), 0), 0.25f), 22.4, 24.2);
            }, "横排两组向内传毒");
            CastMagic(timeline, 22.33, secondMain, dirN4);
            timeline.At(24.8, () => MoveAll(slot => IceThunderPosition(slot, secondMain, dirN4),
                (25.6, 26.95), 27.5, straight: true), "传毒击退后就近躲冰雷");
            timeline.At(24.95, () => ShowDialogue(0x0A, Scene.KefkaP1), "冰雷对白");
            return timeline;

            int Side(int slot) => (slot < 4) == westTH ? -1 : 1;

            SimPosition LinePosition(int slot)
            {
                var x = LineDistances[slot % 4] * Side(slot);
                return SimPosition.Rectangle(Center + new Vector2(x, 0), 0.5f, 0.2f);
            }
        }

        private static readonly float[] LineDistances = { 2.25f, 6.81f, 11.45f, 16.25f };

        private SimPosition FirePosition(int slot, int thDirN4)
        {
            var dirN4 = (thDirN4 + (slot < 4 ? 0 : 2)) % 4;
            var offset = new Vector2(-5, -5);
            if (SpreadFire)
            {
                // 按西北象限旋转。远程有一人贴近东西中线，随象限奇偶交换外侧点。
                switch (slot % 4)
                {
                    case 0:
                        offset = new Vector2(-1, -6.5f);
                        break;
                    case 1:
                        offset = new Vector2(-6.5f, -1);
                        break;
                    case 2:
                        offset = dirN4 % 2 == 0 ? new Vector2(-9, -9) : new Vector2(-1, -14);
                        break;
                    case 3:
                        offset = dirN4 % 2 == 0 ? new Vector2(-14, -1) : new Vector2(-9, -9);
                        break;
                }
            }
            return SimPosition.Ellipse(Center + offset.RotateDir(dirN4, 4), SpreadFire ? 0.75f : 2);
        }

        private void MoveForIceFire(int[] linked, int thDirN4)
        {
            var distance = KnockbackEffect.ReadMovement(Actions.波动弹.HitKnockback.RowId).Distance;
            foreach (var slot in AllSlots)
            {
                var destination = FirePosition(slot, thDirN4);
                if (!linked.Contains(slot))
                {
                    Move(slot, destination, (8.1, 10.6), 12.1);
                    continue;
                }

                var radius = SpreadFire ? 0.45f : 1.2f;
                Vector2 start;
                if (slot % 4 < 2)
                {
                    // 近战按分散时靠近南北轴或东西轴分两列，分摊沿用同一组击退起点。
                    var nearAxis = slot % 2 == thDirN4 % 2;
                    var north = destination.Pos.Y < Center.Y;
                    var side = destination.Pos.X < Center.X ? -1 : 1;
                    if (nearAxis)
                        start = Center + new Vector2(side, north ? -10 : -6);
                    else if (north)
                    {
                        // 在 R10 上选击退后距正西或正东 7 米点最近的起点。
                        start = Center + Polar(10, π - side * 24.99.Deg());
                        radius = 0;
                    }
                    else
                        start = Center + new Vector2(side * 3, -8);
                }
                else
                {
                    // 远程从散摊位反推，超出场地时贴边，落地再补走。
                    start = destination.Pos - Vector2.Normalize(destination.Pos - Scene.StatuesP1[slot].Pos) * distance;
                    if (Distance(Center, start) > 19.9f - radius)
                        start = Center + Vector2.Normalize(start - Center) * (19.9f - radius);
                }
                Move(slot, SimPosition.Ellipse(start, radius), (7.4, 8.45), 9.6, straight: true);
            }
        }

        private void KnockAway(int slot, int thDirN4)
        {
            var target = Scene.Party[slot];
            var action = Actions.波动弹.OnForcedMovement(() => Move(slot, FirePosition(slot, thDirN4),
                (10.1, 10.65), 12.1, straight: true));
            Scene.StatuesP1[slot].Execute(action, target);
        }

        private void FireCannons()
        {
            var marked = Random.Shuffled(true, true, false, false).Concat(Random.Shuffled(true, true, false, false)).ToArray();
            var origin = StatuePosition(6);
            var row = Scene.Snapshot().Members.OrderBy(member => member.Position.X).ToArray();
            var targets = row.Where(member => marked[member.Slot]).ToArray();
            var soakers = row.Where(member => !marked[member.Slot]).ToArray();
            for (var i = 0; i < targets.Length; i++)
            {
                var target = targets[i];
                var soaker = soakers[i].Slot;
                var number = i + 1;
                var caster = Scene.StatuesP1[target.Slot];
                var heading = (float)new Vector2(origin.X, origin.Y).HeadingTo(target.Position);
                caster.ActorSetPos(origin, heading);
                var hit = caster.Execute(Actions.波动炮, heading: heading);
                Scene.Run(new AreaCheck($"波动炮 · 第 {number} 道", hit).RequireSlots(target.Slot).ReportTo(this, target.Slot));

                // 塔锁在波动炮判定时的点名者脚下。按当时的实际横排顺序，让第 i 名无激光者接第 i 座塔。
                Scheduler.ScheduleRelativeToNode(0.66, () => CastTower(number, target.Position, soaker), "波动炮塔");
                var side = Math.Sign(target.Position.X - Center.X);
                var north = MovementRandom.Next(2) == 0 ? -1 : 1;
                var dodge = Center + new Vector2(side * 8, north * 6.5f);
                Move(target.Slot, SimPosition.Ellipse(dodge, 1.25f), (17.6, 19.2), 19.95);
                // 相邻塔心最近只隔 4.1 米，沿南北方向靠外踩，避开相邻塔的重叠区。
                var tower = target.Position + new Vector2(0, -north * 2.85f);
                Move(soaker, SimPosition.Rectangle(tower, 0.35f, 0.25f), (17.6, 19.2), 19.95, straight: true);
            }
        }

        private void CastTower(int number, Vector2 position, int soaker)
        {
            Scene.NextDummy(position).Cast(Actions.爆炸).OnHit(Resolve);

            void Resolve(ActionResult hit)
            {
                var name = $"波动炮 · 第 {number} 塔";
                var check = new AreaCheck(name, hit).RequireSlots(soaker).ReportTo(this);
                var repeated = hit.Hits.Where(member => member.Actor.HasStatus(Statuses.魔法受伤加重))
                    .Select(member => member.Slot).ToArray();
                if (hit.Hits.Count == 0)
                    Scheduler.ScheduleRelativeToNode(1.1, () => Scene.NextDummy(position).Execute(Actions.大爆炸),
                        "漏塔大爆炸", finishOnMechanicFailure: true);
                else if (repeated.Length > 0)
                {
                    check.Rule = _ => "激光易伤期间踩塔。";
                    check.Failed = result => Report(result.DescribeFailure(name, new[] { soaker })
                        .WithAttribution(repeated, "激光易伤期间踩塔"), result);
                }
                else
                    check.FailureSeverity = MechanicFailureSeverity.Warning;
                Scene.Run(check);
            }
        }
    }
}
