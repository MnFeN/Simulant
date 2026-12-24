using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Presets.P4Wave;

namespace Simulant.Content.U6b.Presets
{
    [PhaseSelectionOrder(4)]
    internal sealed class P4练习 : SimPresetBase, IRerollOnRetry
    {
        public override int TerritoryId => 1122;
        public override string Name => "P4 波动炮与蓝屏";
        public override string Author => "Simulant / P4 练习";
        public override DateTime LastUpdated => new DateTime(2026, 12, 21);
        public override PhaseData Phase => U6b.P4;
        public override WaymarkLayout Waymarks => U6b.Waymarks;
        public override int Level => 90;
        public override Type SimLogicType => typeof(P4Logic);
        public override string Description =>
            "整段约 64 秒。自机手动，七名队友按抽签移动。随机重开；同选项下 Shift 点主面板重开复盘。\n" +
            "以南为 0°，向西/东依次为 D1/D2 45°、H1/H2 67.5°、D3/D4 90°、MT/ST 112.5°。约 14 米分散。\n" +
            "每次八线后，离开旧线去南偏西/东 22.5° 四人分摊。黄色分摊箭头跟随两名点名者反复显示。两人同侧时，较靠南的点名者与对面近战互换。下轮回原位。\n" +
            "第二次八线后向内穿过已炸的环；第三次分摊后等第二圈炸完再进。蓝屏全员结算，不考核伤害。\n" +
            "按六场记录校时，换位优先级、分摊图标出现时机和范围是练习假设。";

