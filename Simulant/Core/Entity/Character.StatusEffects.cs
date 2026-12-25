using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.Game.Object;
using System;
using System.Collections.Generic;

namespace Simulant.Core.Entity
{
    public sealed partial class Character
    {
        /// <summary>在同一帧查找并写入状态。已有同编号、同来源的状态时刷新。</summary>
        internal void SetStatus(ushort statusId, float seconds, ushort param, uint sourceId)
        {
            var matches = false;
            GameInterop.Connection.RunInFrame(() =>
            {
                var manager = Native.StatusManager;
                var table = manager.ReadStatusTable();
                var slot = FindStatusSlot(table, statusId, sourceId);
                if (slot < 0)
                {
                    slot = 0;
                    while (slot < 30 && StatusManager.ReadStatusId(table, slot * StatusManager.StatusSize) != 0)
                        slot++;
                    if (slot == 30)
                        throw new InvalidOperationException($"角色前 30 个状态槽已满，无法添加模拟状态 {statusId}。");
                }

                manager.SetStatus(slot, statusId, seconds, param, sourceId, true);
                var effect = manager.GetStatus(slot);
                GameObjectId actualSource = effect.SourceObject;
                matches = effect.StatusId == statusId && effect.Param == param && actualSource.Id == sourceId;
            });
            if (!matches)
                PluginHost.Instance?.LogWarning($"目标 0x{Id:X8} 的状态 0x{statusId:X4} 写入后读回值不符。");
        }

        // 原生 GetStatusIndex 将 E0000000 视为任意来源，写入和读取无来源状态时需要精确匹配。
        private static int FindStatusSlot(byte[] table, ushort statusId, uint sourceId)
        {
            for (var offset = 0; offset < table.Length; offset += StatusManager.StatusSize)
                if (StatusManager.ReadStatusId(table, offset) == statusId && BitConverter.ToUInt64(table, offset + 8) == sourceId)
                    return offset / StatusManager.StatusSize;
            return -1;
        }

        /// <summary>从同一份状态表快照读取指定状态的参数和剩余时间。</summary>
        internal bool TryGetStatus(ushort statusId, out (ushort Param, float RemainingTime) status, uint sourceId)
        {
            var table = Native.StatusManager.ReadStatusTable();
            var slot = FindStatusSlot(table, statusId, sourceId);
            if (slot < 0)
            {
                status = default;
                return false;
            }

            var offset = slot * StatusManager.StatusSize;
            status = (BitConverter.ToUInt16(table, offset + 2), BitConverter.ToSingle(table, offset + 4));
            return true;
        }

        /// <summary>仅在找到状态时发送 LoseEffect，省略来源时按编号匹配。</summary>
        internal void RemoveStatus(ushort statusId, uint? sourceId = null)
        {
            GameInterop.Connection.RunInFrame(() =>
            {
                var manager = Native.StatusManager;
                var source = sourceId ?? 0xE0000000u;
                var slot = manager.GetStatusIndex(statusId, source);
                if (slot < 0)
                    return;

                // 清理无来源状态时，LoseEffect 的通配查找可能命中其他施加者。
                if (sourceId == 0xE0000000u)
                {
                    GameObjectId actualSource = manager.GetStatus(slot).SourceObject;
                    if (actualSource.Id != source)
                        return;
                }
                ActorControl(ActorControlCategory.LoseEffect, a1: statusId, a3: source);
            });
        }

        /// <summary>扣除指定来源状态的一层，消耗最后一层时移除该状态。</summary>
        internal void ConsumeStatusStack(ushort statusId, Character source = null)
        {
            GameInterop.Connection.RunInFrame(() =>
            {
                var manager = Native.StatusManager;
                var sourceId = (source ?? this).Id;
                var slot = manager.GetStatusIndex(statusId, sourceId);
                if (slot < 0)
                    return;

                ushort stacks = manager.GetStatus(slot).Param;
                if (stacks <= 1)
                    RemoveStatus(statusId, sourceId);
                else
                    ActorControl(ActorControlCategory.UpdateEffect, (uint)slot, statusId, (uint)(stacks - 1));
            });
        }

        /// <summary>驱散状态表中第一个可驱散的状态，返回其编号。</summary>
        internal ushort RemoveDispellableStatus()
        {
            var table = Native.StatusManager.ReadStatusTable();
            var sheet = GameDataService.Instance.GetSheet<Lumina.Excel.Sheets.Status>();
            for (var offset = 0; offset < table.Length; offset += StatusManager.StatusSize)
            {
                var id = StatusManager.ReadStatusId(table, offset);
                if (id == 0 || !sheet.TryGetRow(id, out var row) || !row.CanDispel)
                    continue;

                RemoveStatus(id, BitConverter.ToUInt32(table, offset + 8));
                return id;
            }
            return 0;
        }

        internal void RemoveStatuses(HashSet<ushort> statusIds)
        {
            GameInterop.Connection.RunInFrame(() =>
            {
                var table = Native.StatusManager.ReadStatusTable();
                for (var offset = 0; offset < table.Length; offset += StatusManager.StatusSize)
                {
                    var id = StatusManager.ReadStatusId(table, offset);
                    if (statusIds.Contains(id))
                        RemoveStatus(id, BitConverter.ToUInt32(table, offset + 8));
                }
            });
        }
    }
}
