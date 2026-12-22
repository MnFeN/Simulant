using Simulant.Game.FFCS.Client.Game.Object;
using System.Runtime.InteropServices;

namespace Simulant.Game.FFCS.Client.Game.Network
{
    // FFCS 未声明此包结构。国服 7.58、7.59 从 PacketDispatcher.HandleNPCYellPacket
    // 对照 NpcYell.QueueYell 写入的 NpcYellSlot，包内名称和喊话行号的顺序与槽位相反。
    // 收包入口将 0x10 起的四个消息参数一起复制到槽位。当前喊话不带参数，保留全零。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/UI/NpcYell.cs
    [StructLayout(LayoutKind.Explicit, Size = 0x20)]
    internal struct NpcYellPacket
    {
        [FieldOffset(0x00)]
        internal GameObjectId Speaker;
        [FieldOffset(0x08)]
        internal uint NameId;
        [FieldOffset(0x0C)]
        internal ushort NpcYellRowId;
    }
}
