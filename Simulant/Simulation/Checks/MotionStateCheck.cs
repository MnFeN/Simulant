using Simulant.Simulation.Timeline;
using System;
using System.Numerics;

namespace Simulant.Simulation.Checks
{
    /// <summary>从首次判定起持续检查动静，首次违规即结算，全程满足时在结束时结算。</summary>
    public sealed class MotionStateCheck : SimCheck
    {
        private readonly int _slot;
        private readonly bool _shouldMove;
        private readonly double _duration;
        private string _failure;

        public MechanicFailureSeverity FailureSeverity { get; set; } = MechanicFailureSeverity.Fatal;

        /// <param name="resolveAfter">距首次判定的秒数，需覆盖 1 秒采样和本机判定提前量。</param>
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
            const int walkMs = 1000;
            const int actionMs = 500;
            var actor = Context.Candidates[_slot];
            var player = actor.Entity;
            var self = player.Identity.Slot == 0;
            var advance = actor.JudgementAdvance;
            var start = ResolveAfter - (1 + advance + _duration);
            if (start < 0)
                throw new ArgumentOutOfRangeException(nameof(ResolveAfter), "扣除本机判定延迟后，动静判定需要至少 1 秒。");

            Vector2 position = default;
            uint? cast = null;
            var drawn = false;
            var wasJumping = false;
            var landingUntilMs = 0.0;
            var lastStopMs = 0.0;
            var lastIdleMs = 0.0;
            var endMs = walkMs + _duration * 1000;
            if (self)
                ScheduleAfter(start, () => position = player.Pos, Name);
            for (var ms = intervalMs; ms < endMs; ms += intervalMs)
            {
                var elapsedMs = ms;
                ScheduleAfter(start + ms / 1000.0, () => Sample(elapsedMs), Name);
            }
            // 持续时间不必是 50 毫秒的整数倍。末次采样先于同刻的结算节点入队。
            ScheduleAfter(ResolveAfter - advance, () => Sample(endMs), Name);

            void Sample(double elapsedMs)
            {
                if (_failure != null)
                    return;

                // 假队友的技能循环只做演出，移动由控制器连续推进，客户端坐标可能隔多帧才更新。
                var moved = self ? PlayerMoved() : actor.IsMoving;
                var action = self ? PlayerAction(elapsedMs) : null;
                if (!_shouldMove)
                    _failure = action ?? (moved ? "正在移动" : null);
                else
                {
                    // 每次判定都回看最近 1 秒的走位和 0.5 秒的其他动作，任一窗口连续满足即可。
                    if (!moved)
                        lastStopMs = elapsedMs;
                    if (action == null && elapsedMs >= landingUntilMs)
                        lastIdleMs = elapsedMs;
                    if (elapsedMs >= walkMs && elapsedMs - lastStopMs < walkMs && elapsedMs - lastIdleMs < actionMs)
                        _failure = "未持续移动";
                }

                // 预采样发现的违规在首次判定时报告。本机提前采样，仍按对应的机制时刻结算。
                if (_failure == null || _duration == 0 || elapsedMs == endMs)
                    return;
                var delay = advance + Math.Max(0, walkMs - elapsedMs) / 1000;
                if (delay == 0)
                    Resolve();
                else
                    ScheduleAfter(delay, Resolve, Name + "判定");
            }

            bool PlayerMoved()
            {
                var current = player.Pos;
                var moved = current != position;
                position = current;
                return moved;
            }

            string PlayerAction(double elapsedMs)
            {
                // 观察窗口开始时可能恰好处于两跳之间。提前跟踪落地，仅要求动时允许 0.2 秒的衔接。
                var jumping = player.IsJumping;
                if (_shouldMove && wasJumping && !jumping)
                    landingUntilMs = elapsedMs + 200;
                wasJumping = jumping;
                if (elapsedMs < walkMs - actionMs)
                    return null;

                var sequence = player.CastingSequence;
                var weapon = player.IsWeaponDrawn;
                // 窗口起点只记录读条和武器状态，之后只在起读、收刀的瞬间算动。
                string action = null;
                if (elapsedMs > walkMs - actionMs)
                {
                    if (sequence.HasValue && sequence != cast)
                        action = "开始读条";
                    else if (drawn && !weapon)
                        action = "收起了武器";
                }
                cast = sequence;
                drawn = weapon;
                if (jumping)
                    return "正在跳跃";
                if (actor.IsAnimationLocked)
                    return "仍在技能动画锁内";
                return action;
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
