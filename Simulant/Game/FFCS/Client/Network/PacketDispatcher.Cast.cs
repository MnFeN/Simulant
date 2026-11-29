using Simulant.Game.FFCS.Client.Game.Network;
using System;

namespace Simulant.Game.FFCS.Client.Network
{
    public partial struct PacketDispatcher
    {
        // 国服 2026.11.03.0000.0000：ActorCast 收包分支调用的函数（RVA 0xB37D70），台服 2026.11.15 同一签名唯一命中。
        // 只在 CharacterManager 的 100 个网络角色槽中按 EntityId 查找角色，本地 ClientObjectManager 对象会被忽略。
        // 非本机角色：写 CastInfo（含技能表追加咏唱）、生成原生预兆、通知 Director。
        // 本机角色：只生成预兆，读条由 ActionManager 负责。
        [SigPattern("40 53 57 48 81 EC ?? ?? ?? ?? 48 8B FA 8B D1")]
        public static IntPtr HandleActorCastPacketFuncPtr { get; set; }

        /// <summary>通过客户端原生收包函数开始读条，其他插件可观察到与实战相同的 ActorCast。</summary>
        public static void HandleActorCastPacket(uint entityId, ActorCastPacket packet)
        {
            var function = HandleActorCastPacketFuncPtr;

            if (function == IntPtr.Zero)
                throw new InvalidOperationException("原生读条函数尚未定位。");

            function.Call(entityId, RemoteInput.Struct(packet));
        }
    }
}
