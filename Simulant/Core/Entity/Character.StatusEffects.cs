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
        internal void SetStatus(ushort statusId, float seconds, ushort param, Character source = null)
        {
            var sourceId = (source ?? this).Id;
            var matches = false;
            GameInterop.Connection.RunInFrame(() =>
            {
                var manager = Native.StatusManager;
                var slot = manager.GetStatusIndex(statusId, sourceId);
                if (slot < 0)
                {
                    var table = manager.ReadStatusTable();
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

        /// <summary>从同一份状态表快照读取指定状态的参数和剩余时间。</summary>
        internal bool TryGetStatus(ushort statusId, out (ushort Param, float RemainingTime) status, Character source = null)
        {
            var sourceId = (source ?? this).Id;
            var table = Native.StatusManager.ReadStatusTable();
            for (var offset = 0; offset < table.Length; offset += StatusManager.StatusSize)
            {
                if (StatusManager.ReadStatusId(table, offset) != statusId || BitConverter.ToUInt64(table, offset + 8) != sourceId)
                    continue;

                status = (BitConverter.ToUInt16(table, offset + 2), BitConverter.ToSingle(table, offset + 4));
                return true;
            }
            status = default;
            return false;
        }

        /// <summary>通过原生 LoseEffect 移除状态，省略来源时按编号匹配。</summary>
        internal void RemoveStatus(ushort statusId, uint? sourceId = null)
            => ActorControl(ActorControlCategory.LoseEffect, a1: statusId, a3: sourceId ?? 0xE0000000u);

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
