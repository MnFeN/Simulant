using Lumina.Excel.Sheets;
using Simulant.ACT;
using Simulant.Core.Entity;
using Simulant.Game.Data;
using System;
using System.Collections.Concurrent;

namespace Simulant.Simulation.Runtime
{
    internal sealed partial class SimCombatLog
    {
        private readonly ConcurrentDictionary<EntityIdentity, (string Name, string AnnouncedFields)> _encounterCombatants =
            new ConcurrentDictionary<EntityIdentity, (string, string)>();

        internal bool TrackEncounterCombatants { get; set; }

        internal void AddEncounterNpc(Character actor, NetworkNpcSpawnSpec spec)
        {
            if (!TrackEncounterCombatants || spec.BNpcNameId == 0)
                return;

            Record(time =>
            {
                var name = TextField(spec.Name);
                if (name.Length == 0 && GameDataService.Instance.GetSheet<BNpcName>().TryGetRow(spec.BNpcNameId, out var row))
                    name = TextField(row.Singular.ExtractText());
                AddEncounterCombatant(time, actor, name, spec.BNpcNameId, spec.BNpcBaseId);
            });
        }

        internal void AddEncounterPlayer(Character actor, string name)
        {
            if (TrackEncounterCombatants)
                Record(time => AddEncounterCombatant(time, actor, TextField(name), 0, 0));
        }

        private void AddEncounterCombatant(DateTimeOffset time, Character actor, string name, uint nameId, uint baseId)
        {
            if (name.Length == 0)
                name = ActorName(actor);
            if (name.Length == 0)
                return;

            // 隐藏演员的原生名字可能为空，读条和结算仍须使用生成模板中的本地化名字。
            _encounterCombatants[actor.Identity] = (name, null);
            // 已经被 ACT 内存扫描登记的实体沿用原生 03。
            if (XivNetworkLog.HasCombatant(actor.Id))
                return;

            var fields = FormattableString.Invariant($"{actor.Id:X8}|{name}|{(byte)actor.Job:X2}|{actor.Level:X1}|0000|00||{nameId}|{baseId}");
            Write(3, time, $"{fields}|{Vitals(actor)}");
            _encounterCombatants[actor.Identity] = (name, fields);
        }

        internal string CaptureEncounterRemoval(Character actor)
        {
            if (!_encounterCombatants.TryGetValue(actor.Identity, out var combatant) || combatant.AnnouncedFields == null)
                return null;

            // 被后续扫描接管的演员也由原解析插件写 04。
            string removal = null;
            Record(_ =>
            {
                if (!XivNetworkLog.HasCombatant(actor.Id) && actor.IsAlive)
                    removal = FormattableString.Invariant($"{combatant.AnnouncedFields}|{Vitals(actor)}");
            });
            return removal;
        }

        internal void RemoveEncounterCombatant(Character actor, string payload)
        {
            _encounterCombatants.TryRemove(actor.Identity, out _);
            if (payload != null)
                Record(time => _write(4, payload, time));
        }
    }
}
