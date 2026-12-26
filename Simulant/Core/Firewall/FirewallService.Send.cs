using Simulant.Game;
using Simulant.Game.NetworkC2S;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;

namespace Simulant.Core.Firewall
{
    internal sealed partial class FirewallService
    {
        // 从 AddressStore 的 opcode 写入签名往后读，紧跟的 64 位写入给出各描述符的长度。
        // 从 ZoneClient.SendPacket 追到 Hook 所在的区域发送函数，
        // 可以复核它以描述符 +0x08 的 64 位长度建包，并把 +0x20 开始的“长度减 0x10”字节复制到 IPC 头之后。
        private const int IpcHeaderSize = 0x10;
        private const byte ActionRequestLength = IpcHeaderSize + ActionBody.NormalSize;
        private const byte GroundActionRequestLength = IpcHeaderSize + ActionBody.GroundSize;
        private const byte TargetedGroundActionRequestLength = IpcHeaderSize + ActionBody.Size;
        private const byte CountdownRequestLength = IpcHeaderSize + CountdownBody.Size;

        /// <summary> ExecuteCommand 和 ExecuteLocationCommand 包的长度。 </summary>
        private const byte ExecuteCommandRequestsLength = IpcHeaderSize + ExecuteCommandBody.Size;

        /// <summary>发包 Hook 的共享内存布局。</summary>
        [StructLayout(LayoutKind.Explicit, Size = Size)]
        private unsafe struct Cave
        {
            /// <summary>队列槽位数。</summary>
            internal const int SlotCount = 64;
            /// <summary>代码洞总字节数。</summary>
            internal const int Size = SlotsOffset + SlotCount * QueueSlot.Size;

            /// <summary>底层和上游入口跳板及共享采集代码的预留区。</summary>
            [FieldOffset(0)]
            internal fixed byte Code[HeaderOffset];

            internal const int HeaderOffset = 0x400;
            /// <summary>技能请求队列头。</summary>
            [FieldOffset(HeaderOffset)]
            internal QueueHeader Header;

            internal const int SlotsOffset = HeaderOffset + QueueHeader.Size;
            /// <summary>连续的请求槽位。</summary>
            [FieldOffset(SlotsOffset)]
            internal fixed byte Slots[SlotCount * QueueSlot.Size];
        }

        /// <summary>技能请求队列的控制字段。</summary>
        [StructLayout(LayoutKind.Explicit, Size = Size)]
        private struct QueueHeader
        {
            /// <summary>队列头字节数。</summary>
            internal const int Size = 0x10;

            internal const byte WriteCursorOffset = 0x00;
            /// <summary>已提交的写游标。</summary>
            [FieldOffset(WriteCursorOffset)]
            internal uint WriteCursor;

            internal const byte ReadCursorOffset = 0x04;
            /// <summary>ACT 提交的读游标。</summary>
            [FieldOffset(ReadCursorOffset)]
            internal uint ReadCursor;

            internal const byte WriterLockOffset = 0x08;
            /// <summary>槽位写锁。</summary>
            [FieldOffset(WriterLockOffset)]
            internal uint WriterLock;

            internal const byte DroppedCountOffset = 0x0C;
            /// <summary>累计丢弃的请求数。</summary>
            [FieldOffset(DroppedCountOffset)]
            internal uint DroppedCount;
        }

        /// <summary>单条技能请求的队列槽位。</summary>
        [StructLayout(LayoutKind.Explicit, Size = Size)]
        private struct QueueSlot
        {
            /// <summary>槽位索引转字节偏移的左移位数。</summary>
            internal const int Shift = 6;
            /// <summary>槽位字节数。</summary>
            internal const int Size = 1 << Shift;

            internal const byte OpcodeOffset = 0x00;
            /// <summary>请求的 opcode。</summary>
            [FieldOffset(OpcodeOffset)]
            internal uint Opcode;

            internal const byte LengthOffset = 0x04;
            /// <summary>原生发送描述符中的长度。</summary>
            [FieldOffset(LengthOffset)]
            internal uint Length;

