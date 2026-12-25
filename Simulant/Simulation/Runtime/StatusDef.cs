using Simulant.Simulation.Geometry;
using Simulant.Simulation.Timeline;
using System;

namespace Simulant.Simulation.Runtime
{
    /// <summary>副本状态的固定定义。链式设置只影响返回的副本。</summary>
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
        /// <summary>传毒类规则。</summary>
        internal TransferRule TransferRule { get; private set; }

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

        /// <summary>接触时将状态传给范围内未持有同种状态且未免疫的队员。</summary>
        /// <param name="immunity">阻止接收的免疫状态。交出原状态后，原持有者获得该免疫。</param>
        /// <param name="keepOriginal">为 true 时保留原状态并传给所有合格队员，为 false 时只交给最近的一人。</param>
        /// <param name="keepExpiry">为 true 时沿用原到期时刻，为 false 时从接触时重新计时。</param>
        /// <param name="radius">接触半径，单位为米。</param>
        /// <param name="restartSeconds">仅重新计时时使用，默认采用本次施加的完整时长，0 表示常驻。</param>
        public StatusDef Transfer(StatusDef immunity, bool keepOriginal, bool keepExpiry, float radius = 1f, float? restartSeconds = null)
        {
            var copy = this;
            copy.TransferRule = new TransferRule(immunity, keepOriginal, keepExpiry, radius, restartSeconds);
            return copy;
        }

        /// <summary>本轮状态传递全部生效后，按传递顺序回调，参数为原持有者和接收者。</summary>
        public StatusDef OnTransfer(Action<SimActor, SimActor> onTransfer)
        {
            if (TransferRule == null)
                throw new InvalidOperationException($"请先通过 {nameof(Transfer)} 指定状态的传递规则。");

            var copy = this;
            copy.TransferRule = TransferRule.WithCallback(onTransfer);
            return copy;
        }
    }

    /// <summary>可传递的 Status 的传递规则，如传毒。</summary>
    internal sealed class TransferRule
    {
        private readonly bool _useStatusDuration;

        /// <summary>带有此状态的人不会被传毒（即相应的疫苗）。</summary>
        internal StatusDef Immunity { get; }
        internal ActionArea Area { get; }
        /// <summary>传毒时原本的毒是否消除。</summary>
        internal bool KeepOriginal { get; }
        internal bool KeepExpiry { get; }
        /// <summary>接收者重新计时的完整秒数，0 表示常驻。</summary>
        internal float RestartSeconds { get; private set; }
        internal Action<SimActor, SimActor> OnTransfer { get; private set; }

        internal TransferRule(StatusDef immunity, bool keepOriginal, bool keepExpiry, float radius, float? seconds)
        {
            Immunity = immunity;
            Area = ActionArea.Circle(radius);
            KeepOriginal = keepOriginal;
            KeepExpiry = keepExpiry;
            _useStatusDuration = !keepExpiry && !seconds.HasValue;
            RestartSeconds = seconds.GetValueOrDefault();
        }

        internal TransferRule WithDuration(float seconds)
        {
            if (!_useStatusDuration || RestartSeconds == seconds)
                return this;

            var copy = (TransferRule)MemberwiseClone();
            copy.RestartSeconds = seconds;
            return copy;
        }

        internal TransferRule WithCallback(Action<SimActor, SimActor> onTransfer)
        {
            var copy = (TransferRule)MemberwiseClone();
            copy.OnTransfer = onTransfer;
            return copy;
        }
    }
}
