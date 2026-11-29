using Simulant.Game;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.Game.Event;
using Simulant.Game.FFCS.Client.Game.InstanceContent;
using Simulant.Game.FFCS.Client.Game.Network;
using Simulant.Game.FFCS.Client.Graphics.Environment;
using Simulant.Game.FFCS.Client.LayoutEngine;
using Simulant.Game.FFCS.Client.Network;
using Simulant.Game.FFCS.Client.System.Framework;
using System;

namespace Simulant.Core.Environment
{
    internal sealed class EnvironmentService
    {
        private readonly PluginHost _host;

        public EnvironmentService(PluginHost host)
        {
            _host = host;
        }

        public void SetWeather(byte weatherId, float transitionTime = 1f)
        {
            var envManager = EnvManager.Instance;
            envManager.Ptr.ThrowIfZero(nameof(SetWeather), 0, "设置天气");
            WriteWeather(envManager, weatherId, transitionTime);
        }

        private static void WriteWeather(EnvManager envManager, byte weatherId, float transitionTime)
        {
            envManager.ActiveWeather.Set(weatherId);
            envManager.TransitionTime.Set(transitionTime);
        }

        /// <summary>读取已加载的区域及其当前生效的天气和场地效果列表。</summary>
        internal bool TryReadCurrent(out LiveEnvironment current)
        {
            current = default;
            var connection = GameInterop.Connection;
            if (connection == null || !_host.PluginReady || !_host.GameDataReady ||
                _host.IsInitializing || _host.IsSwitchingTerritory || _host.Disposed)
                return false;

            var game = GameMain.Instance;
            if (game.IsNull() || EnvManager.InstancePtrPtr == IntPtr.Zero || game.TerritoryLoadState.Get() != 2)
                return false;

            var territory = game.CurrentTerritoryTypeId.Get();
            var manager = EnvManager.Instance;
            if (territory == 0 || manager.IsNull())
                return false;

            var framework = EventFramework.InstancePtrPtr == IntPtr.Zero ? default : EventFramework.Instance;
            var director = framework.IsNull() ? default : framework.ContentDirector;
            var list = director.IsNull() ? default : director.MapEffects;
            var count = list.IsNull() ? 0 : Math.Min((int)list.ItemCount.Get(), ContentDirector.MapEffectList.Capacity);
            var weather = manager.ActiveWeather.Get();
            if (game.TerritoryLoadState.Get() != 2 || territory != game.CurrentTerritoryTypeId.Get() ||
                !ReferenceEquals(connection, GameInterop.Connection))
                return false;

            current = new LiveEnvironment(connection, territory, manager, weather, director, list, count);
            return true;
        }

        internal bool TrySetCurrentWeather(LiveEnvironment shown, byte weather)
        {
            if (!TryReadCurrent(out var current) || !shown.IsSameRegion(current))
                return false;

            // 与 Hyperborea 的天气编辑行为一致，使用半秒过渡。
            WriteWeather(current.Manager, weather, 0.5f);
            return true;
        }

