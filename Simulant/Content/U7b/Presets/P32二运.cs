using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.EntityDefs;
using Simulant.Core.Environment;
using Simulant.Content.U7b.Mechanics;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(3.2)]
    internal sealed partial class P32二运 : U7bPreset
    {
        internal enum Target
        {
            Random, FirstMud, FirstClean, SecondMud, SecondClean, Third
        }

        internal enum HoleSort
        {
            HolesClockwise, HolesCounterclockwise,
            BossClockwise, BossCounterclockwise,
            NorthClockwise, NorthCounterclockwise
        }

        private const string DefaultPriority = "12783456";

        public override string Name => "P3-2 二运";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 31);
        public override PhaseData Phase => Scene.P34;
        public override string Description =>
            "黑洞固定只接单线；拉线不得远离场中。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            ThunderOption(nameof(Thunder3), 3, ThunderOrder.MTST),
            ThunderOption(nameof(Thunder4), 4, ThunderOrder.STST),
            ThunderOption(nameof(Thunder5), 5, ThunderOrder.MTST),
            Choice(nameof(Priority), "每组点名内分配 1-3 的方式", DefaultPriority,
                "固定式将污泥排在组内最后。使用优先级时，污泥也按职能参与排序。",
                ("123", "固定式（1 无污泥 TH，2 无污泥 D，3 污泥）"),
                ("213", "固定式（1 无污泥 D，2 无污泥 TH，3 污泥）"),
                ("12345678", "优先级 MT > ST > H12 > D1-4"),
                ("21345678", "优先级 ST > MT > H12 > D1-4"),
                (DefaultPriority, "优先级 MT > ST > D1-4 > H12（国服）"),
                ("21783456", "优先级 ST > MT > D1-4 > H12"),
                ("34125678", "优先级 H12 > MT > ST > D1-4"),
                ("43125678", "优先级 H12 > ST > MT > D1-4"),
                ("78123456", "优先级 H12 > D1-4 > MT > ST"),
                ("87123456", "优先级 H12 > D1-4 > ST > MT"),
                ("78561234", "优先级 D1-4 > H12 > MT > ST"),
                ("87561234", "优先级 D1-4 > H12 > ST > MT"),
                ("78654321", "优先级 D4-1 > H21 > MT > ST"),
                ("87654321", "优先级 D4-1 > H21 > ST > MT")),
            Choice(nameof(HoleOrder), "1-3 号分配黑洞的顺序", HoleSort.BossClockwise,
                "有初始连线的黑洞优先。面向三个黑洞时从缺口起数，场外凯夫卡方向取凯夫卡背后。",
                (HoleSort.HolesClockwise, "面向三个黑洞顺时针"),
                (HoleSort.HolesCounterclockwise, "面向三个黑洞逆时针"),
                (HoleSort.BossClockwise, "场外凯夫卡开始顺时针"),
                (HoleSort.BossCounterclockwise, "场外凯夫卡开始逆时针"),
                (HoleSort.NorthClockwise, "正北开始顺时针"),
                (HoleSort.NorthCounterclockwise, "正北开始逆时针")),
            new CheckBoxOption(nameof(AutoMarkByPriority), "为全队标点", false,
                "机制处理与标点完全按照解法优先级，不需标点也可处理全流程"),
            Choice(nameof(SelfTarget), "自身点名", Target.Random,
                "一、二组各有一人带泥土，合计一名治疗、一名输出。接线编号按所选优先级分配。",
                (Target.Random, "随机"),
                (Target.FirstMud, "一组有泥土"), (Target.FirstClean, "一组无泥土"),
                (Target.SecondMud, "二组有泥土"), (Target.SecondClean, "二组无泥土"),
                (Target.Third, "三组"))
        };

        public ThunderOrder Thunder3 { get; set; } = ThunderOrder.MTST;
        public ThunderOrder Thunder4 { get; set; } = ThunderOrder.STST;
        public ThunderOrder Thunder5 { get; set; } = ThunderOrder.MTST;
        public string Priority { get; set; } = DefaultPriority;
        public HoleSort HoleOrder { get; set; } = HoleSort.BossClockwise;
        public bool AutoMarkByPriority { get; set; }
        public Target SelfTarget { get; set; }

        protected override int HelperCount => 12;
        protected override double StartDelay => 4;
        protected override string FormatFailure(MechanicError error) => TimedFailure("二运", error);

        private int _initialDir8;

        internal int StompNorthDir8 => (_kefkaDir8[4] + 4) % 8;

        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            Thunder3 = options.Read(nameof(Thunder3), Thunder3);
            Thunder4 = options.Read(nameof(Thunder4), Thunder4);
            Thunder5 = options.Read(nameof(Thunder5), Thunder5);
            Priority = options.Read(nameof(Priority), Priority);
            HoleOrder = options.Read(nameof(HoleOrder), HoleOrder);
            AutoMarkByPriority = options.Read(nameof(AutoMarkByPriority), AutoMarkByPriority);
        }

        protected override void OnStart()
        {
            if (Self < 2 && (SelfTarget == Target.FirstMud || SelfTarget == Target.SecondMud))
                throw new InvalidOperationException("坦克不会被点名泥土，请将「自身点名」改为随机 / 一组无泥土 / 二组无泥土 / 三组。");

            _initialDir8 = Random.Next(8);
            var heading = (float)NormalizeRad(StepToRad(_initialDir8, 8));
            Scene.PrepareDuelBosses(Opening(-1, -12.1f), Opening(4.3f, -10.4f), heading);
            PositionParty(InitialPosition, Opening(0, -12));
            StartCombat(Engage, BeginExercise);
        }

        private void Engage()
        {
            // 一运结束时已完成幻化。单练只补状态，避免放大登场时再次播放变身的隐去动作。
            Scene.KefkaP3.SetFormStatus(Npcs.凯夫卡_放大);
            Scene.KefkaP3.PlayTimeline(7737);
            ShowDuelBosses();
            EngageDuelBosses();
        }

        private Vector2 Opening(float x, float y) => Center + new Vector2(x, y).RotateDir(_initialDir8, 8);

        private SimPosition InitialPosition(int slot)
        {
            if (slot < 2)
                return SimPosition.Ellipse(slot == 0 ? Opening(4, -8) : Opening(-3, -10), 1);
            return SimPosition.Ellipse(Array.IndexOf(DuelAlphaSlots, slot) >= 0 ? Opening(-4, -8) : Opening(6, -5), 1.5f);
        }

        private void BeginExercise()
        {
            BeginTimeline();
            var timeline = BuildMechanic();
            timeline.At(0, () => MoveAll(InitialPosition, (1, 2.4), 7.35), "按决战分组");
            timeline.At(150.13, PrepareStomp());
            timeline.At(150.95, Complete, "二运结束");
            PlayFromOrigin(timeline);
        }

        internal SimTimeline BuildMechanic()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () => Scene.ChaosP3.Cast(Actions.决战_卡).OnHit(AssignDuelGroups), "决战 α");
            timeline.At(0.07, () => Scene.ExdeathP3.Cast(Actions.决战_艾), "决战 β");
            timeline.At(6.99, () => Scene.KefkaP3.ActorSetPos(new Vector3(100, 90, 0), 0), "凯夫卡移到北侧");
            timeline.At(7.07, () => Scene.KefkaP3.PlayTimeline(7747), "凯夫卡出现");
            timeline.At(9.09, () => ShowDialogue(0x1A, Scene.KefkaP3), "放大对白");
            timeline.At(9.16, () => Scene.KefkaP3.Cast(Actions.放大), "放大");
            timeline.At(17.18, () => ShowDialogue(0x1B, Scene.KefkaP3), "凯夫卡登场对白");
            timeline.At(32.58, () => ShowDialogue(0x1C, Scene.KefkaP3), "耳光对白");
            timeline.At(88.21, () => ShowDialogue(0x1D, Scene.KefkaP3), "本色出演对白");

            AddThunder(timeline, 3, 7.31, 7.35, Thunder3);
            timeline.At(15.55, () => MoveAll(SimPosition.Ellipse(Center, 3), (18.2, 19.45), 27.7), "地震回中");
            timeline.At(19.55, () =>
            {
                // ST 穿过场心再走到对面，卡奥斯在地震动画锁结束后追至场中。
                var pull = Center + Polar(8.5, Scene.ChaosP3.Pos.HeadingTo(Center));
                Move(1, SimPosition.Ellipse(pull, 0.75f), (21.7, 22.8), 24.5, straight: true);
            }, "ST 拉卡奥斯回中");
            timeline.At(24.5, () => Move(1, SimPosition.Ellipse(Center, 3), (26, 27.5), 27.7), "ST 回中");
            AddThunder(timeline, 4, 48.67, 50.55, Thunder4);
            AddThunder(timeline, 5, 89.81, 90.40, Thunder5);
            BuildSoil(timeline);
            BuildMagic(timeline);
            BuildHoles(timeline);
            BuildHoleMovement(timeline);
            foreach (var at in new[] { 43.49, 109.97 })
            {
                timeline.At(at, () => Scene.ChaosP3.Execute(Actions.以太连接_卡), "卡奥斯以太连接");
                timeline.At(at, () => Scene.ExdeathP3.Execute(Actions.以太连接_艾), "艾克斯迪司以太连接");
            }
            foreach (var at in new[] { 4.89, 7.90, 10.87, 23.25, 26.25, 29.29, 32.35, 35.31, 38.38, 41.33, 44.38,
                47.42, 50.48, 53.41, 56.48, 64.47, 67.48, 70.50, 91.78, 94.81, 97.78, 100.85, 103.87, 136.24 })
                timeline.At(at, () => Scene.ChaosP3.Execute(Actions.AutoAttack_通用, Scene.ChaosP3.GetPartyEnmityOrder()[0]), "卡奥斯普攻");
            foreach (var at in new[] { 5.04, 23.25, 26.25, 29.29, 32.35, 38.38, 41.33, 44.38, 47.42, 57.48, 60.50,
                63.46, 66.54, 69.53, 87.72, 95.72, 98.71, 101.77, 104.77, 133.22, 136.24 })
                timeline.At(at, () => Scene.ExdeathP3.Execute(Actions.AutoAttack_艾, Scene.ExdeathP3.GetPartyEnmityOrder()[0]), "艾克斯迪司普攻");
            return timeline;
        }

        private void AddThunder(SimTimeline timeline, int round, double castAt, double moveAt, ThunderOrder order)
        {
            var (first, second) = ThunderTanks(order);
            timeline.At(castAt, 暴雷.Build(this, Scene.ExdeathP3, round, first, second));
            var hold = castAt + (first == second ? 8.2 : 暴雷.FirstHit);
            Vector2 bait = default;
            timeline.At(round == 4 ? castAt : moveAt, PrepareTank, $"第 {round} 轮暴雷首发就位");
            timeline.At(moveAt, PrepareOthers, $"第 {round} 轮暴雷避让");
            if (first != second)
                timeline.At(castAt + 暴雷.FirstHit, () => SwapThunder(first, second, castAt), "暴雷换人");
            else
                InvulnerableThunder(timeline, first, castAt);

            void PrepareTank()
            {
                if (first == Self)
                    return;

                bait = SimPosition.Ellipse(Scene.ExdeathP3.Pos, 1).Sample(MovementRandom);
                // 第四轮起读时 1、2 号仍在引线。引导圈距中 6.5 米、半径 0.5 米时，激光边缘距中至少 2.89 米。
                if (round == 4 && (first == _order[0] || first == _order[1] || Vector2.Distance(bait, Center) > 2.8f))
                    Scheduler.ScheduleRelativeToNode(moveAt - castAt, Enter, "黑洞结束后暴雷首发就位");
                else
                    Enter();

                void Enter() => Move(first, bait, castAt + 4.6, hold, urgent: true);
            }

            void PrepareOthers()
            {
                var center = Scene.ExdeathP3.Pos;
                var arrival = (castAt + 3.75, castAt + 4.6);
                foreach (var slot in AllSlots)
                {
                    if (slot == first)
                        continue;
                    // 第五轮从直条外侧收回，ST 在艾靠近场中的一侧待机，避免带着卡继续向外跑。
                    if (round == 5 && slot == 1)
                    {
                        var inside = center + Polar(7, center.HeadingTo(Center));
                        Move(slot, SimPosition.Ellipse(inside, 0.75f), (92.1, 92.8), hold, straight: true);
                        continue;
                    }
                    var point = Scene.Party[slot].Pos;
                    SimPosition safe;
                    if (first == second)
                        safe = first == Self ? point : DodgeThunder(point, bait, 5.5f);
                    else if (slot == second && Vector2.Distance(point, center) > 8.5f)
                        safe = SimPosition.Ellipse(center + Polar(7.5, center.HeadingTo(point)), 1);
                    else
                        safe = DodgeThunder(point, center, 6);
                    Move(slot, safe, arrival, hold, straight: true);
                }
            }
        }
    }
}
