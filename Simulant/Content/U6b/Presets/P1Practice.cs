using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace Simulant.Content.U6b.Presets
{
    [PhaseSelectionOrder(1)]
    internal sealed class P1Practice : SimPresetBase, IRerollOnRetry
    {
        public override int TerritoryId => 1122;
        public override string Name => "P1 连续练习 · 火追分摊";
        public override string Author => "PhaseLab";
        public override DateTime LastUpdated => new DateTime(2026, 12, 21);
        public override PhaseData Phase => U6b.P1;
        public override WaymarkLayout Waymarks => U6b.Waymarks;
        public override int Level => 90;
        public override Type SimLogicType => typeof(P1Logic);
        public override string Description =>
            "循环程序 → 全能之主（火追分摊）→ 双坦与两批散开。过本日志校准七人输出和减伤，自机手动，输出不足会狂暴。\n" +
            "自机手动输出、移动和转向，七名队员跟随路线。普通重开重新抽取，Shift + 重开复盘同种子（保持选项）。\n" +
            "高低优先级 H1 > MT > ST > D1 > D2 > D3 > D4 > H2。范围和路线为训练近似。无敌仅保全队不死，不免输出检查。";

        private sealed class FixedRole : ComboBoxOption<int>
        {
            private static Map<int> Roles()
            {
                var options = new Map<int>();
                for (int i = 0; i < 8; i++) options[i + 1] = P1Pairs.Roles[i];
                return options;
            }
            internal FixedRole() : base(nameof(P1Logic.PlayerSlot), "自己的职能", 1, Roles()) { }
            internal override void RestoreValue(string value)
                => base.RestoreValue(string.IsNullOrWhiteSpace(value) || value.Trim() == "0" ? "1" : value);
        }

        private static ComboBoxOption<int> Pick(string key, string label, params string[] values)
        {
            var options = new Map<int> { [0] = "随机" };
            for (int i = 0; i < values.Length; i++) options[i + 1] = values[i];
            return new ComboBoxOption<int>(key, label, 0, options);
        }

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            new FixedRole(),
            Pick(nameof(P1Logic.LoopNumber), "本人循环号", "1", "2", "3", "4"),
            Pick(nameof(P1Logic.FirstLayout), "首塔", "AB", "AC", "AD", "BC", "BD", "CD"),
            Pick(nameof(P1Logic.Missile), "本人导弹号", "1", "2", "3", "4"),
            Pick(nameof(P1Logic.Axis), "首喷轴", P1Course.Axes),
            Pick(nameof(P1Logic.Rotation), "旋向", "顺时针", "逆时针"),
            Pick(nameof(P1Logic.Red), "本人红标（非坦）", "第一批", "第二批"),
            new ComboBoxOption<int>(nameof(P1Logic.Immortal), "无敌", 0,
                new Map<int> { [0] = "关闭", [1] = "全队保命" })
        };
    }

    internal sealed partial class P1Logic : SimLogicBase
    {
        [SimOption] internal int PlayerSlot { get; set; } = 1;
        [SimOption] internal int LoopNumber { get; set; }
        [SimOption] internal int FirstLayout { get; set; }
        [SimOption] internal int Missile { get; set; }
        [SimOption] internal int Axis { get; set; }
        [SimOption] internal int Rotation { get; set; }
        [SimOption] internal int Red { get; set; }
        [SimOption] internal int Immortal { get; set; }
        private P1Course plan;
        private double origin;
        private int mistakes;
        private int Self => plan.Self;
        private static Vector2 Center => P1Loop.Center;
        private static string Role(int i) => P1Pairs.Roles[i];
        private void Note(string s) => _host.LogSim("[P1] " + s);
        private void Fail(string s)
        {
            mistakes++;
            _host.LogWarning(FormattableString.Invariant($"[P1 +{Scheduler.ElapsedSeconds - origin:F2}s] {s}"));
        }

        public P1Logic(PluginHost host, SimPresetBase preset) : base(host, preset) { }

        protected override void BuildTimeline(SimTimeline timeline)
        {
            plan = new P1Course(Random, PlayerSlot == 0 ? 1 : PlayerSlot, LoopNumber, FirstLayout, Missile, Axis, Rotation, Red);
            timeline.At(0, () => GeneratePartyMembers(Self + 1, PrepareParty), "准备 P1 队伍");
        }

        private void PrepareParty()
        {
            for (int i = 0; i < 8; i++)
            {
                if (i == Self) continue;
                var ai = Party[i];
                ai.Pos = plan.Position(i, 0);
                ai.Heading = (float)Math.Atan2(Center.X - ai.Pos.X, Center.Y - ai.Pos.Y);
                ai.ConfigureBehavior(new SimActorBehaviorOptions
                { AttackTarget = false, DelayArrival = false, IdleRadius = 0, RouteAngleDegrees = 0 });
            }
            PrepareStage();
        }

        private void StartCourse()
        {
            origin = Scheduler.ElapsedSeconds + P1Course.PullLead;
            EntityManager.SetPartyEnmity(anchor, 100, 90, 30, 30, 50, 50, 50, 50);
            StartBattle();
            FormationMarks(false);
            for (int i = 0; i < 8; i++)
            {
                if (i == Self) continue;
                int slot = i;
                Party[slot].FollowForMechanic(() => SimPosition.Ellipse(
                    P1Path.At(plan, slot, Math.Max(0, Scheduler.ElapsedSeconds - origin)), 0), origin + P1Course.Cut);
            }
            Note("自机 " + Role(Self) + "，全程手动。MT 起手朝北，其余人在场中待机。");
            var t = new SimTimeline();
            Stage(t);
            ScheduleLoop(t);
            ScheduleFire(t);
            ScheduleEnd(t);
            t.At(P1Course.Cut, () =>
            {
                if (!_battle.Cleared)
                {
                    Note("输出不足，狂暴结算。判定提示 " + mistakes + " 次。");
                    _battle.Enrage();
                }
                else anchor.StopCasting();
                FinishTimeline();
            }, "P1 输出检查");
            var pull = new SimTimeline();
            ScheduleAutos(pull, _battle.Sample);
            pull.At(P1Course.PullLead, t);
            Play(pull);
        }
    }
}
