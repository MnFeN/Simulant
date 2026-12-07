using Simulant.Simulation.Runtime;
using System;

namespace Simulant.UI
{
    internal sealed class WipeRestart
    {
        private SimSession _attempt;
        private bool _claimed;

        /// <summary>保存本次尝试和它的种子及快照。</summary>
        internal void Track(SimSession attempt)
        {
            _attempt = attempt;
            _claimed = false;
        }

        /// <summary>外部停止时作废待启动的重开。</summary>
        internal void Invalidate() => _attempt = null;

        /// <summary>只有当前尝试能使用其快照重开。</summary>
        internal bool IsCurrent(SimSession attempt) => ReferenceEquals(_attempt, attempt);

        /// <summary>正常排空的团灭只允许领取一次自动重开。</summary>
        internal bool TryClaim(SimSession attempt, bool drained)
        {
            if (!IsCurrent(attempt) || _claimed || !drained ||
                attempt.Result != SimSessionResult.Wipe || attempt.HasTechnicalError)
                return false;

            return _claimed = true;
        }
    }
}
