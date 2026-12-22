using Simulant.Game;
using System;

namespace Simulant.Game.FFCS.Client.LayoutEngine
{
    // Client::LayoutEngine::LayoutWorld
    //   Client::LayoutEngine::IManagerBase
    //     Client::System::Common::NonCopyable
    // Size = 0x240
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/LayoutEngine/LayoutWorld.cs
    /// <summary>
    /// Root level manager for 'layouts' (loaded levels with static geometry).
    /// </summary>
    public struct LayoutWorld : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        [SigPattern("48 8B D1 48 8B 0D * * * * 48 85 C9 74 0A")] // isPointer: true
        public static IntPtr InstancePtrPtr { get; set; }

        [SigPattern("E8 * * * * 48 85 C0 0F 84 ?? ?? ?? ?? 48 8B 10 48 8B C8 FF 92 ?? ?? ?? ?? 8B 4E 04")]
        internal static IntPtr GetLayoutInstanceFuncPtr { get; set; }

        [SigPattern("40 53 55 56 57 41 54 41 55 41 56 41 57 48 81 EC ?? ?? ?? ?? 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 84 24 ?? ?? ?? ?? 4D 8B E0")]
        internal static IntPtr AddRsvStringFuncPtr { get; set; }

        [SigPattern("48 89 5C 24 ?? 48 89 6C 24 ?? 48 89 74 24 ?? 48 89 7C 24 ?? 41 56 48 83 EC 50 48 8B 99")]
        internal static IntPtr AddRsfEntryFuncPtr { get; set; }

        public static LayoutWorld Instance()
            => InstancePtrPtr.ReadPtr().As<LayoutWorld>();

        public LayoutManager GlobalLayout => Ptr.ReadPtr(0x18).As<LayoutManager>();
        public LayoutManager ActiveLayout => Ptr.ReadPtr(0x20).As<LayoutManager>();

        internal bool AddRsvString(string rsvString, byte[] resolvedString)
            => AddRsvStringFuncPtr.Call<bool>(Ptr, RemoteInput.CString(rsvString), RemoteInput.FromBytes(resolvedString),
                new UIntPtr((uint)resolvedString.Length));

        internal bool AddRsfEntry(ulong indexHash, byte[] rsfData)
        {
            if (rsfData.Length != 64)
                throw new ArgumentException("RSF 数据必须恰好为 64 字节。", nameof(rsfData));

            return AddRsfEntryFuncPtr.Call<bool>(Ptr, indexHash, RemoteInput.FromBytes(rsfData));
        }

        /// <remarks> Tries to get it from <see cref="ActiveLayout"/> first, then from <see cref="GlobalLayout"/>. </remarks>
        internal ILayoutInstance GetLayoutInstance(InstanceType instanceType, uint instanceId, uint subId = 0)
            => GetLayoutInstanceFuncPtr.Call<IntPtr>(Ptr, instanceType, instanceId, subId).As<ILayoutInstance>();
    }
}