            internal const byte BodyOffset = 0x08;
            /// <summary>采集到的技能请求正文。</summary>
            [FieldOffset(BodyOffset)]
            internal ActionBody Action;
            /// <summary>采集到的命令请求正文。</summary>
            [FieldOffset(BodyOffset)]
            internal ExecuteCommandBody Command;
            [FieldOffset(BodyOffset)]
            internal CountdownBody Countdown;
        }

        /// <summary>拦截底层发包并持有共享代码洞。</summary>
        private Patch _sendPacketPatch;
        private Patch[] _upstreamSendPatches = Array.Empty<Patch>();
        private readonly Dictionary<ushort, RequestType> _requestTypes = new Dictionary<ushort, RequestType>();
        private uint _actionRequestsRead;
        private uint _actionRequestsDropped;

        // 同一次远程分配保存入口跳板、请求采集代码和队列，随本次发包 Hook 一起回收。
        private static Patch CreateSendPacketPatch(Func<Patch, byte[]> buildCave)
            => Patch.WithCodeCave(() => AddressStore.OnSendPacketFuncPtr, Cave.Size, buildCave);

        private void EnableSendHook()
        {
            if (_sendPacketPatch?.Enabled == true)
                return;

            ushort passOpcode = 0;
            _sendPacketPatch = CreateSendPacketPatch(patch => BuildSendCave(patch, out passOpcode));
            _sendPacketPatch.Enable(_host.LogWarning);
            foreach (var upstream in _upstreamSendPatches)
                upstream?.Enable(_host.LogWarning);
            _host.LogRuntime($"发包 Hook 已开启，仅放行心跳包 0x{passOpcode:X4}。");
        }

        private byte[] BuildSendCave(Patch patch, out ushort passOpcode)
        {
            _host.LogVerbose($"OnSendPacketFuncPtr at {(ulong)patch.TargetPtr:X}");
            _host.LogVerbose($"Send hook cave @ {(ulong)patch.CavePtr:X}");

            var heartbeatAddress = AddressStore.HeartBeatOpcodeLocatePtr.ThrowIfZero("心跳包编号地址无效，本次不能开启发包拦截。");

            patch.EnsureProcess();
            var heartbeatOpcode = patch.Memory.Read<ushort>(heartbeatAddress + 4);
            passOpcode = heartbeatOpcode;
            var cave = new List<byte>();
            var captureBranches = new List<int>(5);

            Patch AppendUpstreamTrampoline(IntPtr address, Expression<Func<IntPtr>> selector, string name)
            {
                if (address == IntPtr.Zero)
                {
                    _host.LogWarning($"未定位{name}入口，已跳过其 Hook。");
                    return null;
                }

                var upstream = Patch.Overwrite(selector, Patch.JumpTo(patch.CavePtr + cave.Count));
                var (target, expected) = upstream.ResolveEntry();
                captureBranches.Add(AppendSendTrampoline(cave, heartbeatOpcode, target, expected));
                return upstream;
            }

            // 底层入口跳到代码洞起点。各上游入口分别跳到同一代码洞内的后续跳板。
            captureBranches.Add(AppendSendTrampoline(cave, heartbeatOpcode, patch.TargetPtr, patch.ExpectedEntry));
            _upstreamSendPatches = new[]
            {
                AppendUpstreamTrampoline(AddressStore.SendZonePacketFuncPtr, () => AddressStore.SendZonePacketFuncPtr, "普通区域发送"),
                AppendUpstreamTrampoline(AddressStore.SendZonePacketImmediateFuncPtr, () => AddressStore.SendZonePacketImmediateFuncPtr, "立即区域发送"),
                AppendUpstreamTrampoline(AddressStore.SendZonePacket2FuncPtr, () => AddressStore.SendZonePacket2FuncPtr, "区域发送 2"),
                AppendUpstreamTrampoline(AddressStore.SendZonePacket3FuncPtr, () => AddressStore.SendZonePacket3FuncPtr, "区域发送 3")
            };

            foreach (var branch in captureBranches)
                Patch.PatchJump32(cave, branch);

            AppendActionRequestCapture(cave, patch, heartbeatOpcode);

            // 生成的指令只能占用队列之前的区域，队列头和槽位留给运行时读写。
            if (cave.Count > Cave.HeaderOffset)
                throw new InvalidOperationException("发包代码超过预留空间。");

            return cave.ToArray();
        }

