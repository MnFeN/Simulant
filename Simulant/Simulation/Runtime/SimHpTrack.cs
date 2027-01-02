using Simulant.Simulation.Timeline;
using System;

namespace Simulant.Simulation.Runtime
{
    /// <summary>按会话时间线性插值模拟输出尚需扣除的血量。负值表示预设安排的额外输出。</summary>
    public sealed class SimHpTrack
    {
        private const double UpdateInterval = 0.2;
        private readonly (double Seconds, long Hp)[] _samples;

        /// <summary>留给机制扣除的初始血量，播放开始时与曲线值相加。</summary>
        public uint MechanicHp { get; set; }

        public SimHpTrack(params (double Seconds, long Hp)[] samples)
        {
            if (samples == null || samples.Length == 0)
                throw new ArgumentException("血量时间轴至少需要一个采样点。", nameof(samples));

            _samples = ((double Seconds, long Hp)[])samples.Clone();
            for (var index = 0; index < _samples.Length; index++)
            {
                var time = _samples[index].Seconds;
                SimTimeline.ValidateSeconds(time, nameof(samples));
                if (index > 0 && time <= _samples[index - 1].Seconds)
                    throw new ArgumentException("血量采样时间必须严格递增。", nameof(samples));
            }
        }

        /// <summary>只返回曲线分量，超出采样区间时取对应端点的值。</summary>
        public long HpAt(double seconds)
        {
            if (seconds <= _samples[0].Seconds)
                return _samples[0].Hp;

            for (var index = 1; index < _samples.Length; index++)
            {
                var next = _samples[index];
                if (seconds > next.Seconds)
                    continue;

                var previous = _samples[index - 1];
                var fraction = (seconds - previous.Seconds) / (next.Seconds - previous.Seconds);
                return (long)Math.Round(previous.Hp + ((double)next.Hp - previous.Hp) * fraction);
            }

            return _samples[_samples.Length - 1].Hp;
        }

        /// <summary>在角色所属会话的时间轴上，从指定时刻开始回放血量。</summary>
        public void Play(SimActor actor, double startSeconds)
            => Play(actor, actor?.Manager.Scheduler, startSeconds);

        /// <summary>首帧设定初始血量，之后只应用曲线差值，保留机制伤害和治疗。末点后停止输出。</summary>
        public void Play(SimActor actor, SimScheduler scheduler, double startSeconds)
        {
            if (actor == null)
                throw new ArgumentNullException(nameof(actor));
            if (scheduler == null)
                throw new ArgumentNullException(nameof(scheduler));
            SimTimeline.ValidateSeconds(startSeconds, nameof(startSeconds));

            var end = startSeconds + _samples[_samples.Length - 1].Seconds;
            long? previous = null;
            if (scheduler.IsSchedulerThread && startSeconds <= scheduler.ElapsedSeconds)
                Update();
            else
                scheduler.Schedule(startSeconds, Update, "开始回放实体血量");

            void Update()
            {
                if (!actor.IsActive)
                    return;

                var now = scheduler.ElapsedSeconds;
                var hp = HpAt(now - startSeconds);
                long delta;
                if (!previous.HasValue)
                {
                    // 新阶段接管血量，旧曲线尚未执行的末次更新不能再扣一次。
                    actor.HpUpdate?.Cancel();
                    delta = hp + MechanicHp - actor.Entity.Hp;
                }
                else
                    delta = hp - previous.Value;

                previous = hp;
                if (delta != 0)
                    actor.ChangeHp(delta);

                if (now < end && actor.Entity.Hp != 0)
                    actor.HpUpdate = scheduler.Schedule(Math.Min(end, now + UpdateInterval), Update, "插值更新实体血量");
            }
        }
    }
}
