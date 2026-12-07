using Simulant.Core;
using Simulant.Game.Data;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7a.Presets
{
    internal abstract class DarklitExerciseLogic : U7aExerciseLogic
    {
        protected override bool IsP4 => true;

        protected DarklitExerciseLogic(PluginHost host, SimPresetBase preset) : base(host, preset)
        {
        }

        protected sealed class DarklitRound
        {
            internal const double End = 33;
            private const int TowerPlayers = 2;
            private static readonly ActionArea TowerArea = ActionArea.Circle(4);
            private readonly DarklitExerciseLogic _fight;
            private readonly P41光与暗的龙诗Plan _plan;
            private readonly double _offset;
            private readonly bool _fastOpening;
            private readonly int[] _towerStates = { -1, -1 };
            private int _firstHit = -1;

            internal DarklitRound(DarklitExerciseLogic fight, P41光与暗的龙诗Plan plan, double offset, bool fastOpening = false)
            {
                _fight = fight;
                _plan = plan;
                _offset = offset;
                _fastOpening = fastOpening;
            }

            internal void AddTo(SimTimeline exercise, Action prepareOpening = null)
            {
                var timeline = new SimTimeline();

                timeline.At(0, () =>
                {
                    prepareOpening?.Invoke();
                    _fight.Oracle.FaceNetwork(0);
                    _fight.Shiva.FaceNetwork((float)Math.PI);
                    _fight.Oracle.Entity.SetNetworkTarget(_fight.Oracle.Entity);
                    _fight.Shiva.Entity.SetNetworkTarget(_fight.Shiva.Entity);
                    _fight.Oracle.Cast(ActionId.光与暗的龙诗_暗, target: _fight.Oracle, omenHeading: 0, castTime: _fastOpening ? 1 : 4.7f);
                    _fight.Shiva.Cast(ActionId.光与暗的龙诗_光, target: _fight.Shiva, omenHeading: (float)Math.PI, castTime: _fastOpening ? 1 : 4.7f,
                        damageTargets: _fight.Party.Append(_fight.Crystal.Actor));
                    foreach (var slot in _plan.Waters)
                        _fight.Icon(slot, 62);
                    MoveAll(_plan.Initial, 5.4, 5.8);
                }, "光与暗的龙诗双读条");
                timeline.At(5, () =>
                {
                    foreach (var slot in _plan.Waters)
                        _fight.ApplyDelayedDarkWater(slot, 19.1f, 14.015f);
                }, "给予两组延迟水分摊");
                timeline.At(5.79, () =>
                {
                    for (var i = 0; i < 8; i++)
                        _fight.Status(i, StatusId.过量光, 600, 3);
                    Tethers(110);
                    MoveAll(_plan.TowerOrBait, 14.9, 17.15);
                }, "光之锁连线、换位与双塔");
                var replayMap = _fight.IsStage;
                timeline.At(replayMap ? 8.053 : 8.06, () =>
                {
                    _fight.Map(0x2A, 2);
                    _fight.Map(0x2B, 2);
                    _fight.Map(0x2C, 1, replayMap ? (ushort)4 : (ushort)1);
                    _fight.Map(0x2D, 1, replayMap ? (ushort)4 : (ushort)1);
                    RefreshTowerPreview();
                }, "双塔与光之波动场地预兆");
                timeline.At(TowerCloseAt, () =>
                {
                    _fight.Map(0x2A, 8);
                    _fight.Map(0x2B, 8);
                }, "双塔场地预兆结束");
                timeline.At(8.13, () => _fight.Shiva.Cast(ActionId.光之波动_双塔读条, target: _fight.Shiva, castTime: 7.7f), "光之波动读条与双塔预兆");
                timeline.At(12.76, () => Tethers(111), "转为无尽光之束缚");
                timeline.At(16.2, ResolveTowers, "南北双人塔判定");
                timeline.At(16.2, () => _fight.Oracle.Cast(ActionId.碎灵一击_读条, executeOnFinish: false), "碎灵一击读条");
                timeline.At(17.04, ResolveProteans, "四近点光之波动判定");
                timeline.At(17.15, () => MoveAll(_plan.Spread, 19.15, 20.55, true), "后退分散，避开北侧水晶");
                timeline.At(19.015, () =>
                {
                    foreach (var slot in _plan.Waters)
                        _fight.ShowDarkWaterStackMarker(slot);
                }, "黑暗狂水分摊标记");
                timeline.At(19.3, () =>
                {
                    _fight.Shiva.Cast(_plan.WingAction, omenPosition: new Vector3(_plan.WingOrigin, 0),
                        omenHeading: (float)Math.PI, castTime: 4.7f, executeOnFinish: false);
                }, "希瓦神圣之翼半场刀");
                timeline.At(19.2, () => _fight.Oracle.ExecuteActionEffect(ActionId.碎灵一击_读条, _fight.Oracle), "碎灵一击读条结束演出");
                timeline.At(19.47, () => _fight.ResolveSpiritTaker(_fight.Oracle), "碎灵一击锁定与跳跃");
                timeline.At(20.55, () =>
                {
                    var safeDistance = _fight.Crystal.HitboxRadius + GameDataService.Instance.GetSheet<Lumina.Excel.Sheets.Action>().GetRow((uint)ActionId.黑暗狂水_分摊).EffectRange;
                    MoveAll(slot => _plan.Stack(slot, _fight.Crystal.Pos, safeDistance), 23.55, 24.3, true);
                }, "穿到安全半场，南北四人分摊");
                timeline.At(22.35, () => _fight.Oracle.Cast(ActionId.真夜舞蹈_读条, castTime: 4.7f, executeOnFinish: false), "真夜舞蹈读条");
                timeline.At(24.12, () =>
                {
                    foreach (var target in _plan.Waters)
                        _fight.Run(_fight.DarkWaterStack(Roles[target] + "的黑暗狂水", target, _plan.Group(_plan.Quadrants[target])));
                }, "两组黑暗狂水判定");
                timeline.At(24.2, () =>
                {
                    var wing = _fight.Avoid("神圣之翼", _plan.WingAction, _plan.WingOrigin,
                        area: ActionArea.FromAction(_plan.WingAction), heading: (float)Math.PI);
                    wing.Visual = result => _fight.Shiva.ExecuteActionEffect(_plan.WingAction, _fight.Shiva, (float)Math.PI, result.HitActors);
                    _fight.Run(wing);
                }, "半场刀判定");
                timeline.At(24.35, () => MoveAll(_plan.FirstBait, 27.25, 27.9, true), "指定坦克引导最远死刑");
                timeline.At(26.3, () =>
                {
                    if (_plan.NeedsInvulnerability && _plan.FirstTank != _fight.Self)
                        _fight.EntityManager.UseInvulnerability(_fight.Party[_plan.FirstTank]);
                }, "假坦克开启本职业无敌");
                timeline.At(27.3, () =>
                {
                    foreach (var slot in _plan.Cycle)
                    {
                        _fight.Party[slot].CancelTether();
                        _fight.ClearStatus(slot, StatusId.光之束缚);
                    }
                    for (var slot = 0; slot < 8; slot++)
                        _fight.ClearStatus(slot, StatusId.过量光);
                }, "光之锁解除");
                timeline.At(27.27, () => _fight.Oracle.ExecuteActionEffect(ActionId.真夜舞蹈_读条, _fight.Oracle), "真夜舞蹈读条结束演出");
                timeline.At(27.78, () => ResolveDance(false), "真夜舞蹈最远死刑");
                timeline.At(31.02, () => ResolveDance(true), "真夜舞蹈最近死刑");
                exercise.At(_offset, timeline);
            }

            private double TowerCloseAt => _fight.IsStage ? 16.060 : 16.1;

            private void RefreshTowerPreview()
            {
                if (_fight.Now >= _offset + TowerCloseAt)
                    return;
                var snapshot = PartySnapshot.Capture(_fight.Party);
                for (var tower = 0; tower < 2; tower++)
                {
                    var state = snapshot.InArea(TowerArea, _plan.Tower(tower)).Count == TowerPlayers ? 0x80 : 0x20;
                    if (_towerStates[tower] != state)
                    {
                        _fight.Map((uint)(0x2A + tower), (ushort)state);
                        _towerStates[tower] = state;
                    }
                }
                _fight.Scheduler.ScheduleAfter(0.1, RefreshTowerPreview, "更新双人塔人数提示");
            }

            private void Tethers(uint id)
            {
                for (var index = 0; index < 4; index++)
                {
                    var slot = _plan.Cycle[index];
                    _fight.Party[slot].CancelTether();
                    if (id == 111)
                        _fight.ClearStatus(slot, StatusId.光之锁);
                    _fight.Status(slot, id == 110 ? StatusId.光之锁 : StatusId.光之束缚, id == 110 ? 7 : 14.6f);
                    _fight.Party[slot].TetherTo(_fight.Party[_plan.Cycle[(index + 1) % 4]], id);
                }
            }

            private void ResolveTowers()
            {
                var towers = new List<SimMechanic>();
                for (var half = 0; half < 2; half++)
                {
                    var expected = _plan.Soakers.Skip(half * TowerPlayers).Take(TowerPlayers).ToArray();
                    var point = _plan.Tower(half);
                    var helper = half;
                    towers.Add(new AreaMechanic(half == 0 ? "北侧双人塔" : "南侧双人塔", TowerArea, point)
                    {
                        RequiredPlayers = TowerPlayers,
                        Check = members => members.Any(p => !_plan.Cycle.Contains(p.Slot)) ? "无连线玩家不应踩塔。" : null,
                        Visual = result => _fight.PointEffect(helper, ActionId.侵蚀光, point, hitTargets: result.HitActors),
                        Failed = result => _fight.Report(result.DescribeFailure("双人塔", expected)
                            .WithAttribution(expected.Contains(_fight.Self) != result.Participants.Any(p => p.Slot == _fight.Self)
                                ? new[] { _fight.Self } : Array.Empty<int>()), result)
                    });
                }
                _fight.Run(towers);
            }

            private void ResolveProteans()
            {
                var snapshot = PartySnapshot.Capture(_fight.Party);
                var mechanics = new List<SimMechanic>();
                foreach (var target in snapshot.Nearest(Center, 4))
                {
                    var heading = Heading(target.Position - Center);
                    var bait = _fight.Avoid(Roles[target.Slot] + "引导的光之波动", ActionId.光之波动_引导, Center, target.Slot,
                        ActionArea.Cone(60, 60), heading);
                    bait.LockedSnapshot = snapshot;
                    bait.MaxPlayers = 1;
                    bait.Check = _ => _plan.Cycle.Contains(target.Slot) ? "连线玩家不应引导光之波动。" : null;
                    bait.Failed = result => _fight.Report(result.DescribeFailure("光之波动扇形", new[] { target.Slot }, target.Slot)
                        .WithAttribution(target.Slot == _fight.Self || result.Participants.Any(p => p.Slot == _fight.Self)
                            ? new[] { _fight.Self } : Array.Empty<int>(), "可能是自身站歪了"), result);
                    mechanics.Add(bait);
                }
                _fight.Run(mechanics);
            }

            private void ResolveDance(bool second)
            {
                var snapshot = PartySnapshot.Capture(_fight.Party);
                var target = second ? snapshot.Nearest(_fight.Oracle.Pos).Value.Slot :
                    snapshot.Members.OrderByDescending(p => Vector2.DistanceSquared(p.Position, _fight.Oracle.Pos)).First().Slot;
                var expected = second ? _plan.SecondTank : _plan.FirstTank;
                var targetPosition = snapshot.Get(target).Position;
                var landing = JumpLanding(_fight.Oracle, targetPosition);
                var heading = Heading(targetPosition - _fight.Oracle.Pos);
                var invulnerable = _fight.Party[target].JudgementInvulnerable;
                var mechanic = _fight.Spread(second ? "真夜舞蹈最近死刑" : "真夜舞蹈最远死刑", target,
                    second ? ActionId.真夜舞蹈_最近 : ActionId.真夜舞蹈_最远, false);
                mechanic.LockedSnapshot = snapshot;
                mechanic.Check = _ => target != expected ? "未由约定坦克引导跳跃。" :
                    second && target == _firstHit && !invulnerable ? "连续承受两次死刑，需要本职业无敌。" : null;
                mechanic.Visual = result =>
                {
                    _fight.Oracle.ActorMove(_fight.Oracle.Entity.Pos3D, heading, 0);
                    _fight.Oracle.ExecuteActionEffect(second ? ActionId.真夜舞蹈_最近 : ActionId.真夜舞蹈_最远, _fight.Party[target], heading, result.HitActors);
                    // 尚无真夜舞蹈波及队员的样本，模拟借用同阶段碎灵一击（40289）的击退距离和速度。
                    SimKnockback.Resolve(_fight.Scheduler, result.HitActors, KnockbackEffect.RadialFromRow(targetPosition, SpiritTakerKnockbackRow),
                        movementAt: _fight.Scheduler.ElapsedSeconds + 1.05, exclude: _fight.Party[target],
                        beforeMovement: () => _fight.Oracle.ActorMove(new Vector3(landing, 0), heading, 0), name: "真夜舞蹈落点与击退");
                    _fight.Status(target, StatusId.暗属性耐性大幅降低, 10);
                    if (!second)
                        _firstHit = target;
                };
                mechanic.Failed = result => _fight.Report(result.DescribeFailure(mechanic.Name, new[] { expected }, target)
                    .WithAttribution(target == _fight.Self || expected == _fight.Self || result.Participants.Any(p => p.Slot == _fight.Self)
                        ? new[] { _fight.Self } : Array.Empty<int>(), "自身引导位置或无敌时机不正确"), result);
                _fight.Run(_fight.ProtectCrystal(mechanic, target));
                if (!second)
                    MoveAll(slot => _plan.SecondBait(slot, landing), 30.3, 31.2, true);
            }

            private void MoveAll(Func<int, SimPosition> destination, double arrive, double hold, bool urgent = false)
                => _fight.MoveAll(destination, _offset + arrive, _offset + hold, urgent);
        }
    }
}
