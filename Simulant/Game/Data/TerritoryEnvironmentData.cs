using Lumina.Data;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Game.Data
{
    /// <summary>从当前客户端的场景文件解析区域天气、版型和场地组动画。</summary>
    internal sealed class TerritoryEnvironmentData
    {
        private TerritoryEnvironmentData(string name, WeatherChoice[] weather,
            Dictionary<uint, (SharedGroupResource Resource, Vector3 Position)> sharedGroups, uint[] layerSetKeys)
        {
            Name = name;
            Weather = weather;
            SharedGroups = sharedGroups;
            LayerSetKeys = layerSetKeys;
        }

        internal string Name { get; }
        internal WeatherChoice[] Weather { get; }
        internal Dictionary<uint, (SharedGroupResource Resource, Vector3 Position)> SharedGroups { get; }
        internal uint[] LayerSetKeys { get; }

        internal static TerritoryEnvironmentData Load(GameDataService game, uint territoryId)
        {
            var territory = game.GetSheet<TerritoryType>().GetRowOrDefault(territoryId);
            var name = territory?.PlaceName.ValueNullable?.Name.ExtractText();
            var layout = new TerritoryLayoutData(game, territory?.Bg.ExtractText());
            var weatherIds = ReadWeatherIds(layout.File, territory);

            var weatherSheet = game.GetSheet<Weather>();
            var weathers = weatherIds.OrderBy(id => id).Select(id =>
            {
                var row = weatherSheet.GetRowOrDefault(id);
                return new WeatherChoice(id, row?.Name.ExtractText(), row?.Icon ?? 0);
            }).ToArray();

            var groups = new Dictionary<uint, (SharedGroupResource Resource, Vector3 Position)>();
            var resources = new Dictionary<string, SharedGroupResource>(StringComparer.OrdinalIgnoreCase);
            foreach (var (layoutId, path, position) in layout.ReadSharedGroupPlacements())
            {
                if (groups.ContainsKey(layoutId))
                    continue;
                if (!resources.TryGetValue(path, out var resource))
                {
                    var sgb = new LayoutFile(game.GetFile<FileResource>(path)?.Data);
                    resource = new SharedGroupResource(path, ReadTimelines(sgb, sgb.SceneBody));
                    resources.Add(path, resource);
                }
                groups.Add(layoutId, (resource, position));
            }

            var layerSetKeys = territory.HasValue ? layout.ReadLayerSetKeys(territory.Value) : Array.Empty<uint>();
            return new TerritoryEnvironmentData(string.IsNullOrWhiteSpace(name) ? $"区域 {territoryId}" : name,
                weathers, groups, layerSetKeys);
        }

        internal static (byte Weather, ushort Bgm, int RequiredMapEffectCount) ReadDefaults(GameDataService game, uint territoryId)
        {
            if (!game.GetSheet<TerritoryType>().TryGetRow(territoryId, out var territory))
                return default;

            var layout = new TerritoryLayoutData(game, territory.Bg.ExtractText());
            var weatherIds = ReadWeatherIds(layout.File, territory);
            var weather = weatherIds.FirstOrDefault(id => id > 2); // 天气 2 有时存在但光照看起来不对
            if (weather == 0)
                weather = weatherIds.DefaultIfEmpty().Max();
            var content = territory.ContentFinderCondition.ValueNullable?.Content;
            var instance = content?.GetValueOrDefault<InstanceContent>();
            var bgm = instance?.BGM.RowId ?? 0;
            if (bgm == 0)
            {
                var music = territory.BGM;
                bgm = music.Is<BGM>() ? music.RowId
                    : music.GetValueOrDefault<BGMSituation>()?.DaytimeID.RowId ?? 0;
            }

            var groups = instance?.ContentDirectorManagedSG;
            if (content?.GetValueOrDefault<PublicContent>() is PublicContent publicContent)
            {
                // 国服/国际服 7.58。
                // PublicContent.Unknown0 引用 ContentDirectorManagedSG，
                // 子行的 LayoutId 可在对应区域的 SharedGroup 放置中核对。
                // https://github.com/MnFeN/Hyperborea/blob/a5f30dbeb7d6d7e8f653ceda65c90315fff31feb/Hyperborea/MapEffectResolver.cs#L96-L106
                groups = new SubrowRef<ContentDirectorManagedSG>(publicContent.ExcelPage.Module, publicContent.Unknown0,
                    publicContent.ExcelPage.Language);
            }

            var requiredCount = 0;
            if (groups.HasValue && groups.Value.RowId != 0 && groups.Value.TryGetValue(out var managedGroups))
            {
                foreach (var group in managedGroups)
                    if (group.LayoutId != 0)
                        requiredCount = Math.Max(requiredCount, group.SubrowId + 1);
            }

            return (weather, (ushort)bgm, requiredCount);
        }

        // LVB 的 SCN1 设置引用一张 32 项的 UInt16 天气表，筛选规则参考 Hyperborea
        private static byte[] ReadWeatherIds(LayoutFile file, TerritoryType? territory)
        {
            var scene = file.SceneBody;
            var settings = file.Follow(scene, scene + 0x08);
            var table = file.Follow(settings, settings + 0x40);
            var weatherIds = file.ContainsArray(table, 32, 2)
                ? Enumerable.Range(0, 32).Select(i => (uint)file.UInt16(table + i * 2)).Where(IsWeatherId)
                    .Select(id => (byte)id).Distinct().ToArray()
                : Array.Empty<byte>();

            if (weatherIds.Length == 0 && territory?.WeatherRate.ValueNullable is WeatherRate rate)
                return rate.Weather.Select(row => row.RowId).Where(IsWeatherId).Select(id => (byte)id).Distinct().ToArray();

            return weatherIds;
        }

        private static bool IsWeatherId(uint id) => id > 0 && id < byte.MaxValue;

        // SGB 的 SCN1 配置保存 16 个状态位对应的时间轴编号，每条时间轴记录都有相对名称偏移。
        private static SharedGroupTimeline[] ReadTimelines(LayoutFile file, int scene)
        {
            if (scene < 0)
                return Array.Empty<SharedGroupTimeline>();

            var mappings = file.Follow(scene, scene + 0x20);
            const int bitCount = 16;
            if (!file.ContainsArray(mappings, 5 + bitCount, 1))
                return Array.Empty<SharedGroupTimeline>();

            const int timelineSize = 44;
            var timelineTable = file.Follow(scene, scene + 0x10);
            var records = file.Follow(timelineTable, timelineTable);
            var count = file.Int32(timelineTable + 4);
            var names = new Dictionary<int, string>();
            if (file.ContainsArray(records, count, timelineSize))
            {
                for (var i = 0; i < count; i++)
                {
                    var record = records + i * timelineSize;
                    names[file.Int32(record)] = file.StringAt(file.Follow(record, record + 4));
                }
            }

            var results = new List<SharedGroupTimeline>();
            for (var bit = 0; bit < bitCount; bit++)
            {
                var subId = file.ByteAt(mappings + 5 + bit);
                if (subId != 0)
                {
                    names.TryGetValue(subId, out var name);
                    results.Add(new SharedGroupTimeline((ushort)(1 << bit), subId, name));
                }
            }

            return results.ToArray();
        }

    }

    internal readonly struct WeatherChoice
    {
        internal WeatherChoice(byte id, string name, int icon)
        {
            Id = id;
            Name = string.IsNullOrWhiteSpace(name) ? $"天气 {id}" : name;
            Icon = icon;
        }

        internal byte Id { get; }
        internal string Name { get; }
        internal int Icon { get; }
    }

    internal sealed class SharedGroupResource
    {
        internal SharedGroupResource(string path, SharedGroupTimeline[] timelines)
        {
            Path = path;
            Timelines = timelines;
        }

        internal string Path { get; }
        internal string Name => System.IO.Path.GetFileNameWithoutExtension(Path);
        internal SharedGroupTimeline[] Timelines { get; }
    }

    internal readonly struct SharedGroupTimeline
    {
        internal SharedGroupTimeline(ushort mask, byte subId, string name)
        {
            Mask = mask;
            Name = string.IsNullOrWhiteSpace(name) ? $"时间轴 #{subId}" : name;
        }

        internal ushort Mask { get; }
        internal string Name { get; }
    }
}
