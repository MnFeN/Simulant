using System;
using System.Runtime.InteropServices;

namespace Simulant.Game.FFCS.Client.Game.Character
{
    // 原生 Client::Game::Character::DrawDataContainer，继承 ContainerInterface，大小 0x268。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Character/DrawDataContainer.cs
    /// <summary>角色的武器、装备与自定义外观数据。</summary>
    public struct DrawDataContainer : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        // _weaponData 从 0x10 起，共 3 项。按各槽位取得对应内嵌对象的视图。
        internal DrawObjectData Weapon(WeaponSlot slot) => Ptr.As<DrawObjectData>(0x10 + (int)slot * DrawObjectData.Size);

        // 2026.11.03.0000.0000：
        // 在 HandleGearsetDrawDataPacket 中核对主副手调用，武器模型按 64 位值传入。
        // 入口使用槽位索引乘 0x70 后读取 _weaponData。
        [SigPattern("E8 * * * * 4C 8B 45 7F")]
        internal static IntPtr LoadWeaponFuncPtr { get; set; }

        internal void LoadWeapon(WeaponSlot slot, WeaponModelId weaponData, byte redrawOnEquality, byte a5,
            byte skipGameObject, byte a7, bool a8)
            => LoadWeaponFuncPtr.Call(Ptr, slot, weaponData.Value, redrawOnEquality, a5, skipGameObject, a7, a8);

        // 一次读取后由快照解码，避免为十个装备槽分别跨进程读取。
        public byte[] ReadAppearanceData() => Ptr.ReadBytes(0x268);

        internal enum WeaponSlot : uint
        {
            MainHand = 0, // WEAPON_SLOT_MAIN
            OffHand = 1, // WEAPON_SLOT_SUB
        }
    }

    internal struct DrawObjectData : IMemoryObject
    {
        internal const int Size = 0x70;
        public IntPtr Ptr { get; set; }

        internal MemoryField<WeaponModelId> ModelId => Ptr.Field<WeaponModelId>(0x00);
    }

    [StructLayout(LayoutKind.Explicit, Size = 8)]
    internal struct WeaponModelId
    {
        [FieldOffset(0)] internal ulong Value;
    }
}
