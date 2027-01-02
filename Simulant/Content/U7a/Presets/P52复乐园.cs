using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.EntityDefs;
using Simulant.Content.U7a.Mechanics;
using Simulant.Content.U7a.StatusDefs;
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

    /// <summary>复乐园的三座双人塔和两轮孤翼共用开场仇恨与踩塔分工。</summary>
    [PhaseSelectionOrder(5.2)]
    internal sealed class P52复乐园 : U7aPreset
    {
        private const ParadiseTowerRule DefaultTowerRule = ParadiseTowerRule.FirstWing;
        private const ParadiseTowerGroups DefaultTowerGroups = ParadiseTowerGroups.H12D12D34;

        public override PhaseData Phase => Scene.P5;

        protected override SimActor PrepareBosses() => Scene.PreparePandora();

        public override string Name => "P5-2 复乐园";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 23);
        public override WaymarkLayout Waymarks => WaymarkLayout.Center(100, 100).Circle("A14C32", true, 8);
        public override string Description =>
            "复乐园 / 光与暗的孤翼。双 T 换仇，依次引导扇形和远近连线。其余人按所选方式分配三座双人塔。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(TowerRule), "踩塔分配方式", DefaultTowerRule,
                "首塔为后。左右以从首塔面向场中为准。",
                (ParadiseTowerRule.FirstWing, "按首翼（后、危险侧、安全侧）"),
                (ParadiseTowerRule.LeftRight, "按左右（后、左、右）"),
                (ParadiseTowerRule.SpawnOrder, "按出塔顺序（后、第二塔、第三塔）")),
            Choice(nameof(TowerGroups), "踩塔者顺序", DefaultTowerGroups,
                "三组依次对应所选分配方式的三座塔。",
                (ParadiseTowerGroups.H12D12D34, "H12 D12 D34"),
                (ParadiseTowerGroups.H12D34D12, "H12 D34 D12"),
                (ParadiseTowerGroups.D12H12D34, "D12 H12 D34"),
                (ParadiseTowerGroups.D12D34H12, "D12 D34 H12"),
                (ParadiseTowerGroups.D34H12D12, "D34 H12 D12"),
                (ParadiseTowerGroups.D34D12H12, "D34 D12 H12")),
            Choice(nameof(FirstTower), "第一塔位置", ParadiseTower.Random,
                (ParadiseTower.Random, "随机"),
                (ParadiseTower.South, "南"),
                (ParadiseTower.Northeast, "东北"),
                (ParadiseTower.Northwest, "西北")),
            U7aExerciseOptions.Turn(nameof(Rotation), "塔出现顺序"),
            Choice(nameof(Wings), "光暗顺序", ParadiseWings.Random,
                (ParadiseWings.Random, "随机"),
                (ParadiseWings.DarkFirst, "先暗后光"),
                (ParadiseWings.LightFirst, "先光后暗"))
        };

        public ParadiseTower FirstTower { get; set; }
        public ExerciseTurn Rotation { get; set; }
        public ParadiseWings Wings { get; set; }
        public ParadiseTowerRule TowerRule { get; set; }
        public ParadiseTowerGroups TowerGroups { get; set; }

        protected override int HelperCount => 4;

        protected override SimPosition InitialPartyPosition(int slot)
            => SimPosition.Ellipse(Center + new Vector2((slot & 1) == 0 ? -1.5f : 1.5f, slot < 2 ? -8 : 5), 0.8f);

        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            TowerRule = options.Read(nameof(TowerRule), DefaultTowerRule);
            TowerGroups = options.Read(nameof(TowerGroups), DefaultTowerGroups);
            FirstTower = ParadiseTower.Random.ResolveRandom(Random);
            Rotation = ExerciseTurn.Random.ResolveRandom(Random);
            Wings = ParadiseWings.Random.ResolveRandom(Random);
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = BuildMechanic(1);
            timeline.At(28.35, Complete, "复乐园结束");
            return timeline;
        }

        private const double SecondTowerHit = 17.890;
        private const double SecondCleave = 18.081;

        private ActionArea _towerArea;
        private int[] _towerPairStarts;
        private readonly int[] _towerCounts = { -1, -1, -1 };
        private (PartySnapshot Snapshot, int Target) _lockedTether;
        private int _initialTank;
        private int _shownTether = -1;
        private int _trackingWing = -1;
        private int _firstCleaveTarget;
        private float _openingHeading;

        private void AssignTowers()
        {
            _towerPairStarts = PairStarts(TowerGroups);
            var swapLaterPairs = TowerRule == ParadiseTowerRule.FirstWing && SafeTowerWave == 1 ||
                TowerRule == ParadiseTowerRule.LeftRight && Step == 1;
            if (swapLaterPairs)
                (_towerPairStarts[1], _towerPairStarts[2]) = (_towerPairStarts[2], _towerPairStarts[1]);
        }

        internal SimTimeline BuildMechanic(int occurrence)
        {
            _towerArea = Actions.爆炸_塔.Area;
            AssignTowers();
            var opening = Dark(0) ? Actions.光与暗的孤翼_暗读条 : Actions.光与暗的孤翼_光读条;
            var firstTowerHit = occurrence == 1 ? 14.368 : 14.387;
            var firstCleave = occurrence == 1 ? 14.317 : 14.453;
            var thirdTowerHit = occurrence == 1 ? 21.358 : 21.388;
            var firstMoveAt = Math.Max(firstTowerHit, firstCleave);
            var timeline = new SimTimeline();
            if (occurrence == 1)
                timeline.At(0, () => ShowDialogue(35, Scene.Pandora), "ShowDialogue 潘多拉·米特隆：完美的理想乡……明明只差一步了！");

            timeline.At(0, StartParadise, "复乐园读条");
            timeline.At(4.803, () => ShowFirstTower(firstTowerHit), "第一塔出现");
            if (occurrence == 1)
            {
                timeline.At(5.949, () => ShowDialogue(39, Npcs.琳), "ShowDialogue 琳：我们是不会消失的！");
                timeline.At(11.015, () => ShowDialogue(40, Npcs.盖娅), "ShowDialogue 盖娅：不好意思，我们的存在感可没那么低！");
            }
            timeline.At(7.014, () => StartFirstWing(firstMoveAt), "首翼亮起与连线");
            timeline.At(7.117, () => Scene.Pandora.Cast(opening, heading: Scene.PandoraHeading), "光与暗的孤翼读条");
            timeline.At(8.300, () => ShowTower(1), "第二塔出现");
            timeline.At(11.4, Provoke, "另一名坦克挑衅");
            timeline.At(11.751, () => ShowTower(2), "第三塔出现");
            timeline.At(12.5, Shirk, "原一仇退避");
            AddTowerResolution(timeline, 0, 14.249, firstTowerHit);
            timeline.At(firstCleave, () => ResolveCleave(0), "第一翼扇形");
            timeline.At(firstMoveAt, () => MoveAll(SecondPosition, 17.62, thirdTowerHit, true),
                "穿场到后两塔及第二翼引导位");
            timeline.At(15.140, () => ResolveTether(0), "第一翼连线死刑");
            timeline.At(15.528, () => StartTether(1), "切换第二翼连线");
            AddTowerResolution(timeline, 1, 17.777, SecondTowerHit);
            timeline.At(SecondCleave, () => ResolveCleave(1), "第二翼扇形");
            timeline.At(18.797, () => Scene.Pandora.SetModelState(Npcs.潘多拉.ModelState), "孤翼模型恢复");
            timeline.At(18.860, () => ResolveTether(1), "第二翼连线死刑");
            timeline.At(19.486, () => Scene.Pandora.CancelTether(), "孤翼连线结束");
            AddTowerResolution(timeline, 2, 21.268, thirdTowerHit);
            timeline.At(thirdTowerHit + 0.05, FaceNorth, "三塔结束后由当前一仇拉正");
            if (occurrence == 1)
            {
                timeline.At(23.628, 潘多拉普攻.Build(Scene));
                timeline.At(26.794, 潘多拉普攻.Build(Scene));
            }
            return timeline;
        }

        /// <summary>开场按两名坦克的仇恨分工，保存孤翼连线所用的初始朝向。</summary>
        private void StartParadise()
        {
            _initialTank = Scene.Party.IndexOf(Scene.Pandora.GetPartyEnmityOrder()
                .FirstOrDefault(actor => actor == Scene.Party[0] || actor == Scene.Party[1]) ?? Scene.Party[0]);
            _openingHeading = Scene.PandoraHeading;
            Scene.LockPandoraFacing();
            Scene.Pandora.Cast(Actions.复乐园, heading: Scene.PandoraHeading);
        }

        private void ShowFirstTower(double hit)
        {
            ShowTower(0);
            Move(_initialTank, FirstRolePosition(0), 9, hit);
            foreach (var slot in TowerPair(0))
                Move(slot, SimPosition.Ellipse(TowerCenter(0), 0.8f), 8.5, hit);
        }

        private void StartFirstWing(double moveAt)
        {
            _firstCleaveTarget = Scene.PandoraMainTank;
            Scene.Pandora.SetModelState(Npcs.潘多拉孤翼);
            StartTether(0);
            MoveAll(FirstPosition, (9.75, 13.75), moveAt);
        }

        private void Provoke()
        {
            var tank = TankForWing(1);
            if (tank != Self)
                Scene.Party[tank].Provoke(Scene.Pandora);
        }

        private void Shirk()
        {
            var tank = TankForWing(1);
            if (Scene.PandoraMainTank == tank && _initialTank != Self)
                Scene.Party[_initialTank].Shirk(Scene.Party[tank]);
        }

        private void FaceNorth()
        {
            Move(TankForWing(1), SimPosition.Ellipse(Center + new Vector2(0, -8), 0.4f), 23.40, 23.40, true);
            Move(_initialTank, SimPosition.Ellipse(Center + new Vector2(0, 8), 0.4f), 23.40, 23.40, true);
            Scene.Pandora.FollowTopEnmity = EnmityFollowMode.FacingOnly;
        }

        private void ShowTower(int wave)
        {
            var slot = TowerMapSlot(wave);
            Scene.PlayMapEffect(slot, 2, 1);
            Scene.PlayMapEffect(slot - 3, 1, 4);
            _towerCounts[wave] = 0;
            Poll(0.12, () => RefreshTower(wave), "刷新双人塔人数演出");
        }

        private bool RefreshTower(int wave)
        {
            var previous = _towerCounts[wave];
            if (previous < 0)
                return false;
            var count = Math.Min(2, Scene.Snapshot().InArea(_towerArea, TowerCenter(wave)).Count);
            if (count != previous)
            {
                var slot = TowerMapSlot(wave);
                if (count == 0)
                    Scene.PlayMapEffect(slot, 0x100, 1);
                else if (count == 1)
                    Scene.PlayMapEffect(slot, 0x20, 0x10);
                else
                    Scene.PlayMapEffect(slot, 0x80, 0x40);
                _towerCounts[wave] = count;
            }
            return true;
        }

        private void AddTowerResolution(SimTimeline timeline, int wave, double hide, double hit)
        {
            var tower = TowerCenter(wave);
            timeline.At(hide, () =>
            {
                _towerCounts[wave] = -1;
                Scene.PlayMapEffect(TowerMapSlot(wave), 8, 4);
            }, $"第 {wave + 1} 塔结束预兆");
            timeline.At(hit, () => ResolveTower(wave, tower), $"第 {wave + 1} 塔结算");
        }

        private void ResolveTower(int wave, Vector2 point)
        {
            var name = $"第 {wave + 1} 座双人塔";
            var expected = TowerPair(wave);
            var selfVulnerable = Scene.Party[Self].HasStatus(Statuses.魔法受伤加重);
            var check = new AreaCheck(name, Actions.爆炸_塔, point)
            {
                MinPlayers = 2,
                Rule = members => members.Any(MagicVulnerable) ? "有队员在魔法受伤加重期间踩塔。" : null,
                Visual = ExplodeTower,
                Failed = ReportTower
            };
            Scene.Run(check);

            void ExplodeTower(CheckResult result)
            {
                var heading = (float)point.HeadingTo(Center);
                var caster = Scene.NextDummy(point, heading);
                if (result.Participants.Count < 2)
                {
                    caster.Execute(Actions.大爆炸, heading: heading, snapshot: result.Snapshot);
                    return;
                }
                caster.Execute(Actions.爆炸_塔, heading: heading, result: result);
            }

            void ReportTower(CheckResult result)
            {
                var selfError = result.Contains(Self) ? selfVulnerable : expected.Contains(Self);
                ReportSelf(result, result.DescribeFailure(name, expected), selfError);
            }
        }

        private void StartTether(int wave)
        {
            if (_shownTether >= 0)
                Scene.Pandora.CancelTether();
            _shownTether = -1;
            _trackingWing = wave;
            Poll(0.12, () => RefreshTether(wave), "按距离更新孤翼连线");
        }

        private bool RefreshTether(int wave)
        {
            if (_trackingWing != wave)
                return false;
            var snapshot = Scene.Snapshot();
            ShowTether(wave, FindTetherTarget(snapshot, wave, wave == 0 ? _firstCleaveTarget : Scene.PandoraMainTank));
            return true;
        }

        private int FindTetherTarget(PartySnapshot snapshot, int wave, int cleaveTarget)
        {
            var alive = snapshot.Alive();
            var exclude = Scene.Party[cleaveTarget];
            var target = Dark(wave) ? alive.Nearest(Center, exclude) : alive.Farthest(Center, exclude);
            return target?.Slot ?? -1;
        }

        private void ShowTether(int wave, int target)
        {
            if (_shownTether == target)
                return;
            if (target < 0)
                Scene.Pandora.CancelTether();
            else
                Scene.Pandora.TetherTo(Scene.Party[target], Dark(wave) ? 1u : 2u);
            _shownTether = target;
        }

        private void ResolveCleave(int wave)
        {
            var snapshot = Scene.Snapshot();
            var target = wave == 0 ? _firstCleaveTarget : Scene.PandoraMainTank;
            var expected = TankForWing(wave);
            var dark = Dark(wave);
            var action = dark ? Actions.光与暗的孤翼_暗扇形 : Actions.光与暗的孤翼_光扇形;
            var name = $"第 {wave + 1} 翼{(dark ? "暗" : "光")}扇形死刑";
            Scene.FacePandora((float)Center.HeadingTo(snapshot.Get(target).Position));
            var facing = Scene.PandoraHeading;
            var check = new AreaCheck(name, action, Center)
            {
                Heading = CleaveHeading(facing, dark),
                FailureSeverity = MechanicFailureSeverity.Warning,
                MaxPlayers = 1,
                Rule = _ => target == expected ? null : "本次扇形没有由应有的坦克承伤，请检查换仇时机。",
                Failed = ReportCleave,
                Resolved = _ => LockTether()
            }.From(Scene.Pandora, heading: facing);
            Scene.Run(snapshot, check);

            // 扇形结算后、穿场前锁定连线站位，稍后按该落点结算死刑。
            void LockTether()
            {
                var party = Scene.Snapshot();
                _lockedTether = (party, FindTetherTarget(party, wave, target));
                ShowTether(wave, _lockedTether.Target);
                _trackingWing = -1;
            }

            void ReportCleave(CheckResult result)
            {
                var self = Self;
                var wrongSwap = target != expected && self == TankForWing(1);
                var ownSplash = self == target && HitsPlannedPosition(result, action.Area, wave, target);
                var stoodInCleave = target == expected && self != target && result.Contains(self);
                var error = result.DescribeBaitFailure(name, expected, target);
                ReportSelf(result, error, wrongSwap || ownSplash || stoodInCleave);
            }
        }

        private void ResolveTether(int wave)
        {
            var (snapshot, actual) = _lockedTether;
            if (actual < 0)
                return;
            var expected = TankForWing(1 - wave);
            var dark = Dark(wave);
            var action = dark ? Actions.光与暗的孤翼_近连线 : Actions.光与暗的孤翼_远连线;
            var name = $"第 {wave + 1} 翼{(dark ? "最近" : "最远")}连线死刑";
            var check = new AreaCheck(name, action, snapshot.Get(actual).Position)
            {
                FailureSeverity = MechanicFailureSeverity.Warning,
                MaxPlayers = 1,
                Rule = CheckTether,
                Failed = ReportTether
            }.FromDummy(Scene, Scene.Party[actual], Center, _openingHeading);
            Scene.Run(snapshot, check);

            string CheckTether(IReadOnlyList<PartyMemberSnapshot> members)
            {
                if (actual != expected)
                    return "坦克需要按亮翼引导最近或最远连线。";
                return members.Any(MagicVulnerable) ? "有队员带着魔法受伤加重吃到连线死刑。" : null;
            }

            void ReportTether(CheckResult result)
            {
                var self = Self;
                var wrongBait = actual != expected && (self == actual || self == expected);
                var ownSplash = self == actual && HitsPlannedPosition(result, action.Area, wave, actual);
                var error = result.DescribeBaitFailure(name, expected, actual);
                ReportSelf(result, error, wrongBait || ownSplash);
            }
        }

        private bool HitsPlannedPosition(CheckResult result, ActionArea area, int wave, int target)
            => result.Participants.Any(member => member.Slot != target && area.Contains(
                (wave == 0 ? FirstPosition(member.Slot) : SecondPosition(member.Slot)).Pos, result.Center, result.Heading));

        private static bool MagicVulnerable(PartyMemberSnapshot member) => member.Actor.HasStatus(Statuses.魔法受伤加重);

        private int TankForWing(int wave) => wave == 0 ? _initialTank : 1 - _initialTank;
        private int RoleSlot(int slot) => slot < 2 && _initialTank == 1 ? 1 - slot : slot;
        internal SimPosition FirstPosition(int slot) => FirstRolePosition(RoleSlot(slot));
        internal SimPosition SecondPosition(int slot) => SecondRolePosition(RoleSlot(slot));

        // 三塔枚举从南起算，南对应 dirN3 的 1。
        private int FirstDirN3 => (int)FirstTower + 1;
        private int Step => Rotation == ExerciseTurn.Clockwise ? -1 : 1;
        private bool DarkFirst => Wings == ParadiseWings.DarkFirst;
        private int SafeSide => DarkFirst ? -1 : 1;
        private int SafeTowerWave => Step == SafeSide ? 1 : 2;

        internal bool Dark(int wave) => wave == 0 ? DarkFirst : !DarkFirst;

        private int TowerDirN3(int wave) => FirstDirN3 + wave * Step;

        internal ParadiseTower Tower(int wave) => (ParadiseTower)Mod(TowerDirN3(wave) - 1, 3);

        // MapEffect 槽按南、东北、西北从 0x35 递减。
        internal uint TowerMapSlot(int wave) => 0x35u - (uint)Tower(wave);

        internal Vector2 TowerCenter(int wave) => Center + PolarDirN3(7, TowerDirN3(wave));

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
                    return At(SafeSide * 60, DarkFirst ? 1.6f : 16, 0.55f);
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
                    return At(180, DarkFirst ? 16 : 1.6f, 0.55f);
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
            => facing + (dark ? -67.5f : 67.5f).Deg();

        private static int[] PairStarts(ParadiseTowerGroups groups)
        {
            const int healers = (int)Role8.H1 - 1;
            const int melee = (int)Role8.D1 - 1;
            const int ranged = (int)Role8.D3 - 1;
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

        private SimPosition At(double degrees, float radius, float tolerance)
            => SimPosition.Ellipse(Center + PolarDirN3(radius, FirstDirN3 + degrees / 120), tolerance);
    }
}
