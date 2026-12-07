using Simulant.Game.FFCS.Client.Game.Network;
using System;
using System.Runtime.InteropServices;

namespace Simulant.Game.FFCS.Client.Network
{
    // Client::Network::PacketDispatcher
    //   Client::Network::Protocol::Zone::PacketReceiverCallbackInterface
    //   Client::Network::Protocol::Chat::PacketReceiverCallbackInterface
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Network/PacketDispatcher.cs
    public partial struct PacketDispatcher : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        [SigPattern("48 89 5C 24 ? 57 48 81 EC ? ? ? ? 48 8B 05 ? ? ? ? 48 33 C4 48 89 44 24 ? 0F B7 5A")]
        internal static IntPtr HandleInventoryItemUpdatePacketFuncPtr { get; set; }

        internal static void HandleInventoryItemUpdatePacket(uint targetId, InventoryItemPacket packet)
            => HandleInventoryItemUpdatePacketFuncPtr.Call(targetId, RemoteInput.Struct(packet));

        // 收包函数 SpawnPlayer 分支调用的函数
        [SigPattern(
            "48 89 5C 24 ? 57 48 81 EC ? ? ? ? 48 8B DA 8B F9 0F B6 92",
            "2D ? ? ? ? 3D ? ? ? ? 0F 87 ? ? ? ? 48 8D 15 ? ? ? ? 48 98 0F B6 84 02 ? ? ? ? 8B 8C 82 ? ? ? ? 48 03 CA FF E1 8B 4F ? 48 8B D3 E8 * * * *")]
        public static IntPtr HandleSpawnPlayerPacketFuncPtr { get; set; }

        public static void HandleSpawnPlayerPacket(uint targetId, IntPtr packetPtr) // SpawnPlayerPacket*
            => HandleSpawnPlayerPacketFuncPtr.ThrowIfZero("网络玩家生成函数尚未定位。").Call(targetId, packetPtr);

        public static void HandleSpawnPlayerPacket(uint targetId, SpawnPlayerPacket packet)
            => HandleSpawnPlayerPacketFuncPtr.ThrowIfZero("网络玩家生成函数尚未定位。")
                .Call(targetId, RemoteInput.Struct(packet));

        // 收包函数 SpawnNpc 分支调用的函数
        [SigPattern(
            "48 89 5C 24 ? 57 48 81 EC ? ? ? ? 48 8B DA 8B F9 E8 ? ? ? ? 3C ? 75 ? E8 ? ? ? ? 3C ? 75 ? 80 BB ? ? ? ? ? 75 ? 8B 05 ? ? ? ? 39 43 ? 0F 85 ? ? ? ? 0F B6 53 ? 48 8D 0D ? ? ? ? E8 ? ? ? ? 0F B6 53 ? 48 8D 0D ? ? ? ? E8 ? ? ? ? 48 8D 44 24 ? C7 44 24 ? ? ? ? ? BA ? ? ? ? 66 90 48 8D 80 ? ? ? ? ? ? ? 0F 10 4B ? 48 8D 9B ? ? ? ? 0F 11 40 ? 0F 10 43 ? 0F 11 48 ? 0F 10 4B ? 0F 11 40 ? 0F 10 43 ? 0F 11 48 ? 0F 10 4B ? 0F 11 40 ? 0F 10 43 ? 0F 11 48 ? 0F 10 4B ? 0F 11 40 ? 0F 11 48 ? 48 83 EA ? 75 ? ? ? ? 4C 8D 44 24",
            "83 E8 ? 3D ? ? ? ? 0F 87 ? ? ? ? 48 8D 15 ? ? ? ? 48 98 0F B6 84 02 ? ? ? ? 8B 8C 82 ? ? ? ? 48 03 CA FF E1 8B 4F ? 48 8B D3 E8 * * * *")]
        public static IntPtr HandleSpawnNpcPacketFuncPtr { get; set; }

        public static void HandleSpawnNpcPacket(uint targetId, SpawnNpcPacket packet)
            => HandleSpawnNpcPacketFuncPtr.ThrowIfZero("网络角色生成函数尚未定位。")
                .Call(targetId, RemoteInput.Struct(packet));

