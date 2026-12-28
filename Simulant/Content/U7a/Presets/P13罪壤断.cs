using Simulant.Content.U7a.Mechanics;
using Simulant.Core.Environment;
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
        public override string Description => null;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option()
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

        protected override void PrepareBosses()
        {
            Scene.PrepareFatebreaker();
            Scene.PrepareClones(CloneCount);
        }

        protected override int HelperCount => 4;

        protected override void PrepareExercise()
        {
            _targets = Random.Shuffled(AllSlots).Take(4).ToArray();
            _free = QueuePriority.Where(slot => !_targets.Contains(slot)).ToArray();
            _fire = Enumerable.Range(0, 4).Select(_ => Random.Next(2) == 0).ToArray();
        }

        protected override SimPosition InitialPartyPosition(int slot)
        {
            var index = Array.IndexOf(QueuePriority, slot);
            var offset = new Vector2(index < 4 ? -7 : 7, (index % 4 - 1.5f) * 3);
            return Spot(Center + offset, 0.2f);
        }

        protected override void LoadSubPresetOptions(PresetConfiguration options) => PrepareExercise();

        protected override SimTimeline BuildExercise()
            => BuildMechanic().At(FirstCastAt + 24.45, Complete, "罪壤断结束");

        private void AutoAttack() => 绝命战士普攻.Resolve(this);

        internal SimTimeline BuildMechanic()
        {
            const double firstCastDelay = 0.130;
            const double firstLink = FirstCastAt - firstCastDelay;
            var timeline = new SimTimeline();
            timeline.At(0, () => MoveAll(InitialPartyPosition, firstLink, FirstCastAt + 9, urgent: true), "罪壤断全队先排两列");
            foreach (var time in new[] { 0.085, 3.127 })
                timeline.At(time, AutoAttack, "绝命战士普攻");

            AddTether(0, Scene.Fatebreaker, firstLink, firstCastDelay);
            for (var i = 0; i < CloneCount; i++)
            {
                var entrance = FirstCastAt + FirstCloneEntrance + CloneInterval * i;
                var wave = i + 1;
                var clone = Scene.Clones[Scene.Clones.Length - CloneCount + i];
                var dir8 = 2 - wave;
                var point = Center + PolarDir8(20, dir8);
                timeline.At(entrance, () => clone.ActorSetPos(new Vector3(point, 0), (float)(dir8 + 4).Dir8ToRad()), "分身移至入场位置")
                    .After(0.1, () =>
                    {
                        clone.PlayTimeline(7747);
                        clone.SetEnemyListVisibility(true);
                    }, "绝命战士分身现身");
                AddTether(wave, clone, entrance + 1.135, 0.055);
            }

            timeline.At(FirstCastAt + 13.56, () => PositionSide(2, FirstCastAt + 14.92, FirstCastAt + 19.1), "奇数线换位");
            timeline.At(FirstCastAt + 16.69, () => PositionSide(3, FirstCastAt + 17.45, FirstCastAt + 21.6), "偶数线换位");
            timeline.At(FirstCastAt + 22.670, AutoAttack, "绝命战士普攻");
            return timeline;

            void AddTether(int wave, SimActor caster, double linkAt, double castDelay)
            {
                var line = 罪壤断.Build(this, caster, Group(wave), _fire[wave], castDelay);
                if (!_fire[wave])
                {
                    var hitAt = castDelay + 罪壤断.HitDelay;
                    line.At(castDelay + 罪壤断.LockDelay, () => PositionSide(wave, hitAt - 0.2, hitAt + 0.45, spread: true),
                        "雷线队尾向两侧分散");
                }
                timeline.At(linkAt, line);
                timeline.At(linkAt, () => MoveOnTether(wave, linkAt), "罪壤断连线站位");
            }
        }

        private void MoveOnTether(int wave, double at)
        {
            var side = wave % 2;
            MoveInLine(_targets[wave], side, wave / 2, at + 3, FirstCastAt + (side == 0 ? 13.4 : 16.5));

            if (wave == _targets.Length - 1)
            {
                for (var i = 0; i < _free.Length; i++)
                    MoveInLine(_free[i], i / 2, 2 + i % 2, at + 3, FirstCastAt + (i < 2 ? 13.4 : 16.5));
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
            => Move(slot, Spot(Center + Position(wave, index, !spread), 0.2f), arrive, hold, urgent: true);

        internal static Vector2 Position(int wave, int index, bool stack)
        {
            var side = wave % 2 == 0 ? -1 : 1;
            if (index < 2)
                return new Vector2(0, side * (index == 0 ? 5 : 8));
            var across = index == 2 ? -side : side;
            return stack ? new Vector2(across * 0.75f, side * 9) : new Vector2(across * 2.8f, side * 5);
        }
    }
}
