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
        protected override void PrepareBosses(Action<SimActor> ready)
            => Eden.PrepareIceMaiden(_initialBossPosition, InitialBossHeading, lightForm: true, ready: ready);

        public override string Name => "P2-3 光之失控";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 26);
        public override string Description =>
            "从镜中奇遇的分散分摊开始，Boss 跳回场中，八方预站位时需站在目标圈上。\n" +
            "光分摊不应主动迎接其他人，所有点名应该均有能力在无冲刺的情况下就位。\n" +
            "无连线两人分开放圈，连线六人踩塔。四人分摊并躲两轮光球，2 层光踩中央塔，再处理放逐和光之波动。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            U7aExerciseOptions.Player(),
            new ComboBoxOption<LightRampantStrategy>(nameof(Strategy), "光之暴走解法",
                LightRampantStrategy.GreyNine, new Map<LightRampantStrategy>
                {
                    [LightRampantStrategy.GreyNine] = "斜向六角星　（MMW / 灰九）",
                    [LightRampantStrategy.Mmw] = "南北向六角星（MMW，THD）"
                }, hint:
                    "· 斜向六角星（灰九）\n" +
                    "　初始正八方站位，以正北为起点，顺时针为 MT、D4、ST、D2、H2、D1、H1、D3\n" +
                    "　六名连线玩家依次踩 C、1、2、4、3、A\n\n" +
                    "· 南北向六角星（THD）\n" +
                    "　初始斜八方站位，以西偏北为起点，顺时针为 MT、ST、H1、H2、D4、D3、D2、D1\n" +
                    "　六名连线玩家依次踩 1、C、2、4、A、3"),
            new ComboBoxOption<LightRampantAssignment>(nameof(Assignment), "初始点名",
                LightRampantAssignment.Random, new Map<LightRampantAssignment>
                {
                    [LightRampantAssignment.Random] = "随机",
                    [LightRampantAssignment.Hammer] = "放光圈",
                    [LightRampantAssignment.Chain] = "连线"
                })
        };

        private Vector2 _initialBossPosition;
        private Func<int, SimPosition> _initialPartyPositions;

        [SimOption] public LightRampantStrategy Strategy { get; set; }
        [SimOption] public LightRampantAssignment Assignment { get; set; }
        protected override double OpeningLeadIn => 1.19;

        private float InitialBossHeading => Heading(Center - _initialBossPosition);

        public P23光之失控() : base(8, 9707)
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

        protected override void SchedulePrelude()
        {
            BeforeOpening(-1.19, () =>
            {
                Eden.SetTankTarget(Shiva);
                var hold = Math.Max(0, -Now);
                for (var slot = 0; slot < Eden.Party.Count; slot++)
                    if (slot != Self)
                        Eden.Party[slot].SuspendBehavior(hold);
            }, "冰巫女仇恨及放逐站位");
            // CN7.58 回放中先播放回场技能，再在读条前 0.542 秒同步跳跃落点。
            BeforeOpening(-1.182, () => IceMaidenActions.StartJump(Shiva, Center, InitialBossHeading), "冰巫女跳回场中");
            BeforeOpening(-0.542, () => IceMaidenActions.FinishJump(Shiva, Center, InitialBossHeading), "冰巫女回场落地");
            BeforeOpening(-0.238, () => AttackTopEnmity(ActionId.攻撃_冰巫女), "冰巫女普攻");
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
        internal const float PuddleRadius = 6;
        private const float OuterTowerRadius = 16;
        private const float ArenaLimit = 19.95f;
        // 半径六米时离线核算的容差，最近的非邻边仍比最长的邻边多约 0.15 米。
        private const float OpeningRadialTolerance = 1.05f;
        private const double OpeningAngularTolerance = 6.2 * Math.PI / 180;
        internal static readonly int[] PartySlots = Enumerable.Range(0, 8).ToArray();
        private static readonly int[] GreyNineInitDir16 = PartySlots.Select(slot => 2 * (int)U7aPartyPositions.EightWayDirection(slot)).ToArray();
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
        private int[] _initialDirections;
        private int[] _chainPriority;
        private int[] _hammerPriority;
        private int[] _towerOrder;
        private readonly int[] _sides = new int[8];
        private int _rotationSteps;
        private Matrix3x2 _rotation;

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
            _initialDirections = mmw ? MmwInitDir16 : GreyNineInitDir16;
            _rotationSteps = mmw ? 1 : 0;
            _rotation = Matrix3x2.CreateRotation(-_rotationSteps * (float)Math.PI / 3);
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
            var startHeading = Math.PI + (_initialDirections[_chainPriority[0]] + 1) * Math.PI / 8;
            var order = PartySlots.OrderBy(slot =>
            {
                var offset = positions[slot] - center;
                return (startHeading - Math.Atan2(offset.X, offset.Y) + 2 * Math.PI) % (2 * Math.PI);
            }).ToArray();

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

        private double OpeningHeading(int slot) => Math.PI + _initialDirections[slot] * Math.PI / 8;

        internal Vector2 InitialOffset(int slot) => Direction(OpeningHeading(slot)) * DefaultOpeningRadius;

        internal SimPosition OpeningArea(Vector2 center, int slot, float radius)
        {
            var radial = OpeningRadialTolerance * Math.Min(1, radius / DefaultOpeningRadius);
            return SimPosition.AnnularSector(center, radius, OpeningHeading(slot), radial, OpeningAngularTolerance);
        }

        internal (double Degrees, float Metres)? CheckSelfOpening(Vector2 center, Vector2 position, int slot, float radius)
        {
            var offset = position - center;
            var degrees = Math.Abs(Math.IEEERemainder(Math.Atan2(offset.X, offset.Y) - OpeningHeading(slot), 2 * Math.PI)) * 180 / Math.PI;
            var metres = offset.Length() - radius;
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

        private static double TowerHeading(int index) => Math.PI + index * Math.PI / 3;

        internal static Vector2 TowerOffset(int index) => Direction(TowerHeading(index)) * OuterTowerRadius;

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
            var heading = TowerHeading(tower);
            var stack = StackOffset(TowerSide(tower));
            var turn = Math.Sign(Math.IEEERemainder(Math.Atan2(stack.X, stack.Y) - heading, 2 * Math.PI));
            // 沿场心半径 15.5 至 16 米的圆弧，朝分摊方向偏 12°，留 ±1.5° 容差。
            return SimPosition.AnnularSector(center, OuterTowerRadius - 0.25f, heading + turn * 12 * Math.PI / 180,
                0.25f, 1.5 * Math.PI / 180);
        }

        internal Vector2 Rotate(Vector2 offset) => Vector2.Transform(offset, _rotation);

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
            var heading = (south ? 0 : Math.PI) - lateral * depth * Math.PI / 6 + _rotationSteps * Math.PI / 3;
            return SimPosition.AnnularSector(origin, 1, heading, 1, Math.PI / 12);
        }

        internal static SimPosition ArenaArea(Vector2 center, Vector2 position, float tolerance = PositionTolerance)
        {
            var offset = position - center;
            var limit = ArenaLimit - tolerance;
            if (offset.LengthSquared() > limit * limit)
                position = center + Vector2.Normalize(offset) * limit;
            return SimPosition.Ellipse(position, tolerance);
        }

        internal static Vector2 PuddleWaypoint(Vector2 start, Vector2 destination,
            IReadOnlyList<(Vector2 Center, float Radius)> circles)
        {
            if (Clear(start, destination, allowExit: true))
                return destination;

            var waypoint = start;
            var bestDistance = float.PositiveInfinity;
            foreach (var circle in circles)
                for (var direction = 0; direction < 16; direction++)
                {
                    var heading = Direction(direction * Math.PI / 8);
                    Consider(circle.Center + heading * (circle.Radius + 1));
                    Consider(circle.Center + heading * (circle.Radius + 3));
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
                var distance = Vector2.Distance(start, point) + Vector2.Distance(point, destination);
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
        // 实战包没有距离字段；两套解法的近身错误按此距离判定。
        private const float ChainBreakDistance = 12;
        // 中央塔后强放逐：A 为 MT/D3，B 为 ST/D4，C 为 H2/D2，D 为 H1/D1。
        private static readonly int[] LightBanishPartners = { 6, 7, 4, 5, 2, 3, 0, 1 };
        private const int HammerRounds = 5;
        private static double HammerAt(int wave) => 12.873 + 1.553 * wave;
        private static double PuddleSpawnAt(int wave) => wave == HammerRounds - 1 ? 19.783 : 13.774 + 1.595 * wave;
        private static double PuddleFadeAt(int wave) => 23.537 + 1.545 * wave;
        private static double PuddleRemovalAt(int wave) => 26.548 + 1.599 * wave;
        private static readonly ActionArea TowerArea = ActionArea.Circle(4);
        private readonly SimActor[] _orbs = new SimActor[6];
        private readonly int[] _stacks = new int[8];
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
                timeline.At(time, () => AttackTopEnmity(ActionId.攻撃_冰巫女), "冰巫女普攻");
            timeline.At(0, () =>
            {
                Shiva.ActorMove(Shiva.Pos3D, (float)Math.PI, 90);
                CastFrom(Shiva, ActionId.光之失控, 4.7f, (float)Math.PI);
                Voice(Shiva, 8205524);
                var radius = Shiva.Entity.HitboxRadius;
                _openingRadius = radius >= 1.5f && !float.IsInfinity(radius) ? radius : DefaultOpeningRadius;
                MoveAll(slot => OpeningArea(Center, slot, _openingRadius), 4.7, AssignLightAt, urgent: true);
            }, "光之失控读条及语音");
            timeline.At(4.971, () => Shiva.ExecuteActionEffect(ActionId.光之失控, Shiva, null, Eden.Party, 8, 3.1f), "光之失控全屏伤害");
            timeline.At(AssignLightAt, AssignLight, "连线、光之锤、光之重负与初始层数");
            timeline.At(8.045, OpenOuterTowers, "外圈六塔出现");
            timeline.At(8.124, () => Play(Shiva, 4581), "冰巫女隐去");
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
                    Map(TowerMap(tower), 8, 4);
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
            timeline.At(26.898, () => Play(Shiva, 7747), "冰巫女重新出现");
            timeline.At(27.341, () => ResolveOrbs(1 - FirstOrbParity), "第二批光球爆炸");
            timeline.At(27.38, MoveToCenterTower, "按实际层数进中央塔或在外待命");
            timeline.At(PuddleRemovalAt(2), () => DeleteOrbs(1 - FirstOrbParity), "回收第二批光球");
        }

        private void AddCenterTowerAndBanish(SimTimeline timeline)
        {
            timeline.At(22.829, () =>
            {
                Map(21, 2, 1);
                Map(22, 1, 4);
                WatchTower(21, Center, 30.824);
            }, "中央四人塔出现");
            timeline.At(30.824, () => Map(21, 8, 4), "关闭中央塔");
            timeline.At(CenterTowerHit, ResolveCenterTower, "中央四人塔结算");
            强放逐.Add(timeline, this, _spread, castAt: 29.116, effectAt: 34.093, circlesAt: 34.154,
                move: MoveForBanish, moveAt: 30.97, partners: LightBanishPartners);
        }

        private void AddFinalWaves(SimTimeline timeline)
        {
            timeline.At(35.0, () => MoveAll(slot => Spot(Center + BanishOffset(slot, true), PositionTolerance), 40, 43.3), "八方分散准备光之波动");
            timeline.At(37.13, () => Shiva.SetTargetable(true), "冰巫女恢复可选中");
            timeline.At(37.223, () => CastFrom(Shiva, ActionId.光之海啸_读条, 4.7f), "光之波动读条");
            timeline.At(42.208, () => Shiva.ExecuteActionEffect(ActionId.光之海啸_读条, Shiva, null, null, 1, 3.1f), "光之海啸读条结算");
            timeline.At(43.119, () =>
                Run(光之海啸.Cones(this, PartySnapshot.Capture(Eden.Party), Center, 0, PartySlots, ActionId.光之海啸_失控扇形, GrantStacks)),
                "最后八道光之波动及光层");
            timeline.At(44.5, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    ClearStatus(slot, StatusId.过量光);
            }, "光之失控结束");
        }

        private void AssignLight()
        {
            var snapshot = PartySnapshot.Capture(Eden.Party);
            var error = AssignOpening(snapshot, Center, Random, Self, Assignment);
            Array.Copy(InitialStacks, _stacks, _stacks.Length);
            _chainsVisible = true;
            _chainWorld = _host.WorldGeneration;
            for (var i = 0; i < Chain.Length; i++)
            {
                var slot = Chain[i];
                Eden.Party[slot].TetherTo(Eden.Party[Chain[(i + 1) % Chain.Length]], 110);
                Status(slot, StatusId.无尽光之锁, 10);
            }
            for (var slot = 0; slot < 8; slot++)
                if (_stacks[slot] != 0)
                    Status(slot, StatusId.过量光, 36, (ushort)_stacks[slot]);
            foreach (var target in Weights)
                Status(target, StatusId.强光之兆, 16);
            foreach (var slot in Baits)
                Icon(slot, 375);

            var self = Self;
            var deviation = CheckSelfOpening(Center, snapshot.Get(self).Position, self, _openingRadius);
            if (deviation.HasValue)
            {
                var (degrees, metres) = deviation.Value;
                SendOpeningMessage(FormattableString.Invariant(
                    $"自身初始站位不准确：\n角度偏差 {degrees:0}°，距目标圈 {metres:0.0} m"));
                MarkOffender(self);
            }
            if (error.HasValue)
            {
                // 先发完重排后的头标和连线，再进入现有的两秒失败保留。
                var (slot, other, previous, next) = error.Value;
                var reason = $"{Roles[slot]}与{Roles[other]}的距离小于{Roles[slot]}与八方邻近者{Roles[previous]}和{Roles[next]}的距离";
                SendOpeningMessage("初始站位处理错误：\n" + reason);
                throw new SimMechanicFailedException("初始站位处理错误", reason, alreadyReported: true);
            }
            for (var side = 0; side < 2; side++)
                Move(Baits[side], HammerArea(side, 0), 12.2, HammerAt(0), urgent: true);
            WatchChains();
        }

        private void SendOpeningMessage(string message)
        {
            _host.LogWarning(message);
            try
            {
                GameChat.SendEcho(message, playSound: true);
            }
            catch (Exception error)
            {
                _host.LogWarning("初始站位的聊天提示发送失败：" + error.Message);
            }
        }

        private static uint TowerMap(int tower) => (uint)(9 + (tower + 5) % 6);
        private static Vector2 TowerPosition(int tower) => Center + TowerOffset(tower);

        private void OpenOuterTowers()
        {
            Shiva.SetTargetable(false);
            for (var tower = 0; tower < 6; tower++)
            {
                var map = TowerMap(tower);
                var center = TowerPosition(tower);
                Map(map, 2, 1);
                Map(map + 6, 1, 4);
                Move(TowerPlayers[tower], OuterTowerArea(Center, tower), 10.7, FirstTowerHit);
                WatchTower(map, center, 16.064);
            }
        }

        private void WatchTower(uint map, Vector2 position, double until)
        {
            if (Now >= until)
                return;
            var count = Math.Min(4, PartySnapshot.Capture(Eden.Party).InArea(TowerArea, position).Count);
            if (_towerCounts.TryGetValue(map, out var previous) ? count != previous : count > 0)
            {
                var low = count == 0 ? 1 : 1 << (count * 2 + 2);
                Map(map, (ushort)(low * 2), (ushort)low);
            }
            _towerCounts[map] = count;
            Scheduler.ScheduleAfter(0.12, () => WatchTower(map, position, until), "刷新塔内人数");
        }

        private void ResolveHammer(int wave)
        {
            var snapshot = PartySnapshot.Capture(Eden.Party);
            var name = $"第 {wave + 1} 轮光锤引导";
            var area = ActionArea.Circle(PuddleRadius);
            Run(Baits.Select((slot, side) =>
            {
                var position = snapshot.Get(slot).Position;
                return new AreaMechanic(name, area, position)
                {
                    LockedSnapshot = snapshot,
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    // 两个圈半径相同，只需从一侧检查两名放圈者是否互相命中。
                    Check = members => side == 0 && members.Any(member => member.Slot == Baits[1])
                        ? "两名光锤点名玩家站得过近，互相吃到了对方的圈。" : null,
                    Failed = result => Report(MechanicError.Rule(name, Baits, result.Reason), result),
                    Visual = result =>
                    {
                        var helper = Helper(side + 6, position);
                        helper.ExecuteActionEffect(ActionId.光流侵蚀, Eden.Party[slot], 0, result.HitActors, 8, 1.6f);
                        Vulnerability(result, helper, 0.956f);
                        _icePuddles.Add(this, wave * 2 + side, position, PuddleRadius,
                            PuddleSpawnAt(wave), PuddleFadeAt(wave), PuddleRemovalAt(wave));
                    }
                };
            }));
            for (var side = 0; side < 2; side++)
            {
                var last = wave == HammerRounds - 1;
                var position = last ? OrbArea(Baits[side], false) : HammerArea(side, wave + 1);
                var next = last ? PowerfulLightAt : HammerAt(wave + 1);
                Move(Baits[side], position, next - 0.1, last ? 24.49 : next, urgent: true);
            }
        }

        private void ActivateCurse()
        {
            if (!_chainsVisible)
                return;
            for (var i = 0; i < Chain.Length; i++)
            {
                var slot = Chain[i];
                ClearStatus(slot, StatusId.无尽光之锁);
                Status(slot, StatusId.无尽光之束缚, 9);
                Eden.Party[slot].TetherTo(Eden.Party[Chain[(i + 1) % Chain.Length]], 111);
            }
        }

        private void WatchChains()
        {
            if (Now >= LinksEnd || !_chainsVisible)
                return;
            var snapshot = PartySnapshot.Capture(Eden.Party);
            for (var i = 0; i < Chain.Length; i++)
            {
                var first = Chain[i];
                var second = Chain[(i + 1) % Chain.Length];
                var dead = Eden.Party[first].Entity.HP == 0 || Eden.Party[second].Entity.HP == 0;
                if (!dead && (Now < CurseAt || Vector2.DistanceSquared(snapshot.Get(first).Position, snapshot.Get(second).Position)
                    >= ChainBreakDistance * ChainBreakDistance))
                    continue;
                GroundEffect(6, ActionId.光之束缚, snapshot.Get(first).Position, Eden.Party);
                ApplyDamageDown(PartySlots, Helpers[6]);
                CancelChains();
                Report(MechanicError.Rule("无尽光连线", new[] { first, second },
                    dead ? "连线玩家倒下，触发光之束缚。" : "两名相连玩家距离过近，触发光之束缚。"));
                return;
            }
            Scheduler.ScheduleAfter(0.15, WatchChains, "检查永恒光连线距离");
        }

        internal void CancelChains()
        {
            if (!_chainsVisible || _chainWorld != _host.WorldGeneration)
                return;
            foreach (var slot in Chain)
            {
                if (Eden.Party[slot].IsActive)
                    Eden.Party[slot].CancelTether();
                ClearStatus(slot, StatusId.无尽光之锁);
                ClearStatus(slot, StatusId.无尽光之束缚);
            }
            _chainsVisible = false;
        }

        private void ResolveOuterTowers()
        {
            Run(Enumerable.Range(0, 6).Select(tower =>
                ResolveTower(tower, TowerPosition(tower), new[] { TowerPlayers[tower] })));
            var hitAt = Origin + PowerfulLightAt;
            for (var tower = 0; tower < 6; tower++)
            {
                var slot = TowerPlayers[tower];
                if (slot == Self)
                    continue;
                var destination = OrbArea(slot, false);
                var via = StackViaTower(tower);
                if (via.HasValue)
                    Eden.Party[slot].MoveForMechanic(destination, new[] { TowerPosition(via.Value) }, hitAt, hitAt + 0.04);
                else
                    Move(slot, destination, PowerfulLightAt, PowerfulLightAt + 0.04, urgent: true);
            }
        }

        private AreaMechanic ResolveTower(int helperIndex, Vector2 center, int[] expected)
            => HitArea(expected.Length == 1 ? "外圈光塔" : "中央四人塔", TowerArea, center, 0, result =>
            {
                GroundEffect(helperIndex, ActionId.侵蚀光, center, result.HitActors);
                if (result.Participants.Count < expected.Length)
                {
                    GroundEffect(helperIndex, ActionId.曝露光, center, Eden.Party);
                    ApplyDamageDown(PartySlots, Helpers[helperIndex]);
                }
                GrantStacks(result, Helpers[helperIndex]);
            }, expected);

        private void GrantStacks(MechanicResult result, SimActor source)
        {
            foreach (var player in result.Participants)
            {
                if (_stacks[player.Slot] >= 5)
                    continue;
                var stacks = ++_stacks[player.Slot];
                RefreshStatus(player.Slot, StatusId.过量光, 36, source, (ushort)stacks);
                if (stacks == 5)
                    ResolveLightsteep(player, source);
            }
        }

        private void ResolveLightsteep(PartyMemberSnapshot player, SimActor source)
        {
            var snapshot = PartySnapshot.Capture(Eden.Party);
            var hits = snapshot.InArea(ActionArea.FromAction(ActionId.过量光), player.Position);
            // 在层数增加的同刻将辅助施法者移到玩家脚下，随后以该玩家为主目标结算。
            Eden.Dummy(new Vector3(player.Position, 0), 0, actor =>
            {
                actor.ExecuteActionEffect(ActionId.过量光, player.Actor, 0, hits.Select(hit => hit.Actor), 8, 2.1f);
                Scheduler.ScheduleAfter(2.1, () => Eden.EntityManager.Delete(actor), "回收过量光辅助施法者");
            }, HelperNameId);
            ApplyDamageDown(hits.Select(hit => hit.Slot), source);
            Report(MechanicError.Rule("过量光", new[] { player.Slot }, "过量光叠到五层，以该玩家为中心爆炸。"));
        }

        private SimPosition HammerArea(int side, int wave)
            => Spot(Center + HammerOffset(side, wave), HammerTolerance);

        private SimPosition OrbArea(int slot, bool afterFirst) => OrbSafeArea(Center, Side(slot), afterFirst);

        private void ResolvePowerfulLight()
        {
            var snapshot = PartySnapshot.Capture(Eden.Party);
            Run(Weights.Select(slot =>
            {
                var side = Side(slot);
                var position = snapshot.Get(slot).Position;
                var expected = Enumerable.Range(0, 8).Where(player => Side(player) == side).ToArray();
                var mechanic = HitArea("光之重负四人分摊", ActionArea.Circle(5), position, 0, result =>
                {
                    var helper = Helper(side + 6, position);
                    helper.ExecuteActionEffect(ActionId.光爆, Eden.Party[slot], 0, result.HitActors, 8, 2.1f);
                    死亡刻印.ApplyIfUnderfilled(result, 4, Shiva);
                    ClearStatus(slot, StatusId.强光之兆);
                    GrantStacks(result, helper);
                }, expected);
                mechanic.LockedSnapshot = snapshot;
                return (SimMechanic)mechanic;
            }));
        }

        private void SpawnOrbs(int parity)
        {
            for (var tower = parity; tower < 6; tower += 2)
            {
                var index = tower;
                var point = TowerPosition(index);
                SpawnMechanicActor(17826, 9318, 4355, 0xA55BFA, point, 0, actor => _orbs[index] = actor, visibleInEnemyList: true);
            }
        }

        private void CastOrbs(int parity)
        {
            for (var tower = parity; tower < 6; tower += 2)
                CastFrom(_orbs[tower], ActionId.爆炸_光球, 4.7f);
        }

        private void ResolveOrbs(int parity)
        {
            Run(Enumerable.Range(0, 6).Where(tower => tower % 2 == parity).Select(tower =>
            {
                var orb = _orbs[tower];
                return HitArea("光球爆炸", ActionArea.Circle(11), TowerPosition(tower), 0, result =>
                    orb.ExecuteActionEffect(ActionId.爆炸_光球, orb, 0, result.HitActors, 8, 2.1f), Array.Empty<int>());
            }));
        }

        private void DeleteOrbs(int parity)
        {
            for (var tower = parity; tower < 6; tower += 2)
                Eden.EntityManager.Delete(_orbs[tower]);
        }

        private void MoveToCenterTower()
        {
            foreach (var slot in PartySlots)
            {
                var offset = _stacks[slot] == 2
                    ? BanishOffset(slot, true) * 0.17f
                    : new Vector2(Side(slot) == 0 ? -6.2f : 6.2f, (slot % 4 - 1.5f) * 0.8f);
                var position = Spot(Center + Rotate(offset), PositionTolerance);
                MoveAvoidingPuddles(slot, position, CenterTowerHit + 0.04);
            }
        }

        private void MoveAvoidingPuddles(int slot, SimPosition area, double until)
        {
            var endsAt = Origin + until;
            if (slot == Self || !Eden.Party[slot].IsActive || endsAt <= Scheduler.ElapsedSeconds)
                return;

            var actor = Eden.Party[slot];
            var destination = area.Sample(Random) - Center;
            actor.FollowForMechanic(() =>
            {
                var now = Now;
                var circles = _icePuddles.Active(now)
                    .Select(puddle => (puddle.Center - Center, puddle.Radius + 0.15f)).ToArray();

                return Center + PuddleWaypoint(actor.Pos - Center, destination, circles);
            }, endsAt);
        }

        private static Vector2 BanishOffset(int slot, bool spread)
        {
            var direction = (int)U7aPartyPositions.EightWayDirection(slot);
            return Direction(Math.PI + direction * Math.PI / 4) * (spread ? 9.5f : 8);
        }

        private void MoveForBanish(double arrive, double hold)
        {
            MoveAll(slot =>
            {
                var target = _spread || slot < 4 ? slot : LightBanishPartners[slot];
                var offset = BanishOffset(target, _spread);
                // 八人各有两米浮动，分散的相邻取样区域之间仍须留够五米。
                return Spot(Center + (_spread ? offset * (12 / 9.5f) : offset), PositionTolerance);
            }, arrive, hold, urgent: true);
        }

        private void ResolveCenterTower() => Run(ResolveTower(7, Center, CenterPlayers));
    }
}
