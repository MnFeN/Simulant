using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Presets;
using Simulant.Content.U7a.StatusDefs;
using Simulant.Game;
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
using static Simulant.Content.U7a.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Mechanics
{
    /// <summary>复乐园的三座双人塔和两轮孤翼共用开场仇恨与踩塔分工。</summary>
    internal sealed class 复乐园
    {
        private const double SecondTowerHit = 17.890;
        private const double SecondCleave = 18.081;

        private readonly U7aPreset _preset;
        private Scene Scene => _preset.Scene;
        private readonly ActionArea _towerArea = Actions.爆炸_塔.Area;
        private readonly int[] _towerCounts = { -1, -1, -1 };
        private (PartySnapshot Snapshot, int Target) _lockedTether;
        private int _initialTank;
        private int _shownTether = -1;
        private int _trackingWing = -1;
        private int _firstCleaveTarget;
        private float _openingHeading;

        internal 复乐园(U7aPreset preset, (ParadiseTowerRule Rule, ParadiseTowerGroups Groups) assignment,
            (ParadiseTower FirstTower, ExerciseTurn Rotation, ParadiseWings Wings) layout)
        {
            _preset = preset;
            var (firstTower, rotation, wings) = layout;
            var (rule, groups) = assignment;
            _firstDirN3 = (int)firstTower + 1; // 三塔枚举从南起算，南对应 dirN3 的 1。
            _step = rotation == ExerciseTurn.Clockwise ? -1 : 1;
            _darkFirst = wings == ParadiseWings.DarkFirst;
            _towerPairStarts = PairStarts(groups);
            var swapLaterPairs = rule == ParadiseTowerRule.FirstWing && SafeTowerWave == 1 ||
                rule == ParadiseTowerRule.LeftRight && _step == 1;
            if (swapLaterPairs)
                (_towerPairStarts[1], _towerPairStarts[2]) = (_towerPairStarts[2], _towerPairStarts[1]);
        }

        internal static SimTimeline Build(U7aPreset preset, int occurrence,
            (ParadiseTowerRule Rule, ParadiseTowerGroups Groups) assignment,
            (ParadiseTower FirstTower, ExerciseTurn Rotation, ParadiseWings Wings)? layout = null)
        {
            var scene = preset.Scene;
            var paradise = new 复乐园(preset, assignment, layout ?? (ParadiseTower.Random.ResolveRandom(preset.Random),
                ExerciseTurn.Random.ResolveRandom(preset.Random), ParadiseWings.Random.ResolveRandom(preset.Random)));
            var opening = paradise.Dark(0) ? Actions.光与暗的孤翼_暗读条 : Actions.光与暗的孤翼_光读条;
            var firstTowerHit = occurrence == 1 ? 14.368 : 14.387;
            var firstCleave = occurrence == 1 ? 14.317 : 14.453;
            var thirdTowerHit = occurrence == 1 ? 21.358 : 21.388;
            var firstMoveAt = Math.Max(firstTowerHit, firstCleave);
            var timeline = new SimTimeline();
            if (occurrence == 1)
                timeline.At(0, () => scene.ShowDialogue(preset.Self, 35, PandoraNameId), "潘多拉的复乐园台词");

            timeline.At(0, paradise.StartParadise, "复乐园读条");
            timeline.At(4.008, () => scene.Pandora.Execute(Actions.复乐园, heading: scene.PandoraHeading), "复乐园结算");
            timeline.At(4.803, () => paradise.ShowFirstTower(firstTowerHit), "第一塔出现");
            if (occurrence == 1)
            {
                timeline.At(5.949, () => scene.ShowDialogue(preset.Self, 39, RyneNameId), "琳的复乐园台词");
                timeline.At(11.015, () => scene.ShowDialogue(preset.Self, 40, GaiaNameId), "盖娅的复乐园台词");
            }
            timeline.At(7.014, () => paradise.StartFirstWing(firstMoveAt), "首翼亮起与连线");
            timeline.At(7.117, () => scene.Pandora.BeginCast(opening, scene.PandoraHeading), "光与暗的孤翼读条");
            timeline.At(8.300, () => paradise.ShowTower(1), "第二塔出现");
            timeline.At(11.4, paradise.Provoke, "另一名坦克挑衅");
            timeline.At(11.751, () => paradise.ShowTower(2), "第三塔出现");
            timeline.At(12.5, paradise.Shirk, "原一仇退避");
            timeline.At(14.001, () => scene.Pandora.Execute(opening, heading: scene.PandoraHeading), "光与暗的孤翼读条结算");
            paradise.AddTowerResolution(timeline, 0, 14.249, firstTowerHit);
            timeline.At(firstCleave, () => paradise.ResolveCleave(0), "第一翼扇形");
            timeline.At(firstMoveAt, () => preset.MoveAll(paradise.SecondPosition, 17.62, thirdTowerHit, true),
                "穿场到后两塔及第二翼引导位");
            timeline.At(15.140, () => paradise.ResolveTether(0), "第一翼连线死刑");
            timeline.At(15.528, () => paradise.StartTether(1), "切换第二翼连线");
            paradise.AddTowerResolution(timeline, 1, 17.777, SecondTowerHit);
            timeline.At(SecondCleave, () => paradise.ResolveCleave(1), "第二翼扇形");
            timeline.At(18.797, () => scene.Pandora.ActorControl(ActorControlCategory.SetModelState, 0), "孤翼模型恢复");
            timeline.At(18.860, () => paradise.ResolveTether(1), "第二翼连线死刑");
            timeline.At(19.486, () => scene.Pandora.CancelTether(), "孤翼连线结束");
            paradise.AddTowerResolution(timeline, 2, 21.268, thirdTowerHit);
            timeline.At(thirdTowerHit + 0.05, paradise.FaceNorth, "三塔结束后由当前一仇拉正");
            if (occurrence == 1)
            {
                timeline.At(23.628, 潘多拉普攻.Build(scene));
                timeline.At(26.794, 潘多拉普攻.Build(scene));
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
            Scene.Pandora.BeginCast(Actions.复乐园, Scene.PandoraHeading);
        }

        private void ShowFirstTower(double hit)
        {
            ShowTower(0);
            _preset.Move(_initialTank, FirstRolePosition(0), 9, hit);
            foreach (var slot in TowerPair(0))
                _preset.Move(slot, U7aPreset.Spot(TowerCenter(0)), 8.5, hit);
        }

        private void StartFirstWing(double moveAt)
        {
            _firstCleaveTarget = Scene.PandoraMainTank;
            Scene.Pandora.ActorControl(ActorControlCategory.SetModelState, 4);
            StartTether(0);
            _preset.MoveAll(FirstPosition, 13.75, moveAt);
        }

        private void Provoke()
        {
            var tank = TankForWing(1);
            if (tank != _preset.Self)
                Scene.Party[tank].Provoke(Scene.Pandora);
        }

        private void Shirk()
        {
            var tank = TankForWing(1);
            if (Scene.PandoraMainTank == tank && _initialTank != _preset.Self)
                Scene.Party[_initialTank].Shirk(Scene.Party[tank]);
        }

        private void FaceNorth()
        {
            _preset.Move(TankForWing(1), U7aPreset.Spot(Center + new Vector2(0, -8), 0.4f), 23.40, 23.40, true);
            _preset.Move(_initialTank, U7aPreset.Spot(Center + new Vector2(0, 8), 0.4f), 23.40, 23.40, true);
            Scene.Pandora.FollowTopEnmity = EnmityFollowMode.FacingOnly;
        }

        private void ShowTower(int wave)
        {
            var slot = TowerMapSlot(wave);
            Scene.PlayMapEffect(slot, 2, 1);
            Scene.PlayMapEffect(slot - 3, 1, 4);
            _towerCounts[wave] = 0;
            _preset.Poll(0.12, () => RefreshTower(wave), "刷新双人塔人数演出");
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
            SimActor caster = null;
            timeline.At(hide, () =>
            {
                _towerCounts[wave] = -1;
                caster = Scene.NextDummy(tower, (float)tower.HeadingTo(Center));
                Scene.PlayMapEffect(TowerMapSlot(wave), 8, 4);
            }, $"第 {wave + 1} 塔结束预兆");
            timeline.At(hit, () => ResolveTower(wave, tower, caster), $"第 {wave + 1} 塔结算");
        }

        private void ResolveTower(int wave, Vector2 point, SimActor caster)
        {
            var name = $"第 {wave + 1} 座双人塔";
            var expected = TowerPair(wave);
            var selfVulnerable = Scene.Party[_preset.Self].HasStatus(Statuses.魔法受伤加重);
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
                if (result.Participants.Count < 2)
                {
                    caster.Execute(Actions.大爆炸, heading: heading, snapshot: result.Snapshot);
                    return;
                }
                result.Apply(caster, Actions.爆炸_塔, heading: heading);
            }

            void ReportTower(CheckResult result)
            {
                var selfError = result.Contains(_preset.Self) ? selfVulnerable : expected.Contains(_preset.Self);
                _preset.ReportSelf(result, result.DescribeFailure(name, expected), selfError);
            }
        }

        private void StartTether(int wave)
        {
            if (_shownTether >= 0)
                Scene.Pandora.CancelTether();
            _shownTether = -1;
            _trackingWing = wave;
            _preset.Poll(0.12, () => RefreshTether(wave), "按距离更新孤翼连线");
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
            var select = snapshot.Members.Where(member => member.Slot != cleaveTarget);
            var order = Dark(wave) ? 1 : -1;
            return select.OrderBy(member => order * Vector2.DistanceSquared(Center, member.Position)).First().Slot;
        }

        private void ShowTether(int wave, int target)
        {
            if (_shownTether == target)
                return;
            Scene.Pandora.TetherTo(Scene.Party[target], Dark(wave) ? 1u : 2u);
            _shownTether = target;
        }

        private void ResolveCleave(int wave)
        {
            var snapshot = Scene.Snapshot();
            var target = wave == 0 ? _firstCleaveTarget : Scene.PandoraMainTank;
            // 每翼先锁定扇形与连线的共同快照，连线死刑结算后才进入下一翼。
            _lockedTether = (snapshot, FindTetherTarget(snapshot, wave, target));
            ShowTether(wave, _lockedTether.Target);
            _trackingWing = -1;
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
                Failed = ReportCleave
            }.From(Scene.Pandora, heading: facing);
            Scene.Run(snapshot, check);

            void ReportCleave(CheckResult result)
            {
                var self = _preset.Self;
                var wrongSwap = target != expected && self == TankForWing(1);
                var ownSplash = self == target && HitsPlannedPosition(result, action.Area, wave, target);
                var stoodInCleave = target == expected && self != target && result.Contains(self);
                var error = result.DescribeBaitFailure(name, expected, target);
                _preset.ReportSelf(result, error, wrongSwap || ownSplash || stoodInCleave);
            }
        }

        private void ResolveTether(int wave)
        {
            var (snapshot, actual) = _lockedTether;
            var expected = TankForWing(1 - wave);
            var dark = Dark(wave);
            var action = dark ? Actions.光与暗的孤翼_近连线 : Actions.光与暗的孤翼_远连线;
            var name = $"第 {wave + 1} 翼{(dark ? "最近" : "最远")}连线死刑";
            var helper = Scene.NextDummy(Center, _openingHeading);
            var check = new AreaCheck(name, action, snapshot.Get(actual).Position)
            {
                FailureSeverity = MechanicFailureSeverity.Warning,
                MaxPlayers = 1,
                Rule = CheckTether,
                Failed = ReportTether
            }.From(helper, Scene.Party[actual], _openingHeading);
            Scene.Run(snapshot, check);

            string CheckTether(IReadOnlyList<PartyMemberSnapshot> members)
            {
                if (actual != expected)
                    return "坦克需要按亮翼引导最近或最远连线。";
                return members.Any(MagicVulnerable) ? "有队员带着魔法受伤加重吃到连线死刑。" : null;
            }

            void ReportTether(CheckResult result)
            {
                var self = _preset.Self;
                var wrongBait = actual != expected && (self == actual || self == expected);
                var ownSplash = self == actual && HitsPlannedPosition(result, action.Area, wave, actual);
                var error = result.DescribeBaitFailure(name, expected, actual);
                _preset.ReportSelf(result, error, wrongBait || ownSplash);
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

        private readonly int _firstDirN3;
        private readonly int _step;
        private readonly bool _darkFirst;
        private readonly int[] _towerPairStarts;
        private int SafeSide => _darkFirst ? -1 : 1;
        private int SafeTowerWave => _step == SafeSide ? 1 : 2;

        internal bool Dark(int wave) => wave == 0 ? _darkFirst : !_darkFirst;

        private int TowerDirN3(int wave) => _firstDirN3 + wave * _step;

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
            => SimPosition.Ellipse(Center + PolarDirN3(radius, _firstDirN3 + degrees / 120), tolerance);
    }
}
