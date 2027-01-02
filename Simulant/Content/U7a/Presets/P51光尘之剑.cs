using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.EntityDefs;
using Simulant.Content.U7a.Mechanics;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;
using static System.Math;

namespace Simulant.Content.U7a.Presets
{
    /// <summary>光尘之剑从六条地火线开始，以死亡轮回两组分摊结束。</summary>
    [PhaseSelectionOrder(5.1)]
    internal sealed class P51光尘之剑 : U7aPreset
    {
        public override PhaseData Phase => Scene.P5;

        protected override SimActor PrepareBosses() => Scene.PreparePandora();

        public override string Name { get; } = "P5-1 光尘之剑";
        public override string Author { get; } = "阿洛";
        public override DateTime LastUpdated { get; } = new DateTime(2026, 12, 25);
        public override string Description { get; } = "躲避光尘之剑地火，随后处理死亡轮回。面向 Boss 一组左二组右。开启模拟队友后可练习两组四人分摊。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            new CheckBoxOption(nameof(GenerateSimulatedParty), "生成模拟队友", false),
            Role8Option(),
            U7aExerciseOptions.Direction4(nameof(CenterDir4), "地火安全点相对于中心的方向"),
            U7aExerciseOptions.Direction4(nameof(FirstLineDir4), "地火第一根线相对于安全点的方向"),
            U7aExerciseOptions.Turn(nameof(RotateDirection), "地火旋转方向"),
        };

        internal bool GenerateSimulatedParty { get; set; }
        internal Dir4 CenterDir4 { get; set; }
        internal Dir4 FirstLineDir4 { get; set; }
        internal ExerciseTurn RotateDirection { get; set; }

        internal override bool IsSolo => !GenerateSimulatedParty;

