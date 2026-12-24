using SimuMagic;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

namespace Simulant.Game
{
    /// <summary>
    /// 在创建时绑定的游戏进程中校验、写入和恢复补丁，可为补丁分配代码洞。
    /// 调用方负责串行化操作。
    /// </summary>
    internal sealed class Patch
    {
        /// <summary>代码洞模式下，用于覆盖原始指令、跳转到代码洞的指令总长度。指定入口覆盖长度不得小于此长度。</summary>
        private const int JumpLength = 14;

        /// <summary>目标静态地址属性，用于读取扫描结果、地址和属性名。</summary>
        private readonly PropertyInfo _ptrProperty;

        /// <summary>目标属性声明的覆盖长度和偏移。</summary>
        private readonly PatchAttribute _metadata;

        /// <summary>直接覆写模式下补齐 NOP 后的完整字节。</summary>
        private readonly byte[] _overwriteBytes;

        /// <summary>是否通过回调记录覆写范围的字节差异。</summary>
        private readonly bool _warnOnByteMismatch;

        /// <summary>代码洞模式下的总分配字节数，包含调用方预留的数据区。</summary>
        private readonly int _caveSize;

        /// <summary>代码洞模式下，生成洞内代码的回调。</summary>
        private readonly Func<Patch, byte[]> _buildCave;

        /// <summary>计划写入目标的完整字节，包含补齐的 NOP，写入开始前即保存以供恢复使用。</summary>
        private byte[] _replacement;

        /// <summary>目标写入或恢复尚未确认完整，可能混有原字节和补丁字节。</summary>
        private bool _incompleteWrite;

        internal ExternalProcessMemory Memory { get; }

        /// <summary>启用时从目标进程保存的覆写范围字节，用于恢复入口。</summary>
        internal byte[] OriginalBytes { get; private set; }

        /// <summary>客户端文件中对应覆写范围的原始指令，供代码洞执行。</summary>
        internal ArraySegment<byte> ExpectedEntry { get; private set; }

        /// <summary>绑定后得到的实际覆写地址，已计入 <see cref="PatchAttribute.Offset"/>。</summary>
        internal IntPtr TargetPtr { get; private set; }

        /// <summary>已分配的远程代码洞地址，尚未分配或成功释放后为零。</summary>
        internal IntPtr CavePtr { get; private set; }

        /// <summary>绑定的内存实例是否仍打开。</summary>
        internal bool IsProcessAvailable => Memory?.IsProcessOpen == true;

        /// <summary>目标写入完成后为真，开始关闭时清除。</summary>
        internal bool Enabled { get; private set; }

        /// <summary>是否已经确认原绑定进程退出。</summary>
        internal bool HasProcessExited
        {
            get
            {
                try
                {
                    return Memory?.Process?.HasExited == true;
                }
                catch
                {
                    // 无法确认进程退出时仍保留清理记录，避免遗留运行中的补丁。
                    return false;
                }
            }
        }

        /// <summary>使目标函数返回整数 0 的机器码，先将 eax 清零再返回。</summary>
        internal static readonly byte[] ReturnZero = { 0x31, 0xC0, 0xC3 };

        /// <summary>创建直接覆写补丁，在构造时用 NOP 补齐剩余覆盖范围。</summary>
        /// <param name="ptrSelector">直接引用静态地址属性的表达式。该属性用 <see cref="SigPatternAttribute"/> 定位，并用 <see cref="PatchAttribute"/> 声明覆盖范围。</param>
        /// <param name="overwriteBytes">从覆盖范围起点开始写入的机器码。省略、传空值或空数组时整段填 NOP。</param>
        /// <param name="warnOnByteMismatch">字节不一致时是否生成警告日志。</param>
        internal static Patch Overwrite(Expression<Func<IntPtr>> ptrSelector, byte[] overwriteBytes = null, bool warnOnByteMismatch = true)
            => new Patch(ptrSelector, overwriteBytes, warnOnByteMismatch: warnOnByteMismatch);

