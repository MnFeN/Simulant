using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Presets;
using Simulant.Content.U7a.StatusDefs;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;

namespace Simulant.Content.U7a.Mechanics
{
    /// <summary>死刑点名一名坦克，另一名坦克随即挑衅。爆印到期时以持有者和离他最近的队员为中心各爆炸一次，由两名坦克分开承受。</summary>
    internal static class 连锁爆印
    {
        internal static SimTimeline Build(U7aPreset preset, int target, double provokeAt)
        {
            var scene = preset.Scene;
            var boss = preset.Boss;
            var other = target ^ 1;
            return new SimTimeline()
                .At(0, StartCast, "连锁爆印铭刻读条")
                .At(provokeAt, Provoke, "另一名坦克挑衅");

            void StartCast()
            {
                preset.Icon(target, 0xDA);
                boss.Cast(Actions.连锁爆印铭刻, scene.Party[target]).OnHit(ApplyMark);
            }

            void Provoke()
            {
                if (other != preset.Self && boss.GetPartyEnmityOrder()[0] == scene.Party[target])
                    scene.Party[other].Provoke(boss);
            }

            void ApplyMark(ActionResult hit)
            {
                boss.PlayVoice(8202401);
                foreach (var actor in hit.HitActors)
                {
                    actor.SetStatus(Statuses.连锁爆印.OnExpire(Explode), source: boss);
                    actor.SetStatus(Statuses.物理受伤加重.Duration(14), source: boss);
                }
            }

            void Explode(SimActor holder)
            {
                var snapshot = scene.Snapshot();
                var nearest = snapshot.Nearest(snapshot.PositionOf(holder), 1, holder)[0];
                scene.Run(snapshot, preset.GroundHit("爆印", Actions.爆印, target, target));
                scene.Run(snapshot, preset.GroundHit("爆印", Actions.爆印, nearest.Slot, other));
            }
        }
    }
}
