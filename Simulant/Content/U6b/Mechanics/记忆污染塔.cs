using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Presets;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Core.Entity;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using System.Numerics;

namespace Simulant.Content.U6b.Mechanics
{
    /// <summary>P1/5 共用。塔身和底圈占用相邻两个 EObj 槽。单人塔和双人塔都只计入持有循环程序的队员。</summary>
    internal sealed class 记忆污染塔
    {
        private readonly Scene _scene;
        private readonly EventObject _light;
        private readonly EventObject _ring;
        private readonly ActionArea _area = Actions.清除记忆污染.Area;
        private readonly int _capacity;
        private ushort _state;

        internal Vector2 Position { get; }

        /// <summary>
        /// firstIndex 用于指定连续的两个 EObj 槽位；isDouble 指定单/双人塔。
        /// </summary>
        internal 记忆污染塔(SimPresetBase<Scene> preset, int firstIndex, Vector2 position, bool isDouble)
        {
            _scene = preset.Scene;
            Position = position;
            _capacity = isDouble ? 2 : 1;
            _state = LightState();
            _light = Spawn(firstIndex, isDouble ? 2013246u : 2013245u, _state);
            _ring = Spawn(firstIndex + 1, 2013244, 0x2);
            preset.Poll(0.10, Refresh, "检查塔", firstDelay: 0.10);
        }

        private EventObject Spawn(int index, uint baseId, ushort initialState)
            => _scene.SpawnEObj(new EventObjectSpawnSpec
            {
                Index = (byte)index,
                BaseId = baseId,
                SharedTimelineState = initialState,
                Pos = new Vector3(Position, 0)
            });

        // 空塔为 0x8，一人为 0x10，双人塔满员为 0x20。生成时已有队员入塔也直接显示对应状态。
        private ushort LightState()
        {
            var count = 0;
            foreach (var member in _scene.Party)
            {
                if (!member.IsActive || !_area.Contains(member.JudgementPosition, Position, 0))
                    continue;
                if (!member.HasStatus(Statuses.循环程序))
                    continue;

                count++;
                if (count == _capacity)
                    break;
            }
            return (ushort)(0x8 << count);
        }

        private bool Refresh()
        {
            if (!_light.IsAlive)
                return false;

            var current = LightState();
            if (current != _state)
            {
                _light.SetSharedTimelineState(current);
                _state = current;
            }
            return true;
        }

        /// <summary>漏塔爆炸对完整小队判定范围。已踩过塔的队员也会受击，已有破灭之印时触发死亡宣告。</summary>
        internal static void Detonate(SimActor helper, PartySnapshot party)
        {
            var hit = helper.Execute(Actions.引爆记忆污染, snapshot: party);
            foreach (var actor in hit.HitActors)
                U6bPreset.ApplyDoom(actor, helper, 11);
        }

        internal void Remove()
        {
            _scene.RemoveEObj(_light);
            _scene.RemoveEObj(_ring);
        }
    }
}
