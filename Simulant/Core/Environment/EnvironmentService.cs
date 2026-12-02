using Simulant.Game;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.Game.Event;
using Simulant.Game.FFCS.Client.Game.InstanceContent;
using Simulant.Game.FFCS.Client.Game.Network;
using Simulant.Game.FFCS.Client.Graphics.Environment;
using Simulant.Game.FFCS.Client.LayoutEngine;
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
                ushort? recorded = state != 0 || item.IsTimelineApplied.Get()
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
        /// 按收包的顶层子函数播放场地效果，以便其他插件检测到事件。地图组尚未就绪时由原生延后播放。<br />
        /// 仅应用于模拟流程中，不应用于地图或阶段的初始化。
        /// </summary>
        /// <remarks>
        /// <paramref name="directorId"/> 为当前副本的完整事件 ID。<br />
        /// 以 ACT 日志 <c>00020001:0F</c> 为例。<br />
        /// · <paramref name="slot"/> 为从 0 开始的槽位索引 <c>0x0F</c>。<br />
        /// · <paramref name="playTimelineMask"/> 为优先播放的动画掩码 <c>0x0002</c>，为 0 时只更新状态。<br />
        /// · <paramref name="saveTimelineMask"/> 为写入槽位的状态掩码 <c>0x0001</c>，供重试和延后补播使用。
        /// </remarks>
        internal void PlayMapEffect(uint directorId, uint slot, ushort playTimelineMask, ushort saveTimelineMask)
        {
            var eventFramework = EventFramework.Instance;
            eventFramework.ContentDirector
                .ThrowIfNull($"当前地图中不存在 ContentDirector，无法播放场地动画（槽位 {slot}，动画 {playTimelineMask}）。");

            // ContentDirector.ApplyMapEffect 的优先播放分支会先按索引访问槽位，再检查 ItemCount。
            if (slot >= ContentDirector.MapEffectList.Capacity)
                throw new ArgumentOutOfRangeException(nameof(slot), $"指定的 MapEffect 槽位 #{slot} 超出范围 {ContentDirector.MapEffectList.Capacity}。");

            eventFramework.HandleMapEffectPacket(new MapEffectPacket
            {
                EventId = directorId,
                State = saveTimelineMask,
                TimelineIndex = playTimelineMask,
                Index = (byte)slot
            });
        }

        /// <summary>直接播放场地动画，用于阶段初始化、模拟启停时还原初始状态和调试预览。机制演出使用 PlayMapEffect。</summary>
        internal bool PlayMapEffectDirect(uint slot, ushort playTimelineMask, bool logFailure = true)
            => PlayMapEffectDirect(EventFramework.Instance.ContentDirector, slot, playTimelineMask, logFailure);

        internal bool PlayMapEffectDirect(ContentDirector director, uint slot, ushort playTimelineMask, bool logFailure = true)
        {
            // 原生入口直接读取 MapEffects 的槽位，调用前确认槽位已配置。
            var effects = director.IsNull() || slot >= ContentDirector.MapEffectList.Capacity ? default : director.MapEffects;
            bool success = !effects.IsNull() && slot < effects.ItemCount.Get() && effects.GetItem((int)slot).LayoutId.Get() != 0 &&
                director.PlayMapEffectTimeline(slot, playTimelineMask);

            if (!success && logFailure)
                _host.LogWarning($"播放场地动画失败（槽位 {slot}，动画 {playTimelineMask}）。");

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
