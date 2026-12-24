using Simulant.Game.Data;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;
using ActionRow = Lumina.Excel.Sheets.Action;
using static Simulant.Utils.Maths.Angles;

namespace Simulant
{
    internal partial class Test
    {
        private const uint EntityTestActionId = 0x299E; // 流体摆动：3.5 秒读条、90 度扇形预兆。
        private readonly object _entityTestGate = new object();
        private EntityBehaviorRun _entityBehaviorRun;

        // 一次测试的资源集中保存，停止时只回收本次生成的角色。
        private sealed class EntityBehaviorRun
        {
            public SimScheduler Scheduler;
            public SimEntityManager Entities;
            public readonly List<SimActor> Actors = new List<SimActor>();
            public int Checks;
            public int CleanupErrors;
            public int StoppingThreadId;
            public bool CleanupCompleted;
        }

        private void ToggleEntityBehaviorTest(EntityTestKind kind)
        {
            EntityBehaviorRun previous;

            lock (_entityTestGate)
                previous = _entityBehaviorRun;

            if (previous != null)
            {
                StopEntityBehaviorTest(previous, "手动停止");
                return;
            }

            EnsureEntityTestReady();
            var castTime = 0f;

            if (kind == EntityTestKind.NetworkNpc)
            {
                if (!GameDataService.Instance.GetSheet<ActionRow>().TryGetRow(EntityTestActionId, out var action) ||
                    (action.Cast100ms / 10f) < 3 || action.Omen.RowId == 0 || unchecked((int)action.AnimationEnd.RowId) < 0)
                    throw new InvalidOperationException("实体测试技能数据不完整，需要带读条、预兆和结束动画的流体摆动。");

                castTime = (action.Cast100ms / 10f);
            }

            var run = new EntityBehaviorRun();

            run.Scheduler = new SimScheduler((ex, node) =>
            {
                try
                {
                    _host.LogError($"[实体测试] 节点「{node}」失败：{ex}");
                }
                finally
                {
                    StopEntityBehaviorTest(run, "异常终止");
                }
            });

            run.Entities = new SimEntityManager(_host.EntitySpawner, ex =>
            {
                run.CleanupErrors++;
                _host.LogError("[实体测试] 回收失败：" + ex);
            })
            {
                Scheduler = run.Scheduler,
                PlayerBehavior = _host.Configuration.SimulatedParty.Copy()
            };

            try
            {
                lock (_entityTestGate)
                {
                    EnsureEntityTestReady();

                    if (_entityBehaviorRun != null)
                        throw new InvalidOperationException("已有实体测试正在运行。");

                    _entityBehaviorRun = run;

                    if (kind == EntityTestKind.NetworkParty)
                    {
                        run.Scheduler.Schedule(0, () => BeginPartyTest(run), "生成小队列表测试角色");
                        LogEntityTest(run, "小队列表测试开始。将生成七名模拟玩家和一只 NPC，显示自身加七人的小队，分阶段检查血量、状态与仇恨。名单就绪后保留三十秒，再次点击“调试”可停止。");
                    }
                    else if (kind == EntityTestKind.NetworkPlayer)
                    {
                        run.Scheduler.Schedule(0, () => BeginNetworkPlayerTest(run), "生成网络模拟玩家");
                        LogEntityTest(run, "网络玩家测试开始。将生成骑士、白魔法师和绘灵法师，验证职业套装、复制外观、可选中、移动与回收。再次点击“调试”可停止。");
                    }
                    else if (kind == EntityTestKind.NetworkNpc)
                    {
                        run.Scheduler.Schedule(0, () => BeginNetworkEntityTest(run, castTime), "生成网络测试角色");
                        LogEntityTest(run, "网络生成测试开始。将验证战斗列表、ActorControl、ActorMove、回收和重新生成；再次点击“调试”可停止。按住 Shift 点击可运行原有三实体本地测试。");
                    }
                    else
                    {
                        run.Scheduler.Schedule(0, () => BeginEntityMovementTest(run), "生成并移动测试角色");
                        LogEntityTest(run, "本地生成与移动测试开始。请观察玩家前方三个实体；左右以玩家起始朝向为准，再次点击“调试”可随时停止。");
                    }

                    run.Scheduler.Start();
                }
            }
            catch
            {
                StopEntityBehaviorTest(run, "启动失败");
                // 启动前置检查失败时，本次状态可能尚未登记。
                run.Scheduler.Dispose();
                run.Entities.Clear();
                throw;
            }
        }

