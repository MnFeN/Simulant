using Simulant.Content.U6a.ActionDefs;
using Simulant.Content.U6a.EntityDefs;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Runtime.PlayerActions;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;
using CharacterModes = Simulant.Game.FFCS.Client.Game.Character.CharacterModes;

namespace Simulant.Content.U6a.Presets
{
    internal sealed partial class P52死刻
    {
        private void BuildMeteors(SimTimeline timeline, SimTimeline cleared)
        {
            const double spawn = 35.13;
            const double cast = 3;
            const int d3 = (int)Role8.D3 - 1;
            const int d4 = (int)Role8.D4 - 1;
            var north = Center + PolarDir8(14, 0);

            // 正北起逆时针编号，相隔四个方向的两颗共用击破时间。整轮只抽一次倍率。
            var baseSeconds = Random.Shuffled(3, 5, 7, 9);
            var scale = 1 + Random.NextDouble() * (14.0 / 9 - 1);
            double Lifetime(int dir8) => baseSeconds[dir8 % 4] * scale;

            var targetDir8 = new int[8];
            var stars = new SimActor[8];
            var markers = new EventObject[8];
            for (var dir8 = 0; dir8 < 8; dir8++)
                AddMeteor(dir8, Lifetime(dir8));

            Scene.EntityManager.LimitBreakResolved += OnLimitBreak;
            timeline.At(26.3, () => Scene.圣骑士努德内.Cast(Actions.陨石圣星), "陨石圣星读条");
            timeline.At(33.1, PositionPartyForMeteors, "远程负责场地北侧，其他人打下半场流星圣纹");
            // 按 38.78 秒释放星体风暴倒推起读，砸中首目标还需 112 帧。
            timeline.At(38.78 - cast, CastLimitBreak, "D4 对正北流星圣纹释放星体风暴");
            timeline.At(36.39, () => Scene.圣骑士努德内.PlayTimeline(4573), "努德内退场");

            void PositionPartyForMeteors()
            {
                // 远程负责上半场，其他人打下半场
                targetDir8[d3] = _landings[d3].X < Center.X ? 1 : 7;
                targetDir8[d4] = 0;
                var lower = AllSlots.Take(d3).OrderBy(slot => _landings[slot].X).ToArray();
                var lowerDir8 = new[] { 2, 3, 4, 4, 5, 6 };
                for (var i = 0; i < lower.Length; i++)
                    targetDir8[lower[i]] = lowerDir8[i];

                foreach (var slot in AllSlots)
                {
                    var dir8 = targetDir8[slot];
                    // D4 从击退落点往正北陨石走约三分之一，落在正南时也能进入 25 米射程。
                    var point = slot == d4 ? Vector2.Lerp(_landings[slot], north, 1f / 3) : Center + PolarDir8(12, dir8);
                    Move(slot, SimPosition.Ellipse(point, 1), spawn, spawn + Lifetime(dir8));
                }
            }

            void CastLimitBreak()
            {
                var actor = Scene.Party[d4];
                if (Self != d4 && Scene.EntityManager.UsePartyLimitBreak(actor, 2, point: new Vector3(north, 0)))
                    actor.SuspendBehavior(cast + 5.1);
            }

            void OnLimitBreak(SimActor source, int level, uint actionId, IReadOnlyList<SimActor> hits)
            {
                // 释放时锁定实际命中名单，按原始目标顺序在演出命中时击破。
                var timing = GameDataService.Instance.GetActionEffectTiming(actionId);
                for (var i = 0; i < hits.Count; i++)
                {
                    var dir8 = Array.IndexOf(stars, hits[i]);
                    if (dir8 < 0)
                        continue;

                    var delay = timing?.GetDelay(i) ?? StatusDelayInfo.DefaultInitDelay;
                    Scheduler.ScheduleRelativeToNode(delay, () => BreakMeteor(dir8), "极限技命中流星圣纹");
                }
            }

            void AddMeteor(int dir8, double lifetime)
            {
                var spec = ArenaObjects.陨石圣星((byte)dir8, dir8);
                timeline.At(0, () => markers[dir8] = Scene.SpawnEObj(spec), "布置陨石圣星");
                timeline.At(34.92, () => Scene.PlayEObjAnimation(markers[dir8], 1, 2), "陨石圣星显现");
                timeline.At(spawn, Summon, "生成流星圣纹");
                timeline.At(spawn + lifetime, () => BreakMeteor(dir8), "队伍击破流星圣纹");

                void Summon()
                {
                    var start = TimelineOrigin + spawn;
                    Scene.EntityManager.SpawnNetworkBNpc(Npcs.流星圣纹.At(spec.Pos, spec.Heading), star =>
                    {
                        stars[dir8] = star;
                        // 地面极限技从仇恨表选敌，没人分到的陨石也要参与判定。
                        star.SetPartyEnmity(false, 100, 90, 30, 30, 50, 50, 50, 50);
                        foreach (var slot in AllSlots.Where(slot => targetDir8[slot] == dir8))
                            Scene.SetCombatTarget(slot, star);
                        new SimHpTrack((0, Npcs.流星圣纹.MaxHp), (lifetime, 0)).Play(star, start);
                    });
                }
            }

            void BreakMeteor(int dir8)
            {
                // 队伍输出与极限技先到者生效，对位的另一颗仍按自己的命中情况处理。
                var star = stars[dir8];
                if (star == null)
                    return;

                stars[dir8] = null;
                star.TakeDamage(star.Entity.Hp);
                star.ActorControl(ActorControlCategory.SetCharacterMode, (uint)CharacterModes.Dead);
                star.SetTargetable(false);
                markers[dir8].ActorControl(ActorControlCategory.PlayEventObjectTimeline, 3);
                Scheduler.ScheduleAfter(3.1, () => star.ActorControl(ActorControlCategory.DeadFadeOut), "流星圣纹死亡淡出");
                star.Despawn(4.8, "回收流星圣纹");
                if (stars.All(actor => actor == null))
                {
                    Scene.EntityManager.LimitBreakResolved -= OnLimitBreak;
                    Scheduler.Play(cleared);
                }
            }
        }
    }
}
