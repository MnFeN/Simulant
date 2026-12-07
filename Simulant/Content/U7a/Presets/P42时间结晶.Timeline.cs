using Simulant.Content.U7a.Abilities;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Runtime;
using Simulant.Simulation;
using Simulant.Simulation.Timeline;
using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7a.Presets
{
    internal sealed partial class CrystallizeTimeLogic
    {
        private const double ReplayAdvanceAt = 80.254;

        private SimTimeline BuildMechanicTimeline()
        {
            var timeline = new SimTimeline();

            timeline.At(0, () =>
            {
                if (!IsStage)
                    Map(0x28, 0x20);
                float? castTime = FastOpening ? 1f : (float?)null;
                _gaia.Cast(ActionId.时间结晶_暗, omenHeading: (float)Math.PI, castTime: castTime,
                    damageTargets: Party.Append(_crystal.Actor));
                _shiva.Cast(ActionId.时间结晶_光, omenHeading: 0, castTime: castTime);
            }, "暗之巫女与希瓦的时间结晶双读条");
            if (IsStage)
                timeline.At(4.929, () => ShowGaiaDialogue(15), "时间结晶中的巫女台词"); // R2 #114945

            timeline.At(10.8, Assign, "施加随机点名与蓝色头标");

            timeline.At(IsStage ? 10.867 : 11, () =>
            {
                if (!IsStage)
                    foreach (var actor in _sand)
                    {
                        actor.EnableDraw();
                        EntityManager.SetEnemyListVisibility(actor, true);
                    }

                for (uint i = 0x22; i <= 0x27; i++)
                    Map(i, 2);

                if (!IsStage)
                    _crystal.Actor.Cast(ActionId.忘却的此岸, damageTargets: Party);
            }, IsStage ? "沙漏地板显现" : "沙漏与北侧水晶");
            if (IsStage)
            {
                timeline.At(10.948, SpawnReplayHourglasses, "时间结晶沙漏生成");
                timeline.At(11.046, () => _crystal.Actor.Cast(ActionId.忘却的此岸, damageTargets: Party), "北侧水晶读条");
            }

            timeline.At(IsStage ? 13.063 : 13.1, () =>
            {
                _shiva.SetTargetable(false);
                if (!IsStage)
                    _shiva.ActorControl(ActorControlCategory.PlayActionTimeline, 0x11E5);
            }, IsStage ? "希瓦禁选" : "希瓦离场");
            if (IsStage)
                timeline.At(13.149, () => _shiva.ActorControl(ActorControlCategory.PlayActionTimeline, 0x11E5), "希瓦离场");

            timeline.At(IsStage ? 14.141 : 14.169, () =>
            {
                _gaia.SetTargetable(false);

                for (var i = 0; i < 6; i++)
                {
                    var wave = _plan.HourglassWave(i);

                    if (wave != 1)
                        _sand[i].TetherTo(_gaia, wave == 0 ? 134u : 133u);
                }
            }, "沙漏加减速连线");

            if (IsStage)
            {
                timeline.At(14.187, SpawnHeads, "龙头生成");
                timeline.At(14.252, () => _gaia.Cast(ActionId.限速), "时间加减速");
            }
            else
                timeline.At(14.252, () =>
                {
                    SpawnHeads();
                    _gaia.Cast(ActionId.限速);
                }, "龙头生成与时间加减速");

            timeline.At(IsStage ? 15.842 : 15.903, () =>
            {
                for (uint i = 0x22; i <= 0x27; i++)
                    Map(i, 0x20);
            }, "时间结晶地板连线");

            timeline.At(18.9, WatchHeads, "检查龙头与白圈接触");

            timeline.At(19.739, () =>
            {
                for (var i = 0; i < 6; i++)
                {
                    var wave = _plan.HourglassWave(i);

                    if (wave == 1)
                        continue;

                    _sand[i].CancelTether();
                    _helpers[i].ExecuteActionEffect(wave == 0 ? ActionId.神速 : ActionId.减速, _sand[i]);
                }
            }, "沙漏速度变化");

            for (var i = 0; i < 6; i++)
            {
                var index = i;
                var wave = _plan.HourglassWave(i);
                var start = P42时间结晶Plan.SandCasts[wave];
                var delay = (float)(P42时间结晶Plan.SandHits[wave] - start - 1.2);
                timeline.At(start, () => _sand[index].Cast(ActionId.巨漩涡, castTime: 1.2f, effectDelay: delay), "沙漏预兆");
            }

            var replayPreviews = new[] { 18.884, 20.854, 22.863 };
            var mapFades = IsStage ? new[] { 20.413, 25.859, 30.869 } : new[] { 20.372, 25.904, 31.076 };
            for (var wave = 0; wave < 3; wave++)
            {
                var index = wave;
                timeline.At(P42时间结晶Plan.SandHits[wave], () => ResolveSand(index), $"第 {wave + 1} 组沙漏判定");
                var slots = wave == 0 ? new uint[]
                {
                    0x22,
                    0x25
                }

                : (wave == 2) == (Purple == CrystalPurple.MainDiagonal) ? new uint[]
                {
                    0x24,
                    0x27
                }

                : new uint[]
                {
                    0x23,
                    0x26
                };

                timeline.At(IsStage ? replayPreviews[wave] : 22.888 - (2 - wave) * 2.023, () =>
                {
                    foreach (var slot in slots)
                        Map(slot, 0x80);
                }, "地板时间线预告");

                timeline.At(mapFades[wave], () =>
                {
                    foreach (var slot in slots)
                        Map(slot, 0x200);
                }, "地板时间线消退");
            }

            foreach (var side in new[]
            {
                -1,
                1
            })
            {
                var groupSide = side;
                var enter = P42时间结晶Plan.SandHits[0] + Random.NextDouble();
                timeline.At(enter, () =>
                {
                    Move(_plan.Red(CrystalDebuff.RedWind, groupSide), _plan.Wind(groupSide), enter + 1, urgent: true);

                    if (groupSide == -_plan.NorthSlowSide)
                        foreach (var slot in _plan.WaterGroup.Where(i => !_plan.IsRed(i)))
                            Move(slot, _plan.WindApproach, enter + 1, urgent: true);
                }, "沙漏爆炸后红风与同组蓝色队员穿入");

                if (groupSide == -_plan.NorthSlowSide)
                    timeline.At(enter + 1, () =>
                    {
                        var wind = Party[_plan.Red(CrystalDebuff.RedWind, groupSide)];
                        foreach (var slot in _plan.WaterGroup.Where(i => !_plan.IsRed(i) && i != Self))
                            Party[slot].FollowForMechanic(() => _plan.WindRider(wind.Pos), _origin + 24.837);
                    }, "穿入一秒后蓝组持续对准红风");
            }

            timeline.At(22.888, ResolveWater, "黑暗狂水四人分摊");
            timeline.At(IsStage ? 22.863 : 22.888, () => _gaia.ActorControl(ActorControlCategory.PlayActionTimeline, 4576), "暗之巫女隐藏");
            timeline.At(IsStage ? 42.058 : 42.026, () => _gaia.ActorControl(ActorControlCategory.PlayActionTimeline, 4564), "暗之巫女显现");

            AddJump(timeline, _shiva, ActionId.跳跃_光, 26.986, 27.702, _plan.WaveStart(0), 27.985);
            AddJump(timeline, _shiva, ActionId.跳跃_光, 33.456, 34.173, _plan.WaveStart(1), 34.423);
            AddJump(timeline, _shiva, ActionId.跳跃_光, 45.309, 45.942, Center, 46.226);

            timeline.At(IsStage ? 24.871 : 24.837, () =>
            {
                // 回放先将希瓦放回场中，再播放 warp/warp_end，随后才到场边释放光波。
                _shiva.ActorSetPos(new Vector3(Center, 0), 0);
                _shiva.ActorControl(ActorControlCategory.PlayActionTimeline, 0x1E43);
                ResolveIceWindDark();
            }, "希瓦显现与冰、风、暗同时结算");

            timeline.At(24.94, () =>
            {
                // 在击退期间提交目标，实体从完整落点规划，结束后自行开始跑步。
                foreach (var slot in _plan.BlueOrder)
                    Move(slot, _plan.StackFor(slot), 27.6, urgent: true);
            }, "击退后五人分摊");

            timeline.At(25.8, () =>
            {
                foreach (var side in new[]
                {
                    -1,
                    1
                }

                )
                    Move(_plan.Red(CrystalDebuff.RedWind, side), side == _plan.NorthSlowSide ? _plan.WindWait : _plan.RedHead(side), 27.2, urgent: true);
            }, "红风等候撞头");

            timeline.At(27.5, () => Move(_plan.Red(CrystalDebuff.RedWind, _plan.NorthSlowSide), _plan.RedHead(_plan.NorthSlowSide), 29.5, urgent: true), "第二轮沙漏后红风撞头");
            timeline.At(27.7, () => CheckCleansed(Enumerable.Range(0, 8).Where(i => _plan.Debuffs[i] == CrystalDebuff.RedIce), "红冰龙头"), "红冰清除检查");
            timeline.At(27.885, ResolveEarth, "黑暗神圣五人分摊");

            timeline.At(27.98, () =>
            {
                foreach (var slot in _plan.BlueOrder)
                    Move(slot, _plan.NorthRest, 32.1, urgent: true);
            }, "躲避最后一组沙漏与龙头爆炸");

            AddWaveTimeline(timeline);
            AddPuddleRoutes(timeline);

            timeline.At(41.875, () =>
            {
                for (var i = 0; i < 8; i++)
                    ClearStatus(i, StatusId.延迟咏唱寂灭);

                Helper(18, Center).Execute(ActionId.寂灭, hitTargets: Party);
            }, "寂灭");

            timeline.At(P42时间结晶Plan.RewindTime, SaveRewind, "记录回返位置");

            timeline.At(44.16, () =>
            {
                _gaia.ActorMove(new Vector3(Center + new Vector2(0, 5), 0), 0, 0);
                _gaia.Cast(ActionId.碎灵一击_读条, castTime: 2.7f, effectDelay: 0.282f);
            }, "碎灵一击读条");

            timeline.At(P42时间结晶Plan.RewindTime, () => MoveAll(_plan.Spread, P42时间结晶Plan.SpreadArrival, urgent: true), "回返记录后分散");

            timeline.At(46.609, () =>
            {
                _shiva.FaceNetwork(Heading(_plan.WaveStart(0) - Center));
                _shiva.Cast(ActionId.神圣之翼_首段, castTime: 4.4f, effectDelay: 0.283f);
            }, "第一次圣翼读条");

            timeline.At(47.375, ResolveSpiritTaker, "碎灵一击选人与跳跃判定");
            timeline.At(47.776, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    ClearStatus(slot, StatusId.延迟咏唱_计时);
            }, "移除回返头顶计时图标");
            if (_plan.IsY)
            {
                for (var slot = 0; slot < 8; slot++)
                {
                    if (slot == Self)
                        continue;

                    var member = slot;
                    timeline.At(P42时间结晶Plan.ReturnDebuffEnd - 1 - Random.NextDouble() * 2,
                        () => EntityManager.UseKnockbackImmunity(Party[member]), "假队员使用防击退");
                }
            }

            timeline.At(P42时间结晶Plan.ReturnDebuffEnd, PrepareReturn, "回返结束与眩晕");
            timeline.At(51.774, Return, "回返传送动画");
            timeline.At(52.758, () => WingCast(0), "第一次圣翼击退预备");
            timeline.At(53.241, () => BeginWing(0), "第一次圣翼演出与判定锁定");
            timeline.At(55.343, () => _shiva.Cast(ActionId.神圣之翼_后续, castTime: 0.2f, effectDelay: 0.25f), "第二次圣翼读条");
            timeline.At(57.264, () => WingCast(1), "第二次圣翼击退预备");
            timeline.At(57.697, () => BeginWing(1), "第二次圣翼演出与判定锁定");

            timeline.At(60.2, () =>
            {
                for (var i = 0; i < 8; i++)
                    ClearStatus(i, StatusId.眩晕);

                MoveAll(P42时间结晶Plan.AkhMorn, 66.9, 71.5);
            }, "击退落地后左右分组");

            timeline.At(IsStage ? 61.344 : 61.55, () =>
            {
                for (uint i = 0x22; i <= 0x27; i++)
                    Map(i, 8);

                foreach (var actor in _sand)
                    EntityManager.SetEnemyListVisibility(actor, false);

                if (IsStage)
                {
                    PlayMapEffect(0x28, 0x40, 1);
                    SetPhaseWeather(105, 0);
                }
                else
                    Map(0x28, 0x40);
            }, "回场前场地效果");
            if (IsStage)
                timeline.At(61.653, () =>
                {
                    foreach (var actor in _sand)
                        EntityManager.Delete(actor);
                }, "回收时间结晶沙漏");

            AddJump(timeline, _shiva, ActionId.跳跃_光, 61.715, 62.483, Center + new Vector2(-3.54f, 0), 62.701);
            AddJump(timeline, _gaia, ActionId.跳跃_暗, 61.715, 62.299, Center + new Vector2(3.54f, 0));

            timeline.At(IsStage ? 62.785 : 63.018, () =>
            {
                _shiva.SetTargetable(true);
                _gaia.SetTargetable(true);
            }, "双 Boss 可选中");

            timeline.At(IsStage ? 62.865 : 63.118, () =>
            {
                _shiva.Cast(ActionId.死亡轮回_光读条, target: MT);
                _gaia.Cast(ActionId.死亡轮回_暗读条, target: ST);
                _shiva.ActorControl(ActorControlCategory.PlayVoiceLine, 0x7D34D9); // R2 #120609
            }, "死亡轮回双读条");

            // 死亡轮回分别点 MT、ST，无尽顿悟固定点 MT。
            var akhMornHits = IsStage ? new[] { 67.735, 68.799, 69.883, 70.953 } : new[] { 68.018, 69.118, 70.218, 71.318 };
            for (var hit = 0; hit < akhMornHits.Length; hit++)
                timeline.At(akhMornHits[hit], () =>
                {
                    var snapshot = PartySnapshot.Capture(Party);
                    PlayStackHit(ActionId.死亡轮回_光结算, 0, snapshot);
                    PlayStackHit(ActionId.死亡轮回_暗结算, 1, snapshot);
                }, $"死亡轮回第 {hit + 1} 次演出");

            if (IsStage)
                timeline.At(69.883, () => _crystal.Actor.Cast(ActionId.忘却的此岸, target: _crystal.Actor, castTime: 4.7f, effectDelay: 0.256f,
                    damageTargets: Party),
                    "尾段忘却的此岸读条");

            timeline.At(IsStage ? 71.042 : 71.418, () =>
            {
                _shiva.Cast(ActionId.无尽顿悟_光读条, target: MT);
                _gaia.Cast(ActionId.无尽顿悟_暗读条, target: MT);
                MoveAll(_ => P42时间结晶Plan.MornAfah, 75.8, 79);
            }, "无尽顿悟双读条与八人集合");

            timeline.At(IsStage ? 77.926 : 78.318, () => PlayStackHit(ActionId.无尽顿悟_光结算, 0, PartySnapshot.Capture(Party)), "无尽顿悟演出");

            if (IsStage)
                timeline.At(ReplayAdvanceAt - 0.089, () => _gaia.SetTargetable(false), "转场前巫女禁选");

            timeline.At(IsStage ? ReplayAdvanceAt : 81, () =>
            {
                if (IsStage)
                {
                    Signal(SimStageSignal.CombatEnded);
                    return;
                }

                foreach (var actor in Party)
                    actor.SuspendBehavior(3600);

                _host.LogSim($"[时间结晶] 流程结束，记录 {_mistakes} 项失误。点击停止可回收实体、头标和场地标点。");
            }, "时间结晶流程结束");

            return timeline;
        }

        private void AddJump(SimTimeline timeline, SimActor actor, ActionId action, double start, double landing,
            Vector2 destination, double? wyrmLanding = null)
        {
            var heading = 0f;
            timeline.At(start, () =>
            {
                heading = Heading(destination - actor.Pos);
                actor.StopCasting();
                actor.ExecuteActionEffectAt(action, new Vector3(destination, 0), heading, 1.1f);
            }, "Boss 跳跃技能演出");
            timeline.At(landing, () => actor.ActorMove(new Vector3(destination, 0), heading, 90), "Boss 跳跃落点");
            if (wyrmLanding.HasValue)
                timeline.At(wyrmLanding.Value, () => _wyrm.ActorMove(new Vector3(destination, 0), heading, 60), "圣龙跟随落点");
        }

        private void AddWaveTimeline(SimTimeline timeline)
        {
            for (var wave = 0; wave < 2; wave++)
                for (var step = 0; step < 4; step++)
                {
                    var w = wave;
                    var s = step;
                    var hit = P42时间结晶Plan.WaveHits[w][s];

                    var start = P42时间结晶Plan.WaveCasts[w][s];
                    var duration = step == 0 ? 2.7f : 1.7f;
                    var delay = (float)(hit - start - duration);
                    timeline.At(start, () =>
                    {
                        var pos = _plan.WavePosition(w, s);
                        var heading = Heading(_plan.WaveDirection(w));

                        if (s == 0)
                        {
                            _shiva.FaceNetwork(heading);
                            _shiva.Cast(ActionId.光之巨浪_读条, omenPosition: new Vector3(pos, 0), omenHeading: heading,
                                castTime: duration, effectDelay: delay);
                            Party[Self].Entity.PlayPositionVfx(2269, new Vector3(pos, 0));
                        }

                        Helper(8 + w * 4 + s, pos, heading).Cast(s == 0 ? ActionId.光之巨浪_首段 : ActionId.光之巨浪_后续,
                            omenPosition: new Vector3(pos, 0), omenHeading: heading, castTime: duration, effectDelay: delay);
                    }, "光波预兆与读条");

                    timeline.At(hit, () => ResolveWave(w, s), $"第 {w + 1} 组光波第 {s + 1} 次");
                }
        }

        private void AddPuddleRoutes(SimTimeline timeline)
        {
            timeline.At(32.46, () =>
            {
                var puddles = Enumerable.Range(0, 4).Select(i => _puddles[i] == null ? _plan.PuddleDefault(i + 1) : _puddlePositions[i]).ToArray();

                for (var slot = 0; slot < 8; slot++)
                {
                    var member = slot;

                    foreach (var move in _plan.RewindRoute(slot, Party[slot].Pos, puddles))
                        Scheduler.Schedule(_origin + move.Start, () => Move(member, move.Area, move.Arrival, urgent: true), "光波、白圈与回返走位");
                }
            }, "按白圈实际位置安排光波走位");
        }

        private void WingCast(int wave)
        {
            _shiva.ActorMove(new Vector3(_plan.WaveStart(wave), 0), Heading(_plan.WaveDirection(wave)), 0);
            _shiva.Cast(ActionId.神圣之翼_击退);
        }

        private void SaveRewind()
        {
            CheckCleansed(Enumerable.Range(0, 8), "红蓝龙咒解除");

            for (var slot = 0; slot < 8; slot++)
            {
                _returnPoints[slot] = new ReturnPoint(Party[slot]);
                _returnPoints[slot].ShowTo(Party[Self]);
                ClearStatus(slot, StatusId.延迟咏唱回返_时间结晶);
                Status(slot, StatusId.回返, 7);
            }
        }

        private void PrepareReturn()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                var actor = Party[slot];
                actor.SuspendBehavior(9.3);
                ClearStatus(slot, StatusId.回返);
                Status(slot, StatusId.眩晕, 9);
            }

            for (var number = 1; number <= 4; number++)
                Mark(number, 0xE0000000);
            _markersOwned = false;
        }

        private void Return()
        {
            // 回放在眩晕后 1.015 秒传送。
            for (var slot = 0; slot < 8; slot++)
                _returnPoints[slot].Return(Party[slot]);
        }
    }
}
