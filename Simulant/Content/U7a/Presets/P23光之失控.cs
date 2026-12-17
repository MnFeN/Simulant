using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.StatusDefs;
using Simulant.Content.U7a.Entities;
using Simulant.Content.U7a.Mechanics;
using Simulant.Core.Environment;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Presets
{
    internal enum LightRampantStrategy
    {
        GreyNine,
        Mmw
    }

    internal enum LightRampantAssignment
    {
        // 八人有两名光锤点名，自身全随机时仍保留四分之一的概率。
        [RandomEnum(Hammer, Chain, Chain, Chain)]
        Random,
        Hammer,
        Chain
    }

    [PhaseSelectionOrder(2.3)]
    internal sealed class P23光之失控 : U7aPreset
    {
        private readonly IcePuddles _icePuddles = new IcePuddles();

        public override PhaseData Phase => Scene.P2;
        protected override SimActor PrepareBosses()
            => Scene.PrepareIceMaiden(_initialBossPosition, InitialBossHeading, lightForm: true);

        public override string Name => "P2-3 光之失控";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 26);
        public override string Description =>
            "从镜中奇遇的分散分摊开始，Boss 跳回场中，八方预站位时需站在目标圈上。\n" +
            "光分摊不应主动迎接其他人，所有点名应该均有能力在无冲刺的情况下就位。\n" +
            "无连线两人分开放圈，连线六人踩塔。四人分摊并躲两轮光球，2 层光踩中央塔，再处理放逐和光之波动。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(Strategy), "光之暴走解法", LightRampantStrategy.GreyNine,
                "· 斜向六角星（灰九）\n" +
                "　初始正八方站位，以正北为起点，顺时针为 MT、D4、ST、D2、H2、D1、H1、D3\n" +
                "　六名连线玩家依次踩 C、1、2、4、3、A\n\n" +
                "· 南北向六角星（THD）\n" +
                "　初始斜八方站位，以西偏北为起点，顺时针为 MT、ST、H1、H2、D4、D3、D2、D1\n" +
                "　六名连线玩家依次踩 1、C、2、4、A、3",
                (LightRampantStrategy.GreyNine, "斜向六角星　（MMW / 灰九）"),
                (LightRampantStrategy.Mmw, "南北向六角星（MMW，THD）")),
            Choice(nameof(Assignment), "初始点名", LightRampantAssignment.Random,
                (LightRampantAssignment.Random, "随机"),
                (LightRampantAssignment.Hammer, "放光圈"),
                (LightRampantAssignment.Chain, "连线"))
        };

        private Vector2 _initialBossPosition;
        private Func<int, SimPosition> _initialPartyPositions;

        public LightRampantStrategy Strategy { get; set; }
        public LightRampantAssignment Assignment { get; set; }
        protected override double OpeningLeadIn => 1.19;

        private float InitialBossHeading => (float)_initialBossPosition.HeadingTo(Center);

        // 末轮八道扇形各用一个假人，过量光叠满五层时每名队员再取一个假人引爆。
        public P23光之失控() : base(16)
        {
        }

        protected override void PrepareExercise()
        {
            AssignPositions(Random, Strategy);
            _spread = Random.Next(2) == 0;
            var mirrors = new MirrorLayout(Random, ExerciseDirection.Random, RedMirrorAssignment.RangedLeft);
            _initialBossPosition = Vector2.Lerp(Center, MirrorLayout.MirrorPosition(mirrors.NearRed), 0.6f);
            _initialPartyPositions = mirrors.BanishPositions(强放逐.Partners, _initialBossPosition, 0);
        }

        // 单独练习时没有上一轮的首领状态，取近红镜方向的代表位置，并使用分散的最小间距。
        protected override SimPosition InitialPartyPosition(int slot)
            => ArenaArea(Center, _initialPartyPositions(slot).Midpoint());

        protected override void BeforeMainTimeline()
        {
            ScheduleAtOrNow(-1.19, HoldOpening, "冰巫女仇恨及放逐站位");
            // 先播放冰巫女的回场动作，再于读条前 0.542 秒同步落点。
            ScheduleAtOrNow(-1.182, () => Scene.StartJump(Scene.Shiva, Center, InitialBossHeading), "冰巫女跳回场中");
            ScheduleAtOrNow(-0.542, () => Scene.FinishJump(Scene.Shiva, Center, InitialBossHeading), "冰巫女回场落地");
            ScheduleAtOrNow(-0.238, () => AttackTopEnmity(Actions.AutoAttack_P2), "冰巫女普攻");

            void HoldOpening()
            {
                Scene.SetTankTarget(Scene.Shiva);
                var hold = Math.Max(0, -Now);
                for (var slot = 0; slot < Scene.Party.Count; slot++)
                    if (slot != Self)
                        Scene.Party[slot].SuspendBehavior(hold);
            }
        }

        protected override void OnStop()
        {
            try
            {
                CancelChains();
            }
            finally
            {
                base.OnStop();
            }
        }

        internal const float PositionTolerance = 2;
        internal const float DefaultOpeningRadius = 6;
        internal const float HammerTolerance = 1;
        internal const float StackTolerance = 1;
        private const float OuterTowerRadius = 16;
        private const float ArenaLimit = 19.95f;
        // 半径六米时离线核算的容差，最近的非邻边仍比最长的邻边多约 0.15 米。
        private const float OpeningRadialTolerance = 1.05f;
        private static readonly double OpeningAngularTolerance = 6.2.Deg();
        internal static readonly int[] PartySlots = Enumerable.Range(0, 8).ToArray();
        private static readonly int[] GreyNineInitDir16 = P2SpreadDir8.Select(dir8 => 2 * dir8).ToArray();
        private static readonly int[] MmwInitDir16 = { 3, 1, 15, 13, 5, 7, 9, 11 };
        private static readonly int[] GreyNineChainPrio = { 0, 7, 1, 5, 3, 4, 2, 6 };
        private static readonly int[] MmwChainPrio = { 0, 1, 2, 3, 7, 6, 5, 4 };
        private static readonly int[] GreyNineHammerPrio = { 4, 8, 1, 5, 3, 7, 2, 6 };
        private static readonly int[] MmwHammerPriority = { 4, 6, 8, 7, 2, 1, 3, 5 };
        private static readonly int[] GreyNineTowerOrder = { 5, 1, 3, 0, 4, 2 };
        private static readonly int[] MmwTowerOrder = { 4, 0, 3, 1, 5, 2 };
        private static readonly Vector2[] Trail =
        {
            new Vector2(-8, 0), new Vector2(-5, -6), new Vector2(1.33f, -8),
            new Vector2(7.66f, -10), new Vector2(14, -12)
        };
        private int[] _initialDir16;
        private int[] _chainPriority;
        private int[] _hammerPriority;
        private int[] _towerOrder;
        private readonly int[] _sides = new int[8];
        private int _rotationSteps;

        internal int[] Baits { get; private set; }
        internal int[] Chain { get; private set; }
        internal int[] TowerPlayers { get; private set; }
        internal int[] Weights { get; private set; }
        internal int[] InitialStacks { get; private set; }
        internal int[] CenterPlayers { get; private set; }
        internal int FirstOrbParity { get; private set; }

        internal void AssignPositions(Random random, LightRampantStrategy strategy = LightRampantStrategy.GreyNine)
        {
            var mmw = strategy == LightRampantStrategy.Mmw;
            _initialDir16 = mmw ? MmwInitDir16 : GreyNineInitDir16;
            _rotationSteps = mmw ? 1 : 0;
            _chainPriority = mmw ? MmwChainPrio : GreyNineChainPrio;
            _hammerPriority = mmw ? MmwHammerPriority : GreyNineHammerPrio;
            _towerOrder = mmw ? MmwTowerOrder : GreyNineTowerOrder;
            FirstOrbParity = random.Next(2) ^ _rotationSteps;
        }

        internal (int Slot, int Other, int Previous, int Next)? AssignOpening(PartySnapshot snapshot, Vector2 center,
            Random random, int self, LightRampantAssignment assignment)
        {
            var positions = PartySlots.Select(slot => snapshot.Get(slot).Position).ToArray();
            // 从攻略首位的扇区边界开始按实际角度顺时针排八人，首尾也是相邻的一对。
            var startHeading = (_initialDir16[_chainPriority[0]] + 1).Dir16ToRad();
            var order = PartySlots.OrderBy(slot => Mod(startHeading - center.HeadingTo(positions[slot]), π2)).ToArray();

            var error = FindOpeningError(order, positions);
            if (error.HasValue)
            {
                // 先保留导致纠正的 A → B，再从 B 起每一步选最近的未入环者。等距时沿用原八方顺序。
                var (slot, other, _, _) = error.Value;
                var remaining = order.Where(member => member != slot && member != other).ToList();
                order[0] = slot;
                order[1] = other;
                for (var i = 2; i < order.Length; i++)
                {
                    var previous = positions[order[i - 1]];
                    var next = remaining.OrderBy(member => Vector2.DistanceSquared(previous, positions[member])).First();
                    order[i] = next;
                    remaining.Remove(next);
                }
            }

            // 八人顺序确定后才抽光锤。自身设置只约束是否被抽中，其他名额仍在剩余玩家中随机。
            assignment = assignment.ResolveRandom(random);
            var available = order.Where(slot => slot != self).ToList();
            var baits = new List<int>(2);
            if (assignment == LightRampantAssignment.Hammer)
                baits.Add(self);
            while (baits.Count < 2)
            {
                var index = random.Next(available.Count);
                baits.Add(available[index]);
                available.RemoveAt(index);
            }
            Baits = baits.OrderBy(slot => _hammerPriority[slot]).ToArray();
            Chain = order.Where(slot => !baits.Contains(slot)).ToArray();

            // 实际连线和重负沿重排后的顺序分配，队友踩塔和分组继续按配置的攻略优先级执行。
            var strategyChain = _chainPriority.Except(Baits).ToArray();
            TowerPlayers = _towerOrder.Select(index => strategyChain[index]).ToArray();
            for (var i = 0; i < strategyChain.Length; i++)
                _sides[strategyChain[i]] = ChainSide(i);
            for (var i = 0; i < Baits.Length; i++)
                _sides[Baits[i]] = i ^ 1;
            var weightIndex = random.Next(Chain.Length);
            Weights = new[] { Chain[weightIndex], Chain[(weightIndex + 1) % Chain.Length] }.OrderBy(Side).ToArray();

            InitialStacks = new int[8];
            foreach (var slot in Baits)
                InitialStacks[slot] = random.Next(1, 3);
            var remainingStacks = 6 - InitialStacks.Sum();
            foreach (var slot in Chain.OrderBy(_ => random.Next()).Take(remainingStacks))
                InitialStacks[slot] = 1;
            CenterPlayers = PartySlots.Where(slot => InitialStacks[slot] + (Chain.Contains(slot) ? 1 : 0) == 1).ToArray();
            return error;
        }

        internal int Side(int slot) => _sides[slot];

        private static int ChainSide(int index) => (index & 1) ^ 1;

        internal Vector2 InitialOffset(int slot) => PolarDir16(DefaultOpeningRadius, _initialDir16[slot]);

        internal SimPosition OpeningArea(Vector2 center, int slot, float radius)
        {
            var radial = OpeningRadialTolerance * Math.Min(1, radius / DefaultOpeningRadius);
            return SimPosition.AnnularSector(center, radius, _initialDir16[slot].Dir16ToRad(), radial, OpeningAngularTolerance);
        }

        internal (double Degrees, float Metres)? CheckSelfOpening(Vector2 center, Vector2 position, int slot, float radius)
        {
            var degrees = AngleBetween(_initialDir16[slot].Dir16ToRad(), center.HeadingTo(position)).ToDeg();
            var metres = Distance(center, position) - radius;
            if (degrees > 22.5 || Math.Abs(metres) > PositionTolerance)
                return (degrees, metres);
            return null;
        }

        private static (int Slot, int Other, int Previous, int Next)? FindOpeningError(int[] order, Vector2[] positions)
        {
            for (var i = 0; i < order.Length; i++)
            {
                var slot = order[i];
                var previous = order[(i + order.Length - 1) % order.Length];
                var next = order[(i + 1) % order.Length];
                var origin = positions[slot];
                var other = -1;
                var nearest = float.PositiveInfinity;
                foreach (var member in order)
                {
                    if (member == slot || member == previous || member == next)
                        continue;
                    var distance = Vector2.DistanceSquared(origin, positions[member]);
                    if (distance < nearest)
                    {
                        nearest = distance;
                        other = member;
                    }
                }
                // 与任一八方邻位的距离相比更短就纠正。按角度顺序检查，以首个违规者的最近非邻位为起点。
                var longerEdge = Math.Max(Vector2.DistanceSquared(origin, positions[previous]), Vector2.DistanceSquared(origin, positions[next]));
                if (nearest < longerEdge)
                    return (slot, other, previous, next);
            }
            return null;
        }

        internal static Vector2 TowerOffset(int dir6) => PolarDir6(OuterTowerRadius, dir6);

        private int TowerSide(int tower) => ChainSide(_towerOrder[tower]);

        internal int? StackViaTower(int tower)
        {
            // 放圈轴线两端的远塔先经过分摊同侧的相邻塔。
            if ((tower - _rotationSteps) % 3 != 0)
                return null;

            var adjacent = (tower + 1) % 6;
            return TowerSide(tower) == TowerSide(adjacent) ? adjacent : (tower + 5) % 6;
        }

        internal SimPosition OuterTowerArea(Vector2 center, int tower)
        {
            var heading = tower.Dir6ToRad();
            var stack = StackOffset(TowerSide(tower));
            var turn = Math.Sign(heading.RelAngleTo(stack.Heading()));
            // 沿场心半径 15.5 至 16 米的圆弧，朝分摊方向偏 12°，留 ±1.5° 容差。
            return SimPosition.AnnularSector(center, OuterTowerRadius - 0.25f, heading + turn * 12.Deg(),
                0.25f, 1.5.Deg());
        }

        internal Vector2 Rotate(Vector2 offset) => offset.RotateDir(_rotationSteps, 6);

        internal Vector2 HammerOffset(int side, int wave) => Rotate(Trail[wave] * (side == 0 ? 1 : -1));
        private Vector2 StackOffset(int side) => Rotate(new Vector2(side == 0 ? -18 : 18,
            FirstOrbParity == _rotationSteps ? -3.8f : 3.8f));

        internal SimPosition OrbSafeArea(Vector2 center, int side, bool afterFirst)
        {
            if (!afterFirst)
                return SimPosition.Ellipse(center + StackOffset(side), StackTolerance);

            var lateral = side == 0 ? -1 : 1;
            var south = FirstOrbParity == _rotationSteps;
            var depth = south ? 1 : -1;
            // 以东南侧为模板，在场边与光球的夹角略往内取圆心，向场内开 0–2 米的扇形。
            // 扇形离场心最多约 19.85 米，离第二波光球至少约 11.12 米。
            var origin = center + Rotate(new Vector2(lateral * 19.8f, depth * 1.4f));
            var dir12 = (south ? 6 : 0) - lateral * depth + 2 * _rotationSteps;
            return SimPosition.AnnularSector(origin, 1, dir12.Dir12ToRad(), 1, π / 12);
        }

        private static SimPosition ArenaArea(Vector2 center, Vector2 position)
        {
            const float limit = ArenaLimit - PositionTolerance;
            if (Vector2.DistanceSquared(center, position) > limit * limit)
                position = center + Polar(limit, center.HeadingTo(position));
            return SimPosition.Ellipse(position, PositionTolerance);
        }

        internal static Vector2 PuddleWaypoint(Vector2 start, Vector2 destination,
            IReadOnlyList<(Vector2 Center, float Radius)> circles)
        {
            if (Clear(start, destination, allowExit: true))
                return destination;

            var waypoint = start;
            var bestDistance = float.PositiveInfinity;
            foreach (var circle in circles)
                for (var dir16 = 8; dir16 < 8 + 16; dir16++)
                {
                    Consider(circle.Center + PolarDir16(circle.Radius + 1, dir16));
                    Consider(circle.Center + PolarDir16(circle.Radius + 3, dir16));
                }
            if (bestDistance < float.PositiveInfinity)
                return waypoint;

            // 暂时过不去时先走到圈外，残留消退后再继续。
            var direct = destination - start;
            var distanceLeft = direct.Length();
            if (distanceLeft == 0)
                return start;

            var directionToDestination = direct / distanceLeft;
            foreach (var circle in circles)
            {
                var offset = circle.Center - start;
                var projection = Vector2.Dot(offset, directionToDestination);
                var discriminant = circle.Radius * circle.Radius - offset.LengthSquared() + projection * projection;
                if (discriminant < 0)
                    continue;
                var halfChord = (float)Math.Sqrt(discriminant);
                if (projection + halfChord >= 0)
                    distanceLeft = Math.Min(distanceLeft, projection - halfChord - 0.05f);
            }
            return start + directionToDestination * Math.Max(0, distanceLeft);

            void Consider(Vector2 point)
            {
                var distance = Distance(start, point) + Distance(point, destination);
                if (distance >= bestDistance || point.LengthSquared() > ArenaLimit * ArenaLimit ||
                    !Clear(start, point, allowExit: true) || !Clear(point, destination, allowExit: false))
                    return;
                waypoint = point;
                bestDistance = distance;
            }

            bool Clear(Vector2 from, Vector2 to, bool allowExit)
            {
                var travel = to - from;
                var lengthSquared = travel.LengthSquared();
                foreach (var circle in circles)
                {
                    var offset = from - circle.Center;
                    var radiusSquared = circle.Radius * circle.Radius;
                    var outward = Vector2.Dot(offset, travel);
                    if (allowExit && offset.LengthSquared() < radiusSquared && outward >= 0 &&
                        Vector2.DistanceSquared(to, circle.Center) > radiusSquared)
                        continue;

                    var fraction = lengthSquared > 0 ? Math.Max(0, Math.Min(1, -outward / lengthSquared)) : 0;
                    if ((offset + travel * fraction).LengthSquared() <= radiusSquared)
                        return false;
                }
                return true;
            }
        }

        private const double AssignLightAt = 5.825;
        private const double FirstTowerHit = 16.154;
        private const double PowerfulLightAt = 21.883;
        private const double CenterTowerHit = 30.906;
        private const double CurseAt = 15.797;
        private const double LinksEnd = 24.821;
        // 两套解法共用这个距离阈值判定连线是否拉开。
        private const float ChainBreakDistance = 12;
        // 中央塔后强放逐：A 为 MT/D3，B 为 ST/D4，C 为 H2/D2，D 为 H1/D1。
        private static readonly int[] LightBanishPartners = { 6, 7, 4, 5, 2, 3, 0, 1 };
        private const int HammerRounds = 5;
        private static double HammerAt(int wave) => 12.873 + 1.553 * wave;
        private static double PuddleSpawnAt(int wave) => wave == HammerRounds - 1 ? 19.783 : 13.774 + 1.595 * wave;
        private static double PuddleFadeAt(int wave) => 23.537 + 1.545 * wave;
        private static double PuddleRemovalAt(int wave) => 26.548 + 1.599 * wave;
        private readonly SimActor[] _orbs = new SimActor[6];
        private readonly Dictionary<uint, int> _towerCounts = new Dictionary<uint, int>();
        private bool _spread;
        private bool _chainsVisible;
        private int _chainWorld;
        private float _openingRadius;

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            AddOpening(timeline);
            AddHammersAndOuterTowers(timeline);
            AddStacksAndOrbs(timeline);
            AddCenterTowerAndBanish(timeline);
            AddFinalWaves(timeline);
            timeline.At(44.5, Complete, "光之失控结束");
            return timeline;
        }

        private void AddOpening(SimTimeline timeline)
        {
            foreach (var time in new[] { 7.769, 37.136 })
                timeline.At(time, () => AttackTopEnmity(Actions.AutoAttack_P2), "冰巫女普攻");
            timeline.At(0, () =>
            {
                Scene.Shiva.ActorMove(Scene.Shiva.Pos3D, πf, 90);
                Scene.Shiva.Cast(Actions.光之失控, heading: πf);
                Scene.Shiva.PlayVoice(8205524);
                var radius = Scene.Shiva.Entity.HitboxRadius;
                _openingRadius = radius >= 1.5f && !float.IsInfinity(radius) ? radius : DefaultOpeningRadius;
                MoveAll(slot => OpeningArea(Center, slot, _openingRadius), 4.7, AssignLightAt, urgent: true);
            }, "光之失控读条及语音");
            timeline.At(AssignLightAt, AssignLight, "连线、光之锤、光之重负与初始层数");
            timeline.At(8.045, OpenOuterTowers, "外圈六塔出现");
            timeline.At(8.124, () => Scene.Shiva.PlayTimeline(4581), "冰巫女隐去");
        }

        private void AddHammersAndOuterTowers(SimTimeline timeline)
        {
            for (var i = 0; i < HammerRounds; i++)
            {
                var wave = i;
                timeline.At(HammerAt(wave), () => ResolveHammer(wave), "光锤点名及冰圈落点");
            }
            timeline.At(CurseAt, ActivateCurse, "连线转为无尽光之束缚");
            timeline.At(16.064, () =>
            {
                for (var tower = 0; tower < 6; tower++)
                    Scene.PlayMapEffect(TowerMap(tower), 8, 4);
            }, "关闭六座外圈塔");
            timeline.At(FirstTowerHit, ResolveOuterTowers, "外圈六塔结算");
        }

        private void AddStacksAndOrbs(SimTimeline timeline)
        {
            timeline.At(16.549, () => SpawnOrbs(FirstOrbParity), "第一批三颗光球出现");
            timeline.At(19.353, () =>
            {
                CastOrbs(FirstOrbParity);
                SpawnOrbs(1 - FirstOrbParity);
            }, "第一批光球咏唱，第二批出现");
            timeline.At(PowerfulLightAt, ResolvePowerfulLight, "两组四人光之重负分摊");
            timeline.At(22.398, () => CastOrbs(1 - FirstOrbParity), "第二批光球咏唱");
            timeline.At(24.327, () => ResolveOrbs(FirstOrbParity), "第一批光球爆炸");
            timeline.At(24.51, () => MoveAll(slot => OrbArea(slot, true), 26.8, 27.35, urgent: true), "移动至第二批光球的贴边安全区");
            timeline.At(LinksEnd, CancelChains, "诅咒连线消失");
            timeline.At(PuddleRemovalAt(0), () => DeleteOrbs(FirstOrbParity), "回收第一批光球");
            timeline.At(26.898, () => Scene.Shiva.PlayTimeline(7747), "冰巫女重新出现");
            timeline.At(27.341, () => ResolveOrbs(1 - FirstOrbParity), "第二批光球爆炸");
            timeline.At(27.38, MoveToCenterTower, "按实际层数进中央塔或在外待命");
            timeline.At(PuddleRemovalAt(2), () => DeleteOrbs(1 - FirstOrbParity), "回收第二批光球");
        }

        private void AddCenterTowerAndBanish(SimTimeline timeline)
        {
            timeline.At(22.829, () =>
            {
                Scene.PlayMapEffect(21, 2, 1);
                Scene.PlayMapEffect(22, 1, 4);
                WatchTower(21, Center, 30.824);
            }, "中央四人塔出现");
            timeline.At(30.824, () => Scene.PlayMapEffect(21, 8, 4), "关闭中央塔");
            timeline.At(CenterTowerHit, ResolveCenterTower, "中央四人塔结算");
            const double banishCast = 29.116;
            const double banishHit = banishCast + 强放逐.HitAt;
            timeline.At(banishCast, 强放逐.Build(this, _spread, LightBanishPartners));
            timeline.At(30.97, () => MoveForBanish(banishHit - 0.3, banishHit + 0.2), "移动到放逐站位");
        }

        private void AddFinalWaves(SimTimeline timeline)
        {
            timeline.At(35.0, () => MoveAll(slot => Spot(Center + SpreadOffset(slot), PositionTolerance), 40, 43.3), "八方分散准备光之波动");
            timeline.At(37.13, () => Scene.Shiva.SetTargetable(true), "冰巫女恢复可选中");
            timeline.At(37.223, () => Scene.Shiva.Cast(Actions.光之海啸_读条), "光之波动读条");
            timeline.At(43.119, () => 光之海啸.Resolve(this, Actions.光之海啸_失控扇形, GrantStacks, (Center, PartySlots)), "最后八道光之波动及光层");
            timeline.At(44.5, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    ClearStatus(slot, Statuses.过量光);
            }, "光之失控结束");
        }

        private void AssignLight()
        {
            var snapshot = Scene.Snapshot();
            var error = AssignOpening(snapshot, Center, Random, Self, Assignment);
            _chainsVisible = true;
            _chainWorld = _host.WorldGeneration;
            for (var i = 0; i < Chain.Length; i++)
            {
                var slot = Chain[i];
                Scene.Party[slot].TetherTo(Scene.Party[Chain[(i + 1) % Chain.Length]], 110);
                Status(slot, Statuses.无尽光之锁);
            }
            for (var slot = 0; slot < 8; slot++)
                if (InitialStacks[slot] != 0)
                    Status(slot, Statuses.过量光, (ushort)InitialStacks[slot]);
            foreach (var target in Weights)
                Status(target, Statuses.强光之兆);
            foreach (var slot in Baits)
                Icon(slot, 375);

            var self = Self;
            var deviation = CheckSelfOpening(Center, snapshot.Get(self).Position, self, _openingRadius);
            if (deviation.HasValue)
            {
                var (degrees, metres) = deviation.Value;
                WarnWithEcho(FormattableString.Invariant(
                    $"自身初始站位不准确：\n角度偏差 {degrees:0}°，距目标圈 {metres:0.0} m"));
                MarkWrong(Scene.Party[self]);
            }
            if (error.HasValue)
            {
                // 先发完重排后的头标和连线，再进入现有的两秒失败保留。
                var (slot, other, previous, next) = error.Value;
                var reason = $"{Roles[slot]}与{Roles[other]}的距离小于{Roles[slot]}与八方邻近者{Roles[previous]}和{Roles[next]}的距离";
                WarnWithEcho("初始站位处理错误：\n" + reason);
                throw new SimMechanicFailedException("初始站位处理错误", reason, alreadyReported: true);
            }
            for (var side = 0; side < 2; side++)
                Move(Baits[side], HammerArea(side, 0), 12.2, HammerAt(0), urgent: true);
            Poll(0.15, WatchChains, "检查永恒光连线距离");
        }

        private static uint TowerMap(int tower) => (uint)(9 + (tower + 5) % 6);
        private static Vector2 TowerPosition(int tower) => Center + TowerOffset(tower);

        private void OpenOuterTowers()
        {
            Scene.Shiva.SetTargetable(false);
            for (var tower = 0; tower < 6; tower++)
            {
                var map = TowerMap(tower);
                var center = TowerPosition(tower);
                Scene.PlayMapEffect(map, 2, 1);
                Scene.PlayMapEffect(map + 6, 1, 4);
                Move(TowerPlayers[tower], OuterTowerArea(Center, tower), 10.7, FirstTowerHit);
                WatchTower(map, center, 16.064);
            }
        }

        private void WatchTower(uint map, Vector2 position, double until)
        {
            var area = Actions.侵蚀光.Area;
            Poll(0.12, UpdateCount, "刷新塔内人数");

            bool UpdateCount()
            {
                if (Now >= until)
                    return false;
                var count = Math.Min(4, Scene.Snapshot().InArea(area, position).Count);
                if (_towerCounts.TryGetValue(map, out var previous) ? count != previous : count > 0)
                {
                    var low = count == 0 ? 1 : 1 << (count * 2 + 2);
                    Scene.PlayMapEffect(map, (ushort)(low * 2), (ushort)low);
                }
                _towerCounts[map] = count;
                return true;
            }
        }

        private void ResolveHammer(int wave)
        {
            var snapshot = Scene.Snapshot();
            var name = $"第 {wave + 1} 轮光锤引导";
            Scene.Run(snapshot, Baits.Select(Hammer));
            for (var side = 0; side < 2; side++)
            {
                var last = wave == HammerRounds - 1;
                var position = last ? OrbArea(Baits[side], false) : HammerArea(side, wave + 1);
                var next = last ? PowerfulLightAt : HammerAt(wave + 1);
                Move(Baits[side], position, next - 0.1, last ? 24.49 : next, urgent: true);
            }

            AreaCheck Hammer(int slot, int side)
            {
                var position = snapshot.Get(slot).Position;
                var check = new AreaCheck(name, Actions.光流侵蚀, position)
                {
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    // 两个圈半径相同，只需从一侧检查两名放圈者是否互相命中。
                    Rule = members => side == 0 && members.Any(member => member.Slot == Baits[1])
                        ? "两名光锤点名玩家站得过近，互相吃到了对方的圈。" : null,
                    Failed = result => Report(MechanicError.Rule(name, Baits, result.Reason), result)
                }.From(Scene.NextDummy(position), Scene.Party[slot], 0);
                check.Visual += _ => _icePuddles.Add(this, wave * 2 + side, position,
                    PuddleSpawnAt(wave), PuddleFadeAt(wave), PuddleRemovalAt(wave));
                return check;
            }
        }

        private void ActivateCurse()
        {
            if (!_chainsVisible)
                return;
            for (var i = 0; i < Chain.Length; i++)
            {
                var slot = Chain[i];
                ClearStatus(slot, Statuses.无尽光之锁);
                Status(slot, Statuses.无尽光之束缚);
                Scene.Party[slot].TetherTo(Scene.Party[Chain[(i + 1) % Chain.Length]], 111);
            }
        }

        private bool WatchChains()
        {
            if (Now >= LinksEnd || !_chainsVisible)
                return false;
            var snapshot = Scene.Snapshot();
            for (var i = 0; i < Chain.Length; i++)
            {
                var first = Chain[i];
                var second = Chain[(i + 1) % Chain.Length];
                var dead = Scene.Party[first].Entity.HP == 0 || Scene.Party[second].Entity.HP == 0;
                if (!dead && (Now < CurseAt || Vector2.DistanceSquared(snapshot.Get(first).Position, snapshot.Get(second).Position)
                    >= ChainBreakDistance * ChainBreakDistance))
                    continue;
                var point = snapshot.Get(first).Position;
                ApplyDamageDown(Scene.NextDummy(point).ExecuteAt(Actions.光之束缚, Scene.Ground(point), snapshot: snapshot));
                CancelChains();
                Report(MechanicError.Rule("无尽光连线", new[] { first, second },
                    dead ? "连线玩家倒下，触发光之束缚。" : "两名相连玩家距离过近，触发光之束缚。"));
                return false;
            }
            return true;
        }

        internal void CancelChains()
        {
            if (!_chainsVisible || _chainWorld != _host.WorldGeneration)
                return;
            foreach (var slot in Chain)
            {
                if (Scene.Party[slot].IsActive)
                    Scene.Party[slot].CancelTether();
                ClearStatus(slot, Statuses.无尽光之锁);
                ClearStatus(slot, Statuses.无尽光之束缚);
            }
            _chainsVisible = false;
        }

        private void ResolveOuterTowers()
        {
            Scene.Run(Enumerable.Range(0, 6).Select(tower =>
                ResolveTower(TowerPosition(tower), new[] { TowerPlayers[tower] })));
            var hitAt = Origin + PowerfulLightAt;
            for (var tower = 0; tower < 6; tower++)
            {
                var slot = TowerPlayers[tower];
                if (slot == Self)
                    continue;
                var destination = OrbArea(slot, false);
                var via = StackViaTower(tower);
                if (via.HasValue)
                    Scene.Party[slot].MoveForMechanic(destination, new[] { TowerPosition(via.Value) }, hitAt, hitAt + 0.04);
                else
                    Move(slot, destination, PowerfulLightAt, PowerfulLightAt + 0.04, urgent: true);
            }
        }

        private AreaCheck ResolveTower(Vector2 center, int[] expected)
        {
            var name = expected.Length == 1 ? "外圈光塔" : "中央四人塔";
            var helper = Scene.NextDummy(center);
            var point = Scene.Ground(center);
            var tower = AssignedArea(name, Actions.侵蚀光, center, expected).AtGround(helper, point);
            tower.Visual += ResolveLight;
            return tower;

            void ResolveLight(CheckResult result)
            {
                if (result.Participants.Count < expected.Length)
                    ApplyDamageDown(helper.ExecuteAt(Actions.曝露光, point, snapshot: result.Snapshot));
                GrantStacks(result, helper);
            }
        }

        private void GrantStacks(CheckResult result, SimActor source)
        {
            foreach (var player in result.Participants)
            {
                if (player.Actor.StatusStacks(Statuses.过量光) >= 5)
                    continue;
                if (player.Actor.AdjustStatusStacks(Statuses.过量光, 1, source) == 5)
                    ResolveLightsteep(player, source);
            }
        }

        private void ResolveLightsteep(PartyMemberSnapshot player, SimActor source)
        {
            var result = Scene.NextDummy(player.Position).Execute(Actions.过量光, player.Actor, 0);
            ApplyDamageDown(result, source);
            Report(MechanicError.Rule("过量光", new[] { player.Slot }, "过量光叠到五层，以该玩家为中心爆炸。"));
        }

        private SimPosition HammerArea(int side, int wave)
            => Spot(Center + HammerOffset(side, wave), HammerTolerance);

        private SimPosition OrbArea(int slot, bool afterFirst) => OrbSafeArea(Center, Side(slot), afterFirst);

        private void ResolvePowerfulLight()
        {
            var snapshot = Scene.Snapshot();
            Scene.Run(snapshot, Weights.Select(Stack));

            AreaCheck Stack(int slot)
            {
                var side = Side(slot);
                var position = snapshot.Get(slot).Position;
                var expected = Enumerable.Range(0, 8).Where(player => Side(player) == side).ToArray();
                var helper = Scene.NextDummy(position);
                var check = AssignedArea("光之重负四人分摊", Actions.光爆, position, expected)
                    .From(helper, Scene.Party[slot], 0);
                check.Visual += ResolveWeight;
                return check;

                void ResolveWeight(CheckResult result)
                {
                    死亡刻印.ApplyIfUnderfilled(result, 4, Scene.Shiva);
                    ClearStatus(slot, Statuses.强光之兆);
                    GrantStacks(result, helper);
                }
            }
        }

        private void SpawnOrbs(int parity)
        {
            for (var tower = parity; tower < 6; tower += 2)
            {
                var index = tower;
                var point = TowerPosition(index);
                Scene.SpawnMechanicActor(17826, 9318, 4355, 0xA55BFA, point, 0, actor => _orbs[index] = actor, visibleInEnemyList: true);
            }
        }

        private void CastOrbs(int parity)
        {
            for (var tower = parity; tower < 6; tower += 2)
                _orbs[tower].BeginCast(Actions.爆炸_光球);
        }

        private void ResolveOrbs(int parity)
        {
            var hits = new List<AreaCheck>();
            for (var tower = parity; tower < 6; tower += 2)
                hits.Add(AvoidArea("光球爆炸", Actions.爆炸_光球, TowerPosition(tower), 0, MechanicFailureSeverity.Warning)
                    .From(_orbs[tower], heading: 0));
            Scene.Run(hits);
        }

        private void DeleteOrbs(int parity)
        {
            for (var tower = parity; tower < 6; tower += 2)
                _orbs[tower].Despawn();
        }

        private void MoveToCenterTower()
        {
            foreach (var slot in PartySlots)
            {
                var offset = Scene.Party[slot].StatusStacks(Statuses.过量光) == 2
                    ? SpreadOffset(slot) * 0.17f
                    : new Vector2(Side(slot) == 0 ? -6.2f : 6.2f, (slot % 4 - 1.5f) * 0.8f);
                var position = Spot(Center + Rotate(offset), PositionTolerance);
                MoveAvoidingPuddles(slot, position, CenterTowerHit + 0.04);
            }
        }

        private void MoveAvoidingPuddles(int slot, SimPosition area, double until)
        {
            if (slot == Self || !Scene.Party[slot].IsActive || until <= Now)
                return;

            var actor = Scene.Party[slot];
            var destination = area.Sample(Random) - Center;
            actor.FollowForMechanic(NextWaypoint, Origin + until);

            SimPosition NextWaypoint()
            {
                var now = Now;
                var circles = _icePuddles.Active(now)
                    .Select(position => (position - Center, IcePuddles.Radius + 0.15f)).ToArray();

                return Center + PuddleWaypoint(actor.Pos - Center, destination, circles);
            }
        }

        private static Vector2 SpreadOffset(int slot) => PolarDir8(9.5f, P2SpreadDir8[slot]);

        private void MoveForBanish(double arrive, double hold) => MoveAll(BanishArea, arrive, hold, urgent: true);

        private SimPosition BanishArea(int slot)
        {
            var target = _spread || slot < 4 ? slot : LightBanishPartners[slot];
            // 八人各有两米浮动，分散的相邻取样区域之间仍须留够五米。
            return Spot(Center + PolarDir8(_spread ? 12 : 8, P2SpreadDir8[target]), PositionTolerance);
        }

        private void ResolveCenterTower() => Scene.Run(ResolveTower(Center, CenterPlayers));
    }
}