        // The phase preset normally starts with slot 14 already set. Play its actual transition here.
        public override IReadOnlyList<ushort?> InitialMapEffects => Phase.MapEffectFlags
            .Select((value, i) => i == 0x14 ? (ushort?)4 : value).ToArray();

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            new PracticeRoleOption(nameof(P4Logic.PlayerSlot)),
            new ComboBoxOption<int>(nameof(P4Logic.Hints), "走位提示", 1, new Map<int>
            {
                [1] = "提示换位与进圈", [0] = "仅报点名与判定"
            })
        };
    }

    internal sealed partial class P4Logic : SimLogicBase
    {
        [SimOption] internal int PlayerSlot { get; set; }
        [SimOption] internal int Hints { get; set; } = 1;
        private P4Plan _plan;
        private int Self => _plan.Self;
        private SimActor _source;
        // Separate actors for pending replay casts, instantaneous beams and concentric pulses.
        private readonly SimActor[] _emitters = new SimActor[17];
        private SimActor Ring => _emitters[16];
        private static readonly Vector3 Origin = new Vector3(Center, 0);
        private readonly Vector2[] _locked = new Vector2[8];
        // Lockon 0x0210：一秒版直线分摊箭头，分别绑定发射者和点名者。
        private const string StackIcon = "vfx/lockon/eff/share_laser_1sec_0t.avfx";
        private const int StackPulses = 5;
        private double _start;
        private int _errors;
        private bool _echoUnavailable;

        public P4Logic(PluginHost host, SimPresetBase preset) : base(host, preset) { }

        protected override void BuildTimeline(SimTimeline timeline)
        {
            _plan = new P4Plan(PlayerSlot, Random);
            timeline.At(0, () => GeneratePartyMembers(Self + 1, PrepareParty), "P4 小队就绪");
        }

        private void PrepareParty()
        {
            foreach (int s in Slots)
            {
                if (s == Self) continue;
                Party[s].Pos = Regroup(s);
                Party[s].Heading = Heading(Center - Party[s].Pos);
                Party[s].ConfigureBehavior(new SimActorBehaviorOptions
                {
                    AttackTarget = false, DelayArrival = false, IdleRadius = 0, RouteAngleDegrees = 0
                });
            }
            var ready = WhenAllActorsReady(1 + _emitters.Length, () => Scheduler.ScheduleAfter(.3, Begin, "开始 P4"));
            EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 15717, BNpcNameId = 7636, Level = 90, Pos = Origin,
                Heading = (float)Math.PI, Targetable = false, EnemyListVisibility = true
            }, actor => { actor.FollowTopEnmity = EnmityFollowMode.Disabled; _source = actor; ready(); });
            SpawnHelpers(_emitters, Origin, ready);
        }

        private void Begin()
        {
            _start = Scheduler.ElapsedSeconds;
            var t = new SimTimeline();
            t.At(0, () =>
            {
                Note($"你是 {Roles[Self]}，面向场中，以南为零度，分散在南偏{Lane(Self)}，距中心约 14 米。自机手动。");
                Cue(0x7B47);
            }, "转场开始");
            t.At(MapOn, () => PlayMapEffect(0x14, 2, 1), "P4 场地开启");
            t.At(Targetable, () =>
            {
                _source.SetTargetable(true);
                Cue(0x7B7A);
                MoveAll(s => LanePos(s), Lock[0] - .5);
            }, "首领可选中，队友八方就位");
            t.At(Ready, () => Cue(0x7B46), "转场结束");
            t.At(Cast, () =>
            {
                _source.Cast(0x7B81u, target: _source, castTime: 4.7f, executeOnFinish: false);
                Hint("第一轮：分散到" + Lane(Self) + "，保持到八线结算。");
            }, "波动炮读条");
            t.At(CastEnd, () => Cue(0x7B81), "波动炮读条结束");
            t.At(26.670, () => Cue(0x7F16), "第一次分摊前信号");
            t.At(31.795, () => Cue(0x7F16), "第二次分散信号");
            t.At(36.920, () => Cue(0x7B82), "第二次分摊前信号");
            t.At(42.041, () => Cue(0x7B83), "第三次分散信号");
            t.At(47.157, () => Cue(0x7B84), "第三次分摊前信号");
            foreach (var round in _plan.Rounds) AddRound(t, round);
            AddRapid(t, 0);
            AddRapid(t, 1);
            t.At(BlueCast, () =>
            {
                _source.Cast(0x7B7Bu, target: _source, castTime: 7.7f, executeOnFinish: false);
                MoveAll(Regroup, BlueEnd - .5);
                Note("蓝屏读条：留在场内，全员结算，不判输出或减伤。");
            }, "蓝屏读条");
            t.At(BlueEnd, () => { Cue(0x7B7B); _source.SetTargetable(false); }, "蓝屏主读条结束");
            t.At(BlueSecond, () => Ring.Cast(0x7B7Cu, target: Ring, castTime: .7f, executeOnFinish: false), "蓝屏短读条");
            t.At(BlueHit, ResolveBlue, "蓝屏八人结算");
            t.At(MapOff, () =>
            {
                PlayMapEffect(0x14, 8, 4);
                Note($"全段完成：{_errors} 个判定节点有误。练习结束。");
            }, "关闭 P4 场地");
            t.At(MapOff + .4, FinishTimeline, "回收 P4 小队");
            Play(t);
        }

        private void AddRound(SimTimeline t, P4Round round)
        {
            int i = round.Index;
            t.At(Lock[i], () => LockLines(round), $"{i + 1} 轮八线锁向");
            t.At(Spread[i], () => ResolveSpread(round), $"{i + 1} 轮八线判定");
            double mark = Spread[i] + .06;
            t.At(mark, () =>
            {
                ShowTargets(round);
                if (i == 1) MoveAll(s => Polar(round.StackSide(s), 1, 9.8f), Repeat[i] - .45);
                else MoveAll(round.StackPos, Repeat[i] - .4);
            }, $"{i + 1} 轮分摊点名及换位");
            // 只重复短箭头，不重复报点、换位或结算。最后一拍从命中前一秒开始。
            double interval = (Stack[i] - mark - 1) / (StackPulses - 1);
            t.Repeat(mark, interval, StackPulses, _ =>
            {
                ShowStackIcon(round.First);
                ShowStackIcon(round.Second);
            }, $"{i + 1} 轮分摊箭头");
            // 仅同步瞬发源朝向，旧线仍按锁定方向回放。
            for (double at = mark; at < Stack[i]; at += .1)
                t.At(at, () => TrackStack(round), $"{i + 1} 轮分摊瞄准");
            if (i == 1)
                t.At(Rapid[0, 2] + .08, () => MoveAll(round.StackPos, Repeat[i] - .35), "第三圈后向分摊线归位");
            t.At(Repeat[i], () => ResolveRepeat(round), $"{i + 1} 轮旧线回放");
            t.At(Stack[i], () => ResolveStack(round), $"{i + 1} 轮双线分摊");
            if (i < 2)
            {
                t.At(Stack[i] + .06, () =>
                {
                    MoveAll(s => LanePos(s), Lock[i + 1] - .35, round.ReturnVia);
                    Hint($"回原分散位 {Lane(Self)}，外圈约 14 米。" + (i == 0 ? "第二轮八线后立即向内。" : "第三轮分摊后不要抢进。"));
                }, "回原分散位");
            }
            else t.At(Stack[i] + .06, () => Hint("留外圈，等第二圈炸完再进！"), "等待内环");
        }

        private void AddRapid(SimTimeline t, int set)
        {
            t.At(RapidCast[set], () => Ring.Cast(0x7B4Fu, castTime: 4.7f, executeOnFinish: false), "速射读条");
            for (int j = 0; j < 4; j++)
            {
                int pulse = j;
                t.At(Rapid[set, pulse], () => ResolvePulse(set, pulse), $"速射 {set + 1}-{pulse + 1}");
            }
            if (set == 1)
                t.At(Rapid[1, 1] + .06, () =>
                {
                    MoveAll(s => Polar(_plan.Rounds[2].StackSide(s), 1, 9.8f), Rapid[1, 2] - .35);
                    Hint("第二圈已炸，立即进内侧，距中心约 10 米。");
                }, "第三次分摊后进圈");
        }

        private void MoveAll(Func<int, Vector2> destination, double by, Func<int, Vector2[]> route = null)
        {
            foreach (int s in Slots)
            {
                if (s == Self) continue;
                var dest = SimPosition.Ellipse(destination(s), .08f);
                var via = route?.Invoke(s);
                if (via != null && via.Length != 0)
                    Party[s].MoveForMechanic(dest, via, _start + by, _start + MapOff);
                else Party[s].MoveForMechanic(dest, _start + by, _start + MapOff, urgent: true);
            }
        }

        private void Cue(uint id) => _source.ExecuteActionEffect(id, _source);
        private void Hint(string text) { if (Hints != 0) Note(text); }
        private void Note(string text, bool error = false)
        {
            string line = FormattableString.Invariant($"[P4 +{Scheduler.ElapsedSeconds - _start:0.00}s] ") + text;
            if (error) _host.LogWarning(line); else _host.LogSim(line);
            if (_echoUnavailable) return;
            try { GameChat.SendEcho(line, playSound: error); }
            catch (Exception ex) { _echoUnavailable = true; _host.LogWarning("P4 默语不可用，后续仅写模拟日志：" + ex.Message); }
        }

        private void ShowTargets(P4Round round)
        {
            string text = $"第{round.Index + 1}轮分摊：{Roles[round.First]}、{Roles[round.Second]}。";
            if (Hints != 0)
                text += $"{round.Exchange}。你去南偏{SideName(round.StackSide(Self))}22.5°，" +
                    (round.Index == 1 ? "先入内至约10米，再回分摊位。" : "约14米分摊。");
            Note(text);
        }
        private void ShowStackIcon(int slot)
        {
            var target = Party[slot];
            if (!_source.IsActive || !target.IsActive) return;
            try { VfxManager.ShowActor(StackIcon, _source.Address, target.Address); }
            catch (Exception ex) { _host.LogWarning($"P4 {Roles[slot]} 分摊图标不可用，保留文字点名和分摊判定：{ex.Message}"); }
        }
        private void TrackStack(P4Round round)
        {
            TurnTo(round.First);
            TurnTo(round.Second);

            void TurnTo(int slot)
            {
                var emitter = _emitters[8 + slot];
                if (!emitter.IsActive || !Party[slot].IsActive) return;
                var delta = Party[slot].Pos - Center;
                if (delta.LengthSquared() < .0001f) return;
                float heading = Heading(delta);
                if (Math.Abs(heading - emitter.Heading) > .01f) emitter.FaceNetwork(heading);
            }
        }
    }
}