        /// <summary>读取槽位保存的状态、场景正在播放的位和最近启动位。</summary>
        internal (ushort? Recorded, ushort? Playing, ushort? LastStarted)?[] ReadMapEffectPlayback(LiveEnvironment shown, (int Index, uint LayoutId)[] slots)
        {
            var result = new (ushort? Recorded, ushort? Playing, ushort? LastStarted)?[slots.Length];
            var connection = GameInterop.Connection;
            if (connection == null || !TryReadCurrent(out var current) || !shown.IsSameLayout(current))
                return result;

            var memory = connection.Memory;
            var worldAddress = LayoutWorld.InstancePtrPtr;
            var world = worldAddress == IntPtr.Zero ? default : memory.Read<IntPtr>(worldAddress).As<LayoutWorld>();
            var active = world.IsNull() ? default : world.ActiveLayout;
            var global = active.IsNull() ? default : world.GlobalLayout;
            if (!ReferenceEquals(GameInterop.Connection, connection))
                return result;

            var reader = !active.IsNull() && memory.Read<int>(active.InitState.Ptr) >= 7
                ? new SharedGroupTimelineReader(memory, active, global)
                : null;
            for (var i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                if (slot.Index >= current.SlotCount)
                    continue;

                var item = current.MapEffects.GetItem(slot.Index);
                if (memory.Read<uint>(item.LayoutId.Ptr) != slot.LayoutId)
                    continue;

                var state = memory.Read<ushort>(item.State.Ptr);
                ushort? recorded = state != 0 || (memory.Read<byte>(item.Flags.Ptr) & ContentDirector.MapEffectItem.TimelineAppliedFlag) != 0
                    ? (ushort?)state : null;
                var playback = reader?.ReadPlayback(slot.LayoutId);
                result[i] = (recorded, playback?.Playing, playback?.LastStarted);
            }

            return ReferenceEquals(GameInterop.Connection, connection) &&
                TryReadCurrent(out var after) && current.IsSameLayout(after) &&
                (world.IsNull() || memory.Read<IntPtr>(worldAddress) == world.Ptr &&
                    world.ActiveLayout.Ptr == active.Ptr && (reader == null || world.GlobalLayout.Ptr == global.Ptr)) &&
                ReferenceEquals(GameInterop.Connection, connection)
                ? result : new (ushort? Recorded, ushort? Playing, ushort? LastStarted)?[slots.Length];
        }

        internal bool TryPlayCurrentMapEffect(LiveEnvironment shown, int slot, uint layoutId, ushort mask)
        {
            if (layoutId == 0 || !TryReadCurrent(out var current) || !shown.IsSameLayout(current) ||
                slot < 0 || slot >= current.SlotCount || current.MapEffects.GetItem(slot).LayoutId.Get() != layoutId)
                return false;

            return PlayMapEffect(current.Director, (uint)slot, mask);
        }

        internal static bool TryReadDefaultMapEffects(ContentDirector director, int requiredCount, out ushort?[] flags)
        {
            flags = Array.Empty<ushort?>();
            var list = director.IsNull() ? default : director.MapEffects;
            if (list.IsNull())
                return requiredCount == 0;

            var count = Math.Min((int)list.ItemCount.Get(), ContentDirector.MapEffectList.Capacity);
            if (count < requiredCount)
                return false;

            var defaults = new ushort?[count];
            for (var slot = 0; slot < count; slot++)
                if (list.GetItem(slot).LayoutId.Get() != 0)
                    defaults[slot] = 4;

            flags = defaults;
            return true;
        }

        /// <summary>
        /// 按实战的 EnvironmentControl 收包流程播放场地效果，其他插件可观察到与实战相同的事件。<br />
        /// · timelineIndex 为包旗标高 16 位（优先播放的掩码）；lowFlags 为低 16 位（写入槽位的状态）。<br />
        /// · 未指定 lowFlags 时按常见的相邻位组合取 timelineIndex >> 1（至少为 1），例如 00020001、00080004。<br />
        /// · 地图组尚未就绪时由原生延后播放，仍视为成功。
        /// </summary>
        public bool PlayMapEffect(uint slot, ushort timelineIndex, bool logFailure = true, ushort? lowFlags = null)
        {
            var contentDirector = EventFramework.Instance.ContentDirector;

            if (contentDirector.IsNull())
            {
                if (logFailure)
                    _host.LogWarning($"当前地图中不存在 ContentDirector，无法播放场地动画（槽位 {slot}，动画 {timelineIndex}）。");
                return false;
            }

            var directorId = _host.ZoneService.ContentDirectorId;

            if (directorId == 0 || PacketDispatcher.HandleEnvironmentControlPacketFuncPtr == IntPtr.Zero)
                return PlayMapEffect(contentDirector, slot, timelineIndex, logFailure);

            return PlayMapEffectPacket(contentDirector, directorId, slot, timelineIndex,
                lowFlags ?? DefaultLowFlags(timelineIndex), logFailure);
        }

