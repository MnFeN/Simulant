using Simulant.Game.FFCS.Client.Game.Gauge;
using System;
using System.Runtime.InteropServices;

namespace Simulant.Game.FFCS.Client.Game
{
    // 原生 Client::Game::JobGaugeManager，无基类，大小 0x60。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/JobGaugeManager.cs
    internal struct JobGaugeManager : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        [SigPattern("48 8D 0D * * * * E8 ?? ?? ?? ?? B8 ?? ?? ?? ?? 66 3B F0")]
        internal static IntPtr InstancePtr { get; set; }
        internal static JobGaugeManager Instance() => InstancePtr.As<JobGaugeManager>();

        // FFCS 未声明，已在国服 2026.11.03.0000.0000 核对。
        // 从实时 IPC 分发的 ActorGauge 分支找到传入 JobGaugeManager 和负载的调用。
        // 职业相同时调用 CurrentGauge 的第 3 个虚槽更新量谱（从 0 起）。
        // 职业变化时走另一分支，按新职业重建量谱并更新 ClassJobId。

        // 白魔回放的自然发花记录将计时写为 0，增加蓝花层数并保留血百合层数。
        [SigPattern("48 8D 57 10 48 8D 0D ? ? ? ? E8 * * * * E9 ? ? ? ? 4C 8D 47 10 8B D6")]
        internal static IntPtr ApplyGaugePacketFuncPtr { get; set; }

        // FFCS 未声明。国服/国际服 7.58。
        // 原生入口读取负载首字节并与 ClassJobId 比较。
        // 封送缓冲区沿用国服 7.58 回放中 16 字节的 ActorGauge 负载。
        [StructLayout(LayoutKind.Explicit, Size = 0x10)]
        private struct GaugePacket
        {
            [FieldOffset(0x00)] internal byte ClassJob;
        }

        /// <summary>以指定职业发出初始量谱更新，复用原生职业切换分支。</summary>
        internal void InitializeGauge(Character.Job job)
            => ApplyGaugePacketFuncPtr.Call(Ptr, RemoteInput.Struct(new GaugePacket { ClassJob = (byte)job }));

        // FFCS 未声明。国服 2026.11.03.0000.0000 的 ActorGauge 负载，与实时分发和回放共用。
        // 白魔分支可从上述入口进入 CurrentGauge 的虚槽，结合回放的 16 字节负载核对字段。
        [StructLayout(LayoutKind.Explicit, Size = 0x10)]
        private struct WhiteMageGaugePacket
        {
            [FieldOffset(0x00)] internal byte ClassJob;
            [FieldOffset(0x04)] internal short LilyTimer;
            [FieldOffset(0x06)] internal byte Lily;
            [FieldOffset(0x07)] internal byte BloodLily;
        }

        /// <summary>按原生量谱收包路径开一朵蓝花。</summary>
        internal void ApplyMatureBlueLily(byte blueLilies, byte bloodLilies)
            => ApplyGaugePacketFuncPtr.Call(Ptr, RemoteInput.Struct(new WhiteMageGaugePacket
            {
                ClassJob = (byte)Character.Job.WHM,
                LilyTimer = 0,
                Lily = blueLilies,
                BloodLily = bloodLilies
            }));

        internal IntPtr CurrentGauge => Ptr.ReadPtr();
        internal BlackMageGauge BlackMage => Ptr.As<BlackMageGauge>(0x08);
        internal MemoryField<byte> ClassJobId => Ptr.Field<byte>(0x58);
    }
}
