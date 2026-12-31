using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.EntityDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Core.Environment;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Simulation;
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
    /// <summary>从德尔塔潜能量起读开始，至第一次远近世界后最后一组近线断开。</summary>
    [PhaseSelectionOrder(5.1)]
    internal sealed partial class P51一运 : P5DynamisPresetBase
    {
        internal enum Side
        {
            [RandomEnum(Left, Right)]
            Random,
            Left,
            Right
        }

        internal enum Target
        {
            Random,
            Self,
            Other
        }

        public override string Name => "P5-1 一运（德尔塔）";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 31);
        public override string Description =>
            "国服野队解法，按头标分工。为确保可练习全部情况，远近世界点名全随机，无优先级。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice<MarkerType?>(nameof(InitialMark), "初始点名", null,
                (null, "随机"),
                (MarkerType.Attack1, "攻击 1（近线）"), 
                (MarkerType.Attack2, "攻击 2（近线）"),
                (MarkerType.Attack3, "攻击 3（近线）"), 
                (MarkerType.Attack4, "攻击 4（近线）"),
                (MarkerType.Bind1, "锁链 1（远世界）"), 
                (MarkerType.Bind2, "锁链 2（近世界）"),
                (MarkerType.Stop1, "禁止 1（远世界同线）"), 
                (MarkerType.Stop2, "禁止 2（近世界同线）")),
            Choice(nameof(ShieldTarget), "自身引导盾连击时", Target.Random,
                (Target.Random, "随机"),
                (Target.Self, "点名自己"),
                (Target.Other, "不点自己")),
            Choice(nameof(ScreenTarget), "自身为远线组时的屏幕探测", Target.Random,
                (Target.Random, "随机"),
                (Target.Self, "点名自己"),
                (Target.Other, "不点自己")),
            Choice(nameof(Monitor), "本体屏幕", Side.Random,
                (Side.Random, "随机"), 
                (Side.Left, "左"), 
                (Side.Right, "右")),
            Choice(nameof(Sweep), "回旋式波动炮", Side.Random,
                (Side.Random, "随机"), 
                (Side.Left, "左"), 
                (Side.Right, "右"))
        };

        internal MarkerType? InitialMark { get; set; }
        internal Target ShieldTarget { get; set; }
        internal Target ScreenTarget { get; set; }
        internal Side Monitor { get; set; }
        internal Side Sweep { get; set; }
        protected override int Operation => 1;
        protected override double EndAt => 64;
        protected override int HelperCount => 12;

        // 发线顺序为近世界组、远世界组、两组绿线。每对先发起端、后接收端，合拳沿用这个顺序。
        private static readonly MarkerType[] LineMarks =
        {
            MarkerType.Bind2, MarkerType.Stop2, MarkerType.Bind1, MarkerType.Stop1,
            MarkerType.Attack1, MarkerType.Attack2, MarkerType.Attack3, MarkerType.Attack4
        };
        private int[] _lineSlots;
        // 走位顺序为蓝线远世界组、近世界组、绿线内组、外组。
        private int[] _order;
        private uint _eyeSlot;
        private double _east;
        private SimActor _head;
        private SimActor _eye;
        private SimActor _clone;
        private int _screen;
        private bool _screenRight;
        private int _shield;

        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            Monitor = Side.Random.ResolveRandom(Random);
            Sweep = Side.Random.ResolveRandom(Random);
        }

        internal override SimTimeline BuildMechanic()
        {
            var timeline = base.BuildMechanic();
            DrawGroups();
            timeline.At(0.25, SpawnClones, "生成两侧欧米茄");
            timeline.At(8.05, StartDelta, "眼睛、远近世界和四组连线");
            timeline.At(15.3, () => _clone.Execute(Actions.生成外设), "生成外设");
            timeline.At(16.2, SpawnFists, "八人脚下生成隐藏的火箭飞拳");
            timeline.At(18.35, () => _head.Execute(Actions.手臂归档), "手臂归档");
            timeline.At(21.35, SpawnArms, "六手出现");
            timeline.At(23.4, MarkTurns, "六手旋转方向");
            timeline.At(24.05, () => Scene.PlayMapEffect(_eyeSlot, 0x80), "光学射线预兆");
            timeline.At(26.3, ShowShield, "欧米茄 M 盾形态回中");
            timeline.At(26.8, () => Scene.PlayMapEffect(_eyeSlot, 0x1000, 1), "光学射线发射");
            timeline.At(26.9, () => 光学射线F.Cast(this, _eye), "光学射线 F");
            timeline.At(28.25, LockFists, "飞拳锁定落点并配色");
            timeline.At(28.5, StartMonitor, "一运屏幕与探测式波动炮");
            timeline.At(28.5, () => OmegaMF.ShieldCombo(this, Scene.OmegaM, _order.Take(4), ShieldBash,
                slots => PickTarget(slots, ShieldTarget)), "盾连击 S 读条");
            timeline.At(33.25, HideFists, "回收火箭飞拳");
            timeline.At(33.7, AimArms, "六手锁定最近的队员");
            timeline.At(39.7, HideArms, "六手退场");
            BuildSweep(timeline);
            timeline.At(41.6, HideHead, "欧米茄本体退场");
            timeline.At(41.75, () => Scene.PlayMapEffect(_eyeSlot, 8), "眼睛消失");
            timeline.At(41.8, () => Scene.OmegaM.PlayTimeline(7737), "欧米茄 M 退场");
            timeline.At(51.95, ReturnMale, "欧米茄 M 回场");
            timeline.At(52.15, FirstWorld, "第一次远近世界");
            timeline.At(54.6, HideClone, "欧米茄分身退场");
            timeline.At(55.1, ClearEnergyGroup, "清除一运标点");
            timeline.At(56.15, RestoreMale, "欧米茄 M 恢复可选中");
            BuildMovement(timeline);
            return timeline;
        }

        private void DrawGroups()
        {
            var eyeDir4 = Random.Next(4);
            _eyeSlot = (uint)(1 + 2 * eyeDir4);
            _east = π / 2 - eyeDir4 * π / 2;
            _lineSlots = Random.Shuffled(AllSlots);
            if (InitialMark.HasValue)
            {
                var current = Array.IndexOf(_lineSlots, Self);
                var target = Array.IndexOf(LineMarks, InitialMark.Value);
                (_lineSlots[current], _lineSlots[target]) = (_lineSlots[target], _lineSlots[current]);
            }
            _order = new[]
            {
                _lineSlots[2], _lineSlots[3], _lineSlots[0], _lineSlots[1],
                _lineSlots[4], _lineSlots[5], _lineSlots[6], _lineSlots[7]
            };
            _screen = PickTarget(_order.Take(4).ToArray(), ScreenTarget);
            _screenRight = Random.Next(2) == 0;
            DrawFistColors();
        }

        private int PickTarget(int[] slots, Target target)
        {
            if (target == Target.Self && slots.Contains(Self))
                return Self;
            if (target == Target.Other)
                slots = slots.Where(slot => slot != Self).ToArray();
            return slots[Random.Next(slots.Length)];
        }

        private Vector2 Point(double x, double y) => Center + Polar(x, _east) + Polar(y, _east - π / 2);

        private void SpawnClones()
        {
            var eye = Npcs.光学单元.At(Point(0, -45), (float)NormalizeRad(_east - π / 2));
            Scene.EntityManager.SpawnNetworkBNpc(eye, actor => _eye = actor);
            var clone = Npcs.欧米茄分身.At(Point(-20, 0), (float)_east);
            clone.AnimationState = 16;
            Scene.EntityManager.SpawnNetworkBNpc(clone, actor => _clone = actor);
            var head = Npcs.欧米茄本体.At(Point(20, 0), (float)NormalizeRad(_east + π));
            Scene.EntityManager.SpawnNetworkBNpc(head, actor => _head = actor);
        }

        private void StartDelta()
        {
            for (var i = 0; i < 8; i += 2)
                AssignTether(i);
            Scene.OmegaM.SetTargetable(false);
            Scene.OmegaM.PlayTimeline(7737);
            _head.PlayTimeline(7747);
            _clone.PlayTimeline(7747);
            Scene.PlayMapEffect(_eyeSlot, 2);
            MarkEnergyGroup(SwapLineAndMarkerOrder(_order));
        }

        // 走位按两根蓝线分组（锁 1、禁 1、锁 2、禁 2），打标按同类头标分组。读回时做同一次交换。
        private static int[] SwapLineAndMarkerOrder(int[] slots)
            => new[] { slots[0], slots[2], slots[1], slots[3], slots[4], slots[5], slots[6], slots[7] };

        private void ShowShield()
        {
            Scene.OmegaM.ActorSetPos(new Vector3(Center, 0), 0);
            OmegaMF.DrawWeapon(Scene.OmegaM);
            Scene.OmegaM.PlayTimeline(7747);
        }

        /// <summary>两块屏幕分别读取持有者的判定位置与面向，绿线两组各出一人引导每块屏幕。</summary>
        private void StartMonitor()
        {
            var holder = Scene.Party[_screen];
            var status = _screenRight ? Statuses.探测式波动炮_右 : Statuses.探测式波动炮_左;
            holder.SetStatus(status);
            var right = Monitor == Side.Right;
            var action = right ? Actions.探测式波动炮_P5右 : Actions.探测式波动炮_P5左;
            _head.Cast(action, heading: (float)NormalizeRad(_east + π)).OnHit(Scan);

            void Scan(ActionResult hit)
            {
                var (bossTargets, playerTargets) = MonitorTargets();
                探测式波动炮.Scan(this, _head, hit.Center, hit.Heading, right, bossTargets);
                探测式波动炮.Scan(this, holder, holder.JudgementPosition, holder.JudgementHeading, _screenRight, playerTargets);
                holder.RemoveStatus(status);
            }
        }

        private void HideHead()
        {
            _head.PlayTimeline(7737);
            _head.Despawn(2.2);
            _eye.Despawn();
        }

        private void ReturnMale()
        {
            Scene.OmegaM.ActorSetPos(new Vector3(Center, 0), πf);
            Scene.OmegaM.SetModelAttributes(50);
            Scene.OmegaM.SetModelState(0);
            Scene.OmegaM.PlayTimeline(7747);
        }

        // 改标只改变接传的人。首发仍点两根蓝线各自的发起端。
        private void FirstWorld()
            => 远近世界.Resolve(this, _lineSlots[0], _lineSlots[2], _order[6], _order[7], _order[4], _order[5]);

        private void HideClone()
        {
            _clone.PlayTimeline(7737);
            _clone.Despawn(2.35);
        }

        private void RestoreMale()
        {
            Scene.OmegaM.SetTargetable(true);
            Scene.OmegaM.FollowTopEnmity = EnmityFollowMode.FacingOnly;
        }

        /// <summary>四对线同时预告 18 秒。实线激活后，远线有 12 秒拉开，近线有 36 秒靠近。</summary>
        private void AssignTether(int index)
        {
            var near = index >= 4;
            var smell = near ? Statuses.代码异味_近P5 : Statuses.代码异味_远P5;
            var regression = near ? Statuses.回归方程_近P5 : Statuses.回归方程_远P5;
            var first = Scene.Party[_lineSlots[index]];
            var second = Scene.Party[_lineSlots[index + 1]];
            first.SetStatus(smell);
            second.SetStatus(smell.OnExpire(_ =>
                回归方程.Activate(this, first.GetTether(), regression, near ? "德尔塔／近线" : "德尔塔／远线", "探测式波动炮或远近世界")));
            first.TetherTo(second, near ? 200u : 201u);
            if (!near)
                first.SetStatus((index == 0 ? Statuses.你好近处世界 : Statuses.你好远处世界).Duration(44));
        }
    }
}
