using Advanced_Combat_Tracker;
using FFXIV_ACT_Plugin.Logfile;
using Simulant.Game;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Simulant.ACT
{
    /// <summary>解析实际收到的网络包，按筛选结果生成 ACT 日志。</summary>
    internal sealed class ParserLog
    {
        private const int ActorControlLine = 0xFF00;
        private const int ActorControlSelfLine = 0xFF01;
        private const int ActorControlTargetLine = 0xFF02;

        private const string EmptyEntity = "||||||";
        private static readonly long CacheTicks = Stopwatch.Frequency * 5 / 1000;

        internal static readonly IReadOnlyDictionary<ushort, (string Name, string Description, double Frequency)> ActorControlCategories;
        internal volatile Configuration Filter;

        private readonly (ushort Control, ushort Self, ushort Target) _actorControlOpcodes;
        private readonly Func<uint, string> _readEntity;
        private readonly Action<string> _warning;
        private readonly Dictionary<uint, string> _entities = new Dictionary<uint, string>();
        private readonly Queue<(uint Id, long Time)> _expiry = new Queue<(uint, long)>();
        private bool _stopped;
        private string _lastError;

        static ParserLog()
        {
            // 同一编号的兼容别名只取最先声明的名称。
            var categories = typeof(ActorControlCategory).GetFields(BindingFlags.Public | BindingFlags.Static)
                .OrderBy(field => field.MetadataToken)
                .GroupBy(field => (ushort)field.GetRawConstantValue())
                .ToDictionary(group => group.Key, group => (Name: group.First().Name, Description: "用途待确认", Frequency: 0d));

            var stream = typeof(ParserLog).Assembly.GetManifestResourceStream("Simulant.Data.ActorControlCategories.tsv");
            using (var reader = new StreamReader(stream))
            {
                reader.ReadLine();
                while (reader.ReadLine() is string line)
                {
                    var fields = line.Split('\t');
                    var id = ushort.Parse(fields[0], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                    categories.TryGetValue(id, out var category);
                    categories[id] = (category.Name ?? "Unknown", fields[1], double.Parse(fields[2], CultureInfo.InvariantCulture));
                }
            }

            ActorControlCategories = categories;

            // 修改日志的显示颜色，否则会将行号作为 rgb 显示
            var colors = ActGlobals.oFormEncounterLogs.LogTypeToColorMapping;
            var color = Color.FromArgb(192, 0, 18);
            colors[ActorControlLine] = color;
            colors[ActorControlSelfLine] = color;
            colors[ActorControlTargetLine] = color;
        }

        internal ParserLog(Configuration filter, Func<uint, string> readEntity, Action<string> warning)
        {
            var control = AddressStore.ActorControlOpcodeLocatePtr.Read<ushort>(2);
            var self = AddressStore.ActorControlSelfOpcodeLocatePtr.Read<ushort>(2);
            var target = AddressStore.ActorControlTargetOpcodeLocatePtr.Read<ushort>(2);
            if (control == 0 || self == 0 || target == 0 || control == self || control == target || self == target)
                throw new InvalidOperationException("ActorControl 系列 opcode 为零或重复。");

            _actorControlOpcodes = (control, self, target);
            Filter = filter;
            _readEntity = readEntity;
            _warning = warning;
        }

        internal void OnNetworkReceived(string connection, long epoch, byte[] message)
        {
            // NetworkReceived 每次传入一个完整分段，含 0x20 字节的消息头。
            if (message.Length < 0x20)
                return;

            var opcode = BitConverter.ToUInt16(message, 0x12);
            int line;
            if (opcode == _actorControlOpcodes.Control && message.Length == 0x38)
                line = ActorControlLine;
            else if (opcode == _actorControlOpcodes.Self && message.Length == 0x48)
                line = ActorControlSelfLine;
            else if (opcode == _actorControlOpcodes.Target && message.Length == 0x40)
                line = ActorControlTargetLine;
            else
                return;

            string warning = null;
            lock (_entities)
            {
                if (_stopped)
                    return;

                var category = BitConverter.ToUInt16(message, 0x20);
                var filter = Filter;
                var listed = ActorControlCategories.TryGetValue(category, out var info);
                if (listed ? filter.DisabledActorControlCategories.Contains(category) : !filter.LogUnlistedActorControl)
                    return;

                var id = BitConverter.ToUInt32(message, 4);
                string entity;
                try
                {
                    entity = GetEntity(id, Stopwatch.GetTimestamp());
                }
                catch (Exception error)
                {
                    // 实体在读取期间消失时，仍保留包中的 ID、子类和原始参数。
                    entity = EmptyEntity;
                    warning = "读取解析日志关联实体失败：" + error.Message;
                }

                try
                {
                    var payload = FormatActorControl(message, line, id, entity, category, info.Name ?? "Unknown");
                    XivPluginInterop.LogOutput.WriteLine((LogMessageType)line,
                        DateTimeOffset.FromUnixTimeMilliseconds(epoch).LocalDateTime, payload);
                }
                catch (Exception error)
                {
                    warning = "写入解析日志失败：" + error.Message;
                }

                if (warning == _lastError)
                    return;
                _lastError = warning;
            }

            if (warning != null)
                _warning(warning);
        }

        private static string FormatActorControl(byte[] message, int line, uint id, string entity, ushort category, string name)
        {
            uint Param(int index) => BitConverter.ToUInt32(message, 0x20 + index * sizeof(uint));
            var payload = $"{category:X4}|{name}|{id:X8}|{entity}|{Param(1):X}|{Param(2):X}|{Param(3):X}|{Param(4):X}";
            if (line == ActorControlSelfLine)
                return payload + $"|{Param(5):X}|{Param(6):X}|{Param(7):X}|{Param(8):X}";
            if (line == ActorControlTargetLine)
                return payload + $"|{BitConverter.ToUInt64(message, 0x38):X}";
            return payload;
        }

        // 只缓存成功读取的快照，命中不续期。每次查询按写入顺序移除已满 5 ms 的快照。
        internal string GetEntity(uint id, long now)
        {
            while (_expiry.Count != 0 && now - _expiry.Peek().Time >= CacheTicks)
                _entities.Remove(_expiry.Dequeue().Id);

            if (!_entities.TryGetValue(id, out var entity))
            {
                entity = _readEntity(id);
                if (entity == null)
                    return EmptyEntity;

                _entities.Add(id, entity);
                _expiry.Enqueue((id, now));
            }

            return entity;
        }

        internal void ClearEntities()
        {
            lock (_entities)
            {
                _entities.Clear();
                _expiry.Clear();
            }
        }

        // 取消订阅不会中止已分发的回调。断开游戏进程前等待当前日志写入完成。
        internal void Stop()
        {
            lock (_entities)
                _stopped = true;
        }
    }
}
