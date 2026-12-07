using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths.Angles;

namespace Simulant.Content.U7a.Presets
{
    internal abstract partial class U7aP3ExerciseLogic
    {
        protected sealed class ApocalypseRound
        {
            private readonly U7aP3ExerciseLogic _fight;
            private readonly P32启示Plan _plan;
            private readonly double _offset;
            private readonly List<EventObject> _lights = new List<EventObject>();
            private Vector2 _dance;
            private float _danceHeading;

            internal ApocalypseRound(U7aP3ExerciseLogic fight, P32启示Plan plan, double offset)
            {
                _fight = fight;
                _plan = plan;
                _offset = offset;
            }

            internal bool IsSingleGroup => _plan.IsSingleGroup;
            internal SimPosition Preposition(int slot) => _plan.Preposition(slot);

            internal void AddTo(SimTimeline exercise, Action complete = null)
            {
                var timeline = new SimTimeline();
                timeline.At(0, () =>
                {
                    for (var i = 0; i < 8; i++)
                        if (_plan.Orders[i] != 0)
                            _fight.Icon(i, 62);
                    _fight.Oracle.Cast(ActionId.黑暗狂水_读条, executeOnFinish: false);
                    if (_plan.IsSingleGroup)
                        MoveAll(slot => _fight.Party[slot].Pos, 13.9, 15.65);
                    else
                        MoveAll(_plan.InitialStack, 13.9, 15.65);
                }, "黑暗狂水读条并显示分摊标记");
                timeline.At(4.88, () => _fight.Oracle.ExecuteActionEffect(ActionId.黑暗狂水_读条, _fight.Oracle), "黑暗狂水读条结束演出");
                timeline.At(4.98, () =>
                {
                    for (var slot = 0; slot < 8; slot++)
                        if (_plan.Orders[slot] != 0)
                            _fight.TargetEffect(slot, ActionId.黑暗狂水_点名, slot);
                }, "延迟水点名演出");
                timeline.At(5.54, () =>
                {
                    for (var slot = 0; slot < 8; slot++)
                        if (_plan.GroupMarkers[slot] is MarkerType marker)
                            _fight.MarkPartyMember(slot, marker);

                    for (var i = 0; i < 8; i++)
                        if (_plan.Orders[i] != 0)
                        {
                            var round = _plan.Orders[i];
                            var (waterSeconds, markerSeconds) = round == 1 ? (10, 5) : round == 2 ? (29, 23) : (38, 33);
                            _fight.ApplyDelayedDarkWater(i, waterSeconds, markerSeconds);
                        }
                    if (_plan.IsSingleGroup)
                        for (var slot = 0; slot < 8; slot++)
                            if (_plan.PositionOwners[slot] != slot)
                                Move(slot, _plan.InitialStack(slot), 13.9, 15.65);
                }, "赋予三组延迟水分摊");
                var waterMarks = new[] { 10.52, 28.52, 38.55 };
                timeline.AtEach(Enumerable.Range(0, waterMarks.Length), round => waterMarks[round], round =>
                {
                    for (var group = 0; group < 2; group++)
                        _fight.ShowDarkWaterStackMarker(_plan.Target(round, group));
                }, _ => "延迟水分摊标记");
                timeline.At(8.05, () => _fight.Oracle.Cast(ActionId.启示_读条, target: _fight.Oracle), "启示读条");
                timeline.At(8.42, SpawnLights, "生成启示地火光点");
                var replayFloor = _fight is P3Logic;
                timeline.At(replayFloor ? 12.787 : 12.77, () => _fight.Map(0x29, 0x20), "启示场地魔法阵");
                timeline.At(replayFloor ? 37.961 : 37.96, () => _fight.Map(0x29, 8, replayFloor ? (ushort?)1 : null),
                    "启示地火场地效果结束");
                timeline.At(14.17, () => _fight.Oracle.Cast(ActionId.碎灵一击_读条, executeOnFinish: false), "碎灵一击读条");
                timeline.At(15.56, () => ResolveWater(0), "第一轮四人水分摊");
                timeline.At(15.61, () =>
                {
                    var positions = _plan.SampleFirstJump(_fight.Random);
                    MoveAll(slot => positions[slot], 17.32, 18.7, true);
                }, "水分摊后散开躲碎灵一击");
                timeline.At(17.24, () => _fight.Oracle.ExecuteActionEffect(ActionId.碎灵一击_读条, _fight.Oracle), "碎灵一击读条结束演出");
                timeline.At(17.52, () => _fight.ResolveSpiritTaker(_fight.Oracle), "碎灵一击锁定与跳跃");
                timeline.At(20.34, () =>
                {
                    _fight.Oracle.ExecuteActionEffectAt(ActionId.跳跃_暗, new Vector3(Center, 0), (float)Math.PI);
                    _fight.Oracle.ActorMove(new Vector3(Center, 0), (float)Math.PI, 0);
                    MoveAll(_plan.Spread, 25.1, 28.95, true);
                }, "回场并进入启示分散安全区");
                timeline.At(23.7, () =>
                {
                    _fight.Oracle.Cast(ActionId.暗炎喷发_读条, executeOnFinish: false);
                    for (var i = 0; i < 8; i++)
                        _fight.Icon(i, 139);
                }, "暗炎喷发八人分散读条");
                timeline.AtEach(Enumerable.Range(0, P32启示Plan.ExplosionCount), P32启示Plan.ExplosionAt,
                    wave => _fight.Run(_plan.Explosions(wave).Select(point => _fight.Avoid("启示地火", ActionId.启示_地火, point,
                        severity: MechanicFailureSeverity.Warning))), wave => $"第 {wave + 1} 轮启示地火");
                timeline.At(27.64, () => _fight.Oracle.ExecuteActionEffect(ActionId.暗炎喷发_读条, _fight.Oracle), "暗炎喷发读条结束演出");
                timeline.At(28.69, () => _fight.Run(Enumerable.Range(0, 8).Select(i => _fight.Spread(Roles[i] + "的暗炎喷发", i))), "八人暗炎喷发判定");
                // 外侧两人先经过前方近战的分散点，再回分摊组，不能斜穿相邻地火的圆边。
                timeline.At(28.74, () =>
                {
                    for (var slot = 0; slot < 8; slot++)
                        Move(slot, _plan.ReturnGate(slot), _plan.SpreadIndices[slot] >= 2 ? 30.2 : 29.65, 30.45, true);
                }, "分散后离开地火夹角");
                timeline.At(30.45, () =>
                {
                    for (var slot = 0; slot < 8; slot++)
                        Move(slot, _plan.SecondStack(slot), 33.4, 34.65, true);
                }, "沿安全方向按分摊组回中");
                timeline.At(31.41, () => _fight.Oracle.Cast(ActionId.暗夜舞蹈_读条, executeOnFinish: false), "至黑之舞读条");
                timeline.At(34.53, () => ResolveWater(1), "第二轮四人水分摊");
                timeline.At(34.55, () => Move(_plan.TankSlot, _plan.TankPosition, 36.35, 37.84, true), "分摊后坦克边出人群边转至 45° 贴边引导");
                timeline.At(36.35, () => _fight.Oracle.ExecuteActionEffect(ActionId.暗夜舞蹈_读条, _fight.Oracle), "至黑之舞读条结束演出");
                timeline.At(36.81, BeginDance, "至黑之舞远点跳跃");
                timeline.At(39.599, Knockback, "至黑之舞击退演出与锁定");
                timeline.At(40.5, () => MoveAll(i => _plan.FinalStack(i, _dance), 42.6, 44.2, true, gapClose: true), "击退后近战突进并准备第三轮分摊");
                timeline.At(43.56, () => ResolveWater(2), "第三轮四人水分摊");
                timeline.At(43.65, () => MoveAll(_ => _plan.AfterFinalStack(_dance), 45.2, 49.1), "分摊结束后回到 Boss 身后集合");
                timeline.At(43.96, () => _fight.Oracle.Cast(ActionId.脉冲星震波, target: _fight.Oracle, damageTargets: _fight.Party), "脉冲星震波读条");
                if (complete != null)
                    timeline.At(49.1, complete, "完成启示练习");
                exercise.At(_offset, timeline);
            }

