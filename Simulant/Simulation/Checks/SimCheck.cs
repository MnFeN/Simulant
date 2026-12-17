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
        /// <summary>判定后先播放演出，无论成功失败；判定组会先播放全部子判定演出，再处理结果。</summary>
        public Action<CheckResult> Visual { get; set; }
        public Action<CheckResult> Succeeded { get; set; }
        public Action<CheckResult> Failed { get; set; }
        public Action<CheckResult> Resolved { get; set; }
        public CheckResult Result { get; private set; }
        protected CheckContext Context { get; private set; }
        protected virtual IReadOnlyList<SimCheck> Children => Array.Empty<SimCheck>();
        internal bool IsCleaning => _cleaning;
        internal bool HasFailedCleanup => _stopping && !_cleaning && !_completed;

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

        internal void Begin(bool scheduleResolution = true)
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

                    OnStart();

                    if (_stopping)
                        return;

                    if (!Context.IsWorldValid)
                    {
                        Stop();
                        return;
                    }

                    Started?.Invoke(Context);

                    if (!_stopping && scheduleResolution)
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

        protected virtual void OnStart()
        {
        }

        /// <summary>整组或单项判定使用的锁定站位。省略时在结算节点采集。</summary>
        public PartySnapshot LockedSnapshot { get; set; }
        internal virtual PartySnapshot SharedSnapshot => LockedSnapshot;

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

        private void Resolve()
        {
            var snapshot = SharedSnapshot ?? PartySnapshot.Capture(Context.Candidates);
            var result = EvaluateForGroup(snapshot);
            PresentForGroup(result);
            PublishForGroup(result);
            Stop();
        }

        internal CheckResult EvaluateForGroup(PartySnapshot snapshot)
        {
            lock (_gate)
            {
                if (Context == null || _stopping)
                    throw new InvalidOperationException("已停止的判定不能继续执行。");

                return Evaluate(LockedSnapshot ?? snapshot) ?? throw new InvalidOperationException("判定没有返回结果。");
            }
        }

        internal virtual void PresentForGroup(CheckResult result)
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

        internal virtual void PublishForGroup(CheckResult result)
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
                {
                    Failed?.Invoke(result);

                    if (result.FailureSeverity == MechanicFailureSeverity.Fatal)
                        throw new SimMechanicFailedException(Name, result.Reason, result.FailureReported);
                }

                if (!_stopping && Context.IsWorldValid)
                    Resolved?.Invoke(result);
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
                    List<Exception> errors = null;

                    foreach (var child in Children)
                    {
                        try
                        {
                            child.Stop();
                        }
                        catch (Exception error)
                        {
                            (errors ?? (errors = new List<Exception>())).Add(error);
                        }
                    }

                    if (errors != null)
                        throw new AggregateException("部分子判定清理失败，请重试停止。", errors);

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

                foreach (var child in Children)
                    child.Interrupt();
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