        // AnoMech 1646a706：角色删除包包含 CharacterManager 的索引，也能取消尚未消费的生成包。
        [SigPattern("48 89 5C 24 ?? 57 48 83 EC 40 0F B6 1A")]
        public static IntPtr HandleDespawnCharacterPacketFuncPtr { get; set; }

        public static void HandleDespawnCharacterPacket(DespawnCharacterPacket packet)
            => HandleDespawnCharacterPacketFuncPtr.ThrowIfZero("网络角色回收函数尚未定位。")
                .Call(0ul, RemoteInput.Struct(packet));

        // AnoMech 1646a706：EObj 专用回收，索引属于 EventObjectManager 的 40 个槽位。
        [SigPattern("40 53 48 83 EC 20 48 8B DA 48 8D 0D ?? ?? ?? ?? 0F")]
        public static IntPtr HandleDespawnObjectPacketFuncPtr { get; set; }

        public static void HandleDespawnObjectPacket(byte index)
        {
            if (index >= 40)
                throw new ArgumentOutOfRangeException(nameof(index), "EObj 索引必须为 0-39。");

            HandleDespawnObjectPacketFuncPtr.ThrowIfZero("EObj 回收函数尚未定位。")
                .Call(0u, RemoteInput.Struct(index));
        }

        // 收包函数 SpawnObject 分支调用的函数
        [SigPattern(
            "40 53 57 48 83 EC ? F6 42",
            "E8 * * * * E9 ? ? ? ? 4C 8D 47 10 41 8B D6 48 8D 0D ? ? ? ? E8 ? ? ? ? F6 05 ? ? ? ? 04 0F 85 ? ? ? ? 48 8D 57 10 41 8B CE E8 ? ? ? ? E9 ? ? ? ? 4C 8D 47 10 41 8B D6 48 8D 0D ? ? ? ? E8 ? ? ? ? F6 05 ? ? ? ? 04 0F 85 ? ? ? ? 48 8D 57 10 41 8B CE E8 ? ? ? ? E9 ? ? ? ? 48 8D 57 10 41 8B CE E8 ? ? ? ? E9 ? ? ? ? 4C 8D 47 10")]
        public static IntPtr HandleSpawnObjectPacketFuncPtr { get; set; }

        public static IntPtr HandleSpawnObjectPacket(uint targetId, SpawnObjectPacket packet)
            => HandleSpawnObjectPacketFuncPtr.Call<IntPtr>(targetId, RemoteInput.Struct(packet));

        // 收包函数 ActorMove 分支调用的函数，
        // 将 ActorMove 包的 payload 整体注册到全局实体移动管理器中，
        // 由其他消费函数统一插值处理移动
        // 仅对网络实体有效，也许以后找到方法将实体注册进网络实体列表后，可以换用这个控制假玩家的移动
        [SigPattern("48 89 5C 24 ? 57 48 83 EC ? 4C 63 05 ? ? ? ?")]
        public static IntPtr HandleActorMovePacketFuncPtr { get; set; }

        public static IntPtr HandleActorMovePacket(uint objectId, ActorMovePacket actorMovePayload)
            => HandleActorMovePacketFuncPtr.ThrowIfZero("网络角色移动函数尚未定位。")
                .Call<IntPtr>(objectId, RemoteInput.Struct(actorMovePayload));

        // 国服/国际服 7.58。签名来自 AnoMech 1646a706。
        // 沿瞬移入口的尾跳核对，原生函数清除旧移动并更新本机角色状态。
        [SigPattern("4C 8B C2 8B D1 48 8D 0D ?? ?? ?? ?? E9 ?? ?? ?? ?? CC CC CC CC CC CC CC CC CC CC CC CC CC CC CC 48 89 5C 24 08 57 48 83 EC 20 4C 63 05")]
        public static IntPtr HandleActorSetPosPacketFuncPtr { get; set; }

        public static void HandleActorSetPosPacket(uint objectId, ActorSetPosPacket packet)
            => HandleActorSetPosPacketFuncPtr.ThrowIfZero("网络角色瞬移函数尚未定位。")
                .Call(objectId, RemoteInput.Struct(packet));

