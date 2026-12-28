using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.EntityDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System.Linq;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P51一运
    {
        // 从眼睛开始，顺时针每 60 度一只。9D 每次将面向增加 20 度，9C 相反。
        private readonly SimActor[] _arms = new SimActor[6];
        private int[] _armOrder;
        private readonly int[] _turns = new int[6];

        private double ArmAngle(int index) => _east + π / 2 - index * π / 3;

        private void SpawnArms()
        {
            _armOrder = Random.Shuffled(0, 1, 2, 3, 4, 5);
            for (var i = 0; i < 6; i++)
            {
                var index = _armOrder[i];
                var angle = ArmAngle(index);
                var left = i >= 3;
                var arm = left ? Npcs.左臂 : Npcs.右臂;
                var spec = arm.At(Center + Polar(20, angle), (float)NormalizeRad(angle + π));
                Scene.EntityManager.SpawnNetworkBNpc(spec, ShowArm);

                void ShowArm(SimActor actor)
                {
                    _arms[index] = actor;
                    actor.PlayTimeline(left ? 7748u : 7747u);
                }
            }
        }

        /// <summary>六手按顺时针两组三连排布，每组为 9C、随机、9D。两只可变的手在直径两端。</summary>
        private void MarkTurns()
        {
            var offset = Random.Next(3);
            for (var i = 0; i < 6; i++)
            {
                var part = (i + offset) % 3;
                _turns[i] = part == 0 ? -1 : part == 2 ? 1 : Random.Next(2) * 2 - 1;
            }

            // 头标按生成顺序倒序发出，首发瞄准和后续旋转按生成顺序结算。
            foreach (var index in _armOrder.Reverse())
                _arms[index].ActorControl(ActorControlCategory.TargetIcon, _turns[index] > 0 ? 0x9Du : 0x9Cu, _arms[index].Id);
        }

        private void AimArms()
        {
            foreach (var index in _armOrder)
                超能脉冲_转转手.Fire(this, _arms[index], _turns[index]);
        }

        private void HideArms()
        {
            for (var i = 0; i < 6; i++)
            {
                var arm = _arms[_armOrder[i]];
                arm.PlayTimeline(i >= 3 ? 7738u : 7737u);
                arm.Despawn(2);
            }
        }

        /// <summary>盾击从离 M 最近的两人中抽一人。按实际受击者安排单吃，其余三名蓝线队员分摊。</summary>
        private void ShieldBash(int slot)
        {
            _shield = slot;
            if (_shield != _order[0] && _shield != _order[1])
                Fail(MechanicError.Rule("盾连击 S", new[] { _shield }, "应由远世界组两人靠近场中引导盾击。"));
        }

        /// <summary>扇形和读条朝向侧面，结算演出朝场中。出刀后转身背向场中。</summary>
        private void BuildSweep(SimTimeline timeline)
        {
            var right = Sweep == Side.Right;
            var action = right ? Actions.回旋式波动炮_右 : Actions.回旋式波动炮_左;
            var heading = (float)NormalizeRad(_east + (right ? -π / 2 : π / 2));
            timeline.At(41.45, () => _clone.BeginCast(action, heading: heading), "回旋式波动炮读条");
            timeline.At(51.5, ResolveSweep, "回旋式波动炮判定");
            timeline.At(52.35, () => _clone.ActorMove(_clone.Pos3D, (float)NormalizeRad(_east + π), 0), "回旋式波动炮转身");

            void ResolveSweep()
            {
                var check = AvoidArea("回旋式波动炮", action, _clone.Pos, heading, MechanicFailureSeverity.Fatal);
                Scene.Run(check.From(_clone, heading: (float)_east));
            }
        }
    }
}
