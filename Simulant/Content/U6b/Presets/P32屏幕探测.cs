using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    /// <summary>欧米茄和三名持屏者同时探测，各自选人后向目标释放半径 7 米的波动炮。</summary>
    [PhaseSelectionOrder(3.2)]
    internal sealed class P32屏幕探测 : U6bPreset
    {
        internal enum Monitor
        {
            Random, None,
            [RandomEnum(Left, Right)]
            Either, Left, Right
        }

        public override PhaseData Phase => Scene.P3;
        public override string Name => "P3-2 屏幕探测";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 25);
        public override string Description =>
            "国服解法。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            PriorityOption(),
            AutoMarkByPriorityOption(),
            new CheckBoxOption(nameof(EqualGroups), "等概率练习组内序号", DefaultEqualGroups,
                "抽到屏幕或闲人后，使本人在该组内能排到的各个序号等概率出现。不会改变有无屏幕点名的概率。"),
            Choice(nameof(BossMonitor), "本体屏幕", Monitor.Either,
                (Monitor.Either, "随机"), 
                (Monitor.Left, "左侧屏幕"), 
                (Monitor.Right, "右侧屏幕")),
            Choice(nameof(SelfMonitor), "自身屏幕", Monitor.Random,
                (Monitor.Random, "随机"), 
                (Monitor.None, "闲人"), 
                (Monitor.Either, "随机屏幕"),
                (Monitor.Left, "左侧屏幕"), 
                (Monitor.Right, "右侧屏幕"))
        };

        internal Monitor BossMonitor { get; set; }
        internal Monitor SelfMonitor { get; set; }
        protected override double StartDelay => 3;

        // 单练跳过「严重错误」，在屏幕点名前通知 Triggernometry 初始化分组。
        protected override string TriggernometryInitLog => "U6b:P32";

        // 本体最多覆盖全队，三名持屏者各点两人。
        protected override int HelperCount => 14;

        // 按优先级给三名持屏者标锁链、五名闲人标攻击（数据源：宝宝椅触发器）。
        private static readonly MarkerType[] MonitorMarks =
        {
            MarkerType.Bind1, MarkerType.Bind2, MarkerType.Bind3,
            MarkerType.Attack1, MarkerType.Attack2, MarkerType.Attack3, MarkerType.Attack4, MarkerType.Attack5
        };

        private Monitor[] _sides;
        private int[] _screens;
        private int[] _idle;

        protected override void PrepareBosses() => Scene.PrepareP3Omega();

        /// <summary>按同点名优先级从北到南在西侧排队，首尾圆心为 (91, 91) 和 (91, 109)，相邻取点圆相切。</summary>
        internal override SimPosition InitialPartyPosition(int slot)
        {
            const float spacing = 18f / 7;
            var index = Priority[slot] - '1';
            return SimPosition.Ellipse(new Vector2(91, 91 + index * spacing), spacing / 2);
        }

        /// <summary>点名前保持开场队列，避免近战提前靠近本体。</summary>
        protected override void SetOpeningEnmity()
        {
            Scene.StartP34Combat();
            MoveAll(slot => Scene.Party[slot].Pos, Now, Now + StartDelay);
        }

        /// <summary>完整阶段沿用单练的优先级、自动标点和等概率设置，本体方向和三人点名重新抽取。</summary>
        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            Priority = options.Read(nameof(Priority), PrioHTDH);
            AutoMarkByPriority = options.Read(nameof(AutoMarkByPriority), false);
            EqualGroups = options.Read(nameof(EqualGroups), DefaultEqualGroups);
            BossMonitor = Monitor.Either.ResolveRandom(Random);
            SelfMonitor = Monitor.Random;
        }

        internal override SimTimeline BuildExercise()
        {
            var timeline = BuildMechanic();
            timeline.At(14, Complete, "屏幕探测结束");
            return timeline;
        }

        /// <summary>以探测式波动炮起读为零点，保留转场前的最后一次普攻。</summary>
        internal SimTimeline BuildMechanic()
        {
            DrawMonitors();
            var timeline = new SimTimeline();
            timeline.At(0, StartMonitors, "屏幕点名与探测式波动炮读条");
            timeline.At(0, Spread, "三名屏幕和五名闲人分散");
            // 读条显示 9.7 秒，倒计时剩 2 秒时停手，波动炮在起读后 10 秒判定。
            timeline.At(7.7, FaceMonitors, "屏幕停手转向");
            timeline.At(11, () => ClearPriorityMarks(MonitorMarks), "清除屏幕分组标记");
            timeline.At(13.1, AutoAttackP3, "欧米茄普攻");
            return timeline;
        }

        /// <summary>先分三名屏幕和五名闲人，各组按优先级排序。持屏者各自独立抽左右。</summary>
        private void DrawMonitors()
        {
            var pool = new[]
            {
                Monitor.Either, Monitor.Either, Monitor.Either,
                Monitor.None, Monitor.None, Monitor.None, Monitor.None, Monitor.None
            };
            var order = AllSlots.OrderBy(slot => Priority[slot]).ToArray();
            _sides = AssignmentRandom.EqualDraw(pool, Random, Self,
                side => SelfMonitor == Monitor.Random || (side == Monitor.None) == (SelfMonitor == Monitor.None),
                EqualGroups ? order : null);
            _screens = order.Where(slot => _sides[slot] != Monitor.None).ToArray();
            _idle = order.Where(slot => _sides[slot] == Monitor.None).ToArray();
            foreach (var slot in _screens)
            {
                var side = slot == Self && SelfMonitor != Monitor.Random ? SelfMonitor : Monitor.Either;
                _sides[slot] = side.ResolveRandom(Random);
            }
        }

        /// <summary>持屏者的左右以自身面向为准，状态没有倒计时。</summary>
        private StatusDef ScreenStatus(int slot)
            => _sides[slot] == Monitor.Right ? Statuses.探测式波动炮_右 : Statuses.探测式波动炮_左;

        /// <summary>三条无来源的屏幕状态先于本体读条出现。本体固定面北，右屏扫东，左屏扫西。</summary>
        private void StartMonitors()
        {
            foreach (var slot in _screens)
                Scene.Party[slot].SetStatus(ScreenStatus(slot));

            var boss = Scene.OmegaP34;
            boss.ActorMove(boss.Pos3D, πf, 0);
            var action = BossMonitor == Monitor.Right ? Actions.探测式波动炮_右 : Actions.探测式波动炮_左;
            boss.Cast(action, heading: πf).OnHit(ResolveMonitors);
            MarkByPriority(_screens.Concat(_idle), MonitorMarks);
        }

        /// <summary>按场中相对坐标分散。两套站位中，2、3 号屏幕都在西侧。</summary>
        private void Spread()
        {
            // 在宝宝椅点位附近调整中心，给屏幕转向和 7 米伤害圈留出余量。
            var east = BossMonitor == Monitor.Right;
            var x = east ? -1.4f : 1.4f;
            Move(_screens[0], east ? Spot(-7.5f, -17) : Spot(6.75f, -17.4f), (2.7, 7.2), 10.5);
            Move(_screens[1], Spot(-11, -6.25f), (2.7, 7.2), 10.5);
            Move(_screens[2], Spot(east ? -12.4f : -10.36f, 6.25f), (2.7, 7.2), 10.5);

            // 本体左屏时二、三号闲人的中心只相距 9 米，收窄东西偏移。五号闲人沿南侧场边横向散开。
            Move(_idle[0], Spot(x, -9.5f), (3.8, 8.8), 10.5);
            Move(_idle[1], east ? Spot(6, 0) : Spot(10, 0, 1), (3.8, 8.8), 10.5);
            Move(_idle[2], Spot(19, 0, 0.9f), (3.8, 8.8), 10.5);
            Move(_idle[3], Spot(x, 9.5f), (3.8, 8.8), 10.5);
            Move(_idle[4], Spot(x, 19, 0.85f, π / 2), (3.8, 8.8), 10.5);

            SimPosition Spot(float dx, float dy, float? semiMinor = null, double heading = π)
                => SimPosition.Ellipse(Center + new Vector2(dx, dy), 1.2f, semiMinor, heading);
        }

        /// <summary>一号屏幕朝本体未扫的一侧探测，二号扫北、三号扫南。锁定前暂停自动攻击以保持面向。</summary>
        private void FaceMonitors()
        {
            for (var i = 0; i < _screens.Length; i++)
            {
                var slot = _screens[i];
                if (slot == Self)
                    continue;

                float heading;
                if (i == 0)
                    heading = _sides[slot] == BossMonitor ? 0 : πf;
                else
                {
                    var north = i == 1;
                    var right = _sides[slot] == Monitor.Right;
                    heading = right == north ? -πf / 2 : πf / 2;
                }

                var offset = (MovementRandom.NextDouble() * 2 - 1) * 3.Deg();
                var actor = Scene.Party[slot];
                actor.SuspendBehavior(2.6);
                actor.ActorMove(actor.Pos3D, (float)NormalizeRad(heading + offset), 0);
            }
        }

        /// <summary>读条结算时按实际位置与面向选人。各屏幕独立选取，同一人可以被不同屏幕重复点名。</summary>
        private void ResolveMonitors(ActionResult cast)
        {
            探测式波动炮.Scan(this, cast.Caster, cast.Center, cast.Heading, BossMonitor == Monitor.Right);
            foreach (var slot in _screens)
            {
                var holder = Scene.Party[slot];
                探测式波动炮.Scan(this, holder, holder.JudgementPosition, holder.JudgementHeading, _sides[slot] == Monitor.Right);
                holder.RemoveStatus(ScreenStatus(slot));
            }
        }
    }
}
