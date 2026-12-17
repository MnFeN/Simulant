using Simulant.Simulation.Timeline;
using System;

namespace Simulant.Simulation.Runtime
{
    /// <summary>副本状态的编号、持续时间和施加延迟。覆写时长或延迟只影响返回的副本。</summary>
    public struct StatusDef
    {
        public StatusDef(ushort id) : this()
        {
            Id = id;
        }

        public ushort Id { get; }
        /// <summary>持续秒数，0 表示常驻。</summary>
        public float Seconds { get; set; }
        /// <summary>从命中到状态实际生效的秒数。</summary>
        public double DelaySeconds { get; set; }

        /// <summary>按状态延迟施加效果，零延迟时在当前节点立即生效。</summary>
        internal void Apply(SimScheduler scheduler, Action effect)
        {
            if (DelaySeconds > 0)
                scheduler.ScheduleRelativeToNode(DelaySeconds, effect, "施加状态", finishOnMechanicFailure: true);
            else
                effect();
        }

        public StatusDef Duration(float seconds)
        {
            var copy = this;
            copy.Seconds = seconds;
            return copy;
        }

        public StatusDef Delay(double seconds)
        {
            var copy = this;
            copy.DelaySeconds = seconds;
            return copy;
        }
    }
}
