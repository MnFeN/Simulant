using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.NetworkC2S;
using System;
using System.Numerics;
using CastTimeProc = Simulant.Game.FFCS.Client.Game.ActionManager.CastTimeProc;

namespace Simulant.Core
{
    internal enum ActionRequestKind
    {
        Normal,
        Ground,
        TargetedGround,
        CancelCast,
        PetCommand,
        StatusOff,
        Countdown,
        CountdownCancel
    }

    // 国服/国际服 7.58。
    // PetAction 指令行号。
    internal enum PetCommand : uint
    {
        回收 = 1,
        跟随 = 2,
        移动 = 3,
        待命 = 4,
        截击 = 5,
        等待指示 = 6
    }

    /// <summary>客户端提交的技能、宠物指令、主动取消或倒计时请求。朝向使用弧度，落点使用 ACT 坐标。</summary>
    internal sealed class ActionRequest
    {
        /// <summary>请求的布局类型。</summary>
        internal ActionRequestKind Kind { get; }

        /// <summary>请求描述符开头记录的 16 位网络 opcode。</summary>
        private ushort Opcode { get; }

        /// <summary>发送描述符中的包长，单位为字节，包含 16 字节 IPC 头和请求正文。</summary>
        private uint DescriptorLength { get; }

        /// <summary>客户端构包时写入的动作 ID 或 PetAction 行号。主动取消时为 0。</summary>
        internal uint ActionId { get; }

        /// <summary>请求中的动作类型，用于区分技能、道具等动作类别。适用于技能请求。</summary>
        internal ActionType ActionType { get; }

        /// <summary>客户端分配的 16 位技能请求序号。主动取消或宠物指令时为 0。</summary>
        internal ushort SourceSequence { get; }

        /// <summary>客户端本次采用的咏唱修正类型，取自请求正文偏移 +4。结算时据此消耗即刻咏唱等状态。</summary>
        internal CastTimeProc CastProc { get; }

        /// <summary>原生修正后的咏唱时间是否大于零，用于选择读条分支和回包动画锁。</summary>
        internal bool RequiresCast { get; set; }

        /// <summary>构包时施法者的当前朝向，单位为弧度。</summary>
        internal float Rotation { get; }

        /// <summary>客户端为本次动作计算的朝向，单位为弧度。</summary>
        internal float Facing { get; }

        /// <summary>包内完整的 64 位目标身份。仅有坐标或没有目标字段时为 <see langword="null"/>。</summary>
        internal ulong? TargetId { get; }

        /// <summary>地面技能或宠物移动的 ACT 落点，X/Y 为水平面，Z 为高度。没有坐标时为 <see langword="null"/>。</summary>
        internal Vector3? GroundPosition { get; }

        /// <summary>普通请求携带的原生附加参数，含义随动作类型而异。地面请求为 <see langword="null"/>。</summary>
        private uint? ExtraParam { get; }

        /// <summary>本机主动取消的状态编号。</summary>
        internal uint StatusId { get; }

        /// <summary>请求指定的状态来源编号。未指定来源时为空。</summary>
        internal uint? StatusSourceId { get; }

        /// <summary>倒计时请求参数，开始和取消共用发起人 ID。</summary>
        internal CountdownBody Countdown { get; }

        internal ActionRequest(ActionRequestKind kind, ushort opcode, uint descriptorLength, CountdownBody countdown)
        {
            Kind = kind;
            Opcode = opcode;
            DescriptorLength = descriptorLength;
            Countdown = countdown;
        }

        internal ActionRequest(ushort opcode, uint descriptorLength)
        {
            Kind = ActionRequestKind.CancelCast;
            Opcode = opcode;
            DescriptorLength = descriptorLength;
        }

        internal ActionRequest(ushort opcode, uint descriptorLength, uint statusId, uint? statusSourceId)
        {
            Kind = ActionRequestKind.StatusOff;
            Opcode = opcode;
            DescriptorLength = descriptorLength;
            StatusId = statusId;
            StatusSourceId = statusSourceId;
        }

        internal ActionRequest(ActionRequestKind kind, ushort opcode, uint descriptorLength, uint actionId,
            ActionType actionType, ushort sourceSequence, byte castProc, float rotation, float facing,
            ulong? targetId, Vector3? groundPosition, uint? extraParam)
        {
            Kind = kind;
            Opcode = opcode;
            DescriptorLength = descriptorLength;
            ActionId = actionId;
            ActionType = actionType;
            SourceSequence = sourceSequence;
            CastProc = (CastTimeProc)castProc;
            Rotation = rotation;
            Facing = facing;
            TargetId = targetId;
            GroundPosition = groundPosition;
            ExtraParam = extraParam;
        }

        public override string ToString()
        {
            if (Kind == ActionRequestKind.Countdown)
                return $"[开始倒计时] 0x{Opcode:X4} 长度=0x{DescriptorLength:X} 秒数={Countdown.Seconds}";

            if (Kind == ActionRequestKind.CountdownCancel)
                return $"[取消倒计时] 0x{Opcode:X4} 长度=0x{DescriptorLength:X}";

            if (Kind == ActionRequestKind.CancelCast)
                return $"[取消咏唱] 0x{Opcode:X4} 长度=0x{DescriptorLength:X}";

            if (Kind == ActionRequestKind.StatusOff)
                return $"[取消状态] 0x{Opcode:X4} 长度=0x{DescriptorLength:X} 状态={StatusId} 来源={StatusSourceId?.ToString("X8") ?? "未指定"}";

            if (Kind == ActionRequestKind.PetCommand)
            {
                var order = $"[宠物指令] 0x{Opcode:X4} 长度=0x{DescriptorLength:X} 指令={(PetCommand)ActionId} ({ActionId})";
                return GroundPosition is Vector3 destination
                    ? order + FormattableString.Invariant($" ACT 落点=({destination.X:F3}, {destination.Y:F3}, {destination.Z:F3})")
                    : order;
            }

            string label;
            switch (Kind)
            {
                case ActionRequestKind.Ground:
                    label = "地面技能";
                    break;
                case ActionRequestKind.TargetedGround:
                    label = "带目标地面技能";
                    break;
                default:
                    label = "普通技能";
                    break;
            }

            var message = $"[{label}] 0x{Opcode:X4} 长度=0x{DescriptorLength:X} 技能={ActionId} (0x{ActionId:X}) 类型={(uint)ActionType} 序号={SourceSequence}" +
                FormattableString.Invariant($" 咏唱修正={CastProc} (0x{(byte)CastProc:X2}) 施法者朝向={Rotation:F3} 动作朝向={Facing:F3}（弧度）");
            if (TargetId is ulong targetId)
                message += $" 目标=0x{targetId:X16}";
            if (GroundPosition is Vector3 position)
                message += FormattableString.Invariant($" ACT 落点=({position.X:F3}, {position.Y:F3}, {position.Z:F3})");
            if (ExtraParam is uint extraParam)
                message += $" 参数=0x{extraParam:X8}";

            return message;
        }
    }
}