        private static int AppendSendTrampoline(List<byte> code, ushort heartbeatOpcode, IntPtr target, ArraySegment<byte> expected)
        {
            // 各入口都从 rdx 读取发送描述符，开头是 opcode。
            code.AddRange(new byte[] { 0x66, 0x81, 0x3A }); // cmp word ptr [rdx],imm16
            code.AddRange(BitConverter.GetBytes(heartbeatOpcode));
            var captureBranch = Patch.AppendJump32(code, 0x0F, 0x85); // jne 共享采集

            // 心跳补执行本入口的原指令。上游重放的 test rcx,rcx 为原函数的 je 设置标志位。
            code.AddRange(expected);
            code.AddRange(Patch.JumpTo(target + expected.Count));
            return captureBranch;
        }

        private void DisableSendHook()
        {
            List<Exception> errors = null;
            var upstreamFailed = false;

            // 所有上游入口恢复后，才能释放底层补丁持有的共享洞。
            if (_upstreamSendPatches != null)
            {
                for (var i = _upstreamSendPatches.Length - 1; i >= 0; --i)
                {
                    if (_upstreamSendPatches[i] == null)
                        continue;

                    try
                    {
                        Patch.Disable(ref _upstreamSendPatches[i]);
                    }
                    catch (Exception error)
                    {
                        upstreamFailed = true;
                        if (errors == null)
                            errors = new List<Exception>();

                        errors.Add(error);
                    }

                    if (_upstreamSendPatches[i] != null)
                        upstreamFailed = true;
                }
            }

            if (!upstreamFailed)
            {
                try
                {
                    if (Patch.Disable(ref _sendPacketPatch))
                        _host.LogRuntime("发包 Hook 已关闭，恢复正常发包。");
                }
                catch (Exception error)
                {
                    if (errors == null)
                        errors = new List<Exception>();

                    errors.Add(error);
                }
            }
            else
            {
                _host.LogError("部分上游发包 Hook 恢复失败，已暂缓释放共享代码洞以防游戏崩溃，请重试关闭防火墙。");
            }

            if (errors == null)
                return;

            if (errors.Count == 1)
                ExceptionDispatchInfo.Capture(errors[0]).Throw();

            throw new AggregateException("卸载发包 Hook 时发生错误。", errors);
        }

