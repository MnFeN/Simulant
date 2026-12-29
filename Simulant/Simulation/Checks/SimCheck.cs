using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Threading;

namespace Simulant.Simulation.Checks
{
    /// <summary>管理一次判定的调度、演出、结果和清理。每个实例只能运行一次。</summary>
    public abstract class SimCheck
    {
        private readonly object _gate = new object();
        private readonly List<SimScheduledAction> _nodes = new List<SimScheduledAction>();
        private bool _begun;
        private int _claimAttempted;
        private volatile bool _stopping;
        private volatile bool _cleaning;
        private volatile bool _completed;
        private Action<SimCheck> _released;

        public string Name { get; set; } = "机制";
        public double ResolveAfter { get; set; }
        public Action<CheckContext> Started { get; set; }
        public Action<CheckContext> Cleanup { get; set; }
        /// <summary>无论成功失败，先播放本次演出并施加命中效果，再处理结果。</summary>
        public Action<CheckResult> Visual { get; set; }
        public Action<CheckResult> Succeeded { get; set; }
        public Action<CheckResult> Failed { get; set; }
        /// <summary>成功或失败回调结束后执行。团灭时仍可在此安排依赖本次结果的后续判定。</summary>
        public Action<CheckResult> Resolved { get; set; }
        public CheckResult Result { get; private set; }
        protected CheckContext Context { get; private set; }
        internal bool IsCleaning => _cleaning;

        internal void Claim(CheckContext context, Action<SimCheck> released = null)
        {
            if (Interlocked.CompareExchange(ref _claimAttempted, 1, 0) != 0)
                throw new InvalidOperationException("判定实例只能运行一次；重复播放请创建新实例。");

            lock (_gate)
            {
                SimTimeline.ValidateSeconds(ResolveAfter, nameof(ResolveAfter));
                ValidateCallbacks();
                Validate();
                Context = context.Bind(ScheduleAfter);
                _released = released;
            }
        }

        internal void Begin()
        {
            lock (_gate)
            {
                if (_stopping)
                    return;

                _begun = true;

                try
                {
                    if (!Context.IsWorldValid)
                    {
                        Stop();
                        return;
                    }

                    OnBegin();
                    Started?.Invoke(Context);

                    if (!_stopping)
                        ScheduleAfter(ResolveAfter, Resolve, Name + "判定");
                }
                catch
                {
                    Interrupt();
                    throw;
                }
            }
        }

        protected virtual void Validate()
        {
        }

        /// <summary>在排入结算节点前安排判定自身的采样节点。</summary>
        protected virtual void OnBegin()
        {
        }

        /// <summary>本次判定已锁定的站位。省略时在结算节点采集。</summary>
        public PartySnapshot LockedSnapshot { get; set; }

        protected abstract CheckResult Evaluate(PartySnapshot snapshot);

        /// <summary>子类可增加同步节点；判定结束或停止时，尚未执行的节点统一取消。</summary>
        protected void ScheduleAfter(double seconds, Action action, string name = null)
        {
            SimTimeline.ValidateAction(action, nameof(action));

            lock (_gate)
            {
                if (Context == null || _stopping)
                    throw new InvalidOperationException("判定尚未开始或正在停止，不能继续添加节点。");

                _nodes.Add(Context.Scheduler.ScheduleRelativeToNode(seconds, () => RunNode(action), name ?? Name));
            }
        }

        private void RunNode(Action action)
        {
            lock (_gate)
            {
                if (_stopping)
                    return;

                try
                {
                    if (!Context.IsWorldValid)
                    {
                        Stop();
                        return;
                    }

                    action();
                }
                catch
                {
                    Interrupt();
                    throw;
                }
            }
        }

        /// <summary>完成本次判定。持续判定可在首次违规时提前结算，取消剩余节点。</summary>
        protected void Resolve()
        {
            var result = EvaluateAt();
            Present(result);
            Publish(result);
            Stop();
        }

        internal CheckResult EvaluateAt(PartySnapshot snapshot = null)
        {
            lock (_gate)
            {
                if (Context == null || _stopping)
                    throw new InvalidOperationException("已停止的判定不能继续执行。");

                var party = LockedSnapshot ?? snapshot ?? PartySnapshot.Capture(Context.Candidates);
                return Evaluate(party) ?? throw new InvalidOperationException("判定没有返回结果。");
            }
        }

        internal void Present(CheckResult result)
        {
            lock (_gate)
            {
                if (_stopping)
                    return;

                if (!Context.IsWorldValid)
                {
                    Stop();
                    return;
                }

                Visual?.Invoke(result);
            }
        }

        internal void Publish(CheckResult result)
        {
            lock (_gate)
            {
                if (_stopping)
                    return;

                if (!Context.IsWorldValid)
                {
                    Stop();
                    return;
                }

                Result = result;

                if (result.Success)
                    Succeeded?.Invoke(result);
                else
                    Failed?.Invoke(result);

                if (!_stopping && Context.IsWorldValid)
                    Resolved?.Invoke(result);

                if (!result.Success && result.FailureSeverity == MechanicFailureSeverity.Fatal)
                    throw new SimMechanicFailedException(Name, result.Reason, result.FailureReported);
            }
        }

        internal void Stop()
        {
            lock (_gate)
            {
                if (Context == null || _completed || _cleaning)
                    return;

                _stopping = true;
                _cleaning = true;

                try
                {
                    CancelNodes();
                    if (_begun && Context.IsWorldValid)
                        Cleanup?.Invoke(Context);

                    _completed = true;
                    _released?.Invoke(this);
                }
                finally
                {
                    _cleaning = false;
                }
            }
        }

        /// <summary>中断未执行节点，保留实体、演出及清理责任，直到显式停止会话。</summary>
        internal void Interrupt()
        {
            lock (_gate)
            {
                if (Context == null || _completed)
                    return;

                _stopping = true;
                CancelNodes();
            }
        }

        private void CancelNodes()
        {
            foreach (var node in _nodes)
                node.Cancel();

            _nodes.Clear();
        }

        private void ValidateCallbacks()
        {
            if (Started != null)
                SimTimeline.ValidateAction(Started, nameof(Started));

            if (Cleanup != null)
                SimTimeline.ValidateAction(Cleanup, nameof(Cleanup));

            if (Visual != null)
                SimTimeline.ValidateAction(Visual, nameof(Visual));

            if (Succeeded != null)
                SimTimeline.ValidateAction(Succeeded, nameof(Succeeded));

            if (Failed != null)
                SimTimeline.ValidateAction(Failed, nameof(Failed));

            if (Resolved != null)
                SimTimeline.ValidateAction(Resolved, nameof(Resolved));
        }
    }
}
