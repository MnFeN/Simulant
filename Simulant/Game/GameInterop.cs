using SimuMagic;
using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;

namespace Simulant.Game
{
    /// <summary>管理游戏进程连接，目标进程由宿主提供。</summary>
    public static class GameInterop
    {
        public static GameConnection Connection { get; private set; }
        public static bool IsReady
        {
            get
            {
                var memory = Connection?.Memory;
                return memory?.IsProcessOpen == true && memory.Process?.HasExited == false;
            }
        }

        internal static bool IsConnectedTo(Process process)
        {
            var memory = Connection?.Memory;
            var connectedProcess = memory?.Process;
            return process != null && connectedProcess?.Id == process.Id &&
                memory.IsProcessOpen && !connectedProcess.HasExited;
        }

        /// <summary>用预扫结果连接游戏进程，并在建立原生调用前校验运行中的入口。</summary>
        internal static void Connect(Process process, IntPtr imageBase, GameImageScan image, Action<string> logWarning)
        {
            // 解析插件会复用 Process，SimuMagic 初始化时直接读取 Threads[0]。
            process.Refresh();
            if (process.Threads.Count == 0)
                throw new InvalidOperationException($"解析插件绑定的 FF14 进程（PID {process.Id}）线程数为 0，无法连接。请确认解析插件绑定的游戏进程。");

            var entry = imageBase + image.EntryRva;
            if (RestoreFrameEntry(process, entry, image.EntryBytes))
                logWarning("检测到疑似 ACT 异常退出留下的内存跳转，已自动恢复框架 UI 更新入口的原始指令。");

            // SimuMagic 使用已校验的 Framework UI 更新回调作为原生调用执行入口。
            var native = new ExternalProcessMemory(process, true, false, entry, false, GameImageScanner.FrameEntryCopyBytes, true);
            try
            {
                Connection = new GameConnection(native, imageBase, image);
            }
            catch
            {
                native.Dispose();
                throw;
            }
        }

        /// <summary>校验运行中的入口字节，并恢复符合 SimuMagic 入口跳转格式的内存残留。</summary>
        private static bool RestoreFrameEntry(Process process, IntPtr entry, byte[] original)
        {
            const int copyBytes = GameImageScanner.FrameEntryCopyBytes;
            var actual = ReadFrameEntry(process.Handle, entry, original.Length);
            if (actual.SequenceEqual(original))
                return false;

            if (!actual.Skip(copyBytes).SequenceEqual(original.Skip(copyBytes)))
                throw new InvalidOperationException("框架 UI 更新入口后 5 字节与磁盘不一致。");
            // SimuMagic 在入口写入 5 字节的 E9 rel32 跳转，后续字节仍应与 EXE 相同。
            if (actual[0] != 0xE9)
                throw new InvalidOperationException("框架 UI 更新入口前 5 字节已变更，未识别到可恢复的入口跳转。");

            using (var memory = new ExternalProcessMemory(process, false, false, IntPtr.Zero, false, 0, false))
            {
                memory.WriteBytes(entry, original.Take(copyBytes).ToArray());
                if (!FlushInstructionCache(memory.ProcessHandle, entry, new UIntPtr(copyBytes)))
                    throw new InvalidOperationException("框架 UI 更新入口恢复失败。");
            }

            return true;
        }

        private static byte[] ReadFrameEntry(IntPtr process, IntPtr entry, int length)
        {
            var bytes = new byte[length];
            if (!ReadProcessMemory(process, entry, bytes, new UIntPtr((uint)length), out var read) ||
                read.ToUInt64() != (uint)length)
                throw new InvalidOperationException("框架 UI 更新入口不可读。");

            return bytes;
        }

        internal static void Disconnect()
        {
            var connection = Connection;
            try
            {
                connection?.Dispose();
            }
            catch (Exception error) when (error.GetType().Assembly == typeof(ExternalProcessMemory).Assembly &&
                error.GetType().FullName == "ReadWriteMemoryException" && connection.Memory.Process?.HasExited == true)
            {
                // SimuMagic 恢复执行入口时目标进程已退出，其 finally 仍会关闭本地进程句柄。
            }
            finally
            {
                Connection = null;
                SigAddressScanner.Clear();
            }
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool ReadProcessMemory(IntPtr process, IntPtr address, byte[] buffer, UIntPtr size, out UIntPtr read);

        /// <summary>刷新指定进程地址范围内的指令缓存，返回原生调用是否成功。</summary>
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool FlushInstructionCache(IntPtr process, IntPtr address, UIntPtr size);
    }
}
