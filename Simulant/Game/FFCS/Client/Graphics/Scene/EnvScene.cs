using System;

namespace Simulant.Game.FFCS.Client.Graphics.Scene
{
    // Client::Graphics::Scene::EnvScene
    // Created by the LayoutEnvironment
    // 无基类，大小 0x8F0。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Graphics/Scene/EnvScene.cs
    public struct EnvScene : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        // FFCS 未声明。国服 7.59。沿 EnvManager 单例的交叉引用找到逐帧读取 EnvScene 的环境更新函数。
        // +0xC0 非零时，先将 +0x80 的浮点秒数复制到 EnvManager.DayTimeSeconds，再更新天气与光照。
        // 场景加载时这两项分别来自 SCN1 场景设置的 +0x3A 和 +0x3C。
        public MemoryField<float> FixedTimeSeconds => Ptr.Field<float>(0x80);
        public MemoryField<bool> IsTimeFixed => Ptr.Field<bool>(0xC0);
    }
}
