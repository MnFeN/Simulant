using System;

namespace Simulant.Game.FFCS.Client.Game.UI
{
    // 原生 Client::Game::UI::PlayerState，无基类，大小 0x928。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/UI/PlayerState.cs
    internal struct PlayerState : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        [SigPattern("48 8D 0D * * * * E8 ?? ?? ?? ?? 84 C0 75 06 F6 43 18 02")]
        internal static IntPtr InstancePtr { get; set; }
        internal static PlayerState Instance() => InstancePtr.As<PlayerState>();

        internal MemoryField<bool> IsLoaded => Ptr.Field<bool>(0x00);
        internal MemoryField<uint> EntityId => Ptr.Field<uint>(0x64);
        internal MemoryField<ulong> ContentId => Ptr.Field<ulong>(0x68);
        /// <remarks> Row Id of ClassJob sheet </remarks>
        internal MemoryField<byte> CurrentClassJobId => Ptr.Field<byte>(0x7E);
        internal MemoryField<short> CurrentLevel => Ptr.Field<short>(0x88);

        /// <remarks> Index is ExpArrayIndex from the ClassJob sheet. </remarks>
        internal MemoryArray<short> _classJobLevels => Ptr.ArrayField<short>(0x8A, 35);

        internal MemoryArray<int> _attributes => Ptr.ArrayField<int>(0x1A8, 74);

        // 从 PlayerClassInfo 处理函数追到当前等级更新，两枚标志随等级一并置位。
        internal MemoryField<bool> TrackedTraitUnlocksDirty => Ptr.Field<bool>(0x910);
        internal MemoryField<bool> TrackedActionUnlocksDirty => Ptr.Field<bool>(0x911);

        // 项目便捷访问器，按属性枚举读写数组元素。
        public MemoryField<int> GetAttribute(PlayerAttribute attribute) => _attributes[(int)attribute];

        // FFCS 未声明。国服 7.58（2026.11.03.0000.0000）：从处理本机职业和等级更新的收包函数出发，
        // 沿同步等级更新后读取负载职业字节的调用定位。该入口更新 CurrentClassJobId、缓存的 ClassJob 表行
        // 和界面职业数值。常规转职收包也会调用此入口，随后独立发出界面 ClassJobChange 通知。
        [SigPattern("0F B6 13 48 8D 0D ?? ?? ?? ?? E8 * * * * 0F B7 53 02")]
        internal static IntPtr SetCurrentClassJobFuncPtr { get; set; }

        internal void SetCurrentClassJob(byte classJob) => SetCurrentClassJobFuncPtr.Call(Ptr, classJob);

        // FFCS 未声明。国服 7.58（2026.11.03.0000.0000）：从处理本机职业和等级更新的收包函数出发，
        // 沿 PlayerState.GetClassJobLevel 的同步等级比较分支找到接收该等级的调用。
        // 函数写入 SyncedLevel、按真实职业等级更新 IsLevelSynced，并通知界面刷新。
        [SigPattern("0F B7 53 06 48 8D 0D ?? ?? ?? ?? E8 * * * * 0F B6 13 48 8D 0D ?? ?? ?? ?? 44 8B 43 08")]
        internal static IntPtr SetSyncedLevelFuncPtr { get; set; }

        internal void SetSyncedLevel(ushort level)
            => SetSyncedLevelFuncPtr.Call(Ptr, level);
    }

    /// <remarks>
    /// Mirrors BaseParam sheet values for ease of lookup
    /// </remarks>
    public enum PlayerAttribute : uint
    {
        Strength = 1,
        Dexterity = 2,
        Vitality = 3,
        Intelligence = 4,
        Mind = 5,
        Piety = 6,
        HealthPoints = 7,
        MagicPoints = 8,
        TacticalPoints = 9,
        GatheringPoints = 10,
        CraftingPoints = 11,
        PhysicalDamage = 12,
        MagicDamage = 13,
        Delay = 14,
        AdditionalEffect = 15,
        AttackSpeed = 16,
        BlockRate = 17,
        BlockStrength = 18,
        Tenacity = 19,
        AttackPower = 20,
        Defense = 21,
        DirectHitRate = 22,
        Evasion = 23,
        MagicDefense = 24,
        CriticalHitPower = 25,
        CriticalHitResilience = 26,
        CriticalHit = 27,
        CriticalHitEvasion = 28,
        SlashingResistance = 29,
        PiercingResistance = 30,
        BluntResistance = 31,
        ProjectileResistance = 32,
        AttackMagicPotency = 33,
        HealingMagicPotency = 34,
        EnhancementMagicPotency = 35,
        ElementalBonus = 36,
        FireResistance = 37,
        IceResistance = 38,
        WindResistance = 39,
        EarthResistance = 40,
        LightningResistance = 41,
        WaterResistance = 42,
        MagicResistance = 43,
        Determination = 44,
        SkillSpeed = 45,
        SpellSpeed = 46,
        /// <remarks>
        /// 从 GetAdjustedCastTime 与 GetAdjustedRecastTime 沿速度修正分支进入 PlayerState 的属性读取函数，
        /// 两处都用该属性作为百分比乘数。 
        /// 实时 PlayerStats 收包按 BaseParam 的映射调用属性写入函数。
        /// </remarks>
        Haste = 47, 
        Morale = 48,
        Enmity = 49,
        EnmityReduction = 50,
        DesynthesisSkillGain = 51,
        EXPBonus = 52,
        Regen = 53,
        SpecialAttribute = 54,
        MainAttribute = 55,
        SecondaryAttribute = 56,
        SlowResistance = 57,
        PetrificationResistance = 58,
        ParalysisResistance = 59,
        SilenceResistance = 60,
        BlindResistance = 61,
        PoisonResistance = 62,
        StunResistance = 63,
        SleepResistance = 64,
        BindResistance = 65,
        HeavyResistance = 66,
        DoomResistance = 67,
        ReducedDurabilityLoss = 68,
        IncreasedSpiritbondGain = 69,
        Craftsmanship = 70,
        Control = 71,
        Gathering = 72,
        Perception = 73,
    }
}
