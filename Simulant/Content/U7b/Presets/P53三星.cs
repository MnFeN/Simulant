using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Simulation.Geometry;
using Simulant.Simulation;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(5.3)]
    internal sealed class P53三星 : P5Preset
    {
        public override string Name => "P5-3 三星（三色塔）";
        public override Type SimLogicType => typeof(三星Logic);
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            PlayerOption(),
            TowerOrderOption(),
            IdleClockwiseOption()
        };

        internal static ComboBoxOption<TowerRotation> TowerOrderOption()
            => new ComboBoxOption<TowerRotation>(nameof(三星Logic.TowerOrder), "火易伤组首轮找塔方式",
                TowerRotation.Clockwise, new Map<TowerRotation>
                {
                    [TowerRotation.Clockwise] = "去火塔顺时针方向",
                    [TowerRotation.Counterclockwise] = "去火塔逆时针方向",
                    [TowerRotation.FireLightningIce] = "固定找雷",
                    [TowerRotation.FireIceLightning] = "固定找冰"
                });

        internal static ComboBoxOption<bool> IdleClockwiseOption()
            => new ComboBoxOption<bool>(nameof(三星Logic.IdleClockwise), "闲人组踩同色双塔中哪一个",
                true, new Map<bool>
                {
                    [true] = "偏顺时针／面向场外偏右",
                    [false] = "偏逆时针／面向场外偏左"
                });
    }

    internal enum TowerRotation
    {
        Clockwise,
        Counterclockwise,
        FireLightningIce,
        FireIceLightning
    }

    internal sealed class 三星Logic : P5ExerciseLogic
    {
        [SimOption] public TowerRotation TowerOrder { get; set; }
        [SimOption] public bool IdleClockwise { get; set; } = true;

        public 三星Logic(PluginHost host, SimPresetBase preset) : base(host, preset, 6)
        {
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new TowerRound(this, 0, TowerOrder, IdleClockwise).Build();
            Finish(timeline, 29);
            return timeline;
        }
    }

    internal abstract partial class P5ExerciseLogic
    {
        protected sealed class TowerRound
        {
            private static readonly StatusId[] TowerStatus =
            {
                StatusId.火属性耐性大幅降低, StatusId.雷属性耐性大幅降低, StatusId.冰属性耐性大幅降低
            };
            private static readonly ActionId[] TowerAction = { ActionId.爆炎, ActionId.暴雷, ActionId.冰封 };
            private static readonly ActionId[] EmptyTowerAction = { ActionId.三星_漏火塔, ActionId.三星_漏雷塔, ActionId.三星_漏冰塔 };
            private static readonly string[] TowerColors = { "火", "雷", "冰" };

            private readonly P5ExerciseLogic _fight;
            private readonly double _offset;
            private readonly TowerRotation _order;
            private readonly bool _idleClockwise;

            internal TowerRound(P5ExerciseLogic fight, double offset, TowerRotation order, bool idleClockwise)
            {
                _fight = fight;
                _offset = offset;
                _order = order;
                _idleClockwise = idleClockwise;
            }

            internal SimTimeline Build()
            {
                var timeline = new SimTimeline();
                // 三座同色塔连续排列。三轮各有四塔，每种元素恰好一次出现双塔。
                var colors = new[] { 0, 0, 0, 2, 2, 2, 1, 1, 1 };
                var rotation = _fight.Random.Next(3) * 3;
                var mirror = _fight.Random.Next(2) == 0;
                int DirectionIndex(int index) => ((mirror ? 8 - index : index) + rotation) % 9;

                var positions = Enumerable.Range(0, 9).Select(index => Center +
                    NorthVector((DirectionIndex(index) * 40 + 20) * Math.PI / 180) * 10).ToArray();
                var initialPairs = AllSlots.OrderBy(_ => _fight.Random.Next()).ToArray();
                var statusBySlot = AllSlots.Select(slot => Array.IndexOf(initialPairs, slot) / 2).ToArray();
                var lightningClockwise = mirror;
                var fireToLightning = _order == TowerRotation.Clockwise ? lightningClockwise :
                    _order == TowerRotation.Counterclockwise ? !lightningClockwise : _order == TowerRotation.FireLightningIce;
                var doubles = new[] { 0, 1, 2 }.OrderBy(_ => _fight.Random.Next()).ToArray();
                var picks = Enumerable.Range(0, 3).Select(_ => new[] { 0, 1, 2 }.OrderBy(i => _fight.Random.Next()).ToArray()).ToArray();
                var towers = new EventObject[9];
                timeline.At(0, () => _fight.CastBoss(ActionId.三星_读条, 4.7f), "三星读条");
                timeline.At(4.97, () =>
                {
                    _fight.BossEffect(ActionId.三星_读条);

                    for (var i = 0; i < towers.Length; i++)
                    {
                        var color = colors[i];
                        var elementIndex = color == 0 ? 0 : 3 - color;
                        var baseId = 2015294u + (uint)elementIndex;
                        var layout = 12327430u + (uint)(elementIndex * 3 + i % 3);
                        towers[i] = _fight.EntityManager.SpawnEObj(new EventObjectSpawnSpec
                        {
                            Index = (byte)i,
                            BaseId = baseId,
                            LayoutId = layout,
                            EventId = _fight._host.ZoneService.ContentDirectorId,
                            Pos = new Vector3(positions[i], 0),
                            Heading = Heading(Center - positions[i]),
                            SharedTimelineState = 2,
                            SharedGroupState = (uint)((layout - 12327365) << 16) | 3,
                        });
                    }
                    ApplyTowerStatus(statusBySlot);
                }, "出现三组元素塔并施加初始易伤");

                for (var i = 0; i < 3; i++)
                {
                    var round = i;
                    var duplicate = doubles[round];
                    var active = Enumerable.Range(0, 9).Where(index => index % 3 == picks[colors[index]][round] ||
                        colors[index] == duplicate && index % 3 == picks[colors[index]][(round + 1) % 3]).ToArray();
                    var towerByColor = new int[4];
                    foreach (var color in Enumerable.Range(0, 3))
                    {
                        var selected = active.Where(index => colors[index] == color)
                            .OrderBy(index => DirectionIndex(index)).ToArray();
                        towerByColor[color] = selected[selected.Length == 1 || _idleClockwise ? 0 : 1];
                        if (color == duplicate)
                            towerByColor[3] = selected[_idleClockwise ? 1 : 0];
                    }
                    int AssignedTower(int slot)
                    {
                        var status = statusBySlot[slot];
                        if (status == 3)
                            return towerByColor[3];
                        var shift = round == 2 ? 0 : (round == 0) == fireToLightning ? 1 : 2;
                        return towerByColor[(status + shift) % 3];
                    }
                    var hit = 14 + round * 6.03;
                    var inner = round != 1 && _fight.Random.Next(2) == 0;
                    var catastrophe = inner ? ActionId.龙卷 : ActionId.地震;
                    var catastropheCast = inner ? ActionId.二选一的灾祟_龙卷读条 : ActionId.二选一的灾祟_地震读条;
                    timeline.At(hit - 6.04, () =>
                    {
                        foreach (var index in active)
                            _fight.EntityManager.PlayEObjAnimation(towers[index], 0x20, 0x10);
                    }, $"第 {round + 1} 轮三色塔发光");
                    if (round != 1)
                    {
                        timeline.At(hit - 4.91, () => _fight.CastBoss(catastropheCast, 4f), "二选一的灾祟读条");
                        timeline.At(hit - 0.65, () => _fight.BossEffect(catastropheCast), "二选一的灾祟起手");
                    }
                    timeline.At(hit - 4.35, () =>
                    {
                        for (var slot = 0; slot < 8; slot++)
                        {
                            var position = positions[AssignedTower(slot)];
                            var radial = Vector2.Normalize(position - Center);
                            var radiusOffset = round == 1 ? 0 : inner ? -1.65f : 1.65f;
                            _fight.Move(slot, position + radial * radiusOffset, _offset + hit - 0.24, _offset + hit + 0.35, 0.45f);
                        }
                    }, $"第 {round + 1} 轮走向分配塔");
                    timeline.At(hit, () =>
                    {
                        var mechanics = new List<SimMechanic>();
                        for (var j = 0; j < active.Length; j++)
                        {
                            var tower = active[j];
                            var helper = j;
                            var color = colors[tower];
                            var expected = AllSlots.Where(slot => AssignedTower(slot) == tower).ToArray();
                            var name = $"三星第 {round + 1} 轮／{TowerAction[color]}（{TowerColors[color]}塔）";
                            mechanics.Add(new AreaMechanic(name, ActionArea.FromAction(TowerAction[color]), positions[tower])
                            {
                                RequiredPlayers = 2,
                                Check = hitPlayers => AreaMechanic.CheckPartyAssignment(hitPlayers, expected),
                                Visual = result =>
                                {
                                    var actor = _fight.Helper(helper, positions[tower]);
                                    var action = result.Participants.Count == 0 ? EmptyTowerAction[color] : TowerAction[color];
                                    actor.ExecuteActionEffect(action, actor, hitTargets: result.Participants.Count == 0 ? _fight.Party : result.HitActors,
                                        packetTargetCapacity: 8);
                                    _fight.EntityManager.PlayEObjAnimation(towers[tower], 0x40, 1);
                                    foreach (var member in result.Participants)
                                    {
                                        member.Actor.SetStatus(TowerStatus[color], 20, 0, actor);
                                    }
                                },
                                Failed = result => _fight.Report(result.DescribeFailure(name, expected), result)
                            });
                        }
                        _fight.Resolve(mechanics);
                    }, $"第 {round + 1} 轮三星踩塔");
                    if (round != 1)
                    {
                        var area = inner ? ActionArea.FromAction(catastrophe, innerRadius: 10) : ActionArea.FromAction(catastrophe);
                        timeline.At(hit + 0.18, () => _fight.Resolve(new[]
                        {
                            _fight.Ground(inner ? "龙卷（月环）" : "地震（钢铁）", catastrophe, 5, Center, (float)Math.PI, area)
                        }), inner ? "龙卷结算" : "地震结算");
                    }
                }
                timeline.At(27.1, () =>
                {
                    foreach (var tower in towers)
                        _fight.EntityManager.Delete(tower);
                    foreach (var actor in _fight.Party)
                        foreach (var status in TowerStatus)
                            actor.RemoveStatus(status);
                }, "移除三星塔与练习用元素易伤");
                return timeline;
            }

            private void ApplyTowerStatus(int[] statusBySlot)
            {
                foreach (var slot in AllSlots)
                {
                    if (statusBySlot[slot] < TowerStatus.Length)
                        _fight.Party[slot].SetStatus(TowerStatus[statusBySlot[slot]], 20, 0, _fight.Boss);
                }
            }
        }
    }
}
