using Simulant.Content.U6a.ActionDefs;
using Simulant.Content.U6a.EntityDefs;
using Simulant.Content.U6a.Presets;
using Simulant.Core.Entity;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Timeline;
using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U6a.Mechanics
{
    internal static class 旋风冲
    {
        internal static void Cast(U6aPreset preset)
        {
            var scene = preset.Scene;
            (Vector2 Position, EventObject Object)[] twisters = null;
            scene.维德佛尔尼尔.Cast(Actions.旋风冲).OnHit(hit => preset.ReportHits("旋风冲", hit));
            preset.Scheduler.Play(new SimTimeline()
                .At(6.9, LockPositions, "旋风取点")
                .At(7.3, Spawn, "旋风出现")
                .At(12.15, Expire, "旋风消散"));

            void LockPositions()
            {
                twisters = scene.Snapshot().Alive().Members
                    .Select(member => (member.Position, (EventObject)null)).ToArray();
            }

            void Spawn()
            {
                for (var i = 0; i < twisters.Length; i++)
                    twisters[i].Object = scene.SpawnEObj(ArenaObjects.旋风((byte)(8 + i), twisters[i].Position));

                preset.Poll(1.0 / 30, Check, "接触旋风", firstDelay: 0.4);
            }

            // 旋风接触半径暂按 1 米，触发后另按 8 米判定波及范围。
            bool Check()
            {
                if (twisters.Length == 0)
                    return false;

                var snapshot = scene.Snapshot().Alive();
                foreach (var twister in twisters)
                {
                    foreach (var member in snapshot.Members)
                    {
                        if (Vector2.DistanceSquared(member.Position, twister.Position) > 1)
                            continue;

                        var hit = scene.NextDummy(twister.Position).Execute(Actions.旋风, member.Actor, snapshot: snapshot);
                        preset.Fail(MechanicError.Rule("旋风", hit.Hits.Select(m => m.Slot),
                            $"{U6aPreset.Roles[member.Slot]} 踩到旋风，波及周围 8 米内的队员。")
                            .WithAttribution(new[] { member.Slot }, "自身进入了旋风的触发范围"));
                    }
                }
                return true;
            }

            void Expire()
            {
                foreach (var twister in twisters)
                    scene.RemoveEObj(twister.Object);
                twisters = Array.Empty<(Vector2, EventObject)>();
            }
        }
    }
}
