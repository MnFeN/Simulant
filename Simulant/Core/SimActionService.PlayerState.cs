using Lumina.Excel.Sheets;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game.UI;
using System;

namespace Simulant.Core
{
    internal sealed partial class SimActionService
    {
        // 7.58 中 GetActionStatus 把当前技能的 Action.UnlockLink 和 a4 = true 传给
        // UIState.IsUnlockLinkUnlockedOrQuestCompleted。
        // 编号小于 0x10000 时直接查对应的普通解锁位；
        // 编号大于等于 0x10000 时进入任务分支，先检查解锁表中字节索引 30 的位 5（均从 0 起）。
        // 该位为 1 时直接返回 true，跳过对该技能指定任务的完成记录查询。
        // PlayerState 检查 Trait.Quest 时，同样在该全局位为 1 时提前返回 true。
        // ToggleActionUnlock 的 a1 接收位索引，因此这里传 30 * 8 + 5 = 245。
        private const uint QuestActionUnlockLink = 245;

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

        private void PrepareSimPlayer(byte level)
        {
            var player = _host.EntityProvider.GetMyself();
            var actions = SelectJobActions(player.Job);
            actions?.ClearStatusesOnSimStart(_entities, player);

            GameInterop.Connection.RunInFrame(() =>
            {
                SetSimLevel(player, level, player.MaxHP, checked((ushort)player.MaxMp));
                ResetCooldowns();
                actions?.OnSimStart();
            });
            try
            {
                actions?.ApplyStartResources();
            }
            catch
            {
                // 开场未完成时不会进入正常停战流程，先清除可能只写入了一部分的冷却。
                ResetCooldowns();
                throw;
            }
        }

        internal void RestoreSimPlayer()
        {
            if (!GameInterop.IsReady)
                return;

            Reset();
            var player = _host.EntityProvider.GetMyself();
            if (player != null)
                GameInterop.Connection.RunInFrame(() => SetSimLevel(player));
        }

        private static void SetSimLevel(Character player, byte? level = null, uint? hp = null, ushort? mp = null)
        {
            var state = PlayerState.Instance();
            var currentLevel = state.CurrentLevel.Get();
            var effectiveLevel = level ?? checked((byte)currentLevel);
            var syncedLevel = effectiveLevel == currentLevel ? (byte)0 : effectiveLevel;
            var index = GameDataService.Instance.GetSheet<ClassJob>().GetRow((uint)player.Job).ExpArrayIndex;
            player.SetNetworkVitals(hp, mp, effectiveLevel, syncedLevel);
            // 7.58 的 GetActionStatus 沿技能可用性检查进入 IsRoleAction 分支。
            // GetClassJobLevel(..., false) 读取职业等级表，降同步时以原本的 CurrentLevel 为下限。
            state._classJobLevels[index].Set(Math.Max(currentLevel, (short)effectiveLevel));
            state.SetSyncedLevel(syncedLevel);
        }
    }
}
