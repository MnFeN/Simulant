using Lumina.Excel.Sheets;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game.UI;
using System;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;

namespace Simulant.Core
{
    internal sealed partial class SimActionService
    {
        // 国服/国际服 7.58。
        // GetActionStatus 以当前技能的 Action.UnlockLink 和 a4 = true
        // 调用 UIState.IsUnlockLinkUnlockedOrQuestCompleted。
        // 编号小于 0x10000 时直接查对应的普通解锁位。
        // 编号大于等于 0x10000 时进入任务分支，先检查解锁表中字节索引 30 的位 5（均从 0 起）。
        // 该位为 1 时直接返回 true，跳过对该技能指定任务的完成记录查询。
        // PlayerState 检查 Trait.Quest 时，同样在该全局位为 1 时提前返回 true。
        // ToggleActionUnlock 的 a1 接收位索引，因此这里传 30 * 8 + 5 = 245。
        private const uint QuestActionUnlockLink = 245;
        private (int Index, short Level)? _originalJobLevel;

        internal void UnlockJobActions()
        {
            // a2 传 1 放开技能和特性的任务解锁条件，传 0 则清除。
            _host.EntityProvider.GetMyself().ActorControl(ActorControlCategory.ToggleActionUnlock,
                a1: QuestActionUnlockLink, a2: 1);
            // 技能替换会读取 PlayerState 缓存的习得结果，置位后原生查询会重新计算。
            var state = PlayerState.Instance();
            state.TrackedTraitUnlocksDirty.Set(true);
            state.TrackedActionUnlocksDirty.Set(true);
        }

        internal void ChangeSimPlayerJob(Job job, byte level)
        {
            lock (_gate)
            {
                if (!Enabled || _host.IsInitializing)
                    throw new InvalidOperationException("请先开启防火墙，等待插件与当前区域就绪后再切换职业。");

                var data = GameDataService.Instance;
                var levels = data.GetSheet<ParamGrow>();
                var maxLevel = levels.GetRowAt(levels.Count - 1).RowId;
                if (level > maxLevel)
                    throw new ArgumentOutOfRangeException(nameof(level), level, $"职业等级不能超过当前客户端的 {maxLevel} 级。");

                var state = PlayerState.Instance().ThrowIfNull();
                if (!data.GetSheet<ClassJob>().TryGetRow((uint)job, out var classJob) ||
                    classJob.ExpArrayIndex < 0 || classJob.ExpArrayIndex >= state._classJobLevels.Length)
                    throw new ArgumentException($"无法切换到职业 {job}。", nameof(job));

                var player = _host.EntityProvider.GetMyself()
                    ?? throw new InvalidOperationException("无法获取玩家实体，不能切换职业。");
                ResetCore(endingSimulation: true, keepEncounter: true);

                GameInterop.Connection.RunInFrame(() =>
                {
                    _host.FirewallService.DrainActionRequests(out _);
                    _host.ZoneService.ChangeSimPlayerClassJob(player, classJob);
                });

                EnsureScheduler();
                PrepareSimPlayer(level);
                ResetCooldowns();
            }

            _host.LogSim($"已切换模拟职业为 {job}，等级 {level}。");
        }

        private void PrepareSimPlayer(byte level)
        {
            var player = _host.EntityProvider.GetMyself();
            var actions = SelectJobActions(player.Job);
            actions?.ClearStatusesOnSimStart(_entities, player);

            GameInterop.Connection.RunInFrame(() =>
            {
                SetSimLevel(player, level, player.MaxHP, checked((ushort)player.MaxMp));
                actions?.OnSimStart();
            });
        }

        internal void RestoreSimPlayer()
        {
            if (!GameInterop.IsReady)
                return;

            lock (_gate)
            {
                ResetCore(endingSimulation: false);
                var original = _originalJobLevel;
                if (!original.HasValue)
                    return;

                var player = _host.EntityProvider.GetMyself();
                if (player != null)
                {
                    GameInterop.Connection.RunInFrame(() =>
                    {
                        var state = PlayerState.Instance();
                        RestoreJobLevel(state, original.Value);
                        player.SetNetworkVitals(null, null, checked((byte)state.CurrentLevel.Get()), 0);
                        state.SetSyncedLevel(0);
                    });
                }

                _originalJobLevel = null;
            }
        }

        internal void InvalidateSimLevel()
        {
            lock (_gate)
                _originalJobLevel = null;
        }

        private void SetSimLevel(Character player, byte level, uint hp, ushort mp)
        {
            var state = PlayerState.Instance();
            var currentLevel = state.CurrentLevel.Get();
            var syncedLevel = level == currentLevel ? (byte)0 : level;
            var index = GameDataService.Instance.GetSheet<ClassJob>().GetRow((uint)player.Job).ExpArrayIndex;
            var original = _originalJobLevel;
            if (original?.Index != index)
            {
                if (original.HasValue)
                    RestoreJobLevel(state, original.Value);

                _originalJobLevel = (index, state._classJobLevels[index].Get());
            }

            player.SetNetworkVitals(hp, mp, level, syncedLevel);
            // 国服/国际服 7.58。GetActionStatus 下游的 IsRoleAction 分支通过 GetClassJobLevel(..., false)
            // 读取未同步的职业等级。本地写入同步等级时以原本的 CurrentLevel 为下限。
            state._classJobLevels[index].Set(Math.Max(currentLevel, (short)level));
            state.SetSyncedLevel(syncedLevel);
        }

        private static void RestoreJobLevel(PlayerState state, (int Index, short Level) original)
            => state._classJobLevels[original.Index].Set(original.Level);
    }
}