        private void AppendActionRequestCapture(List<byte> code, Patch patch, ushort heartbeatOpcode)
        {
            _actionRequestsRead = 0;
            _actionRequestsDropped = 0;

            _requestTypes.Clear();
            var matches = new List<int>();
            AppendScannedRequestMatch(code, patch, AddressStore.ActionRequestOpcodeLocatePtr,
                ActionRequestLength, heartbeatOpcode, RequestType.Action, "普通技能请求", matches);
            AppendScannedRequestMatch(code, patch, AddressStore.GroundActionRequestOpcodeLocatePtr,
                GroundActionRequestLength, heartbeatOpcode, RequestType.GroundAction, "地面技能请求", matches);
            AppendScannedRequestMatch(code, patch, AddressStore.TargetedGroundActionRequestOpcodeLocatePtr,
                TargetedGroundActionRequestLength, heartbeatOpcode, RequestType.TargetedGroundAction, "带目标地面技能请求", matches);
            // UseAction 的 PetAction 分支发出宠物指令。回收、跟随和待命的目标构包与 ExecuteCommand 共用 opcode。
            // 只有地面移动确认后走 ExecuteLocationCommand，因位置参数而使用另一个 opcode。
            AppendScannedRequestMatch(code, patch, AddressStore.ExecuteCommandOpcodeLocatePtr,
                ExecuteCommandRequestsLength, heartbeatOpcode, RequestType.ExecuteCommand, "取消咏唱、取消状态或宠物指令", matches,
                ExecuteCommandCategory.CancelCast, ExecuteCommandCategory.StatusOff, ExecuteCommandCategory.PetOrder);
            AppendScannedRequestMatch(code, patch, AddressStore.ExecuteLocationCommandOpcodeLocatePtr,
                ExecuteCommandRequestsLength, heartbeatOpcode, RequestType.ExecuteLocationCommand, "宠物移动指令", matches,
                ExecuteCommandCategory.PetOrder);
            AppendScannedRequestMatch(code, patch, AddressStore.CountdownOpcodeLocatePtr,
                CountdownRequestLength, heartbeatOpcode, RequestType.Countdown, "开始倒计时", matches);
            AppendScannedRequestMatch(code, patch, AddressStore.CountdownCancelOpcodeLocatePtr,
                CountdownRequestLength, heartbeatOpcode, RequestType.CountdownCancel, "取消倒计时", matches);
            code.AddRange(Patch.ReturnZero);
            if (matches.Count == 0)
                return;

            foreach (var match in matches)
                Patch.PatchJump32(code, match);

            // 按 Windows x64 调用约定，拦截分支用 rdx 读参数，只修改易失寄存器 rax、r8–r11 和标志位。
            // 这里不建栈帧，不调用其他函数，最后直接向原调用者返回区域发送函数的失败值 0。
            var queue = patch.CavePtr + Cave.HeaderOffset;
            code.AddRange(new byte[] { 0x49, 0xBB }); // mov r11,队列地址
            code.AddRange(BitConverter.GetBytes(queue.ToInt64()));

            // cmpxchg 比较 eax 的 0 和写锁，成功才把 r10d 的 1 写入锁。忙时直接计入丢弃。
            code.AddRange(new byte[]
            {
                0x31, 0xC0,                                                 // xor eax,eax
                0x41, 0xBA, 1, 0, 0, 0,                                     // mov r10d,1
                0xF0, 0x45, 0x0F, 0xB1, 0x53, QueueHeader.WriterLockOffset  // lock cmpxchg [r11+写锁],r10d
            });
            var busy = Patch.AppendJump32(code, 0x0F, 0x85); // jne 忙碌

            // ACT 更新读游标，游戏侧在写锁内读取它。无符号的写减读等于未消费槽位数，支持游标回绕。
            code.AddRange(new byte[]
            {
                0x41, 0x8B, 0x03,                               // mov eax,[r11]；已提交的写游标
                0x41, 0x89, 0xC0,                               // mov r8d,eax
                0x45, 0x2B, 0x43, QueueHeader.ReadCursorOffset, // sub r8d,[r11+读游标]
                0x41, 0x83, 0xF8, Cave.SlotCount                // cmp r8d,槽位数
            });
            var full = Patch.AppendJump32(code, 0x0F, 0x83); // jae 已满

            // 以写游标的低 6 位选槽，左移 6 位得到字节偏移。r8 指向槽位，eax 保留待发布的写游标。
            code.AddRange(new byte[]
            {
                0x41, 0x89, 0xC0,                           // mov r8d,eax
                0x41, 0x83, 0xE0, Cave.SlotCount - 1,       // and r8d,槽位掩码
                0x41, 0xC1, 0xE0, QueueSlot.Shift,          // shl r8d,槽位大小的位移
                0x4F, 0x8D, 0x44, 0x03, QueueHeader.Size,   // lea r8,[r11+r8+队列头大小]
                0x44, 0x8B, 0x0A,                           // mov r9d,[rdx]；opcode
                0x45, 0x89, 0x08,                           // mov [r8],r9d
                0x44, 0x8B, 0x4A, 0x08,                     // mov r9d,[rdx+8]；原生长度
                0x45, 0x89, 0x48, QueueSlot.LengthOffset    // mov [r8+槽位长度字段],r9d
            });

            // 匹配分支已验证完整 64 位长度。按正文的 24、32、40 字节边界逐段复制，避免越过短包。
            AppendRequestQwordCopy(code, 0);
            AppendRequestQwordCopy(code, 8);
            AppendRequestQwordCopy(code, 16);
            code.AddRange(new byte[] { 0x80, 0x7A, 0x08, GroundActionRequestLength }); // cmp byte ptr [rdx+8],地面请求长度
            var publishGround = Patch.AppendJump32(code, 0x0F, 0x84); // je 发布
            AppendRequestQwordCopy(code, 24);
            code.AddRange(new byte[] { 0x80, 0x7A, 0x08, TargetedGroundActionRequestLength }); // 带目标地面技能和倒计时的正文均为 40 字节
            var publishLong = Patch.AppendJump32(code, 0x0F, 0x85); // jne 发布
            AppendRequestQwordCopy(code, 32);

            // 槽位写完再发布写游标，再释放写锁。ACT 看到新游标时该槽已写完整。
            Patch.PatchJump32(code, publishGround);
            Patch.PatchJump32(code, publishLong);
            code.AddRange(new byte[]
            {
                0xFF, 0xC0,                         // inc eax
                0x41, 0x89, 0x03                    // mov [r11],eax；正文完整后发布写游标
            });
            var release = Patch.AppendJump32(code, 0xE9); // jmp 释放写锁
            // 队列满时当前线程持有写锁，需要释放。抢锁失败的路径只增加同一个原子丢弃计数。
            Patch.PatchJump32(code, full);
            code.AddRange(new byte[] { 0xF0, 0x41, 0xFF, 0x43, QueueHeader.DroppedCountOffset }); // lock inc [r11+丢弃数]
            Patch.PatchJump32(code, release);
            code.AddRange(new byte[]
            {
                0x31, 0xC0,                                     // xor eax,eax
                0x41, 0x89, 0x43, QueueHeader.WriterLockOffset, // mov [r11+写锁],eax
                0xC3                                            // ret
            });
            Patch.PatchJump32(code, busy);
            code.AddRange(new byte[]
            {
                0xF0, 0x41, 0xFF, 0x43, QueueHeader.DroppedCountOffset, // lock inc [r11+丢弃数]
                0x31, 0xC0, 0xC3                                        // xor eax,eax; ret
            });
        }

