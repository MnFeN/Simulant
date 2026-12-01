using System;

namespace Simulant.Game.FFCS.Client.UI.Misc
{
    // Client::UI::Misc::RaptureHotbarModule
    //   Client::UI::Misc::UserFileManager::UserFileEvent
    //   Client::System::Input::InputData::InputCodeModifiedInterface
    // 大小 0x2B3F8。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/UI/Misc/RaptureHotbarModule.cs
    internal struct RaptureHotbarModule : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        /// <summary>
        /// Set in RaptureHotbarModule's ReadFile after all processing/loading appears to have been completed.
        /// Might also (probably does?) signify all migrations and version checks have been completed and everything
        /// is stable.
        /// </summary>
        internal MemoryField<bool> ModuleReady => Ptr.Field<bool>(0x58);

        /// <summary>
        /// The ID of the ClassJob associated with the currently-active hotbars.
        /// </summary>
        /// <remarks>
        /// Can have a bit set at 0x80 if <see cref="ModuleReady"/> is false, though the meaning of this flag is unclear.
        /// </remarks>
        internal MemoryField<byte> ActiveHotbarClassJobId => Ptr.Field<byte>(0x59);

        /// <summary>
        /// Appears to be set if <c>HOTBAR.DAT</c> was loaded from disk successfully. Set to 0 if decryption fails or
        /// the file read errors out. Does not appear to track migration state. Set in ReadFile.
        /// </summary>
        internal MemoryField<bool> DatFileLoadedSuccessfully => Ptr.Field<bool>(0x5A);

        [SigPattern("E8 * * * * FF C7 83 FF 12 7C EA")]
        internal static IntPtr LoadSavedHotbarFuncPtr { get; set; }

        /// <summary>
        /// Loads the specified saved hotbar from <see cref="SavedHotbars"/> into the live hotbar. Will automatically
        /// respect PVP mode. Will not reload from disk.
        /// </summary>
        /// <param name="classJobId">The ClassJob ID to retrieve a hotbar from.</param>
        /// <param name="hotbarId">The hotbar ID to retrieve.</param>
        internal void LoadSavedHotbar(uint classJobId, uint hotbarId)
            => LoadSavedHotbarFuncPtr.Call(Ptr, classJobId, hotbarId);
    }
}
