using Simulant.Content.U6a.ActionDefs;
using Simulant.Content.U6a.StatusDefs;
using Simulant.Simulation.Runtime;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6a.Mechanics
{
    /// <summary>教皇厅和营救奥尔什方共用的光翼与刻印。</summary>
    internal static class 苍穹光翼
    {
        internal static void Grant(SimActor adelphel, SimActor charibert)
        {
            // 阿代尔斐尔以自身为演出目标，两个状态都给沙里贝尔。
            adelphel.Execute(Actions.苍穹光翼, hits: new[] { charibert });
            charibert.SetStatus(Statuses.苍穹光翼守护, source: adelphel);
            charibert.SetStatus(Statuses.苍穹光翼进攻, source: adelphel);
        }

        /// <summary>一次选出两名最近的引导者，两道扇形各自按实际命中名单施加光耐降低和刻印。</summary>
        internal static void Flash(Scene scene, SimActor charibert)
        {
            var origin = charibert.Pos;
            var targets = scene.Snapshot().Alive().Nearest(origin, 2);
            var action = Actions.光翼闪;
            action.HitStatus = Statuses.苍穹刻印.OnExpire(CastBrand);
            foreach (var target in targets)
            {
                var heading = (float)(target.Position - origin).Heading();
                var hit = scene.NextDummy(origin, heading).Execute(action, snapshot: scene.Snapshot().Alive());
                foreach (var actor in hit.HitActors)
                    actor.SetStatus(Statuses.光属性耐性降低_光翼闪, source: hit.Caster);
            }

            // 刻印自然结束时才锁定地面位置。
            void CastBrand(SimActor holder)
                => scene.NextDummy(holder.Pos).CastUntargeted(Actions.苍穹刻印);
        }
    }
}
