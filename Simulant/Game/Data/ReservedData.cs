using Lumina.Text.ReadOnly;
using Simulant.Game.FFCS.Client.LayoutEngine;
using Simulant.Game.FFCS.Client.System.Framework;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Simulant.Game.Data
{
    /// <summary>用回放中的中文 RSV 和原始 RSF 补齐尚未随客户端发布的副本数据。</summary>
    internal static class ReservedData
    {
        // Framework.ClientLanguage 和 RSV 键都使用从日文 0 开始的 ExcelLanguage 编号。
        private const byte ChineseSimplified = 4;
        private const byte ChineseTraditional = 5;
        private const byte ChineseTraditional2 = 7;

        private static readonly Dictionary<string, byte[]> Strings = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        private static readonly List<(ulong IndexHash, byte[] Data, bool Voice)> Files = new List<(ulong, byte[], bool)>();

        static ReservedData()
        {
            // 每个副本一份 TSV，三列为类型、原始键或十六进制索引、Base64 值。删除文件即停用，目录可为空。
            var assembly = typeof(ReservedData).Assembly;
            foreach (var name in assembly.GetManifestResourceNames())
            {
                if (!name.StartsWith("Simulant.ReservedData.", StringComparison.Ordinal))
                    continue;

                using (var reader = new StreamReader(assembly.GetManifestResourceStream(name)))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        var fields = line.Split('\t');
                        var value = Convert.FromBase64String(fields[2]);
                        switch (fields[0])
                        {
                            case "RSV":
                                Strings.Add(fields[1], value);
                                break;
                            case "RSF":
                            case "Voice":
                                Files.Add((Convert.ToUInt64(fields[1], 16), value, fields[0] == "Voice"));
                                break;
                            default:
                                throw new InvalidDataException($"未知的副本资源类型：{fields[0]}。");
                        }
                    }
                }
            }
        }

        // 只替换 _rsv_47842_-1_4_0_0_… 中的语言位 4，保留两种键和中文 SeString 的控制码。
        private static string WithLanguage(string key, byte language)
        {
            var fields = key.Split('_');
            if (fields.Length > 4)
                fields[4] = language.ToString(CultureInfo.InvariantCulture);
            return string.Join("_", fields);
        }

        internal static string ResolveText(string key)
            => Strings.TryGetValue(WithLanguage(key, ChineseSimplified), out var value)
                ? new ReadOnlySeString(value).ExtractText() : null;

        /// <summary>客户端在后续查表和加载文件时读取这两张表。同一进程内切图和重新登录保留映射，重复登记保留已有值。</summary>
        internal static void Register()
        {
            if (Strings.Count == 0 && Files.Count == 0)
                return;

            var world = LayoutWorld.Instance().ThrowIfNull("场地管理器尚未就绪。");
            byte language = Framework.Instance.ClientLanguage;
            foreach (var entry in Strings)
                world.AddRsvString(WithLanguage(entry.Key, language), entry.Value);

            var loadVoice = language == ChineseSimplified || language == ChineseTraditional || language == ChineseTraditional2;
            foreach (var file in Files)
                if (!file.Voice || loadVoice)
                    world.AddRsfEntry(file.IndexHash, file.Data);
        }
    }
}
