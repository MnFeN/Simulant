using Simulant.Game.FFCS.Client.Game.Event;
using Simulant.Game.FFCS.Client.Game.Network;
using System;

namespace Simulant.Game.FFCS.Client.Network
{
    public partial struct PacketDispatcher
    {
        // 国服 2026.11.03.0000.0000：EnvironmentControl 收包分支调用的函数（RVA 0xB82670）。
        // 公共副本有一个同形函数（读取 EventFramework+0x98），两者只差 Director 偏移，因此保留 0x158 作为区分。
        // 第二条签名沿用 KodakkuAssist 的定位方式：上层包装函数尾部跳转到此入口。
        [SigPattern(
            "48 89 5C 24 ?? 57 48 83 EC ?? 48 8B F9 48 8B DA 48 8B 89 58 01 00 00 48 85 C9 74 ?? 48 8B 01 FF 50",
            "E9 * * * * CC CC CC CC CC CC CC CC CC CC CC CC CC CC CC CC CC CC 40 53 48 83 EC 20 48 8B D9 E8 ?? ?? ?? ?? 48 8B C8 E8 ?? ?? ?? ?? 48 85 C0 74 10")]
        public static IntPtr HandleEnvironmentControlPacketFuncPtr { get; set; }

        /// <summary>通过客户端原生收包函数应用场地效果；地图组未就绪时由原生延后播放。</summary>
        public static void HandleEnvironmentControlPacket(EnvironmentControlPacket packet)
        {
            var function = HandleEnvironmentControlPacketFuncPtr;

            if (function == IntPtr.Zero)
                throw new InvalidOperationException("原生场地效果函数尚未定位。");

            var framework = EventFramework.Instance;

            if (framework.Ptr == IntPtr.Zero)
                throw new InvalidOperationException("EventFramework 尚未初始化。");

            function.Call(framework.Ptr, RemoteInput.Struct(packet));
        }
    }
}
