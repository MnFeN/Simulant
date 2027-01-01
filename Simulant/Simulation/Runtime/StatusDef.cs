using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime.PlayerActions;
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
        /// <summary>施加时的默认状态参数，可表示层数或特效编号。</summary>
        public ushort ExtraParam { get; set; }
        /// <summary>持续秒数，0 表示常驻。</summary>
        public float Seconds { get; set; }
        /// <summary>从命中到状态实际生效的秒数。</summary>
        public double DelaySeconds { get; set; }
        internal double TargetInterval { get; private set; }
        /// <summary>传毒类规则。</summary>
        internal TransferRule TransferRule { get; set; }
        internal Action<SimActor> ExpiryCallback { get; set; }
        internal Func<PlayerAbilityContext, PlayerAbilityResolution> OutgoingAbility { get; private set; }
        internal Func<PlayerAbilityContext, PlayerAbilityResolution> IncomingAbility { get; private set; }

        /// <summary>按状态延迟施加效果，零延迟时在当前节点立即生效。</summary>
        internal void Apply(SimScheduler scheduler, Action effect, int targetIndex = 0)
        {
            var delay = DelaySeconds + targetIndex * TargetInterval;
            if (delay > 0)
                scheduler.ScheduleRelativeToNode(delay, effect, "施加状态", finishOnMechanicFailure: true);
            else
                effect();
        }

        /// <summary>设置默认状态参数。施加时显式传入的值优先，包括 0。</summary>
        public StatusDef Param(ushort param)
        {
            var copy = this;
            copy.ExtraParam = param;
            return copy;
        }

        public StatusDef Duration(float seconds)
        {
            var copy = this;
            copy.Seconds = seconds;
            return copy;
        }

        /// <summary>设置首名目标的生效延迟和相邻命中者的间隔，单位为秒。默认同时生效。</summary>
        /// <param name="seconds">从命中到首人获得状态的时间，每人从各自生效时开始计时。</param>
        /// <param name="interval">HitStatus 按本次命中顺序累加，单独给一人施加状态时只使用首人延迟。</param>
        public StatusDef Delay(double seconds, double interval = 0)
        {
            var copy = this;
            copy.DelaySeconds = seconds;
            copy.TargetInterval = interval;
            return copy;
        }

        /// <summary>状态自然到期并移除后通知持有者。提前移除、转交和清场不触发。</summary>
        public StatusDef OnExpire(Action<SimActor> onExpire)
        {
            var copy = this;
            copy.ExpiryCallback = onExpire;
            return copy;
        }

        /// <summary>持有者发起攻击时逐目标判定。返回 Normal 时继续检查其余状态。</summary>
        internal StatusDef OnOutgoingAbility(Func<PlayerAbilityContext, PlayerAbilityResolution> resolve)
        {
            var copy = this;
            copy.OutgoingAbility = resolve;
            return copy;
        }

        /// <summary>持有者受到攻击时判定，在攻击者的状态均返回 Normal 后执行。</summary>
        internal StatusDef OnIncomingAbility(Func<PlayerAbilityContext, PlayerAbilityResolution> resolve)
        {
            var copy = this;
            copy.IncomingAbility = resolve;
            return copy;
        }

        /// <summary>接触时将状态传给范围内未持有同种状态且未免疫的队员。</summary>
        /// <param name="immunity">阻止接收的免疫状态，交出原状态后由原持有者获得。传入 null 时不检查也不施加免疫。</param>
        /// <param name="keepOriginal">为 true 时保留原状态并传给所有合格队员，为 false 时只交给最近的一人。</param>
        /// <param name="keepExpiry">为 true 时沿用原到期时刻，为 false 时从接触时重新计时。</param>
        /// <param name="radius">接触半径，单位为米。</param>
        /// <param name="restartSeconds">仅重新计时时使用，默认采用本次施加的完整时长，0 表示常驻。</param>
        public StatusDef Transfer(StatusDef? immunity, bool keepOriginal, bool keepExpiry, float radius = 1f, float? restartSeconds = null)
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
        /// <summary>带有此状态的队员不会被传毒，null 表示没有对应疫苗。</summary>
        internal StatusDef? Immunity { get; }
        internal ActionArea Area { get; }
        /// <summary>传毒时原本的毒是否消除。</summary>
        internal bool KeepOriginal { get; }
        internal bool KeepExpiry { get; }
        /// <summary>接收者重新计时的完整秒数，省略时沿用本次施加的完整时长，0 表示常驻。</summary>
        internal float? RestartSeconds { get; }
        internal Action<SimActor, SimActor> OnTransfer { get; private set; }

        internal TransferRule(StatusDef? immunity, bool keepOriginal, bool keepExpiry, float radius, float? seconds)
        {
            Immunity = immunity;
            Area = ActionArea.Circle(radius);
            KeepOriginal = keepOriginal;
            KeepExpiry = keepExpiry;
            RestartSeconds = seconds;
        }

        internal TransferRule WithCallback(Action<SimActor, SimActor> onTransfer)
        {
            var copy = (TransferRule)MemberwiseClone();
            copy.OnTransfer = onTransfer;
            return copy;
        }
    }
}
