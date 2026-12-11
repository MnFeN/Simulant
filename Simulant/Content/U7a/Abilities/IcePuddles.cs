using Simulant.Content.U7a.Presets;
using Simulant.Core.Entity;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7a.Abilities
{
    internal sealed class IcePuddles
    {
        private const double IcePuddleActivationDelay = 3;
        private readonly Dictionary<int, (Vector2 Center, float Radius, double ActiveAt, HashSet<int> Hit)> _icePuddles
            = new Dictionary<int, (Vector2, float, double, HashSet<int>)>();
        private bool _watchingIcePuddles;

        internal IEnumerable<(Vector2 Center, float Radius)> Active(double now)
            => _icePuddles.Values.Where(puddle => now >= puddle.ActiveAt).Select(puddle => (puddle.Center, puddle.Radius));

        internal void Add(U7aPreset preset, int index, Vector2 position, float radius, double spawnAt, double fadeAt, double removeAt)
        {
            var scene = preset.scene;
            EventObject puddle = null;
            preset.Scheduler.Schedule(preset.Origin + spawnAt, () =>
            {
                puddle = scene.EntityManager.SpawnEObj(new EventObjectSpawnSpec
                {
                    // 原生地景道具使用低位槽，冰圈从后段空闲区生成。
                    Index = (byte)(24 + index),
                    BaseId = 2014287,
                    EventId = 0x800375BF,
                    TargetableFlags = 5,
                    Pos = new Vector3(position, 0),
                    SharedGroupState = (uint)(0x500003 + index * 0x10000)
                });
                _icePuddles.Add(index, (position, radius, preset.Now + IcePuddleActivationDelay, new HashSet<int>()));
                if (!_watchingIcePuddles)
                {
                    _watchingIcePuddles = true;
                    preset.Scheduler.ScheduleAfter(IcePuddleActivationDelay, () => WatchIcePuddles(preset), "检查冰圈残留");
                }
            }, "生成冰圈残留");
            preset.Scheduler.Schedule(preset.Origin + fadeAt, () =>
            {
                _icePuddles.Remove(index);
                puddle?.SetEventState(7);
            }, "冰圈残留消退");
            preset.Scheduler.Schedule(preset.Origin + removeAt, () =>
            {
                if (puddle != null)
                    scene.EntityManager.Delete(puddle);
            }, "回收冰圈残留");
        }

        private void WatchIcePuddles(U7aPreset preset)
        {
            if (_icePuddles.Count == 0)
            {
                _watchingIcePuddles = false;
                return;
            }
            var snapshot = PartySnapshot.Capture(preset.scene.Party);
            foreach (var puddle in _icePuddles.Values)
            {
                if (preset.Now < puddle.ActiveAt)
                    continue;
                var hit = snapshot.InArea(ActionArea.Circle(puddle.Radius), puddle.Center)
                    .Where(p => puddle.Hit.Add(p.Slot)).Select(p => p.Slot).ToArray();
                if (hit.Length != 0)
                    preset.Report(MechanicError.Rule("冰圈残留", hit, "进入了仍然生效的残留范围。"));
            }
            preset.Scheduler.ScheduleAfter(0.12, () => WatchIcePuddles(preset), "检查冰圈残留");
        }
    }
}
