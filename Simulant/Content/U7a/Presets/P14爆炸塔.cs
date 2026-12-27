using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Mechanics;
using Simulant.Core.Environment;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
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
    internal enum BurnishedGloryType
    {
        [RandomEnum(Fire, Lightning)]
        Random,
        Fire,
        Lightning
    }

    [PhaseSelectionOrder(1.4)]
    internal sealed class P14爆炸塔 : U7aPreset
    {
        public override PhaseData Phase => Scene.P1;
        protected override SimActor PrepareBosses() => Scene.PrepareFatebreaker();

        public override string Name => "P1-4 爆炸塔";
        public override string Author => "Akitokunnn";
        public override DateTime LastUpdated => new DateTime(2026, 12, 27);
        public override string Description =>
            "ST 死刑后，六人在一侧踩三座塔，双坦在另一侧分开承受爆印。\n" +
            "H1、H2、D4 固定踩北、中、南塔。D1、D2、D3 优先补北、中、南塔，本位塔只需一人时去补缺人的塔。\n" +
            "火燃爆先躲中央直线，再贴近中线被击退进塔。雷燃爆直接站到塔里，双坦先躲中央直线，再退出加宽直线。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(Type), "燃烧击类型", BurnishedGloryType.Random,
                (BurnishedGloryType.Random, "随机"),
                (BurnishedGloryType.Fire, "火（击退）"),
                (BurnishedGloryType.Lightning, "雷（加宽直线）"))
        };

        private const double CastAt = 10.031;
        private const double TowerAt = 20.494;
        private static readonly Vector2[] TowerOffsets = { new Vector2(13.085f, -9.194f), new Vector2(15.984f, 0), new Vector2(13.085f, 9.194f) };
        private static readonly int[][] TowerCounts =
        {
            new[] { 2, 2, 2 }, new[] { 1, 2, 3 }, new[] { 1, 3, 2 }, new[] { 2, 1, 3 }, new[] { 2, 3, 1 },
            new[] { 3, 1, 2 }, new[] { 3, 2, 1 }, new[] { 1, 1, 4 }, new[] { 1, 4, 1 }, new[] { 4, 1, 1 }
        };
        // 以下位置以塔在东侧时为准，塔在西侧时左右镜像。火版击退 15 米后正好落在塔内。
        private static readonly float[] KnockbackLanes = { -7.6f, 0.2f, 7.6f };
        private static readonly Vector2[] TankFireWait = { new Vector2(-6.7f, -3.8f), new Vector2(-6.5f, 4) };
        private static readonly Vector2[] TankFireFinal = { new Vector2(-3.5f, -6.3f), new Vector2(-7.4f, 7.5f) };
        private static readonly Vector2[] TankLightningWait = { new Vector2(-6.2f, -3.4f), new Vector2(-6.6f, 3.3f) };
        private static readonly Vector2[] TankLightningDodge = { new Vector2(-14.6f, -9), new Vector2(-15.9f, 6.8f) };
        private static readonly Vector2[] TankLightningFinal = { new Vector2(-1.4f, -6.6f), new Vector2(-10.5f, 8.4f) };
        // 塔后回到首领身边，按 MT、ST、H1、H2、D1、D2、D3、D4 排列。
        private static readonly Vector2[] GatherOffsets =
        {
            new Vector2(-2, -13.7f), new Vector2(-8.2f, 8.6f), new Vector2(8.8f, -4.8f), new Vector2(8.8f, -4.6f),
            new Vector2(2.7f, 1.2f), new Vector2(2.3f, 2.9f), new Vector2(4.6f, -3), new Vector2(14.9f, 6.3f)
        };
        private static readonly int[] FixedSlots = { 2, 3, 7 };
        private static readonly int[] FlexSlots = { 4, 5, 6 };

        private int _side;
        private int[] _counts;
        private readonly int[] _towers = new int[8];

        public BurnishedGloryType Type { get; set; }
        private bool Fire => Type == BurnishedGloryType.Fire;
        private double LineAt => CastAt + (Fire ? Actions.燃烧击_火 : Actions.燃烧击_雷).CastTime + 0.3;
        private double BurstAt => CastAt + (Fire ? Actions.火燃爆_塔 : Actions.雷燃爆_塔).CastTime + 0.3;

        protected override int HelperCount => 16;

        protected override void PrepareExercise()
        {
            _side = Random.Next(2) == 0 ? -1 : 1;
            _counts = TowerCounts[Random.Next(TowerCounts.Length)];
            AssignTowers();
        }

        // 死刑点名 ST，由 MT 换回仇恨。
        protected override void SetOpeningEnmity() => Boss.SetPartyEnmity(85, 100, 20, 20, 25, 25, 25, 25);

        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            Type = BurnishedGloryType.Random.ResolveRandom(Random);
            PrepareExercise();
        }

        private void AssignTowers()
        {
            var vacancies = _counts.Select(count => count - 1).ToArray();
            for (var tower = 0; tower < _counts.Length; tower++)
            {
                _towers[FixedSlots[tower]] = tower;
                _towers[FlexSlots[tower]] = vacancies[tower] > 0 ? tower : -1;
                vacancies[tower] = Math.Max(0, vacancies[tower] - 1);
            }
            foreach (var slot in FlexSlots.Where(slot => _towers[slot] < 0))
            {
                _towers[slot] = Array.FindIndex(vacancies, vacancy => vacancy > 0);
                vacancies[_towers[slot]]--;
            }
        }

        protected override SimTimeline BuildExercise() => BuildMechanic().At(22.5, Complete, "爆炸塔结束");

        internal SimTimeline BuildMechanic()
        {
            var timeline = new SimTimeline();
            timeline.At(0, 连锁爆印.Build(this, 1, 1.015));
            timeline.At(7.401, () => AttackTopEnmity(Actions.AutoAttack_P1), "绝命战士普攻");
            timeline.At(7.497, () => Boss.ExecuteAt(Actions.瞬移_P1, Scene.Ground(Center), Boss.Heading), "绝命战士跳回场中");
            timeline.At(8.381, () => Scene.FinishJump(Boss, Center, Boss.Heading), "绝命战士落地");
            timeline.At(CastAt, StartCast, "燃烧击和三座塔读条");
            timeline.At(LineAt, () => Boss.PlayVoice(8202397), "绝命战士语音");
            timeline.At(CastAt + 0.5, () => MoveAll(WaitingPosition, CastAt + 4, Fire ? LineAt : 21.6), "塔前等待");
            if (Fire)
            {
                timeline.At(LineAt + 0.05, () => MoveAll(KnockbackPosition, BurstAt - 0.2, BurstAt, urgent: true), "贴近中线准备击退");
                timeline.At(BurstAt + 0.95, () => MoveAll(FinalPosition, TowerAt - 0.2, 21.6, urgent: true), "击退后踩塔，双坦分开");
            }
            else
            {
                timeline.At(LineAt + 0.05, () => MoveTanks(TankLightningDodge, BurstAt, BurstAt), "双坦退出加宽直线");
                timeline.At(BurstAt + 0.1, () => MoveTanks(TankLightningFinal, TowerAt, 21.6), "双坦分开承受爆印");
            }
            timeline.At(TowerAt, ResolveTowers, "爆炸塔结算");
            timeline.At(20.536, () => AttackTopEnmity(Actions.AutoAttack_P1), "绝命战士普攻");
            timeline.At(21.610, () => MoveAll(slot => Spot(Center + Mirror(GatherOffsets[slot]), 0.4f), 26.560, 32.6), "塔后回到首领身边");
            return timeline;
        }

        private void StartCast()
        {
            var origin = Center + new Vector2(0, 40);
            if (Fire)
                燃烧击.CastFire(this, Boss, Actions.燃烧击_火, Actions.火燃爆_塔, origin, πf, 134);
            else
                燃烧击.CastLightning(this, Boss, Actions.燃烧击_雷, Actions.雷燃爆_塔, origin, πf);
            for (var tower = 0; tower < _counts.Length; tower++)
                Scene.NextDummy(TowerPosition(tower)).BeginCast(Explosion(_counts[tower]));
        }

        private void ResolveTowers()
        {
            for (var tower = 0; tower < _counts.Length; tower++)
            {
                var index = tower;
                var expected = AllSlots.Where(slot => slot > 1 && _towers[slot] == index).ToArray();
                var check = AssignedArea($"{_counts[tower]} 人塔", Explosion(_counts[tower]), TowerPosition(tower), expected).FromDummy(Scene);
                check.FailureSeverity = MechanicFailureSeverity.Fatal;
                Scene.Run(check);
            }
        }

        private ActionDef Explosion(int count) => (Fire ? Actions.爆炸_火塔 : Actions.爆炸_雷塔)[count - 1];

        private Vector2 TowerPosition(int tower) => Center + Mirror(TowerOffsets[tower]);

        private SimPosition WaitingPosition(int slot)
        {
            if (slot < 2)
                return Spot(Center + Mirror((Fire ? TankFireWait : TankLightningWait)[slot]), 0.3f);
            return Fire ? Spot(Center + Mirror(new Vector2(6.6f, KnockbackLanes[_towers[slot]])), 0.3f) : Spot(TowerPosition(_towers[slot]), 1);
        }

        private SimPosition KnockbackPosition(int slot)
            => Spot(Center + Mirror(slot < 2 ? new Vector2(-1.2f, TankFireWait[slot].Y) : new Vector2(1.2f, KnockbackLanes[_towers[slot]])), 0.2f);

        private SimPosition FinalPosition(int slot)
            => slot < 2 ? Spot(Center + Mirror(TankFireFinal[slot]), 0.3f) : Spot(TowerPosition(_towers[slot]), 1);

        private void MoveTanks(Vector2[] offsets, double arrive, double hold)
        {
            for (var slot = 0; slot < 2; slot++)
                Move(slot, Spot(Center + Mirror(offsets[slot]), 0.3f), arrive, hold, urgent: true);
        }

        private Vector2 Mirror(Vector2 offset) => new Vector2(_side * offset.X, offset.Y);
    }
}