        private void EnsureEntityTestReady()
        {
            _host.EnsureDebugAllowed();

            if (!_host.GameDataReady)
                throw new InvalidOperationException("请等待游戏数据加载完成后再运行实体测试。");
        }

        private void BeginEntityMovementTest(EntityBehaviorRun run)
        {
            EnsureEntityTestReady();
            var player = _host.EntityProvider.GetMyself();

            if (player == null || !player.IsAlive)
                throw new InvalidOperationException("未找到有效的玩家实体，无法确定测试位置。");

            var origin = player.Pos3D;
            var heading = player.Heading;
            var forward = new Vector2((float)Math.Sin(heading), (float)Math.Cos(heading));
            // 水平坐标的第二轴指向南；面向南时，角色右侧应为西（负 X）。
            var right = new Vector2(-forward.Y, forward.X);
            var center = new Vector2(origin.X, origin.Y) + forward * 5;

            for (var i = 0; i < 3; i++)
            {
                var actor = run.Entities.SpawnBNpc(4909, 3765, 90);
                run.Actors.Add(actor);
                var start = center + right * ((i - 1) * 8);
                actor.Pos3D = new Vector3(start, origin.Z);
                actor.Heading = heading;
                actor.SetReadyToDraw();
                actor.EnableDraw();
                LogEntityTest(run, FormattableString.Invariant($"角色 {(char)('A' + i)}：实体 ID {actor.Id:X8}，起点（{start.X:0.00}, {start.Y:0.00}）。"));
            }

            var a = run.Actors[0];
            var b = run.Actors[1];
            var c = run.Actors[2];
            var targetA = a.Pos + forward * 10;
            var targetB = b.Pos + forward * 10;
            b.Heading = heading + (float)Deg(90);
            var preservedHeading = b.Heading;
            var movementStartedAt = run.Scheduler.ElapsedSeconds;
            var aArrived = false;
            var bArrived = false;
            var stopVerified = false;
            var arrivalTimeout = run.Scheduler.ScheduleAfter(12, () =>
            {
                throw new TimeoutException("实体测试超时：未收到全部到达回调。");
            }, "等待移动到达回调超时");
            Action tryFinishMovement = () =>
            {
                if (!aArrived || !bArrived || !stopVerified)
                    return;

                arrivalTimeout.Cancel();
                CheckEntityTest(run, Vector2.Distance(a.Pos, targetA) < 0.05f &&
                    Vector2.Distance(b.Pos, targetB) < 0.05f, "改目标与正常移动均准确到达");
                var angle = b.Heading - preservedHeading;
                CheckEntityTest(run, Math.Abs(Math.Atan2(Math.Sin(angle), Math.Cos(angle))) < 0.01,
                    "移动时保留指定朝向");

                foreach (var actor in run.Actors)
                    CheckEntityTest(run, Math.Abs(actor.Pos3D.Z - origin.Z) < 0.05f, "移动保持高度");

                StopEntityBehaviorTest(run, "本地移动测试正常完成");
            };
            a.MoveTo(targetA, 2, animationId: 13);

            b.MoveTo(targetB, 4, faceMovement: false, animationId: 13, onArrived: () =>
            {
                bArrived = true;
                LogEntityTest(run, FormattableString.Invariant($"B 到达回调，起步后 {run.Scheduler.ElapsedSeconds - movementStartedAt:0.00} 秒，位置（{b.Pos.X:0.00}, {b.Pos.Y:0.00}）。"));
                tryFinishMovement();
            });

            c.MoveTo(c.Pos + forward * 10, 1.5f, animationId: 13);
            LogEntityTest(run, "A（左）途中改目标；B（中）向前移动并保留朝向；C（右）一秒后主动停止。B 移动 10 单位、速度 4，预计耗时 2.50 秒。");

            run.Scheduler.ScheduleAfter(1, () =>
            {
                targetA += right * 4;

                a.MoveTo(targetA, 4, animationId: 13, onArrived: () =>
                {
                    aArrived = true;
                    LogEntityTest(run, FormattableString.Invariant($"A 到达回调，起步后 {run.Scheduler.ElapsedSeconds - movementStartedAt:0.00} 秒，位置（{a.Pos.X:0.00}, {a.Pos.Y:0.00}）。"));
                    tryFinishMovement();
                });

                c.StopMoving();
                var stoppedPosition = c.Pos3D;
                LogEntityTest(run, FormattableString.Invariant($"A 已替换移动目标；C 已主动停止，位置（{stoppedPosition.X:0.00}, {stoppedPosition.Y:0.00}）。"));

                run.Scheduler.ScheduleAfter(0.5, () =>
                {
                    CheckEntityTest(run, !c.IsMoving && Vector3.Distance(c.Pos3D, stoppedPosition) < 0.05f,
                        "停止后位置保持不变");
                    stopVerified = true;
                    tryFinishMovement();
                }, "验证主动停止");
            }, "途中改目标并停止第三个角色");
        }

