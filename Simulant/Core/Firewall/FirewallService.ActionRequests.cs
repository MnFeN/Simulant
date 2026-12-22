using Simulant.Game;
using Simulant.Game.FFCS.Client.Game;
using System.Numerics;

namespace Simulant.Core.Firewall
{
    internal sealed partial class FirewallService
    {
        // opcode 随客户端版本变化。安装发包 Hook 时按各构包函数登记对应的请求类型。
        /// <summary> 玩家主动发起的、需要插件额外处理的网络请求类型，如技能释放、战斗倒计时。 </summary>
        private enum RequestType
        {
            /// <summary> 玩家主动使用的普通技能。 </summary>
            Action,
            /// <summary> 玩家主动使用的地面放置技能。 </summary>
            GroundAction,
            /// <summary> 玩家主动使用的有目标地面放置技能。 </summary>
            TargetedGroundAction,
            /// <summary> 主动发起的 Execute 系列请求。 </summary>
            ExecuteCommand,
            /// <summary> 主动发起的含位置的 Execute 系列请求。 </summary>
            ExecuteLocationCommand,
            /// <summary> 主动发起的倒计时开始。 </summary>
            Countdown,
            /// <summary> 主动发起的倒计时取消。 </summary>
            CountdownCancel
        }

        private ActionRequest ReadActionRequest(QueueSlot slot)
        {
            var opcode = (ushort)slot.Opcode;
            var length = slot.Length;
            switch (_requestTypes[opcode])
            {
                case RequestType.Countdown:
                    return new ActionRequest(ActionRequestKind.Countdown, opcode, length, slot.Countdown);
                case RequestType.CountdownCancel:
                    return new ActionRequest(ActionRequestKind.CountdownCancel, opcode, length, slot.Countdown);
                case RequestType.ExecuteCommand:
                    var command = slot.Command;
                    if (command.Category == ExecuteCommandCategory.CancelCast)
                        return new ActionRequest(opcode, length);
                    if (command.Category == ExecuteCommandCategory.StatusOff)
                    {
                        var source = command.Param3;
                        return new ActionRequest(opcode, length, command.Param1, source == 0xE0000000u ? (uint?)null : source);
                    }

                    // 采集端只放入上述两种取消和宠物指令。
                    return PetOrder(command.TargetId, null);
                case RequestType.ExecuteLocationCommand:
                    return PetOrder(null, ToActPosition(slot.Command.Position));
                case RequestType.GroundAction:
                    return Skill(ActionRequestKind.Ground, null, ToActPosition(slot.Action.GroundPosition));
                case RequestType.TargetedGroundAction:
                    return Skill(ActionRequestKind.TargetedGround, slot.Action.TargetId, ToActPosition(slot.Action.TargetedGroundPosition));
                default:
                    return Skill(ActionRequestKind.Normal, slot.Action.TargetId, null, slot.Action.ExtraParam);
            }

            ActionRequest PetOrder(ulong? targetId, Vector3? position)
                => new ActionRequest(ActionRequestKind.PetCommand, opcode, length, slot.Command.Param1, ActionType.PetAction,
                    0, 0, 0, 0, targetId, position, null);

            ActionRequest Skill(ActionRequestKind kind, ulong? targetId, Vector3? position, uint? extraParam = null)
            {
                var action = slot.Action;
                return new ActionRequest(kind, opcode, length, action.ActionId, (ActionType)action.ActionType,
                    action.SourceSequence, action.CastProc, PacketCodec.DecodeUShortHeading(action.Rotation),
                    PacketCodec.DecodeUShortHeading(action.Facing), targetId, position, extraParam);
            }
        }

        private static Vector3 ToActPosition(Vector3 position)
            => new Vector3(position.X, position.Z, position.Y);
    }
}
