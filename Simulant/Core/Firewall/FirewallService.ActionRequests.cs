using Simulant.Game;
using Simulant.Game.FFCS.Client.Game;
using System;
using System.Numerics;

namespace Simulant.Core.Firewall
{
    internal sealed partial class FirewallService
    {
        private static ActionRequest ReadActionRequest(byte[] data, int slot, ushort executeCommandOpcode,
            ushort executeLocationCommandOpcode)
        {
            var opcode = BitConverter.ToUInt16(data, slot);
            var length = BitConverter.ToUInt32(data, slot + 4);
            var body = slot + 8;
            if (length == ExecuteCommandRequestsLength)
            {
                var command = BitConverter.ToUInt32(data, body);
                if (opcode == executeCommandOpcode && command == CancelCastCommand)
                    return new ActionRequest(opcode, length);
                if (opcode == executeCommandOpcode && command == StatusOffCommand)
                {
                    // ExecuteStatusOff 以状态编号和来源编号作为 ExecuteCommand 的第 1、3 个参数。
                    var statusId = BitConverter.ToUInt32(data, body + 4);
                    var source = BitConverter.ToUInt32(data, body + 12);
                    return new ActionRequest(opcode, length, statusId, source == 0xE0000000u ? (uint?)null : source);
                }

                // 从 UseAction 的 PetAction 分支和选点确认一路跟到各自构包入口。
                // 两种正文 +4 都是 PetAction 行号。目标命令 +0x18 携带 64 位目标，坐标命令 +0x14 起携带位置。
                if (command == PetOrderCommand && (opcode == executeCommandOpcode || opcode == executeLocationCommandOpcode))
                {
                    var hasPosition = opcode == executeLocationCommandOpcode;
                    var petAction = BitConverter.ToUInt32(data, body + 4);
                    var target = hasPosition ? (ulong?)null : BitConverter.ToUInt64(data, body + 24);
                    var position = hasPosition ? ReadRequestPosition(data, body + 20) : (Vector3?)null;
                    return new ActionRequest(ActionRequestKind.PetCommand, opcode, length, petAction, ActionType.PetAction,
                        0, 0, 0, 0, target, position, null);
                }
            }

            // 国服 2026.11.03.0000.0000：
            // 从 ActionManager.UseActionLocation 跟踪 GetAdjustedCastTime 的 outOptProc，
            // 三种构包函数都把这个字节复制到正文 +4。
            // 骑士的安魂祈祷与神圣魔法效果提高分支会先写入对应枚举值，再返回 0 毫秒。
            // 正文 +5 起是动作类型、请求序号和两项压缩朝向。
            var action = BitConverter.ToUInt32(data, body);
            var type = (ActionType)data[body + 5];
            var sequence = BitConverter.ToUInt16(data, body + 6);
            var rotation = PacketCodec.DecodeUShortHeading(BitConverter.ToUInt16(data, body + 8));
            var facing = PacketCodec.DecodeUShortHeading(BitConverter.ToUInt16(data, body + 10));
            ActionRequestKind kind;
            ulong? targetId = null;
            Vector3? groundPosition = null;
            uint? extraParam = null;
            // 三种技能请求的长度各自唯一，用它选择正文布局。
            switch (length)
            {
                case GroundActionRequestLength:
                    kind = ActionRequestKind.Ground;
                    groundPosition = ReadRequestPosition(data, body + 12);
                    break;
                case TargetedGroundActionRequestLength:
                    kind = ActionRequestKind.TargetedGround;
                    targetId = BitConverter.ToUInt64(data, body + 16);
                    groundPosition = ReadRequestPosition(data, body + 24);
                    break;
                default:
                    kind = ActionRequestKind.Normal;
                    targetId = BitConverter.ToUInt64(data, body + 16);
                    extraParam = BitConverter.ToUInt32(data, body + 24);
                    break;
            }

            return new ActionRequest(kind, opcode, length, action, type, sequence, data[body + 4], rotation, facing,
                targetId, groundPosition, extraParam);
        }

        private static Vector3 ReadRequestPosition(byte[] data, int offset)
        {
            // 构包函数依次写入原生 X、高度、Z。将高度放到 ACT 坐标的 Z 分量。
            var x = BitConverter.ToSingle(data, offset);
            var height = BitConverter.ToSingle(data, offset + 4);
            var y = BitConverter.ToSingle(data, offset + 8);
            return new Vector3(x, y, height);
        }
    }
}
