using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.EntityDefs;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P63核爆
    {
        // 0～5 为西北起逆时针的六颗宇宙彗星，6、7 为正北和正南的宇宙流星。
        private readonly SimActor[] _meteors = new SimActor[8];

        private void AddMeteors(SimTimeline timeline)
        {
            timeline.At(8.05, ShowMeteors, "陨石落点");
            // 先在场中起读，读条期间生成陨石。结算后法系有 8.1 秒动画锁。
            timeline.At(8.05, () => UseLimitBreak(7, point: new Vector3(Center, 0)), "D4 对场中释放法系极限技");
            timeline.At(8.36, () => Scene.PlayMapEffect(0x15, 2), "宇宙流星场地演出");
            timeline.At(8.48, SpawnMeteors, "生成六颗彗星和两颗流星");
            timeline.At(20.5, () => Impact(0, 6, "宇宙彗星"), "宇宙彗星坠落");
            timeline.At(20.7, () => UseLimitBreak(6, Scene.OmegaP6), "D3 从北侧向南释放远敏极限技");
            timeline.At(30.5, () => Impact(6, 2, "宇宙流星"), "宇宙流星坠落");
        }

        private void ShowMeteors()
        {
            for (uint slot = 0x0C; slot <= 0x13; slot++)
                Scene.PlayMapEffect(slot, 2, 4);
        }

        /// <summary>彗星位于半径 13 米的六个方向，流星位于南北各 10 米。加入敌对列表时保留全队原本的攻击目标。</summary>
        private void SpawnMeteors()
        {
            for (var i = 0; i < 6; i++)
            {
                var index = i;
                var point = Center + PolarDir(13, i, -6);
                var spec = Npcs.宇宙彗星_小.At(point, (float)point.HeadingTo(Center));
                Scene.EntityManager.SpawnNetworkBNpc(spec, actor => Register(index, actor));
            }

            Scene.EntityManager.SpawnNetworkBNpc(Npcs.宇宙流星_大.At(Center + PolarDir(10, 0, 4)), actor => Register(6, actor));
            Scene.EntityManager.SpawnNetworkBNpc(Npcs.宇宙流星_大.At(Center + PolarDir(10, 2, 4)), actor => Register(7, actor));

            void Register(int index, SimActor actor)
            {
                _meteors[index] = actor;
                actor.SetPartyEnmity(false, 100, 90, 30, 30, 50, 50, 50, 50);
            }
        }

        /// <summary>陨石被击破时解除对应落点，死亡演出八秒后回收。</summary>
        private void DamageMeteor(int index, uint damage)
        {
            var meteor = _meteors[index];
            meteor.TakeDamage(damage);
            if (meteor.Entity.Hp > 0)
                return;

            _meteors[index] = null;
            meteor.ActorControl(ActorControlCategory.SetCharacterMode, 2);
            meteor.SetTargetable(false);
            Scene.PlayMapEffect((uint)(index < 6 ? 0x11 - index : 0x12 + index - 6), 8);
            meteor.Despawn(8);
        }

        /// <summary>到时尚未击破的每颗陨石均会独立坠落。</summary>
        private void Impact(int first, int count, string name)
        {
            var remaining = _meteors.Skip(first).Take(count).Where(actor => actor != null).ToArray();
            if (remaining.Length == 0)
                return;

            // 每颗独立结算，全部坠落后再报告本批实际受击者。
            var affected = new HashSet<int>();
            foreach (var meteor in remaining)
            {
                var hit = meteor.ExecuteUntargeted(Actions.宇宙流星_坠落);
                affected.UnionWith(hit.Hits.Select(member => member.Slot));
            }

            var reason = first == 0 ? "法系 LB3 需覆盖六颗彗星。" : "法系和远敏 LB3 均需覆盖南北两颗流星。";
            Fail(MechanicError.Rule(name, affected, $"仍有 {remaining.Length} 颗未被击破。{reason}"));
        }
    }
}
