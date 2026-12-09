using Simulant.Content.U7a.Abilities;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
using static Simulant.Utils.Maths.Angles;

namespace Simulant.Content.U7a.Presets
{
    internal enum ParadiseTower
    {
        [RandomEnum(South, Northeast, Northwest)]
        Random = -1,
        South = 0,
        Northeast = 1,
        Northwest = 2
    }

    internal enum ParadiseWings
    {
        [RandomEnum(DarkFirst, LightFirst)]
        Random,
        DarkFirst,
        LightFirst
    }

    internal enum ParadiseTowerRule
    {
        FirstWing,
        LeftRight,
        SpawnOrder
    }

    internal enum ParadiseTowerGroups
    {
        H12D12D34,
        H12D34D12,
        D12H12D34,
        D12D34H12,
        D34H12D12,
        D34D12H12
    }

    [PhaseSelectionOrder(5.2)]
    internal sealed class P52复乐园 : U7aPreset
    {
        private const ParadiseTowerRule DefaultTowerRule = ParadiseTowerRule.FirstWing;
        private const ParadiseTowerGroups DefaultTowerGroups = ParadiseTowerGroups.H12D12D34;

        public override PhaseData Phase => Scene.P5;

        protected override void PrepareBosses(Action<SimActor> ready) => Eden.PreparePandora(ready);

