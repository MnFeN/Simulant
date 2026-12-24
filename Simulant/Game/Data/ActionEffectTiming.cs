using Lumina.Data;
using Lumina.Excel.Sheets;
using System;
using System.Collections.Generic;
using System.Text;
using ActionRow = Lumina.Excel.Sheets.Action;

namespace Simulant.Game.Data
{
    /// <summary>技能首目标的结算延迟与后续目标间隔，单位为秒。</summary>
    internal readonly struct ActionEffectTiming
    {
        private const double FramesPerSecond = 30;
        // 国服回放中，延迟施加的结果比 C011/C006 标出的演出节点晚约四帧。
        private const int TimingOffsetFrames = 4;

        internal double? FirstTargetDelay { get; }
        internal double TargetInterval { get; }

        private ActionEffectTiming(double? firstTargetDelay, double targetInterval)
        {
            FirstTargetDelay = firstTargetDelay;
            TargetInterval = targetInterval;
        }

        internal double? GetDelay(int targetIndex) => FirstTargetDelay + targetIndex * TargetInterval;

        internal static (Dictionary<uint, ActionEffectTiming> Common,
            Dictionary<(uint ActionId, int ModelId), ActionEffectTiming> ByModel) BuildCache(GameDataService data)
        {
            var common = new Dictionary<uint, ActionEffectTiming>();
            var byModel = new Dictionary<(uint ActionId, int ModelId), ActionEffectTiming>();
            var hitTimelines = new Dictionary<string, (int Frame, int Gap)?>(StringComparer.OrdinalIgnoreCase);
            var startTimelines = new Dictionary<string, (int Frame, int Gap)?>(StringComparer.OrdinalIgnoreCase);
            var actions = data.GetSheet<ActionRow>();
            var npcs = data.GetSheet<BNpcBase>();
            var timelines = data.GetSheet<ActionTimeline>();

            foreach (var action in actions)
            {
                var startKey = action.AnimationEnd.ValueNullable?.Key.ExtractText();
                var hitKey = action.ActionTimelineHit.ValueNullable?.Key.ExtractText();
                var timing = ReadTiming(startKey, hitKey);
                if (timing.HasValue)
                    common.Add(action.RowId, timing.Value);

                if (!(ActionTimelineModel.IsSkeletonTemplate(startKey) || ActionTimelineModel.IsSkeletonTemplate(hitKey)) ||
                    !ActionNpcIndex.Casters.TryGetValue(action.RowId, out var casters))
                    continue;

                // 用已记录的施法者定位骨架模板，缓存仍以运行时可读取的 ModelChara 编号为键。
                foreach (var caster in casters)
                {
                    if (!npcs.TryGetRow(caster, out var npc) || !(npc.ModelChara.ValueNullable is ModelChara model))
                        continue;

                    var key = (action.RowId, (int)model.RowId);
                    var skeleton = ActionTimelineModel.GetSkeleton(model);
                    if (skeleton == null || byModel.ContainsKey(key))
                        continue;

                    var modelTiming = ReadTiming(startKey, hitKey, skeleton);
                    if (modelTiming.HasValue)
                        byModel.Add(key, modelTiming.Value);
                }
            }

            foreach (var mirage in data.GetSheet<PetMirage>())
            {
                if (mirage.ModelChara.RowId == 0 || !(mirage.ModelChara.ValueNullable is ModelChara model))
                    continue;

                var skeleton = ActionTimelineModel.GetSkeleton(model);
                // PetMirage 的 15 项覆盖从行偏移 4 开始，每项为 8 字节，依次记录技能、施放轨与命中轨。
                for (var slot = 0; slot < 15; slot++)
                {
                    var entry = mirage.RowOffset + (uint)(4 + slot * 8);
                    var actionId = mirage.ExcelPage.ReadUInt16(entry);
                    if (actionId == 0 || !actions.TryGetRow(actionId, out var action))
                        continue;

                    var startId = mirage.ExcelPage.ReadUInt16(entry + 2);
                    var hitId = mirage.ExcelPage.ReadUInt16(entry + 4);
                    var startKey = startId != 0 && timelines.TryGetRow(startId, out var start)
                        ? start.Key.ExtractText() : action.AnimationEnd.ValueNullable?.Key.ExtractText();
                    var hitKey = hitId != 0 && timelines.TryGetRow(hitId, out var hit)
                        ? hit.Key.ExtractText() : action.ActionTimelineHit.ValueNullable?.Key.ExtractText();
                    var timing = ReadTiming(startKey, hitKey, skeleton);
                    if (timing.HasValue)
                        byModel[(actionId, (int)model.RowId)] = timing.Value;
                }
            }
            return (common, byModel);

            ActionEffectTiming? ReadTiming(string startKey, string hitKey, string skeleton = null)
            {
                var hit = ReadResource(data, hitKey, skeleton, "C006", hitTimelines);
                if (!hit.HasValue)
                    return null;

                // 目标间隔只依赖命中轨，缺少施放轨时仍保留间隔。
                var start = ReadResource(data, startKey, skeleton, "C011", startTimelines);
                var firstTargetDelay = (start?.Frame + hit.Value.Frame + TimingOffsetFrames) / FramesPerSecond;
                return new ActionEffectTiming(firstTargetDelay, hit.Value.Gap / FramesPerSecond);
            }
        }

        private static (int Frame, int Gap)? ReadResource(GameDataService data, string key, string skeleton, string command,
            Dictionary<string, (int Frame, int Gap)?> timelines)
        {
            if (string.IsNullOrEmpty(key))
                return null;

            if (ActionTimelineModel.IsSkeletonTemplate(key))
            {
                if (skeleton == null)
                    return null;
                key = ActionTimelineModel.ResolveSkeleton(key, skeleton);
            }

            if (!timelines.TryGetValue(key, out var timing))
            {
                var file = data.GetFile<FileResource>("chara/action/" + key + ".tmb");
                if (file != null)
                    using (file.Reader)
                        timing = ReadTimeline(file.Data, command);
                timelines.Add(key, timing);
            }
            return timing;
        }

        /// <summary>沿 TMAL、TMAC 和 TMTR 找到根演员实际引用的结算命令。</summary>
        internal static (int Frame, int Gap)? ReadTimeline(byte[] data, string command)
        {
            if (data.Length < 12 || Encoding.ASCII.GetString(data, 0, 4) != "TMLB" ||
                BitConverter.ToInt32(data, 4) != data.Length)
                return null;

            var roots = new HashSet<ushort>();
            var actors = new List<(ushort Id, int Gap, ushort[] Tracks)>();
            var tracks = new Dictionary<ushort, ushort[]>();
            var commands = new Dictionary<ushort, ushort>();
            var offset = 12;
            for (var remaining = BitConverter.ToInt32(data, 8); remaining > 0; remaining--)
            {
                if (offset > data.Length - 8)
                    return null;
                var kind = Encoding.ASCII.GetString(data, offset, 4);
                var size = BitConverter.ToInt32(data, offset + 4);
                if (size < 8 || size > data.Length - offset)
                    return null;

                switch (kind)
                {
                    case "TMAL" when size >= 16:
                        var rootIds = ReadReferences(data, offset, 8);
                        if (rootIds == null)
                            return null;
                        roots.UnionWith(rootIds);
                        break;
                    case "TMAC" when size >= 28:
                        var actorTracks = ReadReferences(data, offset, 20);
                        if (actorTracks == null)
                            return null;
                        var gap = BitConverter.ToUInt16(data, offset + 10) == 2
                            ? BitConverter.ToUInt16(data, offset + 12) : 0;
                        actors.Add((BitConverter.ToUInt16(data, offset + 8), gap, actorTracks));
                        break;
                    case "TMTR" when size >= 20:
                        var trackCommands = ReadReferences(data, offset, 12);
                        if (trackCommands == null)
                            return null;
                        tracks[BitConverter.ToUInt16(data, offset + 8)] = trackCommands;
                        break;
                    default:
                        if (kind == command && size >= 14 && BitConverter.ToUInt16(data, offset + 12) != 0)
                            commands[BitConverter.ToUInt16(data, offset + 8)] = BitConverter.ToUInt16(data, offset + 10);
                        break;
                }
                offset += size;
            }

            (int Frame, int Gap)? result = null;
            foreach (var actor in actors)
            {
                if (roots.Count != 0 && !roots.Contains(actor.Id))
                    continue;
                foreach (var track in actor.Tracks)
                {
                    if (!tracks.TryGetValue(track, out var ids))
                        continue;
                    foreach (var id in ids)
                    {
                        if (!commands.TryGetValue(id, out var frame))
                            continue;
                        if (result.HasValue && (result.Value.Frame != frame || result.Value.Gap != actor.Gap))
                            return null;
                        result = (frame, actor.Gap);
                    }
                }
            }
            return result;
        }

        private static ushort[] ReadReferences(byte[] data, int block, int field)
        {
            var start = block + 8L + BitConverter.ToUInt32(data, block + field);
            var count = BitConverter.ToInt32(data, block + field + 4);
            if (start > data.Length || count < 0 || count > (data.Length - start) / 2)
                return null;

            var ids = new ushort[count];
            for (var i = 0; i < ids.Length; i++)
                ids[i] = BitConverter.ToUInt16(data, (int)start + i * 2);
            return ids;
        }
    }
}
