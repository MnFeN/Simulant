using System;
using System.Runtime.InteropServices;

namespace Simulant.Game.FFCS.Client.Game.Control
{
    // 原生 Client::Game::Control::ActionTimelineSequencer，无基类，大小 0x1F0。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Control/ActionTimelineSequencer.cs
    // Client::Game::Control::ActionTimelineSequencer
    // ctor "E8 ?? ?? ?? ?? 48 8D 8B ?? ?? ?? ?? E8 ?? ?? ?? ?? BE ?? ?? ?? ?? 48 89 AB"
    public struct ActionTimelineSequencer : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        // starting from 0x10 is a 0x60-sized struct containing animation request info?! can be passed as a3 to PlayTimeline
        // FFCS 未声明请求布局。
        // 国服 7.59 的 PlayTimeline 查表后将 a3 传给组装函数，
        // 后者只拷贝请求的数据字段，空指针分支给出默认值。优先级为 -1 时取动作表的优先级。
        // Sequencer 内嵌请求位于 0x10 至 0x70 之间，其删除析构函数也按 0x60 释放。
        // 沿播放参数的 0x14 跟到 SchedulerTimeline 的 0x23C，
        // 启动时该值用于定位 TimelineController.CurrentTimestamp，单位为 TMB 帧（每秒 30 帧）。
        [StructLayout(LayoutKind.Explicit, Size = 0x60)]
        private struct TimelineRequest
        {
            [FieldOffset(0x24)] internal float Speed;
            [FieldOffset(0x28)] internal float StartFrame;
            [FieldOffset(0x2C)] internal float EndFrame;
            [FieldOffset(0x38)] internal ulong TargetId;
            [FieldOffset(0x44)] internal int Priority;
            [FieldOffset(0x48)] internal int A48;
            [FieldOffset(0x4C)] internal byte A4C;
        }

        public Character.Character Parent => Ptr.ReadPtr(0x1C8).As<Character.Character>();

        // Determines which slot the timeline belongs in and then plays it on that slot
        [SigPattern("E8 * * * * 4C 8B BC 24 ? ? ? ? 4C 8D 9C 24 ? ? ? ? 49 8B 5B 40")]
        public static IntPtr PlayTimelineFuncPtr { get; set; }

        public void PlayTimeline(ushort actionTimelineId, IntPtr a3 = default)
            => PlayTimelineFuncPtr.Call(Ptr, actionTimelineId, a3);

        /// <summary>按原生空请求的默认值组装参数，仅指定播放起始帧。</summary>
        internal void PlayTimelineFromFrame(ushort actionTimelineId, float startFrame)
        {
            var request = new TimelineRequest
            {
                Speed = 1,
                StartFrame = startFrame,
                EndFrame = -1,
                TargetId = 0xE0000000,
                Priority = -1,
                A48 = -1,
                A4C = 0xFF
            };
            PlayTimelineFuncPtr.Call(Ptr, actionTimelineId, RemoteInput.Struct(request));
        }
    }
}