        /// <summary>直接播放场地动画，不经过收包流程；用于恢复阶段初始状态（实战由状态快照包而非 EnvironmentControl 下发）。</summary>
        internal bool PlayMapEffectDirect(uint slot, ushort timelineIndex, bool logFailure = true)
        {
            var contentDirector = EventFramework.Instance.ContentDirector;

            if (contentDirector.IsNull())
            {
                if (logFailure)
                    _host.LogWarning($"当前地图中不存在 ContentDirector，无法播放场地动画（槽位 {slot}，动画 {timelineIndex}）。");
                return false;
            }

            return PlayMapEffect(contentDirector, slot, timelineIndex, logFailure);
        }

        /// <summary>未提供低 16 位时的默认值，与战斗日志 257 行一致。</summary>
        internal static ushort DefaultLowFlags(ushort timelineIndex) => (ushort)Math.Max(1, timelineIndex >> 1);

        private bool PlayMapEffectPacket(ContentDirector director, uint directorId, uint slot, ushort timelineIndex,
            ushort lowFlags, bool logFailure)
        {
            var effects = director.MapEffects;

            if (slot >= ContentDirector.MapEffectList.Capacity || effects.IsNull() || slot >= effects.ItemCount.Get() ||
                effects.GetItem((int)slot).LayoutId.Get() == 0)
            {
                if (logFailure)
                    _host.LogWarning($"场地效果槽位无效（槽位 {slot}，动画 {timelineIndex}）。");
                return false;
            }

            PacketDispatcher.HandleEnvironmentControlPacket(new EnvironmentControlPacket
            {
                DirectorId = directorId,
                LowFlags = lowFlags,
                HighFlags = timelineIndex,
                Index = (byte)slot
            });

            // 原生收包会无条件写入槽位状态；未写入说明 Director 编号不匹配，包被丢弃。
            var item = effects.GetItem((int)slot);
            if (item.State.Get() != lowFlags)
            {
                if (logFailure)
                    _host.LogWarning($"场地效果包未被接受（Director {directorId:X8}，槽位 {slot}，旗标 {timelineIndex:X4}{lowFlags:X4}）。");
                return false;
            }

            if ((item.Flags.Get() & ContentDirector.MapEffectItem.PendingFlag) != 0)
                _host.LogVerbose($"场地效果已登记，待地图组就绪后由原生播放（槽位 {slot}，旗标 {timelineIndex:X4}{lowFlags:X4}）。");

            return true;
        }

        private bool PlayMapEffect(ContentDirector director, uint slot, ushort timelineIndex, bool logFailure = true)
        {
            bool success = director.PlayMapEffectTimeline(slot, timelineIndex);

            if (!success && logFailure)
            {
                _host.LogWarning($"播放场地动画失败（槽位 {slot}，动画 {timelineIndex}）。");
            }

            return success;
        }

        public void SetBgm(ushort songId)
        {
            const uint eventScene = 0;
            if (songId == 0)
                BGMSystem.Instance().ResetBGM(eventScene);
            else
                BGMSystem.SetBGM(songId, eventScene);
        }

        internal void FadeScreen(bool toBlack, uint frames)
            => Framework.Instance.UIModule.FadeMiddle(toBlack, frames);
    }

    internal readonly struct LiveEnvironment
    {
        private readonly GameConnection _connection;

        internal LiveEnvironment(GameConnection connection, uint territoryId, EnvManager manager, byte weatherId,
            ContentDirector director, ContentDirector.MapEffectList mapEffects, int slotCount)
        {
            _connection = connection;
            TerritoryId = territoryId;
            Manager = manager;
            WeatherId = weatherId;
            Director = director;
            MapEffects = mapEffects;
            SlotCount = slotCount;
        }

        internal uint TerritoryId { get; }
        internal EnvManager Manager { get; }
        internal byte WeatherId { get; }
        internal ContentDirector Director { get; }
        internal ContentDirector.MapEffectList MapEffects { get; }
        internal int SlotCount { get; }

        internal bool IsSameRegion(LiveEnvironment other) => ReferenceEquals(_connection, other._connection) &&
            TerritoryId == other.TerritoryId && Manager.Ptr == other.Manager.Ptr;

        internal bool IsSameLayout(LiveEnvironment other) => IsSameRegion(other) &&
            Director.Ptr == other.Director.Ptr && MapEffects.Ptr == other.MapEffects.Ptr && SlotCount == other.SlotCount;
    }
}