        private void AppendScannedRequestMatch(List<byte> code, Patch patch, IntPtr instruction,
            byte length, ushort heartbeatOpcode, RequestType type, string name, List<int> matches, params ExecuteCommandCategory[] commands)
        {
            ushort opcode;
            try
            {
                // 和心跳定位一样，从 C7 /0 指令的 imm32 读取低 16 位，使用安装 Hook 时捕获的游戏进程。
                opcode = instruction == IntPtr.Zero ? (ushort)0 : patch.Memory.Read<ushort>(instruction + 4);
            }
            catch (Exception error)
            {
                _host.LogWarning($"读取{name} opcode 失败，已跳过该类采集：{error.Message}");
                return;
            }

            if (opcode == 0 || opcode == heartbeatOpcode)
            {
                _host.LogWarning($"{name} opcode 无效，已跳过该类采集。");
                return;
            }

            _requestTypes.Add(opcode, type);
            AppendRequestMatch(code, opcode, length, matches, commands);
            _host.LogVerbose($"{name} opcode 为 0x{opcode:X4}。");
        }

        private static void AppendRequestMatch(List<byte> code, ushort opcode, byte length, List<int> matches, ExecuteCommandCategory[] commands)
        {
            // opcode 决定请求族，描述符长度保护读取范围。每个匹配分支跳到同一段队列写入代码。
            code.AddRange(new byte[] { 0x66, 0x81, 0x3A }); // cmp word ptr [rdx],opcode
            code.AddRange(BitConverter.GetBytes(opcode));
            var next = Patch.AppendJump32(code, 0x0F, 0x85); // jne 下一个请求类型
            code.AddRange(new byte[] { 0x48, 0x83, 0x7A, 0x08, length }); // cmp qword ptr [rdx+8],长度
            if (commands.Length == 0)
                matches.Add(Patch.AppendJump32(code, 0x0F, 0x84)); // je 采集
            else
            {
                var wrongLength = Patch.AppendJump32(code, 0x0F, 0x85); // jne 下一个请求类型
                // Hotbar.CancelCast 与 ActionManager.UseAction 的命令构包都把命令号放在首个正文 DWORD。
                // 比较完整 imm32，覆盖不能用带符号 imm8 表示的宠物命令号。
                foreach (var command in commands)
                {
                    code.AddRange(new byte[] { 0x81, 0x7A, 0x20 }); // cmp dword ptr [rdx+20h],imm32
                    code.AddRange(BitConverter.GetBytes((uint)command));
                    matches.Add(Patch.AppendJump32(code, 0x0F, 0x84)); // je 采集
                }
                Patch.PatchJump32(code, wrongLength);
            }
            Patch.PatchJump32(code, next);
        }