        // 第三组地火从读条到首段结算，本组读条和结算各 4 次，前两组最多结算 20 段，另有两次双坦普攻。
        protected override int HelperCount => 32;

        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            GenerateSimulatedParty = true;
            CenterDir4 = Dir4.Random.ResolveRandom(Random);
            FirstLineDir4 = Dir4.Random.ResolveRandom(Random);
            RotateDirection = ExerciseTurn.Random.ResolveRandom(Random);
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = BuildMechanic(1);
            timeline.At(42, Complete, "光尘之剑练习结束");
            return timeline;
        }

        private const float PocketTolerance = 0.9f;
        private const float SectorCenterOffset = 0.35f;
        private const float StackTolerance = 1.25f;
        private const float StackSideMargin = StackTolerance + 0.1f;
        private const float StackLateralSpacing = 8.5f;
        private const float StackPreferredRadius = 8.5f;
        private const float StackInwardDistance = 2;
        private const float StackApproachTolerance = 0.65f;
        private const double FineLinesAt = 7.96;
        private const double SplitFormationAt = 29.50;
        private const double SplitAfterFlareAt = 31.505;
        private const double SplitHit = 32.975;
        private const int LineGroups = 3;
        private static double FirstHitAt(int group) => 17.035 + 4.020 * group;
        private static readonly ActionDef[] Stacks = { Actions.死亡轮回_分摊2, Actions.死亡轮回_分摊1 };
        private static readonly Vector2[] StackOffsets = (
            from x in Enumerable.Range(-32, 65)
            from y in Enumerable.Range(-32, 65)
            let offset = new Vector2(x * 0.5f, y * 0.5f)
            where offset.LengthSquared() <= 16 * 16
            orderby offset.LengthSquared()
            select offset).ToArray();
        private Vector2 _octagonCenter;
        private SimPosition _approachArea;
        private int[] _simpleDirsN8;
        private 地火线[] _lines;
        private readonly Vector2[] _stackPositions = new Vector2[2];
        private readonly SimPosition[] _stackAreas = new SimPosition[2];
        private readonly SimPosition?[] _stackApproach = new SimPosition?[2];
        private readonly List<(double At, Vector2 Position, float Heading)> _remainingFlares = new List<(double, Vector2, float)>();
        private ActionArea _lineArea;
        private ActionArea _stackArea;
        private Vector2 _stackCastOrigin;
        private float _stackCastHeading;
        private Vector2 _leftOfBoss;
        private int _previousMainTank = -1;

        private void PrepareLines()
        {
            _lineArea = 地火线.Area;
            _stackArea = Actions.死亡轮回_分摊1.Area;
            var centerDir4 = (int)CenterDir4;
            var firstDir8 = (int)FirstLineDir4 * 2;
            var innerOffset = PolarDir4(Sqrt(50), centerDir4);
            var turn = RotateDirection == ExerciseTurn.Clockwise ? -1 : 1;
            _octagonCenter = Center + innerOffset;
            _approachArea = SimPosition.Ellipse(Center + PolarDir4(6, centerDir4), 4);
            _lines = CalculateLines(innerOffset, firstDir8, turn);

            // 交点落在首线偏转半格的位置，窄扇先取逆着地火顺序的一边。
            var cornerDirN8 = turn > 0 ? firstDir8 : firstDir8 - 1;
            _simpleDirsN8 = new[] { cornerDirN8 + 4, cornerDirN8 - turn, cornerDirN8 + turn, cornerDirN8 + 4 };
        }

        internal SimTimeline BuildMechanic(int occurrence)
        {
            PrepareLines();
            var timeline = new SimTimeline();
            timeline.At(0, StartCast, "光尘之剑读条");
            timeline.At(0.10, SpawnLines, "生成六条地火线");
            timeline.At(FineLinesAt, ShowLines, "六条地火细线出现");
            timeline.At(9.10, FollowTank, "地火后跟随一仇转向");

            for (var index = 0; index < _lines.Length; index++)
                AddLine(timeline, index);
            if (!IsSolo)
                AddPartyMovement(timeline);

            timeline.At(24.90, CastStacks, "死亡轮回读条");
            timeline.At(SplitHit, ResolveStacks, "两组四人分摊结算");
            timeline.At(35.95, FollowTank, "双分摊后恢复一仇转向");

            if (occurrence == 2)
            {
                timeline.At(15.300, () => ShowDialogue(43, Npcs.琳), "ShowDialogue 琳：有她／他在一定没问题！");
                timeline.At(20.307, () => ShowDialogue(44, Npcs.盖娅), "ShowDialogue 盖娅：搞砸了我可饶不了她／他……千万别辜负我们的期待！");
                timeline.At(27.392, () => ShowDialogue(37, Scene.Pandora), "ShowDialogue 潘多拉·米特隆：对了……只要再转生一次，一定就……");
            }
            else if (occurrence == 3)
            {
                timeline.At(24.853, () => ShowDialogue(45, Npcs.盖娅), "ShowDialogue 盖娅：我绝不会放弃明天！");
                timeline.At(29.858, () => ShowDialogue(46, Npcs.琳), "ShowDialogue 琳：请收到我们的祈祷！");
                timeline.At(34.836, () => ShowDialogue(47, Scene.Pandora), "ShowDialogue 潘多拉·米特隆：这里已经不再是我们的理想乡了……");
            }

            foreach (var at in new[] { 9.152, 12.274, 15.413, 18.604, 21.711, 35.992 })
                timeline.At(at, 潘多拉普攻.Build(Scene));
            if (occurrence > 1)
                timeline.At(39.182, 潘多拉普攻.Build(Scene));
            return timeline;

            void StartCast()
            {
                Scene.LockPandoraFacing();
                Scene.Pandora.Cast(Actions.光尘之剑, heading: Scene.PandoraHeading);
            }

            void ShowLines()
            {
                foreach (var line in _lines)
                    Scene.PlayEObjAnimation(line.Object, 1, 2);
            }

            void FollowTank() => Scene.Pandora.FollowTopEnmity = EnmityFollowMode.FacingOnly;
        }

        private void SpawnLines()
        {
            // 从最后一条开始生成，让先亮的线拥有较大的实体 ID。
            for (var index = _lines.Length - 1; index >= 0; index--)
                _lines[index].Spawn(Scene, (byte)index);
        }

        private void AddLine(SimTimeline timeline, int index)
        {
            var line = _lines[index];
            var firstHit = FirstHitAt(index / 2);
            timeline.At(firstHit - 地火线.Lead, line.Build(this));

            // 分组站位要避开分组之后还没走完的地火。
            foreach (var flare in line.Segments)
                if (firstHit + flare.At >= SplitFormationAt)
                    _remainingFlares.Add((firstHit + flare.At, flare.Position, flare.Heading));
        }

        private void AddPartyMovement(SimTimeline timeline)
        {
            var firstHit = FirstHitAt(0);
            var glow = firstHit - 地火线.Lead;
            timeline.At(FineLinesAt, () => MoveAll(_approachArea, glow, glow), "细线出现后靠近地火一侧");
            AddMove(glow, 0, SafePocket(0, 11), (firstHit - 4.5, firstHit - 0.5), true, "首组发光后确定地火安全区");

            for (var group = 0; group < LineGroups; group++)
            {
                var nextLeg = group + 1;
                var hit = FirstHitAt(group);
                AddMove(hit + 2.14, nextLeg, SafePocket(group, 9), hit + 3.82, true, $"第 {nextLeg} 次穿地火");
                if (nextLeg < LineGroups)
                {
                    var nextHit = FirstHitAt(nextLeg);
                    AddMove(nextHit + 0.24, nextLeg, SafePocket(nextLeg, 11), nextHit + 1.78,
                        false, "多次穿线的队员转入下一对地火安全区");
                }
            }

            timeline.At(SplitFormationAt, ApproachStacks, "地火末段分成两组");
            timeline.At(SplitAfterFlareAt, EnterStacks, "最后一组地火通过后进入分摊区");

            void AddMove(double time, int leg, Vector2 pocket, ArrivalWindow arrive, bool moveBoth, string name)
                => timeline.At(time, () => MoveToSafeAreas(leg, pocket, arrive, moveBoth), name);
        }

        /// <summary>末段地火尚未通过时，先到同侧的过渡点。</summary>
        private void ApproachStacks()
        {
            SetStackPositions();
            for (var slot = 0; slot < Scene.Party.Count; slot++)
            {
                var side = slot & 1;
                var approach = _stackApproach[side];
                var arrive = approach.HasValue ? SplitAfterFlareAt - 0.27 : SplitHit - 0.35;
                Move(slot, approach ?? _stackAreas[side], arrive, SplitHit);
            }
        }

        private void EnterStacks()
        {
            for (var slot = 0; slot < Scene.Party.Count; slot++)
                if (_stackApproach[slot & 1].HasValue)
                    Move(slot, _stackAreas[slot & 1], SplitHit - 0.12, SplitHit, urgent: true);
        }

        private void MoveToSafeAreas(int leg, Vector2 pocket, ArrivalWindow arrive, bool moveBoth)
        {
            var mainTank = Scene.PandoraMainTank;
            for (var slot = 0; slot < Scene.Party.Count; slot++)
            {
                if (slot == Self)
                    continue;

                var usesComplexRoute = UsesComplexRoute(slot, mainTank);
                if (!moveBoth && !usesComplexRoute && (slot != mainTank || mainTank == _previousMainTank))
                    continue;

                var destination = usesComplexRoute
                    ? SimPosition.Ellipse(pocket, PocketTolerance)
                    : SimplePosition(leg, slot == mainTank);
                var member = slot;
                if (leg == 0 || !Scene.Party[slot].BehaviorOptions.DelayArrival)
                {
                    Move(member, destination, arrive, SplitFormationAt);
                    continue;
                }

                // 按队员还要走的距离分配反应余量，实际取点和走位继续交给实体。
                var distance = Distance(Scene.Party[member].Pos, destination.Midpoint()) + destination.DeviationRadius;
                var spare = arrive.Latest - Now - distance / 6 - 0.18;
                var delay = Max(0, Min(0.58, spare)) * (0.15 + 0.85 * MovementRandom.NextDouble());
                Scheduler.ScheduleAfter(delay, () => Move(member, destination, arrive, SplitFormationAt), "队员穿地火");
            }

            _previousMainTank = mainTank;
        }

        private static bool UsesComplexRoute(int slot, int mainTank)
            => slot != mainTank && slot + 1 >= (int)Role8.D1 && slot + 1 <= (int)Role8.D3;

        private SimPosition SimplePosition(int leg, bool mainTank)
        {
            var dirN8 = _simpleDirsN8[leg];
            // 取样区沿中轴摆放，扇形顶点也留在安全侧。
            var origin = _octagonCenter + PolarDirN8(SectorCenterOffset, dirN8);
            if (mainTank)
                return origin + PolarDirN8(3, dirN8);

            return SimPosition.AnnularSector(origin, 2, dirN8.DirN8ToRad(), 2, (leg == 0 || leg == 3 ? 65 : 20).Deg());
        }

        /// <summary>读条时锁定潘多拉的坐标和朝向，两组分摊按这条中轴选点。</summary>
        private void CastStacks()
        {
            Scene.LockPandoraFacing();
            _stackCastOrigin = Scene.Pandora.Pos;
            _stackCastHeading = Scene.PandoraHeading;
            Scene.Pandora.Cast(Actions.死亡轮回_潘多拉读条, heading: _stackCastHeading);
        }

        private void SetStackPositions()
        {
            var pocket = SafePocket(2, 9);
            // 偏向的一组用读条面向选点，另一组用最近的正方向。归属始终按本次读条中轴判断。
            _leftOfBoss = UnitVector(_stackCastHeading - π / 2);
            var cardinal = _stackCastHeading.RadToDir4().Dir4ToRad();
            var castOffset = cardinal.RelAngleTo(_stackCastHeading);
            var leftReference = cardinal + Min(0, castOffset);
            var rightReference = cardinal + Max(0, castOffset);
            var points = StackOffsets.Select(offset => pocket + offset)
                .Where(point => Vector2.DistanceSquared(point, Center) <= 18 * 18);
            var early = points.Where(point => Vector2.DistanceSquared(point, pocket) <= 8.5f * 8.5f &&
                CanStackAt(point, StackTolerance, SplitFormationAt));
            if (!FindStackPair(early, pocket, leftReference, rightReference) &&
                !FindStackPair(points.Where(point => CanStackAt(point, StackTolerance, SplitAfterFlareAt)), pocket, leftReference, rightReference))
                throw new InvalidOperationException("无法为死亡轮回找到两侧的分摊区域。");

            var forward = UnitVector(_stackCastHeading);
            for (var side = 0; side < _stackPositions.Length; side++)
            {
                var point = _stackPositions[side];
                var depth = Vector2.Dot(point - _stackCastOrigin, forward);
                var inward = -Sign(depth) * forward;
                var away = UnitVector(side == 0 ? leftReference - π / 2 : rightReference + π / 2);
                // 沿读条前后轴靠近 Boss，保留横向距离。遇到末段地火时缩短靠近的距离。
                for (var move = Min(StackInwardDistance, Abs(depth)); move > 0; move -= 0.5f)
                {
                    var closer = point + move * inward;
                    if (Vector2.Dot(closer - _stackCastOrigin, away) < StackSideMargin ||
                        !CanStackAt(closer, StackTolerance, SplitAfterFlareAt))
                        continue;

                    point = closer;
                    _stackPositions[side] = point;
                    break;
                }

                var radius = Distance(_stackCastOrigin, point);
                // 分摊点最远距场心 18 米，径向 ±0.85 米、角度 ±2.8° 时，最外角距分摊点不超过 1.24 米。
                _stackAreas[side] = SimPosition.AnnularSector(_stackCastOrigin, radius, _stackCastOrigin.HeadingTo(point), 0.85f, 2.8.Deg());
                if (!CanStackAt(point, StackTolerance, SplitFormationAt))
                {
                    var approach = points.Where(candidate => CanStackAt(candidate, StackApproachTolerance, SplitFormationAt))
                        .OrderBy(candidate => Vector2.DistanceSquared(candidate, point)).First();
                    _stackApproach[side] = SimPosition.Ellipse(approach, StackApproachTolerance);
                }
            }
        }

        private bool CanStackAt(Vector2 point, float tolerance, double from)
            => _remainingFlares.All(line => line.At < from ||
                !_lineArea.IntersectsCircle(point, tolerance + 0.12f, line.Position, line.Heading));

        private bool FindStackPair(IEnumerable<Vector2> points, Vector2 pocket, double leftReference, double rightReference)
        {
            var candidates = points.Select(point => (Point: point, Lateral: SideOffset(point))).ToArray();
            var right = SideChoices(rightReference, -1).ToArray();
            if (right.Length == 0)
                return false;

            var best = float.PositiveInfinity;
            foreach (var left in SideChoices(leftReference, 1))
            {
                if (left.Cost + right[0].Cost >= best)
                    break;

                foreach (var partner in right)
                {
                    var cost = left.Cost + partner.Cost;
                    if (cost >= best)
                        break;
                    if (left.Lateral - partner.Lateral < StackLateralSpacing)
                        continue;

                    best = cost;
                    _stackPositions[0] = left.Point;
                    _stackPositions[1] = partner.Point;
                    break;
                }
            }
            return !float.IsPositiveInfinity(best);

            IEnumerable<(Vector2 Point, float Lateral, float Cost)> SideChoices(double reference, int sign)
            {
                var away = UnitVector(reference - sign * π / 2);
                var preferred = _stackCastOrigin + Polar(StackPreferredRadius, reference - sign * π / 6);
                return candidates.Where(candidate => sign * candidate.Lateral >= StackSideMargin &&
                        Vector2.Dot(candidate.Point - _stackCastOrigin, away) >= StackSideMargin)
                    .Select(candidate => (candidate.Point, candidate.Lateral, Cost: Vector2.DistanceSquared(candidate.Point, preferred) +
                        0.25f * Vector2.DistanceSquared(candidate.Point, pocket)))
                    .OrderBy(candidate => candidate.Cost);
            }
        }

        private float SideOffset(Vector2 point) => Vector2.Dot(point - _stackCastOrigin, _leftOfBoss);

        private PartyMemberSnapshot?[] SelectStackTargets(PartySnapshot snapshot)
        {
            var selfSlot = Self;
            var self = snapshot.Members.Where(member => member.Slot == selfSlot)
                .Select(member => (PartyMemberSnapshot?)member).FirstOrDefault();
            var ownSide = selfSlot & 1;
            // 在对组四米判定内时强制由本人带己方分摊，令串组按实际位置结算。
            var forceSelf = self.HasValue && snapshot.Members.Any(member => (member.Slot & 1) != ownSide &&
                _stackArea.Contains(member.Position, self.Value.Position, 0));
            var targets = new PartyMemberSnapshot?[2];
            for (var side = 0; side < targets.Length; side++)
                targets[side] = forceSelf && side == ownSide ? self : snapshot.Members
                    .Where(member => (!forceSelf || member.Slot != selfSlot) && (SideOffset(member.Position) >= 0 ? 0 : 1) == side)
                    .OrderBy(member => Vector2.DistanceSquared(member.Position, _stackPositions[side]))
                    .Select(member => (PartyMemberSnapshot?)member).FirstOrDefault();
            return targets;
        }

        private void ResolveStacks()
        {
            if (IsSolo)
                SetStackPositions();
            var targets = SelectStackTargets(Scene.Snapshot().Alive());
            for (var side = 0; side < targets.Length; side++)
            {
                var target = targets[side];
                var location = target?.Position ?? _stackPositions[side];
                var heading = (float)_stackCastOrigin.HeadingTo(location);
                var name = $"双分摊第 {side + 1} 组";
                if (!target.HasValue)
                {
                    Scene.Run(PartySnapshot.Empty, new AreaCheck(name, Stacks[side], location)
                        .FromDummy(Scene, position: Center, heading: heading));
                    continue;
                }

                var member = target.Value;
                var expected = IsSolo ? new[] { Self } :
                    Enumerable.Range(0, Scene.Party.Count).Where(slot => (slot & 1) == side).ToArray();
                Scene.Run(new AreaCheck(name, Stacks[side], centerSlot: member.Slot)
                {
                    FailureSeverity = MechanicFailureSeverity.Warning
                }.RequireSlots(expected)
                    .ReportTo(this, member.Slot)
                    .FromDummy(Scene, member.Actor, Center, heading));
            }
        }

        private 地火线[] CalculateLines(Vector2 innerOffset, int firstDir8, int turn)
        {
            var result = new 地火线[2 * LineGroups];
            for (var group = 0; group < LineGroups; group++)
            {
                // 每组朝安全点推进的一侧必为一光一暗，但哪条线向内打光由组内独立抽取。
                var inwardLight = Random.Next(2);
                for (var line = 0; line < 2; line++)
                {
                    var index = 2 * group + line;
                    var dir8 = firstDir8 + turn * index;
                    var normal = PolarDir8(1, dir8);
                    // 正向线到场心的垂距为 3、10、17 米，斜向线为 5.071、15.071 米。
                    var distance = 10 + Vector2.Dot(innerOffset, normal);
                    distance = line == 0 ? (float)Round(distance) : distance + (float)Sqrt(50) - 7;
                    var lightDir8 = line == inwardLight ? dir8 + 4 : dir8;
                    result[index] = new 地火线(Center + normal * distance, normal, (float)lightDir8.Dir8ToRad());
                }
            }

            return result;
        }

        private Vector2 SafePocket(int group, float inset)
        {
            // 两条平行于地火线并向内偏移的直线相交，交点用作假队员走位。
            var first = _lines[2 * group];
            var second = _lines[2 * group + 1];
            var a = Vector2.Dot(first.Position - Center, first.Normal) - inset;
            var b = Vector2.Dot(second.Position - Center, second.Normal) - inset;
            var determinant = first.Normal.X * second.Normal.Y - first.Normal.Y * second.Normal.X;
            return Center + new Vector2(a * second.Normal.Y - b * first.Normal.Y,
                b * first.Normal.X - a * second.Normal.X) / determinant;
        }
    }
}
