using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Simulant.ACT
{
    /// <summary>按 OverlayPlugin 的游戏战斗状态变化区分相邻两轮模拟。</summary>
    internal sealed class ACTCombatStart
    {
        private readonly object _gate = new object();
        private TaskCompletionSource<bool> _nextEntry = new TaskCompletionSource<bool>();
        private TaskCompletionSource<bool> _pendingExit;

        internal void Read(string line)
        {
            // 260 的四个字段依次是 ACT 状态、游戏状态、ACT 是否变化、游戏是否变化。
            var fields = line.Split('|');
            if (fields.Length < 6 || fields[5] != "1")
                return;

            lock (_gate)
            {
                if (fields[3] == "1")
                {
                    _pendingExit = _pendingExit ?? new TaskCompletionSource<bool>();
                    _nextEntry.SetResult(true);
                    _nextEntry = new TaskCompletionSource<bool>();
                }
                else if (fields[3] == "0")
                {
                    _pendingExit?.SetResult(true);
                    _pendingExit = null;
                }
            }
        }

        internal void Wait(Action enterCombat, CancellationToken cancellation)
        {
            // 快速重开时，若上一轮脱战尚未被轮询到，立即进战会让两轮之间的状态变化消失。
            const int timeout = 1000;
            var clock = Stopwatch.StartNew();
            Task exit;
            lock (_gate)
                exit = _pendingExit?.Task;
            if (exit != null && !exit.Wait(timeout, cancellation))
                throw new TimeoutException("1 秒内未收到上一轮的游戏脱战日志（104），请检查 OverlayPlugin。");

            // 在请求进战前取出本轮信号，避免漏掉调用期间到达的日志。
            Task entry;
            lock (_gate)
                entry = _nextEntry.Task;
            cancellation.ThrowIfCancellationRequested();
            enterCombat();
            var remaining = (int)Math.Max(0, timeout - clock.ElapsedMilliseconds);
            if (!entry.Wait(remaining, cancellation))
                throw new TimeoutException("1 秒内未收到游戏进战日志（104），请检查 OverlayPlugin 是否已启用并正常工作。");
        }
    }
}