        /// <summary>创建代码洞补丁。启用时先写入代码洞，再将目标入口改为跳转。</summary>
        /// <param name="ptrSelector">直接引用静态地址属性的表达式。该属性用 <see cref="SigPatternAttribute"/> 定位，并用 <see cref="PatchAttribute"/> 声明覆盖范围。</param>
        /// <param name="caveSize">代码洞需要分配的总字节数，可包含调用方的数据区。</param>
        /// <param name="buildCave">代码洞分配后调用，返回要写入洞内的机器码，可读取目标地址、客户端原始指令和代码洞地址。</param>
        internal static Patch WithCodeCave(Expression<Func<IntPtr>> ptrSelector, int caveSize, Func<Patch, byte[]> buildCave)
            => new Patch(ptrSelector, null, caveSize, buildCave ?? throw new ArgumentNullException(nameof(buildCave)));

        /// <summary>捕获当前内存实例和目标属性，准备覆写字节，启用时绑定地址。</summary>
        private Patch(Expression<Func<IntPtr>> ptrSelector, byte[] overwriteBytes = null, int caveSize = 0,
            Func<Patch, byte[]> buildCave = null, bool warnOnByteMismatch = true)
        {
            Memory = GameInterop.Connection?.Memory;
            _ptrProperty = (PropertyInfo)((MemberExpression)ptrSelector.Body).Member;
            _metadata = _ptrProperty.GetCustomAttribute<PatchAttribute>()
                ?? throw new InvalidOperationException($"属性 {_ptrProperty.Name} 缺少 [Patch] 标注。");
            _overwriteBytes = buildCave == null ? PadWithNops(overwriteBytes ?? Array.Empty<byte>(), _metadata.Length) : null;
            _warnOnByteMismatch = warnOnByteMismatch;
            _caveSize = caveSize;
            _buildCave = buildCave;
        }

        /// <summary>
        /// 绑定补丁目标，记录覆写范围的字节差异，再写入代码洞和目标覆盖范围。
        /// 启用途中出错时抛出异常，并保留已取得的恢复记录。
        /// </summary>
        /// <param name="logWarning">记录覆写范围的字节差异。</param>
        internal void Enable(Action<string> logWarning = null)
        {
            BindAddress(logWarning);
            var replacement = _overwriteBytes;
            if (_buildCave != null)
            {
                CavePtr = Memory.AllocateMemory(_caveSize).ThrowIfZero($"无法分配{_ptrProperty.Name}的代码洞。");

                var caveBytes = _buildCave(this);
                if (caveBytes.Length > _caveSize)
                    throw new InvalidOperationException($"{_ptrProperty.Name}的代码洞指令长度无效。");

                WriteExact(CavePtr, caveBytes);
                replacement = PadWithNops(JumpTo(CavePtr), OriginalBytes.Length);
            }

            _replacement = replacement;
            _incompleteWrite = true;
            WriteExact(TargetPtr, replacement);
            _incompleteWrite = false;
            Enabled = true;
        }

        /// <summary>尝试启用补丁，启用失败时自动关闭已安装的部分。</summary>
        /// <param name="error">启用失败但回滚完成时提供原始启用异常。成功时为空。</param>
        /// <param name="logWarning">记录覆写范围的字节差异。</param>
        /// <returns>启用成功时返回真，启用失败且已完成回滚时返回假。</returns>
        /// <exception cref="AggregateException">启用与回滚都失败，异常包含两次失败的原因并保留恢复记录。</exception>
        internal bool TryEnable(out Exception error, Action<string> logWarning = null)
        {
            try
            {
                Enable(logWarning);
                error = null;
                return true;
            }
            catch (Exception enableError)
            {
                try
                {
                    Disable();
                }
                catch (Exception disableError)
                {
                    throw new AggregateException($"{_ptrProperty.Name}启用失败，恢复记录已保留。", enableError, disableError);
                }

                error = enableError;
                return false;
            }
        }

