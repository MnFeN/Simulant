using Simulant.Content.U6b.EntityDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P22协作程序LB
    {
        private SimActor _memoryF;
        private SimActor _memoryM;
        private SimActor _bladeF;
        private SimActor _bladeM;
        private SimActor _meteorF;
        private SimActor _shieldM;
        private SimActor _archerM;
        private readonly SimTether[] _blades = new SimTether[2];

        /// <summary>按宇宙记忆 F/M、刀光剑舞 F/M、陨石 F、盾击 M、天箭 M 顺序生成。后三个分身占不同的十二方。</summary>
        private void SpawnLimitlessClones()
        {
            var manager = Scene.EntityManager;
            var bladeDir8 = Random.Next(4) * 2 + 1;
            var dirs12 = Random.Shuffled(Enumerable.Range(0, 12).ToArray());
            manager.SpawnNetworkBNpc(Npcs.欧米茄F分身_P2.At(new Vector2(104, 86), 0), actor => _memoryF = actor);
            manager.SpawnNetworkBNpc(Npcs.欧米茄M分身_P2.At(new Vector2(96, 86), 0), actor => _memoryM = actor);
            manager.SpawnNetworkBNpc(Npcs.欧米茄F分身_P2.At(Center + PolarDir(22, bladeDir8, 8),
                (float)(bladeDir8 + 4).Dir8ToRad()), actor => _bladeF = actor);
            manager.SpawnNetworkBNpc(Npcs.欧米茄M分身_P2.At(Center + PolarDir(22, bladeDir8 + 4, 8),
                (float)bladeDir8.Dir8ToRad()), actor => _bladeM = actor);
            manager.SpawnNetworkBNpc(Npcs.欧米茄F分身_P2.At(Center + PolarDir(22, dirs12[0], 12),
                (float)(dirs12[0] + 6).DirToRad(12)), actor => _meteorF = actor);
            manager.SpawnNetworkBNpc(Npcs.欧米茄M分身_P2.At(Center + PolarDir(22, dirs12[1], 12),
                (float)(dirs12[1] + 6).DirToRad(12)), actor => _shieldM = actor);
            manager.SpawnNetworkBNpc(Npcs.欧米茄M分身_P2.At(Center + PolarDir(22, dirs12[2], 12),
                (float)(dirs12[2] + 6).DirToRad(12)), actor => _archerM = actor);
        }

        private void RevealLimitlessClones()
        {
            Scene.OpticalUnit.ActorSetPos(new Vector3(100, 55, 0), 0);
            Scene.PlayMapEffect(1, 2);
            _bladeF.PlayTimeline(7747);
            _bladeM.PlayTimeline(7747);
            _meteorF.PlayTimeline(7747);
            _shieldM.PlayTimeline(7747);
            _archerM.PlayTimeline(7747);
        }

        private void RevealMemory()
        {
            _memoryF.PlayTimeline(7747);
            _memoryM.PlayTimeline(7747);
        }

        private static void DismissClones(double delay, params SimActor[] actors)
        {
            foreach (var actor in actors)
            {
                actor.PlayTimeline(7737);
                actor.Despawn(delay);
            }
        }

        private SimActor NorthBlade => _bladeF.JudgementPosition.Y < Center.Y ? _bladeF : _bladeM;

        /// <summary>一人一根初始连线，移动时可以从目标端截走。北边交给 MT，南边交给 ST。</summary>
        private void LinkBlades()
        {
            var order = DrawLivingSlots(2);
            var tankF = NorthBlade == _bladeF ? 0 : 1;
            if (order.Length > 0)
                _blades[tankF] = OmegaMF.BladeDance(this, _bladeF, order[0], tankF, female: true);
            if (order.Length > 1)
                _blades[1 - tankF] = OmegaMF.BladeDance(this, _bladeM, order[1], 1 - tankF, female: false);
            else
                Report(MechanicError.Rule("刀光剑舞", order, "存活队员不足两人，无法分别引导两根线。"));
        }

        private void ResolveShield(int bashed)
        {
            MoveForEnergyStack(bashed);
            if (bashed > 1)
                Fail(MechanicError.Rule("盾连击 S", new[] { bashed }, "两名坦克应在盾牌两侧引导，其他人留在场中。"));
        }
    }
}
