using System.Numerics;
using System.Runtime.InteropServices;

namespace Simulant.Game.NetworkC2S
{
    // 国服 7.58（2026.11.03.0000.0000），FFCS 未定义。
    // 从 ActionManager.UseActionLocation 的三个构包分支核对。
    // 三种请求共用前部字段，按描述符中的长度选择尾部布局。CastProc 取自 GetAdjustedCastTime 的 outOptProc。
    /// <summary>三种技能请求的正文布局。</summary>
    [StructLayout(LayoutKind.Explicit, Size = Size)]
    internal struct ActionBody
    {
        /// <summary>普通技能的正文字节数。</summary>
        internal const int NormalSize = 0x20;
        /// <summary>地面技能的正文字节数。</summary>
        internal const int GroundSize = 0x18;
        /// <summary>最长技能请求的正文字节数。</summary>
        internal const int Size = 0x28;

        /// <summary>客户端调整后的动作 ID。</summary>
        [FieldOffset(0x00)] internal uint ActionId;
        /// <summary>GetAdjustedCastTime 写出的咏唱修正。</summary>
        [FieldOffset(0x04)] internal byte CastProc;
        /// <summary>包内的动作类型。</summary>
        [FieldOffset(0x05)] internal byte ActionType;
        /// <summary>技能请求序号。</summary>
        [FieldOffset(0x06)] internal ushort SourceSequence;
        /// <summary>压缩后的施法者朝向。</summary>
        [FieldOffset(0x08)] internal ushort Rotation;
        /// <summary>压缩后的动作朝向。</summary>
        [FieldOffset(0x0A)] internal ushort Facing;
        /// <summary>地面请求的原生落点。</summary>
        [FieldOffset(0x0C)] internal Vector3 GroundPosition;
        /// <summary>普通或带目标地面请求的完整目标身份。</summary>
        [FieldOffset(0x10)] internal ulong TargetId;
        /// <summary>普通技能的附加参数。</summary>
        [FieldOffset(0x18)] internal uint ExtraParam;
        /// <summary>带目标地面请求的原生落点。</summary>
        [FieldOffset(0x18)] internal Vector3 TargetedGroundPosition;
    }
}
