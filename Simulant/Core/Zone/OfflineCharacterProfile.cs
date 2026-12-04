using Simulant.Utils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Simulant.Core.Zone
{
    internal static class OfflineCharacterProfile
    {
        internal const ulong SimCharacterId = 0x004FFFFF_FFFFFFFFUL;
        private const string CharacterPrefix = "FFXIV_CHR";
        private const string HintFileName = "Simulant 仿生石虚拟角色配置";

        internal static string Prepare(string gameDirectory, string documentsDirectory, bool importLatest)
        {
            var roots = new[] { gameDirectory, documentsDirectory } // 兼容国服目录（游戏目录下）和国际服目录（文档目录下）
                .Where(path => !string.IsNullOrEmpty(path))
                .Select(path => Path.Combine(path, "My Games", "FINAL FANTASY XIV - A Realm Reborn"))
                .Where(Directory.Exists)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            if (roots.Length == 0)
                throw new DirectoryNotFoundException("找不到 FF14 的角色配置目录。");
            
            var simCharacterFolder = Path.Combine(roots[0], GetDirectoryName(SimCharacterId));
            if (!Directory.Exists(simCharacterFolder))
            {
                Directory.CreateDirectory(simCharacterFolder);
            }

            var hintFilePath = Path.Combine(simCharacterFolder, HintFileName);
            if (!File.Exists(hintFilePath))
            {
                using (File.Open(hintFilePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    // 创建空白文件，名为 “Simulant 仿生石虚拟角色配置”
                }
            }

            if (importLatest)
                ImportDatFiles(FindLatestCharacterFolder(roots), simCharacterFolder);

            var commonConfigPath = Path.Combine(simCharacterFolder, "COMMON.DAT");
            return File.Exists(commonConfigPath) ? File.ReadAllText(commonConfigPath).TrimEnd('\0') : null;
        }

        /// <summary> 获取最近储存过配置的角色文件夹。 </summary>
        private static DirectoryInfo FindLatestCharacterFolder(string[] roots)
            => roots.SelectMany(root => new DirectoryInfo(root).EnumerateDirectories(CharacterPrefix + "*"))
                .Where(IsSavedCharacter)
                .SelectMany(EnumerateDatFiles)
                .OrderByDescending(file => file.LastWriteTimeUtc)
                .FirstOrDefault()?.Directory
            ?? throw new DirectoryNotFoundException("未找到任何已有的角色配置文件。");

        /// <summary> 判断是否为非模拟的文件夹，如 FFXIV_CHR004000106789ABCD。 </summary>
        private static bool IsSavedCharacter(DirectoryInfo directory)
        {
            if (!directory.Name.StartsWith(CharacterPrefix, StringComparison.OrdinalIgnoreCase) || directory.Name.Length != CharacterPrefix.Length + 16)
                return false;

            var characterIdString = directory.Name.Substring(CharacterPrefix.Length);
            if (!characterIdString.TryParseHexULong(out var CharacterId))
                return false;

            return CharacterId != 0 && CharacterId != SimCharacterId;
        }

        private static string GetDirectoryName(ulong id) => CharacterPrefix + id.ToString("X16");

        private static IEnumerable<FileInfo> EnumerateDatFiles(DirectoryInfo directory)
            => directory.EnumerateFiles().Where(file => string.Equals(file.Extension, ".dat", StringComparison.OrdinalIgnoreCase));

        private static void ImportDatFiles(DirectoryInfo source, string targetDirectory)
        {
            foreach (var file in EnumerateDatFiles(source).ToArray())
            {
                var destination = Path.Combine(targetDirectory, file.Name);
                file.CopyTo(destination, overwrite: true).IsReadOnly = false;
            }
        }
    }
}
