using Simulant.Simulation.Timeline;
using System;
using System.Numerics;

namespace Simulant.Simulation.Checks
{
    /// <summary>判定前需保持移动 0.2 秒或保持静止 0.7 秒，持续判定期间首次违规即结算。</summary>
    public sealed class MotionStateCheck : SimCheck
    {
        private readonly int _slot;
        private readonly bool _shouldMove;
        private readonly double _duration;
        private string _failure;

        public MechanicFailureSeverity FailureSeverity { get; set; } = MechanicFailureSeverity.Fatal;

        /// <param name="shouldMove">为 true 时要求移动，为 false 时要求静止。</param>
        /// <param name="resolveAfter">距首次判定的秒数，需覆盖动静采样窗口和本机判定提前量。</param>
        /// <param name="duration">首次判定后还需保持动静的秒数。单次判定传 0。</param>
        public MotionStateCheck(int slot, bool shouldMove, double resolveAfter, double duration)
        {
            SimTimeline.ValidateSeconds(duration, nameof(duration));
            _slot = slot;
            _shouldMove = shouldMove;
            _duration = duration;
            ResolveAfter = resolveAfter + duration;
            Name = shouldMove ? "保持移动" : "保持静止";
        }

        protected override void OnBegin()
        {
            const int intervalMs = 50;
            const int landingMs = 200;
            var windowMs = _shouldMove ? 200 : 700;
            var actor = Context.Candidates[_slot];
            var player = actor.Entity;
            var self = player.Identity.Slot == 0;
            var advance = actor.JudgementAdvance;
            var start = ResolveAfter - (_duration + advance + windowMs / 1000.0);
            if (start < 0)
                throw new ArgumentOutOfRangeException(nameof(ResolveAfter), $"扣除本机判定延迟后，动静判定需要至少 {windowMs} 毫秒。");

            Vector2 position = default;
            uint? cast = null;
            var drawn = false;
            var wasJumping = false;
            var landingUntilMs = 0.0;
            var endMs = windowMs + _duration * 1000;

            // 要求移动时，入窗前只跟踪跳跃，保留两跳之间尚未结束的落地宽限。
            var firstMs = self && _shouldMove ? -landingMs : 0;
            for (var ms = firstMs; ms < endMs; ms += intervalMs)
            {
                var elapsedMs = ms;
                var at = start + ms / 1000.0;
                if (at >= 0)
                    ScheduleAfter(at, () => Sample(elapsedMs), Name);
            }
            // 持续时间不必是 50 毫秒的整数倍。末次采样先于同刻的结算节点入队。
            ScheduleAfter(ResolveAfter - advance, () => Sample(endMs), Name);

            void Sample(double elapsedMs)
            {
                if (_failure != null)
                    return;

                // 假队友只看移动控制器，忽略职业循环演出。每个采样间隔内走位或做动作都算动。
                var motion = self ? PlayerMotion(elapsedMs) : actor.IsMoving ? "正在移动" : null;
                if (!_shouldMove)
                    _failure = motion;
                else if (elapsedMs > 0 && motion == null && elapsedMs >= landingUntilMs)
                    _failure = "未持续移动";

                // 预采样发现的违规在首次判定时报告。本机提前采样，仍按对应的机制时刻结算。
                if (_failure == null || _duration == 0 || elapsedMs == endMs)
                    return;
                var delay = advance + Math.Max(0, windowMs - elapsedMs) / 1000;
                if (delay == 0)
                    Resolve();
                else
                    ScheduleAfter(delay, Resolve, Name + "判定");
            }

            string PlayerMotion(double elapsedMs)
            {
                var jumping = player.IsJumping;
                if (_shouldMove && wasJumping && !jumping)
                    landingUntilMs = elapsedMs + landingMs;
                wasJumping = jumping;
                if (elapsedMs < 0)
                    return null;

                var current = player.Pos;
                var sequence = player.CastingSequence;
                var weapon = player.IsWeaponDrawn;
                // 入窗时记录坐标、读条和武器状态，之后只看水平位移、起读和收刀。
                string motion = null;
                if (elapsedMs > 0)
                {
                    if (sequence.HasValue && sequence != cast)
                        motion = "开始读条";
                    else if (drawn && !weapon)
                        motion = "收起了武器";
                    else if (current != position)
                        motion = "正在移动";
                }
                position = current;
                cast = sequence;
                drawn = weapon;
                if (jumping)
                    return "正在跳跃";
                if (actor.IsAnimationLocked)
                    return "仍在技能动画锁内";
                return motion;
            }
        }

        protected override CheckResult Evaluate(PartySnapshot snapshot)
        {
            var member = snapshot.Get(_slot);
            return new CheckResult(snapshot, new[] { member }, _failure == null, _failure,
                member.Position, failureSeverity: FailureSeverity);
        }
    }
}