        private static void AppendRequestQwordCopy(List<byte> code, byte offset)
        {
            code.AddRange(new byte[]
            {
                0x4C, 0x8B, 0x4A, (byte)(0x20 + offset), // mov r9,[rdx+正文偏移]
                0x4D, 0x89, 0x48, (byte)(QueueSlot.BodyOffset + offset) // mov [r8+槽位偏移],r9
            });
        }

        internal ActionRequest[] DrainActionRequests(out uint droppedCount)
        {
            lock (_gate)
            {
                droppedCount = 0;
                var patch = _sendPacketPatch;
                if (patch?.Enabled != true || _requestTypes.Count == 0 || _receivePatch?.Enabled != true ||
                    patch.Memory != GameInterop.Connection?.Memory || !patch.IsProcessAvailable)
                    return Array.Empty<ActionRequest>();

                var headerAddress = patch.CavePtr + Cave.HeaderOffset;
                // 先快照已提交的写游标，再读它之前的槽位。读完才写回读游标，游戏侧此时才可复用这些槽。
                var header = ReadQueueStruct<QueueHeader>(patch.Memory.ReadBytes(headerAddress, QueueHeader.Size), 0);
                var pending = unchecked(header.WriteCursor - _actionRequestsRead);
                if (pending > Cave.SlotCount)
                    return Array.Empty<ActionRequest>();

                var requests = Array.Empty<ActionRequest>();
                if (pending != 0)
                {
                    requests = new ActionRequest[(int)pending];
                    var index = (int)(_actionRequestsRead & (Cave.SlotCount - 1));
                    var first = Math.Min(requests.Length, Cave.SlotCount - index);
                    ReadActionRequestSlots(patch, index, first, requests, 0);
                    if (first < requests.Length)
                        ReadActionRequestSlots(patch, 0, requests.Length - first, requests, first);

                    patch.WriteExact(headerAddress + QueueHeader.ReadCursorOffset, BitConverter.GetBytes(header.WriteCursor));
                    _actionRequestsRead = header.WriteCursor;
                }
                droppedCount = unchecked(header.DroppedCount - _actionRequestsDropped);
                _actionRequestsDropped = header.DroppedCount;
                return requests;
            }
        }

        private void ReadActionRequestSlots(Patch patch, int index, int count, ActionRequest[] requests, int start)
        {
            var address = patch.CavePtr + Cave.SlotsOffset + index * QueueSlot.Size;
            var slots = patch.Memory.ReadBytes(address, count * QueueSlot.Size);
            for (var i = 0; i < count; ++i)
                requests[start + i] = ReadActionRequest(ReadQueueStruct<QueueSlot>(slots, i));
        }

        private static unsafe T ReadQueueStruct<T>(byte[] data, int index) where T : unmanaged
        {
            if ((uint)index >= (uint)(data.Length / sizeof(T)))
                throw new ArgumentOutOfRangeException(nameof(index));

            fixed (byte* bytes = data)
                return ((T*)bytes)[index];
        }
    }
}
