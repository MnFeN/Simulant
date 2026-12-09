using Simulant.Content.U7a.Abilities;
using Simulant.Core.Environment;
using Simulant.Core;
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
    internal enum PolarizingOrder
    {
        TMRH,
        THMR,
        TMRT
    }

    [PhaseSelectionOrder(5.3)]
    internal sealed class P53星灵之剑 : U7aPreset
    {
        private const PolarizingOrder DefaultOrder = PolarizingOrder.TMRH;

        public override PhaseData Phase => Scene.P5;

        protected override void PrepareBosses(Action<SimActor> ready) => Eden.PreparePandora(ready);

        public override string Name => "P5-3 星灵之剑";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 23);
        public override string Description => "星灵之剑的四轮左右分摊。按所选顺序挡枪，回中躲开光暗余波，挡枪者受到耐性降低需要换边。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            U7aExerciseOptions.Player(),
            U7aExerciseOptions.Direction(nameof(Facing), "潘多拉朝向"),
            OrderOption()
        };

        private static SimOptionBase OrderOption()
            => new ComboBoxOption<PolarizingOrder>(nameof(Order), "挡枪职能顺序", DefaultOrder, new Map<PolarizingOrder>
            {
                [PolarizingOrder.TMRH] = "T → 近 → 远 → H",
                [PolarizingOrder.THMR] = "T → H → 近 → 远",
                [PolarizingOrder.TMRT] = "T → 近 → 远 → T"
            });

        internal static PolarizingOrder ConfiguredOrder(Configuration configuration)
        {
            var saved = configuration?.Presets.Find(preset => preset.Id == typeof(P53星灵之剑).FullName);
            var value = saved?.Options.Find(option => option.Name == nameof(Order))?.Value;
            return Enum.TryParse(value, out PolarizingOrder order) && Enum.IsDefined(typeof(PolarizingOrder), order) ? order : DefaultOrder;
        }

        [SimOption] public ExerciseDirection Facing { get; set; }
        [SimOption] public PolarizingOrder Order { get; set; }

        private Round _round;

        public P53星灵之剑() : base(PandoraAutoAttack.NextHelperIndex, 9707)
        {
        }

        protected override void PrepareExercise()
            => _round = new Round(this, 0, 1, Order, (float)(Math.PI + Deg((int)Facing * 45)));

        protected override SimPosition InitialPartyPosition(int slot) => _round.InitialPartyPosition(slot);

        protected override SimTimeline BuildExercise()
        {
            var timeline = _round.Build();
            timeline.At(27.1, Complete, "星灵之剑结束");
            return timeline;
        }

        internal sealed class Round
        {
            private const int RoundCount = 4;
            private const double RoundInterval = 4.645;
            private static double BossCastAt(int round) => round == 0 ? 0 : 8.675 + RoundInterval * (round - 1);
            private static double BossHitAt(int round) => 6.514 + RoundInterval * round;
            private static double BeamCastAt(int round) => 6.598 + RoundInterval * round;
            private static double BeamHitAt(int round) => 7.096 + RoundInterval * round;
            private static double AftershockAt(int round) => 9.204 + RoundInterval * round;
            private static readonly ActionId[] BeamActions = { ActionId.光之波涛_直线, ActionId.暗之波涛_直线 };
            private static readonly ActionId[] AftershockActions = { ActionId.光之波涛_余波, ActionId.暗之波涛_余波 };
            private static readonly StatusId[] ResistanceDown = { StatusId.光属性耐性大幅降低, StatusId.暗属性耐性大幅降低 };
            private static readonly string[] Colors = { "光", "暗" };

            private readonly U7aPreset _fight;
            private Scene Eden => _fight.Eden;
            private readonly double _offset;
            private readonly int _occurrence;
            private readonly float? _startFacing;
            private readonly PolarizingOrder _order;
            private float _facing;
            private readonly ActionArea _beamArea;
            private readonly int?[] _bait = new int?[2];
            private readonly float[] _beamHeading = new float[2];
            private readonly double[,] _resistanceUntil = new double[2, 8];

            internal Round(U7aPreset fight, double offset, int occurrence, PolarizingOrder order, float? facing = null)
            {
                _fight = fight;
                _offset = offset;
                _occurrence = occurrence;
                _order = order;
                _startFacing = facing;
                _beamArea = ActionArea.FromAction(BeamActions[0]);
                _facing = facing.GetValueOrDefault();
            }

            internal SimPosition InitialPartyPosition(int slot) => Stack(0, slot);

            internal SimTimeline Build()
            {
                var timeline = new SimTimeline();
                timeline.At(0, () =>
                {
                    _facing = _startFacing ?? Eden.PandoraHeading;
                    Eden.LockPandoraFacing();
                    if (_startFacing.HasValue)
                    {
                        Eden.FacePandora(_facing);
                        GameMarkers.PlaceWaymarks(WaymarkLayout.Center(100, 100).Rotate(_facing)
                            .At("A", -5, 5).At("1", -7, 7).At("3", -9, 9)
                            .At("B", 5, 5).At("2", 7, 7).At("4", 9, 9)
                            .At("C", 0, 8).At("D", 0, 10.5));
                    }
                    MoveAll(slot => Stack(0, slot), BeamCastAt(0) - 0.35, BeamHitAt(0));
                }, "就位并放置挡枪标点");

                for (var round = 0; round < RoundCount; round++)
                    AddRound(timeline, round);

                if (_occurrence == 1)
                {
                    timeline.At(19.279, () => Eden.ShowDialogue(_fight.Self, 41, Scene.GaiaNameId), "盖娅的星灵之剑台词");
                    timeline.At(24.286, () => Eden.ShowDialogue(_fight.Self, 42, Scene.RyneNameId), "琳的星灵之剑台词");
                    PandoraAutoAttack.Add(timeline, _fight, 25.784, 26.463);
                }
                PandoraAutoAttack.Add(timeline, _fight, 22.599, 23.292);
                timeline.At(22.78, () => Eden.Pandora.FollowTopEnmity = EnmityFollowMode.FacingOnly, "星灵之剑结束后跟随一仇转向");
                return timeline;
            }

            private void AddRound(SimTimeline timeline, int round)
            {
                var action = round == 0 ? ActionId.星灵之剑_首轮 : ActionId.星灵之剑_后续;
                timeline.At(BossCastAt(round), () => CastFrom(Eden.Pandora, action, round == 0 ? 6.2f : 2.2f, Eden.PandoraHeading), $"第 {round + 1} 轮星灵之剑读条");
                timeline.At(BossHitAt(round), () =>
                {
                    Eden.Pandora.ExecuteActionEffect(action, Eden.Pandora, Eden.PandoraHeading, null, 1, 2.1f);
                    var snapshot = PartySnapshot.Capture(Eden.Party);
                    for (var side = 0; side < BeamActions.Length; side++)
                        _fight.Helper(HelperIndex(round, side), Center, SelectBeam(snapshot, side));
                }, $"第 {round + 1} 轮星灵之剑结算");
                timeline.At(BeamCastAt(round), () => CastBeams(round), $"第 {round + 1} 轮光暗分摊锁定及读条");
                var aftershock = AftershockAt(round);
                timeline.At(BeamHitAt(round), () =>
                {
                    ResolveBeams(round);
                    MoveAll(Dodge, aftershock - 0.25, aftershock, true);
                }, $"第 {round + 1} 轮光暗分摊结算");
                timeline.At(aftershock, () =>
                {
                    ResolveAftershocks(round);
                    if (round + 1 < RoundCount)
                        MoveAll(slot => Stack(round + 1, slot), BeamCastAt(round + 1) - 0.28, BeamHitAt(round + 1), true);
                }, $"第 {round + 1} 轮光暗无目标余波");
            }

            private void CastBeams(int round)
            {
                var snapshot = PartySnapshot.Capture(Eden.Party);
                for (var side = 0; side < BeamActions.Length; side++)
                {
                    _beamHeading[side] = SelectBeam(snapshot, side);
                    var helper = _fight.Helper(HelperIndex(round, side), Center, _beamHeading[side]);
                    helper.Cast(BeamActions[side], target: helper, castTime: 0.2f, omenHeading: _beamHeading[side], executeOnFinish: false);
                }
            }

            private float SelectBeam(PartySnapshot snapshot, int side)
            {
                var closest = snapshot.Members.Where(member => Side(member.Position) == side)
                    .OrderBy(member => Vector2.DistanceSquared(member.Position, Center)).Select(member => (PartyMemberSnapshot?)member)
                    .FirstOrDefault();
                _bait[side] = closest?.Slot;
                return closest.HasValue && closest.Value.Position != Center
                    ? Heading(closest.Value.Position - Center) : (float)LineHeading(side);
            }

            private void ResolveBeams(int round)
            {
                var snapshot = PartySnapshot.Capture(Eden.Party);
                _fight.Run(new[] { Stack(round, 0, snapshot), Stack(round, 1, snapshot) });
            }

            private AreaMechanic Stack(int round, int side, PartySnapshot snapshot)
            {
                var name = $"第 {round + 1} 轮{Colors[side]}之波涛";
                var front = Front(round, side);
                var target = _bait[side];
                var heading = _beamHeading[side];
                var opposite = _beamHeading[1 - side];
                var expected = Enumerable.Range(0, 8).Where(slot => Side(round, slot) == side).ToArray();
                var blocked = Enumerable.Range(0, 8).Where(slot => _fight.Now < _resistanceUntil[side, slot]).ToArray();
                bool DoubleHit(PartyMemberSnapshot member) => _beamArea.Contains(member.Position, Center, opposite);

                return new AreaMechanic(name, _beamArea, Center)
                {
                    Heading = heading,
                    LockedSnapshot = snapshot,
                    RequiredPlayers = 4,
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    Check = members =>
                    {
                        if (members.Any(DoubleHit))
                            return "有队员同时站在光暗两道直线内。";
                        if (members.Any(member => blocked.Contains(member.Slot)))
                            return "有队员带着同属性耐性降低参加分摊。";
                        return target == front ? null : "本轮最前方应由指定职能挡枪。";
                    },
                    Visual = result =>
                    {
                        var helper = _fight.Helpers[HelperIndex(round, side)];
                        helper.ExecuteActionEffect(BeamActions[side], helper, heading, result.HitActors, 8, 2.1f);
                        _fight.RefreshStatus(result, MagicVulnerability, 1, helper);
                        if (target.HasValue && result.Participants.Any(member => member.Slot == target))
                        {
                            var slot = target.Value;
                            _resistanceUntil[side, slot] = _fight.Now + 16.6;
                            _fight.Scheduler.ScheduleRelativeToNode(0.60, () => _fight.RefreshStatus(slot, ResistanceDown[side], 16, helper), "挡枪者获得耐性降低");
                        }
                    },
                    Failed = result =>
                    {
                        var inLine = result.Participants.Any(member => member.Slot == _fight.Self);
                        var ownBait = target != front && (target == _fight.Self || front == _fight.Self);
                        var ownPosition = inLine
                            ? blocked.Contains(_fight.Self) || DoubleHit(snapshot.Get(_fight.Self)) || !expected.Contains(_fight.Self) && result.Participants.Count > 4
                            : expected.Contains(_fight.Self) && result.Participants.Count < 4;
                        _fight.Report(result.DescribeBaitFailure(name, expected, front, target)
                            .WithAttribution(ownBait || ownPosition ? new[] { _fight.Self } : Array.Empty<int>()), result);
                    }
                };
            }

            private void ResolveAftershocks(int round)
            {
                var snapshot = PartySnapshot.Capture(Eden.Party);
                _fight.Run(Enumerable.Range(0, AftershockActions.Length).Select(side =>
                {
                    var name = $"第 {round + 1} 轮{Colors[side]}之波涛余波";
                    var heading = _beamHeading[side];
                    var helper = _fight.Helper(HelperIndex(round, side), Center, heading);
                    return new AreaMechanic(name, _beamArea, Center)
                    {
                        Heading = heading,
                        LockedSnapshot = snapshot,
                        MaxPlayers = 0,
                        FailureSeverity = MechanicFailureSeverity.Warning,
                        Visual = result => helper.ExecuteActionEffect(AftershockActions[side], helper, heading, result.HitActors, 8, 2.1f),
                        Failed = result => _fight.Report(result.DescribeFailure(name, Array.Empty<int>())
                            .WithAttribution(result.Participants.Select(member => member.Slot)), result)
                    };
                }));
            }

            private void MoveAll(Func<int, SimPosition> positions, double arrive, double hold, bool urgent = false)
                => _fight.MoveAll(positions, _offset + arrive, _offset + hold, urgent);

            private static int HelperIndex(int round, int side) => (round % 2) * 2 + side;

            internal int Side(int round, int slot)
            {
                var first = FirstBait(slot);
                return (slot & 1) ^ (round > first ? 1 : 0);
            }

            internal int Front(int round, int side)
                => Enumerable.Range(0, 8).First(slot => Side(round, slot) == side &&
                    (FirstBait(slot) == round || (_order == PolarizingOrder.TMRT && round == 3 && slot < 2)));

            internal int Side(Vector2 position)
                => Vector2.Dot(position - Center, Direction(_facing + Deg(90))) > 0 ? 0 : 1;

            internal double LineHeading(int side) => _facing + Deg(side == 0 ? 135 : -135);

            internal SimPosition Stack(int round, int slot)
            {
                var side = Side(round, slot);
                var front = Front(round, side) == slot;
                // 两个径向区间不相交。最外侧队员与挡枪者角度最多相差 14°，仍在宽 6 米的直线内。
                return SimPosition.AnnularSector(Center, front ? 5.65f : 9.9f, LineHeading(side), front ? 0.65f : 1.1f, Deg(7));
            }

            internal SimPosition Dodge(int slot)
                => SimPosition.AnnularSector(Center, slot < 4 ? 8.3f : 10.5f, _facing + Math.PI, 1.1f, Deg(9));

            private int FirstBait(int slot)
            {
                var role = slot / 2;
                if (_order == PolarizingOrder.THMR || role == 0)
                    return role;
                if (role == 1)
                    return _order == PolarizingOrder.TMRT ? 4 : 3;
                return role - 1;
            }

            private static Vector2 Direction(double heading) => new Vector2((float)Math.Sin(heading), (float)Math.Cos(heading));
        }
    }
}
