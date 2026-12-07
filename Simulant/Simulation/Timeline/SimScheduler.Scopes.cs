using System;

namespace Simulant.Simulation.Timeline
{
    internal sealed class SimScheduleScope
    {
        private readonly SimScheduleScope _root;
        private readonly Func<bool> _isCurrent;
        private volatile bool _cancelled;

        internal SimScheduleScope(SimScheduleScope root, Func<bool> isCurrent)
        {
            _root = root;
            _isCurrent = isCurrent;
        }

        /// <summary>Whether this scope or its scheduler has been cancelled.</summary>
        internal bool IsCancelled => _cancelled || _root?.IsCancelled == true || _isCurrent?.Invoke() == false;

        internal void Cancel() => _cancelled = true;
    }

    public sealed partial class SimScheduler
    {
        private SimScheduleScope _currentScope;

        /// <summary>The lifetime of the entire scheduler.</summary>
        internal SimScheduleScope RootScope { get; } = new SimScheduleScope(null, null);

        /// <summary>The executing scope on the worker, or the root scope on other threads.</summary>
        internal SimScheduleScope CurrentScope => IsSchedulerThread ? _currentScope ?? RootScope : RootScope;

        /// <summary>Creates a scope bound to the current session and world.</summary>
        internal SimScheduleScope CreateScope(Func<bool> isCurrent) => new SimScheduleScope(RootScope, isCurrent);

        /// <summary>Discards all queued work in a stage without interrupting the current node.</summary>
        internal void CancelScope(SimScheduleScope scope)
        {
            lock (_gate)
            {
                scope.Cancel();
                foreach (var node in _heap.ToArray())
                    if (node.Scope == scope)
                        Cancel(node);
            }
        }

        /// <summary>Dispatches a callback from a shared worker loop in its original scope.</summary>
        internal void RunInScope(SimScheduleScope scope, Action action)
        {
            if (!scope.IsCancelled)
                ExecuteInScope(scope, action);
        }

        private void ExecuteInScope(SimScheduleScope scope, Action action)
        {
            var previous = _currentScope;
            _currentScope = scope;
            try
            {
                action();
            }
            finally
            {
                _currentScope = previous;
            }
        }
    }
}
