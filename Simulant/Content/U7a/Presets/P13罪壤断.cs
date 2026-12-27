using Simulant.Content.U7a.EntityDefs;
using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Mechanics;
using Simulant.Core.Environment;
using Simulant.Core;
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
    [PhaseSelectionOrder(1.3)]
    internal sealed class P13罪壤断 : U7aPreset
    {
        public override string Name => "P1-3 罪壤断";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 27);
        public override PhaseData Phase => Scene.P1;
        public override string Description => "暂未完成。\n\n罪壤断的四根雷火线。默认在东西两侧排队，奇数线去 A，偶数线去 C。四线出现后，无连线者按 H1、H2、MT、ST、D1、D2、D3、D4 的顺序补位，前两人去奇数线。火线四人分摊，雷线三向引导。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            new CheckBoxOption(nameof(EastWest), "东西分组", false,
                "勾选时南北两侧各排一行，奇数线去 D（西），偶数线去 B（东）。默认东西两侧各排一列，奇数线去 A（北），偶数线去 C（南）。")
        };

        private const int CloneCount = 3;
        private const double FirstCloneEntrance = 1.9;
        private const double CloneInterval = 2.51;
        // 以全队开始排队为零点，罪壤断首次读条的时刻。
        internal const double FirstCastAt = 3.7;
        private static readonly int[] QueuePriority = { 2, 3, 0, 1, 4, 5, 6, 7 };

        private int[] _targets;
        private int[] _free;
        private bool[] _fire;

        public bool EastWest { get; set; }
        protected override double OpeningLeadIn => FirstCastAt;

        protected override SimActor PrepareBosses() => Scene.PrepareFatebreaker();

        protected override int HelperCount => 4;

        protected override void PrepareExercise()
        {
            var slots = Enumerable.Range(0, 8).OrderBy(_ => Random.Next()).ToArray();
            _targets = slots.Take(4).ToArray();
            _free = QueuePriority.Where(slot => !_targets.Contains(slot)).ToArray();
            _fire = Enumerable.Range(0, 4).Select(_ => Random.Next(2) == 0).ToArray();
        }

        protected override SimPosition InitialPartyPosition(int slot)
        {
            var index = Array.IndexOf(QueuePriority, slot);
            var offset = new Vector2(index < 4 ? -7 : 7, (index % 4 - 1.5f) * 3);
            return Spot(Center + Orient(offset, EastWest), 0.2f);
        }

        protected override void PrepareAdditionalActors() => Scene.PrepareClones(CloneCount);

        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            EastWest = options.Read(nameof(EastWest), false);
            PrepareExercise();
        }

        protected override void BeforeMainTimeline() => Play(BuildQueue());

        protected override SimTimeline BuildExercise() => BuildFourTethers().At(24.45, Complete, "罪壤断结束");

        /// <summary>完整阶段从排队开始接入，场上最后三只分身依次登场。</summary>
        internal SimTimeline BuildMechanic() => BuildQueue().At(FirstCastAt, BuildFourTethers());

        private void AutoAttack() => AttackTopEnmity(Actions.AutoAttack_P1);

        private SimTimeline BuildQueue()
        {
            const double linkAt = FirstCastAt - 0.130;
            var timeline = new SimTimeline();
            timeline.At(0, () => MoveAll(InitialPartyPosition, linkAt, FirstCastAt + 9, urgent: true), "罪壤断全队先排两列");
            foreach (var time in new[] { 0.085, 3.127 })
                timeline.At(time, AutoAttack, "绝命战士普攻");
            timeline.At(linkAt, () => Link(0, Boss, linkAt, FirstCastAt), "罪壤断第一道连线");
            return timeline;
        }

        private SimTimeline BuildFourTethers()
        {
            var timeline = new SimTimeline().At(0, BuildFallOfFaith(Boss, 0));
            for (var i = 0; i < CloneCount; i++)
            {
                var entrance = FirstCloneEntrance + CloneInterval * i;
                var wave = i + 1;
                var clone = Scene.Clones[Scene.Clones.Length - CloneCount + i];
                var dir8 = 2 - wave;
                var point = Center + PolarDir8(20, dir8);
                var tetherAt = entrance + 1.135;
                timeline.At(entrance, () => clone.ActorSetPos(new Vector3(point, 0), (float)(dir8 + 4).Dir8ToRad()), "分身移至入场位置")
                    .After(0.1, () =>
                    {
                        clone.PlayTimeline(7747);
                        clone.SetEnemyListVisibility(true);
                    }, "绝命战士分身现身")
                    .At(tetherAt, () => Link(wave, clone, tetherAt), "罪壤断连线")
                    .At(tetherAt + 0.055, BuildFallOfFaith(clone, wave));
            }

            timeline.At(13.56, () => PositionSide(2, 14.92, 19.1), "奇数线换位");
            timeline.At(16.69, () => PositionSide(3, 17.45, 21.6), "偶数线换位");
            timeline.At(22.670, AutoAttack, "绝命战士普攻");
            return timeline;
        }

        private SimTimeline BuildFallOfFaith(SimActor caster, int wave)
        {
            var timeline = 罪壤断.Build(this, caster, Group(wave), _fire[wave]);
            if (!_fire[wave])
            {
                const double hit = 罪壤断.HitAt;
                timeline.At(罪壤断.LockAt, () => PositionSide(wave, hit - 0.2, hit + 0.45, spread: true),
                    "雷线队尾向两侧分散");
            }

            if (wave != 0)
            {
                timeline.At(罪壤断.HitAt + 1.72, () => caster.PlayTimeline(7737), "绝命战士分身退场")
                    .After(1.1, () => caster.SetEnemyListVisibility(false), "分身退出敌对列表")
                    .After(0.4, () => caster.Despawn(), "回收分身");
            }
            return timeline;
        }

        private void Link(int wave, SimActor actor, double at, double castAt = 0)
        {
            var target = _targets[wave];
            actor.TetherTo(Scene.Party[target], _fire[wave] ? 249u : 287u);
            var side = wave % 2;
            MoveInLine(target, side, wave / 2, at + 3, castAt + (side == 0 ? 13.4 : 16.5));

            if (wave == _targets.Length - 1)
            {
                for (var i = 0; i < _free.Length; i++)
                    MoveInLine(_free[i], i / 2, 2 + i % 2, at + 3, i < 2 ? 13.4 : 16.5);
            }
        }

        private int[] Group(int wave)
        {
            var side = wave % 2;
            return new[] { _targets[wave], _targets[wave ^ 2], _free[side * 2], _free[side * 2 + 1] };
        }

        private void PositionSide(int wave, double arrive, double hold, bool spread = false)
        {
            var group = Group(wave);
            for (var i = spread ? 2 : 0; i < group.Length; i++)
                MoveInLine(group[i], wave, i, arrive, hold, spread);
        }

        private void MoveInLine(int slot, int wave, int index, double arrive, double hold, bool spread = false)
            => Move(slot, Spot(Center + Position(wave, index, !spread, EastWest), 0.2f), arrive, hold, urgent: true);

        private static Vector2 Orient(Vector2 offset, bool eastWest) => eastWest ? new Vector2(offset.Y, offset.X) : offset;

        internal static Vector2 Position(int wave, int index, bool stack, bool eastWest)
        {
            var side = wave % 2 == 0 ? -1 : 1;
            if (index < 2)
                return Orient(new Vector2(0, side * (index == 0 ? 5 : 8)), eastWest);
            var across = index == 2 ? -side : side;
            var offset = stack ? new Vector2(across * 0.75f, side * 9) : new Vector2(across * 2.8f, side * 5);
            return Orient(offset, eastWest);
        }
    }
}