        // 只在 CharacterManager 的 100 个网络角色槽中按 EntityId 查找角色，本地 ClientObjectManager 对象会被忽略。
        // 非本机角色：需要写 CastInfo（含技能表追加咏唱）、生成原生预兆、通知 Director。
        // 本机角色：只生成预兆，读条由 ActionManager 负责。
        [SigPattern("40 53 57 48 81 EC ?? ?? ?? ?? 48 8B FA 8B")]
        public static IntPtr HandleActorCastPacketFuncPtr { get; set; }

        /// <summary>通过客户端原生收包函数开始读条，其他插件可观察到与实战相同的 ActorCast。</summary>
        public static void HandleActorCastPacket(uint entityId, ActorCastPacket packet)
            => HandleActorCastPacketFuncPtr.ThrowIfZero("原生读条函数尚未定位。")
                .Call(entityId, RemoteInput.Struct(packet));

        // 国服 7.59 的 NpcYell 分支把 32 字节正文直接交给此函数。函数自行排入客户端喊话队列。
        [SigPattern("48 83 EC 68 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 44 24 50 0F 10 41 10 44 0F B7 41 0C 48 8D 44 24 40 44 8B 49 08 48 8B 11")]
        internal static IntPtr HandleNpcYellPacketFuncPtr { get; set; }

        internal static void HandleNpcYellPacket(uint speaker, uint name, ushort text)
        {
            if (HandleNpcYellPacketFuncPtr == IntPtr.Zero)
                return;

            HandleNpcYellPacketFuncPtr.Call(RemoteInput.Struct(new NpcYellPacket
            {
                Speaker = speaker,
                Name = name,
                Text = text
            }));
        }

        [StructLayout(LayoutKind.Explicit, Size = 32)]
        private struct NpcYellPacket
        {
            [FieldOffset(0x00)] internal ulong Speaker;
            [FieldOffset(0x08)] internal uint Name;
            [FieldOffset(0x0C)] internal ushort Text;
        }

        // 改为使用 EventFramework 层的入口。
        // 签名为 7.58 国服，与 7.58 国际服不符。
        // [SigPattern("E8 * * * * B0 ?? 48 8B 5C 24 ?? 48 8B 74 24 ?? 48 83 C4 ?? 5F C3 48 8B CB E8 ?? ?? ?? ?? B0 ?? 48 8B 5C 24 ?? 48 8B 74 24 ?? 48 83 C4 ?? 5F C3 48 8B CB E8 ?? ?? ?? ?? B0 ?? 48 8B 5C 24 ?? 48 8B 74 24 ?? 48 83 C4 ?? 5F C3 48 8B CB E8 ?? ?? ?? ?? B0 ?? 48 8B 5C 24 ?? 48 8B 74 24 ?? 48 83 C4 ?? 5F C3 0F B6 7B")]
        // public static IntPtr HandleMapEffectPacketFuncPtr { get; set; }
        // public static void HandleMapEffectPacket(MapEffectPacket packet);


        // 收包函数 ActorControl 等分支调用的函数
        // ActorControl 中 a5 后传参均固定为 0 (targetId 为 0xE0000000)
        // original "40 55 53 57 41 54 41 56 48 8D AC 24 ? ? ? ? B8 ? ? ? ?"
        [SigPattern("44 8B 4F ? 44 8B 47 ? 89 44 24 ? 8B 47 ? 89 44 24 ? E8 * * * *")]
        public static IntPtr HandleActorControlFuncPtr { get; set; }

        public static IntPtr HandleActorControl(uint objectId, ActorControlCategory category, uint a1, uint a2, uint a3, uint a4,
            uint a5, uint a6, uint a7, uint a8, ulong targetId, uint unk)
        {
            // 原生调用边界仍传 ushort，避免把枚举对象交给 GreyMagic 参数转换。
            // 独立目标参数按值传入完整的 GameObjectId.Id。
            return HandleActorControlFuncPtr.ThrowIfZero($"网络角色控制函数尚未定位。")
                .Call<IntPtr>(objectId, (ushort)category, a1, a2, a3, a4, a5, a6, a7, a8, targetId, unk);
        }

    }
}
