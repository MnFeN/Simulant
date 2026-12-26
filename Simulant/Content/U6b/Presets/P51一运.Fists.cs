using Simulant.Content.U6b.EntityDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Game;
using Simulant.Simulation.Runtime;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P51一运
    {
        private readonly SimActor[] _fists = new SimActor[8];
        private readonly bool[] _blueFist = new bool[8];

        /// <summary>一侧的两对分别是双蓝、双黄。另一侧两对均为发起端黄拳、接收端蓝拳。</summary>
        private void DrawFistColors()
        {
            var mixed = Random.Next(2) * 4;
            var uniform = 4 - mixed;
            var blue = Random.Next(2) == 0;
            for (var i = 0; i < 4; i++)
            {
                _blueFist[_lineSlots[uniform + i]] = i < 2 ? blue : !blue;
                _blueFist[_lineSlots[mixed + i]] = i % 2 == 1;
            }
        }

        private void SpawnFists()
        {
            // 飞拳带 0x20 隐藏标记生成。按一运起读时间统一渐显，晚就绪的飞拳交付后立即补播。
            var showAt = TimelineOrigin + 17.1;
            foreach (var slot in _lineSlots.Reverse())
            {
                var fist = _blueFist[slot] ? Npcs.蓝拳 : Npcs.黄拳;
                var position = Scene.Party[slot].JudgementPosition;
                var heading = (float)((2 * MovementRandom.NextDouble() - 1) * π);
                Scene.EntityManager.SpawnNetworkBNpc(fist.At(position, heading), actor =>
                {
                    _fists[slot] = actor;
                    Scheduler.Schedule(showAt, () => actor.ActorControl(ActorControlCategory.PlayEntranceTimeline, 1, 142), "火箭飞拳渐显");
                });
            }
        }

        /// <summary>各拳锁定对应队员脚下。落点两米内有异色拳则为半径三米的爆炸，否则为大爆炸。</summary>
        private void LockFists()
        {
            var points = Scene.Party.Select(actor => actor.JudgementPosition).ToArray();
            foreach (var slot in _lineSlots.Reverse())
            {
                var paired = AllSlots.Any(other => _blueFist[slot] != _blueFist[other]
                    && Vector2.DistanceSquared(points[slot], points[other]) < 4);
                火箭飞拳.Cast(this, _fists[slot], points[slot], paired);
            }
        }

        private void HideFists()
        {
            foreach (var slot in _lineSlots.Reverse())
            {
                var fist = _fists[slot];
                fist.ActorControl(ActorControlCategory.ActorVisualControl, fist.Id, 1, 0, 100);
                fist.Despawn(1.35);
            }
        }
    }
}
