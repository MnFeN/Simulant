using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.EntityDefs;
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
using System.Security.Cryptography;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(3.3)]
    internal sealed partial class P33踩塔 : U7bPreset
    {
        internal enum Route
        {
            FrontLeft, FrontRight, BackLeft, BackRight
        }

        internal enum StartPosition
        {
            Center, FrontBack
        }

        internal enum Target
        {
            Random, TH, DPS
        }

        public override string Name => "P3-3 踩塔";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 31);
        public override PhaseData Phase => Scene.P34;
        public override string Description =>
            "如果选用的配对方式不同，只需要保证自己的路线正确，且全队不重复。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(FirstStack), "点名", Target.Random,
                (Target.Random, "随机"), (Target.TH, "TH先分摊"), (Target.DPS, "DPS先分摊")),
            RouteChoice(nameof(MTH1), "MT/H1 路线", Route.BackLeft, Route.BackRight),
            RouteChoice(nameof(STH2), "ST/H2 路线", Route.BackRight, Route.BackLeft),
            RouteChoice(nameof(D1D3), "D1/D3 路线", Route.FrontRight, Route.FrontRight),
            RouteChoice(nameof(D2D4), "D2/D4 路线", Route.FrontLeft, Route.FrontLeft),
            Choice(nameof(StartAt), "起跑位置", StartPosition.Center, "第一批黄圈出现前的集合位置。",
                (StartPosition.Center, "中心起跑（MMW）"),
                (StartPosition.FrontBack, "Boss 前/后起跑（盗火）"))
        };

        public Target FirstStack { get; set; }
        public Route MTH1 { get; set; } = Route.BackRight;
        public Route STH2 { get; set; } = Route.BackLeft;
        public Route D1D3 { get; set; } = Route.FrontRight;
        public Route D2D4 { get; set; } = Route.FrontLeft;
        public StartPosition StartAt { get; set; }

        protected override int HelperCount => 20;
        protected override double StartDelay => 4;
        protected override string FormatFailure(MechanicError error) => TimedFailure("踩塔", error);

        private static ComboBoxOption<Route> RouteChoice(string property, string label, Route 盗火, Route mmw)
        {
            return Choice(property, label, mmw, "前后左右以场中凯夫卡面向为准。右手侧踩第 1、3 塔，左手侧踩第 2、4 塔。",
                StratOptionItem(Route.FrontLeft, "Boss 面前 → 左手侧塔"),
                StratOptionItem(Route.FrontRight, "Boss 面前 → 右手侧塔"),
                StratOptionItem(Route.BackLeft, "Boss 背后 → 左手侧塔"),
                StratOptionItem(Route.BackRight, "Boss 背后 → 右手侧塔"));

            (Route Value, string Label) StratOptionItem(Route route, string text)
            {
                var strats = new List<string>();
                if (route == 盗火)
                    strats.Add("盗火");
                if (route == mmw)
                    strats.Add("MMW");
                if (strats.Count > 0)
                    text += $"（{string.Join(" / ", strats)}）";
                return (route, text);
            }
        }

        private const double UpliftAt = 22.78;
        private readonly Vector2[] _stackCenters = new Vector2[2];

        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            MTH1 = options.Read(nameof(MTH1), MTH1);
            STH2 = options.Read(nameof(STH2), STH2);
            D1D3 = options.Read(nameof(D1D3), D1D3);
            D2D4 = options.Read(nameof(D2D4), D2D4);
            StartAt = options.Read(nameof(StartAt), StartAt);
            ValidateRoutes();
        }

        private void ValidateRoutes()
        {
            if (Left(MTH1) == Left(STH2) || Left(D1D3) == Left(D2D4))
                throw new InvalidOperationException("TH 两对和 DPS 两对各自需要分踩左右两侧的塔，请检查路线。");
        }

        protected override void OnStart()
        {
            ValidateRoutes();
            var northDir8 = Random.Next(8);
            var heading = (float)(northDir8 + 4).Dir8ToRad();
            var bosses = SimPosition.Ellipse(Center, 1);
            Scene.PrepareDuelBosses(bosses.Sample(MovementRandom), bosses.Sample(MovementRandom), heading);
            PositionParty(_ => SimPosition.Ellipse(Center, 5), Center);
            StartCombat(Engage, () => BeginExercise(northDir8));

            void Engage()
            {
                ShowDuelBosses();
                EngageDuelBosses();
                foreach (var slot in AllSlots)
                    Scene.SetCombatTarget(slot, DuelAlphaSlots.Contains(slot) ? Scene.ChaosP3 : Scene.ExdeathP3);

                Scene.KefkaP3.SetFormStatus(Npcs.凯夫卡_放大);
                EnlargeKefka(heading);
                Scene.KefkaP3.PlayTimeline(0x1E44);
                Scheduler.ScheduleAfter(StartDelay - 2, () => Scene.KefkaP3.SetModelState(7), "凯夫卡变形");
            }
        }

        private void BeginExercise(int northDir8)
        {
            BeginTimeline();
            var timeline = BuildMechanic(northDir8);
            timeline.At(UpliftAt, Complete, "踩塔结束");
            PlayFromOrigin(timeline);
        }

        internal SimTimeline BuildMechanic(int northDir8)
        {
            var thFirst = FirstStack == Target.TH || FirstStack == Target.Random && Random.Next(2) == 0;
            var first = (thFirst ? 0 : 4) + Random.Next(4);
            var second = (thFirst ? 4 : 0) + Random.Next(4);
            var timeline = PrepareStomp();
            timeline.At(4.12, () => Scene.ExdeathP3.Cast(Actions.冰封_放圈), "冰封");
            timeline.At(6.05, () => ShowDialogue(0x1E, Scene.KefkaP3), "跺脚对白");
            timeline.At(6.13, () => Scene.KefkaP3.Cast(Actions.轰隆隆跺脚), "轰隆隆跺脚");
            timeline.At(7.22, () => DropIce(1), "第一批黄圈");
            timeline.At(7.65, () => Scene.ChaosP3.Cast(Actions.轰击), "轰击");
            timeline.At(7.65, () => Icon(first, 0xA1), "第一次轰击点名");
            timeline.At(10.23, () => DropIce(2), "第二批黄圈");
            timeline.At(12.735, () => Scene.KefkaP3.SetModelState(5), "凯夫卡恢复");
            timeline.At(12.735, () => Stack(0, first), "第一次轰击");
            timeline.At(13.12, () => Icon(second, 0xA1), "第二次轰击点名");
            timeline.At(17.18, () => Scene.PlayMapEffect(0x22, 2), "众神之像发光");
            timeline.At(17.50, CastFreeze, "冰封（移动）");
            timeline.At(17.74, () => Scene.ChaosP3.Cast(Actions.顶起), "顶起");
            timeline.At(18.20, () => Stack(1, second), "第二次轰击");
            timeline.At(UpliftAt, () => Uplift(0), "第一次轰击位置顶起");
            timeline.At(UpliftAt, () => Uplift(1), "第二次轰击位置顶起");
            timeline.At(25.53, () => Scene.PlayMapEffect(0x22, 8), "众神之像复原");

            foreach (var at in new[] { 2.04, 5.05, 13.12, 16.10 })
                timeline.At(at, () => Scene.ChaosP3.Execute(Actions.AutoAttack_通用, Scene.ChaosP3.GetPartyEnmityOrder()[0]), "卡奥斯普攻");
            foreach (var at in new[] { 2.04, 8.10, 11.12, 14.10, 17.18 })
                timeline.At(at, () => Scene.ExdeathP3.Execute(Actions.AutoAttack_艾, Scene.ExdeathP3.GetPartyEnmityOrder()[0]), "艾克斯迪司普攻");

            AddTowersAndMovement(timeline, thFirst, northDir8);
            return timeline;
        }

        private void DropIce(int round)
        {
            foreach (var member in Scene.Snapshot().Members)
            {
                var point = new Vector3(member.Position, 0);
                Scene.NextDummy(point).CastUntargeted(Actions.冰封_黄圈, point)
                    .OnHit(hit => CheckAvoid($"冰封 · 第 {round} 批黄圈", hit));
            }
        }

        private void Stack(int index, int target)
        {
            var hit = Scene.NextDummy(Scene.ChaosP3.Pos, Scene.ChaosP3.Heading).Execute(Actions.轰击_分摊, Scene.Party[target]);
            _stackCenters[index] = hit.Center;
            CheckSoak($"轰击 · 第 {index + 1} 次分摊", hit, Enumerable.Range(target < 4 ? 0 : 4, 4).ToArray(), target);
        }

        private void CastTower(int round, Vector2 point, int[] pair)
        {
            var heading = (float)point.HeadingTo(Center);
            Scene.NextDummy(point, heading).Cast(Actions.轰隆隆跺脚_塔).OnHit(Resolve);

            void Resolve(ActionResult hit)
            {
                // 单人踩塔仍能阻止大冲击。仅在塔内无人时追加全屏伤害。
                if (hit.Hits.Count == 0)
                    Scheduler.ScheduleRelativeToNode(1.1, () => Scene.NextDummy(point, heading).Execute(Actions.大冲击), "漏塔大冲击");
                CheckSoak($"轰隆隆跺脚 · 第 {round} 塔", hit, pair);
            }
        }

        private void CheckSoak(string name, ActionResult hit, int[] expected, int? target = null)
        {
            var repeated = hit.Hits.Where(member => member.Actor.HasStatus(Statuses.魔法受伤加重))
                .Select(member => member.Slot).ToArray();
            var status = Statuses.魔法受伤加重.Duration(target.HasValue ? 2 : 3);
            foreach (var actor in hit.HitActors)
                actor.RefreshStatus(status, source: hit.Caster);

            var check = new AreaCheck(name, hit).RequireSlots(expected).ReportTo(this, target);
            if (repeated.Length > 0)
            {
                check.Rule = _ => "魔法受伤加重期间再次受击。";
                check.Failed = result => Report(result.DescribeFailure(name, expected, target)
                    .WithAttribution(repeated, "魔法受伤加重期间再次受击"), result);
            }
            else if (hit.Hits.Count > 0)
                check.FailureSeverity = MechanicFailureSeverity.Warning;
            Scene.Run(check);
        }

        private void Uplift(int index)
        {
            // 顶起在两次轰击各自的结算位置出现。两处重叠时仍各自判定一次。
            var hit = Scene.NextDummy(_stackCenters[index]).Execute(Actions.顶起_判定);
            CheckAvoid($"顶起 · 第 {index + 1} 次轰击位置", hit);
        }

        private void CheckAvoid(string name, ActionResult hit)
        {
            var check = new AreaCheck(name, hit) { FailureSeverity = MechanicFailureSeverity.Warning };
            Scene.Run(check.RequireSlots().ReportTo(this));
        }

        private void CastFreeze()
        {
            Scene.ExdeathP3.TetherTo(Scene.Statue, 0x40);
            var motion = new MotionStateCheck(Self, true, 4, duration: 0)
            {
                Name = "冰封",
                FailureSeverity = MechanicFailureSeverity.Warning
            };
            Scene.Run(motion);
            Scene.ExdeathP3.Cast(Actions.冰封_移动).OnHit(Resolve);

            void Resolve(ActionResult hit)
            {
                Scene.ExdeathP3.CancelTether();
                var player = Scene.Party[Self];
                if (motion.Result.Success || !hit.HitActors.Contains(player))
                    return;

                var status = Statuses.冻结;
                Scene.EntityManager.SetMovementLockStatus(player, status.Id, status.Seconds, 0, Scene.ExdeathP3);
                var slots = new[] { Self };
                Report(MechanicError.Rule("冰封", slots, "判定前 0.2 秒内有停顿，冻结 3 秒。").WithAttribution(slots), motion.Result);
            }
        }
    }
}