        /// <summary>先还原目标覆盖范围，再释放代码洞。任一步失败时保留待完成的清理记录。</summary>
        internal void Disable()
        {
            Enabled = false;
            if (_replacement != null)
                RestoreEntry();

            if (CavePtr.IsZero())
                return;

            EnsureProcess();
            if (!Memory.FreeMemory(CavePtr))
                throw new InvalidOperationException($"{_ptrProperty.Name}的代码洞尚未释放，清理记录已保留。");

            CavePtr = IntPtr.Zero;
        }

        /// <summary>原进程可访问时还原补丁。还原成功或原进程已不可访问时清除引用。</summary>
        /// <param name="patch">当前持有的补丁引用，清理完成后置空。</param>
        /// <returns>原进程中的补丁禁用成功时返回 true。无补丁或无法访问原进程时返回 false。</returns>
        internal static bool Disable(ref Patch patch)
        {
            var current = patch;
            if (current == null)
                return false;

            if (current.IsProcessAvailable && !current.HasProcessExited)
            {
                try
                {
                    current.Disable();
                    patch = null;
                    return true;
                }
                catch (Exception) when (current.HasProcessExited)
                {
                    // 原进程在恢复入口时退出，补丁随进程销毁。
                }
            }

            patch = null;
            return false;
        }

        /// <summary>生成绝对间接跳转。<c>jmp qword ptr [rip+0]</c> 后紧跟 64 位目标地址。</summary>
        internal static byte[] JumpTo(IntPtr target)
        {
            var jump = new byte[JumpLength];
            jump[0] = 0xFF;
            jump[1] = 0x25;
            BitConverter.GetBytes(target.ToInt64()).CopyTo(jump, 6);
            return jump;
        }

        /// <summary>追加短跳转操作码和位移占位字节，返回待回填的位移索引。</summary>
        internal static int AppendShortJump(List<byte> code, byte opcode)
        {
            code.Add(opcode);
            var offset = code.Count;
            code.Add(0);
            return offset;
        }

        /// <summary>将短跳转指向代码的当前位置，回填相对下一条指令的有符号 8 位位移。</summary>
        /// <exception cref="OverflowException">目标距离超出短跳转的可表示范围。</exception>
        internal static void PatchShortJump(List<byte> code, int offset)
            => code[offset] = unchecked((byte)checked((sbyte)(code.Count - offset - 1)));

        /// <summary>访问内存前确认绑定的内存实例仍打开。</summary>
        internal void EnsureProcess()
        {
            if (!IsProcessAvailable)
                throw new InvalidOperationException($"无法访问{_ptrProperty.Name}所属的进程。");
        }

        /// <summary>从客户端签名取得实际覆写地址和需要补执行的原指令。</summary>
        internal (IntPtr Target, ArraySegment<byte> Expected) ResolveEntry()
        {
            var connection = GameInterop.Connection;
            var signature = connection.Image.Addresses[_ptrProperty].Value;
            var resolved = connection.ImageBase + signature.TargetRva;
            var address = (IntPtr)_ptrProperty.GetValue(null);

            if (connection != GameInterop.Connection || Memory != connection.Memory)
                throw new InvalidOperationException("定位补丁入口期间游戏进程已变化。");

            if (address != resolved)
                throw new InvalidOperationException($"{_ptrProperty.Name} 地址与客户端签名定位结果不匹配。");

            var start = checked(signature.TargetRva - signature.MatchRva + _metadata.Offset);
            var length = _metadata.Length;
            if (length == 0 || (_buildCave != null && (_caveSize <= 0 || length < JumpLength)))
                throw new InvalidOperationException($"{_ptrProperty.Name}的指令长度或代码洞大小无效。");

            EnsureProcess();
            return (resolved + _metadata.Offset, new ArraySegment<byte>(signature.MatchBytes, start, length));
        }