            private void ResolveWater(int round)
            {
                var mechanics = new List<SimMechanic>();
                for (var group = 0; group < 2; group++)
                {
                    var target = _plan.Target(round, group);
                    mechanics.Add(_fight.DarkWaterStack($"第{round + 1}轮{Roles[target]}的黑暗狂水", target, _plan.Group(group)));
                }
                var water = new MechanicGroup(mechanics);
                if (round == 2)
                    water.Resolved = _ => _fight.ClearPartyMarks();
                _fight.Run(water);
            }

            private void BeginDance()
            {
                var snapshot = PartySnapshot.Capture(_fight.Party);
                var target = snapshot.Members.OrderByDescending(p => Vector2.DistanceSquared(p.Position, _fight.Oracle.Pos)).First().Slot;
                var targetPosition = snapshot.Get(target).Position;
                _dance = JumpLanding(_fight.Oracle, targetPosition);
                _danceHeading = Heading(targetPosition - _fight.Oracle.Pos);
                var buster = _fight.Spread("至黑之舞死刑", target, ActionId.暗夜舞蹈_死刑, false);
                buster.LockedSnapshot = snapshot;
                buster.Check = _ => target != _plan.TankSlot ? $"应由 {Roles[_plan.TankSlot]} 引导，实际为 {Roles[target]}。" : null;
                buster.Failed = result => _fight.Report(result.DescribeBaitFailure("至黑之舞死刑", new[] { _plan.TankSlot }, _plan.TankSlot, target)
                    .WithAttribution(target == _fight.Self || _plan.TankSlot == _fight.Self || result.Participants.Any(p => p.Slot == _fight.Self)
                        ? new[] { _fight.Self } : Array.Empty<int>()), result);
                buster.Visual = result =>
                {
                    _fight.Oracle.ActorMove(_fight.Oracle.Entity.Pos3D, _danceHeading, 0);
                    _fight.Oracle.ExecuteActionEffect(ActionId.暗夜舞蹈_死刑, _fight.Party[target], _danceHeading, result.HitActors);
                    SimKnockback.Resolve(_fight.Scheduler, result.HitActors, KnockbackEffect.RadialFromRow(targetPosition, SpiritTakerKnockbackRow),
                        movementAt: _fight.Scheduler.ElapsedSeconds + 1.02, exclude: _fight.Party[target],
                        beforeMovement: () => _fight.Oracle.ActorMove(new Vector3(_dance, 0), _danceHeading, 0),
                        afterMovement: () => ReturnForKnockback(target), name: "至黑之舞落点与死刑击退");
                };
                _fight.Run(buster);
                for (var i = 0; i < 8; i++)
                    if (i != target)
                        ReturnForKnockback(i);
            }

