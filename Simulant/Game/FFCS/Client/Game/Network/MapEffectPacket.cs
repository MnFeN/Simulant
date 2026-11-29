using System.Runtime.InteropServices;

namespace Simulant.Game.FFCS.Client.Game.Network
{
    // MapEffectPacket，无基类。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Network/MapEffectPacket.cs
    // 2026.11.03.0000.0000：从 PacketDispatcher.HandleMapEffectPacket 沿 EventFramework 转发核对字段，
    // EventId 与当前副本事件 ID 比较，Index、State、TimelineIndex 随后传入 ContentDirector.ApplyMapEffect。
    [StructLayout(LayoutKind.Explicit, Size = 0x10)]
    public struct MapEffectPacket
    {
        /// <summary>场地效果所属的副本事件 ID。客户端核对它与当前 ContentDirector 的事件 ID 是否一致。</summary>
        /// <remarks>本项目内也称 directorId，如 0x8003XXXX。</remarks>

        [FieldOffset(0x00)]
        public uint EventId;

        /// <summary>写入目标槽位的状态掩码，供优先动画播放失败时重试，也供延后补播使用。通常此值不会立即影响视觉效果。</summary>
        /// <remarks>本项目内也称 saveTimelineMask。ACT 日志 00020001:0F 中的 0x0001。</remarks>

        [FieldOffset(0x04)]
        public ushort State;

        /// <summary>优先播放的动画掩码，为 0 时只更新状态。</summary>
        /// <remarks>本项目内也称 playTimelineMask。ACT 日志 00020001:0F 中的 0x0002。</remarks>

        [FieldOffset(0x06)]
        public ushort TimelineIndex;

        /// <summary>目标场地效果在 ContentDirector.MapEffects 中从 0 开始的槽位索引。</summary>
        /// <remarks>本项目内也称 slot；ACT 日志 00020001:0F 中的 0x0F。</remarks>

        [FieldOffset(0x08)]
        public byte Index;
    }
}
