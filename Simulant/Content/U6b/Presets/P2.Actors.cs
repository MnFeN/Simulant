using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Presets.P2Plan;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P2Logic
    {
        private readonly SimActor[] _first = new SimActor[2], _blade = new SimActor[2];
        private SimActor _shield, _arrow, _meteor;
        private void Double(bool female, Vector2 pos, Action<SimActor> bind, bool armed = false)
        {
            // Named projections have visible models but never join either boss's enmity table.
            EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec {
                BNpcBaseId=female ? 15715u : 15714u, BNpcNameId=female ? 7634u : 7633u,
                Pos=V(pos), Heading=Aim(Center-pos), Level=90, Targetable=false, EnemyListVisibility=false,
                ModelState=(byte)(armed ? 4 : 0)
            }, actor => {
                actor.FollowTopEnmity=EnmityFollowMode.Disabled;
                bind(actor);
                if (armed && !female) actor.ActorControl(ActorControlCategory.SetModelAttributes,0x31);
                actor.ActorControl(ActorControlCategory.PlayActionTimeline,0x1E43);
            }, timeoutSeconds:1.75); // shortest lead: 2.037s; stop cleanly on a missed spawn
        }
        private void Retire(params SimActor[] actors)
        {
            foreach (var a in actors) if (a?.IsActive == true) EntityManager.Delete(a);
        }
        private void MaleForm(bool armed)
        {
            var male = _twins[1]; // 7B1C, 7E71, 7B42 and 7B44: 15713
            male.ActorControl(ActorControlCategory.SetModelAttributes, armed ? 0x31u : 0x32u);
            male.ActorControl(ActorControlCategory.SetModelState, armed ? 4u : 0u);
            if (armed) male.ActorControl(ActorControlCategory.PlayActionTimeline,0x1E43);
        }

        private readonly HashSet<MarkerType> _marks = new HashSet<MarkerType>();
        private static readonly MarkerType[] Numbers = { MarkerType.Attack1, MarkerType.Attack2,
            MarkerType.Attack3, MarkerType.Attack4, MarkerType.Attack5, MarkerType.Attack6,
            MarkerType.Attack7, MarkerType.Attack8 };
        private void ClearMarks()
        {
            foreach (var mark in _marks.ToArray())
                try { EntityManager.Mark(mark,SimCombatLog.NoTarget); _marks.Remove(mark); }
                catch (Exception ex) { _host.LogWarning("[P2] 头标回收失败："+ex.Message); }
        }
        private void MarkAll(Func<int,MarkerType> select)
        {
            ClearMarks();
            foreach (var slot in All)
            {
                var mark = select(slot);
                EntityManager.Mark(mark,Party[slot].Id);
                _marks.Add(mark);
            }
        }
        private void Formation() => MarkAll(i => i==0 ? MarkerType.Bind1 : i==1 ? MarkerType.Bind2 : Numbers[i-2]);
        private void Focus(int[] slots) => MarkAll(i => i==slots[0] ? MarkerType.Bind1 : i==slots[1] ? MarkerType.Bind2 : Numbers[i]);
        private void ShieldMarks() => MarkAll(i => i==0 ? MarkerType.Stop1 : i==1 ? MarkerType.Stop2 : Numbers[i]);
        private void MeteorMarks(int victim = -1)
        {
            var bind = new[] {MarkerType.Bind1,MarkerType.Bind2,MarkerType.Bind3};
            MarkAll(i => {
                int meteor = Array.IndexOf(Plan.Meteors,i);
                if (meteor >= 0) return bind[meteor];
                if (i == victim) return MarkerType.Square;
                return i==0 ? MarkerType.Stop1 : i==1 ? MarkerType.Stop2 : Numbers[i];
            });
        }
    }
}