            private void ReturnForKnockback(int slot)
            {
                var angle = Heading(Center - _dance) + Deg(_plan.StackGroups[slot] == 0 ? -15 : 15);
                // 此公式大致可以使 30 度击退时，位于 r_max 的玩家被击退到贴场边。
                var maxRadius = 0.8f * (Vector2.Distance(_dance, Center) - 2);
                Move(slot, SimPosition.AnnularSector(_dance, maxRadius * 0.75f, angle, maxRadius * 0.25f, Deg(5)), 39.15, 40.4, true);
            }

            private void Knockback()
            {
                // 回放：技能包 39.599 秒；录制者 40.350～40.870 秒击退，40.953 秒恢复普通移动。
                SimKnockback.Resolve(_fight.Scheduler, _fight.Party, KnockbackEffect.RadialFromRow(_dance, 201),
                    movementAt: _fight.Origin + _offset + 40.35, name: "至黑之舞击退位移开始");
                _fight.Oracle.ActorMove(new Vector3(_dance, 0), _danceHeading, 0);
                _fight.Oracle.ExecuteActionEffectAt(ActionId.暗夜舞蹈_跳跃, new Vector3(_dance, 0), _danceHeading);
            }

            private void SpawnLights()
            {
                for (var i = 0; i < 10; i++)
                {
                    var direction = i < 8 ? i : _plan.StartDirection + (i == 8 ? 0 : 4);
                    var point = i < 8 ? Center + 14 * Direction(P32启示Plan.Angle(direction)) : Center;
                    _lights.Add(_fight.EntityManager.SpawnEObj(new EventObjectSpawnSpec
                    {
                        Index = (byte)(20 + i),
                        BaseId = 0x1EB0FF,
                        EventId = 0x800375BF,
                        Pos = new Vector3(point, 0),
                        // 场中光点直接朝起始方向；外围 EObj 按切线朝向播放圆弧动画。
                        Heading = (float)(P32启示Plan.Angle(direction) - (i < 8 ? Deg(_plan.Turn * 90) : 0)),
                        SharedTimelineState = 4,
                        SharedGroupState = (uint)((i < 8 ? 0x42 + P32启示Plan.Mod(-i, 8) : i == 8 ? 0x40 : 0x41) << 16) | 3,
                        TargetableFlags = 5
                    }));
                }
                for (var step = 0; step < P32启示Plan.LightAnimationCount; step++)
                {
                    var beat = step;
                    _fight.Scheduler.Schedule(_fight.Origin + _offset + P32启示Plan.LightAnimationAt(step), () =>
                    {
                        if (beat <= 1)
                        {
                            _fight.EntityManager.PlayEObjAnimation(_lights[8], 4, 1);
                            _fight.EntityManager.PlayEObjAnimation(_lights[9], 4, 1);
                        }
                        // 顺逆时针分别使用 0x10/0x20、0x40/0x80 播放及收尾；每拍最多续播三组圆弧。
                        var animation = (ushort)(_plan.Turn > 0 ? beat == 4 ? 0x20 : 0x10 : beat == 4 ? 0x80 : 0x40);
                        for (var trail = Math.Max(0, beat - 2); trail <= beat; trail++)
                        {
                            var direction = P32启示Plan.Mod(_plan.StartDirection - _plan.Turn * trail, 8);
                            _fight.EntityManager.PlayEObjAnimation(_lights[direction], 4, animation);
                            _fight.EntityManager.PlayEObjAnimation(_lights[(direction + 4) % 8], 4, animation);
                        }
                    }, "启示光点步进演出");
                }
            }

            private void Move(int slot, SimPosition position, double arrive, double hold, bool urgent = false)
                => _fight.Move(slot, position, _offset + arrive, _offset + hold, urgent);

            private void MoveAll(Func<int, SimPosition> destination, double arrive, double hold, bool urgent = false, bool gapClose = false)
                => _fight.MoveAll(destination, _offset + arrive, _offset + hold, urgent, gapClose);
        }
    }
}