        private void LogEntityTest(EntityBehaviorRun run, string message)
            => _host.LogRuntime(FormattableString.Invariant($"[实体测试] {run.Scheduler.ElapsedSeconds:0.00} 秒：{message}"));

        private void CheckEntityTest(EntityBehaviorRun run, bool condition, string description)
        {
            if (!condition)
                throw new InvalidOperationException("实体测试未通过：" + description);

            run.Checks++;
            LogEntityTest(run, "通过：" + description);
        }

        internal void StopEntityBehaviorTest() => StopEntityBehaviorTest(null, "宿主停止或场景变化");

        internal bool HasPendingEntityTestCleanup
        {
            get
            {
                lock (_entityTestGate)
                    return _entityBehaviorRun != null && !_entityBehaviorRun.Scheduler.IsRunning &&
                        _entityBehaviorRun.Entities.HasPendingCleanup;
            }
        }

        private void StopEntityBehaviorTest(EntityBehaviorRun expected, string reason)
        {
            EntityBehaviorRun run;
            var waitForWorkerOnly = false;

            lock (_entityTestGate)
            {
                run = _entityBehaviorRun;

                if (run == null || (expected != null && !ReferenceEquals(run, expected)))
                    return;

                if (run.StoppingThreadId != 0)
                {
                    // 外部线程停止时可能正在等待本回调退出；调度线程和重入的清理线程不能反向等待。
                    if (run.Scheduler.IsSchedulerThread || run.StoppingThreadId == Thread.CurrentThread.ManagedThreadId)
                        return;

                    while (!run.CleanupCompleted)
                        Monitor.Wait(_entityTestGate);

                    waitForWorkerOnly = true;
                }
                else
                {
                    run.StoppingThreadId = Thread.CurrentThread.ManagedThreadId;
                    run.CleanupCompleted = false;
                }
            }

            if (waitForWorkerOnly)
            {
                // 清理可能由调度线程自己完成；外部停止还需等当前回调真正退出。
                run.Scheduler.Dispose();
                return;
            }

            // 不能持锁等待线程：正在执行的完成/异常回调也会进入停止入口。
            var previousCleanupErrors = run.CleanupErrors;

            try
            {
                try
                {
                    run.Scheduler.Dispose();
                }
                finally
                {
                    run.Entities.Clear();
                }

                var clean = !run.Scheduler.IsRunning && run.Scheduler.PendingCount == 0 &&
                    !run.Entities.HasPendingCleanup && run.CleanupErrors == previousCleanupErrors;

                foreach (var actor in run.Actors)
                    clean &= !actor.IsActive && !actor.IsMoving;

                if (!clean)
                    _host.LogError($"[实体测试] {reason}，清理检查未通过；本次回收异常 {run.CleanupErrors - previousCleanupErrors} 次。" +
                        "如仍有待回收实体，可再次点击调试或执行清理重试。");
                else
                    LogEntityTest(run, $"{reason}，已通过 {run.Checks} 项检查，调度队列与角色行为已清理。请另行确认画面中没有残留实体或预兆。");
            }
            finally
            {
                lock (_entityTestGate)
                {
                    run.CleanupCompleted = true;
                    run.StoppingThreadId = 0;

                    if (ReferenceEquals(_entityBehaviorRun, run) && !run.Entities.HasPendingCleanup)
                        _entityBehaviorRun = null;

                    Monitor.PulseAll(_entityTestGate);
                }
            }
        }
    }
}