        public override string Name => "P5-2 复乐园";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 23);
        public override WaymarkLayout Waymarks => WaymarkLayout.Center(100, 100).Circle("A14C32", true, 8);
        public override string Description => 
            "复乐园 / 光与暗的孤翼。双 T 换仇，依次引导扇形和远近连线。其余人按所选方式分配三座双人塔。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            U7aExerciseOptions.Player(),
            new ComboBoxOption<ParadiseTowerRule>(nameof(TowerRule), "踩塔分配方式", DefaultTowerRule, new Map<ParadiseTowerRule>
            {
                [ParadiseTowerRule.FirstWing] = "按首翼（后、危险侧、安全侧）",
                [ParadiseTowerRule.LeftRight] = "按左右（后、左、右）",
                [ParadiseTowerRule.SpawnOrder] = "按出塔顺序（后、第二塔、第三塔）"
            }, "首塔为后。左右以从首塔面向场中为准。"),
            new ComboBoxOption<ParadiseTowerGroups>(nameof(TowerGroups), "踩塔者顺序", DefaultTowerGroups, new Map<ParadiseTowerGroups>
            {
                [ParadiseTowerGroups.H12D12D34] = "H12 D12 D34",
                [ParadiseTowerGroups.H12D34D12] = "H12 D34 D12",
                [ParadiseTowerGroups.D12H12D34] = "D12 H12 D34",
                [ParadiseTowerGroups.D12D34H12] = "D12 D34 H12",
                [ParadiseTowerGroups.D34H12D12] = "D34 H12 D12",
                [ParadiseTowerGroups.D34D12H12] = "D34 D12 H12"
            }, "三组依次对应所选分配方式的三座塔。"),
            new ComboBoxOption<ParadiseTower>(nameof(FirstTower), "第一塔位置", ParadiseTower.Random, new Map<ParadiseTower>
            {
                [ParadiseTower.Random] = "随机",
                [ParadiseTower.South] = "南",
                [ParadiseTower.Northeast] = "东北",
                [ParadiseTower.Northwest] = "西北"
            }),
            U7aExerciseOptions.Turn("塔出现顺序"),
            new ComboBoxOption<ParadiseWings>(nameof(Wings), "光暗顺序", ParadiseWings.Random, new Map<ParadiseWings>
            {
                [ParadiseWings.Random] = "随机",
                [ParadiseWings.DarkFirst] = "先暗后光",
                [ParadiseWings.LightFirst] = "先光后暗"
            })
        };

        internal static (ParadiseTowerRule Rule, ParadiseTowerGroups Groups) ConfiguredAssignment(Configuration configuration)
        {
            var saved = configuration?.Presets.Find(preset => preset.Id == typeof(P52复乐园).FullName);
            return (ReadOption(nameof(TowerRule), DefaultTowerRule),
                ReadOption(nameof(TowerGroups), DefaultTowerGroups));

            T ReadOption<T>(string name, T fallback) where T : struct, Enum
            {
                var value = saved?.Options.Find(option => option.Name == name)?.Value;
                return Enum.TryParse(value, out T parsed) && Enum.IsDefined(typeof(T), parsed) ? parsed : fallback;
            }
        }

        [SimOption] public ParadiseTower FirstTower { get; set; }
        [SimOption] public ExerciseTurn Rotation { get; set; }
        [SimOption] public ParadiseWings Wings { get; set; }
        [SimOption] public ParadiseTowerRule TowerRule { get; set; }
        [SimOption] public ParadiseTowerGroups TowerGroups { get; set; }

        private Round _round;

        public P52复乐园() : base(PandoraAutoAttack.NextHelperIndex, 9707)
        {
        }

        protected override void PrepareExercise()
            => _round = new Round(this, 0, 1, FirstTower, Rotation, Wings, TowerRule, TowerGroups);

        protected override SimPosition InitialPartyPosition(int slot)
            => Spot(Center + new Vector2((slot & 1) == 0 ? -1.5f : 1.5f, slot < 2 ? -8 : 5), 0.8f);

        protected override SimTimeline BuildExercise()
        {
            var timeline = _round.Build();
            timeline.At(28.35, Complete, "复乐园结束");
            return timeline;
        }

        internal sealed class Round
        {
            private const double SecondTowerHit = 17.890;
            private const double SecondCleave = 18.081;
            private const double TowerStatusDelay = 0.60;

            private readonly U7aPreset _fight;
            private Scene Eden => _fight.Eden;
            private readonly double _offset;
            private readonly int _occurrence;
            private readonly ActionArea _towerArea;
            private readonly int[] _towerCounts = new int[3];
            private readonly double[] _magicVulnerableUntil = new double[8];
            private readonly PartySnapshot[] _busterSnapshots = new PartySnapshot[2];
            private readonly int[] _tetherTargets = new int[2];
            private int _initialTank;
            private int _shownTether;
            private int _trackingWing;
            private int _firstCleaveTarget;
            private float _openingHeading;

            internal Round(U7aPreset fight, double offset, int occurrence,
                ParadiseTower firstTower, ExerciseTurn rotation, ParadiseWings wings, ParadiseTowerRule rule, ParadiseTowerGroups groups)
            {
                _fight = fight;
                _offset = offset;
                _occurrence = occurrence;
                _first = firstTower;
                _step = rotation == ExerciseTurn.Clockwise ? -1 : 1;
                _darkFirst = wings == ParadiseWings.DarkFirst;
                _towerPairStarts = PairStarts(groups);
                var swapLaterPairs = rule == ParadiseTowerRule.FirstWing && SafeTowerWave == 1 ||
                    rule == ParadiseTowerRule.LeftRight && _step == 1;
                if (swapLaterPairs)
                    (_towerPairStarts[1], _towerPairStarts[2]) = (_towerPairStarts[2], _towerPairStarts[1]);
                _towerArea = ActionArea.FromAction(ActionId.爆炸_塔);
                for (var wave = 0; wave < 3; wave++)
                    _towerCounts[wave] = -1;
                _shownTether = -1;
                _trackingWing = -1;
            }

            internal SimTimeline Build()
            {
                var opening = Dark(0) ? ActionId.光与暗的孤翼_暗读条 : ActionId.光与暗的孤翼_光读条;
                var firstTowerHit = _occurrence == 1 ? 14.368 : 14.387;
                var firstCleave = _occurrence == 1 ? 14.317 : 14.453;
                var thirdTowerHit = _occurrence == 1 ? 21.358 : 21.388;
                var timeline = new SimTimeline();
                if (_occurrence == 1)
                    timeline.At(0, () => Eden.ShowDialogue(_fight.Self, 35, Scene.PandoraNameId), "潘多拉的复乐园台词");

                timeline.At(0, () =>
                {
                    _initialTank = Eden.Party.IndexOf(Eden.EntityManager.GetPartyEnmityOrder(Eden.Pandora)
                        .FirstOrDefault(actor => actor == Eden.Party[0] || actor == Eden.Party[1]) ?? Eden.Party[0]);
                    _openingHeading = Eden.PandoraHeading;
                    Eden.LockPandoraFacing();
                    CastFrom(Eden.Pandora, ActionId.复乐园, 3.7f, Eden.PandoraHeading);
                }, "复乐园读条");
                timeline.At(4.008, () => Eden.Pandora.ExecuteActionEffect(ActionId.复乐园, Eden.Pandora, Eden.PandoraHeading, null, 1, 3.1f), "复乐园结算");
                timeline.At(4.803, () =>
                {
                    ShowTower(0);
                    Move(_initialTank, FirstRolePosition(0), 9, firstTowerHit);
                    foreach (var slot in TowerPair(0))
                        Move(slot, Spot(TowerCenter(0)), 8.5, firstTowerHit);
                }, "第一塔出现");
                if (_occurrence == 1)
                {
                    timeline.At(5.949, () => Eden.ShowDialogue(_fight.Self, 39, Scene.RyneNameId), "琳的复乐园台词");
                    timeline.At(11.015, () => Eden.ShowDialogue(_fight.Self, 40, Scene.GaiaNameId), "盖娅的复乐园台词");
                }
                timeline.At(7.014, () =>
                {
                    _firstCleaveTarget = Eden.PandoraMainTank;
                    Eden.Pandora.ActorControl(ActorControlCategory.SetModelState, 4);
                    StartTether(0);
                    MoveAll(FirstPosition, 13.75, Math.Max(firstTowerHit, firstCleave));
                }, "首翼亮起与连线");
                timeline.At(7.117, () => CastFrom(Eden.Pandora, opening, 6.6f, Eden.PandoraHeading), "光与暗的孤翼读条");
                timeline.At(8.300, () => ShowTower(1), "第二塔出现");
                timeline.At(11.751, () => ShowTower(2), "第三塔出现");
                timeline.At(11.4, () => UseTankAction(TankForWing(1), provoke: true), "另一名坦克挑衅");
                timeline.At(12.5, () =>
                {
                    if (Eden.PandoraMainTank == TankForWing(1))
                        UseTankAction(_initialTank, provoke: false);
                }, "原一仇退避");
                timeline.At(14.001, () => Eden.Pandora.ExecuteActionEffect(opening, Eden.Pandora, Eden.PandoraHeading, null, 1, 0.2f), "光与暗的孤翼读条结算");
                AddTowerResolution(timeline, 0, 14.249, firstTowerHit);
                timeline.At(firstCleave, () => ResolveCleave(0), "第一翼扇形");
                timeline.At(Math.Max(firstTowerHit, firstCleave), () => MoveAll(SecondPosition, 17.62, thirdTowerHit, true),
                    "穿场到后两塔及第二翼引导位");
                timeline.At(15.140, () => ResolveTether(0), "第一翼连线死刑");
                timeline.At(15.528, () => StartTether(1), "切换第二翼连线");
                AddTowerResolution(timeline, 1, 17.777, SecondTowerHit);
                timeline.At(SecondCleave, () => ResolveCleave(1), "第二翼扇形");
                timeline.At(18.797, () => Eden.Pandora.ActorControl(ActorControlCategory.SetModelState, 0), "孤翼模型恢复");
                timeline.At(18.860, () => ResolveTether(1), "第二翼连线死刑");
                timeline.At(19.486, () => Eden.Pandora.CancelTether(), "孤翼连线结束");
                AddTowerResolution(timeline, 2, 21.268, thirdTowerHit);
                timeline.At(thirdTowerHit + 0.05, () =>
                {
                    Move(TankForWing(1), Spot(Center + new Vector2(0, -8), 0.4f), 23.40, 23.40, true);
                    Move(_initialTank, Spot(Center + new Vector2(0, 8), 0.4f), 23.40, 23.40, true);
                    Eden.Pandora.FollowTopEnmity = EnmityFollowMode.FacingOnly;
                }, "三塔结束后由当前一仇拉正");
                if (_occurrence == 1)
                {
                    PandoraAutoAttack.Add(timeline, _fight, 23.628, 24.383);
                    PandoraAutoAttack.Add(timeline, _fight, 26.794, 27.530);
                }
                return timeline;
            }

            private void ShowTower(int wave)
            {
                var slot = TowerMapSlot(wave);
                _fight.Map(slot, 2, 1);
                _fight.Map(slot - 3, 1, 4);
                _towerCounts[wave] = 0;
                RefreshTower(wave);
            }

            private void RefreshTower(int wave)
            {
                var previous = _towerCounts[wave];
                if (previous < 0)
                    return;
                var count = Math.Min(2, PartySnapshot.Capture(Eden.Party).InArea(_towerArea, TowerCenter(wave)).Count);
                if (count != previous)
                {
                    var slot = TowerMapSlot(wave);
                    if (count == 0)
                        _fight.Map(slot, 0x100, 1);
                    else if (count == 1)
                        _fight.Map(slot, 0x20, 0x10);
                    else
                        _fight.Map(slot, 0x80, 0x40);
                    _towerCounts[wave] = count;
                }
                _fight.Scheduler.ScheduleAfter(0.12, () => RefreshTower(wave), "刷新双人塔人数演出");
            }

            private void AddTowerResolution(SimTimeline timeline, int wave, double hide, double hit)
            {
                var tower = TowerCenter(wave);
                timeline.At(hide, () =>
                {
                    _towerCounts[wave] = -1;
                    _fight.Helper(1, tower, Heading(Center - tower));
                    _fight.Map(TowerMapSlot(wave), 8, 4);
                }, $"第 {wave + 1} 塔结束预兆");
                timeline.At(hit, () => ResolveTower(wave, tower), $"第 {wave + 1} 塔结算");
            }

            private void ResolveTower(int wave, Vector2 point)
            {
                var name = $"第 {wave + 1} 座双人塔";
                var snapshot = PartySnapshot.Capture(Eden.Party);
                var vulnerable = snapshot.Members.Where(member => _fight.Now < _magicVulnerableUntil[member.Slot]).Select(member => member.Slot).ToArray();
                var expected = TowerPair(wave);
                var mechanic = new AreaMechanic(name, _towerArea, point)
                {
                    LockedSnapshot = snapshot,
                    MinPlayers = 2,
                    Check = members => members.Any(member => vulnerable.Contains(member.Slot)) ? "有队员在魔法受伤加重期间踩塔。" : null,
                    Visual = result =>
                    {
                        var helper = _fight.Helpers[1];
                        var filled = result.Participants.Count >= 2;
                        helper.ExecuteActionEffect(filled ? ActionId.爆炸_塔 : ActionId.大爆炸, helper, Heading(Center - point),
                            filled ? result.HitActors : snapshot.Members.Select(member => member.Actor), 8, 2.1f);
                        if (filled)
                            ApplyMagicVulnerability(result, 7, helper, TowerStatusDelay);
                    },
                    Failed = result =>
                    {
                        var inside = result.Participants.Any(member => member.Slot == _fight.Self);
                        var selfError = inside ? vulnerable.Contains(_fight.Self) : expected.Contains(_fight.Self);
                        _fight.Report(result.DescribeFailure(name, expected).WithAttribution(selfError ? new[] { _fight.Self } : Array.Empty<int>()), result);
                    }
                };
                _fight.Run(mechanic);
            }

            private void StartTether(int wave)
            {
                if (_shownTether >= 0)
                    Eden.Pandora.CancelTether();
                _shownTether = -1;
                _trackingWing = wave;
                RefreshTether(wave);
            }

            private void RefreshTether(int wave)
            {
                if (_trackingWing != wave)
                    return;
                var snapshot = PartySnapshot.Capture(Eden.Party);
                ShowTether(wave, FindTetherTarget(snapshot, wave, wave == 0 ? _firstCleaveTarget : Eden.PandoraMainTank));
                _fight.Scheduler.ScheduleAfter(0.12, () => RefreshTether(wave), "按距离更新孤翼连线");
            }

            private int FindTetherTarget(PartySnapshot snapshot, int wave, int cleaveTarget)
            {
                var select = snapshot.Members.Where(member => member.Slot != cleaveTarget);
                var order = Dark(wave) ? 1 : -1;
                return select.OrderBy(member => order * Vector2.DistanceSquared(Center, member.Position)).First().Slot;
            }

            private void ShowTether(int wave, int target)
            {
                if (_shownTether == target)
                    return;
                Eden.Pandora.TetherTo(Eden.Party[target], Dark(wave) ? 1u : 2u);
                _shownTether = target;
            }

            private void ResolveCleave(int wave)
            {
                var snapshot = PartySnapshot.Capture(Eden.Party);
                _busterSnapshots[wave] = snapshot;
                var target = wave == 0 ? _firstCleaveTarget : Eden.PandoraMainTank;
                _tetherTargets[wave] = FindTetherTarget(snapshot, wave, target);
                ShowTether(wave, _tetherTargets[wave]);
                _trackingWing = -1;
                var expected = TankForWing(wave);
                var dark = Dark(wave);
                var action = dark ? ActionId.光与暗的孤翼_暗扇形 : ActionId.光与暗的孤翼_光扇形;
                var name = $"第 {wave + 1} 翼{(dark ? "暗" : "光")}扇形死刑";
                Eden.FacePandora(Heading(snapshot.Get(target).Position - Center));
                var facing = Eden.PandoraHeading;
                var area = ActionArea.FromAction(action, coneAngleDegrees: 225);
                var mechanic = new AreaMechanic(name, area, Center)
                {
                    LockedSnapshot = snapshot,
                    Heading = CleaveHeading(facing, dark),
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    MaxPlayers = 1,
                    Check = _ => target == expected ? null : "本次扇形没有由应有的坦克承伤，请检查换仇时机。",
                    Visual = result =>
                    {
                        Eden.Pandora.ExecuteActionEffect(action, Eden.Pandora, facing, result.HitActors,
                            result.Participants.Count <= 1 ? 1 : 8, 3.6f);
                        _fight.RefreshStatus(result, StatusId.物理受伤加重, 4, Eden.Pandora, 0.8);
                    },
                    Failed = result =>
                    {
                        var wrongSwap = target != expected && _fight.Self == TankForWing(1);
                        var ownSplash = _fight.Self == target && HitsPlannedPosition(result, area, wave, target);
                        var stoodInCleave = target == expected && _fight.Self != target && result.Participants.Any(member => member.Slot == _fight.Self);
                        _fight.Report(result.DescribeBaitFailure(name, new[] { expected }, expected, target)
                            .WithAttribution(wrongSwap || ownSplash || stoodInCleave ? new[] { _fight.Self } : Array.Empty<int>()), result);
                    }
                };
                _fight.Run(mechanic);
            }

            private void ResolveTether(int wave)
            {
                var snapshot = _busterSnapshots[wave];
                var actual = _tetherTargets[wave];
                var expected = TankForWing(1 - wave);
                var dark = Dark(wave);
                var action = dark ? ActionId.光与暗的孤翼_近连线 : ActionId.光与暗的孤翼_远连线;
                var name = $"第 {wave + 1} 翼{(dark ? "最近" : "最远")}连线死刑";
                var helper = _fight.Helper(0, Center, _openingHeading);
                var area = ActionArea.FromAction(action);
                var vulnerable = snapshot.Members.Where(member => _fight.Now < _magicVulnerableUntil[member.Slot]).Select(member => member.Slot).ToArray();
                var mechanic = new AreaMechanic(name, area, snapshot.Get(actual).Position)
                {
                    LockedSnapshot = snapshot,
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    MaxPlayers = 1,
                    Check = members => actual != expected ? "坦克需要按亮翼引导最近或最远连线。" :
                        members.Any(member => vulnerable.Contains(member.Slot)) ? "有队员带着魔法受伤加重吃到连线死刑。" : null,
                    Visual = result =>
                    {
                        helper.ExecuteActionEffect(action, Eden.Party[actual], _openingHeading, result.HitActors,
                            result.Participants.Count <= 1 ? 1 : 8, 1.1f);
                        ApplyMagicVulnerability(result, 4, helper, 0.48);
                    },
                    Failed = result =>
                    {
                        var wrongBait = actual != expected && (_fight.Self == actual || _fight.Self == expected);
                        var ownSplash = _fight.Self == actual && HitsPlannedPosition(result, area, wave, actual);
                        _fight.Report(result.DescribeBaitFailure(name, new[] { expected }, expected, actual)
                            .WithAttribution(wrongBait || ownSplash ? new[] { _fight.Self } : Array.Empty<int>()), result);
                    }
                };
                _fight.Run(mechanic);
            }

            private bool HitsPlannedPosition(MechanicResult result, ActionArea area, int wave, int target)
                => result.Participants.Any(member => member.Slot != target && area.Contains(
                    (wave == 0 ? FirstPosition(member.Slot) : SecondPosition(member.Slot)).Pos, result.Center, result.Heading));

            private void ApplyMagicVulnerability(MechanicResult result, float duration, SimActor source, double delay)
            {
                var until = _fight.Now + delay + duration;
                foreach (var member in result.Participants)
                    _magicVulnerableUntil[member.Slot] = Math.Max(until, _magicVulnerableUntil[member.Slot]);
                _fight.RefreshStatus(result, MagicVulnerability, duration, source, delay);
            }

            private int TankForWing(int wave) => wave == 0 ? _initialTank : 1 - _initialTank;
            private int RoleSlot(int slot) => slot < 2 && _initialTank == 1 ? 1 - slot : slot;
            internal SimPosition FirstPosition(int slot) => FirstRolePosition(RoleSlot(slot));
            internal SimPosition SecondPosition(int slot) => SecondRolePosition(RoleSlot(slot));

            private void Move(int slot, SimPosition position, double arrive, double hold, bool urgent = false)
                => _fight.Move(slot, position, _offset + arrive, _offset + hold, urgent);

            private void MoveAll(Func<int, SimPosition> positions, double arrive, double hold, bool urgent = false)
                => _fight.MoveAll(positions, _offset + arrive, _offset + hold, urgent);

            private void UseTankAction(int slot, bool provoke)
            {
                if (slot != _fight.Self)
                    Eden.EntityManager.UsePartyEnmityAction(Eden.Party[slot], provoke, provoke ? Eden.Pandora : Eden.Party[1 - slot]);
            }

            private readonly ParadiseTower _first;
            private readonly int _step;
            private readonly bool _darkFirst;
            private readonly int[] _towerPairStarts;
            private int SafeSide => _darkFirst ? -1 : 1;
            private int SafeTowerWave => _step == SafeSide ? 1 : 2;
            private double South => TowerHeading(_first);

            internal bool Dark(int wave) => wave == 0 ? _darkFirst : !_darkFirst;

            internal ParadiseTower Tower(int wave) => OffsetTower(wave * _step);

            internal uint TowerMapSlot(int wave)
            {
                switch (Tower(wave))
                {
                    case ParadiseTower.Northwest:
                        return 0x33;
                    case ParadiseTower.Northeast:
                        return 0x34;
                    default:
                        return 0x35;
                }
            }

            internal Vector2 TowerCenter(int wave) => Center + Offset(TowerHeading(Tower(wave)), 7);

            internal int[] TowerPair(int wave)
            {
                var first = _towerPairStarts[wave];
                return new[] { first, first + 1 };
            }

            private SimPosition FirstRolePosition(int slot)
            {
                switch (RouteSlot(slot))
                {
                    case 0:
                        return At(180, 8, 0.55f);
                    case 1:
                        return At(SafeSide * 60, _darkFirst ? 1.6f : 16, 0.55f);
                    case 2:
                    case 3:
                        return At(SafeSide * 14, 7, 0.65f);
                    case 4:
                    case 5:
                        return At(SafeSide * 60, 8, 0.65f);
                    default:
                        return At(SafeSide * 124, 7, 0.65f);
                }
            }

            private SimPosition SecondRolePosition(int slot)
            {
                switch (RouteSlot(slot))
                {
                    case 0:
                        return At(180, _darkFirst ? 16 : 1.6f, 0.55f);
                    case 1:
                        return At(SafeSide * 60, 7.5f, 0.55f);
                    case 2:
                        return At(174, 8.5f, 0.65f);
                    case 3:
                        return At(186, 8.5f, 0.65f);
                    case 4:
                    case 5:
                        return At(-SafeSide * 136, 7, 0.65f);
                    default:
                        return At(SafeSide * 136, 7, 0.65f);
                }
            }

            // 技能包的朝向指向一仇；225° 扇形在亮翼的一侧，越过正面 45°。
            internal static float CleaveHeading(float facing, bool dark)
                => facing + (float)Deg(dark ? -67.5 : 67.5);

            private static int[] PairStarts(ParadiseTowerGroups groups)
            {
                const int healers = (int)ExerciseRole.H1 - 1;
                const int melee = (int)ExerciseRole.D1 - 1;
                const int ranged = (int)ExerciseRole.D3 - 1;
                switch (groups)
                {
                    case ParadiseTowerGroups.H12D34D12:
                        return new[] { healers, ranged, melee };
                    case ParadiseTowerGroups.D12H12D34:
                        return new[] { melee, healers, ranged };
                    case ParadiseTowerGroups.D12D34H12:
                        return new[] { melee, ranged, healers };
                    case ParadiseTowerGroups.D34H12D12:
                        return new[] { ranged, healers, melee };
                    case ParadiseTowerGroups.D34D12H12:
                        return new[] { ranged, melee, healers };
                    default:
                        return new[] { healers, melee, ranged };
                }
            }

            private int RouteSlot(int slot)
            {
                if (slot < 2)
                    return slot;
                var member = slot % 2;
                var pair = slot - member;
                if (pair == _towerPairStarts[0])
                    return 2 + member;
                return (pair == _towerPairStarts[SafeTowerWave] ? 6 : 4) + member;
            }

            private ParadiseTower OffsetTower(int step) => (ParadiseTower)(((int)_first + step + 3) % 3);

            private static double TowerHeading(ParadiseTower tower) => (int)tower * Deg(120);

            private SimPosition At(double degrees, float radius, float tolerance)
                => SimPosition.Ellipse(Center + Offset(South + Deg(degrees), radius), tolerance);

            private static Vector2 Offset(double heading, float radius)
                => new Vector2((float)Math.Sin(heading), (float)Math.Cos(heading)) * radius;
        }
    }
}
