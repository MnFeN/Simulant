using Simulant.Game.FFCS.Client.LayoutEngine.Node;
using System;

namespace Simulant.Game.FFCS.Client.LayoutEngine.Group
{
    // Client::LayoutEngine::Group::SharedGroupLayoutInstance
    //   Client::LayoutEngine::ILayoutInstance
    //   Client::System::Resource::ResourceEventListener
    // https://github.com/aers/FFXIVClientStructs/blob/aad0de66f0a6b49f257d224499dd685ceba567da/FFXIVClientStructs/FFXIV/Client/LayoutEngine/Group/SharedGroupLayoutInstance.cs
    internal struct SharedGroupLayoutInstance : IMemoryObject
    {
        // 从 FFCS 的 FixedSizeArray16<byte> _timelineIndices 取长度，供项目的 MemoryArray 使用。
        internal const int TimelineSlotCount = 16;

        // 项目的远程内存视图。ILayoutInstance 是上游声明的首个基类。
        public IntPtr Ptr { get; set; }

        internal ILayoutInstance LayoutInstance => Ptr.As<ILayoutInstance>();
        internal ChildNodeContainer Instances => Ptr.As<ChildNodeContainer>(0x080);
        internal TimeLineContainer TimeLineContainer => Ptr.As<TimeLineContainer>(0x0D0);
        internal MemoryField<uint> PrefabFlags2 => Ptr.Field<uint>(0x12C);
        internal MemoryArray<byte> TimelineIndices => Ptr.ArrayField<byte>(0x154, TimelineSlotCount);

        // FFCS 未声明。国服/国际服 7.58。
        // PlayTimeline 及处理待播放时间轴的入口在查到时间轴后写入 +0x138 的低四位，并设置 PrefabFlags2 的 bit 0。
        // 构造函数清除此标记。FFCS 的 PlayingTimelineIndex（+0x16D）用于加载前排队。
        internal const uint LastStartedTimelineFlag = 1;
        internal MemoryField<uint> LastStartedTimelineState => Ptr.Field<uint>(0x138);

        [SigPattern("E8 * * * * EB ?? 41 80 F9")]
        internal static IntPtr StopTimelineFuncPtr { get; set; }

        [SigPattern("E8 * * * * 0F B6 B6")]
        internal static IntPtr PlayTimelineFuncPtr { get; set; }

        /// <summary> Stops this timeline's playback. </summary>
        /// <param name="index">Index into TimelineIndices.</param>
        internal bool StopTimeline(uint index) => StopTimelineFuncPtr.Call<bool>(Ptr, index);

        /// <summary> Start playing this timeline. </summary>
        /// <param name="index">Index into TimelineIndices.</param>
        /// <param name="a1"></param>
        internal bool PlayTimeline(uint index, uint a1) => PlayTimelineFuncPtr.Call<bool>(Ptr, index, a1);
    }
}
