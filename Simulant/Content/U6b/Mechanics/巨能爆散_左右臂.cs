using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.EntityDefs;
using Simulant.Content.U6b.Presets;
using Simulant.Simulation.Runtime;
using System.Numerics;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Mechanics
{
    /// <summary>单只手臂在场中生成，移至指定方向显形，原地释放半径 11 米的巨能爆散后退场。</summary>
    internal sealed class 巨能爆散_左右臂
    {
        private readonly U6bPreset _preset;
        private readonly bool _left;
        private SimActor _arm;

        internal 巨能爆散_左右臂(U6bPreset preset, bool left)
        {
            _preset = preset;
            _left = left;
            var arm = left ? Npcs.左臂 : Npcs.右臂;
            preset.Scene.EntityManager.SpawnNetworkBNpc(arm.At(Center, πf), actor => _arm = actor);
        }

        internal void Show(int dir6)
        {
            var point = Center + PolarDir(14, dir6, 6);
            _arm.ActorSetPos(new Vector3(point, 0), (float)(dir6 + 3).DirToRad(6));
            _arm.PlayTimeline(_left ? 7748u : 7747u);
        }

        internal void Cast(int round)
        {
            _arm.Cast(Actions.巨能爆散).OnHit(hit => _preset.CheckDamageDown($"第 {round} 组巨能爆散", hit));
        }

        internal void Hide()
        {
            _arm.PlayTimeline(_left ? 7738u : 7737u);
            _arm.Despawn(2);
        }
    }
}