        /// <summary>在覆写前保存实际指令，并记录它们与客户端文件的差异。</summary>
        private void BindAddress(Action<string> logWarning)
        {
            var (target, expected) = ResolveEntry();
            var length = expected.Count;
            var actual = Memory.ReadBytes(target, length);

            if ((logWarning == null || _warnOnByteMismatch) && !actual.SequenceEqual(expected))
            {
                var actualWithContext = actual;
                try
                {
                    actualWithContext = Memory.ReadBytes(target, length + 10); // 尝试多读取 10 字节下文用于显示
                }
                catch { }

                var expectedText = FormatPatchBytes(expected, length);
                var actualText = FormatPatchBytes(actualWithContext, length);
                var comparison = $"{_ptrProperty.Name} 处预期为 {expectedText}，实际为 {actualText}。";

                if (logWarning == null)
                {
                    throw new Exception(comparison);
                }
                logWarning?.Invoke($"{_ptrProperty.Name} 处实际内存与客户端文件不一致。仍将尝试安装 Hook，这可能导致游戏崩溃。若 ACT 此前未异常退出，且游戏随后崩溃，请自行关闭部分卫月插件后重启排查。");
                logWarning?.Invoke(comparison);
            }

            TargetPtr = target;
            OriginalBytes = actual;
            ExpectedEntry = expected;
        }

        /// <summary>用方括号标出覆写范围。提供的字节多于 patch 时追加已读取的下文。</summary>
        private static string FormatPatchBytes(IEnumerable<byte> bytes, int patchLength)
        {
            var hexBytes = bytes.Select(value => value.ToString("X2")).ToArray();
            var text = $"[{string.Join(" ", hexBytes, 0, patchLength)}]";
            if (patchLength < hexBytes.Length)
                text += " " + string.Join(" ", hexBytes, patchLength, hexBytes.Length - patchLength);
            return text;
        }

        /// <summary>复制要写入的字节，用 NOP 补齐剩余的覆盖范围。</summary>
        private static byte[] PadWithNops(byte[] bytes, int length)
        {
            var padded = new byte[length];
            bytes.CopyTo(padded, 0);
            for (var i = bytes.Length; i < length; i++)
                padded[i] = 0x90;
            return padded;
        }

        /// <summary>
        /// 核对目标范围是原始字节、本补丁字节或未完成写入留下的混合字节，再按需恢复原字节。
        /// 确认入口已恢复后清除写入记录。
        /// </summary>
        private void RestoreEntry()
        {
            EnsureProcess();
            var current = Memory.ReadBytes(TargetPtr, OriginalBytes.Length);
            if (!current.SequenceEqual(OriginalBytes))
            {
                if (!current.SequenceEqual(_replacement) &&
                    (!_incompleteWrite || !ContainsOnlyKnownBytes(current)))
                    throw new InvalidOperationException($"{_ptrProperty.Name}的补丁已被其他代码改写，恢复记录已保留。");

                _incompleteWrite = true;
                WriteExact(TargetPtr, OriginalBytes);
            }
            _replacement = null;
            _incompleteWrite = false;
        }

        /// <summary>向绑定进程写入完整数据，写入失败时抛出异常。</summary>
        internal void WriteExact(IntPtr address, byte[] bytes)
        {
            EnsureProcess();
            Memory.WriteBytes(address, bytes);
        }

        /// <summary>判断当前范围的每个字节是否都是该位置的原始值或补丁值，供未完成写入后的恢复检查。</summary>
        private bool ContainsOnlyKnownBytes(byte[] current)
        {
            for (var i = 0; i < current.Length; i++)
            {
                if (current[i] != OriginalBytes[i] && current[i] != _replacement[i])
                    return false;
            }

            return true;
        }
    }

    /// <summary>给地址属性声明补丁的覆盖范围，调用方需按完整指令边界指定偏移和长度。</summary>
    [AttributeUsage(AttributeTargets.Property)]
    internal sealed class PatchAttribute : Attribute
    {
        /// <summary>补丁覆盖的总字节数，包含用于补齐的 NOP。</summary>
        internal int Length { get; }

        /// <summary>覆盖起点相对于签名解析目标的字节偏移，默认从解析目标开始。</summary>
        internal int Offset { get; }

        /// <summary>声明静态地址属性对应的补丁覆盖长度和起点偏移。</summary>
        public PatchAttribute(int length, int offset = 0)
        {
            Length = length;
            Offset = offset;
        }
    }
}
